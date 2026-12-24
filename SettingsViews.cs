using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Keys = System.Windows.Forms.Keys;

namespace HexPicker
{
    internal sealed class ToggleRow : Pressable
    {
        private readonly SolidColorBrush _track = Ui.Brush(Ui.Field), _knob = Ui.Brush(Ui.Soft);
        private readonly TranslateTransform _slide = new TranslateTransform();
        private bool _on;
        public event Action<bool> Toggled;

        public ToggleRow(string text) : base(Colors.Transparent, Colors.Transparent, 8, text)
        {
            Height = 34;
            DipTo = 0.985;
            var knob = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Background = _knob, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3, 0, 0, 0), RenderTransform = _slide };
            var track = new Border { Width = 40, Height = 22, CornerRadius = new CornerRadius(11), Background = _track, BorderBrush = Ui.Brush(Ui.Raised), BorderThickness = new Thickness(1), Child = knob };
            DockPanel.SetDock(track, Dock.Right);
            Child = new DockPanel { Children = { track, Ui.Label(text, 13, Ui.Text) } };
            Click += () => { On = !On; Toggled?.Invoke(On); };
        }

        public bool On
        {
            get => _on;
            set
            {
                _on = value;
                _slide.To(TranslateTransform.XProperty, value ? 18 : 0, 260, Ui.Spring);
                _track.To(value ? Ui.Text : Ui.Field, 200);
                _knob.To(value ? Ui.Pane : Ui.Soft, 200);
            }
        }
    }

    /// <summary>Shows a hotkey as key caps. Click it, then press a new combination.</summary>
    internal sealed class HotkeyField : Pressable
    {
        private readonly StackPanel _caps = new StackPanel { Orientation = Orientation.Horizontal };
        private readonly bool _canClear;
        private Hotkey _value;
        public bool Listening { get; private set; }

        public event Action ListeningChanged;
        public event Action<Hotkey> Captured;

        public HotkeyField(string name, bool canClear) : base(Ui.Field, Ui.FieldHover, 10, name)
        {
            _canClear = canClear;
            Height = 36;
            DipTo = 0.98;
            // Long combinations shrink to fit instead of being cut off.
            Child = new Viewbox { Child = _caps, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(6, 0, 6, 0) };
            Click += () => Listen(!Listening);
        }

        public bool CanClear => _canClear;
        protected override bool RingStays => Listening;

        public Hotkey Value
        {
            get => _value;
            set { _value = value; Draw(value, true); }
        }

        private void Draw(Hotkey hotkey, bool pop)
        {
            _caps.Children.Clear();
            List<string> parts = hotkey.Parts();
            foreach (string part in parts)
            {
                var cap = new Border
                {
                    Background = Ui.Brush(Ui.Raised),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(8, 2, 8, 3),
                    Margin = new Thickness(2, 0, 2, 0),
                    MinWidth = 25,
                    Child = new TextBlock { Text = part, FontSize = 12.5, Foreground = Ui.Brush(Ui.Text), HorizontalAlignment = HorizontalAlignment.Center },
                };
                _caps.Children.Add(cap);
                if (pop) cap.From(OpacityProperty, 0, 1, 180, null, _caps.Children.Count * 30);
            }
            if (Listening || parts.Count == 0) _caps.Children.Add(Ui.Label(!Listening ? "Not set" : parts.Count == 0 ? "Press keys…" : " …", 13, Ui.Soft));
        }

        private void Listen(bool on)
        {
            if (Listening == on) return;
            Listening = on;
            Ring(on ? Ui.Accent : Colors.Transparent);
            Draw(on ? default : _value, !on);
            ListeningChanged?.Invoke();
        }

        public void StopListening() => Listen(false);

        private static uint CurrentMods()
        {
            uint m = 0;
            ModifierKeys held = Keyboard.Modifiers;
            if ((held & ModifierKeys.Control) != 0) m |= Native.MOD_CONTROL;
            if ((held & ModifierKeys.Alt) != 0) m |= Native.MOD_ALT;
            if ((held & ModifierKeys.Shift) != 0) m |= Native.MOD_SHIFT;
            if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) m |= Native.MOD_WIN;
            return m;
        }

        private static Keys RealKey(KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key == Key.DeadCharProcessed ? e.DeadCharProcessedKey : e.Key;
            return (Keys)KeyInterop.VirtualKeyFromKey(k);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (!Listening) return;
            Keys key = RealKey(e);
            uint mods = CurrentMods();
            if ((mods & ~Native.MOD_SHIFT) == 0 && key == Keys.Tab) { Listen(false); return; }
            e.Handled = true;
            if (e.IsRepeat) return;
            if (mods == 0 && key == Keys.Escape) Listen(false);
            else if (mods == 0 && _canClear && (key == Keys.Back || key == Keys.Delete)) Take(Keys.None, 0);
            else if (Hotkey.IsModifier(key)) Draw(new Hotkey { Mods = mods }, false);
            else Take(key, mods);
        }

        protected override void OnPreviewKeyUp(KeyEventArgs e)
        {
            base.OnPreviewKeyUp(e);
            if (!Listening) return;
            e.Handled = true;
            // Windows only reports Print Screen when it is released.
            if (RealKey(e) == Keys.PrintScreen) Take(Keys.PrintScreen, CurrentMods());
            else Draw(new Hotkey { Mods = CurrentMods() }, false);
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            Listen(false);
            base.OnLostKeyboardFocus(e);
        }

        private void Take(Keys key, uint mods)
        {
            Listen(false); // first, so that the app's own hotkeys are back before the new one is tried
            Captured?.Invoke(new Hotkey { Mods = mods, Key = key });
        }
    }
}
