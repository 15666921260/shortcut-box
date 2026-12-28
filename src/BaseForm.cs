using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShortcutBox
{
    public class BaseForm : Form
    {
        public Image HeaderIcon { get; set; }
        public string HeaderTitle { get; set; }
        public string HeaderSubtitle { get; set; }
        public Font TitleFont { get; set; }
        public int HeaderHeightPx { get; set; }
        public int HeaderRightPaddingPx { get; set; }
        public bool CenterOnOwner { get; set; }
        public bool Resizable { get; set; }

        private bool dwmFrame = false;

        protected int HeaderH { get { return Ui.S(HeaderHeightPx); } }

        protected virtual Size MinTrackSize
        {
            get { return new Size(Ui.S(540), Ui.S(420)); }
        }

        public BaseForm()
        {
            HeaderTitle = "";
            HeaderSubtitle = "";
            HeaderHeightPx = 72;
            HeaderRightPaddingPx = 24;
            TitleFont = Theme.FontTitle;

            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Bg;
            Font = Theme.Font;
            DoubleBuffered = true;
            ShowInTaskbar = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyShape();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyShape();
        }

        private void ApplyShape()
        {
            if (!IsHandleCreated) return;
            // On Windows 11 let DWM round the corners. Skipping the managed Region keeps the
            // extreme corners hit-testable, so corner-resizing works all the way into the corner.
            try
            {
                int pref = 3; // DWMWCP_ROUNDSMALL (compact 4px corners, closer to VS Code's flat look)
                int hr = NativeMethods.DwmSetWindowAttribute(Handle, 33, ref pref, 4);
                if (hr != 0)
                {
                    pref = 2; // DWMWCP_ROUND fallback for builds without small corners
                    hr = NativeMethods.DwmSetWindowAttribute(Handle, 33, ref pref, 4);
                }
                if (hr == 0)
                {
                    dwmFrame = true;
                    if (Region != null)
                    {
                        Region old = Region;
                        Region = null;
                        old.Dispose();
                    }
                    ApplyDwmBorderColor();
                    return;
                }
            }
            catch { }
            dwmFrame = false;
            // Fallback for Windows 10 and older: clip the window region ourselves.
            try
            {
                int rad = Ui.S(Theme.WindowRadius);
                using (GraphicsPath p = Theme.RoundPath(0, 0, Width, Height, rad))
                {
                    Region old = Region;
                    Region = new Region(p);
                    if (old != null) old.Dispose();
                }
            }
            catch { }
        }

        // On Windows 11 the rounded frame and its 1px border are both drawn by DWM, so the
        // window border follows the system corner radius exactly (no stray inner arc).
        private void ApplyDwmBorderColor()
        {
            if (!dwmFrame || !IsHandleCreated) return;
            try
            {
                Color c = Theme.Border;
                int colorRef = c.R | (c.G << 8) | (c.B << 16); // COLORREF = 0x00BBGGRR
                NativeMethods.DwmSetWindowAttribute(Handle, 34, ref colorRef, 4); // DWMWA_BORDER_COLOR
            }
            catch { }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (CenterOnOwner)
            {
                Form owner = Owner;
                if (owner != null)
                {
                    Rectangle wa = Screen.FromRectangle(owner.Bounds).WorkingArea;
                    int x = owner.Left + (owner.Width - Width) / 2;
                    int y = owner.Top + (owner.Height - Height) / 2;
                    x = Math.Max(wa.X, Math.Min(x, wa.Right - Width));
                    y = Math.Max(wa.Y, Math.Min(y, wa.Bottom - Height));
                    Location = new Point(x, y);
                }
                else
                {
                    CenterOnCursorScreen();
                }
            }
        }

        public void CenterOnCursorScreen()
        {
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
        }

        // ---------- theme ----------

        public void RefreshTheme()
        {
            BackColor = Theme.Bg;
            Theme.ApplyThemeRecursive(this);
            ApplyDwmBorderColor();
            OnThemeRefreshed();
            Invalidate(true);
        }

        protected virtual void OnThemeRefreshed()
        {
        }

        public void RefreshLanguage()
        {
            Theme.ApplyFontsRecursive(this);
            OnLanguageChanged();
            Invalidate(true);
        }

        protected virtual void OnLanguageChanged()
        {
        }

        // ---------- painting ----------

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            PaintHeader(g);
            PaintContent(g);
            if (!dwmFrame)
            {
                // Windows 10 fallback: the window region is clipped to a 16px radius, so draw a
                // matching border. On Windows 11 DWM draws both corners and border (see above).
                using (GraphicsPath p = Theme.RoundPath(0.5f, 0.5f, Width - 1f, Height - 1f, Ui.S(Theme.WindowRadius)))
                using (Pen pen = new Pen(Theme.Border, 0.8f))
                {
                    g.DrawPath(pen, p);
                }
            }
            base.OnPaint(e);
        }

        protected virtual void PaintHeader(Graphics g)
        {
            if (string.IsNullOrEmpty(HeaderTitle)) return;
            int x = Ui.S(24);
            if (HeaderIcon != null)
            {
                int sz = Ui.S(38);
                int iy = Ui.S(15);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(HeaderIcon, new Rectangle(x, iy, sz, sz));
                x += sz + Ui.S(12);
            }
            int rightPad = Ui.S(HeaderRightPaddingPx);
            Font tf = TitleFont ?? Theme.FontTitle;
            TextRenderer.DrawText(g, HeaderTitle, tf,
                new Rectangle(x, Ui.S(11), Math.Max(10, Width - x - rightPad), Ui.S(32)),
                Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!string.IsNullOrEmpty(HeaderSubtitle))
            {
                TextRenderer.DrawText(g, HeaderSubtitle, Theme.FontSmall,
                    new Rectangle(x + Ui.S(1), Ui.S(42), Math.Max(10, Width - x - rightPad), Ui.S(20)),
                    Theme.SubText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        protected virtual void PaintContent(Graphics g)
        {
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y <= HeaderH)
            {
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); // WM_NCLBUTTONDOWN / HTCAPTION
            }
        }

        // ---------- borderless resizing ----------

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public NativePoint ptReserved;
            public NativePoint ptMaxSize;
            public NativePoint ptMaxPosition;
            public NativePoint ptMinTrackSize;
            public NativePoint ptMaxTrackSize;
        }

        private const int WM_NCHITTEST = 0x0084;
        private const int WM_GETMINMAXINFO = 0x0024;
        private const int WM_EXITSIZEMOVE = 0x0232;
        private const int HTCLIENT = 1;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST && Resizable)
            {
                base.WndProc(ref m);
                if ((int)m.Result == HTCLIENT)
                {
                    try
                    {
                        long lp = m.LParam.ToInt64();
                        int sx = unchecked((short)(lp & 0xFFFF));
                        int sy = unchecked((short)((lp >> 16) & 0xFFFF));
                        Point p = PointToClient(new Point(sx, sy));
                        int hit = HitTestResizeBorder(p);
                        if (hit != 0) m.Result = (IntPtr)hit;
                    }
                    catch { }
                }
                return;
            }
            if (m.Msg == WM_GETMINMAXINFO && Resizable)
            {
                base.WndProc(ref m);
                try
                {
                    MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                    Size min = MinTrackSize;
                    Rectangle wa = Screen.FromRectangle(Bounds).WorkingArea;
                    int maxW = Math.Max(min.Width, wa.Width);
                    int maxH = Math.Max(min.Height, wa.Height);
                    mmi.ptMinTrackSize.X = min.Width;
                    mmi.ptMinTrackSize.Y = min.Height;
                    mmi.ptMaxTrackSize.X = maxW;
                    mmi.ptMaxTrackSize.Y = maxH;
                    Marshal.StructureToPtr(mmi, m.LParam, true);
                }
                catch { }
                return;
            }
            if (m.Msg == WM_EXITSIZEMOVE)
            {
                base.WndProc(ref m);
                try { OnUserBoundsChangeEnd(); }
                catch { }
                return;
            }
            base.WndProc(ref m);
        }

        private int HitTestResizeBorder(Point p)
        {
            int w = Width, h = Height;
            int b = Math.Max(3, Ui.S(5));
            int c = Math.Max(8, Ui.S(12));
            bool left = p.X < b, right = p.X >= w - b, top = p.Y < b, bottom = p.Y >= h - b;
            bool lc = p.X < c, rc = p.X >= w - c, tc = p.Y < c, bc = p.Y >= h - c;
            if (tc && lc) return 13; // HTTOPLEFT
            if (tc && rc) return 14; // HTTOPRIGHT
            if (bc && lc) return 16; // HTBOTTOMLEFT
            if (bc && rc) return 17; // HTBOTTOMRIGHT
            if (left) return 10;     // HTLEFT
            if (right) return 11;    // HTRIGHT
            if (top) return 12;      // HTTOP
            if (bottom) return 15;   // HTBOTTOM
            return 0;
        }

        // Called after a user finishes moving / resizing the window.
        protected virtual void OnUserBoundsChangeEnd()
        {
        }
    }
}
