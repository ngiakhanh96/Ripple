using System.Runtime.InteropServices;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Ripple;

internal sealed class Playback(Dispatcher dispatcher, Action wake, Action<string?> status) : IDisposable
{
    private readonly DispatcherTimer retry = new() { Interval = TimeSpan.FromSeconds(3) };
    private MMDeviceEnumerator? devices;
    private MMDeviceNotificationClient? notifications;
    private WasapiRecorder? recorder;
    private bool disposed;
    private int animating;
    internal Spectrum Spectrum { get; } = new();

    internal void Start()
    {
        retry.Tick += (_, _) => Connect();
        Connect();
    }

    private void Connect()
    {
        if (disposed) return;
        retry.Stop();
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
                        dispatcher.InvokeAsync(Connect);
                };
            }
            using var output = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var capture = new WasapiRecorderBuilder()
                .WithDevice(output).WithLoopbackCapture().WithEventSync()
                .WithFormat(WaveFormat.CreateIeeeFloatWaveFormat(Spectrum.SampleRate, 2))
                .WithBufferLength(40).Build();
            recorder = capture;
            capture.DataAvailable += OnAudio;
            capture.RecordingStopped += (_, e) => dispatcher.InvokeAsync(() =>
            {
                if (capture == recorder) Retry(e.Exception?.Message);
            });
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
            dispatcher.InvokeAsync(wake);
    }

    internal bool Advance()
    {
        if (Spectrum.Advance(Environment.TickCount64)) return true;
        Interlocked.Exchange(ref animating, 0);
        return false;
    }

    private void Retry(string? message)
    {
        Disconnect();
        status(message ?? "Playback stopped");
        retry.Start();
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
        retry.Stop();
        Disconnect();
        notifications?.Dispose();
        devices?.Dispose();
    }
}
