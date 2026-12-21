using System.Drawing;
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
    internal Color[] Colors { get; } = new Color[Spectrum.Bands];

    private Palette(string name, params string[] hex)
    {
        Name = name;
        var stops = Array.ConvertAll(hex, s => Color.FromArgb(255, Convert.ToInt32(s[1..3], 16),
            Convert.ToInt32(s[3..5], 16), Convert.ToInt32(s[5..7], 16)));
        for (int i = 0; i < Colors.Length; i++)
        {
            double pos = (double)i * (stops.Length - 1) / (Colors.Length - 1);
            int j = Math.Min((int)pos, stops.Length - 2);
            var a = stops[j];
            var b = stops[j + 1];
            byte Mix(byte x, byte y) => (byte)(x + (y - x) * (pos - j));
            Colors[i] = Color.FromArgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
        }
    }
}
