using System.Drawing;
using Xunit;

namespace Ripple.Tests;

public class BarsTests
{
    [Theory]
    [InlineData(220, 84, 1f)]
    [InlineData(221, 85, 1f)]
    [InlineData(568, 206, 1f)]
    [InlineData(713, 259, 1.25f)]
    [InlineData(853, 309, 1.5f)]
    [InlineData(1136, 412, 2f)]
    public void IncrementalPaint_MatchesCleanFrameAfterGrowingAndShrinking(int w, int h, float scale)
    {
        var bars = new Bars(new Size(w, h), scale);
        int[] background = new int[w * h];
        for (int i = 0; i < background.Length; i++)
            background[i] = Color.FromArgb(15, i % w % 32, 45).ToArgb();
        var frame = (int[])background.Clone();
        var presented = (int[])background.Clone();
        var levels = new float[Spectrum.Bands];
        bars.Reset(frame, Palette.All[0].Colors);
        bars.Paint(frame, levels);
        frame.CopyTo(presented, 0);
        for (int pass = 0; pass < 6; pass++)
        {
            for (int i = pass % 2; i < levels.Length; i += 2)
                levels[i] = pass < 2 ? 1 : pass < 4 ? (i % 5) * .125f : 0;
            bars.Paint(frame, levels);
            var dirty = bars.Dirty;
            Assert.True(new Rectangle(0, 0, w, h).Contains(dirty));
            for (int y = dirty.Top; y < dirty.Bottom; y++)
            {
                int start = y * w + dirty.Left;
                frame.AsSpan(start, dirty.Width).CopyTo(presented.AsSpan(start));
            }
            var clean = new Bars(new Size(w, h), scale);
            var expected = (int[])background.Clone();
            clean.Reset(expected, Palette.All[0].Colors);
            clean.Paint(expected, levels);
            Assert.True(frame.AsSpan().SequenceEqual(expected), $"Leftover pixels on pass {pass}");
            Assert.True(presented.AsSpan().SequenceEqual(expected), $"Missed update on pass {pass}");
        }
    }

    [Fact]
    public void PartialUpdate_IncludesOldHeightAndSkipsUnchangedColumns()
    {
        var bars = new Bars(new Size(568, 206), 1);
        var frame = new int[568 * 206];
        var levels = new float[Spectrum.Bands];
        bars.Reset(frame, Palette.All[0].Colors);
        bars.Paint(frame, levels);
        levels[20] = 1;
        Assert.True(bars.Paint(frame, levels));
        var expanded = bars.Dirty;
        Assert.InRange(expanded.Width, 1, 8);
        Assert.True(expanded.Height > 150);
        levels[20] = 0;
        Assert.True(bars.Paint(frame, levels));
        Assert.Equal(expanded, bars.Dirty);
        Assert.False(bars.Paint(frame, levels));
        Assert.True(bars.Dirty.IsEmpty);
        Assert.Equal(0, bars.Motion);
    }

    [Fact]
    public void FramePacer_SlowsOnlyAfterSustainedCalmAndRecoversOnMovement()
    {
        var pacing = new FramePacer();
        Assert.Equal(24u, pacing.Interval);
        for (int i = 0; i < 11; i++) Assert.False(pacing.Observe(.3f));
        Assert.False(pacing.Observe(.7f));
        for (int i = 0; i < 11; i++) Assert.False(pacing.Observe(0));
        Assert.True(pacing.Observe(0));
        Assert.Equal(40u, pacing.Interval);
        Assert.False(pacing.Observe(.7f));
        Assert.True(pacing.Observe(1));
        Assert.Equal(24u, pacing.Interval);
    }

    [Fact]
    public void Paint_InvalidLevels_StayInsideGraph()
    {
        var bars = new Bars(new Size(568, 206), 1);
        var frame = new int[568 * 206];
        var levels = new float[Spectrum.Bands];
        bars.Reset(frame, Palette.All[0].Colors);
        levels[0] = float.NaN;
        levels[1] = float.PositiveInfinity;
        levels[2] = -1;
        levels[3] = 1000;
        Assert.True(bars.Paint(frame, levels));
        Assert.False(frame.AsSpan(0, 36 * 568).ContainsAnyExcept(0));
        Assert.False(frame.AsSpan(201 * 568).ContainsAnyExcept(0));
        Array.Clear(levels);
        Assert.True(bars.Paint(frame, levels));
        Assert.False(bars.Paint(frame, levels));
    }

    [Fact]
    public void Paint_TransparentBackground_KeepsRoundedEdgesAndResetsPalette()
    {
        const int w = 568, h = 206;
        var bars = new Bars(new Size(w, h), 1);
        var frame = new int[w * h];
        var levels = new float[Spectrum.Bands];
        foreach (var palette in Palette.All)
        {
            Array.Fill(frame, 0x01000000);
            bars.Reset(frame, palette.Colors);
            Assert.True(bars.Paint(frame, levels));
            Assert.Equal(palette.Colors[0].ToArgb(), frame[116 * w + 18]);
            Assert.Equal(0x01000000, frame[116 * w + 14]);
            Assert.Contains(frame, pixel => (uint)pixel >> 24 is > 1 and < 255);
            Assert.False(bars.Paint(frame, levels));
        }
    }
}
