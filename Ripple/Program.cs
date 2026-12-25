using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Ripple;

internal static class Program
{
    private static nint hwnd;
    private static Surface surface = null!;
    private static Playback audio = null!;
    private static FramePacer pacing;
    private static string outputLabel = "";
    private static float scale;
    private static int palette, hover = -1;
    private static bool overlay, pinned, playing, retrying, resizing;
    private static bool headerRevealed, revealedOnClick, pendingDrag;
    private static Size dragThreshold;
    private static Size original;
    private static Point anchor;
    private static bool ShowControls => !overlay || headerRevealed;

    [STAThread]
    private static unsafe int Main()
    {
        Win.SetProcessDpiAwarenessContext(-4);
        using var singleInstance = new Mutex(false, @"Local\RippleSpectrum", out bool first);
        if (!first) return 0;
        var preferences = Preferences.Load();
        palette = preferences.PaletteIndex;
        overlay = preferences.Transparent;
        pinned = preferences.Pinned;
        var instance = Win.GetModuleHandleW(0);
        const string name = "RippleSpectrum";
        fixed (char* type = name)
        {
            var wc = new Win.WindowClass
            {
                name = (nint)type,
                instance = instance,
                style = 8,
                procedure = &WindowProc,
                cursor = Win.LoadCursorW(0, 32512),
                icon = Win.LoadIconW(instance, 32512)
            };
            if (Win.RegisterClassW(ref wc) == 0) return 1;
        }

        // A borderless layered window lets the compositor use per-pixel alpha.
        const uint layered = 0x80000, popupWithSystemMenu = 0x80080000;
        var monitor = Win.MonitorFromPoint(preferences.Position ?? Point.Empty, 1); // Fall back to primary.
        var info = new Win.MonitorInfo { size = sizeof(Win.MonitorInfo) };
        var work = Win.GetMonitorInfoW(monitor, ref info) != 0
            ? Rectangle.FromLTRB(info.work.left, info.work.top, info.work.right, info.work.bottom)
            : new Rectangle(0, 0, Win.GetSystemMetrics(0), Win.GetSystemMetrics(1));
        // Create hidden on the target monitor so Windows reports the right DPI before drawing.
        hwnd = Win.CreateWindowExW(layered, name, "Ripple", popupWithSystemMenu,
            work.Left, work.Top, 1, 1, 0, 0, instance, 0);
        if (hwnd == 0) return 2;
        int dpi = Win.GetDpiForWindow(hwnd);
        scale = dpi / 96f;
        var bounds = preferences.Restore(work, dpi);
        Win.SetWindowPos(hwnd, pinned ? -1 : 0, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x10);
        surface = new Surface(bounds.Width, bounds.Height, scale);
        audio = new Playback(hwnd, outputName =>
        {
            retrying = outputName == null;
            outputLabel = outputName ?? "Retrying audio";
            Win.SetWindowTextW(hwnd, "Ripple — " + outputLabel);
            if (ShowControls) Layout();
        });
        try
        {
            Layout();
            Win.ShowWindow(hwnd, 4); // Show without taking keyboard focus
            audio.Connect();
            while (Win.GetMessageW(out var msg, 0, 0, 0) > 0) Win.DispatchMessageW(ref msg);
        }
        finally
        {
            audio.Dispose();
            surface.Dispose();
        }
        return 0;
    }

    private static int Px(int units) => (int)Math.Round(units * scale);

    private static void SavePreferences()
    {
        if (Win.GetWindowRect(hwnd, out var rect) == 0) return;
        new Preferences(palette, overlay, pinned, new Point(rect.left, rect.top),
            surface.Size.Width, surface.Size.Height, Win.GetDpiForWindow(hwnd)).Save();
    }

    private static void Layout()
    {
        string status = hover switch
        {
            0 => Palette.All[palette].Name,
            1 => "Transparent  T",
            2 => "On top  P",
            3 => "Close  Esc",
            _ => outputLabel
        };
        surface.Layout(Palette.All[palette], overlay, pinned, ShowControls, hover,
            status, retrying ? Color.Orange : playing ? Color.MediumSpringGreen : Color.LightSlateGray);
        Draw();
    }

    private static void Draw() => surface.Draw(hwnd, audio.Spectrum.Levels);

    private static void UpdatePlayback(bool active)
    {
        playing = active;
        if (ShowControls) Layout();
        else Draw();
    }

    private static void Activate(int button)
    {
        switch (button)
        {
            case 0:
                int step = Win.GetKeyState(0x10) < 0 ? -1 : 1;
                palette = (palette + step + Palette.All.Length) % Palette.All.Length;
                break;
            case 1:
                overlay = !overlay;
                headerRevealed = false;
                hover = -1;
                break;
            case 2:
                pinned = !pinned;
                Win.SetWindowPos(hwnd, pinned ? -1 : -2, 0, 0, 0, 0, 3);
                break;
            case 3: Win.DestroyWindow(hwnd); return;
            default: return;
        }
        SavePreferences();
        Layout();
    }

    private static void ShowMenu()
    {
        Win.GetCursorPos(out var point);
        var menu = Win.CreatePopupMenu();
        var samples = new nint[Palette.All.Length];
        try
        {
            for (int i = 0; i < samples.Length; i++)
            {
                var option = Palette.All[i];
                using var bitmap = new Bitmap(Px(48), Px(10));
                using var graphics = Graphics.FromImage(bitmap);
                using var pen = new Pen(Color.White);
                for (int x = 0; x < bitmap.Width; x++)
                {
                    pen.Color = option.Colors[x * Spectrum.Bands / bitmap.Width];
                    graphics.DrawLine(pen, x, 0, x, bitmap.Height);
                }
                samples[i] = bitmap.GetHbitmap();
                Win.AppendMenuW(menu, 0, (nuint)i + 1, option.Name + (i == palette ? "    ✓" : ""));
                Win.SetMenuItemBitmaps(menu, (uint)i, 0x400, samples[i], samples[i]);
            }
            bool startup = Preferences.StartsWithWindows();
            int startupId = samples.Length + 1;
            Win.AppendMenuW(menu, 0x800, 0, ""); // Separator
            Win.AppendMenuW(menu, startup ? 8u : 0u, (nuint)startupId, "Start with Windows");
            int selected = Win.TrackPopupMenu(menu, 0x102, point.X, point.Y, 0, hwnd, 0);
            if (selected == startupId)
            {
                if (!Preferences.SetStartup(!startup))
                    Win.MessageBoxW(hwnd, "Windows couldn't update the startup setting for your account.", "Ripple", 0x30);
            }
            else if (selected > 0 && selected <= samples.Length)
            {
                palette = selected - 1;
                SavePreferences();
            }
        }
        finally
        {
            Win.DestroyMenu(menu);
            foreach (var sample in samples) if (sample != 0) Win.DeleteObject(sample);
        }
        Layout();
    }

    private static void TrackLeave()
    {
        var track = new Win.MouseTracking { size = Marshal.SizeOf<Win.MouseTracking>(), flags = 2, window = hwnd };
        Win.TrackMouseEvent(ref track);
    }

    private static int Hit(int x, int y) => HitTest(surface.Size.Width, scale, x, y, ShowControls);

    internal static bool IsDrag(Point start, Point current, Size threshold) =>
        Math.Abs(current.X - start.X) >= threshold.Width || Math.Abs(current.Y - start.Y) >= threshold.Height;

    internal static int HitTest(int width, float dpi, int x, int y, bool visible)
    {
        if (!visible) return -1;
        float offset = (x - width) / dpi + 118;
        if (y < 5 * dpi || y >= 33 * dpi || offset < 0 || offset >= 112) return -1;
        return (int)(offset / 28);
    }

    private static void Resize(int width, int height)
    {
        width = Math.Clamp(width, Px(220), Math.Max(Px(220), Win.GetSystemMetrics(78)));
        height = Math.Clamp(height, Px(84), Math.Max(Px(84), Win.GetSystemMetrics(79)));
        if (surface.Size == new Size(width, height)) return;
        surface.Dispose();
        surface = new Surface(width, height, scale);
        Layout();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WindowProc(nint window, uint msg, nuint w, nint l)
    {
        if (hwnd == 0 || surface == null) return Win.DefWindowProcW(window, msg, w, l);
        int x = (short)l, y = (short)(l >> 16);
        bool grip = msg is 0x200 or 0x201 && x >= surface.Size.Width - Px(20) && y >= surface.Size.Height - Px(20);
        switch (msg)
        {
            case Playback.Sound:
                pacing = default;
                Win.SetTimer(hwnd, 1, pacing.Interval, 0);
                audio.Advance();
                UpdatePlayback(true);
                break;
            case Playback.OutputChanged: audio.Connect(); break;
            case Playback.Stopped: audio.OnStopped(w); break;
            case 0x113: // WM_TIMER
                if (w == Playback.RetryTimer) audio.Connect();
                else if (audio.Advance())
                {
                    Draw();
                    if (pacing.Observe(surface.Motion))
                        Win.SetTimer(hwnd, 1, pacing.Interval, 0);
                }
                else
                {
                    Win.KillTimer(hwnd, 1);
                    UpdatePlayback(false);
                }
                break;
            case 0x200: // WM_MOUSEMOVE
                if (pendingDrag)
                {
                    Win.GetCursorPos(out var cursor);
                    if (!IsDrag(anchor, cursor, dragThreshold)) break;
                    Win.ReleaseCapture();
                    // WM_NCLBUTTONDOWN expects screen coordinates, including on secondary displays.
                    int screenPoint = (cursor.Y << 16) | (ushort)cursor.X;
                    Win.DefWindowProcW(hwnd, 0xA1, 2, screenPoint);
                    break;
                }
                if (resizing)
                {
                    Win.GetCursorPos(out var pos);
                    Resize(original.Width + pos.X - anchor.X, original.Height + pos.Y - anchor.Y);
                    break;
                }
                int hit = Hit(x, y);
                Win.SetCursor(Win.LoadCursorW(0, grip ? 32642 : hit >= 0 ? 32649 : 32512));
                if (hit != hover)
                {
                    if (hit >= 0) TrackLeave();
                    hover = hit;
                    Layout();
                }
                break;
            case 0x08: // WM_KILLFOCUS
            case 0x2A3: // WM_MOUSELEAVE
                if (!headerRevealed && hover < 0) break;
                headerRevealed = false;
                hover = -1;
                Layout();
                break;
            case 0x201: // WM_LBUTTONDOWN
                revealedOnClick = false;
                if (grip)
                {
                    resizing = true;
                    Win.GetCursorPos(out anchor);
                    original = surface.Size;
                    Win.SetCapture(hwnd);
                }
                else if (Hit(x, y) >= 0) Activate(Hit(x, y));
                else
                {
                    pendingDrag = true;
                    Win.GetCursorPos(out anchor);
                    dragThreshold = new(Win.GetSystemMetrics(68), Win.GetSystemMetrics(69)); // SM_CXDRAG, SM_CYDRAG
                    Win.SetCapture(hwnd);
                }
                break;
            case 0x202: // WM_LBUTTONUP
                if (pendingDrag && !ShowControls && x >= 0 && y >= 0 && x < surface.Size.Width && y < surface.Size.Height)
                {
                    headerRevealed = revealedOnClick = true;
                    TrackLeave();
                    Layout();
                }
                if (pendingDrag || resizing) Win.ReleaseCapture();
                break;
            case 0x215: // WM_CAPTURECHANGED, including ReleaseCapture after resizing
                if (resizing) SavePreferences();
                pendingDrag = false;
                resizing = false;
                break;
            case 0x232: SavePreferences(); break; // WM_EXITSIZEMOVE after native drag
            case 0x203: // WM_LBUTTONDBLCLK
                // A double-click that started on hidden controls belongs to the bars.
                int clicked = revealedOnClick ? -1 : Hit(x, y);
                Activate(clicked >= 0 ? clicked : 1);
                break;
            case 0x205: ShowMenu(); break; // WM_RBUTTONUP
            case 0x100: // WM_KEYDOWN
                if ((l & (1 << 30)) == 0)
                    Activate(w switch { 'C' => 0, 'T' => 1, 'P' => 2, 27 => 3, _ => -1 });
                break;
            case 0x02E0: // WM_DPICHANGED
                scale = (ushort)w / 96f;
                var rect = Marshal.PtrToStructure<Win.Rect>(l);
                Win.SetWindowPos(hwnd, 0, rect.left, rect.top, 0, 0, 5);
                Resize(rect.right - rect.left, rect.bottom - rect.top);
                break;
            case 2: Win.PostQuitMessage(0); break; // WM_DESTROY
            default: return Win.DefWindowProcW(window, msg, w, l);
        }
        return 0;
    }
}
