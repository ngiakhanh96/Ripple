using NAudio.Dsp;

namespace Ripple;

// One FFT for both channels. The two halves of the complex spectrum together
// preserve stereo energy, even if left and right have opposite polarity.
internal sealed class Spectrum
{
    internal const int SampleRate = 48000;
    internal const int Bands = 72;
    private const int Bits = 11;
    private const int Size = 1 << Bits;
    private readonly Complex[] history = new Complex[Size];
    private readonly Complex[] fft = new Complex[Size];
    private readonly float[] window = new float[Size];
    private readonly int[] edges = new int[Bands + 1];
    private readonly float[] targets = new float[Bands];
    private readonly Lock gate = new();
    private int cursor;
    private bool changed;
    private long lastSound = -1000;
    private long lastPacket;
    internal float[] Levels { get; } = new float[Bands];

    internal Spectrum()
    {
        for (int i = 0; i < Size; i++)
            window[i] = (float)FastFourierTransform.HannWindow(i, Size);
        for (int i = 0; i <= Bands; i++)
            edges[i] = 1 + (int)Math.Round(21 * (Math.Pow(33, (double)i / Bands) - 1));
    }

    // Called on the audio thread. Never retain the driver's buffer.
    internal bool Push(ReadOnlySpan<float> stereo, long now)
    {
        bool audible = false;
        lock (gate)
        {
            if (now - lastPacket > 100)
            {
                Array.Clear(history);
                cursor = 0;
            }
            lastPacket = now;
            for (int i = 0; i + 1 < stereo.Length; i += 2)
            {
                float left = stereo[i], right = stereo[i + 1];
                if (!float.IsFinite(left) || !float.IsFinite(right)) continue;
                audible |= Math.Abs(left) + Math.Abs(right) > 0.0001f;
                history[cursor] = new Complex { X = left, Y = right };
                cursor = (cursor + 1) & (Size - 1);
            }
            changed = true;
            if (audible) lastSound = now;
        }
        return audible;
    }

    // Only the short window copy runs under the capture lock.
    internal bool Advance(long now)
    {
        bool fresh;
        lock (gate)
        {
            fresh = now - lastSound < 100;
            if (changed && fresh)
            {
                history.AsSpan(cursor).CopyTo(fft);
                history.AsSpan(0, cursor).CopyTo(fft.AsSpan(Size - cursor));
            }
            else if (fresh) return true;
            changed = false;
        }

        if (fresh) Analyze();
        else Array.Clear(targets);

        bool moving = false;
        for (int i = 0; i < Bands; i++)
        {
            float target = targets[i] * .66f +
                .17f * (targets[Math.Max(0, i - 1)] + targets[Math.Min(Bands - 1, i + 1)]);
            Levels[i] += (target - Levels[i]) * (target > Levels[i] ? .68f : .15f);
            if (Levels[i] < .003f) Levels[i] = 0;
            moving |= Levels[i] > 0;
        }
        return moving || fresh;
    }

    private void Analyze()
    {
        for (int i = 0; i < Size; i++)
        {
            fft[i].X *= window[i];
            fft[i].Y *= window[i];
        }
        FastFourierTransform.FFT(true, Bits, fft);
        for (int band = 0; band < Bands; band++)
        {
            float peak = 0;
            for (int k = edges[band]; k < edges[band + 1]; k++)
                peak = Math.Max(peak, Power(fft[k]) + Power(fft[Size - k]));
            float db = 10 * MathF.Log10(4 * peak + 1e-12f);
            // Gentle treble compensation keeps quieter harmonics visible.
            targets[band] = Math.Clamp((db + 74 + 10f * band / Bands) / 68, 0, 1);
        }
    }

    private static float Power(Complex bin) => bin.X * bin.X + bin.Y * bin.Y;
}
