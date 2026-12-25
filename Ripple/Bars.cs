using System.Drawing;

namespace Ripple;

// The card gradient is identical on every row behind the spectrum.
// Keep one clean row and update each rounded bar in its own pixel columns.
internal sealed class Bars
{
    private readonly int stride;
    private readonly float step, edge, center, travel, inset;
    private readonly int[] background;
    private readonly float[] drawn = new float[Spectrum.Bands];
    private Color[] colors = [];

    internal Bars(Size size, float scale)
    {
        stride = size.Width;
        inset = 14 * scale;
        step = (stride - 2 * inset) / Spectrum.Bands;
        float thickness = Math.Min(12 * scale, step * .65f);
        edge = (thickness + 1) / 2; // Radius plus half a pixel for antialiasing.
        center = size.Height / 2f + 13 * scale;
        travel = (size.Height - 48 * scale - thickness) / 2;
        background = new int[stride];
    }

    internal void Reset(ReadOnlySpan<int> frame, Color[] palette)
    {
        colors = palette;
        frame.Slice((int)center * stride, stride).CopyTo(background);
        Array.Fill(drawn, -1f);
    }

    internal bool Paint(Span<int> frame, ReadOnlySpan<float> levels)
    {
        bool changed = false;
        for (int i = 0; i < drawn.Length; i++)
        {
            // Bound pixel coordinates even if a driver produces an invalid sample.
            float extent = levels[i] > 0 ? MathF.Min(1, levels[i]) * travel : 0;
            float previous = drawn[i];
            // Accumulate subpixel motion, but always finish the fade to silence.
            if (extent == 0 ? previous == 0 : MathF.Abs(extent - previous) < .25f) continue;
            drawn[i] = extent;
            changed = true;

            float xCenter = inset + step * (i + .5f);
            float reach = MathF.Max(previous, extent) + edge;
            int top = (int)MathF.Ceiling(center - reach);
            int bottom = (int)(center + reach);
            // The middle shared by both lengths already has the correct pixels.
            float shared = MathF.Min(previous, extent);
            int skipFrom = (int)MathF.Ceiling(center - shared);
            int resumeAt = (int)(center + shared) + 1;
            int color = colors[i].ToArgb();
            // Use identical boundaries for adjacent bars, even at fractional spacing.
            int left = (int)MathF.Ceiling(MathF.Max(inset + step * i, xCenter - edge));
            float right = MathF.Min(inset + step * (i + 1), xCenter + edge);
            for (int x = left; x < right; x++)
            {
                float dx = MathF.Abs(x - xCenter);
                int bg = background[x];
                int body = Blend(bg, color, edge - dx);
                for (int y = top; y <= bottom; y++)
                {
                    if (y == skipFrom && resumeAt > y) y = resumeAt;
                    float dy = MathF.Abs(y - center) - extent;
                    frame[y * stride + x] = dy <= 0 ? body : dy >= edge ? bg :
                        Blend(bg, color, edge - MathF.Sqrt(dx * dx + dy * dy));
                }
            }
        }
        return changed;
    }

    // Interpolate premultiplied BGRA in two pairs of channels.
    private static int Blend(int background, int color, float coverage)
    {
        if (coverage >= 1) return color;
        if (coverage <= 0) return background;
        uint a = (uint)(coverage * 256 + .5f);
        uint b = 256 - a;
        const uint mask = 0x00ff00ff;
        uint rb = ((uint)color & mask) * a + ((uint)background & mask) * b;
        uint ag = (((uint)color >> 8) & mask) * a + (((uint)background >> 8) & mask) * b;
        return (int)(((rb >> 8) & mask) | (ag & (mask << 8)));
    }
}
