using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Ripple;

// One premultiplied surface shared by GDI+ and the desktop compositor.
// Keep the header in place and restore the graph from one row of the card.
internal sealed class Surface : IDisposable
{
    private readonly nint dc, dib, previous, pixels;
    private readonly Bitmap bitmap;
    private readonly Graphics g;
    private readonly int[] backdrop;
    private readonly float[] drawn = new float[Spectrum.Bands];
    private readonly int inset;
    private readonly int graphTop, graphBottom;
    private bool firstFrame;
    private readonly Pen[] bars = new Pen[Spectrum.Bands];
    private readonly Font title;
    private readonly Font label;
    private readonly StringFormat textFormat = StringFormat.GenericTypographic;
    private readonly StringFormat labelFormat = StringFormat.GenericTypographic;
    private readonly float step, thickness;
    private readonly float center, height;
    private readonly float width;
    private readonly float scale;
    internal Size Size { get; }

    internal Surface(int w, int h, float dpi)
    {
        Size = new Size(w, h);
        scale = dpi;
        title = HeaderFont(17, dpi);
        label = HeaderFont(12, dpi);
        labelFormat.FormatFlags = (labelFormat.FormatFlags | StringFormatFlags.NoWrap) & ~StringFormatFlags.NoClip;
        labelFormat.Trimming = StringTrimming.EllipsisCharacter;
        width = w / scale;
        // Keep the spectrum anchored when the header or background changes.
        height = h / scale - 48;
        center = (h / scale + 26) / 2;
        graphTop = (int)MathF.Ceiling(36 * scale);
        graphBottom = h - (int)MathF.Ceiling(5 * scale);
        step = (width - 28) / Spectrum.Bands;
        thickness = Math.Min(12, step * .65f);
        inset = (int)MathF.Round(13 * scale);
        dc = Win.CreateCompatibleDC(0);
        var info = new Win.BitmapInfo { size = 40, width = w, height = -h, planes = 1, bits = 32 };
        dib = Win.CreateDIBSection(dc, ref info, 0, out pixels, 0, 0);
        if (dib == 0) throw new InvalidOperationException("Could not allocate the window surface.");
        previous = Win.SelectObject(dc, dib);
        backdrop = new int[w - 2 * inset];
        bitmap = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, pixels);
        g = Graphics.FromImage(bitmap);
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        for (int i = 0; i < bars.Length; i++) bars[i] = RoundPen(Color.White, thickness);
    }

    private static Pen RoundPen(Color color, float size) =>
        new(color, size) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };

    private static Font HeaderFont(int size, float dpi) =>
        new("Segoe UI Semibold", MathF.Round(size * dpi), FontStyle.Regular, GraphicsUnit.Pixel);

    private void DrawHeader(string status, Color signal, SolidBrush brush)
    {
        // Rasterize at the display's pixel size with whole-pixel origins.
        var state = g.Save();
        g.ResetTransform();
        float Y(Font font) => MathF.Round(19 * scale - font.GetHeight(g) / 2);
        g.DrawString("Ripple", title, brush, MathF.Round(38 * scale), Y(title), textFormat);
        bool compact = MathF.Round(width) < 350;
        float dot = MathF.Round((compact ? 94 : 103) * scale);
        brush.Color = signal;
        g.FillEllipse(brush, dot, 16 * scale, 6 * scale, 6 * scale);
        float left = dot + MathF.Round(12 * scale);
        if (MathF.Round(width) >= 325)
        {
            float right = Size.Width - MathF.Round(124 * scale);
            brush.Color = Color.FromArgb(220, 228, 244);
            g.DrawString(status, label, brush, new RectangleF(left, Y(label), right - left, 24 * scale), labelFormat);
        }
        g.Restore(state);
    }

    internal void Layout(Palette palette, bool overlay, bool pinned, bool show, int hover, string status, Color signal)
    {
        float h = Size.Height / scale;
        var colors = palette.Colors;
        for (int i = 0; i < bars.Length; i++) bars[i].Color = colors[i];
        g.Clear(Color.FromArgb(1, 0, 0, 0));
        if (!overlay)
        {
            using var fill = new LinearGradientBrush(new PointF(0, 0), new PointF(width, 0),
                Color.FromArgb(15, 30, 45), Color.FromArgb(25, 18, 39));
            using var line = new Pen(Color.FromArgb(54, 200, 215, 255));
            RectangleF rect = new(.5f, .5f, width - 1, h - 1);
            SizeF radius = new(14, 14);
            g.FillRoundedRectangle(fill, rect, radius);
            g.DrawRoundedRectangle(line, rect, radius);
        }
        if (show)
        {
            if (overlay)
            {
                using var strip = new SolidBrush(Color.FromArgb(235, 19, 22, 38));
                g.FillRoundedRectangle(strip, new RectangleF(4, 3, width - 8, 32), new SizeF(10, 10));
            }
            using var text = new SolidBrush(Color.FromArgb(244, 246, 255));
            using var icon = RoundPen(Color.White, 2.5f);
            for (int i = 0; i < 5; i++)
            {
                float length = i == 2 ? 7 : i is 1 or 3 ? 4 : 1.5f;
                icon.Color = colors[i * 71 / 4];
                g.DrawLine(icon, 15 + i * 4, 19 - length, 15 + i * 4, 19 + length);
            }
            DrawHeader(status, signal, text);
            float x = width - 104;
            if (hover >= 0)
            {
                text.Color = Color.FromArgb(35, 255, 255, 255);
                g.FillRoundedRectangle(text, new RectangleF(x + hover * 28 - 13, 6, 26, 26), new SizeF(6, 6));
            }
            using var swatch = new LinearGradientBrush(new PointF(x - 7, 19), new PointF(x + 7, 19), colors[0], colors[^1]);
            swatch.InterpolationColors = new ColorBlend(5)
            {
                Colors = [colors[0], colors[18], colors[36], colors[54], colors[71]],
                Positions = [0, .25f, .5f, .75f, 1]
            };
            g.FillEllipse(swatch, x - 7, 12, 14, 14);
            icon.Width = 1.5f;
            var normal = Color.FromArgb(200, 204, 222);
            icon.Color = overlay ? Color.Aquamarine : normal;
            x += 28;
            foreach (int dx in new[] { -1, 1 })
                foreach (int dy in new[] { -1, 1 })
                {
                    g.DrawLine(icon, x + dx * 3, 19 + dy * 5, x + dx * 6, 19 + dy * 5);
                    g.DrawLine(icon, x + dx * 6, 19 + dy * 2, x + dx * 6, 19 + dy * 5);
                }
            x += 28;
            icon.Color = pinned ? Color.Aquamarine : normal;
            g.DrawLine(icon, x, 13, x + 6, 19);
            g.DrawLines(icon, new PointF[] { new(x + 1, 14), new(x - 3, 18), new(x - 6, 18), new(x + 1, 25), new(x + 1, 22), new(x + 5, 18) });
            g.DrawLine(icon, x - 2, 21, x - 6, 25);
            x += 28;
            icon.Color = normal;
            g.DrawLine(icon, x - 5, 14, x + 5, 24);
            g.DrawLine(icon, x - 5, 24, x + 5, 14);
            icon.Color = Color.FromArgb(110, 190, 200, 230);
            g.DrawLine(icon, width - 12, h - 6, width - 6, h - 12);
            g.DrawLine(icon, width - 8, h - 6, width - 6, h - 8);
        }
        g.Flush(FlushIntention.Sync);
        int row = (int)(center * scale);
        Marshal.Copy(pixels + (row * Size.Width + inset) * sizeof(int), backdrop, 0, backdrop.Length);
        firstFrame = true;
    }

    // Return false when even the largest motion is below a quarter pixel.
    // Compare to the last painted frame so small changes accumulate.
    internal bool PaintBars(float[] levels)
    {
        float travel = (height - thickness) / 2;
        if (!firstFrame)
        {
            float threshold = .25f / (travel * scale);
            int i = 0;
            while (i < drawn.Length && Math.Abs(drawn[i] - levels[i]) < threshold) i++;
            if (i == drawn.Length) return false;
            RestoreGraph();
        }
        firstFrame = false;
        levels.CopyTo(drawn, 0);
        float minTop = (graphTop + 1) / scale + thickness / 2;
        for (int i = 0; i < bars.Length; i++)
        {
            float x = 14 + step * (i + .5f);
            float extent = Math.Max(.1f, levels[i] * travel);
            float top = Math.Min(center, Math.Max(minTop, center - extent));
            g.DrawLine(bars[i], x, top, x, center + extent);
        }
        g.Flush(FlushIntention.Sync);
        return true;
    }

    private unsafe void RestoreGraph()
    {
        var frame = new Span<int>((void*)pixels, checked(Size.Width * Size.Height));
        for (int y = graphTop; y < graphBottom; y++)
            backdrop.AsSpan().CopyTo(frame.Slice(y * Size.Width + inset, backdrop.Length));
    }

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
        foreach (var pen in bars) pen.Dispose();
        title.Dispose();
        label.Dispose();
        textFormat.Dispose();
        labelFormat.Dispose();
        g.Dispose();
        bitmap.Dispose();
        Win.SelectObject(dc, previous);
        Win.DeleteObject(dib);
        Win.DeleteDC(dc);
    }
}
