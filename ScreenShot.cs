using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HexPicker
{
    /// <summary>A copy of every monitor, in real pixels.</summary>
    internal sealed class ScreenShot : IDisposable
    {
        public readonly Rectangle Bounds; // in screen coordinates; can start below zero
        public readonly Bitmap Image;     // shares its pixels with Dc
        public readonly IntPtr Dc;
        private readonly IntPtr _bitmap, _old, _bits;

        public ScreenShot()
        {
            Bounds = SystemInformation.VirtualScreen;
            var info = new Native.BITMAPINFO { Size = 40, Width = Bounds.Width, Height = -Bounds.Height, Planes = 1, BitCount = 32 };
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            try
            {
                Dc = Native.CreateCompatibleDC(screen);
                _bitmap = Native.CreateDIBSection(screen, ref info, 0, out _bits, IntPtr.Zero, 0);
                if (_bitmap == IntPtr.Zero)
                {
                    Native.DeleteDC(Dc);
                    throw new InvalidOperationException("Not enough memory to capture the screen.");
                }
                _old = Native.SelectObject(Dc, _bitmap);
                if (!Native.BitBlt(Dc, 0, 0, Bounds.Width, Bounds.Height, screen, Bounds.X, Bounds.Y, Native.SRCCOPY))
                {
                    int error = Marshal.GetLastWin32Error();
                    Free();
                    throw new Win32Exception(error);
                }
                Native.GdiFlush();
            }
            finally { Native.ReleaseDC(IntPtr.Zero, screen); }
            Image = new Bitmap(Bounds.Width, Bounds.Height, Bounds.Width * 4, PixelFormat.Format32bppRgb, _bits);
        }

        /// <summary>Colour at a point relative to the top left of the capture.</summary>
        public Color ColorAt(Point p)
        {
            int x = Math.Max(0, Math.Min(Bounds.Width - 1, p.X)), y = Math.Max(0, Math.Min(Bounds.Height - 1, p.Y));
            int rgb = Marshal.ReadInt32(new IntPtr(_bits.ToInt64() + ((long)y * Bounds.Width + x) * 4));
            return Color.FromArgb(rgb | unchecked((int)0xFF000000));
        }

        private void Free()
        {
            Native.SelectObject(Dc, _old);
            Native.DeleteObject(_bitmap);
            Native.DeleteDC(Dc);
        }

        public void Dispose()
        {
            Image.Dispose();
            Free();
        }
    }
}
