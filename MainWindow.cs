using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DColor = System.Drawing.Color;
using Forms = System.Windows.Forms;

namespace HexPicker
{
    /// <summary>What the window needs from the app that owns it.</summary>
    internal interface IApp
    {
        Settings Settings { get; }
        void PickFromWindow();
        bool CopyText(string text);
        /// <summary>Applies a hotkey and saves it. Returns what went wrong, or null.</summary>
        string ChangeHotkey(bool forPicking, Hotkey hotkey);
        void PauseHotkeys(bool pause);
        void Save();
        void Quit();
    }

    /// <summary>
    /// The window behind the tray icon. The current colour fills the top; below it are its shades,
    /// formats, the favourites and the recent colours, or the settings. Changes apply at once; closing only
    /// hides it, unless the person chose to quit instead.
    /// </summary>
    internal sealed class MainWindow : Window
    {
        private const double W = 376, H = 596, HeroHeight = 152, Pad = 20, PageWidth = W - Pad * 2, Radius = 20;

        private readonly IApp _app;
        private readonly Border _panel;
        private readonly Hero _hero = new Hero(W, HeroHeight, Radius);
        private readonly IconButton _gear, _minimize, _close, _pick;
        private readonly SwatchGrid _favorites = new SwatchGrid("Favorite colors", PageWidth), _recent = new SwatchGrid("Recent colors", PageWidth);
        private readonly StarButton _star;
        private readonly TextBlock _favoritesHint = Ui.Label("Star a color to keep it here", 12, Ui.Soft);
        private readonly ShadeRamp _shades = new ShadeRamp(PageWidth, 34);
        private readonly Segments _formats = new Segments(ColorFormats.Tabs, PageWidth, 34);
        private readonly ValueRow[] _rows = new ValueRow[ColorFormats.RowsPerTab];
        private readonly HotkeyField _pickKey = new HotkeyField("Hotkey to pick a color", false), _openKey = new HotkeyField("Hotkey to open this window", true);
        private readonly TextBlock _keyInfo = Ui.Label("", 12, Ui.Soft);
        private readonly ToggleRow _hash = new ToggleRow("Include the # when copying"), _onTop = new ToggleRow("Always on top"), _quit = new ToggleRow("Quit when closed"), _startup = new ToggleRow("Start with Windows");
        private readonly Pressable _clear;
        private readonly Canvas _colorPage, _settingsPage;

        private DColor? _color;
        private bool _inSettings, _closing, _vanished;

        public MainWindow(IApp app, ImageSource icon)
        {
            _app = app;
            Title = "Hex Picker";
            Icon = icon;
            Width = W + Ui.Shadow * 2;
            Height = H + Ui.Shadow * 2;

            // On the colour
            _gear = new IconButton(Ui.Gear, "Settings", _hero.Ink, 36, 18);
            _minimize = new IconButton(Ui.Dash, "Minimize", _hero.Ink, 36, 18);
            _close = new IconButton(Ui.Cross, "", _hero.Ink, 36, 18);
            _star = new StarButton(_hero.Ink);
            _star.Click += () => { if (_color.HasValue) ToggleFavorite(_color.Value); };
            _pick = new IconButton(Ui.Pipette, "Pick a color", Ui.Brush(Ui.Pane), 60, 25) { HoverScale = 1.07 };
            _pick.SetFill(Colors.White, Colors.White);
            _pick.Click += _app.PickFromWindow;
            _minimize.Click += Minimize;
            _close.Click += Dismiss;
            _gear.Click += () => ShowPage(!_inSettings);

            // Colour page
            _colorPage = new Canvas { Width = PageWidth, Height = H - HeroHeight };
            Place(_colorPage, _shades, 0, 18);
            Place(_colorPage, _formats, 0, 62);
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i] = new ValueRow { Width = PageWidth };
                _rows[i].Chosen += _app.CopyText;
                Place(_colorPage, _rows[i], 0, 104 + i * 37);
            }
            Place(_colorPage, Ui.Label("Favorites", 13, Ui.Soft, true), 0, 263);
            Place(_colorPage, _favoritesHint, 72, 264);
            Place(_colorPage, _favorites, 0, 283);
            Place(_colorPage, Ui.Label("Recent", 13, Ui.Soft, true), 0, 350);
            Place(_colorPage, _recent, 0, 370);

            // Settings page
            _settingsPage = new Canvas { Width = PageWidth, Height = H - HeroHeight };
            _pickKey.Width = _openKey.Width = PageWidth - 116;
            _keyInfo.Width = PageWidth;
            _keyInfo.TextWrapping = TextWrapping.Wrap;
            _hash.Width = _onTop.Width = _quit.Width = _startup.Width = PageWidth;
            _clear = new Pressable(Ui.Field, Ui.FieldHover, 10, "Clear recent colors") { Width = PageWidth + Pressable.RingWidth * 2, Height = 42 };
            var clearText = Ui.Label("Clear recent colors", 13.5, Ui.Text, true);
            clearText.HorizontalAlignment = HorizontalAlignment.Center;
            _clear.Child = clearText;
            Place(_settingsPage, Ui.Label("Hotkeys", 13, Ui.Soft, true), 0, 24);
            Place(_settingsPage, Ui.Label("Pick a color", 13.5, Ui.Text), 0, 60);
            Place(_settingsPage, _pickKey, 116, 51);
            Place(_settingsPage, Ui.Label("Open window", 13.5, Ui.Text), 0, 104);
            Place(_settingsPage, _openKey, 116, 95);
            Place(_settingsPage, _keyInfo, 0, 140);
            Place(_settingsPage, Ui.Label("Options", 13, Ui.Soft, true), 0, 188);
            Place(_settingsPage, _hash, 0, 212);
            Place(_settingsPage, _onTop, 0, 248);
            Place(_settingsPage, _quit, 0, 284);
            Place(_settingsPage, _startup, 0, 320);
            Place(_settingsPage, _clear, -Pressable.RingWidth, 376);

            var body = new Grid();
            Place(body, _hero, 0, 0);
            Place(body, _colorPage, Pad, HeroHeight);
            Place(body, _settingsPage, Pad, HeroHeight);
            Place(body, _star, W - 168, 12);
            Place(body, _gear, W - 128, 12);
            Place(body, _minimize, W - 88, 12);
            Place(body, _close, W - 48, 12);
            Place(body, _pick, W - 82, HeroHeight - 78);
            _panel = Ui.Frame(this, body, Radius);
            _panel.Background = Ui.Brush(Ui.Pane);
            ResizeMode = ResizeMode.CanMinimize; // also lets a click on the taskbar button minimize it
            _panel.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };

            // Behaviour
            _hero.DragStarted += () => { if (Mouse.LeftButton == MouseButtonState.Pressed) DragMove(); };
            _hero.Chosen += () => { if (_color.HasValue) Copy(_color.Value); else _app.PickFromWindow(); };
            _recent.Pointed += Preview;
            _recent.Chosen += c => { ShowColor(c); Copy(c); };
            _favorites.Pointed += c => _hero.Say(c.HasValue ? Shapes.Hex(c.Value, _app.Settings.IncludeHash) + "  ·  right-click to remove" : null);
            _favorites.Chosen += c => { ShowColor(c); Copy(c); };
            _favorites.RightClicked += ToggleFavorite;
            _shades.Pointed += Preview;
            _shades.Chosen += c =>
            {
                _app.Settings.AddRecent(c);
                _app.Save();
                ColorAdded();
                Copy(c);
            };
            _formats.SelectionChanged += ShowRows;
            _pickKey.Value = _app.Settings.PickHotkey;
            _openKey.Value = _app.Settings.OpenHotkey;
            WireHotkey(_pickKey, true);
            WireHotkey(_openKey, false);
            _hash.On = _app.Settings.IncludeHash;
            _hash.Toggled += on => { _app.Settings.IncludeHash = on; _app.Save(); ShowColor(_color); };
            _onTop.On = Topmost = _app.Settings.AlwaysOnTop;
            _onTop.Toggled += on => { Topmost = _app.Settings.AlwaysOnTop = on; _app.Save(); };
            _quit.On = _app.Settings.QuitOnClose;
            _quit.Toggled += on => { _app.Settings.QuitOnClose = on; _app.Save(); DescribeClose(); };
            DescribeClose();
            _startup.Toggled += SetStartup;
            _clear.Click += () => { _app.Settings.Recent.Clear(); _app.Save(); ColorAdded(); };
            Deactivated += (s, e) => { _pickKey.StopListening(); _openKey.StopListening(); };

            _settingsPage.Visibility = Visibility.Collapsed;
            _settingsPage.Opacity = 0;
            _settingsPage.RenderTransform = new TranslateTransform(0, 36);
            _colorPage.RenderTransform = new TranslateTransform();
            FavoritesChanged();
            ColorAdded();
            ShowKeyInfo(null, false);
        }

        private static void Place(Panel panel, FrameworkElement child, double x, double y)
        {
            // Line up the visible fill, not the outline around it.
            if (child is ValueRow || child is HotkeyField || child is ToggleRow)
            {
                x -= Pressable.RingWidth;
                child.Width += Pressable.RingWidth * 2;
            }
            child.Margin = new Thickness(x, y, 0, 0);
            child.HorizontalAlignment = HorizontalAlignment.Left;
            child.VerticalAlignment = VerticalAlignment.Top;
            panel.Children.Add(child);
        }

        private void WireHotkey(HotkeyField field, bool forPicking)
        {
            field.ListeningChanged += () =>
            {
                _app.PauseHotkeys(field.Listening); // so the current hotkey can be pressed here too
                ShowKeyInfo(!field.Listening ? null : field.CanClear
                    ? "Press the new keys. Esc cancels, Backspace removes it."
                    : "Press the new keys. Esc cancels.", false);
            };
            field.Captured += hotkey =>
            {
                string problem = _app.ChangeHotkey(forPicking, hotkey);
                field.Value = forPicking ? _app.Settings.PickHotkey : _app.Settings.OpenHotkey;
                if (problem != null) ShowKeyInfo(problem, true);
                else ShowKeyInfo(hotkey.IsNone ? "Hotkey removed." : hotkey + " is ready to use.", false);
                if (!_color.HasValue) ShowWelcome(); // it names the hotkey
            };
        }

        private void DescribeClose() =>
            _close.Describe(_app.Settings.QuitOnClose ? "Quit" : "Close (keeps running in the tray)");

        private void SetStartup(bool on)
        {
            try { Settings.StartsWithWindows = on; }
            catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException || e is System.IO.IOException)
            {
                _startup.On = !on;
                MessageBox.Show(this, "Couldn't change the startup setting: " + e.Message, "Hex Picker");
            }
        }

        private void ShowPage(bool settings)
        {
            if (settings == _inSettings) return;
            _inSettings = settings;
            _gear.TurnTo(settings ? 90 : 0);
            SlidePage(_colorPage, !settings, -20);
            SlidePage(_settingsPage, settings, 36);
        }

        private void SlidePage(Panel page, bool show, double away)
        {
            if (show) page.Visibility = Visibility.Visible;
            page.IsHitTestVisible = show;
            page.To(OpacityProperty, show ? 1 : 0, show ? 260 : 130, null, () =>
            {
                if ((page == _settingsPage) != _inSettings) page.Visibility = Visibility.Collapsed;
            });
            page.RenderTransform.To(TranslateTransform.YProperty, show ? 0 : away, 300);
        }

        private void ToggleFavorite(DColor c)
        {
            if (!_app.Settings.ToggleFavorite(c))
            {
                _hero.Say("Favorites are full, remove one first", true);
                return;
            }
            _app.Save();
            FavoritesChanged();
            _favorites.Mark(_color);
            _star.Show(_color.HasValue && _app.Settings.IsFavorite(_color.Value));
            _hero.Say(_app.Settings.IsFavorite(c) ? "Added to favorites" : "Removed from favorites", true);
        }

        private void FavoritesChanged()
        {
            _favorites.Sync(_app.Settings.Favorites);
            _favoritesHint.To(OpacityProperty, _app.Settings.Favorites.Count == 0 ? 1 : 0);
        }

        /// <summary>The list of recent colours changed: show the newest one.</summary>
        public void ColorAdded()
        {
            _recent.Sync(_app.Settings.Recent);
            bool any = _app.Settings.Recent.Count > 0;
            _clear.IsEnabled = any;
            _clear.To(OpacityProperty, any ? 1 : 0.4);
            ShowColor(any ? _app.Settings.Recent[0] : (DColor?)null);
        }

        private void ShowColor(DColor? color)
        {
            _color = color;
            if (color.HasValue) _hero.Show(color, Shapes.Hex(color.Value, _app.Settings.IncludeHash), "Click to copy");
            else ShowWelcome();
            Color ink = _hero.InkColor;
            foreach (Pressable b in new Pressable[] { _star, _gear, _minimize, _close })
                b.SetFill(Color.FromArgb(0, ink.R, ink.G, ink.B), Color.FromArgb(38, ink.R, ink.G, ink.B));
            _star.IsEnabled = color.HasValue;
            _star.To(OpacityProperty, color.HasValue ? 1 : 0);
            _star.Show(color.HasValue && _app.Settings.IsFavorite(color.Value));
            _favorites.Mark(color);
            _recent.Mark(color);
            _shades.Show(color);
            ShowRows(0);
        }

        private void ShowWelcome() => _hero.Show(null, "Pick a color", $"Press {_app.Settings.PickHotkey} anywhere");

        private void ShowRows(int direction)
        {
            ColorValue[] values = _color.HasValue ? ColorFormats.For(_formats.Selected, _color.Value, _app.Settings.IncludeHash) : null;
            for (int i = 0; i < _rows.Length; i++) _rows[i].Show(values?[i], direction, i * 28);
        }

        private void Copy(DColor c)
        {
            string text = Shapes.Hex(c, _app.Settings.IncludeHash);
            _hero.Say(_app.CopyText(text) ? "Copied " + text : "Couldn't copy, try again", true);
        }

        private void Preview(DColor? c) => _hero.Say(c.HasValue ? "Click to copy " + Shapes.Hex(c.Value, _app.Settings.IncludeHash) : null);

        private void ShowKeyInfo(string text, bool isProblem)
        {
            _keyInfo.Text = text ?? "Click a box to change its hotkey.";
            ((SolidColorBrush)_keyInfo.Foreground).To(isProblem ? Ui.Error : Ui.Soft);
        }

        /// <summary>Turns to the settings page to report a hotkey problem.</summary>
        public void ReportHotkeyProblem(string text)
        {
            ShowPage(true);
            ShowKeyInfo(text, true);
        }

        /// <summary>Opens the window, or brings it to the front.</summary>
        public void Open()
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            bool wasClosing = _closing;
            if (!IsVisible || wasClosing)
            {
                _closing = false;
                _startup.On = Settings.StartsWithWindows;
                System.Drawing.Point cursor = Forms.Cursor.Position;
                System.Drawing.Rectangle area = Forms.Screen.FromPoint(cursor).WorkingArea;
                double scale = Native.ScaleAt(cursor);
                Ui.MoveTo(this, area.X, area.Y); // onto that monitor first, so that it takes on its scale
                Ui.MoveTo(this, area.X + (int)(area.Width - Width * scale) / 2, area.Y + (int)(area.Height - Height * scale) / 2);
            }
            if (!IsVisible || wasClosing || _vanished)
            {
                _vanished = false;
                FadeIn();
                Show();
            }
            Native.SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle);
            Activate();
        }

        /// <summary>Fades out to the taskbar. Closing, in contrast, leaves only the tray icon.</summary>
        private void Minimize()
        {
            _panel.RenderTransform.To(ScaleTransform.ScaleXProperty, 0.94, 130);
            _panel.RenderTransform.To(ScaleTransform.ScaleYProperty, 0.94, 130);
            this.To(OpacityProperty, 0, 130, null, () => WindowState = WindowState.Minimized);
        }

        // Whichever way it comes back: the taskbar, Alt+Tab, the tray or a hotkey.
        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            if (WindowState == WindowState.Normal) FadeIn();
        }

        private void FadeIn()
        {
            _panel.RenderTransform.From(ScaleTransform.ScaleXProperty, 0.96, 1, 240);
            _panel.RenderTransform.From(ScaleTransform.ScaleYProperty, 0.96, 1, 240);
            this.From(OpacityProperty, 0, 1, 180);
        }

        /// <summary>Fades out, to the tray or for good, as set.</summary>
        private void Dismiss()
        {
            if (_closing) return;
            _closing = true;
            _panel.RenderTransform.To(ScaleTransform.ScaleXProperty, 0.97, 130);
            _panel.RenderTransform.To(ScaleTransform.ScaleYProperty, 0.97, 130);
            this.To(OpacityProperty, 0, 130, null, () =>
            {
                if (!_closing) return; // reopened meanwhile
                if (_app.Settings.QuitOnClose) { _app.Quit(); return; }
                _closing = false;
                HideNow();
            });
        }

        /// <summary>
        /// Out of sight, but still the active window. Windows only lets the active program give the
        /// keyboard to a new window, and the picker needs that.
        /// </summary>
        public void Vanish()
        {
            _vanished = true;
            this.To(OpacityProperty, 0, 0);
        }

        private void HideNow()
        {
            Hide();
            ShowPage(false);
        }

        // Alt+F4 and the like only hide the window; choosing Exit in the tray ignores this.
        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            e.Cancel = true;
            Dismiss();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || e.Key != Key.Escape) return;
            if (_inSettings) ShowPage(false);
            else if (_app.Settings.QuitOnClose) Minimize(); // Esc is too easy to press to quit with
            else Dismiss();
        }
    }
}
