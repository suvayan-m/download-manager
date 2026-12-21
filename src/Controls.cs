using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LocalIdm
{
    public class TableColumn
    {
        public string Header;
        public int Width;
        public bool Fill;
        public bool Center;

        public TableColumn(string header, int width)
        {
            Header = header;
            Width = width;
        }
    }

    public class TableRow
    {
        public string Key;
        public string[] Cells;
        public Bitmap Icon;
        public Color TextColor = Color.FromArgb(45, 55, 70);
        public int StatusCol = -1;
        public Color StatusColor = Color.FromArgb(45, 55, 70);
        public int ProgressCol = -1;
        public int ProgressPct = -1;
        public string ProgressText = "";
        public string ProgressStatus = "";
    }

    // A fully owner-painted, double-buffered table.
    // It has no native row handles, so hover and value changes do not flicker.
    public class GridTable : Control
    {
        public readonly List<TableColumn> Columns = new List<TableColumn>();
        public List<TableRow> Rows = new List<TableRow>();
        public int RowHeight = 26;
        public int HeaderHeight = 28;
        public string EmptyText = "";
        public int SelectedIndex = -1;

        private VScrollBar vbar;
        private int scrollY = 0;
        private int hoverIndex = -1;
        private bool syncScroll = false;
        private Font headerFont;
        private Font barFont;

        public event EventHandler SelectionChanged;
        public event EventHandler RowDoubleClicked;

        public GridTable()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Color.White;
            TabStop = true;
            headerFont = new Font("Segoe UI", 9F, FontStyle.Bold);
            barFont = new Font("Segoe UI", 8F, FontStyle.Bold);

            vbar = new VScrollBar();
            vbar.Visible = false;
            vbar.TabStop = false;
            vbar.Width = 17;
            vbar.ValueChanged += new EventHandler(delegate(object s, EventArgs e)
            {
                if (syncScroll) return;
                scrollY = vbar.Value;
                Invalidate();
            });
            Controls.Add(vbar);
        }

        public TableRow SelectedRow
        {
            get
            {
                if (SelectedIndex < 0 || SelectedIndex >= Rows.Count) return null;
                return Rows[SelectedIndex];
            }
        }

        private static bool RowEquals(TableRow a, TableRow b)
        {
            if (a.Key != b.Key || a.Icon != b.Icon || a.TextColor != b.TextColor) return false;
            if (a.StatusCol != b.StatusCol || a.StatusColor != b.StatusColor) return false;
            if (a.ProgressCol != b.ProgressCol || a.ProgressPct != b.ProgressPct ||
                a.ProgressText != b.ProgressText || a.ProgressStatus != b.ProgressStatus) return false;
            if (a.Cells.Length != b.Cells.Length) return false;
            for (int i = 0; i < a.Cells.Length; i++)
            {
                if (a.Cells[i] != b.Cells[i]) return false;
            }
            return true;
        }

        public void SetRows(List<TableRow> newRows)
        {
            bool sameKeys = Rows.Count == newRows.Count;
            if (sameKeys)
            {
                for (int i = 0; i < newRows.Count; i++)
                {
                    if (Rows[i].Key != newRows[i].Key) { sameKeys = false; break; }
                }
            }
            if (sameKeys)
            {
                bool changed = false;
                for (int i = 0; i < newRows.Count; i++)
                {
                    if (!RowEquals(Rows[i], newRows[i])) { changed = true; break; }
                }
                if (!changed) return;
                Rows = newRows;
                if (SelectedIndex >= Rows.Count) SelectedIndex = -1;
            }
            else
            {
                string keep = SelectedRow != null ? SelectedRow.Key : null;
                Rows = newRows;
                int idx = -1;
                if (keep != null)
                {
                    for (int i = 0; i < Rows.Count; i++)
                    {
                        if (Rows[i].Key == keep) { idx = i; break; }
                    }
                }
                SelectedIndex = idx;
            }
            UpdateScroll();
            Invalidate();
        }

        private int ViewWidth
        {
            get { return Math.Max(10, Width - (vbar.Visible ? vbar.Width : 0)); }
        }

        private int VisibleHeight
        {
            get { return Math.Max(1, Height - HeaderHeight); }
        }

        private Rectangle[] ColumnRects(int viewW)
        {
            Rectangle[] rects = new Rectangle[Columns.Count];
            int fixedW = 0;
            int fillIdx = -1;
            for (int i = 0; i < Columns.Count; i++)
            {
                if (Columns[i].Fill) fillIdx = i;
                else fixedW += Columns[i].Width;
            }
            int fillW = fillIdx >= 0 ? Math.Max(80, viewW - fixedW) : 0;
            int x = 0;
            for (int i = 0; i < Columns.Count; i++)
            {
                int w = (i == fillIdx) ? fillW : Columns[i].Width;
                rects[i] = new Rectangle(x, 0, w, HeaderHeight);
                x += w;
            }
            return rects;
        }

        private void UpdateScroll()
        {
            int total = Rows.Count * RowHeight;
            int viewH = VisibleHeight;
            bool need = total > viewH;
            int max = Math.Max(0, total - viewH);
            if (scrollY > max) scrollY = max;
            if (scrollY < 0) scrollY = 0;
            syncScroll = true;
            if (vbar.Visible != need) vbar.Visible = need;
            if (need)
            {
                vbar.Bounds = new Rectangle(Width - vbar.Width, HeaderHeight, vbar.Width, viewH);
                vbar.Minimum = 0;
                vbar.Maximum = max;
                vbar.LargeChange = Math.Max(1, viewH);
                vbar.SmallChange = RowHeight;
                vbar.Value = Math.Min(scrollY, max);
            }
            syncScroll = false;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScroll();
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateScroll();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            int viewW = ViewWidth;
            Rectangle[] cols = ColumnRects(viewW);

            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, 0, 0, viewW, Height);

            Region oldClip = g.Clip;
            g.SetClip(new Rectangle(0, HeaderHeight, viewW, Math.Max(0, Height - HeaderHeight)));
            int first = scrollY / RowHeight;
            int last = Math.Min(Rows.Count - 1, (scrollY + VisibleHeight) / RowHeight);
            for (int i = first; i <= last; i++) DrawRow(g, Rows[i], i, cols, viewW);
            if (Rows.Count == 0 && EmptyText.Length > 0)
                UiDraw.DrawCentered(g, EmptyText, Font, new Rectangle(0, HeaderHeight, viewW, Math.Max(1, Height - HeaderHeight)), Color.FromArgb(140, 150, 165));
            g.Clip = oldClip;

            DrawHeader(g, cols, viewW);
        }

        private void DrawHeader(Graphics g, Rectangle[] cols, int viewW)
        {
            Rectangle hr = new Rectangle(0, 0, viewW, HeaderHeight);
            using (LinearGradientBrush lb = new LinearGradientBrush(hr, Color.FromArgb(236, 244, 253), Color.FromArgb(212, 229, 247), 90f))
                g.FillRectangle(lb, hr);
            using (Pen sep = new Pen(Color.FromArgb(178, 199, 222)))
            {
                for (int i = 0; i < cols.Length; i++)
                {
                    int right = cols[i].Right;
                    if (right < viewW) g.DrawLine(sep, right - 1, 5, right - 1, HeaderHeight - 5);
                }
                g.DrawLine(sep, 0, HeaderHeight - 1, viewW, HeaderHeight - 1);
            }
            for (int i = 0; i < cols.Length; i++)
            {
                Rectangle tr = new Rectangle(cols[i].X + 8, 0, Math.Max(4, cols[i].Width - 12), HeaderHeight);
                TextRenderer.DrawText(g, Columns[i].Header, headerFont, tr, Color.FromArgb(18, 66, 116),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private void DrawRow(Graphics g, TableRow row, int index, Rectangle[] cols, int viewW)
        {
            int y = HeaderHeight + index * RowHeight - scrollY;
            Rectangle rr = new Rectangle(0, y, viewW, RowHeight);
            Color bg = index == SelectedIndex ? Color.FromArgb(207, 228, 251)
                : (index == hoverIndex ? Color.FromArgb(231, 242, 254)
                : (index % 2 == 0 ? Color.White : Color.FromArgb(245, 249, 253)));
            using (SolidBrush b = new SolidBrush(bg)) g.FillRectangle(b, rr);
            using (Pen p = new Pen(Color.FromArgb(230, 237, 245))) g.DrawLine(p, rr.Left, rr.Bottom - 1, rr.Right, rr.Bottom - 1);

            for (int c = 0; c < cols.Length && c < row.Cells.Length; c++)
            {
                Rectangle cell = new Rectangle(cols[c].X, y, cols[c].Width, RowHeight);
                if (c == row.ProgressCol)
                {
                    Rectangle bar = new Rectangle(cell.X + 6, y + (RowHeight - 12) / 2, cell.Width - 12, 12);
                    if (row.ProgressPct >= 0)
                        UiDraw.DrawBar(g, bar, row.ProgressPct, row.ProgressText, UiDraw.FillFor(row.ProgressStatus), barFont);
                    else
                        UiDraw.DrawCentered(g, row.ProgressText, Font, bar, Color.FromArgb(110, 120, 135));
                    continue;
                }
                if (c == 0 && row.Icon != null && cell.Width > 30)
                    g.DrawImage(row.Icon, cell.X + 7, y + (RowHeight - 16) / 2, 16, 16);
                int textX = cell.X + ((c == 0 && row.Icon != null) ? 28 : 8);
                Rectangle tr = new Rectangle(textX, y, cell.Right - textX - 4, RowHeight);
                if (tr.Width < 4) continue;
                Color col = c == row.StatusCol ? row.StatusColor : row.TextColor;
                if (Columns[c].Center)
                    UiDraw.DrawCentered(g, row.Cells[c], Font, new Rectangle(cell.X, y, cell.Width, RowHeight), col);
                else
                    TextRenderer.DrawText(g, row.Cells[c], Font, tr, col,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis |
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private int RowIndexAt(int y)
        {
            if (y < HeaderHeight) return -1;
            int idx = (y - HeaderHeight + scrollY) / RowHeight;
            if (idx < 0 || idx >= Rows.Count) return -1;
            return idx;
        }

        private void EnsureVisible(int idx)
        {
            int top = idx * RowHeight;
            int bottom = top + RowHeight;
            int viewH = VisibleHeight;
            if (top < scrollY) scrollY = top;
            else if (bottom > scrollY + viewH) scrollY = bottom - viewH;
            UpdateScroll();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            int idx = RowIndexAt(e.Y);
            if (idx >= 0)
            {
                if (SelectedIndex != idx)
                {
                    SelectedIndex = idx;
                    if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                    Invalidate();
                }
                if (e.Button == MouseButtons.Left && e.Clicks >= 2 && RowDoubleClicked != null)
                {
                    RowDoubleClicked(this, EventArgs.Empty);
                }
            }
            else if (e.Button == MouseButtons.Left && SelectedIndex != -1)
            {
                SelectedIndex = -1;
                if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = RowIndexAt(e.Y);
            if (idx != hoverIndex)
            {
                hoverIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1)
            {
                hoverIndex = -1;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int max = Math.Max(0, Rows.Count * RowHeight - VisibleHeight);
            if (max <= 0) return;
            int delta = -(e.Delta / 120) * RowHeight * 3;
            scrollY = Math.Max(0, Math.Min(max, scrollY + delta));
            UpdateScroll();
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.PageUp ||
                keyData == Keys.PageDown || keyData == Keys.Home || keyData == Keys.End) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Rows.Count == 0) return;
            int idx = SelectedIndex;
            if (e.KeyCode == Keys.Down) idx = Math.Min(Rows.Count - 1, idx + 1);
            else if (e.KeyCode == Keys.Up) idx = Math.Max(0, idx <= 0 ? 0 : idx - 1);
            else if (e.KeyCode == Keys.PageDown) idx = Math.Min(Rows.Count - 1, (idx < 0 ? 0 : idx) + Math.Max(1, VisibleHeight / RowHeight));
            else if (e.KeyCode == Keys.PageUp) idx = Math.Max(0, idx - Math.Max(1, VisibleHeight / RowHeight));
            else if (e.KeyCode == Keys.Home) idx = 0;
            else if (e.KeyCode == Keys.End) idx = Rows.Count - 1;
            else if (e.KeyCode == Keys.Enter)
            {
                if (idx >= 0 && RowDoubleClicked != null) RowDoubleClicked(this, EventArgs.Empty);
                return;
            }
            else return;
            if (idx != SelectedIndex)
            {
                SelectedIndex = idx;
                if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                EnsureVisible(idx);
                Invalidate();
            }
            e.Handled = true;
        }
    }

    // A button that draws its own icon and text, centered as one group, both axes.
    public class IconButton : Button
    {
        public bool Primary = false;
        private bool hover = false;
        private bool down = false;

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 9F);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs mevent) { base.OnMouseDown(mevent); down = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs mevent) { base.OnMouseUp(mevent); down = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            Color parentBack = Parent != null ? Parent.BackColor : Color.White;
            g.Clear(parentBack);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            Color back, border, fore;
            if (Primary)
            {
                back = !Enabled ? Color.FromArgb(170, 196, 224)
                    : (down ? Color.FromArgb(14, 84, 160) : (hover ? Color.FromArgb(42, 130, 217) : Color.FromArgb(26, 111, 196)));
                border = Color.FromArgb(14, 84, 160);
                fore = Color.White;
            }
            else
            {
                back = !Enabled ? Color.FromArgb(240, 243, 247)
                    : (down ? Color.FromArgb(190, 216, 246) : (hover ? Color.FromArgb(214, 232, 251) : Color.White));
                border = Color.FromArgb(176, 196, 219);
                fore = Enabled ? Color.FromArgb(35, 70, 115) : Color.FromArgb(160, 170, 182);
            }
            using (GraphicsPath path = UiDraw.RoundPath(r, 5))
            {
                using (SolidBrush b = new SolidBrush(back)) g.FillPath(b, path);
                using (Pen p = new Pen(border)) g.DrawPath(p, path);
            }
            g.SmoothingMode = SmoothingMode.Default;

            Size txtSize = TextRenderer.MeasureText(g, Text, Font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int imgW = Image != null ? Image.Width : 0;
            int gap = (Image != null && Text.Length > 0) ? 6 : 0;
            int totalW = imgW + gap + txtSize.Width;
            int x = Math.Max(2, (Width - totalW) / 2);
            if (Image != null)
            {
                int iy = (Height - Image.Height) / 2;
                if (Enabled) g.DrawImage(Image, x, iy, Image.Width, Image.Height);
                else ControlPaint.DrawImageDisabled(g, Image, x, iy, back);
                x += imgW + gap;
            }
            int ty = (Height - txtSize.Height) / 2;
            TextRenderer.DrawText(g, Text, Font, new Point(x, ty), fore,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
