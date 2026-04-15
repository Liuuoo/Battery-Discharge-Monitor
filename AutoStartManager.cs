using System.Diagnostics;
using Microsoft.Win32;

namespace BatteryPowerLogger;

internal sealed class AutoStartManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "BatteryPowerLogger";
    private const string AutoStartArgument = "--autostart";

    public bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        if (key?.GetValue(AppName) is not string value || string.IsNullOrWhiteSpace(value))
            return false;

        return value.Contains(GetExecutablePath(), StringComparison.OrdinalIgnoreCase) &&
               value.Contains(AutoStartArgument, StringComparison.OrdinalIgnoreCase);
    }

    public void SetEnabled(bool enabled)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true) ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (key == null)
            return;

        if (enabled)
            key.SetValue(AppName, $"{Quote(GetExecutablePath())} {AutoStartArgument}");
        else
            key.DeleteValue(AppName, throwOnMissingValue: false);
    }

    public string GetExecutablePath()
    {
        return Process.GetCurrentProcess().MainModule?.FileName ?? Path.Combine(AppContext.BaseDirectory, "BatteryPowerLogger.exe");
    }

    private static string Quote(string path)
    {
        return $"\"{path}\"";
    }
}
