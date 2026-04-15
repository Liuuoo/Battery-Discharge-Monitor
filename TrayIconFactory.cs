using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace BatteryPowerLogger;

internal static class TrayIconFactory
{
    public static Icon CreateBatteryIcon()
    {
        using Bitmap bitmap = new(64, 64);
        using Graphics g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using SolidBrush bodyBrush = new(Color.FromArgb(32, 35, 42));
        using SolidBrush capBrush = new(Color.FromArgb(32, 35, 42));
        using SolidBrush fillBrush = new(Color.FromArgb(34, 197, 94));
        using Pen outlinePen = new(Color.FromArgb(245, 247, 250), 2);

        Rectangle body = new(10, 16, 40, 32);
        Rectangle cap = new(50, 26, 6, 12);
        Rectangle fill = new(16, 22, 28, 20);

        using GraphicsPath bodyPath = RoundedRect(body, 8);
        using GraphicsPath fillPath = RoundedRect(fill, 5);

        g.FillPath(bodyBrush, bodyPath);
        g.DrawPath(outlinePen, bodyPath);
        g.FillRectangle(capBrush, cap);
        g.FillPath(fillBrush, fillPath);

        IntPtr hIcon = bitmap.GetHicon();
        try
        {
            return Icon.FromHandle(hIcon).Clone() as Icon ?? SystemIcons.Application;
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        GraphicsPath path = new();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);
}
