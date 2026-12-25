using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace HexPicker
{
    /// <summary>Colours, icons and motion shared by every window.</summary>
    internal static class Ui
    {
        public static readonly Color Pane = Rgb(23, 24, 28), Line = Rgb(52, 54, 61);
        public static readonly Color Field = Rgb(34, 36, 41), FieldHover = Rgb(44, 46, 53), Raised = Rgb(62, 65, 74);
        public static readonly Color Text = Rgb(245, 246, 248), Soft = Rgb(154, 159, 171), Error = Rgb(255, 146, 138), Accent = Rgb(138, 180, 255);
        public static readonly FontFamily Font = new FontFamily("Segoe UI");

        public const string Pipette = "M2,22 L3,21 H6 L15,12 M3,21 V18 L12,9 M15,6 l3.4,-3.4 a2.1,2.1 0 1 1 3,3 L18,9 l0.4,0.4 a2.1,2.1 0 1 1 -3,3 l-3.8,-3.8 a2.1,2.1 0 1 1 3,-3 l0.4,0.4 Z";
        public const string Gear = "M12.22,2 h-0.44 a2,2 0 0 0 -2,2 v0.18 a2,2 0 0 1 -1,1.73 l-0.43,0.25 a2,2 0 0 1 -2,0 l-0.15,-0.08 a2,2 0 0 0 -2.73,0.73 l-0.22,0.38 a2,2 0 0 0 0.73,2.73 l0.15,0.1 a2,2 0 0 1 1,1.72 v0.51 a2,2 0 0 1 -1,1.74 l-0.15,0.09 a2,2 0 0 0 -0.73,2.73 l0.22,0.38 a2,2 0 0 0 2.73,0.73 l0.15,-0.08 a2,2 0 0 1 2,0 l0.43,0.25 a2,2 0 0 1 1,1.73 V20 a2,2 0 0 0 2,2 h0.44 a2,2 0 0 0 2,-2 v-0.18 a2,2 0 0 1 1,-1.73 l0.43,-0.25 a2,2 0 0 1 2,0 l0.15,0.08 a2,2 0 0 0 2.73,-0.73 l0.22,-0.39 a2,2 0 0 0 -0.73,-2.73 l-0.15,-0.08 a2,2 0 0 1 -1,-1.74 v-0.5 a2,2 0 0 1 1,-1.74 l0.15,-0.09 a2,2 0 0 0 0.73,-2.73 l-0.22,-0.38 a2,2 0 0 0 -2.73,-0.73 l-0.15,0.08 a2,2 0 0 1 -2,0 l-0.43,-0.25 a2,2 0 0 1 -1,-1.73 V4 a2,2 0 0 0 -2,-2 Z M15,12 a3,3 0 1 1 -6,0 a3,3 0 1 1 6,0 Z";
        public const string Cross = "M6,6 L18,18 M18,6 L6,18";
        public const string Dash = "M6,12 H18";
        public const string Check = "M5,12.5 L10,17.5 L19,7.5";

        public const string CopyIcon = "M10,8 H20 A2,2 0 0 1 22,10 V20 A2,2 0 0 1 20,22 H10 A2,2 0 0 1 8,20 V10 A2,2 0 0 1 10,8 Z M4,16 A2,2 0 0 1 2,14 V4 A2,2 0 0 1 4,2 H14 A2,2 0 0 1 16,4";

        public const string Star = "M12,2.5 L15,8.7 L21.8,9.7 L16.9,14.5 L18.05,21.2 L12,18 L5.95,21.2 L7.1,14.5 L2.2,9.7 L9,8.7 Z";

        public static readonly IEasingFunction Out = new CubicEase { EasingMode = EasingMode.EaseOut };
        public static readonly IEasingFunction Spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };

        private static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);
        public static Color Wpf(System.Drawing.Color c) => Color.FromRgb(c.R, c.G, c.B);
        public static SolidColorBrush Brush(Color c) => new SolidColorBrush(c);

        public static TextBlock Label(string text, double size, Color color, bool semibold = false) => new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = Brush(color),
            FontWeight = semibold ? FontWeights.SemiBold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };

        public static ToolTip Tip(string text)
        {
            // Without a template of its own a tooltip gets the old square, bordered look.
            var box = new FrameworkElementFactory(typeof(Border));
            box.SetValue(Border.BackgroundProperty, Brush(Raised));
            box.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            box.SetValue(Border.PaddingProperty, new Thickness(10, 5, 10, 6));
            box.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            return new ToolTip
            {
                Content = Label(text, 12, Text),
                FontFamily = Font,
                HasDropShadow = false,
                Template = new ControlTemplate(typeof(ToolTip)) { VisualTree = box },
            };
        }

        public static FrameworkElement Icon(string path, double size, double weight = 1.9, Brush brush = null, bool filled = false) => new Viewbox
        {
            Width = size,
            Height = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new Canvas
            {
                Width = 24,
                Height = 24,
                Children =
                {
                    new Path
                    {
                        Data = Geometry.Parse(path),
                        Stroke = brush ?? Brush(Text),
                        Fill = filled ? brush : null,
                        StrokeThickness = weight,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round,
                        StrokeLineJoin = PenLineJoin.Round,
                    },
                },
            },
        };

        // ---- Motion ----

        /// <summary>No movement when Windows has animation effects turned off.</summary>
        private static Duration Ms(int ms) => TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? ms : 0);

        /// <summary>Glides from wherever the value is now, so interrupting a movement never jumps.</summary>
        public static void To(this IAnimatable target, DependencyProperty property, double value, int ms = 180, IEasingFunction ease = null, Action done = null)
        {
            var a = new DoubleAnimation(value, Ms(ms)) { EasingFunction = ease ?? Out };
            if (done != null) a.Completed += (s, e) => done();
            target.BeginAnimation(property, a);
        }

        public static void From(this IAnimatable target, DependencyProperty property, double start, double value, int ms = 180, IEasingFunction ease = null, int wait = 0)
        {
            Duration total = Ms(wait + ms);
            if (total.TimeSpan == TimeSpan.Zero) { target.To(property, value, 0); return; }
            var a = new DoubleAnimationUsingKeyFrames { Duration = total };
            a.KeyFrames.Add(new DiscreteDoubleKeyFrame(start, TimeSpan.Zero));
            a.KeyFrames.Add(new DiscreteDoubleKeyFrame(start, TimeSpan.FromMilliseconds(wait)));
            a.KeyFrames.Add(new EasingDoubleKeyFrame(value, total.TimeSpan, ease ?? Out));
            target.BeginAnimation(property, a);
        }

        public static void To(this SolidColorBrush brush, Color color, int ms = 160) =>
            brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(color, Ms(ms)) { EasingFunction = Out });

        /// <summary>Shows something for a moment, then lets it fade.</summary>
        public static void Flash(UIElement e, int hold = 1100)
        {
            var a = new DoubleAnimationUsingKeyFrames();
            a.KeyFrames.Add(new EasingDoubleKeyFrame(1, TimeSpan.FromMilliseconds(120), Out));
            a.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, TimeSpan.FromMilliseconds(120 + hold)));
            a.KeyFrames.Add(new EasingDoubleKeyFrame(0, TimeSpan.FromMilliseconds(420 + hold), Out));
            e.BeginAnimation(UIElement.OpacityProperty, a);
        }

        // ---- Windows ----

        public const double Shadow = 22;

        /// <summary>A borderless window with smooth rounded corners and a soft shadow around solid content.</summary>
        public static Border Frame(Window w, UIElement content, double radius)
        {
            w.WindowStyle = WindowStyle.None;
            w.ResizeMode = ResizeMode.NoResize;
            w.AllowsTransparency = true; // only the shadow and corners; the panel itself is solid
            w.Background = Brushes.Transparent;
            w.FontFamily = Font;
            w.UseLayoutRounding = true;
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            TextOptions.SetTextFormattingMode(w, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(w, TextRenderingMode.Grayscale);

            var panel = new Border { Child = content, CornerRadius = new CornerRadius(radius), RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(1, 1) };
            var root = new Grid { Margin = new Thickness(Shadow) };
            // The shadow is on its own layer, so moving parts never make it redraw.
            root.Children.Add(new Border
            {
                Background = Brush(Pane),
                CornerRadius = new CornerRadius(radius),
                Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 4, Direction = 270, Opacity = 0.45, Color = Colors.Black },
            });
            root.Children.Add(panel);
            root.Children.Add(new Border { BorderBrush = Brush(Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(radius), IsHitTestVisible = false });
            w.Content = root;
            return panel;
        }

        /// <summary>Moves a window using real pixels, which stay right across monitors with different scaling.</summary>
        public static void MoveTo(Window w, int x, int y)
        {
            IntPtr hwnd = new WindowInteropHelper(w).EnsureHandle();
            Native.SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        }

        public static void AddExStyle(Window w, int style)
        {
            IntPtr hwnd = new WindowInteropHelper(w).EnsureHandle();
            Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE, Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE) | style);
        }
    }

    /// <summary>Anything you can click: it brightens on hover, dips when pressed, and works from the keyboard.</summary>
    internal class Pressable : Border
    {
        public readonly SolidColorBrush Fill;
        private Color _idle, _hover;
        private readonly ScaleTransform _scale = new ScaleTransform(1, 1);
        private readonly SolidColorBrush _ring = new SolidColorBrush(Colors.Transparent);

        /// <summary>Room around the fill for the focus outline.</summary>
        public const double RingWidth = 2;

        /// <summary>What dips when pressed; the whole control unless set.</summary>
        public ScaleTransform Dip;
        public double DipTo = 0.97, HoverScale = 1;
        public event Action Click;

        public Pressable(Color idle, Color hover, double radius, string name)
        {
            _idle = idle;
            _hover = hover;
            Background = Fill = new SolidColorBrush(idle);
            CornerRadius = new CornerRadius(radius);
            BorderBrush = _ring;
            BorderThickness = new Thickness(RingWidth);
            RenderTransformOrigin = new Point(0.5, 0.5);
            RenderTransform = _scale;
            Dip = _scale;
            Cursor = Cursors.Hand;
            Focusable = true;
            FocusVisualStyle = null;
            AutomationProperties.SetName(this, name);
        }

        public void SetFill(Color idle, Color hover)
        {
            _idle = idle;
            _hover = hover;
            Fill.To(IsMouseOver ? hover : idle, 240);
        }

        protected void Ring(Color c) => _ring.To(c, 140);
        protected virtual bool RingStays => false;
        protected void Press() => Click?.Invoke();

        private void Scale(double to, int ms, IEasingFunction ease = null)
        {
            Dip.To(ScaleTransform.ScaleXProperty, to, ms, ease);
            Dip.To(ScaleTransform.ScaleYProperty, to, ms, ease);
        }

        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); Fill.To(_hover); if (HoverScale != 1) Scale(HoverScale, 220, Ui.Spring); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); Fill.To(_idle, 240); Scale(1, 200); }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            e.Handled = true; // or the window would start to drag
            Focus();
            CaptureMouse();
            Scale(DipTo, 90);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!IsMouseCaptured) return;
            ReleaseMouseCapture();
            Point p = e.GetPosition(this);
            bool inside = p.X >= 0 && p.Y >= 0 && p.X < ActualWidth && p.Y < ActualHeight;
            Scale(inside ? HoverScale : 1, 260, Ui.Spring);
            if (inside) Press();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || (e.Key != Key.Enter && e.Key != Key.Space)) return;
            e.Handled = true;
            if (!e.IsRepeat) Press();
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            // The outline is for people using the keyboard; mouse clicks don't need it.
            if (InputManager.Current.MostRecentInputDevice is KeyboardDevice && Keyboard.IsKeyDown(Key.Tab)) Ring(Ui.Accent);
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnLostKeyboardFocus(e);
            if (!RingStays) Ring(Colors.Transparent);
        }
    }

    internal sealed class IconButton : Pressable
    {
        private readonly ToolTip _tip;
        private readonly RotateTransform _turn = new RotateTransform();

        public IconButton(string icon, string name, Brush ink, double side = 34, double size = 16) : base(Colors.Transparent, Colors.Transparent, side / 2, name)
        {
            Width = Height = side;
            DipTo = 0.88;
            FrameworkElement glyph = Ui.Icon(icon, size, 2, ink);
            glyph.RenderTransformOrigin = new Point(0.5, 0.5);
            glyph.RenderTransform = _turn;
            Child = glyph;
            ToolTip = _tip = Ui.Tip(name);
            // A click often hides the window; its hint must not be left behind, or come back with it.
            Click += () => { _tip.IsOpen = false; ToolTipService.SetIsEnabled(this, false); };
            MouseEnter += (s, e) => ToolTipService.SetIsEnabled(this, true);
        }

        /// <summary>Changes the button's name and hint.</summary>
        public void Describe(string name)
        {
            AutomationProperties.SetName(this, name);
            ((TextBlock)_tip.Content).Text = name;
        }

        public void TurnTo(double degrees) => _turn.To(RotateTransform.AngleProperty, degrees, 380);
    }

    /// <summary>The star on the header: filled when the current colour is a favourite.</summary>
    internal sealed class StarButton : Pressable
    {
        private readonly FrameworkElement _filled;
        private readonly ScaleTransform _pop = new ScaleTransform(1, 1);
        private bool _on;

        public StarButton(Brush ink) : base(Colors.Transparent, Colors.Transparent, 18, "")
        {
            Width = Height = 36;
            DipTo = 0.88;
            _filled = Ui.Icon(Ui.Star, 18, 2, ink, true);
            _filled.Opacity = 0;
            Child = new Grid { Children = { Ui.Icon(Ui.Star, 18, 2, ink), _filled }, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = _pop };
            Describe("Add to favorites");
        }

        private void Describe(string text)
        {
            AutomationProperties.SetName(this, text);
            ToolTip = Ui.Tip(text);
        }

        public void Show(bool on)
        {
            if (on == _on) return;
            _on = on;
            Describe(on ? "Remove from favorites" : "Add to favorites");
            _filled.To(OpacityProperty, on ? 1 : 0, 160);
            if (!on) return;
            _pop.From(ScaleTransform.ScaleXProperty, 0.6, 1, 380, Ui.Spring);
            _pop.From(ScaleTransform.ScaleYProperty, 0.6, 1, 380, Ui.Spring);
        }
    }
}
