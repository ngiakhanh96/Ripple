# Ripple

A small, resizable .NET 11 desktop widget that turns Windows playback into a 72-band spectrum. It follows the default multimedia output, including headphones. All processing stays in memory. Ripple never uses the microphone or writes audio to disk.

![Ripple in its default colors with a synthetic audio signal](docs/preview.png)

## Run

On Windows x64 with the .NET 11 Desktop Runtime, open `Ripple.exe` and play music or a video through the default output. The indicator turns green when the app detects sound. Drag the bars to move the window and use the lower-right corner to resize it.

| Control | Action |
| --- | --- |
| Double-click the bars or press **T** | Toggle a transparent background. Hover to reveal the controls. |
| **C** or the color circle | Cycle through 12 palettes. Hold **Shift** to go backward. |
| Right-click the color circle | Choose a palette from the gradient previews. |
| **P** or the pin | Keep Ripple above other windows. |
| **Esc** or the close button | Quit and release the audio device. |

Shortcuts work while Ripple has focus. Transparent mode is a movable window and still receives mouse clicks. If the indicator says “Retrying audio”, hover over the text for details. Check that an output device is connected. Apps routed to a different output will not appear in the mix.

## Colors

![Ripple palettes from Aurora to Moonlight](docs/palettes.png)

## Build from source

Use the .NET 11 SDK on Windows. From the repository root, run these PowerShell commands.

```powershell
dotnet test Ripple.slnx -c Release
dotnet run --project Ripple -c Release
```

To produce the single-file executable, run

```powershell
dotnet publish Ripple/Ripple.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o publish
```

## How it works

[NAudio.Wasapi](https://www.nuget.org/packages/NAudio.Wasapi/3.4.0) supplies the Windows WASAPI loopback stream. Ripple uses a rolling 2,048-frame window, a Hann taper and one complex FFT for both stereo channels. Each bar shows the strongest frequency in its band, from bass on the left to treble on the right. Smoothing lets bars rise quickly and decay gradually.

The WPF view reuses its brushes and audio buffers. When the bars settle, the animation timer stops until new sound arrives. The preview above uses generated tones.
