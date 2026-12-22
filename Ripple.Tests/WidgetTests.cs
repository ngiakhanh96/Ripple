using Xunit;
using System.Drawing;

namespace Ripple.Tests;

public class WidgetTests
{
    [Fact]
    public void Restore_NoPreferences_CentersDefaultWidgetAtMonitorDpi()
    {
        var work = new Rectangle(0, 40, 1920, 1000);
        Assert.Equal(new Rectangle(605, 411, 710, 258), default(Preferences).Restore(work, 120));
    }

    [Fact]
    public void Restore_LeftMonitor_KeepsExactPositionAndOddPixelSizes()
    {
        var saved = new Preferences(2, true, false, new Point(-1550, 90), 697, 221, 120);
        var work = new Rectangle(-1920, 0, 1920, 1040);
        Assert.Equal(new Rectangle(-1550, 90, 697, 221), saved.Restore(work, 120));
    }

    [Fact]
    public void Restore_DpiChanged_ScalesSizeAndKeepsWidgetInWorkArea()
    {
        var saved = new Preferences(1, false, true, new Point(1300, 800), 600, 200, 120);
        Assert.Equal(new Rectangle(1200, 800, 720, 240), saved.Restore(new(0, 0, 1920, 1040), 144));
    }

    [Fact]
    public void Restore_MonitorRemoved_ClampsPositionAndSizeToAvailableScreen()
    {
        var saved = new Preferences(0, false, false, new Point(-1800, 2000), 1500, 200, 96);
        Assert.Equal(new Rectangle(40, 520, 1240, 200), saved.Restore(new(40, 0, 1240, 720), 96));
    }

    [Fact]
    public void Restore_InvalidSizes_UsesSafeDefaultsOrMinimum()
    {
        var saved = new Preferences(0, false, false, Point.Empty, 1, 1, 96);
        var work = new Rectangle(0, 0, 1920, 1040);
        Assert.Equal(new Size(220, 84), saved.Restore(work, 96).Size);
        Assert.Equal(new Size(568, 206), (saved with { Dpi = 0 }).Restore(work, 96).Size);
    }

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
        int Hit(int x, int y, bool visible = true) =>
            Program.HitTest((int)(width * scale), scale, (int)(x * scale), (int)(y * scale), visible);
        for (int i = 0; i < 4; i++)
        {
            int x = width - 104 + 28 * i;
            Assert.Equal(-1, Hit(x, 19, visible: false));
            Assert.Equal(i, Hit(x, 19));
            Assert.Equal(-1, Hit(x, 50));
        }
        Assert.Equal(-1, Hit(30, 19));
        Assert.Equal(-1, Hit(width - 1, 19));
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(-3, 2, false)]
    [InlineData(4, 0, true)]
    [InlineData(0, -5, true)]
    public void IsDrag_IgnoresSmallMovementDuringClicks(int dx, int dy, bool expected)
    {
        var start = new Point(-320, 200);
        Assert.Equal(expected, Program.IsDrag(start, new(start.X + dx, start.Y + dy), new(4, 5)));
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
