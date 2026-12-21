using System.Runtime.InteropServices;

using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Ripple;

internal sealed class Playback(nint window, Action<string?> status) : IDisposable
{
    internal const uint Sound = 0x8001, OutputChanged = 0x8002, Stopped = 0x8003;
    internal const uint RetryTimer = 2;
    private int generation;
    private MMDeviceEnumerator? devices;
    private MMDeviceNotificationClient? notifications;
    private WasapiRecorder? recorder;
    private bool disposed;
    private int animating;
    internal Spectrum Spectrum { get; } = new();

    internal void Connect()
    {
        if (disposed) return;
        Win.KillTimer(window, RetryTimer);
        Disconnect();
        try
        {
            devices ??= new MMDeviceEnumerator();
            if (notifications is null)
            {
                notifications = devices.CreateNotificationClient(false);
                notifications.DefaultDeviceChanged += (_, e) =>
                {
                    if (e.Flow == DataFlow.Render && e.Role == Role.Multimedia)
                        Win.PostMessageW(window, OutputChanged, 0, 0);
                };
            }
            using var output = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var capture = new WasapiRecorderBuilder()
                .WithDevice(output).WithLoopbackCapture().WithEventSync()
                .WithFormat(WaveFormat.CreateIeeeFloatWaveFormat(Spectrum.SampleRate, 2))
                .WithBufferLength(40).Build();
            recorder = capture;
            capture.DataAvailable += OnAudio;
            int token = ++generation;
            capture.RecordingStopped += (_, _) => Win.PostMessageW(window, Stopped, (nuint)token, 0);
            capture.StartRecording();
            status(null);
        }
        catch (Exception ex)
        {
            Retry(ex.Message);
        }
    }

    private void OnAudio(ReadOnlySpan<byte> bytes, AudioClientBufferFlags flags, long position, long time)
    {
        if ((flags & AudioClientBufferFlags.Silent) != 0) return;
        if (Spectrum.Push(MemoryMarshal.Cast<byte, float>(bytes), Environment.TickCount64) &&
            Interlocked.Exchange(ref animating, 1) == 0)
            Win.PostMessageW(window, Sound, 0, 0);
    }

    internal bool Advance()
    {
        if (Spectrum.Advance(Environment.TickCount64)) return true;
        Interlocked.Exchange(ref animating, 0);
        return false;
    }

    internal void OnStopped(nuint token)
    {
        if (token == (nuint)generation && recorder != null) Retry(null);
    }

    private void Retry(string? message)
    {
        Disconnect();
        status(message ?? "Playback stopped");
        Win.SetTimer(window, RetryTimer, 3000, 0);
    }

    private void Disconnect()
    {
        var previous = recorder;
        recorder = null;
        if (previous is null) return;
        previous.DataAvailable -= OnAudio;
        previous.Dispose();
    }

    public void Dispose()
    {
        disposed = true;
        Win.KillTimer(window, RetryTimer);
        Disconnect();
        notifications?.Dispose();
        devices?.Dispose();
    }
}
