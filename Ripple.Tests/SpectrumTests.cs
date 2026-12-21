using Xunit;

namespace Ripple.Tests;

public class SpectrumTests
{
    private static float[] Tone(double hz, float left = 1, float right = 1)
    {
        float[] samples = new float[4096];
        for (int i = 0; i < samples.Length / 2; i++)
        {
            float v = (float)Math.Sin(2 * Math.PI * hz * i / Spectrum.SampleRate);
            samples[i * 2] = v * left;
            samples[i * 2 + 1] = v * right;
        }
        return samples;
    }

    [Theory]
    [InlineData(94, 1, 5)]
    [InlineData(1000, 20, 24)]
    [InlineData(12000, 64, 68)]
    public void Advance_Tone_PeaksInExpectedBand(int hz, int low, int high)
    {
        var spectrum = new Spectrum();
        Assert.True(spectrum.Push(Tone(hz), 1000));
        Assert.True(spectrum.Advance(1016));
        var peak = spectrum.Levels.Max();
        Assert.InRange(Array.IndexOf(spectrum.Levels, peak), low, high);
        Assert.InRange(peak, .4f, .69f);
        Assert.Equal(0, spectrum.Levels.Min());
    }

    [Theory]
    [InlineData(1, -1)]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void Advance_StereoSignal_PreservesEnergy(float left, float right)
    {
        var spectrum = new Spectrum();
        spectrum.Push(Tone(440, left, right), 1000);
        spectrum.Advance(1016);
        Assert.True(spectrum.Levels.Max() > .4f);
    }

    [Fact]
    public void Advance_PlaybackEnds_FadesAndStops()
    {
        var spectrum = new Spectrum();
        spectrum.Push(Tone(440), 1000);
        spectrum.Advance(1016);
        Assert.True(spectrum.Advance(1120));
        for (int i = 0; i < 50; i++) spectrum.Advance(1140 + i * 16);
        Assert.False(spectrum.Advance(2000));
        Assert.All(spectrum.Levels, value => Assert.Equal(0, value));
        Assert.False(spectrum.Push(new float[960], 2010));
    }

    [Fact]
    public void Advance_AfterLongGap_DiscardsPreviousTone()
    {
        var spectrum = new Spectrum();
        spectrum.Push(Tone(440), 1000);
        var attack = Tone(9000).AsSpan(0, 1024);
        spectrum.Push(attack, 1500);
        var fresh = new Spectrum();
        fresh.Push(attack, 1500);
        fresh.Advance(1510);
        spectrum.Advance(1510);
        Assert.Equal(fresh.Levels, spectrum.Levels);
        Assert.True(spectrum.Levels.Skip(50).Max() > .2f);
    }

    [Fact]
    public void Advance_QuietStart_DoesNotAnimate()
    {
        var spectrum = new Spectrum();
        Assert.False(spectrum.Push(new float[960], 0));
        Assert.False(spectrum.Advance(16));
    }
}
