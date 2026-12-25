# Ripple

Ripple is a resizable .NET 11 Native AOT widget that turns Windows playback into a 72-band spectrum. It follows the default multimedia output, including headphones. All processing stays in memory. Ripple never uses the microphone or writes audio to disk.

![Ripple in its default colors with a synthetic audio signal](docs/preview.png)

## Run

On Windows 11 x64, open `Ripple.exe` and play music or a video through the default output. The executable includes the runtime. The header shows the output name from Windows Sound settings and updates when you switch devices. The indicator turns green when the app detects sound. The window title shows the full name even when the header shortens or hides it.

Drag the bars to move the window and use the lower-right corner to resize it. The window starts at 568 × 206 and shrinks to 220 × 84 in Windows display units.

| Control | Action |
| --- | --- |
| Double-click the bars or press **T** | Toggle a transparent background. |
| Click the transparent widget | Show the header until the pointer leaves or another window takes focus. |
| **C** or the color circle | Cycle through 12 palettes. Hold **Shift** to go backward. |
| Right-click the widget | Choose a palette or toggle **Start with Windows**. |
| **P** or the pin | Keep Ripple above other windows. |
| **Esc** or the close button | Quit and release the audio device. |

Shortcuts work while Ripple has focus. Transparent mode is a movable window and still receives mouse clicks. An amber dot means Ripple is retrying the audio connection. Check that an output device is connected. Apps routed to a different output will not appear in the mix.

## Preferences

Ripple remembers your screen position, window size, palette, transparency, and pin setting under `HKCU\Software\Ripple`. Changes are saved when you finish a drag or resize, or change a control. If a display is disconnected, Ripple fits the window onto an available screen the next time it opens.

Right-click Ripple and check **Start with Windows** to launch it when you sign in. Uncheck it to stop automatic launches. This uses the `Ripple` entry in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` for your account. If you move the executable, enable startup again from its new location. Ripple runs once per Windows session.

## Colors

![Ripple palettes from Aurora to Moonlight](docs/palettes.png)

## Build from source

Install the .NET 11 SDK and use Visual Studio Installer to add MSVC x64/x86 build tools and the Windows 11 SDK for native linking. From the repository root, run these PowerShell commands.

```powershell
dotnet test Ripple.slnx -c Release
dotnet run --project Ripple -c Release
```

Build the standalone Windows executable with

```powershell
dotnet publish Ripple/Ripple.csproj -c Release -r win-x64 -o publish/native
```

Copy `publish/native/Ripple.exe` to the desired location. The PDB file is optional and only needed for debugging.

## How it works

[NAudio.Wasapi](https://www.nuget.org/packages/NAudio.Wasapi/3.4.0) supplies the Windows WASAPI loopback stream. Ripple uses a rolling 2,048-frame window, a Hann taper and one complex FFT for both stereo channels. Each bar shows the strongest frequency in its band, from bass on the left to treble on the right. Smoothing lets bars rise quickly and decay gradually.

The Win32 window draws text at whole-pixel positions for the current display scale. In transparent mode, Ripple loads the header graphics when you first reveal the controls. It draws the bars directly into the window bitmap and sends Windows the rectangle covering the changed bars. Each bar accumulates tiny changes until it moves a quarter pixel or settles at zero.

Ripple requests a 24 ms timer during active animation. After 12 frames with less than half a pixel of movement per frame, it switches to 40 ms. A one-pixel movement restores the faster rate. When playback stops and the bars settle, the timer shuts off until new sound arrives. The preview above uses generated tones.

## License

Ripple is available under the [MIT License](LICENSE).
