using System.Drawing;

namespace Ripple;

// One premultiplied surface shared by the card, bars and desktop compositor.
internal sealed class Surface : IDisposable
{
    private readonly nint dc, dib, previous, pixels;
    private readonly Bars bars;
    private readonly float scale;
    private Card? card;
    private unsafe Span<int> Frame => new((void*)pixels, checked(Size.Width * Size.Height));
    internal Size Size { get; }

    internal Surface(int w, int h, float dpi)
    {
        Size = new Size(w, h);
        scale = dpi;
        bars = new Bars(Size, scale);
        dc = Win.CreateCompatibleDC(0);
        var info = new Win.BitmapInfo { size = 40, width = w, height = -h, planes = 1, bits = 32 };
        dib = Win.CreateDIBSection(dc, ref info, 0, out pixels, 0, 0);
        if (dib == 0) throw new InvalidOperationException("Could not allocate the window surface.");
        previous = Win.SelectObject(dc, dib);
    }

    internal void Layout(Palette palette, bool overlay, bool pinned, bool show, int hover, string status, Color signal)
    {
        if (overlay && !show)
        {
            // Alpha 1 keeps the transparent widget clickable without loading GDI+.
            Frame.Fill(0x01000000);
        }
        else
        {
            card ??= new Card(Size, scale, pixels);
            card.Layout(palette, overlay, pinned, show, hover, status, signal);
        }
        bars.Reset(Frame, palette.Colors);
    }

    internal bool PaintBars(float[] levels) => bars.Paint(Frame, levels);

    internal void Draw(nint window, float[] levels)
    {
        if (!PaintBars(levels)) return;
        Point origin = default;
        Size size = Size;
        uint blend = 0x01FF0000; // AC_SRC_ALPHA, full opacity
        Win.UpdateLayeredWindow(window, 0, 0, ref size, dc, ref origin, 0, ref blend, 2);
    }

    public void Dispose()
    {
        card?.Dispose();
        Win.SelectObject(dc, previous);
        Win.DeleteObject(dib);
        Win.DeleteDC(dc);
    }
}
