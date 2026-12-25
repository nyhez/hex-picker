using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace HexPicker
{
    /// <summary>Names a colour twice: specifically, such as "Navy blue", and plainly, such as "Dark blue".</summary>
    internal static class ColorNames
    {
        private struct Entry
        {
            public string Name;
            public double L, A, B;
        }

        private static readonly List<Entry> Known = ReadNames();

        /// <summary>The closest well-known name, such as "Dusty rose".</summary>
        public static string Specific(Color c)
        {
            ToOklab(c, out double l, out double a, out double b);
            string best = null;
            double least = double.MaxValue;
            foreach (Entry e in Known)
            {
                // Differences in hue and saturation count double: people name a colour by those first.
                double dl = e.L - l, da = (e.A - a) * 2, db = (e.B - b) * 2, distance = dl * dl + da * da + db * db;
                if (distance >= least) continue;
                least = distance;
                best = e.Name;
            }
            return best;
        }

        private static List<Entry> ReadNames()
        {
            var list = new List<Entry>();
            foreach (string item in Names.Split('|'))
            {
                int rgb = int.Parse(item.Substring(0, 6), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                ToOklab(Color.FromArgb(rgb), out double l, out double a, out double b);
                list.Add(new Entry { Name = item.Substring(7), L = l, A = a, B = b });
            }
            return list;
        }

        /// <summary>A plain description, such as "Dark blue" or "Light grayish green".</summary>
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
            ToOklab(color, out l, out double a, out double b);
            c = Math.Sqrt(a * a + b * b);
            h = (Math.Atan2(b, a) * 180 / Math.PI + 360) % 360;
        }

        private static void ToOklab(Color color, out double lightness, out double greenRed, out double blueYellow)
        {
            double Linear(int v) { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
            double Root(double x) => Math.Pow(x, 1 / 3.0);
            double r = Linear(color.R), g = Linear(color.G), b = Linear(color.B);
            double x1 = Root(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
            double x2 = Root(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
            double x3 = Root(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
            lightness = 0.2104542553 * x1 + 0.7936177850 * x2 - 0.0040720468 * x3;
            greenRed = 1.9779984951 * x1 - 2.4285922050 * x2 + 0.4505937099 * x3;
            blueYellow = 0.0259040371 * x1 + 0.7827717662 * x2 - 0.8086757660 * x3;
        }

        private const string Names =
            "FFFFFF White|FAF9F8 Snow|FFFFF0 Ivory|FFF8DC Cream|F0EBE0 Pearl|F0EAD6 Eggshell|EDEAE0 Alabaster|FAF0E6 Linen|" +
            "E3DAC9 Bone|F6F7FC Ghost white|E5E4E2 Platinum|D9D9D9 Pale gray|C0C0C0 Silver|B2B5B0 Ash gray|A3A3A3 Dove gray|" +
            "808080 Medium gray|71797E Steel gray|928E85 Stone gray|708090 Slate gray|8C92AC Cool gray|636363 Dim gray|" +
            "52575C Iron gray|36454F Charcoal|414347 Graphite|2A3439 Gunmetal|35383A Onyx|232323 Jet black|1C1C1E Ebony|" +
            "000000 Black|0E0F14 Midnight black|8B7E74 Taupe|A39B93 Warm gray|CBD2D6 Mist gray|FF0000 Red|FF2400 Scarlet|" +
            "DC143C Crimson|C8102E Cherry red|9B111E Ruby red|B03A2E Brick red|CE2029 Fire engine red|FF6347 Tomato red|" +
            "FF4F4F Coral red|B7410E Rust|8B0000 Deep red|6B0F1A Maroon|800020 Burgundy|722F37 Wine red|4A0404 Oxblood|" +
            "73222E Garnet|5C1F14 Mahogany|9F1D45 Cranberry|C8694B Terracotta|CD5C5C Indian red|E34234 Vermilion|92000A Sangria|" +
            "2E0A10 Black cherry|922B21 Auburn|FC5A6E Watermelon|B5494C Dusty red|FFC0CB Pink|FF69B4 Hot pink|FF1493 Deep pink|" +
            "F4C2C2 Blush pink|F8C8DC Baby pink|FF5C8A Rose|C21E56 Rose red|C08081 Dusty rose|D8A1A6 Dusty pink|A8616A Old rose|" +
            "FA8072 Salmon|FFA88F Soft salmon|FF7F50 Coral|FFCBA4 Peach|FC8EAC Flamingo pink|FF85C8 Bubblegum pink|" +
            "FF99C2 Carnation pink|D21F69 Raspberry|CC338B Magenta pink|C77398 Mauve pink|A73A74 Mulberry|FFE4E1 Shell pink|" +
            "65000B Rosewood|905D5D Rose taupe|FBD5E8 Lavender pink|FF44CC Neon pink|E0459B Fuchsia pink|8A1E4F Berry|" +
            "FF9500 Orange|FF7A00 Bright orange|E06C00 Deep orange|C65102 Burnt orange|F28500 Tangerine|FF7518 Pumpkin|" +
            "FFBF00 Amber|FBC08A Apricot|EAA221 Marigold|E8A317 Honey|CC7722 Ochre|B87333 Copper|CD7F32 Bronze|FFA562 Cantaloupe|" +
            "FFD9A8 Papaya|E8430C Blood orange|EC5800 Persimmon|FFB077 Peach orange|E28B0A Golden orange|FFFF00 Yellow|" +
            "FFF44F Lemon yellow|FFD000 Golden yellow|E6B422 Gold|FFC83D Sunflower yellow|FFEF80 Canary yellow|" +
            "D9A82B Mustard yellow|B8860B Dark goldenrod|F4C430 Saffron|FFF1A8 Butter yellow|FFFBC8 Pastel yellow|" +
            "E4D96F Straw yellow|C3B091 Khaki|A89F68 Dark khaki|F3E5AB Vanilla|F7E7CE Champagne|E7FF1F Neon yellow|" +
            "A67C1E Antique gold|B5A642 Brass|D6CF2A Citron|8B4513 Brown|5C3317 Chocolate brown|3B2217 Dark chocolate|" +
            "6F4E37 Coffee brown|2E1D16 Espresso|C68E4E Caramel|B5651D Cinnamon|954535 Chestnut|A0522D Sienna|635147 Umber|" +
            "5D432C Walnut brown|8E6B3A Hazel|C19A6B Camel|D2B48C Tan|E0CDA9 Sand|F0E4CB Beige|F5DEB3 Wheat|967259 Mocha|" +
            "E5AA70 Fawn|3D2B1F Bistre|704214 Sepia|7F6A45 Khaki brown|DAB989 Buff|BBA795 Mushroom|57431F Mud brown|008000 Green|" +
            "00E000 Bright green|32CD32 Lime green|39FF14 Neon green|BFFF00 Lime|228B22 Forest green|006400 Deep green|" +
            "2FB568 Emerald green|00A86B Jade green|4CBB17 Kelly green|5DA130 Grass green|6B7A2A Olive green|808000 Olive|" +
            "45481F Dark olive|7F8A4D Moss green|4B5320 Army green|9CAF88 Sage green|C5D0B3 Pale sage|98FFB3 Mint green|" +
            "D3F8DF Pale mint|8FE3C0 Seafoam green|2E8B57 Sea green|01594A Pine green|355E3B Hunter green|0B4A34 Bottle green|" +
            "93C572 Pistachio|8DB600 Apple green|A5F03C Chartreuse|D1E231 Pear|568203 Avocado|4F7942 Fern green|" +
            "009E60 Shamrock green|00FF7F Spring green|ACE1AF Celadon|C4F5B8 Pastel green|90EE90 Soft green|5F8D74 Eucalyptus|" +
            "A9BA9D Laurel green|9ACD32 Yellow-green|0BDA51 Malachite|0A2E20 Midnight green|1B3A20 Deep forest|D8F0C4 Tea green|" +
            "87A96B Asparagus|6B7A6E Gray-green|3A4A2C Dark moss|B9D0C6 Lichen|DDFB6A Lime yellow|008080 Teal|014D4E Deep teal|" +
            "40E0D0 Turquoise|00B8C4 Deep turquoise|B5F0EE Pale turquoise|00FFFF Aqua|00D5EE Cyan|7FFFD4 Aquamarine|" +
            "003638 Midnight teal|81D8D0 Tiffany blue|12A594 Persian green|2EC4B6 Bright teal|43B3AE Verdigris|0E8FA0 Lagoon|" +
            "5B9391 Dusty teal|D6F3FA Ice blue|DCFFFB Pale aqua|1F5C66 Petrol|008B9B Deep cyan|A3CCC8 Muted aqua|0000FF Blue|" +
            "3A5FE0 Royal blue|000080 Navy blue|0A1238 Dark navy|191970 Midnight blue|87CEEB Sky blue|00BFFF Deep sky blue|" +
            "ADD8E6 Soft blue|B5D9F7 Baby blue|C3DDEA Powder blue|6495ED Cornflower blue|1E90FF Dodger blue|007FFF Azure blue|" +
            "2D4BFF Electric blue|0047AB Cobalt blue|0F52BA Sapphire blue|4682B4 Steel blue|3B6796 Denim blue|6A7FA8 Slate blue|" +
            "8AA5C7 Dusty blue|5D8AA8 Air Force blue|1E98C8 Cerulean|0077BE Ocean blue|003153 Prussian blue|14284B Oxford blue|" +
            "5B6D83 Blue-gray|3A4554 Dark slate|1E2838 Ink blue|A6B1F5 Periwinkle|D6E6FA Pale blue|EDF5FE Alice blue|" +
            "2A1AC8 Ultramarine|3C3FA8 Indigo blue|3A86FF Bright blue|A7C4E0 Pastel blue|1C4E80 Marine blue|48617A Storm blue|" +
            "2563EB Vivid blue|800080 Purple|A020F0 Bright purple|8338EC Violet|6F00FF Electric violet|4B0082 Indigo|" +
            "36134F Deep purple|DCD0FF Lavender|EBE7FB Pale lavender|C8A2C8 Lilac|D9B0F0 Mauve|DA70D6 Orchid|8E4585 Plum|" +
            "4A1C40 Dark plum|533146 Eggplant|6F2DA8 Grape|9966CC Amethyst|9A84AB Heather|B79FDC Wisteria|D8BFD8 Thistle|" +
            "FF00FF Magenta|A3009A Deep magenta|702963 Byzantium|5B3A9E Royal purple|9370DB Medium purple|5F5478 Slate purple|" +
            "86607F Dusty purple|2A1436 Blackcurrant|5A3FD8 Violet blue|7363C7 Iris|E8B4E0 Pink lavender|CC2FCC Vivid orchid|" +
            "BC3BFF Neon purple|8C8CE8 Periwinkle purple|2A2430 Raisin black|4B4453 Aubergine gray";
    }
}
