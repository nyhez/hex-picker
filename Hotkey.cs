using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HexPicker
{
    /// <summary>A key plus modifiers, such as Ctrl+Alt+C.</summary>
    internal struct Hotkey
    {
        public uint Mods;
        public Keys Key;

        public static readonly Hotkey Default = new Hotkey { Mods = Native.MOD_CONTROL | Native.MOD_ALT, Key = Keys.C };

        public bool IsNone => Key == Keys.None;

        public static bool IsModifier(Keys k) =>
            k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin ||
            (k >= Keys.LShiftKey && k <= Keys.RMenu) || k == Keys.None;

        /// <summary>A bare letter as a global hotkey would make that letter impossible to type.</summary>
        public bool IsUsable
        {
            get
            {
                if (IsModifier(Key)) return false;
                if ((Mods & ~Native.MOD_SHIFT) != 0) return true;
                return (Key >= Keys.F1 && Key <= Keys.F24) || Key == Keys.PrintScreen || Key == Keys.Pause || Key == Keys.Scroll;
            }
        }

        /// <summary>Registers the hotkey system-wide. False means that Windows or another program has it.</summary>
        public bool Register(IntPtr window, int id) =>
            Native.RegisterHotKey(window, id, Mods | Native.MOD_NOREPEAT, (uint)Key);

        public string Serialize() => $"{Mods},{(int)Key}";

        public static bool TryParse(string text, out Hotkey hotkey)
        {
            hotkey = default;
            string[] parts = (text ?? "").Split(',');
            if (parts.Length != 2 || !uint.TryParse(parts[0], out uint mods) || !int.TryParse(parts[1], out int key)) return false;
            if (mods > 15 || key <= 0 || key > 254) return false;
            hotkey = new Hotkey { Mods = mods, Key = (Keys)key };
            return hotkey.IsUsable;
        }

        /// <summary>The keys as separate names, in the order people say them.</summary>
        public List<string> Parts()
        {
            List<string> parts = ModifierParts(Mods);
            if (!IsModifier(Key)) parts.Add(KeyName(Key));
            return parts;
        }

        private static List<string> ModifierParts(uint mods)
        {
            var parts = new List<string>();
            if ((mods & Native.MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((mods & Native.MOD_ALT) != 0) parts.Add("Alt");
            if ((mods & Native.MOD_SHIFT) != 0) parts.Add("Shift");
            if ((mods & Native.MOD_WIN) != 0) parts.Add("Win");
            return parts;
        }

        public override string ToString() => string.Join("+", Parts());

        private static string KeyName(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return ((char)k).ToString();
            switch (k)
            {
                case Keys.Oemtilde: return "`";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "=";
                case Keys.OemOpenBrackets: return "[";
                case Keys.OemCloseBrackets: return "]";
                case Keys.OemPipe: return "\\";
                case Keys.OemSemicolon: return ";";
                case Keys.OemQuotes: return "'";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemQuestion: return "/";
                case Keys.PrintScreen: return "Print Screen";
                case Keys.PageDown: return "Page Down";
                case Keys.PageUp: return "Page Up";
                case Keys.Return: return "Enter";
                case Keys.Back: return "Backspace";
                case Keys.Scroll: return "Scroll Lock";
                default: return k.ToString();
            }
        }
    }
}
