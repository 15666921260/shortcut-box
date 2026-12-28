using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShortcutBox
{
    public class FilesDroppedEventArgs : EventArgs
    {
        public string[] Files { get; private set; }
        public FilesDroppedEventArgs(string[] files) { Files = files; }
    }

    /// <summary>
    /// Fixed-cell shortcut grid. Every shortcut owns a cell (Slot); dragging onto another tile
    /// swaps the two cells, dragging onto an empty cell leaves the source cell empty. Cells are
    /// laid out row-major for the current column count, so empty gaps are preserved.
    /// </summary>
    public class IconGrid : Control
    {
        private List<ShortcutItem> items = new List<ShortcutItem>();
        public Func<ShortcutItem, Image> ImageProvider;

        public event EventHandler LaunchRequested;
        public event EventHandler DeleteRequested;
        public event EventHandler DataChanged;
        public event EventHandler<FilesDroppedEventArgs> FilesDropped;

        private int selected = -1;
        private int hover = -1;
        private int scroll = 0;

        private int pressedIndex = -1;
        private Point pressPoint;
        private bool dragCandidate = false;
        private bool dragging = false;
        private int dragIndex = -1;
        private Point dragPoint;
        private int dropSlot = -1;
        private Rectangle dropCellRect = Rectangle.Empty;

        private bool scrollbarDrag = false;
        private int scrollbarStartY = 0;
        private int scrollbarStartScroll = 0;
        private int scrollbarTravel = 1;

        private bool dragOverFiles = false;
        private Timer autoScrollTimer;

        private TextBox editBox;
        private int editIndex = -1;

        public IconGrid()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.StandardClick |
                     ControlStyles.StandardDoubleClick, true);
            BackColor = Theme.Bg;
            TabStop = true;
            AllowDrop = true;
            autoScrollTimer = new Timer();
            autoScrollTimer.Interval = 45;
            autoScrollTimer.Tick += delegate
            {
                if (!dragging) return;
                AutoScrollStep();
                ComputeDropTarget(dragPoint);
                Invalidate();
            };
        }

        // ---------- public API ----------

        public List<ShortcutItem> Items
        {
            get { return items; }
            set
            {
                items = value ?? new List<ShortcutItem>();
                EnsureSlots();
                selected = -1;
                hover = -1;
                scroll = 0;
                CancelRenameInternal();
                ResetDragState();
                Invalidate();
            }
        }

        public int SelectedIndex { get { return selected; } }

        public ShortcutItem SelectedItem
        {
            get { return (selected >= 0 && selected < items.Count) ? items[selected] : null; }
        }

        public bool IsEditing { get { return editIndex >= 0; } }

        private void EnsureSlots()
        {
            Storage.NormalizeSlots(items);
        }

        public void ReloadItems()
        {
            if (editIndex >= 0) EndRename(false);
            EnsureSlots();
            if (selected >= items.Count) selected = items.Count - 1;
            if (items.Count == 0) selected = -1;
            hover = -1;
            ResetDragState();
            if (scroll > MaxScroll) scroll = MaxScroll;
            if (scroll < 0) scroll = 0;
            Invalidate();
        }

        public void SelectIndex(int index)
        {
            if (index < 0) index = -1;
            if (index >= items.Count) index = items.Count - 1;
            selected = index;
            if (selected >= 0) ScrollIntoView(selected);
            Invalidate();
        }

        public void BeginRename(int index)
        {
            if (index < 0 || index >= items.Count) return;
            if (editIndex >= 0) EndRename(true);
            SelectIndex(index);
            Rectangle r = TileRect(index);
            TextBox tb = new TextBox();
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Font = Theme.FontLabel;
            tb.Text = items[index].Name;
            tb.TextAlign = HorizontalAlignment.Center;
            tb.MaxLength = 60;
            tb.BackColor = Theme.InputBg;
            tb.ForeColor = Theme.Text;
            int bw = r.Width - Ui.S(4);
            int bh = Ui.S(24);
            int bx = r.X + Ui.S(2);
            int by = r.Y + Ui.S(9) + IconSize + Ui.S(8);
            if (by + bh > Height - PadBottom) by = Height - PadBottom - bh;
            if (by < PadTop) by = PadTop;
            tb.Bounds = new Rectangle(bx, by, bw, bh);
            tb.KeyDown += EditBox_KeyDown;
            tb.LostFocus += EditBox_LostFocus;
            editIndex = index;
            editBox = tb;
            Controls.Add(tb);
            tb.Focus();
            tb.SelectAll();
        }

        // ---------- layout ----------

        private int PadX { get { return Ui.S(14); } }
        private int PadTop { get { return Ui.S(12); } }
        private int PadBottom { get { return Ui.S(14); } }
        private int TileW { get { return Ui.S(104); } }
        private int TileH { get { return Ui.S(102); } }
        private int GapX { get { return Ui.S(6); } }
        private int GapY { get { return Ui.S(6); } }
        private int IconSize { get { return Ui.S(52); } }
        private int Reserve { get { return Ui.S(7); } }

        private int Columns
        {
            get
            {
                int usable = Width - 2 * PadX - Reserve;
                int cols = (usable + GapX) / (TileW + GapX);
                return Math.Max(1, cols);
            }
        }

        private int Slot(int itemIndex)
        {
            ShortcutItem it = items[itemIndex];
            return (it != null && it.Slot >= 0) ? it.Slot : 0;
        }

        private int MaxSlot
        {
            get
            {
                int max = -1;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] == null) continue;
                    int s = Slot(i);
                    if (s > max) max = s;
                }
                return max;
            }
        }

        private int Rows
        {
            get
            {
                if (items.Count == 0) return 0;
                int max = MaxSlot;
                if (max < 0) return 0;
                return max / Columns + 1;
            }
        }

        private int ContentHeight
        {
            get
            {
                int rows = Rows;
                if (rows == 0) return 0;
                return PadTop + rows * TileH + (rows - 1) * GapY + PadBottom;
            }
        }

        private int MaxScroll { get { return Math.Max(0, ContentHeight - Height); } }

        private int GridStartX
        {
            get
            {
                int cols = Columns;
                int gridW = cols * TileW + (cols - 1) * GapX;
                int reserve = MaxScroll > 0 ? Reserve : 0;
                return Math.Max(PadX, (Width - reserve - gridW) / 2);
            }
        }

        private Rectangle TileRectForSlot(int slot)
        {
            if (slot < 0) slot = 0;
            int cols = Columns;
            int row = slot / cols;
            int col = slot % cols;
            return new Rectangle(GridStartX + col * (TileW + GapX),
                PadTop + row * (TileH + GapY) - scroll, TileW, TileH);
        }

        private Rectangle TileRect(int itemIndex)
        {
            return TileRectForSlot(Slot(itemIndex));
        }

        private int ItemIndexAtSlot(int slot)
        {
            if (slot < 0) return -1;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && Slot(i) == slot) return i;
            }
            return -1;
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && TileRect(i).Contains(p)) return i;
            }
            return -1;
        }

        private void ScrollIntoView(int index)
        {
            if (index < 0 || index >= items.Count) return;
            int cols = Columns;
            int row = Slot(index) / cols;
            int top = PadTop + row * (TileH + GapY);
            int bottom = top + TileH;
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

            if (items.Count == 0)
            {
                PaintEmpty(g);
                if (dragOverFiles) PaintDropOverlay(g);
                return;
            }

            GraphicsState state = g.Save();
            using (GraphicsPath clip = Theme.RoundPath(1, 1, Width - 2, Height - 2, Math.Max(1f, rad - 1f)))
                g.SetClip(clip, CombineMode.Intersect);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null) continue;
                Rectangle r = TileRect(i);
                if (r.Bottom < -PadTop || r.Top > Height + PadTop) continue;
                PaintTile(g, i, r);
            }
            if (dragging) PaintDropTarget(g);
            g.Restore(state);

            if (MaxScroll > 0) PaintScrollbar(g);
            if (dragOverFiles) PaintDropOverlay(g);
        }

        private void PaintTile(Graphics g, int index, Rectangle r)
        {
            ShortcutItem item = items[index];
            bool isSelected = (index == selected);
            bool isHover = (index == hover) && !dragging;
            RectangleF tr = new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            float tileRad = Ui.SF(Theme.TileRadius);
            if (isSelected)
            {
                Theme.FillRound(g, Theme.AccentSoft, tr, tileRad);
                Theme.DrawRound(g, Theme.AccentSoftBorder, tr, tileRad, 0.8f);
            }
            else if (isHover)
            {
                Theme.FillRound(g, Theme.Hover, tr, tileRad);
            }

            if (dragging && index == dragIndex)
            {
                using (Pen pen = new Pen(Color.FromArgb(130, Theme.Accent), 1.3f))
                {
                    pen.DashStyle = DashStyle.Dash;
                    using (GraphicsPath p = Theme.RoundPath(tr.X + 2, tr.Y + 2, tr.Width - 4, tr.Height - 4, tileRad))
                        g.DrawPath(pen, p);
                }
                return;
            }

            int icon = IconSize;
            int ix = r.X + (r.Width - icon) / 2;
            int iy = r.Y + Ui.S(9);
            Image img = ImageProvider != null ? ImageProvider(item) : null;
            if (img != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(img, new Rectangle(ix, iy, icon, icon));
            }
            else
            {
                int inset = Ui.S(2);
                DrawLetterIcon(g, new Rectangle(ix + inset, iy + inset, icon - inset * 2, icon - inset * 2), item.Name);
            }

            Rectangle labelRect = new Rectangle(r.X + Ui.S(3), iy + icon + Ui.S(6), r.Width - Ui.S(6), Ui.S(34));
            TextRenderer.DrawText(g, item.Name ?? "", Theme.FontLabel, labelRect, Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
        }

        private void DrawLetterIcon(Graphics g, Rectangle rect, string name)
        {
            Color c1, c2;
            IconService.GetFallbackGradient(name, out c1, out c2);
            using (GraphicsPath p = Theme.RoundPath(rect.X, rect.Y, rect.Width, rect.Height, Ui.SF(10f)))
            using (LinearGradientBrush br = new LinearGradientBrush(
                new Rectangle(rect.X, rect.Y, rect.Width + 1, rect.Height + 1), c1, c2, 45f))
            {
                g.FillPath(br, p);
            }
            string ch = "?";
            if (!string.IsNullOrEmpty(name))
            {
                string n = name.TrimStart();
                if (n.Length >= 2 && char.IsSurrogatePair(n[0], n[1])) ch = n.Substring(0, 2);
                else if (n.Length > 0) ch = n.Substring(0, 1).ToUpperInvariant();
            }
            TextRenderer.DrawText(g, ch, Theme.FontLetter, rect, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        // Highlights the destination cell while dragging. Solid outline = occupied (swap),
        // dashed outline = empty slot (move and leave a gap).
        private void PaintDropTarget(Graphics g)
        {
            if (dropSlot < 0 || dropCellRect.IsEmpty) return;
            if (dragIndex >= 0 && dragIndex < items.Count && dropSlot == Slot(dragIndex)) return;
            Rectangle r = dropCellRect;
            RectangleF tr = new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            bool swap = ItemIndexAtSlot(dropSlot) >= 0;
            float rad = Ui.SF(Theme.TileRadius);
            Theme.FillRound(g, Color.FromArgb(swap ? 46 : 24, Theme.Accent), tr, rad);
            using (Pen pen = new Pen(Theme.Accent, swap ? 2f : 1.5f))
            {
                if (!swap) pen.DashStyle = DashStyle.Dash;
                using (GraphicsPath p = Theme.RoundPath(tr.X, tr.Y, tr.Width, tr.Height, rad))
                    g.DrawPath(pen, p);
            }
        }

        private void PaintEmpty(Graphics g)
        {
            int d = Ui.S(66);
            int cx = Width / 2;
            int cy = Height / 2;
            RectangleF circle = new RectangleF(cx - d / 2f, cy - Ui.S(88), d, d);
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
            TextRenderer.DrawText(g, Lang.T("grid_empty_title"), Theme.FontEmptyTitle,
                new Rectangle(0, cy - Ui.S(8), Width, Ui.S(30)), Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Lang.T("grid_empty_sub"), Theme.FontSmall,
                new Rectangle(Ui.S(20), cy + Ui.S(26), Width - Ui.S(40), Ui.S(24)), Theme.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void PaintDropOverlay(Graphics g)
        {
            float rad = Ui.SF(Theme.CardRadius);
            RectangleF r = new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f);
            using (GraphicsPath p = Theme.RoundPath(r.X, r.Y, r.Width, r.Height, rad))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(26, Theme.Accent))) g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(210, Theme.Accent), 1.5f)) g.DrawPath(pen, p);
            }
            string text = Lang.T("grid_drop_overlay");
            Size sz = TextRenderer.MeasureText(text, Theme.FontBold, Size.Empty, TextFormatFlags.NoPadding);
            int pw = sz.Width + Ui.S(34);
            int ph = Ui.S(36);
            RectangleF pill = new RectangleF((Width - pw) / 2f, (Height - ph) / 2f, pw, ph);
            Theme.FillRound(g, Theme.Accent, pill, ph / 2f);
            TextRenderer.DrawText(g, text, Theme.FontBold, Rectangle.Round(pill), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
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

        // ---------- drag: swap / move into empty cell ----------

        private void ResetDragState()
        {
            if (autoScrollTimer != null) autoScrollTimer.Stop();
            pressedIndex = -1;
            dragCandidate = false;
            dragging = false;
            dragIndex = -1;
            dropSlot = -1;
            dropCellRect = Rectangle.Empty;
            scrollbarDrag = false;
            Cursor = Cursors.Default;
            if (Capture) Capture = false;
        }

        private void ComputeDropTarget(Point p)
        {
            dropSlot = -1;
            dropCellRect = Rectangle.Empty;
            if (items.Count == 0) return;
            // Releasing outside the grid cancels the drag.
            if (p.X < 0 || p.Y < 0 || p.X >= Width || p.Y >= Height) return;

            int cols = Columns;
            int x0 = GridStartX;
            int col = (int)Math.Floor((p.X - x0 + GapX / 2.0) / (TileW + GapX));
            if (col < 0) col = 0;
            if (col >= cols) col = cols - 1;

            int y = p.Y - PadTop + scroll;
            int row = (int)Math.Floor((y + GapY / 2.0) / (TileH + GapY));
            if (row < 0) row = 0;
            int maxRow = Math.Max(0, (scroll + Height - PadBottom - PadTop - GapY / 2) / (TileH + GapY));
            if (row > maxRow) row = maxRow;

            int slot = row * cols + col;
            dropSlot = slot;
            dropCellRect = TileRectForSlot(slot);
        }

        private void AutoScrollStep()
        {
            if (!dragging) return;
            int margin = Ui.S(28);
            int step = Ui.S(10);
            if (dragPoint.Y < PadTop + margin) SetScroll(scroll - step);
            else if (dragPoint.Y > Height - PadBottom - margin) SetScroll(scroll + step);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (editIndex >= 0) EndRename(true);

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

            int idx = HitTest(e.Location);
            if (e.Button == MouseButtons.Right)
            {
                selected = idx;
                hover = idx;
                Invalidate();
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                selected = idx;
                hover = idx;
                Invalidate();
                if (idx >= 0)
                {
                    pressedIndex = idx;
                    pressPoint = e.Location;
                    dragCandidate = true;
                    Capture = true;
                }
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
            if (dragCandidate && pressedIndex >= 0 && pressedIndex < items.Count)
            {
                if (!dragging && (Math.Abs(e.X - pressPoint.X) > Ui.S(5) || Math.Abs(e.Y - pressPoint.Y) > Ui.S(5)))
                {
                    dragging = true;
                    dragIndex = pressedIndex;
                    dragPoint = e.Location;
                    hover = -1;
                    Cursor = Cursors.SizeAll;
                    autoScrollTimer.Start();
                    ComputeDropTarget(e.Location);
                    Invalidate();
                }
                if (dragging)
                {
                    dragPoint = e.Location;
                    AutoScrollStep();
                    ComputeDropTarget(e.Location);
                    Invalidate();
                    return;
                }
            }
            if (!dragging)
            {
                int h = HitTest(e.Location);
                if (h != hover)
                {
                    hover = h;
                    Invalidate();
                }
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
                return;
            }
            if (dragging)
            {
                int from = dragIndex;
                int targetSlot = dropSlot;
                dragging = false;
                dragCandidate = false;
                pressedIndex = -1;
                autoScrollTimer.Stop();
                Cursor = Cursors.Default;
                if (Capture) Capture = false;
                dragIndex = -1;
                dropSlot = -1;
                dropCellRect = Rectangle.Empty;

                if (targetSlot >= 0 && from >= 0 && from < items.Count && items[from] != null)
                {
                    ShortcutItem src = items[from];
                    int srcSlot = Slot(from);
                    if (targetSlot != srcSlot)
                    {
                        int other = ItemIndexAtSlot(targetSlot);
                        if (other >= 0 && other != from && items[other] != null)
                        {
                            // Swap the two occupied cells.
                            items[other].Slot = srcSlot;
                            src.Slot = targetSlot;
                        }
                        else
                        {
                            // Move into an empty cell; the source cell stays empty.
                            src.Slot = targetSlot;
                        }
                        selected = from;
                        ScrollIntoView(selected);
                        if (DataChanged != null) DataChanged(this, EventArgs.Empty);
                    }
                }
                hover = HitTest(e.Location);
                Invalidate();
                return;
            }
            dragCandidate = false;
            pressedIndex = -1;
            if (Capture) Capture = false;
            Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && (dragging || dragCandidate))
            {
                bool wasDragging = dragging;
                dragging = false;
                dragCandidate = false;
                pressedIndex = -1;
                dragIndex = -1;
                dropSlot = -1;
                dropCellRect = Rectangle.Empty;
                if (autoScrollTimer != null) autoScrollTimer.Stop();
                Cursor = Cursors.Default;
                if (wasDragging) Invalidate();
            }
            if (!Capture && scrollbarDrag)
            {
                scrollbarDrag = false;
                Invalidate();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = HitTest(e.Location);
            if (idx >= 0 && idx == selected && editIndex < 0)
            {
                if (LaunchRequested != null) LaunchRequested(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!dragging && hover != -1)
            {
                hover = -1;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (MaxScroll <= 0) return;
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines <= 0) lines = 3;
            int step = Ui.S(30f) * lines;
            int amount = e.Delta * step / 120;
            SetScroll(scroll - amount);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (scroll > MaxScroll) scroll = MaxScroll;
            Invalidate();
        }

        // ---------- keyboard ----------

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down ||
                k == Keys.Home || k == Keys.End || k == Keys.Enter)
                return true;
            return base.IsInputKey(keyData);
        }

        private int FirstIndexBySlot()
        {
            int best = -1, bestSlot = int.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null) continue;
                int s = Slot(i);
                if (s < bestSlot) { bestSlot = s; best = i; }
            }
            return best;
        }

        private int LastIndexBySlot()
        {
            int best = -1, bestSlot = -1;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null) continue;
                int s = Slot(i);
                if (s > bestSlot) { bestSlot = s; best = i; }
            }
            return best;
        }

        // Moves cell-by-cell in a direction, skipping empty cells, and returns the item found there.
        private int FindIndexInDirection(int fromIndex, int dCol, int dRow)
        {
            if (fromIndex < 0 || fromIndex >= items.Count) return -1;
            int cols = Columns;
            int slot = Slot(fromIndex);
            int row = slot / cols;
            int col = slot % cols;
            int maxRow = MaxSlot / cols;
            while (true)
            {
                col += dCol;
                row += dRow;
                if (col < 0 || col >= cols || row < 0) return -1;
                if (dRow > 0 && row > maxRow) return -1;
                int idx = ItemIndexAtSlot(row * cols + col);
                if (idx >= 0) return idx;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (editIndex >= 0 || items.Count == 0)
            {
                base.OnKeyDown(e);
                return;
            }
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right || e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {
                if (selected < 0)
                {
                    SelectIndex(FirstIndexBySlot());
                }
                else
                {
                    int dCol = e.KeyCode == Keys.Left ? -1 : (e.KeyCode == Keys.Right ? 1 : 0);
                    int dRow = e.KeyCode == Keys.Up ? -1 : (e.KeyCode == Keys.Down ? 1 : 0);
                    int target = FindIndexInDirection(selected, dCol, dRow);
                    if (target >= 0) SelectIndex(target);
                }
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home)
            {
                SelectIndex(FirstIndexBySlot());
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.End)
            {
                SelectIndex(LastIndexBySlot());
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                if (selected < 0) SelectIndex(FirstIndexBySlot());
                if (LaunchRequested != null) LaunchRequested(this, EventArgs.Empty);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                if (selected >= 0) BeginRename(selected);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                if (selected >= 0 && DeleteRequested != null) DeleteRequested(this, EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        // ---------- inline rename ----------

        private void EditBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                EndRename(true);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                EndRename(false);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void EditBox_LostFocus(object sender, EventArgs e)
        {
            if (editIndex >= 0) EndRename(true);
        }

        private void CancelRenameInternal()
        {
            if (editIndex >= 0) EndRename(false);
        }

        private void EndRename(bool commit)
        {
            if (editIndex < 0) return;
            int idx = editIndex;
            string text = editBox != null ? editBox.Text.Trim() : "";
            TextBox tb = editBox;
            editBox = null;
            editIndex = -1;
            if (tb != null)
            {
                tb.KeyDown -= EditBox_KeyDown;
                tb.LostFocus -= EditBox_LostFocus;
                Controls.Remove(tb);
                tb.Dispose();
            }
            if (commit && idx >= 0 && idx < items.Count && text.Length > 0 && text != items[idx].Name)
            {
                items[idx].Name = text;
                if (DataChanged != null) DataChanged(this, EventArgs.Empty);
            }
            Focus();
            Invalidate();
        }

        // ---------- external file drag & drop ----------

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            if (drgevent.Data != null && drgevent.Data.GetDataPresent(DataFormats.FileDrop))
            {
                drgevent.Effect = DragDropEffects.Copy;
                dragOverFiles = true;
                Invalidate();
            }
            else
            {
                drgevent.Effect = DragDropEffects.None;
            }
        }

        protected override void OnDragOver(DragEventArgs drgevent)
        {
            base.OnDragOver(drgevent);
            if (drgevent.Data != null && drgevent.Data.GetDataPresent(DataFormats.FileDrop))
            {
                drgevent.Effect = DragDropEffects.Copy;
                if (!dragOverFiles)
                {
                    dragOverFiles = true;
                    Invalidate();
                }
            }
            else
            {
                drgevent.Effect = DragDropEffects.None;
            }
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            dragOverFiles = false;
            Invalidate();
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            dragOverFiles = false;
            Invalidate();
            try
            {
                string[] files = drgevent.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0 && FilesDropped != null)
                    FilesDropped(this, new FilesDroppedEventArgs(files));
            }
            catch { }
        }
    }
}
