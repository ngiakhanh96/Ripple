using System.Drawing;
using System.Runtime.InteropServices;

namespace Ripple;

// All pointers and handles are pointer-sized, including on x64.
internal static unsafe class Win
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct WindowClass
    {
        internal uint style;
        internal delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nint> procedure;
        internal int classExtra, windowExtra;
        internal nint instance, icon, cursor, background, menu, name;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Message
    {
        internal nint window;
        internal uint id;
        internal nuint w;
        internal nint l;
        internal uint time;
        internal Point point;
        internal uint extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        internal int left, top, right, bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct LayerUpdate
    {
        internal uint size;
        internal nint destinationDC;
        internal Point* destination;
        internal Size* dimensions;
        internal nint sourceDC;
        internal Point* source;
        internal uint colorKey;
        internal uint* blend;
        internal uint flags;
        internal Rect* dirty;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorInfo
    {
        internal int size;
        internal Rect monitor, work;
        internal uint flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct BitmapInfo
    {
        internal uint size;
        internal int width, height;
        internal ushort planes, bits;
        internal uint compression, bytes, xRes, yRes, colors, important;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseTracking
    {
        internal int size, flags;
        internal nint window;
        internal uint milliseconds;
    }

    [DllImport("kernel32")] internal static extern nint GetModuleHandleW(nint name);
    [DllImport("user32")] internal static extern int SetProcessDpiAwarenessContext(nint context);
    [DllImport("user32")] internal static extern int GetDpiForWindow(nint window);
    [DllImport("user32")] internal static extern nint MonitorFromPoint(Point point, uint flags);
    [DllImport("user32")] internal static extern int GetMonitorInfoW(nint monitor, ref MonitorInfo info);
    [DllImport("user32")] internal static extern int GetWindowRect(nint window, out Rect rect);
    [DllImport("user32", CharSet = CharSet.Unicode)] internal static extern int MessageBoxW(nint window, string text, string title, uint flags);
    [DllImport("user32")] internal static extern int GetSystemMetrics(int index);
    [DllImport("user32")] internal static extern nint LoadCursorW(nint instance, nint resource);
    [DllImport("user32")] internal static extern nint LoadIconW(nint instance, nint resource);
    [DllImport("user32")] internal static extern nint SetCursor(nint cursor);
    [DllImport("user32")] internal static extern ushort RegisterClassW(ref WindowClass wc);
    [DllImport("user32", CharSet = CharSet.Unicode)] internal static extern nint CreateWindowExW(uint extended, string type, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint data);
    [DllImport("user32")] internal static extern int DestroyWindow(nint window);
    [DllImport("user32")] internal static extern int ShowWindow(nint window, int command);
    [DllImport("user32")] internal static extern int SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32", CharSet = CharSet.Unicode)] internal static extern int SetWindowTextW(nint window, string title);
    [DllImport("user32")] internal static extern int GetMessageW(out Message message, nint window, uint first, uint last);
    [DllImport("user32")] internal static extern nint DispatchMessageW(ref Message message);
    [DllImport("user32")] internal static extern nint DefWindowProcW(nint window, uint message, nuint w, nint l);
    [DllImport("user32")] internal static extern int PostMessageW(nint window, uint message, nuint w, nint l);
    [DllImport("user32")] internal static extern void PostQuitMessage(int code);
    [DllImport("user32")] internal static extern nuint SetTimer(nint window, nuint id, uint delay, nint callback);
    [DllImport("user32")] internal static extern int KillTimer(nint window, nuint id);
    [DllImport("user32")] internal static extern short GetKeyState(int key);
    [DllImport("user32")] internal static extern int TrackMouseEvent(ref MouseTracking tracking);
    [DllImport("user32")] internal static extern int GetCursorPos(out Point point);
    [DllImport("user32")] internal static extern nint SetCapture(nint window);
    [DllImport("user32")] internal static extern int ReleaseCapture();
    [DllImport("user32")] internal static extern nint CreatePopupMenu();
    [DllImport("user32", CharSet = CharSet.Unicode)] internal static extern int AppendMenuW(nint menu, uint flags, nuint id, string text);
    [DllImport("user32")] internal static extern int SetMenuItemBitmaps(nint menu, uint item, uint flags, nint off, nint on);
    [DllImport("user32")] internal static extern int TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint window, nint rect);
    [DllImport("user32")] internal static extern int DestroyMenu(nint menu);
    [DllImport("gdi32")] internal static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] internal static extern nint CreateDIBSection(nint dc, ref BitmapInfo info, uint usage, out nint bits, nint file, uint offset);
    [DllImport("gdi32")] internal static extern nint SelectObject(nint dc, nint obj);
    [DllImport("gdi32")] internal static extern int DeleteObject(nint obj);
    [DllImport("gdi32")] internal static extern int DeleteDC(nint dc);
    [DllImport("user32")] internal static extern int UpdateLayeredWindow(nint window, nint screen, nint position, ref Size size, nint dc, ref Point source, uint key, ref uint blend, uint flags);
    [DllImport("user32")] internal static extern int UpdateLayeredWindowIndirect(nint window, ref LayerUpdate update);
}
