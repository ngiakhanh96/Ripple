using Xunit;
using System.Drawing;

namespace Ripple.Tests;

public class WidgetTests
{
    [Theory]
    [InlineData(220, 84, 1f, true)]
    [InlineData(568, 206, 1.25f, false)]
    [InlineData(568, 206, 1.5f, true)]
    [InlineData(325, 120, 2f, false)]
    public void PaintBars_SkipsSubpixelChanges_ButRepaintsAfterLayout(int width, int height, float scale, bool overlay)
    {
        using var surface = new Surface((int)Math.Round(width * scale), (int)Math.Round(height * scale), scale);
        var levels = new float[Spectrum.Bands];
        surface.Layout(Palette.All[0], overlay, false, true, -1, "System audio", Color.Lime);
        Assert.True(surface.PaintBars(levels));
        Assert.False(surface.PaintBars(levels));
        levels[^1] = .0005f;
        Assert.False(surface.PaintBars(levels));
        levels[^1] = .5f;
        Assert.True(surface.PaintBars(levels));
        surface.Layout(Palette.All[1], overlay, true, true, -1, "Waiting for audio", Color.Gray);
        Assert.True(surface.PaintBars(levels));
    }

    [Theory]
    [InlineData(220, 1f)]
    [InlineData(360, 1.25f)]
    [InlineData(480, 1.5f)]
    [InlineData(568, 1.25f)]
    [InlineData(1024, 2f)]
    public void HitTest_ScaledWindow_MapsEachVisibleControl(int width, float scale)
    {
        int Hit(int x, int y) => Program.HitTest((int)(width * scale), scale, (int)(x * scale), (int)(y * scale));
        for (int i = 0; i < 4; i++)
        {
            int x = width - 104 + 28 * i;
            Assert.Equal(i, Hit(x, 19));
            Assert.Equal(-1, Hit(x, 50));
        }
        Assert.Equal(-1, Hit(30, 19));
        Assert.Equal(-1, Hit(width - 1, 19));
    }

    [Fact]
    public void Palettes_AllGradients_HaveOneOpaqueColorPerBand()
    {
        Assert.Equal(12, Palette.All.Select(p => p.Name).Distinct().Count());
        foreach (var palette in Palette.All)
        {
            Assert.Equal(Spectrum.Bands, palette.Colors.Length);
            Assert.All(palette.Colors, c => Assert.Equal(255, (int)c.A));
            Assert.True(palette.Colors.Distinct().Count() > 20);
        }
    }
}
