using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShortcutBox
{
    public enum ButtonKind
    {
        Primary,
        Secondary,
        Ghost,
        Danger
    }

    public class ModernButton : Control
    {
        private bool hover;
        private bool pressed;

        public ButtonKind Kind { get; set; }
        public bool UseSmallFont { get; set; }

        public ModernButton()
        {
            Kind = ButtonKind.Secondary;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Theme.Bg;
            Font = Theme.FontButton;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }

        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                pressed = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool was = pressed;
            pressed = false;
            Invalidate();
            base.OnMouseUp(e);
            if (was && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location) && Enabled)
                OnClick(EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float rad = Ui.SF(Theme.ControlRadius);
            RectangleF r = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
            Color fill = Color.Transparent;
            Color border = Color.Empty;
            Color textColor = Theme.Text;
            bool hasBorder = false;

            if (!Enabled)
            {
                if (Kind == ButtonKind.Primary)
                {
                    fill = Theme.PrimaryDisabledBg;
                    textColor = Color.White;
                }
                else
                {
                    fill = Theme.ButtonDisabledBg;
                    border = Theme.ButtonDisabledBorder;
                    textColor = Theme.ButtonDisabledText;
                    hasBorder = true;
                }
            }
            else if (Kind == ButtonKind.Primary)
            {
                fill = pressed ? Theme.AccentDark : (hover ? Theme.AccentHover : Theme.Accent);
                textColor = Color.White;
            }
            else if (Kind == ButtonKind.Ghost)
            {
                fill = pressed ? Theme.GhostPressed : (hover ? Theme.GhostHover : Color.Transparent);
                textColor = hover ? Theme.Text : Theme.SubText;
            }
            else
            {
                bool danger = Kind == ButtonKind.Danger;
                if (pressed)
                    fill = danger ? Theme.DangerPressed : Theme.ButtonPressed;
                else if (hover)
                    fill = danger ? Theme.DangerSoft : Theme.ButtonHover;
                else
                    fill = Theme.ButtonBg;
                if (danger)
                    border = hover ? Theme.DangerHoverBorder : Theme.DangerBorder;
                else
                    border = hover ? Theme.ButtonBorderHover : Theme.ButtonBorder;
                textColor = danger ? Theme.Danger : Theme.Text;
                hasBorder = true;
            }

            if (fill.A > 0)
            {
                using (GraphicsPath p = Theme.RoundPath(r.X, r.Y, r.Width, r.Height, rad))
                using (SolidBrush b = new SolidBrush(fill))
                    g.FillPath(b, p);
            }
            if (hasBorder)
            {
                using (GraphicsPath p = Theme.RoundPath(r.X, r.Y, r.Width, r.Height, rad))
                using (Pen pen = new Pen(border, 0.8f))
                    g.DrawPath(pen, p);
            }
            if (Focused && Enabled)
            {
                RectangleF fr = new RectangleF(1.75f, 1.75f, Width - 3.5f, Height - 3.5f);
                Color fc = Kind == ButtonKind.Primary ? Color.FromArgb(140, 255, 255, 255)
                    : (Kind == ButtonKind.Danger ? Color.FromArgb(150, Theme.Danger) : Color.FromArgb(170, Theme.Accent));
                using (GraphicsPath p = Theme.RoundPath(fr.X, fr.Y, fr.Width, fr.Height, Math.Max(1f, rad - 1.2f)))
                using (Pen pen = new Pen(fc, 1.2f))
                    g.DrawPath(pen, p);
            }

            TextRenderer.DrawText(g, Text ?? "", Font, ClientRectangle, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    public enum TitleButtonKind
    {
        Minimize,
        Close,
        Theme,
        Language,
        Exit
    }

    public class TitleButton : Control
    {
        private bool hover;
        private bool pressed;
        public TitleButtonKind Kind { get; set; }

        public TitleButton()
        {
            Kind = TitleButtonKind.Close;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool was = pressed;
            pressed = false;
            Invalidate();
            base.OnMouseUp(e);
            if (was && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
                OnClick(EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            if (hover || pressed)
            {
                Color fill = Kind == TitleButtonKind.Close
                    ? (pressed ? Theme.TitleClosePressed : Theme.Danger)
                    : (pressed ? Theme.TitleButtonPressed : Theme.TitleButtonHover);
                Theme.FillRound(g, fill, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Ui.SF(5f));
            }
            Color glyph = (Kind == TitleButtonKind.Close && (hover || pressed)) ? Color.White
                : ((hover || pressed) ? Theme.Text : Theme.SubText);
            float cx = Width / 2f, cy = Height / 2f;
            float k = Ui.Scale;

            if (Kind == TitleButtonKind.Minimize)
            {
                using (Pen pen = new Pen(glyph, 1.5f * k))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - 5f * k, cy, cx + 5f * k, cy);
                }
            }
            else if (Kind == TitleButtonKind.Close)
            {
                using (Pen pen = new Pen(glyph, 1.5f * k))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    float d = 4.5f * k;
                    g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d);
                    g.DrawLine(pen, cx + d, cy - d, cx - d, cy + d);
                }
            }
            else if (Kind == TitleButtonKind.Language)
            {
                // Globe glyph: outer circle, inner meridian ellipse and equator line.
                float r = 5.4f * k;
                using (Pen pen = new Pen(glyph, 1.4f * k))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawEllipse(pen, cx - r, cy - r, r * 2f, r * 2f);
                    g.DrawEllipse(pen, cx - r * 0.45f, cy - r, r * 0.9f, r * 2f);
                    g.DrawLine(pen, cx - r, cy, cx + r, cy);
                }
            }
            else if (Kind == TitleButtonKind.Exit)
            {
                // Power glyph: open ring with a vertical bar at the top.
                float r = 4.9f * k;
                using (Pen pen = new Pen(glyph, 1.5f * k))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, cx - r, cy - r + 0.7f * k, r * 2f, r * 2f, -50f, 280f);
                    g.DrawLine(pen, cx, cy - r - 0.3f * k, cx, cy - 0.4f * k);
                }
            }
            else
            {
                // In light mode show a moon (click to switch to dark); in dark mode show a sun.
                if (Theme.DarkMode)
                {
                    float r = 2.5f * k;
                    using (SolidBrush b = new SolidBrush(glyph))
                        g.FillEllipse(b, cx - r, cy - r, r * 2f, r * 2f);
                    using (Pen pen = new Pen(glyph, 1.4f * k))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        for (int i = 0; i < 8; i++)
                        {
                            double a = i * Math.PI / 4.0;
                            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                            g.DrawLine(pen, cx + c * 4.5f * k, cy + s * 4.5f * k, cx + c * 6.4f * k, cy + s * 6.4f * k);
                        }
                    }
                }
                else
                {
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.FillMode = FillMode.Alternate;
                        p.AddEllipse(cx - 5.2f * k, cy - 5.2f * k, 10.4f * k, 10.4f * k);
                        p.AddEllipse(cx - 1.4f * k, cy - 6.8f * k, 10.4f * k, 10.4f * k);
                        using (SolidBrush b = new SolidBrush(glyph))
                            g.FillPath(b, p);
                    }
                }
            }
        }
    }

    public class RoundedTextBox : Control
    {
        private readonly TextBox box;

        public override string Text
        {
            get { return box.Text; }
            set { box.Text = value ?? ""; }
        }

        public int MaxLength
        {
            get { return box.MaxLength; }
            set { box.MaxLength = value; }
        }

        public RoundedTextBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Bg;
            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.Font = Theme.Font;
            box.ForeColor = Theme.Text;
            box.BackColor = Theme.InputBg;
            box.TabStop = true;
            Controls.Add(box);
            box.TextChanged += delegate
            {
                Invalidate();
                base.OnTextChanged(EventArgs.Empty);
            };
            box.GotFocus += delegate { Invalidate(); };
            box.LostFocus += delegate { Invalidate(); };
        }

        public void RefreshTheme()
        {
            BackColor = Theme.Bg;
            if (box != null)
            {
                box.BackColor = Theme.InputBg;
                box.ForeColor = Theme.Text;
                box.Font = Theme.Font;
            }
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutBox();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            LayoutBox();
        }

        private void LayoutBox()
        {
            if (box == null) return;
            int pad = Ui.S(11);
            int h = Math.Max(Ui.S(18), box.PreferredHeight);
            int w = Math.Max(10, Width - pad * 2);
            int y = Math.Max(0, (Height - h) / 2);
            box.SetBounds(pad, y, w, h);
        }

        public void FocusInput()
        {
            box.Focus();
            box.SelectAll();
        }

        public void SelectAll()
        {
            box.SelectAll();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            box.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            bool focused = box.Focused;
            RectangleF r = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath p = Theme.RoundPath(r.X, r.Y, r.Width, r.Height, Ui.SF(Theme.ControlRadius)))
            {
                using (SolidBrush b = new SolidBrush(Theme.InputBg)) g.FillPath(b, p);
                using (Pen pen = new Pen(focused ? Theme.Accent : Theme.InputBorder, focused ? 1.3f : 0.8f))
                    g.DrawPath(pen, p);
            }
        }
    }

    public class ThemedCheckBox : Control
    {
        private bool hover;
        private bool isChecked;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked != value)
                {
                    isChecked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public ThemedCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Theme.Bg;
            Font = Theme.FontSmall;
            ForeColor = Theme.Text;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Focus();
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
                Checked = !Checked;
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            float k = Ui.Scale;
            int bs = Ui.S(16);
            float x = Ui.S(2);
            float y = (Height - bs) / 2f;
            RectangleF box = new RectangleF(x + 0.5f, y + 0.5f, bs - 1f, bs - 1f);
            float rad = Ui.SF(4f);
            if (isChecked)
            {
                Color fill = hover ? Theme.AccentHover : Theme.Accent;
                Theme.FillRound(g, fill, box, rad);
                using (Pen pen = new Pen(Color.White, 1.8f * k))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new PointF[]
                    {
                        new PointF(x + bs * 0.25f, y + bs * 0.53f),
                        new PointF(x + bs * 0.43f, y + bs * 0.71f),
                        new PointF(x + bs * 0.76f, y + bs * 0.32f)
                    });
                }
            }
            else
            {
                using (GraphicsPath p = Theme.RoundPath(box.X, box.Y, box.Width, box.Height, rad))
                {
                    using (SolidBrush b = new SolidBrush(Theme.InputBg)) g.FillPath(b, p);
                    Color border = (hover || Focused) ? Theme.Accent : (hover ? Theme.ButtonBorderHover : Theme.InputBorder);
                    using (Pen pen = new Pen(border, (hover || Focused) ? 1.2f : 0.8f)) g.DrawPath(pen, p);
                }
            }
            int tx = (int)Math.Ceiling(x + bs + Ui.S(8));
            Rectangle tr = new Rectangle(tx, 0, Math.Max(10, Width - tx), Height);
            TextRenderer.DrawText(g, Text ?? "", Font, tr, Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public class OptionCard : Control
    {
        private bool hover;
        private bool pressed;

        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string Glyph { get; set; }

        public OptionCard()
        {
            Title = "";
            Subtitle = "";
            Glyph = "";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool was = pressed;
            pressed = false;
            Invalidate();
            base.OnMouseUp(e);
            if (was && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
                OnClick(EventArgs.Empty);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
            float rad = Ui.SF(Theme.CardRadius);
            Color fill = pressed ? Theme.AccentSoft : (hover ? Theme.OptionHoverBg : Theme.Card);
            Color border = (hover || Focused) ? Theme.Accent : Theme.Border;
            using (GraphicsPath p = Theme.RoundPath(r.X, r.Y, r.Width, r.Height, rad))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(border, (hover || Focused) ? 1.2f : 0.8f)) g.DrawPath(pen, p);
            }
            int d = Ui.S(34);
            RectangleF circle = new RectangleF(Ui.S(15), (Height - d) / 2f, d, d);
            using (GraphicsPath cp = Theme.RoundPath(circle.X, circle.Y, circle.Width, circle.Height, circle.Width / 2f))
            using (SolidBrush cb = new SolidBrush(Theme.AccentSoft))
                g.FillPath(cb, cp);
            TextRenderer.DrawText(g, Glyph ?? "", Theme.FontBold, Rectangle.Round(circle), Theme.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            int tx = Ui.S(62);
            int rightPad = Ui.S(34);
            int tw = Math.Max(10, Width - tx - rightPad);
            TextRenderer.DrawText(g, Title ?? "", Theme.FontBold, new Rectangle(tx, Ui.S(9), tw, Ui.S(24)), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Subtitle ?? "", Theme.FontSmall, new Rectangle(tx, Ui.S(33), tw, Ui.S(20)), Theme.SubText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            float cx = Width - Ui.S(22), cy = Height / 2f;
            float k = Ui.Scale;
            using (Pen pen = new Pen(Theme.Faint, 1.5f * k))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - 2.5f * k, cy - 5f * k),
                    new PointF(cx + 2.5f * k, cy),
                    new PointF(cx - 2.5f * k, cy + 5f * k)
                });
            }
        }
    }
}
