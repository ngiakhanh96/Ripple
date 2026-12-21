using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Ripple;

/// <summary>Floating desktop spectrum for the Windows playback mix.</summary>
public partial class MainWindow : Window
{
    private readonly Playback playback;
    private readonly DispatcherTimer timer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
    private bool transparent;
    private int palette;
    private string? error;

    /// <summary>Creates the view and defers audio startup until it is loaded.</summary>
    public MainWindow()
    {
        InitializeComponent();
        playback = new Playback(Dispatcher, Wake, ConnectionChanged);
        Graph.Levels = playback.Spectrum.Levels;
        ApplyPalette();
        Loaded += (_, _) => playback.Start();
        Closed += (_, _) => { timer.Stop(); playback.Dispose(); };
        MouseEnter += (_, _) => UpdateControls();
        MouseLeave += (_, _) => UpdateControls();
        timer.Tick += (_, _) =>
        {
            if (!playback.Advance())
            {
                timer.Stop();
                UpdateStatus();
            }
            Graph.InvalidateVisual();
        };
    }

    private void Wake()
    {
        timer.Start();
        UpdateStatus();
    }

    private void ConnectionChanged(string? message)
    {
        error = message;
        UpdateStatus();
        UpdateControls();
    }

    private void UpdateStatus()
    {
        Status.ToolTip = error;
        Status.Text = error != null ? "Retrying audio" : timer.IsEnabled ? "System audio" : "Waiting for audio";
        Dot.Fill = error != null ? Brushes.Orange : timer.IsEnabled ? Brushes.MediumSpringGreen : Brushes.LightSlateGray;
    }

    private void ApplyPalette() => Mark.Stroke = Swatch.Fill = Graph.SetPalette(palette);

    private void UpdateControls()
    {
        bool hide = transparent && !IsMouseOver && error == null;
        Header.Visibility = Grip.Visibility = hide ? Visibility.Hidden : Visibility.Visible;
        Header.Background = transparent ? new SolidColorBrush(Color.FromArgb(235, 19, 22, 38)) : null;
        Card.Visibility = transparent ? Visibility.Hidden : Visibility.Visible;
        Graph.Margin = transparent ? new Thickness(21, 9, 21, 9) : new Thickness(21, 49, 21, 16);
        Overlay.Foreground = transparent ? Brushes.Aquamarine : Brushes.LightGray;
        Pin.Foreground = Topmost ? Brushes.Aquamarine : Brushes.LightGray;
    }

    private void MoveWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) ToggleOverlay(sender, e);
        else if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void Resize(object sender, DragDeltaEventArgs e)
    {
        Width = Math.Max(MinWidth, Width + e.HorizontalChange);
        Height = Math.Max(MinHeight, Height + e.VerticalChange);
    }

    private void ToggleOverlay(object sender, RoutedEventArgs e)
    {
        transparent = !transparent;
        UpdateControls();
    }

    private void TogglePin(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        UpdateControls();
    }

    private void ChangePalette(object sender, RoutedEventArgs e)
    {
        palette++;
        ApplyPalette();
    }

    private void Exit(object sender, RoutedEventArgs e) => Close();

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.IsRepeat) return;
        switch (e.Key)
        {
            case Key.Escape: Close(); break;
            case Key.C: ChangePalette(sender, e); break;
            case Key.T: ToggleOverlay(sender, e); break;
            case Key.P: TogglePin(sender, e); break;
        }
    }
}
