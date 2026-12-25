namespace Ripple;

// Stay responsive during attacks and fades. Slow down only after sustained
// subpixel motion, with a higher threshold to leave the steady state.
internal struct FramePacer
{
    private const int StableFrames = 12;
    private int stable;
    internal readonly uint Interval => stable == StableFrames ? 40u : 24u;

    internal bool Observe(float pixels)
    {
        uint previous = Interval;
        if (pixels >= 1) stable = 0;
        else if (stable < StableFrames) stable = pixels < .5f ? stable + 1 : 0;
        return previous != Interval;
    }
}
