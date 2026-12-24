using System.Drawing;

namespace HexPicker
{
    internal static class Shapes
    {
        public static string Hex(Color c, bool hash) => $"{(hash ? "#" : "")}{c.R:X2}{c.G:X2}{c.B:X2}";
    }
}
