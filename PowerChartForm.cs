using System.Drawing;
using System.Windows.Forms;

namespace BatteryPowerLogger;

internal sealed class PowerChartForm : Form
{
    private readonly Panel _canvas;
    private readonly Label _statusLabel;
    private readonly Button _refreshButton;
    private readonly Button _last30MinutesButton;
    private readonly Button _last4HoursButton;
    private readonly string _logDirectory;
    private TimeSpan _range = TimeSpan.FromHours(4);
    private List<BatterySample> _samples = new();

    public PowerChartForm(string logDirectory)
    {
        _logDirectory = logDirectory;
        Text = "电池功率历史折线图";
        Width = 960;
        Height = 560;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;

        _statusLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0)
        };

        FlowLayoutPanel toolbar = new()
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(8, 4, 8, 4)
        };

        _last30MinutesButton = new Button
        {
            Text = "最近30分钟",
            AutoSize = true
        };
        _last30MinutesButton.Click += (_, _) => SetRange(TimeSpan.FromMinutes(30));

        _last4HoursButton = new Button
        {
            Text = "最近4小时",
            AutoSize = true
        };
        _last4HoursButton.Click += (_, _) => SetRange(TimeSpan.FromHours(4));

        _refreshButton = new Button
        {
            Text = "刷新",
            AutoSize = true
        };
        _refreshButton.Click += (_, _) => ReloadHistory();

        toolbar.Controls.Add(_last30MinutesButton);
        toolbar.Controls.Add(_last4HoursButton);
        toolbar.Controls.Add(_refreshButton);

        _canvas = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };
        _canvas.Paint += Canvas_Paint;
        _canvas.Resize += (_, _) => _canvas.Invalidate();

        Controls.Add(_canvas);
        Controls.Add(toolbar);
        Controls.Add(_statusLabel);

        UpdateRangeButtons();
        ReloadHistory();
    }

    public void AppendSample(BatterySample sample)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => AppendSample(sample));
            return;
        }

        DateTime threshold = DateTime.Now - _range;
        if (sample.TimestampLocal < threshold)
            return;

        _samples.Add(sample);
        TrimSamples();
        _statusLabel.Text = $"{GetRangeText()}，最新状态：{sample.Status} {Math.Abs(sample.SignedPowerWatts):F2} W";
        _canvas.Invalidate();
    }

    private void SetRange(TimeSpan range)
    {
        _range = range;
        UpdateRangeButtons();
        ReloadHistory();
    }

    private void UpdateRangeButtons()
    {
        bool is30Minutes = _range == TimeSpan.FromMinutes(30);
        _last30MinutesButton.Enabled = !is30Minutes;
        _last4HoursButton.Enabled = is30Minutes;
    }

    private string GetRangeText()
    {
        return _range == TimeSpan.FromMinutes(30) ? "最近30分钟" : "最近4小时";
    }

    public void ReloadHistory()
    {
        _samples = DownSample(CsvLogReader.LoadRecentSamples(_logDirectory, _range), 1440).ToList();
        _statusLabel.Text = _samples.Count == 0
            ? $"{GetRangeText()}暂无历史数据"
            : $"已加载{GetRangeText()}数据，共 {_samples.Count} 条";
        _canvas.Invalidate();
    }

    private void TrimSamples()
    {
        DateTime threshold = DateTime.Now - _range;
        _samples = _samples.Where(s => s.TimestampLocal >= threshold).ToList();
    }

    private void Canvas_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Color.White);

        Rectangle rect = new(60, 20, Math.Max(100, _canvas.ClientSize.Width - 90), Math.Max(100, _canvas.ClientSize.Height - 60));
        using Pen axisPen = new(Color.Gray, 1);
        using Pen gridPen = new(Color.LightGray, 1);
        using Pen linePen = new(Color.DodgerBlue, 2);
        using Brush textBrush = new SolidBrush(Color.Black);
        using Font font = new("Microsoft YaHei UI", 9);

        g.DrawRectangle(axisPen, rect);
        if (_samples.Count == 0)
        {
            g.DrawString("暂无数据", font, textBrush, rect.Left + 10, rect.Top + 10);
            return;
        }

        DateTime minTime = DateTime.Now - _range;
        DateTime maxTime = DateTime.Now;
        float minPower = Math.Min(_samples.Min(s => s.SignedPowerWatts), 0);
        float maxPower = Math.Max(_samples.Max(s => s.SignedPowerWatts), 0);
        if (Math.Abs(maxPower - minPower) < 0.1f)
        {
            maxPower += 1;
            minPower -= 1;
        }

        float zeroY = MapY(0, minPower, maxPower, rect);
        g.DrawLine(gridPen, rect.Left, zeroY, rect.Right, zeroY);

        for (int i = 0; i <= 4; i++)
        {
            float yValue = minPower + (maxPower - minPower) * i / 4f;
            float y = MapY(yValue, minPower, maxPower, rect);
            g.DrawLine(gridPen, rect.Left, y, rect.Right, y);
            g.DrawString($"{yValue:F1}", font, textBrush, 5, y - 8);
        }

        for (int i = 0; i <= 4; i++)
        {
            DateTime time = minTime.AddSeconds((maxTime - minTime).TotalSeconds * i / 4d);
            float x = rect.Left + rect.Width * i / 4f;
            g.DrawLine(gridPen, x, rect.Top, x, rect.Bottom);
            g.DrawString(time.ToString("HH:mm"), font, textBrush, x - 18, rect.Bottom + 6);
        }

        List<PointF> points = new();
        foreach (BatterySample sample in _samples)
        {
            float x = MapX(sample.TimestampLocal, minTime, maxTime, rect);
            float y = MapY(sample.SignedPowerWatts, minPower, maxPower, rect);
            points.Add(new PointF(x, y));
        }

        if (points.Count >= 2)
            g.DrawLines(linePen, points.ToArray());
        else if (points.Count == 1)
            g.FillEllipse(Brushes.DodgerBlue, points[0].X - 3, points[0].Y - 3, 6, 6);
    }

    private static float MapX(DateTime value, DateTime min, DateTime max, Rectangle rect)
    {
        double total = (max - min).TotalSeconds;
        double current = (value - min).TotalSeconds;
        if (total <= 0)
            return rect.Left;
        return rect.Left + (float)(current / total * rect.Width);
    }

    private static float MapY(float value, float min, float max, Rectangle rect)
    {
        float range = max - min;
        if (range <= 0)
            return rect.Bottom;
        return rect.Bottom - (value - min) / range * rect.Height;
    }

    private static IEnumerable<BatterySample> DownSample(List<BatterySample> samples, int maxPoints)
    {
        if (samples.Count <= maxPoints)
            return samples;

        double step = (double)samples.Count / maxPoints;
        List<BatterySample> result = new(maxPoints);
        for (int i = 0; i < maxPoints; i++)
        {
            int index = (int)Math.Floor(i * step);
            if (index >= samples.Count)
                index = samples.Count - 1;
            result.Add(samples[index]);
        }

        return result;
    }
}
