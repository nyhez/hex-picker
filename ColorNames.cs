using System;
using System.Drawing;

namespace HexPicker
{
    /// <summary>Describes a colour in everyday words, such as "Dark blue" or "Light grayish green".</summary>
    internal static class ColorNames
    {
        public static string Describe(Color c)
        {
            string name = Name(c);
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        // Works in OKLCH, where equal steps look equal to the eye. In HSL, pure yellow and pure blue
        // count as equally light, so "light" and "dark" would come out wrong.
        private static string Name(Color color)
        {
            ToOklch(color, out double l, out double c, out double h);

            if (c < (l > 0.85 ? 0.012 : 0.02))
                return l > 0.975 ? "white" : l > 0.78 ? "light gray" : l > 0.48 ? "gray" : l > 0.22 ? "dark gray" : "black";
            if (l < 0.17) return "black";

            // Browns and beiges are not hues of their own: they are dark or muted oranges and yellows.
            if (h >= 28 && h < 42 && l < 0.45 && c < 0.08) return l < 0.38 ? "dark brown" : "brown";
            if (h >= 95 && h < 116 && l > 0.90 && c < 0.05) return "beige";
            if (h >= 42 && h < 100)
            {
                if (c < 0.075 && l > 0.85) return "beige";
                if (l < 0.62 && h < 95) return l < 0.38 ? "dark brown" : "brown";
                if (c < 0.09 && l <= 0.85) return "light brown";
            }
            if (h >= 95 && h < 133 && l < 0.65 && c >= 0.045) return l < 0.42 ? "dark olive" : "olive";

            string hue;
            double dark, light, vivid = 1; // from "vivid" up, a colour is bright by nature and not "light"
            if (h < 12 || h >= 345) { hue = "pink"; dark = 0.58; light = 0.80; if (l < 0.42) { hue = "red"; dark = 1; } }
            else if (h < 42) { hue = "red"; dark = 0.50; light = 2; if (l > 0.72) { hue = "pink"; light = 0.85; } }
            else if (h < 78) { hue = "orange"; dark = 0.62; light = 0.82; vivid = 0.14; }
            else if (h < 116) { hue = "yellow"; dark = 0.78; light = 0.90; vivid = 0.15; }
            else if (h < 133 && c >= 0.045) { hue = "yellow-green"; dark = 0.60; light = 0.88; vivid = 0.19; }
            else if (h < 165 || (h < 175 && c < 0.045)) { hue = "green"; dark = 0.48; light = 0.80; vivid = 0.20; }
            else if (h < 215) { hue = l >= 0.80 && (c >= 0.045 || l > 0.9) ? "cyan" : "teal"; dark = 0.48; light = 0.80; vivid = 0.115; }
            else if (h < 285) { hue = "blue"; dark = 0.43; light = 0.72; }
            else if (h < 318) { hue = "purple"; dark = 0.38; light = 0.70; }
            else if (c > 0.2 && l > 0.52) { hue = "magenta"; dark = 0; light = 0.78; }
            else { hue = "purple"; dark = 0.38; light = 0.70; }

            string shade = l < dark ? "dark " : l > light && c < vivid ? "light " : "";
            return shade + (c < 0.045 && l < 0.88 ? "grayish " : "") + hue;
        }

        private static void ToOklch(Color color, out double l, out double c, out double h)
        {
            double Linear(int v) { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
            double Root(double x) => Math.Pow(x, 1 / 3.0);
            double r = Linear(color.R), g = Linear(color.G), b = Linear(color.B);
            double x1 = Root(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
            double x2 = Root(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
            double x3 = Root(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
            l = 0.2104542553 * x1 + 0.7936177850 * x2 - 0.0040720468 * x3;
            double A = 1.9779984951 * x1 - 2.4285922050 * x2 + 0.4505937099 * x3;
            double B = 0.0259040371 * x1 + 0.7827717662 * x2 - 0.8086757660 * x3;
            c = Math.Sqrt(A * A + B * B);
            h = (Math.Atan2(B, A) * 180 / Math.PI + 360) % 360;
        }
    }
}
