using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Ripple;

// GDI+ is only needed for the background, text and controls.
internal sealed class Card : IDisposable
{
    private readonly Bitmap bitmap;
    private readonly Graphics g;
    private readonly Font title;
    private readonly Font label;
    private readonly StringFormat textFormat = StringFormat.GenericTypographic;
    private readonly StringFormat labelFormat = StringFormat.GenericTypographic;
    private readonly float width;
    private readonly float scale;
    private readonly float height;

    internal Card(Size size, float dpi, nint pixels)
    {
        scale = dpi;
        width = size.Width / scale;
        height = size.Height / scale;
        title = HeaderFont(17, dpi);
        label = HeaderFont(12, dpi);
        labelFormat.FormatFlags = (labelFormat.FormatFlags | StringFormatFlags.NoWrap) & ~StringFormatFlags.NoClip;
        labelFormat.Trimming = StringTrimming.EllipsisCharacter;
        bitmap = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, pixels);
        g = Graphics.FromImage(bitmap);
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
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
            float right = bitmap.Width - MathF.Round(124 * scale);
            brush.Color = Color.FromArgb(220, 228, 244);
            g.DrawString(status, label, brush, new RectangleF(left, Y(label), right - left, 24 * scale), labelFormat);
        }
        g.Restore(state);
    }

    internal void Layout(Palette palette, bool overlay, bool pinned, bool show, int hover, string status, Color signal)
    {
        float h = height;
        var colors = palette.Colors;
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
    }

    public void Dispose()
    {
        title.Dispose();
        label.Dispose();
        textFormat.Dispose();
        labelFormat.Dispose();
        g.Dispose();
        bitmap.Dispose();
    }
}
