using System.Windows;
using System.Windows.Media;

namespace Ripple;

internal sealed class Bars : FrameworkElement
{
    private static readonly string[][] Palettes =
    [
        ["#4FF1D5", "#51BCFF", "#9187FF", "#DE84FF", "#FF94A1"],
        ["#FFD483", "#FF9868", "#FF6481", "#EF6ABD", "#B897FF"],
        ["#AFFFAA", "#46FFCE", "#42E8F9", "#5BABFF", "#A9ADFF"]
    ];

    private readonly SolidColorBrush[] colors = new SolidColorBrush[Spectrum.Bands];
    private readonly SolidColorBrush[] halos = new SolidColorBrush[Spectrum.Bands];
    internal float[]? Levels { get; set; }

    internal Brush SetPalette(int index)
    {
        var stops = Palettes[index % Palettes.Length]
            .Select(hex => (Color)ColorConverter.ConvertFromString(hex)).ToArray();
        var gradient = new LinearGradientBrush { EndPoint = new Point(1, 0) };
        for (int i = 0; i < stops.Length; i++)
            gradient.GradientStops.Add(new GradientStop(stops[i], (double)i / (stops.Length - 1)));
        gradient.Freeze();

        for (int i = 0; i < colors.Length; i++)
        {
            double pos = (double)i * (stops.Length - 1) / (colors.Length - 1);
            int j = Math.Min((int)pos, stops.Length - 2);
            var a = stops[j];
            var b = stops[j + 1];
            byte Mix(byte x, byte y) => (byte)(x + (y - x) * (pos - j));
            var color = Color.FromRgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
            colors[i] = new SolidColorBrush(color);
            colors[i].Freeze();
            color.A = 18;
            halos[i] = new SolidColorBrush(color);
            halos[i].Freeze();
        }
        InvalidateVisual();
        return gradient;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (Levels is null) return;
        double step = ActualWidth / colors.Length;
        double width = Math.Min(12, step * .64);
        double center = ActualHeight / 2;
        for (int i = 0; i < colors.Length; i++)
        {
            double x = (i + .5) * step;
            double h = width + Levels[i] * Math.Max(0, ActualHeight - width);
            if (Levels[i] > .02)
                dc.DrawRoundedRectangle(halos[i], null,
                    new Rect(x - step * .5, center - h / 2 - 4, step, h + 8), step / 2, step / 2);
            dc.DrawRoundedRectangle(colors[i], null,
                new Rect(x - width / 2, center - h / 2, width, h), width / 2, width / 2);
        }
    }
}
