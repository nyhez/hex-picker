using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HexPicker
{
    /// <summary>Settings, kept in %APPDATA%\HexPicker\settings.ini.</summary>
    internal sealed class Settings
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "HexPicker";
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HexPicker", "settings.ini");

        public const int MaxRecent = 24, MaxFavorites = 24;

        public Hotkey PickHotkey = Hotkey.Default;
        public Hotkey OpenHotkey; // none until the person sets one
        public bool IncludeHash = true;
        public bool AlwaysOnTop;
        public bool QuitOnClose; // otherwise closing the window leaves the program in the tray
        public readonly List<Color> Recent = new List<Color>(); // newest first

        public readonly List<Color> Favorites = new List<Color>(); // in the order they were added, so they stay put

        public bool IsFavorite(Color c) => Favorites.Any(f => f.ToArgb() == c.ToArgb());

        /// <summary>Adds or removes a favourite. False means that there is no room for another.</summary>
        public bool ToggleFavorite(Color c)
        {
            if (Favorites.RemoveAll(f => f.ToArgb() == c.ToArgb()) > 0) return true;
            if (Favorites.Count >= MaxFavorites) return false;
            Favorites.Add(c);
            return true;
        }

        /// <summary>Puts a colour at the front of the list; picking it again moves it there.</summary>
        public void AddRecent(Color c)
        {
            Recent.RemoveAll(r => r.ToArgb() == c.ToArgb());
            Recent.Insert(0, c);
            if (Recent.Count > MaxRecent) Recent.RemoveRange(MaxRecent, Recent.Count - MaxRecent);
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int eq = line.IndexOf('=');
                    if (eq < 0) continue;
                    string value = line.Substring(eq + 1).Trim();
                    switch (line.Substring(0, eq).Trim())
                    {
                        case "pickHotkey": if (Hotkey.TryParse(value, out Hotkey pick)) s.PickHotkey = pick; break;
                        case "openHotkey": if (Hotkey.TryParse(value, out Hotkey open)) s.OpenHotkey = open; break;
                        case "includeHash": if (bool.TryParse(value, out bool b)) s.IncludeHash = b; break;
                        case "alwaysOnTop": if (bool.TryParse(value, out bool top)) s.AlwaysOnTop = top; break;
                        case "quitOnClose": if (bool.TryParse(value, out bool quit)) s.QuitOnClose = quit; break;
                        case "recent": ReadColors(value, s.Recent, MaxRecent); break;
                        case "favorites": ReadColors(value, s.Favorites, MaxFavorites); break;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return s;
        }

        private static void ReadColors(string value, List<Color> into, int max)
        {
            foreach (string hex in value.Split(','))
                if (hex.Length == 6 && int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb) && into.Count < max)
                    into.Add(Color.FromArgb(rgb | unchecked((int)0xFF000000)));
        }

        private static string WriteColors(List<Color> colors) => string.Join(",", colors.Select(c => Shapes.Hex(c, false)));

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            // Written beside the old file and then swapped in, so a crash or power cut can't lose the favourites.
            string fresh = FilePath + ".new";
            File.WriteAllLines(fresh, new[]
            {
                "pickHotkey=" + PickHotkey.Serialize(),
                "openHotkey=" + OpenHotkey.Serialize(),
                "includeHash=" + IncludeHash,
                "alwaysOnTop=" + AlwaysOnTop,
                "quitOnClose=" + QuitOnClose,
                "favorites=" + WriteColors(Favorites),
                "recent=" + WriteColors(Recent),
            });
            if (File.Exists(FilePath)) File.Replace(fresh, FilePath, null);
            else File.Move(fresh, FilePath);
        }

        public static bool StartsWithWindows
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return key?.GetValue(RunName) != null;
            }
            set
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) key.SetValue(RunName, "\"" + Application.ExecutablePath + "\" " + Program.StartupArg);
                    else key.DeleteValue(RunName, false);
                }
            }
        }
    }
}
