using System;
using System.Drawing;

namespace HexPicker
{
    /// <summary>One way of writing a colour: what the row shows, and what a click copies.</summary>
    internal struct ColorValue
    {
        public string Label, Shown, Copied;
    }

    internal static class ColorFormats
    {
        public static readonly string[] Tabs = { "Color", ".NET", "CSS" };
        public const int RowsPerTab = 4;

        public static ColorValue[] For(int tab, Color c, bool hash)
        {
            int r = c.R, g = c.G, b = c.B;
            int hue = Round(c.GetHue()) % 360;
            int hslS = Round(c.GetSaturation() * 100), hslL = Round(c.GetBrightness() * 100);
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            int hsbS = max == 0 ? 0 : Round((max - min) * 100.0 / max), hsbB = Round(max * 100 / 255.0);
            string digits = Shapes.Hex(c, false);

            switch (tab)
            {
                case 1:
                    return new[]
                    {
                        Same("XAML", "#FF" + digits),
                        Same("ARGB", "0xFF" + digits),
                        Same("C#", $"Color.FromArgb({r}, {g}, {b})"),
                        Same("UNITY", $"new Color32({r}, {g}, {b}, 255)"),
                    };
                case 2:
                    return new[]
                    {
                        Same("HEX", "#" + digits.ToLowerInvariant()),
                        Same("RGB", $"rgb({r}, {g}, {b})"),
                        Same("HSL", $"hsl({hue}, {hslS}%, {hslL}%)"),
                        Same("HWB", $"hwb({hue} {Round(min * 100 / 255.0)}% {Round((255 - max) * 100 / 255.0)}%)"),
                    };
                default:
                    return new[]
                    {
                        Same("HEX", Shapes.Hex(c, hash)),
                        new ColorValue { Label = "RGB", Shown = $"{r}  {g}  {b}", Copied = $"{r}, {g}, {b}" },
                        new ColorValue { Label = "HSL", Shown = $"{hue}°  {hslS}%  {hslL}%", Copied = $"{hue}, {hslS}%, {hslL}%" },
                        new ColorValue { Label = "HSB", Shown = $"{hue}°  {hsbS}%  {hsbB}%", Copied = $"{hue}, {hsbS}%, {hsbB}%" },
                    };
            }
        }

        public const int ShadeCount = 7, BaseShade = 3;

        /// <summary>Three lighter steps, the colour itself, and three darker steps.</summary>
        public static Color[] Shades(Color c)
        {
            int max = Math.Max(c.R, Math.Max(c.G, c.B));
            // Brighten as far as the colour allows, then add white if that barely changed it.
            Color light = Scale(c, max == 0 ? 1 : Math.Min(1.125, 255.0 / max));
            if (max > 235 || max < 40) light = Mix(light, Color.White, 0.18);
            return new[] { Mix(light, Color.White, 0.6), Mix(light, Color.White, 0.32), light, c, Scale(c, 0.775), Scale(c, 0.6), Scale(c, 0.42) };
        }

        /// <summary>Near-black or white, whichever is easier to read on a colour.</summary>
        public static System.Windows.Media.Color InkOn(Color c)
        {
            double Linear(int v) { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
            double light = 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
            // White is favoured a little, as it reads better than the contrast formula says on mid tones.
            return light > 0.3 ? System.Windows.Media.Color.FromRgb(18, 19, 22) : System.Windows.Media.Colors.White;
        }

        private static int Round(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);
        private static Color Scale(Color c, double f) => Color.FromArgb(Round(c.R * f), Round(c.G * f), Round(c.B * f));
        private static Color Mix(Color a, Color b, double t) =>
            Color.FromArgb(Round(a.R + (b.R - a.R) * t), Round(a.G + (b.G - a.G) * t), Round(a.B + (b.B - a.B) * t));
        private static ColorValue Same(string label, string text) => new ColorValue { Label = label, Shown = text, Copied = text };
    }
}
