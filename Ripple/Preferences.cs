using System.Drawing;
using Microsoft.Win32;

namespace Ripple;

internal readonly record struct Preferences(int PaletteIndex, bool Transparent, bool Pinned,
    Point? Position, int Width, int Height, int Dpi)
{
    private const string SettingsKey = @"Software\Ripple";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupName = "Ripple";

    private static bool AccessFailed(Exception ex) =>
        ex is UnauthorizedAccessException or IOException or System.Security.SecurityException;

    internal static Preferences Load()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(SettingsKey);
            if (key == null) return default;
            var palette = key.GetValue("Palette") as string;
            int index = Array.FindIndex(Palette.All, p => p.Name == palette);
            Point? position = key.GetValue("X") is int x && key.GetValue("Y") is int y ? new(x, y) : null;
            return new(Math.Max(0, index), key.GetValue("Transparent") is 1, key.GetValue("Pinned") is 1,
                position, key.GetValue("Width") as int? ?? 0, key.GetValue("Height") as int? ?? 0,
                key.GetValue("Dpi") as int? ?? 0);
        }
        catch (Exception ex) when (AccessFailed(ex)) { return default; }
    }

    internal void Save()
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(SettingsKey);
            key.SetValue("Palette", Palette.All[PaletteIndex].Name);
            key.SetValue("Transparent", Transparent ? 1 : 0);
            key.SetValue("Pinned", Pinned ? 1 : 0);
            if (Position is not Point point) return;
            key.SetValue("X", point.X);
            key.SetValue("Y", point.Y);
            key.SetValue("Width", Width);
            key.SetValue("Height", Height);
            key.SetValue("Dpi", Dpi);
        }
        catch (Exception ex) when (AccessFailed(ex)) { /* Keep the widget usable on locked-down accounts. */ }
    }

    internal Rectangle Restore(Rectangle work, int dpi)
    {
        // Keep pixel-perfect sizes on the same display and rescale just once when DPI changes.
        int savedDpi = Dpi;
        bool valid = Width > 0 && Height > 0 && savedDpi is >= 96 and <= 960;
        int Measure(int saved, int fallback, int minimum, int limit)
        {
            double pixels = valid ? (double)saved * dpi / savedDpi : fallback * dpi / 96d;
            return (int)Math.Clamp(Math.Round(pixels), Math.Min(limit, Math.Round(minimum * dpi / 96d)), limit);
        }
        int w = Measure(Width, 568, 220, work.Width);
        int h = Measure(Height, 206, 84, work.Height);
        int x = Position?.X ?? work.Left + (work.Width - w) / 2;
        int y = Position?.Y ?? work.Top + (work.Height - h) / 2;
        return new(Math.Clamp(x, work.Left, work.Right - w), Math.Clamp(y, work.Top, work.Bottom - h), w, h);
    }

    internal static bool StartsWithWindows()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(StartupName) is string command &&
                string.Equals(command, $"\"{Environment.ProcessPath}\"", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (AccessFailed(ex)) { return false; }
    }

    internal static bool SetStartup(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enable) key.SetValue(StartupName, $"\"{Environment.ProcessPath}\"");
            else if (StartsWithWindows()) key.DeleteValue(StartupName, false);
            return StartsWithWindows() == enable;
        }
        catch (Exception ex) when (AccessFailed(ex)) { return false; }
    }
}
