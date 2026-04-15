using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace BatteryPowerLogger;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly BatteryMonitorService _monitorService;
    private readonly AutoStartManager _autoStartManager;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _autoStartMenuItem;
    private readonly bool _isAutoStart;
    private PowerChartForm? _chartForm;
    private bool _isExiting;

    public TrayApplicationContext(bool isAutoStart)
    {
        _isAutoStart = isAutoStart;
        _monitorService = new BatteryMonitorService();
        _autoStartManager = new AutoStartManager();

        _autoStartMenuItem = new ToolStripMenuItem("开机自启动")
        {
            Checked = _autoStartManager.IsEnabled(),
            CheckOnClick = true
        };
        _autoStartMenuItem.Click += (_, _) => ToggleAutoStart();

        ContextMenuStrip menu = new();
        menu.Items.Add("打开图表", null, (_, _) => ShowChart());
        menu.Items.Add("打开日志目录", null, (_, _) => OpenLogDirectory());
        menu.Items.Add(_autoStartMenuItem);
        menu.Items.Add("退出", null, async (_, _) => await ExitAsync());

        _notifyIcon = new NotifyIcon
        {
            Icon = TrayIconFactory.CreateBatteryIcon(),
            Visible = true,
            Text = "电池功率记录器",
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => ShowChart();

        _monitorService.StatusTextChanged += UpdateTooltip;
        _monitorService.SampleReceived += sample =>
        {
            if (_chartForm != null && !_chartForm.IsDisposed && _chartForm.Visible)
                _chartForm.AppendSample(sample);
        };
        _monitorService.Start();
    }

    private void ShowChart()
    {
        if (_chartForm == null || _chartForm.IsDisposed)
        {
            _chartForm = new PowerChartForm(_monitorService.LogDirectory);
            _chartForm.FormClosed += (_, _) => _chartForm = null;
        }

        _chartForm.ReloadHistory();
        _chartForm.Show();
        _chartForm.WindowState = FormWindowState.Normal;
        _chartForm.BringToFront();
        _chartForm.Activate();
    }

    private void OpenLogDirectory()
    {
        Directory.CreateDirectory(_monitorService.LogDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = _monitorService.LogDirectory,
            UseShellExecute = true
        });
    }

    private void ToggleAutoStart()
    {
        _autoStartManager.SetEnabled(_autoStartMenuItem.Checked);
    }

    private void UpdateTooltip(string text)
    {
        string safeText = text.Length > 63 ? text[..63] : text;
        _notifyIcon.Text = safeText;
    }

    private async Task ExitAsync()
    {
        if (_isExiting)
            return;

        _isExiting = true;
        _notifyIcon.Visible = false;
        await _monitorService.StopAsync();
        _notifyIcon.Dispose();
        _chartForm?.Close();
        ExitThread();
    }

    protected override void ExitThreadCore()
    {
        if (!_isExiting)
        {
            _ = ExitAsync();
            return;
        }

        base.ExitThreadCore();
    }
}
