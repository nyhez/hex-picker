using System;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GBitmap = System.Drawing.Bitmap;
using GGraphics = System.Drawing.Graphics;
using GRect = System.Drawing.Rectangle;
using PixelFormat = System.Drawing.Imaging.PixelFormat;

namespace HexPicker
{
    /// <summary>Draws the round magnifier and the colour card under it, at one display scale.</summary>
    internal sealed class Lens : IDisposable
    {
        private const int Across = 15; // screen pixels across; odd, so that one is in the middle
        private const double Round = 164, CardHeight = 52, Space = 9, Edge = 4;

        private static readonly Typeface Bold = new Typeface(Ui.Font, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private static readonly Typeface Plain = new Typeface(Ui.Font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        public readonly double Scale;
        public readonly System.Drawing.Size Size;
        /// <summary>The finished picture, on top of the part of the screen that it covers.</summary>
        public readonly GBitmap Image;
        private readonly RenderTargetBitmap _target;
        private readonly byte[] _pixels;

        public Lens(double scale)
        {
            Scale = scale;
            Size = new System.Drawing.Size((int)Math.Ceiling((Round + Edge * 2) * scale), (int)Math.Ceiling((Round + Space + CardHeight + Edge * 2) * scale));
            Image = new GBitmap(Size.Width, Size.Height, PixelFormat.Format32bppPArgb);
            _target = new RenderTargetBitmap(Size.Width, Size.Height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            _pixels = new byte[Size.Width * Size.Height * 4];
        }

        public void Draw(ScreenShot shot, System.Drawing.Point p, GRect where)
        {
            System.Drawing.Color color = shot.ColorAt(p);
            var visual = new DrawingVisual();
            TextOptions.SetTextRenderingMode(visual, TextRenderingMode.Grayscale);
            using (DrawingContext d = visual.RenderOpen())
            {
                double r = Round / 2;
                var middle = new Point(Edge + r, Edge + r);
                Brush own = Ui.Brush(Ui.Wpf(color)), ink = Ui.Brush(ColorFormats.InkOn(color));
                var view = new ImageBrush(Enlarge(shot, p, (int)Math.Ceiling(Round * Scale))) { Stretch = Stretch.Fill };
                // The thick rim is the exact colour that a click copies, between two thin white lines.
                d.DrawEllipse(null, new Pen(Ui.Brush(Color.FromArgb(80, 0, 0, 0)), 3), middle, r + 0.5, r + 0.5);
                d.DrawEllipse(own, new Pen(Brushes.White, 2), middle, r - 1, r - 1);
                d.DrawEllipse(view, new Pen(Brushes.White, 1.5), middle, r - 11, r - 11);
                d.DrawEllipse(own, new Pen(Ui.Brush(Color.FromArgb(150, 0, 0, 0)), 4), middle, 6.5, 6.5);
                d.DrawEllipse(null, new Pen(Brushes.White, 2), middle, 6.5, 6.5);

                var card = new Rect(Edge + 8, Edge + Round + Space, Round - 16, CardHeight);
                d.DrawRoundedRectangle(null, new Pen(Ui.Brush(Color.FromArgb(80, 0, 0, 0)), 3), Rect.Inflate(card, 0.5, 0.5), 15, 15);
                d.DrawRoundedRectangle(own, new Pen(Brushes.White, 2), Rect.Inflate(card, -1, -1), 14, 14);
                FormattedText code = Words(Shapes.Hex(color, true), Bold, 17, ink), rgb = Words($"{color.R}, {color.G}, {color.B}", Plain, 12, ink);
                d.DrawText(code, new Point(middle.X - code.Width / 2, card.Y + 5));
                d.DrawText(rgb, new Point(middle.X - rgb.Width / 2, card.Y + 28));
            }
            _target.Clear();
            _target.Render(visual);

            int stride = Size.Width * 4;
            _target.CopyPixels(_pixels, stride, 0);
            var pin = System.Runtime.InteropServices.GCHandle.Alloc(_pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
            try
            {
                using (var top = new GBitmap(Size.Width, Size.Height, stride, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject()))
                using (GGraphics g = GGraphics.FromImage(Image))
                {
                    var all = new GRect(0, 0, Size.Width, Size.Height);
                    g.Clear(System.Drawing.Color.Black);
                    g.DrawImage(shot.Image, all, where, System.Drawing.GraphicsUnit.Pixel);
                    g.DrawImage(top, all, all, System.Drawing.GraphicsUnit.Pixel);
                }
            }
            finally { pin.Free(); }
        }

        private FormattedText Words(string text, Typeface face, double size, Brush brush) =>
            new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, size, brush, Scale);

        /// <summary>The area around a point, enlarged with smooth blending instead of visible squares.</summary>
        private static BitmapSource Enlarge(ScreenShot shot, System.Drawing.Point p, int size)
        {
            // A few pixels extra on each side give the smoothing something to blend with at the rim.
            const int spare = 3, n = Across + spare * 2;
            using (var area = new GBitmap(n, n, PixelFormat.Format32bppRgb))
            using (var view = new GBitmap(size, size, PixelFormat.Format32bppRgb))
            {
                using (GGraphics g = GGraphics.FromImage(area))
                {
                    g.Clear(System.Drawing.Color.Black); // past the edge of the screen
                    g.DrawImage(shot.Image, new GRect(0, 0, n, n), new GRect(p.X - n / 2, p.Y - n / 2, n, n), System.Drawing.GraphicsUnit.Pixel);
                }
                using (GGraphics g = GGraphics.FromImage(view))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(area, new System.Drawing.RectangleF(0, 0, size, size), new System.Drawing.RectangleF(spare, spare, Across, Across), System.Drawing.GraphicsUnit.Pixel);
                }
                BitmapData data = view.LockBits(new GRect(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                try { return BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgr32, null, data.Scan0, data.Stride * size, data.Stride); }
                finally { view.UnlockBits(data); }
            }
        }

        public void Dispose() => Image.Dispose();
    }
}
