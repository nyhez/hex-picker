using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace HexPicker
{
    internal static class Program
    {
        /// <summary>Passed when Windows starts the program, so that it stays quietly in the tray.</summary>
        public const string StartupArg = "--startup";
        public static readonly int ShowMessage = Native.RegisterWindowMessage("HexPicker.Show");

        [STAThread]
        private static void Main(string[] args)
        {
            using (new Mutex(true, @"Local\HexPicker.SingleInstance", out bool isFirst))
            {
                if (!isFirst)
                {
                    // Already in the tray: have that copy open its window.
                    Native.AllowSetForegroundWindow(-1);
                    Native.PostMessage(Native.HWND_BROADCAST, ShowMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                Application.EnableVisualStyles();
                var wpf = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
                using (new TrayApp(wpf, openWindow: !args.Contains(StartupArg))) wpf.Run();
            }
        }
    }

    internal sealed class TrayApp : IDisposable, IApp
    {
        private const int PickId = 1, OpenId = 2, CancelId = 3;

        private sealed class MessageWindow : NativeWindow
        {
            public event Action<int> HotkeyPressed;
            public event Action ShowRequested;
            public MessageWindow() => CreateHandle(new CreateParams());
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == Native.WM_HOTKEY) HotkeyPressed?.Invoke(m.WParam.ToInt32());
                else if (m.Msg == Program.ShowMessage) ShowRequested?.Invoke();
                else base.WndProc(ref m);
            }
        }

        public Settings Settings { get; } = Settings.Load();
        private readonly MessageWindow _window = new MessageWindow();
        private readonly NotifyIcon _tray;
        private readonly Icon _smallIcon;
        private readonly TrayMenu _menu;
        private readonly Timer _pickDelay = new Timer { Interval = 250 };
        private readonly MainWindow _main;
        private readonly System.Windows.Application _wpf;
        private PickerOverlay _overlay;
        private CopiedNote _note;
        private bool _reopenAfterPick;

        public TrayApp(System.Windows.Application wpf, bool openWindow)
        {
            _wpf = wpf;
            using (Stream s = IconStream()) _smallIcon = new Icon(s, SystemInformation.SmallIconSize);
            System.Windows.Media.ImageSource windowIcon;
            using (Stream s = IconStream())
                windowIcon = System.Windows.Media.Imaging.BitmapFrame.Create(s, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            _main = new MainWindow(this, windowIcon);
            _menu = new TrayMenu(OpenWindow, () => _pickDelay.Start(), Quit);

            _tray = new NotifyIcon { Icon = _smallIcon, Visible = true };
            _tray.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) OpenWindow();
                else if (e.Button == MouseButtons.Right && _overlay == null) _menu.Popup();
            };
            // Let the menu or window fade out first, or it would be in the picture.
            _pickDelay.Tick += (s, e) => { _pickDelay.Stop(); if (_overlay == null) Pick(); };
            _window.HotkeyPressed += OnHotkey;
            _window.ShowRequested += OpenWindow;

            // If the program was moved or replaced, point the startup entry at this copy.
            try { if (Settings.StartsWithWindows) Settings.StartsWithWindows = true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException) { }

            string taken = null;
            if (!Settings.PickHotkey.Register(_window.Handle, PickId)) taken = Settings.PickHotkey.ToString();
            if (!Settings.OpenHotkey.IsNone && !Settings.OpenHotkey.Register(_window.Handle, OpenId)) taken = taken ?? Settings.OpenHotkey.ToString();
            UpdateTexts();
            if (taken != null) _main.ReportHotkeyProblem(Taken(taken));

            if (!openWindow && taken == null) return;
            // Once the message loop runs, so that the window comes to the front normally.
            var later = new Timer { Interval = 50 };
            later.Tick += (s, e) => { later.Dispose(); OpenWindow(); };
            later.Start();
        }

        private static string Taken(string keys) => keys + " is already used by Windows or another program. Try a different one.";

        private static Stream IconStream() => typeof(TrayApp).Assembly.GetManifestResourceStream("icon.ico");

        private void UpdateTexts()
        {
            _menu.SetKeys(Settings.OpenHotkey.ToString(), Settings.PickHotkey.ToString());
            _tray.Text = $"Hex Picker ({Settings.PickHotkey} to pick)";
        }

        private void OnHotkey(int id)
        {
            if (_overlay != null) _overlay.Close(); // pressing a hotkey again cancels
            else if (id == OpenId) OpenWindow();
            else if (id == PickId) Pick();
        }

        public void Quit() => _wpf.Shutdown();

        private void OpenWindow()
        {
            if (_overlay == null) _main.Open();
        }

        public void PickFromWindow()
        {
            _reopenAfterPick = true;
            _main.Vanish(); // it would cover part of the screen
            _pickDelay.Start();
        }

        private void Pick()
        {
            _pickDelay.Stop();
            bool reopen = _reopenAfterPick;
            _reopenAfterPick = false;
            if (_note != null && _note.IsVisible)
            {
                _note.Close();
                Native.WaitForRepaint();
            }

            IntPtr previous = Native.GetForegroundWindow();
            Color? picked = null;
            try
            {
                using (_overlay = new PickerOverlay())
                {
                    // System-wide while picking, so that Esc cancels even if another window has the keyboard.
                    Native.RegisterHotKey(_window.Handle, CancelId, 0, (uint)Keys.Escape);
                    _overlay.ShowDialog();
                    picked = _overlay.Picked;
                }
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException)
            {
                // For example when the screen is locked or a permission prompt has taken it over.
                _tray.ShowBalloonTip(4000, "Couldn't read the screen", e.Message, ToolTipIcon.Warning);
            }
            finally
            {
                Native.UnregisterHotKey(_window.Handle, CancelId);
                _overlay = null;
            }

            // Go back to the window the person was in, so that Ctrl+V works straight away.
            if (reopen) _main.Open();
            else if (previous != IntPtr.Zero) Native.SetForegroundWindow(previous);
            if (picked == null) return;

            bool copied = CopyText(Shapes.Hex(picked.Value, Settings.IncludeHash));
            Settings.AddRecent(picked.Value);
            Save();
            _main.ColorAdded();
            _note = new CopiedNote(picked.Value, Shapes.Hex(picked.Value, Settings.IncludeHash), copied);
            _note.Show();
        }

        public bool CopyText(string text)
        {
            try
            {
                Clipboard.SetDataObject(text, true, 10, 50);
                return true;
            }
            catch (ExternalException) { return false; } // another program is holding the clipboard
        }

        public void PauseHotkeys(bool pause)
        {
            Native.UnregisterHotKey(_window.Handle, PickId);
            Native.UnregisterHotKey(_window.Handle, OpenId);
            if (pause) return;
            Settings.PickHotkey.Register(_window.Handle, PickId);
            if (!Settings.OpenHotkey.IsNone) Settings.OpenHotkey.Register(_window.Handle, OpenId);
        }

        public string ChangeHotkey(bool forPicking, Hotkey hotkey)
        {
            Hotkey current = forPicking ? Settings.PickHotkey : Settings.OpenHotkey;
            Hotkey other = forPicking ? Settings.OpenHotkey : Settings.PickHotkey;
            int id = forPicking ? PickId : OpenId;
            if (!hotkey.IsNone)
            {
                if (!hotkey.IsUsable) return $"{hotkey} needs Ctrl, Alt or Win with it, or you couldn't type it anymore.";
                if (hotkey.Equals(other)) return $"{hotkey} is already your other hotkey here.";
            }

            Native.UnregisterHotKey(_window.Handle, id);
            if (!hotkey.IsNone && !hotkey.Register(_window.Handle, id))
            {
                if (!current.IsNone) current.Register(_window.Handle, id);
                return Taken(hotkey.ToString());
            }
            if (forPicking) Settings.PickHotkey = hotkey;
            else Settings.OpenHotkey = hotkey;
            UpdateTexts();
            Save();
            return null;
        }

        public void Save()
        {
            try { Settings.Save(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _tray.ShowBalloonTip(5000, "Couldn't save settings", e.Message, ToolTipIcon.Warning);
            }
        }

        public void Dispose()
        {
            Native.UnregisterHotKey(_window.Handle, PickId);
            Native.UnregisterHotKey(_window.Handle, OpenId);
            _window.DestroyHandle();
            _tray.Visible = false; // or the icon lingers until the mouse passes over it
            _tray.Dispose();
            _pickDelay.Dispose();
            _smallIcon.Dispose();
        }
    }
}
