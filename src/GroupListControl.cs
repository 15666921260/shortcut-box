using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShortcutBox
{
    public class GroupListControl : Control
    {
        private List<GroupData> groups = new List<GroupData>();
        public event EventHandler SelectionChanged;
        public event EventHandler OpenRequested;
        public event EventHandler RenameRequested;
        public event EventHandler DeleteRequested;

        private int selected = -1;
        private int hover = -1;
        private int scroll = 0;

        private bool scrollbarDrag = false;
        private int scrollbarStartY = 0;
        private int scrollbarStartScroll = 0;
        private int scrollbarTravel = 1;

        public GroupListControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.StandardClick |
                     ControlStyles.StandardDoubleClick, true);
            BackColor = Theme.Bg;
            TabStop = true;
        }

        public List<GroupData> Items
        {
            get { return groups; }
            set
            {
                groups = value ?? new List<GroupData>();
                selected = -1;
                hover = -1;
                scroll = 0;
                Invalidate();
            }
        }

        public int SelectedIndex { get { return selected; } }

        public GroupData SelectedGroup
        {
            get { return (selected >= 0 && selected < groups.Count) ? groups[selected] : null; }
        }

        public void SelectGroup(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i] != null && groups[i].Id == id)
                {
                    SelectIndex(i);
                    return;
                }
            }
        }

        public void SelectIndex(int index)
        {
            if (index >= groups.Count) index = groups.Count - 1;
            if (index < 0) index = -1;
            if (index == selected)
            {
                Invalidate();
                return;
            }
            selected = index;
            if (selected >= 0) ScrollIntoView(selected);
            Invalidate();
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        public void ReloadData()
        {
            if (selected >= groups.Count) selected = groups.Count - 1;
            if (groups.Count == 0) selected = -1;
            hover = -1;
            if (scroll > MaxScroll) scroll = MaxScroll;
            if (scroll < 0) scroll = 0;
            Invalidate();
        }

        // ---------- layout ----------

        private int PadX { get { return Ui.S(8); } }
        private int PadTop { get { return Ui.S(10); } }
        private int PadBottom { get { return Ui.S(10); } }
        private int RowH { get { return Ui.S(64); } }
        private int Gap { get { return Ui.S(6); } }
        private int Reserve { get { return Ui.S(7); } }

        private int ContentHeight
        {
            get
            {
                int n = groups.Count;
                if (n == 0) return 0;
                return PadTop + n * RowH + (n - 1) * Gap + PadBottom;
            }
        }

        private int MaxScroll { get { return Math.Max(0, ContentHeight - Height); } }

        private Rectangle RowRect(int index)
        {
            int reserve = MaxScroll > 0 ? Reserve : 0;
            return new Rectangle(PadX, PadTop + index * (RowH + Gap) - scroll,
                Width - 2 * PadX - reserve, RowH);
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < groups.Count; i++)
                if (RowRect(i).Contains(p)) return i;
            return -1;
        }

        private void ScrollIntoView(int index)
        {
            if (index < 0 || index >= groups.Count) return;
            int top = PadTop + index * (RowH + Gap);
            int bottom = top + RowH;
            if (top - PadTop < scroll) SetScroll(top - PadTop);
            else if (bottom + PadBottom > scroll + Height) SetScroll(bottom + PadBottom - Height);
        }

        private void SetScroll(int value)
        {
            if (value < 0) value = 0;
            int max = MaxScroll;
            if (value > max) value = max;
            if (value != scroll)
            {
                scroll = value;
                Invalidate();
            }
        }

        // ---------- painting ----------

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            float rad = Ui.SF(Theme.CardRadius);
            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath cp = Theme.RoundPath(card.X, card.Y, card.Width, card.Height, rad))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, cp);
                using (Pen pen = new Pen(Theme.Border, 0.8f)) g.DrawPath(pen, cp);
            }

            if (groups.Count == 0)
            {
                PaintEmpty(g);
                return;
            }

            GraphicsState state = g.Save();
            using (GraphicsPath clip = Theme.RoundPath(1, 1, Width - 2, Height - 2, Math.Max(1f, rad - 1f)))
                g.SetClip(clip, CombineMode.Intersect);
            for (int i = 0; i < groups.Count; i++)
            {
                Rectangle r = RowRect(i);
                if (r.Bottom < -Gap || r.Top > Height + Gap) continue;
                PaintRow(g, i, r);
            }
            g.Restore(state);

            if (MaxScroll > 0) PaintScrollbar(g);
        }

        private void PaintRow(Graphics g, int index, Rectangle r)
        {
            GroupData grp = groups[index];
            if (grp == null) return;
            bool isSelected = index == selected;
            bool isHover = index == hover;
            RectangleF rr = new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            if (isSelected)
            {
                Theme.FillRound(g, Theme.AccentSoft, rr, Ui.SF(Theme.TileRadius));
                Theme.DrawRound(g, Theme.AccentSoftBorder, rr, Ui.SF(Theme.TileRadius), 0.8f);
            }
            else if (isHover)
            {
                Theme.FillRound(g, Theme.Hover, rr, Ui.SF(Theme.TileRadius));
            }

            int icon = Ui.S(44);
            int ix = r.X + Ui.S(14);
            int iy = r.Y + (r.Height - icon) / 2;
            Image img = IconService.GetGroupImage(grp);
            if (img != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(img, new Rectangle(ix, iy, icon, icon));
            }
            else
            {
                Color c1, c2;
                IconService.GetFallbackGradient(grp.Id, out c1, out c2);
                using (GraphicsPath p = Theme.RoundPath(ix, iy, icon, icon, Ui.SF(10f)))
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(ix, iy, icon + 1, icon + 1), c1, c2, 45f))
                    g.FillPath(br, p);
            }

            int tx = ix + icon + Ui.S(14);
            int rightPad = Ui.S(42);
            int tw = Math.Max(10, r.Right - tx - rightPad);
            TextRenderer.DrawText(g, grp.Name ?? "", Theme.FontGroupName,
                new Rectangle(tx, r.Y + Ui.S(11), tw, Ui.S(26)), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            bool hasEntry = DesktopEntryService.HasValidEntry(grp);
            string sub = Lang.F(hasEntry ? "list_sub_created" : "list_sub_missing", grp.Items.Count);
            int subY = r.Y + Ui.S(37);
            int dot = Ui.S(7);
            float dy = subY + Ui.S(10) - dot / 2f;
            using (GraphicsPath dp = Theme.RoundPath(tx, dy, dot, dot, dot / 2f))
            using (SolidBrush db = new SolidBrush(hasEntry ? Theme.DotOn : Theme.DotOff))
                g.FillPath(db, dp);
            TextRenderer.DrawText(g, sub, Theme.FontSmall,
                new Rectangle(tx + Ui.S(12), subY, Math.Max(10, tw - Ui.S(12)), Ui.S(20)), Theme.SubText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            float cx = r.Right - Ui.S(25), cy = r.Y + r.Height / 2f;
            float k = Ui.Scale;
            using (Pen pen = new Pen(isSelected ? Theme.Accent : Theme.Faint, 1.6f * k))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - 2.5f * k, cy - 5.5f * k),
                    new PointF(cx + 3f * k, cy),
                    new PointF(cx - 2.5f * k, cy + 5.5f * k)
                });
            }
        }

        private void PaintEmpty(Graphics g)
        {
            int d = Ui.S(66);
            int cx = Width / 2;
            int cy = Height / 2;
            RectangleF circle = new RectangleF(cx - d / 2f, cy - Ui.S(82), d, d);
            using (GraphicsPath cp = Theme.RoundPath(circle.X, circle.Y, circle.Width, circle.Height, circle.Width / 2f))
            using (SolidBrush b = new SolidBrush(Theme.AccentSoft))
                g.FillPath(b, cp);
            float k = Ui.Scale;
            float pcx = circle.X + circle.Width / 2f, pcy = circle.Y + circle.Height / 2f;
            using (Pen pen = new Pen(Theme.Accent, 2.4f * k))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, pcx - 9f * k, pcy, pcx + 9f * k, pcy);
                g.DrawLine(pen, pcx, pcy - 9f * k, pcx, pcy + 9f * k);
            }
            TextRenderer.DrawText(g, Lang.T("list_empty_title"), Theme.FontEmptyTitle,
                new Rectangle(0, cy - Ui.S(4), Width, Ui.S(30)), Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Lang.T("list_empty_sub"), Theme.FontSmall,
                new Rectangle(Ui.S(20), cy + Ui.S(30), Width - Ui.S(40), Ui.S(24)), Theme.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private RectangleF ScrollThumb()
        {
            int trackTop = PadTop + Ui.S(4);
            int trackH = Height - PadTop - PadBottom - Ui.S(8);
            if (trackH < 10) trackH = 10;
            int ch = Math.Max(1, ContentHeight);
            int thumbH = Math.Max(Ui.S(28), (int)(trackH * ((float)Height / ch)));
            if (thumbH > trackH) thumbH = trackH;
            int max = MaxScroll;
            int thumbY = trackTop + (int)((trackH - thumbH) * (max > 0 ? (double)scroll / max : 0));
            return new RectangleF(Width - Ui.S(11), thumbY, Ui.S(5), thumbH);
        }

        private void PaintScrollbar(Graphics g)
        {
            RectangleF t = ScrollThumb();
            Color c = scrollbarDrag ? Theme.ScrollbarThumbActive : Theme.ScrollbarThumb;
            Theme.FillRound(g, c, t, t.Width / 2f);
        }

        // ---------- input ----------

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left && MaxScroll > 0)
            {
                RectangleF thumb = ScrollThumb();
                RectangleF hit = new RectangleF(thumb.X - Ui.S(5), thumb.Y, thumb.Width + Ui.S(10), thumb.Height);
                if (hit.Contains(e.Location))
                {
                    scrollbarDrag = true;
                    scrollbarStartY = e.Y;
                    scrollbarStartScroll = scroll;
                    int trackH = Height - PadTop - PadBottom - Ui.S(8);
                    scrollbarTravel = Math.Max(1, (int)(trackH - thumb.Height));
                    Capture = true;
                    return;
                }
            }
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
            {
                int idx = HitTest(e.Location);
                hover = idx;
                SelectIndex(idx);
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (scrollbarDrag)
            {
                int dy = e.Y - scrollbarStartY;
                int delta = (int)Math.Round((double)dy * MaxScroll / Math.Max(1, scrollbarTravel));
                SetScroll(scrollbarStartScroll + delta);
                return;
            }
            int h = HitTest(e.Location);
            if (h != hover)
            {
                hover = h;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (scrollbarDrag)
            {
                scrollbarDrag = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && scrollbarDrag)
            {
                scrollbarDrag = false;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != -1)
            {
                hover = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = HitTest(e.Location);
            if (idx >= 0)
            {
                if (selected != idx) SelectIndex(idx);
                if (OpenRequested != null) OpenRequested(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (MaxScroll <= 0) return;
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines <= 0) lines = 3;
            int step = Ui.S(28f) * lines;
            SetScroll(scroll - e.Delta * step / 120);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (scroll > MaxScroll) scroll = MaxScroll;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Up || k == Keys.Down || k == Keys.Enter || k == Keys.Home || k == Keys.End)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (groups.Count == 0)
            {
                base.OnKeyDown(e);
                return;
            }
            if (e.KeyCode == Keys.Up)
            {
                SelectIndex(selected <= 0 ? 0 : selected - 1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                SelectIndex(selected < 0 ? 0 : Math.Min(groups.Count - 1, selected + 1));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home)
            {
                SelectIndex(0);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.End)
            {
                SelectIndex(groups.Count - 1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                if (selected < 0) SelectIndex(0);
                if (OpenRequested != null && selected >= 0) OpenRequested(this, EventArgs.Empty);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                if (selected >= 0 && RenameRequested != null) RenameRequested(this, EventArgs.Empty);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                if (selected >= 0 && DeleteRequested != null) DeleteRequested(this, EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
    }
}
