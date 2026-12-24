using System;
using System.Drawing;
using System.Windows.Forms;

namespace HexPicker
{
    /// <summary>
    /// Covers every monitor with a still of the screen and draws the magnifier on it. Because the
    /// still takes the click, picking a colour never presses the button or link underneath.
    /// </summary>
    internal sealed class PickerOverlay : Form
    {
        private readonly ScreenShot _shot;
        private Lens _loupe;
        private Rectangle _loupeRect;
        private Point _cursor;
        private bool _finishing;
        private MouseButtons _pressed;

        /// <summary>The chosen colour, or null if the person cancelled.</summary>
        public Color? Picked { get; private set; }

        public PickerOverlay()
        {
            _shot = new ScreenShot();
            Text = "Hex Picker";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            Bounds = _shot.Bounds;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
            UpdateLoupe(ToLocal(Cursor.Position));
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= Native.WS_EX_TOOLWINDOW; // keeps it out of Alt+Tab
                return p;
            }
        }

        private Point ToLocal(Point screen) => new Point(screen.X - _shot.Bounds.X, screen.Y - _shot.Bounds.Y);

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Bounds = _shot.Bounds;
            Native.SetForegroundWindow(Handle);
            Activate();
            MoveTo(ToLocal(Cursor.Position));
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Finish(null);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            // After the button goes down the colour is settled, so a shaky hand can't change it.
            if (_pressed == MouseButtons.None) MoveTo(e.Location);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (_pressed != MouseButtons.None) return;
            MoveTo(e.Location);
            _pressed = e.Button;
        }

        // Close on release, not on press, or the release would land in the window underneath.
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != _pressed) return;
            _pressed = MouseButtons.None;
            if (e.Button == MouseButtons.Left) Finish(_shot.ColorAt(_cursor));
            else if (e.Button == MouseButtons.Right) Finish(null);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            int step = (keyData & Keys.Shift) != 0 ? 10 : 1;
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Escape: Finish(null); return true;
                case Keys.Enter:
                case Keys.Space: Finish(_shot.ColorAt(_cursor)); return true;
                case Keys.Left: Nudge(-step, 0); return true;
                case Keys.Right: Nudge(step, 0); return true;
                case Keys.Up: Nudge(0, -step); return true;
                case Keys.Down: Nudge(0, step); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Nudge(int dx, int dy)
        {
            if (_pressed != MouseButtons.None) return;
            Point p = Cursor.Position;
            Cursor.Position = new Point(p.X + dx, p.Y + dy);
            MoveTo(ToLocal(Cursor.Position));
        }

        private void Finish(Color? color)
        {
            if (_finishing) return;
            _finishing = true;
            Picked = color;
            Close();
        }

        private void MoveTo(Point p)
        {
            if (p == _cursor) return;
            Rectangle old = _loupeRect;
            UpdateLoupe(p);
            Invalidate(old);
            Invalidate(_loupeRect);
            Update();
        }

        /// <summary>Draws the magnifier for a position into its own picture, so it never flickers.</summary>
        private void UpdateLoupe(Point p)
        {
            _cursor = p;
            var onScreen = new Point(p.X + _shot.Bounds.X, p.Y + _shot.Bounds.Y);
            float scale = Native.ScaleAt(onScreen);
            if (_loupe == null || _loupe.Scale != scale)
            {
                _loupe?.Dispose();
                _loupe = new Lens(scale);
            }
            Size size = _loupe.Size;
            int gap = (int)Math.Round(16 * scale);

            // Sit below and right of the cursor, and flip sides near the edges of that monitor.
            Rectangle area = Screen.FromPoint(onScreen).Bounds;
            area.Offset(-_shot.Bounds.X, -_shot.Bounds.Y);
            int x = p.X + gap, y = p.Y + gap;
            if (x + size.Width > area.Right) x = p.X - gap - size.Width;
            if (y + size.Height > area.Bottom) y = p.Y - gap - size.Height;
            _loupeRect = new Rectangle(new Point(x, y), size);

            _loupe.Draw(_shot, p, _loupeRect);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle c = e.ClipRectangle;
            IntPtr dc = e.Graphics.GetHdc();
            try
            {
                int state = Native.SaveDC(dc);
                Native.ExcludeClipRect(dc, _loupeRect.Left, _loupeRect.Top, _loupeRect.Right, _loupeRect.Bottom);
                Native.BitBlt(dc, c.X, c.Y, c.Width, c.Height, _shot.Dc, c.X, c.Y, Native.SRCCOPY);
                Native.RestoreDC(dc, state);
            }
            finally { e.Graphics.ReleaseHdc(dc); }
            e.Graphics.DrawImage(_loupe.Image, _loupeRect);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            _loupe?.Dispose();
            _shot?.Dispose();
        }
    }
}
