using System.Windows;
using System.Windows.Media;

namespace Ripple;

internal sealed class Palette
{
    internal static readonly Palette[] All =
    [
        new("Aurora", "#4FF1D5", "#51BCFF", "#9187FF", "#DE84FF", "#FF94A1"),
        new("Sunset", "#FFD483", "#FF9868", "#FF6481", "#EF6ABD", "#B897FF"),
        new("Lagoon", "#AFFFAA", "#46FFCE", "#42E8F9", "#5BABFF", "#A9ADFF"),
        new("Rainbow", "#FF5B78", "#FFA23C", "#FFE862", "#66F987", "#42EAF9", "#658DFF", "#CE77FF"),
        new("Ember", "#FF365B", "#FF612B", "#FF9C35", "#FFD353", "#FFF0B6"),
        new("Sakura", "#FF7BAF", "#FFA8CF", "#FFE0E8", "#F4BFFF", "#CE90FF"),
        new("Voltage", "#825BFF", "#CC42FF", "#FF37B8", "#FF4D75", "#FF895A"),
        new("Glacier", "#5489FF", "#42BCFF", "#6DE7FF", "#C1F8FF", "#FFFFFF"),
        new("Citrus", "#24E6AA", "#73F555", "#DEFF50", "#FFE558", "#FFA441"),
        new("Amethyst", "#7276FF", "#A389FF", "#E2C7FF", "#BE7AFF", "#8759FF"),
        new("Honey", "#FF9E36", "#FFCB52", "#FFF2AF", "#FFD064", "#FFAA31"),
        new("Moonlight", "#91A1C2", "#D2DDF0", "#FFFFFF", "#D2DDF0", "#91A1C2")
    ];

    internal string Name { get; }
    internal LinearGradientBrush Gradient { get; }

    private Palette(string name, params string[] hex)
    {
        Name = name;
        Gradient = new LinearGradientBrush { EndPoint = new Point(1, 0) };
        for (int i = 0; i < hex.Length; i++)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex[i]);
            Gradient.GradientStops.Add(new GradientStop(color, (double)i / (hex.Length - 1)));
        }
        Gradient.Freeze();
    }
}
