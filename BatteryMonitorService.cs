using System.Globalization;
using System.Text;
using LibreHardwareMonitor.Hardware;

namespace BatteryPowerLogger;

internal sealed class BatteryMonitorService
{
    private readonly Computer _computer = new() { IsBatteryEnabled = true };
    private readonly object _gate = new();
    private PeriodicTimer? _timer;
    private CancellationTokenSource? _cts;
    private Task? _loopTask;
    private StreamWriter? _writer;

    public event Action<BatterySample>? SampleReceived;
    public event Action<string>? StatusTextChanged;

    public string LogDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BatteryPowerLogger",
        "logs");

    public string CurrentLogPath { get; private set; } = string.Empty;

    public void Start()
    {
        Directory.CreateDirectory(LogDirectory);
        CurrentLogPath = Path.Combine(LogDirectory, $"battery-power-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        _writer = new StreamWriter(CurrentLogPath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        _writer.WriteLine("时间(timestamp_local),电池名称(battery_name),传感器名称(sensor_name),显示功率W(power_watts),带符号功率W(signed_power_watts),状态(status)");
        _writer.Flush();

        _computer.Open();
        _cts = new CancellationTokenSource();
        _timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        _loopTask = Task.Run(() => PollLoopAsync(_cts.Token));
        StatusTextChanged?.Invoke("电池功率记录已启动");
    }

    public async Task StopAsync()
    {
        _cts?.Cancel();
        if (_loopTask != null)
        {
            try
            {
                await _loopTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _timer?.Dispose();
        lock (_gate)
        {
            _writer?.Dispose();
            _writer = null;
        }

        _computer.Close();
    }

    private async Task PollLoopAsync(CancellationToken cancellationToken)
    {
        if (_timer == null)
            return;

        while (await _timer.WaitForNextTickAsync(cancellationToken))
        {
            List<BatterySample> samples = CaptureSamples();
            if (samples.Count == 0)
                continue;

            foreach (BatterySample sample in samples)
            {
                AppendSample(sample);
                SampleReceived?.Invoke(sample);
                StatusTextChanged?.Invoke(ToTooltip(sample));
            }
        }
    }

    private List<BatterySample> CaptureSamples()
    {
        List<BatterySample> samples = new();
        bool foundBattery = false;
        bool foundPower = false;

        foreach (IHardware hardware in _computer.Hardware)
        {
            if (hardware.HardwareType != HardwareType.Battery)
                continue;

            foundBattery = true;
            hardware.Update();

            foreach (ISensor sensor in hardware.Sensors)
            {
                if (sensor.SensorType != SensorType.Power)
                    continue;

                foundPower = true;
                float? displayedPower = sensor.Value;
                float signedPower = GetSignedPower(sensor);
                string status = signedPower switch
                {
                    > 0 => "充电",
                    < 0 => "放电",
                    _ => "空闲"
                };

                samples.Add(new BatterySample(
                    DateTime.Now,
                    hardware.Name,
                    TranslateSensorName(sensor.Name),
                    displayedPower,
                    signedPower,
                    status));
            }
        }

        if (!foundBattery)
            StatusTextChanged?.Invoke("未检测到电池");
        else if (!foundPower)
            StatusTextChanged?.Invoke("已检测到电池，但未提供功率传感器");

        return samples;
    }

    private void AppendSample(BatterySample sample)
    {
        lock (_gate)
        {
            if (_writer == null)
                return;

            string time = sample.TimestampLocal.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            string display = sample.DisplayPowerWatts?.ToString("F3", CultureInfo.InvariantCulture) ?? string.Empty;
            string signed = sample.SignedPowerWatts.ToString("F3", CultureInfo.InvariantCulture);
            _writer.WriteLine($"{time},\"{EscapeCsv(sample.BatteryName)}\",\"{EscapeCsv(sample.SensorName)}\",{display},{signed},{sample.Status}");
            _writer.Flush();
        }
    }

    private static string ToTooltip(BatterySample sample)
    {
        return $"电池功率记录中：{sample.Status} {Math.Abs(sample.SignedPowerWatts):F1} W";
    }

    private static float GetSignedPower(ISensor sensor)
    {
        if (sensor.Name.Contains("Discharge", StringComparison.OrdinalIgnoreCase))
            return -(sensor.Value ?? 0f);

        if (sensor.Name.Contains("Charge", StringComparison.OrdinalIgnoreCase) &&
            !sensor.Name.Contains("Discharge", StringComparison.OrdinalIgnoreCase))
            return sensor.Value ?? 0f;

        return sensor.Value ?? 0f;
    }

    private static string TranslateSensorName(string sensorName)
    {
        return sensorName switch
        {
            "Charge Rate" => "充电功率",
            "Discharge Rate" => "放电功率",
            "Charge/Discharge Rate" => "充放电功率",
            _ => sensorName
        };
    }

    private static string EscapeCsv(string input)
    {
        return input.Replace("\"", "\"\"");
    }
}
