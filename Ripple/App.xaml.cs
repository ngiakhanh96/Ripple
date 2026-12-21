using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Ripple;

/// <summary>Starts the desktop widget.</summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // This small translucent window needs no dedicated GPU surfaces.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        base.OnStartup(e);
    }
}
