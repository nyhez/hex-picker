using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DColor = System.Drawing.Color;
using Forms = System.Windows.Forms;

namespace HexPicker
{
    /// <summary>A small note by the cursor that says what was copied. It never takes focus or clicks.</summary>
    internal sealed class CopiedNote : Window
    {
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };

        public CopiedNote(DColor color, string title, bool copied)
        {
            string detail = copied ? "Copied to clipboard" : "Couldn't copy, try again";
            Title = "Hex Picker note";
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            IsHitTestVisible = false;
            Width = 184 + Ui.Shadow * 2;
            Height = 58 + Ui.Shadow * 2;

            // The note is the colour, like the top of the main window.
            Brush ink = Ui.Brush(ColorFormats.InkOn(color));
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(11, 0, 0, 1) };
            words.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = ink });
            words.Children.Add(new TextBlock { Text = detail, FontSize = 12, Foreground = ink, Opacity = 0.8 });
            FrameworkElement mark = Ui.Icon(copied ? Ui.Check : Ui.Cross, 20, 2.6, ink);
            mark.Margin = new Thickness(16, 0, 0, 0);
            Border panel = Ui.Frame(this, new StackPanel { Orientation = Orientation.Horizontal, Children = { mark, words } }, 16);
            panel.Background = Ui.Brush(Ui.Wpf(color));

            System.Drawing.Point p = Forms.Cursor.Position;
            System.Drawing.Rectangle area = Forms.Screen.FromPoint(p).WorkingArea;
            double scale = Native.ScaleAt(p), edge = Ui.Shadow * scale;
            Ui.MoveTo(this, p.X, p.Y);
            Ui.MoveTo(this,
                (int)Math.Max(area.Left - edge, Math.Min(p.X + 14 * scale - edge, area.Right - Width * scale + edge)),
                (int)Math.Max(area.Top - edge, Math.Min(p.Y + 14 * scale - edge, area.Bottom - Height * scale + edge)));
            Ui.AddExStyle(this, Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT);

            this.From(OpacityProperty, 0, 1, 160);
            panel.RenderTransform.From(ScaleTransform.ScaleXProperty, 0.9, 1, 280, Ui.Spring);
            panel.RenderTransform.From(ScaleTransform.ScaleYProperty, 0.9, 1, 280, Ui.Spring);
            _timer.Tick += (s, e) => { _timer.Stop(); this.To(OpacityProperty, 0, 220, null, Close); };
            _timer.Start();
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer.Stop();
            base.OnClosed(e);
        }
    }

    /// <summary>The tray icon's menu. A highlight glides between the items.</summary>
    internal sealed class TrayMenu : Window
    {
        private const double Row = 36, Inner = 224;
        private readonly Border _panel, _highlight;
        private readonly TextBlock _openKeys = Ui.Label("", 12, Ui.Soft), _pickKeys = Ui.Label("", 12, Ui.Soft);
        private readonly Canvas _canvas = new Canvas();
        private int _count;
        private bool _lit, _leaving;

        public TrayMenu(Action open, Action pick, Action exit)
        {
            Title = "Hex Picker menu";
            ShowInTaskbar = false;
            Topmost = true;
            _highlight = new Border { Width = Inner, Height = Row, CornerRadius = new CornerRadius(9), Background = Ui.Brush(Ui.FieldHover), Opacity = 0 };
            Canvas.SetLeft(_highlight, 6);
            Canvas.SetTop(_highlight, 6);
            _canvas.Children.Add(_highlight);
            Add("Open Hex Picker", _openKeys, open, 0);
            Add("Pick a color", _pickKeys, pick, 0);
            var line = new Border { Width = Inner, Height = 1, Background = Ui.Brush(Ui.Line) };
            Canvas.SetLeft(line, 6);
            Canvas.SetTop(line, 6 + Row * 2 + 4);
            _canvas.Children.Add(line);
            Add("Exit", null, exit, 9);

            Width = Inner + 12 + Ui.Shadow * 2;
            Height = Row * 3 + 9 + 12 + Ui.Shadow * 2;
            _canvas.MouseLeave += (s, e) => { _lit = false; _highlight.To(OpacityProperty, 0); };
            _canvas.Background = Brushes.Transparent;
            _panel = Ui.Frame(this, _canvas, 14);
            _panel.Background = Ui.Brush(Ui.Pane);
            Deactivated += (s, e) => Leave();
            KeyDown += (s, e) => { if (e.Key == Key.Escape) Leave(); };
        }

        private void Add(string text, TextBlock keys, Action action, double extra)
        {
            double top = 6 + _count++ * Row + extra;
            var line = new DockPanel { Margin = new Thickness(11, 0, 11, 0) };
            if (keys != null)
            {
                DockPanel.SetDock(keys, Dock.Right);
                line.Children.Add(keys);
            }
            line.Children.Add(Ui.Label(text, 13, Ui.Text));
            var item = new Pressable(Colors.Transparent, Colors.Transparent, 7, text) { Width = Inner, Height = Row, Child = line };
            item.MouseEnter += (s, e) => Light(top);
            item.GotKeyboardFocus += (s, e) => Light(top);
            item.PreviewKeyDown += (s, e) =>
            {
                if (e.Key != Key.Down && e.Key != Key.Up) return;
                e.Handled = true;
                item.MoveFocus(new TraversalRequest(e.Key == Key.Down ? FocusNavigationDirection.Next : FocusNavigationDirection.Previous));
            };
            item.Click += () => { _leaving = true; Hide(); action(); };
            Canvas.SetLeft(item, 6);
            Canvas.SetTop(item, top);
            _canvas.Children.Add(item);
        }

        private void Light(double top)
        {
            _highlight.To(Canvas.TopProperty, top, _lit ? 200 : 0); // appears in place, then glides
            _highlight.To(OpacityProperty, 1);
            _lit = true;
        }

        public void SetKeys(string open, string pick) { _openKeys.Text = open; _pickKeys.Text = pick; }

        public void Popup()
        {
            _leaving = false;
            _lit = false;
            _highlight.To(OpacityProperty, 0, 0);
            System.Drawing.Point p = Forms.Cursor.Position;
            System.Drawing.Rectangle area = Forms.Screen.FromPoint(p).WorkingArea;
            double scale = Native.ScaleAt(p), edge = Ui.Shadow * scale, w = Width * scale, h = Height * scale;
            Ui.MoveTo(this, p.X, p.Y);
            // Opens up and to the left of the tray, like other tray menus, and always on screen.
            double x = Math.Max(area.Left - edge, Math.Min(p.X - w + edge, area.Right - w + edge));
            double y = Math.Max(area.Top - edge, Math.Min(p.Y - h + edge, area.Bottom - h + edge));
            Ui.MoveTo(this, (int)x, (int)y);
            this.From(OpacityProperty, 0, 1, 140);
            _panel.RenderTransform.From(ScaleTransform.ScaleXProperty, 0.96, 1, 180);
            _panel.RenderTransform.From(ScaleTransform.ScaleYProperty, 0.96, 1, 180);
            Show();
            Native.SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle);
            Activate();
        }

        private void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            this.To(OpacityProperty, 0, 110, null, () => { if (_leaving) Hide(); });
        }
    }
}
