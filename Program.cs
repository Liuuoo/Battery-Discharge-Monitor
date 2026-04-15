using System.Linq;
using System.Windows.Forms;

namespace BatteryPowerLogger;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        bool isAutoStart = args.Any(arg => string.Equals(arg, "--autostart", StringComparison.OrdinalIgnoreCase));
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext(isAutoStart));
    }
}
