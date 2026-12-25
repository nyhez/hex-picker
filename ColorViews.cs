using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DColor = System.Drawing.Color;

namespace HexPicker
{
    /// <summary>The top of the window: the colour itself, edge to edge, with its code in large type. A click copies it.</summary>
    internal sealed class Hero : Border
    {
        private readonly SolidColorBrush _ink = Ui.Brush(Colors.White), _fill = Ui.Brush(Colors.Black);
        private readonly Border _solid, _ring;
        private readonly TextBlock _name, _plain, _code, _hint;
        private readonly TranslateTransform _rise = new TranslateTransform();
        private Point _down;
        private bool _pressed;
        private string _idleHint = "";
        private readonly DispatcherTimer _settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1800) };

        public Brush Ink => _ink;
        public Color InkColor { get; private set; } = Colors.White;
        public event Action Chosen, DragStarted;

        public Hero(double width, double height, double radius)
        {
            Width = width;
            Height = height;
            CornerRadius = new CornerRadius(radius, radius, 0, 0);
            Cursor = Cursors.Hand;
            Focusable = true;
            FocusVisualStyle = null;
            // Shows through before there is any colour.
            Background = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromRgb(108, 92, 231), 0), new GradientStop(Color.FromRgb(232, 76, 136), 0.55), new GradientStop(Color.FromRgb(255, 159, 67), 1),
            }, new Point(0, 0), new Point(1, 1));
            // Flat on purpose: a gradient or gloss here would misrepresent the colour.
            _solid = new Border { Background = _fill, CornerRadius = CornerRadius, Opacity = 0 };
            _ring = new Border { BorderBrush = _ink, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(10), Margin = new Thickness(12, 0, 92, 10), Height = 78, VerticalAlignment = VerticalAlignment.Bottom, Opacity = 0 };

            _name = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = _ink, TextTrimming = TextTrimming.CharacterEllipsis };
            _plain = new TextBlock { FontSize = 12.5, Foreground = _ink, Opacity = 0.78, TextTrimming = TextTrimming.CharacterEllipsis };
            var naming = new StackPanel { Margin = new Thickness(23, 15, 0, 0), Width = 180, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Children = { _name, _plain } };
            _code = new TextBlock { FontSize = 42, FontWeight = FontWeights.SemiBold, Foreground = _ink, RenderTransform = _rise };
            _hint = new TextBlock { FontSize = 13, Foreground = _ink, Opacity = 0.78, Margin = new Thickness(2, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(22, 0, 96, 18), Children = { _code, _hint } };
            Child = new Grid { Children = { _solid, _ring, naming, words } };
            _settle.Tick += (s, e) => Say(null);
        }

        public void Show(DColor? color, string code, string hint)
        {
            _solid.To(OpacityProperty, color.HasValue ? 1 : 0, 320);
            InkColor = Colors.White;
            if (color.HasValue)
            {
                _fill.To(Ui.Wpf(color.Value), 320);
                InkColor = ColorFormats.InkOn(color.Value);
            }
            _ink.To(InkColor, 240);
            _idleHint = hint;
            Say(null);
            string name = color.HasValue ? ColorNames.Specific(color.Value) : "";
            string plain = color.HasValue ? ColorNames.Describe(color.Value) : "";
            AutomationProperties.SetName(this, color.HasValue ? $"Copy {code}, {name}, {plain}" : code);
            Rename(_name, name, 1);
            Rename(_plain, plain == name ? "" : plain, 0.78);
            if (_code.Text == code) return;
            _code.Text = code;
            _code.FontSize = color.HasValue ? 42 : 34;
            _rise.From(TranslateTransform.YProperty, 14, 0, 300);
            _code.From(OpacityProperty, 0, 1, 240);
        }

        private static void Rename(TextBlock line, string text, double opacity)
        {
            if (line.Text == text) return;
            line.Text = text;
            line.From(OpacityProperty, 0, opacity, 240);
        }

        /// <summary>Replaces the small line under the code; null brings the usual one back.</summary>
        public void Say(string text, bool briefly = false)
        {
            _settle.Stop();
            if (briefly) _settle.Start();
            text = text ?? _idleHint;
            if (text == _hint.Text) return;
            _hint.Text = text;
            _hint.From(OpacityProperty, 0, 0.78, 180);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            e.Handled = true;
            Focus();
            _down = e.GetPosition(this);
            _pressed = true;
            CaptureMouse();
        }

        // The same area copies on a click and moves the window on a drag.
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_pressed || (e.GetPosition(this) - _down).Length < 5) return;
            _pressed = false;
            ReleaseMouseCapture();
            DragStarted?.Invoke();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!_pressed) return;
            _pressed = false;
            ReleaseMouseCapture();
            Choose();
        }

        private void Choose()
        {
            _rise.From(TranslateTransform.YProperty, -5, 0, 360, Ui.Spring);
            Chosen?.Invoke();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key != Key.Enter && e.Key != Key.Space) return;
            e.Handled = true;
            if (!e.IsRepeat) Choose();
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            if (Keyboard.IsKeyDown(Key.Tab)) _ring.To(OpacityProperty, 1);
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnLostKeyboardFocus(e);
            _ring.To(OpacityProperty, 0);
        }
    }

    /// <summary>Lighter to darker steps of the colour. The one under the pointer swells and its neighbours make room.</summary>
    internal sealed class ShadeRamp : Canvas
    {
        private const double Gap = 4;
        private readonly Border[] _tiles = new Border[ColorFormats.ShadeCount];
        private readonly SolidColorBrush[] _fills = new SolidColorBrush[ColorFormats.ShadeCount];
        private readonly Border _dot;
        private DColor[] _shades;

        public event Action<DColor?> Pointed;
        public event Action<DColor> Chosen;

        public ShadeRamp(double width, double height)
        {
            Width = width;
            Height = height;
            Background = Brushes.Transparent;
            for (int i = 0; i < _tiles.Length; i++)
            {
                int index = i;
                _fills[i] = Ui.Brush(Ui.Field);
                var tile = _tiles[i] = new Border { Height = height, CornerRadius = new CornerRadius(9), Background = _fills[i], Cursor = Cursors.Hand };
                tile.MouseEnter += (s, e) => { if (_shades == null) return; Spread(index, 220); Pointed?.Invoke(_shades[index]); };
                tile.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    if (_shades == null) return;
                    tile.From(OpacityProperty, 0.55, 1, 320);
                    Chosen?.Invoke(_shades[index]);
                };
                Children.Add(tile);
            }
            // Marks the step that is the colour itself.
            _dot = new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = Ui.Brush(Colors.White), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0 };
            _tiles[ColorFormats.BaseShade].Child = _dot;
            MouseLeave += (s, e) => { Spread(-1, 260); if (_shades != null) Pointed?.Invoke(null); };
            Spread(-1, 0);
        }

        private void Spread(int wide, int ms)
        {
            double Weight(int i) => i == wide ? 1.75 : 1;
            double unit = (Width - Gap * (_tiles.Length - 1)) / Enumerable.Range(0, _tiles.Length).Sum(Weight), x = 0;
            for (int i = 0; i < _tiles.Length; i++)
            {
                double w = unit * Weight(i);
                if (ms == 0) { _tiles[i].Width = w; SetLeft(_tiles[i], x); }
                else { _tiles[i].To(WidthProperty, w, ms); _tiles[i].To(LeftProperty, x, ms); }
                x += w + Gap;
            }
        }

        public void Show(DColor? color)
        {
            _shades = color.HasValue ? ColorFormats.Shades(color.Value) : null;
            for (int i = 0; i < _tiles.Length; i++) _fills[i].To(_shades == null ? Ui.Field : Ui.Wpf(_shades[i]), 220 + 30 * i);
            _dot.To(OpacityProperty, color.HasValue ? 0.9 : 0);
            if (color.HasValue) ((SolidColorBrush)_dot.Background).To(ColorFormats.InkOn(color.Value));
        }
    }

    /// <summary>Format switch, with a thumb that slides to the selected one.</summary>
    internal sealed class Segments : Grid
    {
        private const double Inset = 3;
        private readonly TranslateTransform _slide = new TranslateTransform();
        private readonly Canvas _row = new Canvas();
        private readonly TextBlock[] _labels;
        private readonly double _each;
        public int Selected { get; private set; }
        /// <summary>Passes the direction moved: 1 to the right, -1 to the left.</summary>
        public event Action<int> SelectionChanged;

        public Segments(string[] names, double width, double height)
        {
            Width = width;
            Height = height;
            _each = (width - Inset * 2) / names.Length;
            _labels = new TextBlock[names.Length];
            Children.Add(new Border { Background = Ui.Brush(Ui.Field), CornerRadius = new CornerRadius(11) });
            Children.Add(new Border
            {
                Width = _each,
                Height = height - Inset * 2,
                Margin = new Thickness(Inset, 0, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                CornerRadius = new CornerRadius(8),
                Background = Ui.Brush(Ui.Raised),
                RenderTransform = _slide,
            });
            Children.Add(_row);
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                _labels[i] = Ui.Label(names[i], 13, i == 0 ? Ui.Text : Ui.Soft, true);
                _labels[i].HorizontalAlignment = HorizontalAlignment.Center;
                var item = new Pressable(Colors.Transparent, Colors.Transparent, 8, names[i]) { Child = _labels[i], Width = _each, Height = height - Inset * 2, DipTo = 0.95 };
                item.Click += () => Select(index);
                item.MouseEnter += (s, e) => ((SolidColorBrush)_labels[index].Foreground).To(Ui.Text);
                item.MouseLeave += (s, e) => ((SolidColorBrush)_labels[index].Foreground).To(index == Selected ? Ui.Text : Ui.Soft);
                Canvas.SetLeft(item, Inset + i * _each);
                Canvas.SetTop(item, Inset);
                _row.Children.Add(item);
            }
            PreviewKeyDown += (s, e) =>
            {
                int next = Selected + (e.Key == Key.Right ? 1 : e.Key == Key.Left ? -1 : 0);
                if (next == Selected) return;
                e.Handled = true;
                if (next < 0 || next >= _labels.Length) return;
                _row.Children[next].Focus();
                Select(next);
            };
        }

        private void Select(int i)
        {
            if (i == Selected) return;
            int direction = Math.Sign(i - Selected);
            ((SolidColorBrush)_labels[Selected].Foreground).To(Ui.Soft);
            Selected = i;
            ((SolidColorBrush)_labels[i].Foreground).To(Ui.Text);
            _slide.To(TranslateTransform.XProperty, i * _each, 300);
            SelectionChanged?.Invoke(direction);
        }
    }

    /// <summary>One format of the colour. Hovering offers to copy, and a click copies it and shows a tick.</summary>
    internal sealed class ValueRow : Pressable
    {
        private readonly TextBlock _label = Ui.Label("", 11.5, Ui.Soft, true), _text = Ui.Label("", 14, Ui.Text);
        private readonly TranslateTransform _slide = new TranslateTransform();
        private readonly Border _done;
        private readonly DockPanel _line;
        private readonly FrameworkElement _offer = Ui.Icon(Ui.CopyIcon, 15, 1.8, Ui.Brush(Ui.Soft));
        private string _copies;
        public event Func<string, bool> Chosen;

        public ValueRow() : base(Ui.Field, Ui.FieldHover, 10, "")
        {
            Height = 35;
            DipTo = 0.985;
            _label.Width = 52;
            _offer.HorizontalAlignment = HorizontalAlignment.Right;
            _offer.Opacity = 0;
            // Lies over the end of a long value while it shows, instead of cutting it short all the time.
            var said = Ui.Label("Copied", 12.5, Ui.Text, true);
            said.Margin = new Thickness(5, 0, 0, 0);
            _done = new Border
            {
                Background = Ui.Brush(Ui.FieldHover),
                HorizontalAlignment = HorizontalAlignment.Right,
                Padding = new Thickness(12, 4, 0, 4),
                Opacity = 0,
                IsHitTestVisible = false,
                Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { Ui.Icon(Ui.Check, 14, 2.6), said } },
            };
            _line = new DockPanel { RenderTransform = _slide, VerticalAlignment = VerticalAlignment.Center };
            _line.Children.Add(_label);
            _line.Children.Add(_text);
            Child = new Grid { Children = { _line, _offer, _done }, Margin = new Thickness(12, 0, 11, 0) };
            MouseEnter += (s, e) => _offer.To(OpacityProperty, _copies != null ? 1 : 0);
            MouseLeave += (s, e) => _offer.To(OpacityProperty, 0);
            Click += () => { if (_copies != null && Chosen != null && Chosen(_copies)) Ui.Flash(_done); };
        }

        /// <summary>Shows a value. A direction makes it slide in from that side, after a short wait.</summary>
        public void Show(ColorValue? value, int direction, int wait)
        {
            _copies = value?.Copied;
            _label.Text = value?.Label ?? "";
            _text.Text = value?.Shown ?? "";
            AutomationProperties.SetName(this, value.HasValue ? $"Copy {value.Value.Label} {value.Value.Copied}" : "");
            _done.To(OpacityProperty, 0, 0);
            if (direction != 0)
            {
                _slide.From(TranslateTransform.XProperty, 22 * direction, 0, 280, null, wait);
                _line.From(OpacityProperty, 0, 1, 240, null, wait);
            }
            else _text.From(OpacityProperty, 0.25, 1, 220);
        }
    }

    /// <summary>A set of colours as squares, two rows deep. A ring glides to the one that is showing.</summary>
    internal sealed class SwatchGrid : Canvas
    {
        private const int Columns = 12, Places = Columns * 2;
        private const double Side = 22;

        private sealed class Item : Pressable
        {
            public readonly int Argb;
            public Item(DColor c, double pitch) : base(Colors.Transparent, Colors.Transparent, 8, Shapes.Hex(c, true))
            {
                Argb = c.ToArgb();
                Width = Height = pitch;
                var scale = new ScaleTransform(1, 1);
                Child = new Border
                {
                    Width = Side,
                    Height = Side,
                    CornerRadius = new CornerRadius(7),
                    Background = Ui.Brush(Ui.Wpf(c)),
                    BorderBrush = Ui.Brush(Color.FromArgb(46, 255, 255, 255)),
                    BorderThickness = new Thickness(1),
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = scale,
                };
                Dip = scale;
                DipTo = 0.84;
                HoverScale = 1.16;
            }
        }

        private readonly double _pitch;
        private readonly Border _ring;
        private readonly List<Item> _items = new List<Item>();
        private int _selected = -1;

        public event Action<DColor?> Pointed;
        public event Action<DColor> Chosen, RightClicked;

        public SwatchGrid(string name, double width)
        {
            Width = width;
            _pitch = width / Columns;
            Height = _pitch * 2;
            for (int i = 0; i < Places; i++)
            {
                var empty = new Border { Width = Side, Height = Side, CornerRadius = new CornerRadius(7), Background = Ui.Brush(Ui.Field) };
                SetLeft(empty, X(i) + (_pitch - Side) / 2);
                SetTop(empty, Y(i) + (_pitch - Side) / 2);
                Children.Add(empty);
            }
            _ring = new Border { Width = _pitch, Height = _pitch, CornerRadius = new CornerRadius(9.5), BorderBrush = Ui.Brush(Ui.Text), BorderThickness = new Thickness(1.75), Opacity = 0, IsHitTestVisible = false };
            SetLeft(_ring, 0); // a position has to exist before it can be animated
            SetTop(_ring, 0);
            Children.Add(_ring);
            AutomationProperties.SetName(this, name);
        }

        private double X(int i) => i % Columns * _pitch;
        private double Y(int i) => i / Columns * _pitch;

        /// <summary>Matches the list: new colours pop in, the others slide to their new places.</summary>
        public void Sync(IList<DColor> colors)
        {
            foreach (Item gone in _items.Where(i => colors.All(c => c.ToArgb() != i.Argb)).ToList())
            {
                _items.Remove(gone);
                gone.IsHitTestVisible = false;
                gone.Focusable = false;
                gone.Dip.To(ScaleTransform.ScaleXProperty, 0, 160);
                gone.Dip.To(ScaleTransform.ScaleYProperty, 0, 160, null, () => Children.Remove(gone));
            }
            var ordered = new List<Item>();
            for (int i = 0; i < colors.Count; i++)
            {
                DColor c = colors[i];
                Item item = _items.Find(x => x.Argb == c.ToArgb());
                if (item == null)
                {
                    item = new Item(c, _pitch);
                    item.Click += () => Choose(_items.IndexOf(item));
                    item.MouseEnter += (s, e) => Pointed?.Invoke(c);
                    item.MouseLeave += (s, e) => Pointed?.Invoke(null);
                    item.MouseRightButtonUp += (s, e) => { e.Handled = true; RightClicked?.Invoke(c); };
                    SetLeft(item, X(i));
                    SetTop(item, Y(i));
                    Children.Add(item);
                    item.Dip.From(ScaleTransform.ScaleXProperty, 0, 1, 340, Ui.Spring, 60 + i * 12);
                    item.Dip.From(ScaleTransform.ScaleYProperty, 0, 1, 340, Ui.Spring, 60 + i * 12);
                }
                else
                {
                    item.To(LeftProperty, X(i), 280);
                    item.To(TopProperty, Y(i), 280);
                }
                KeyboardNavigation.SetTabIndex(item, i);
                ordered.Add(item);
            }
            _items.Clear();
            _items.AddRange(ordered);
        }

        /// <summary>Moves the ring to a colour, or hides it when the colour isn't in this set.</summary>
        public void Mark(DColor? color)
        {
            bool wasShown = _selected >= 0;
            _selected = color.HasValue ? _items.FindIndex(i => i.Argb == color.Value.ToArgb()) : -1;
            _ring.To(OpacityProperty, _selected >= 0 ? 1 : 0);
            if (_selected < 0) return;
            _ring.To(LeftProperty, X(_selected), wasShown ? 280 : 0); // appears in place, then glides
            _ring.To(TopProperty, Y(_selected), wasShown ? 280 : 0);
        }

        private void Choose(int i)
        {
            Chosen?.Invoke(DColor.FromArgb(_items[i].Argb));
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            int step = e.Key == Key.Right ? 1 : e.Key == Key.Left ? -1 : e.Key == Key.Down ? Columns : e.Key == Key.Up ? -Columns : 0;
            if (step == 0) return;
            e.Handled = true;
            int from = _items.FindIndex(i => i.IsKeyboardFocused);
            int next = (from >= 0 ? from : _selected) + step;
            if (next < 0 || next >= _items.Count) return;
            _items[next].Focus();
            Choose(next);
        }
    }
}
