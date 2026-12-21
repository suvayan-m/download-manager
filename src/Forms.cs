using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace LocalIdm
{
    public class IdmColorTable : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin { get { return Color.FromArgb(232, 242, 252); } }
        public override Color MenuStripGradientEnd { get { return Color.FromArgb(214, 231, 248); } }
        public override Color ToolStripDropDownBackground { get { return Color.White; } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(240, 246, 252); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(240, 246, 252); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(240, 246, 252); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(204, 226, 250); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(204, 226, 250); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(204, 226, 250); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(120, 170, 225); } }
        public override Color MenuBorder { get { return Color.FromArgb(160, 190, 220); } }
        public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(212, 230, 250); } }
        public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(212, 230, 250); } }
        public override Color SeparatorDark { get { return Color.FromArgb(196, 212, 230); } }
        public override Color SeparatorLight { get { return Color.White; } }
        public override Color ToolStripGradientBegin { get { return Color.FromArgb(242, 247, 253); } }
        public override Color ToolStripGradientMiddle { get { return Color.FromArgb(238, 245, 252); } }
        public override Color ToolStripGradientEnd { get { return Color.FromArgb(230, 240, 251); } }
        public override Color ToolStripBorder { get { return Color.FromArgb(186, 204, 224); } }
        public override Color ButtonSelectedGradientBegin { get { return Color.FromArgb(204, 226, 250); } }
        public override Color ButtonSelectedGradientEnd { get { return Color.FromArgb(204, 226, 250); } }
        public override Color ButtonSelectedBorder { get { return Color.FromArgb(120, 170, 225); } }
        public override Color ButtonPressedGradientBegin { get { return Color.FromArgb(178, 210, 245); } }
        public override Color ButtonPressedGradientEnd { get { return Color.FromArgb(178, 210, 245); } }
        public override Color ButtonPressedBorder { get { return Color.FromArgb(80, 140, 205); } }
        public override Color ButtonCheckedGradientBegin { get { return Color.FromArgb(214, 232, 250); } }
        public override Color ButtonCheckedGradientEnd { get { return Color.FromArgb(214, 232, 250); } }
    }

    public class CategoryItem
    {
        public string Key;
        public string Title;
        public Color Color;
        public Bitmap Icon;

        public CategoryItem(string key, string title, Color color, Bitmap icon)
        {
            Key = key;
            Title = title;
            Color = color;
            Icon = icon;
        }

        public override string ToString() { return Title; }
    }

    // A Panel with double buffering, used for the progress bar in the details window.
    public class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }
    }

    internal static class UiDraw
    {
        public static GraphicsPath RoundPath(Rectangle r, int radius)
        {
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color FillFor(string status)
        {
            if (status == "Completed" || status == "Done") return Color.FromArgb(58, 166, 85);
            if (status == "Downloading" || status == "Active") return Color.FromArgb(43, 127, 212);
            if (status == "Paused") return Color.FromArgb(224, 154, 26);
            if (status == "Error") return Color.FromArgb(200, 70, 60);
            return Color.FromArgb(154, 167, 181);
        }

        // Draw text centered in a rectangle using measured, padding-free text.
        public static void DrawCentered(Graphics g, string txt, Font font, Rectangle r, Color color)
        {
            if (string.IsNullOrEmpty(txt) || r.Width < 2 || r.Height < 2) return;
            Size sz = TextRenderer.MeasureText(g, txt, font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int x = r.X + (r.Width - sz.Width) / 2;
            int y = r.Y + (r.Height - sz.Height) / 2;
            TextRenderer.DrawText(g, txt, font, new Point(x, y), color,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        public static void DrawBar(Graphics g, Rectangle bar, int pct, string txt, Color fill, Font font)
        {
            if (bar.Width < 12 || bar.Height < 4) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath bgp = RoundPath(bar, Math.Min(5, bar.Height / 2)))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(221, 229, 238)))
                g.FillPath(b, bgp);
            if (pct > 0)
            {
                int w = (int)Math.Round((bar.Width - 2) * Math.Min(100, pct) / 100.0);
                if (w > 0)
                {
                    Rectangle fr = new Rectangle(bar.X + 1, bar.Y + 1, Math.Max(w, 5), bar.Height - 2);
                    using (GraphicsPath fp = RoundPath(fr, Math.Min(4, (bar.Height - 2) / 2)))
                    using (SolidBrush fb = new SolidBrush(fill))
                        g.FillPath(fb, fp);
                }
            }
            g.SmoothingMode = SmoothingMode.Default;
            if (txt == null || txt.Length == 0) return;
            Color tc = pct >= 55 ? Color.White : Color.FromArgb(40, 55, 70);
            DrawCentered(g, txt, font, bar, tc);
        }
    }

    public class MainForm : Form
    {
        private DownloadEngine engine;
        private bool startHidden;
        private string waitItemId;

        private MenuStrip menu;
        private ToolStrip toolbar;
        private SplitContainer split;
        private StatusStrip status;
        private GridTable list;
        private ListBox cats;
        private ToolStripStatusLabel lblTotal;
        private ToolStripStatusLabel lblSpeed;
        private ToolStripStatusLabel lblLimit;
        private ToolStripStatusLabel lblClip;
        private System.Windows.Forms.Timer timer;
        private ToolStripMenuItem miClipboard;
        private string lastClipText = "";
        private int clipCounter = 0;

        private CategoryItem[] catItems;
        private Dictionary<string, int> counts = new Dictionary<string, int>();
        private bool catsDirty = false;
        private Bitmap[] stateIcons;

        public MainForm(DownloadEngine eng, bool hidden, string waitId)
        {
            engine = eng;
            startHidden = hidden;
            waitItemId = waitId;
            Text = "Local IDM - Learning Clone";
            Width = 1120;
            Height = 660;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(860, 460);
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(245, 248, 252);
            Icon = Icons.AppIcon();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            stateIcons = new Bitmap[] {
                Icons.Downloading(16), Icons.Queued(16), Icons.Paused(16), Icons.Completed(16), Icons.Errors(16)
            };

            BuildBody();
            BuildMenu();
            BuildToolbar();
            BuildStatus();

            // Dock layout runs from the last child to the first.
            // The Fill control must be processed last, so it goes first in this list.
            Controls.SetChildIndex(split, 0);
            Controls.SetChildIndex(toolbar, 1);
            Controls.SetChildIndex(menu, 2);
            Controls.SetChildIndex(status, 3);
            MainMenuStrip = menu;

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 500;
            timer.Tick += new EventHandler(OnTick);
            timer.Start();

            FormClosing += new FormClosingEventHandler(OnClosing);
            Load += new EventHandler(OnLoad);
            Shown += new EventHandler(OnShown);
        }

        private void OnLoad(object sender, EventArgs e)
        {
            // The SplitContainer is still at its default size in the constructor,
            // so set the panel width here, after the form has its real size.
            try { split.SplitterDistance = 205; } catch { }
            RefreshList();
        }

        private void OnShown(object sender, EventArgs e)
        {
            if (startHidden)
            {
                ShowInTaskbar = false;
                WindowState = FormWindowState.Minimized;
            }
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            engine.PauseAll();
        }

        private void BuildMenu()
        {
            menu = new MenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new IdmColorTable());
            menu.BackColor = Color.FromArgb(226, 238, 251);
            menu.ImageScalingSize = new Size(16, 16);
            menu.Padding = new Padding(4, 2, 0, 2);

            ToolStripMenuItem tasks = new ToolStripMenuItem("&Tasks");
            tasks.DropDownItems.Add(MenuItem("&Add new download...", Icons.Add(16), new EventHandler(OnAddUrl)));
            tasks.DropDownItems.Add(MenuItem("Add &batch download...", Icons.Batch(16), new EventHandler(OnAddBatch)));
            tasks.DropDownItems.Add(MenuItem("Add batch download from &clipboard", Icons.Batch(16), new EventHandler(OnBatchFromClipboard)));
            tasks.DropDownItems.Add(new ToolStripSeparator());
            tasks.DropDownItems.Add(MenuItem("Speed &limiter...", Icons.Speed(16), new EventHandler(OnSpeedLimit)));
            tasks.DropDownItems.Add(MenuItem("&Options...", Icons.Options(16), new EventHandler(OnOptions)));

            miClipboard = new ToolStripMenuItem("&Monitor clipboard for links");
            miClipboard.Checked = engine.State.ClipboardMonitor;
            miClipboard.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                engine.State.ClipboardMonitor = !engine.State.ClipboardMonitor;
                miClipboard.Checked = engine.State.ClipboardMonitor;
                engine.Save();
            });
            tasks.DropDownItems.Add(miClipboard);

            tasks.DropDownItems.Add(new ToolStripSeparator());
            tasks.DropDownItems.Add(MenuItem("E&xit", null, new EventHandler(delegate(object s, EventArgs e) { Close(); })));
            menu.Items.Add(tasks);

            ToolStripMenuItem downloads = new ToolStripMenuItem("&Downloads");
            downloads.DropDownItems.Add(MenuItem("&Start / Resume", Icons.Play(16), new EventHandler(delegate(object s, EventArgs e) { StartSelected(); })));
            downloads.DropDownItems.Add(MenuItem("&Pause / Stop", Icons.Pause(16), new EventHandler(delegate(object s, EventArgs e) { PauseSelected(); })));
            downloads.DropDownItems.Add(new ToolStripSeparator());
            downloads.DropDownItems.Add(MenuItem("Stop &all", Icons.Pause(16), new EventHandler(delegate(object s, EventArgs e) { engine.PauseAll(); RefreshList(); })));
            downloads.DropDownItems.Add(MenuItem("Start &queued", Icons.BatchQueue(16), new EventHandler(delegate(object s, EventArgs e) { engine.StartQueued(); RefreshList(); })));
            downloads.DropDownItems.Add(MenuItem("&Restart download", Icons.Restart(16), new EventHandler(delegate(object s, EventArgs e) { RestartSelected(); })));
            downloads.DropDownItems.Add(new ToolStripSeparator());
            downloads.DropDownItems.Add(MenuItem("&Details...", Icons.Info(16), new EventHandler(delegate(object s, EventArgs e) { ShowDetails(); })));
            downloads.DropDownItems.Add(MenuItem("&Open file", Icons.Document(16), new EventHandler(delegate(object s, EventArgs e) { OpenSelectedFile(); })));
            downloads.DropDownItems.Add(MenuItem("Open &folder", Icons.Folder(16), new EventHandler(delegate(object s, EventArgs e) { OpenSelectedFolder(); })));
            downloads.DropDownItems.Add(MenuItem("&Copy URL", Icons.Copy(16), new EventHandler(delegate(object s, EventArgs e) { CopySelectedUrl(); })));
            downloads.DropDownItems.Add(new ToolStripSeparator());
            downloads.DropDownItems.Add(MenuItem("&Remove", Icons.Remove(16), new EventHandler(delegate(object s, EventArgs e) { RemoveSelected(); })));
            downloads.DropDownItems.Add(MenuItem("Remove all &completed", Icons.RemoveDone(16), new EventHandler(delegate(object s, EventArgs e) { engine.DeleteCompleted(); RefreshList(); })));
            menu.Items.Add(downloads);

            ToolStripMenuItem view = new ToolStripMenuItem("&View");
            ToolStripMenuItem allItem = MenuItem("&All downloads", Icons.All(16), new EventHandler(delegate(object s, EventArgs e) { cats.SelectedIndex = 0; }));
            allItem.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            view.DropDownItems.Add(allItem);
            view.DropDownItems.Add(new ToolStripSeparator());
            for (int i = 1; i < catItems.Length; i++)
            {
                int idx = i;
                view.DropDownItems.Add(MenuItem(catItems[i].Title, catItems[i].Icon, new EventHandler(delegate(object s, EventArgs e) { cats.SelectedIndex = idx; })));
            }
            view.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem refresh = MenuItem("&Refresh", null, new EventHandler(delegate(object s, EventArgs e) { RefreshList(); }));
            refresh.ShortcutKeys = Keys.F5;
            view.DropDownItems.Add(refresh);
            menu.Items.Add(view);

            ToolStripMenuItem help = new ToolStripMenuItem("&Help");
            help.DropDownItems.Add(MenuItem("&About Local IDM...", Icons.AppBitmap(16), new EventHandler(delegate(object s, EventArgs e)
            {
                using (AboutDialog d = new AboutDialog()) d.ShowDialog(this);
            })));
            menu.Items.Add(help);

            Controls.Add(menu);
        }

        private ToolStripMenuItem MenuItem(string text, Bitmap icon, EventHandler handler)
        {
            ToolStripMenuItem mi = new ToolStripMenuItem(text);
            if (icon != null) mi.Image = icon;
            mi.Click += handler;
            return mi;
        }

        private ToolStripMenuItem MenuItem(string text, EventHandler handler)
        {
            return MenuItem(text, null, handler);
        }

        private ToolStripButton ToolButton(string text, Bitmap icon, string tip, EventHandler handler)
        {
            ToolStripButton b = new ToolStripButton(text);
            b.Image = icon;
            b.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            b.TextImageRelation = TextImageRelation.ImageBeforeText;
            b.ToolTipText = tip;
            b.AutoSize = true;
            b.Padding = new Padding(5, 2, 5, 2);
            b.Margin = new Padding(1, 1, 1, 1);
            b.Click += handler;
            return b;
        }

        private void BuildToolbar()
        {
            toolbar = new ToolStrip();
            toolbar.GripStyle = ToolStripGripStyle.Hidden;
            toolbar.Renderer = new ToolStripProfessionalRenderer(new IdmColorTable());
            toolbar.ImageScalingSize = new Size(16, 16);
            toolbar.Padding = new Padding(4, 3, 4, 3);
            toolbar.Items.Add(ToolButton("Add URL", Icons.Add(16), "Add a new download", new EventHandler(OnAddUrl)));
            toolbar.Items.Add(ToolButton("Add Batch", Icons.Batch(16), "Add several URLs at once", new EventHandler(OnAddBatch)));
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(ToolButton("Resume", Icons.Play(16), "Start or resume the selected download", new EventHandler(delegate(object s, EventArgs e) { StartSelected(); })));
            toolbar.Items.Add(ToolButton("Stop", Icons.Pause(16), "Pause the selected download", new EventHandler(delegate(object s, EventArgs e) { PauseSelected(); })));
            toolbar.Items.Add(ToolButton("Remove", Icons.Remove(16), "Remove the selected download", new EventHandler(delegate(object s, EventArgs e) { RemoveSelected(); })));
            toolbar.Items.Add(ToolButton("Remove Completed", Icons.RemoveDone(16), "Remove all completed downloads", new EventHandler(delegate(object s, EventArgs e) { engine.DeleteCompleted(); RefreshList(); })));
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(ToolButton("Details", Icons.Info(16), "Show the download details and connections", new EventHandler(delegate(object s, EventArgs e) { ShowDetails(); })));
            toolbar.Items.Add(ToolButton("Options", Icons.Options(16), "Change settings", new EventHandler(OnOptions)));
            toolbar.Items.Add(ToolButton("Speed Limit", Icons.Speed(16), "Set the speed limit", new EventHandler(OnSpeedLimit)));
            Controls.Add(toolbar);
        }

        private void BuildBody()
        {
            catItems = new CategoryItem[] {
                new CategoryItem("All", "All downloads", Color.FromArgb(26, 111, 196), Icons.All(16)),
                new CategoryItem("Downloading", "Downloading", Color.FromArgb(46, 158, 68), Icons.Downloading(16)),
                new CategoryItem("Queued", "Queued", Color.FromArgb(64, 120, 190), Icons.Queued(16)),
                new CategoryItem("Paused", "Paused", Color.FromArgb(224, 138, 0), Icons.Paused(16)),
                new CategoryItem("Completed", "Completed", Color.FromArgb(46, 158, 68), Icons.Completed(16)),
                new CategoryItem("Errors", "Errors", Color.FromArgb(200, 55, 45), Icons.Errors(16))
            };
            counts["All"] = 0; counts["Downloading"] = 0; counts["Queued"] = 0;
            counts["Paused"] = 0; counts["Completed"] = 0; counts["Errors"] = 0;

            split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.FixedPanel = FixedPanel.Panel1;
            split.Panel1MinSize = 160;
            split.SplitterDistance = 205;
            split.SplitterWidth = 3;
            split.BackColor = Color.FromArgb(190, 208, 226);
            split.Panel1.BackColor = Color.FromArgb(236, 243, 250);
            split.Panel2.BackColor = Color.White;

            cats = new ListBox();
            cats.Dock = DockStyle.Fill;
            cats.IntegralHeight = false;
            cats.DrawMode = DrawMode.OwnerDrawFixed;
            cats.ItemHeight = 32;
            cats.BorderStyle = BorderStyle.None;
            cats.BackColor = Color.FromArgb(236, 243, 250);
            cats.Font = new Font("Segoe UI", 9.5F);
            for (int i = 0; i < catItems.Length; i++) cats.Items.Add(catItems[i]);
            cats.DrawItem += new DrawItemEventHandler(OnDrawCategory);
            cats.SelectedIndex = 0;
            cats.SelectedIndexChanged += new EventHandler(delegate(object s, EventArgs e) { RefreshList(); });
            split.Panel1.Controls.Add(cats);

            list = new GridTable();
            list.Dock = DockStyle.Fill;
            list.BackColor = Color.White;
            list.Font = new Font("Segoe UI", 9F);
            list.RowHeight = 26;
            list.HeaderHeight = 30;
            list.EmptyText = "No downloads";
            list.Columns.Add(new TableColumn("File name", 220));
            list.Columns.Add(new TableColumn("Size", 85));
            list.Columns.Add(new TableColumn("Progress", 88));
            list.Columns.Add(new TableColumn("Status", 135));
            list.Columns.Add(new TableColumn("Speed", 85));
            list.Columns.Add(new TableColumn("Time left", 70));
            list.Columns.Add(new TableColumn("Save path", 175));
            TableColumn urlCol = new TableColumn("URL", 120);
            urlCol.Fill = true;
            list.Columns.Add(urlCol);
            list.RowDoubleClicked += new EventHandler(delegate(object s, EventArgs e) { ShowDetails(); });

            ContextMenuStrip rowMenu = new ContextMenuStrip();
            rowMenu.Renderer = new ToolStripProfessionalRenderer(new IdmColorTable());
            rowMenu.ImageScalingSize = new Size(16, 16);
            rowMenu.Items.Add(MenuItem("&Start / Resume", Icons.Play(16), new EventHandler(delegate(object s, EventArgs e) { StartSelected(); })));
            rowMenu.Items.Add(MenuItem("S&top", Icons.Pause(16), new EventHandler(delegate(object s, EventArgs e) { PauseSelected(); })));
            rowMenu.Items.Add(MenuItem("&Restart", Icons.Restart(16), new EventHandler(delegate(object s, EventArgs e) { RestartSelected(); })));
            rowMenu.Items.Add(new ToolStripSeparator());
            rowMenu.Items.Add(MenuItem("&Details...", Icons.Info(16), new EventHandler(delegate(object s, EventArgs e) { ShowDetails(); })));
            rowMenu.Items.Add(new ToolStripSeparator());
            rowMenu.Items.Add(MenuItem("&Open file", Icons.Document(16), new EventHandler(delegate(object s, EventArgs e) { OpenSelectedFile(); })));
            rowMenu.Items.Add(MenuItem("Open &folder", Icons.Folder(16), new EventHandler(delegate(object s, EventArgs e) { OpenSelectedFolder(); })));
            rowMenu.Items.Add(MenuItem("&Copy URL", Icons.Copy(16), new EventHandler(delegate(object s, EventArgs e) { CopySelectedUrl(); })));
            rowMenu.Items.Add(new ToolStripSeparator());
            rowMenu.Items.Add(MenuItem("Re&move", Icons.Remove(16), new EventHandler(delegate(object s, EventArgs e) { RemoveSelected(); })));
            list.ContextMenuStrip = rowMenu;

            split.Panel2.Controls.Add(list);

            Controls.Add(split);
        }

        private void BuildStatus()
        {
            status = new StatusStrip();
            status.SizingGrip = false;
            status.BackColor = Color.FromArgb(228, 238, 250);
            status.ForeColor = Color.FromArgb(45, 55, 70);
            status.Padding = new Padding(6, 0, 6, 0);

            lblClip = new ToolStripStatusLabel("Clipboard monitor: Off");
            lblTotal = new ToolStripStatusLabel("Items: 0 | Active: 0");
            lblSpeed = new ToolStripStatusLabel("Total speed: 0 B/s");
            lblLimit = new ToolStripStatusLabel("Limit: unlimited");
            lblClip.Spring = true;
            lblClip.TextAlign = ContentAlignment.MiddleLeft;
            lblClip.ForeColor = Color.FromArgb(110, 120, 135);
            lblTotal.ForeColor = Color.FromArgb(45, 55, 70);
            lblSpeed.ForeColor = Color.FromArgb(26, 111, 196);
            lblSpeed.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblLimit.ForeColor = Color.FromArgb(110, 120, 135);

            status.Items.Add(lblClip);
            status.Items.Add(lblTotal);
            status.Items.Add(lblSpeed);
            status.Items.Add(lblLimit);
            Controls.Add(status);
        }

        private void OnDrawCategory(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            CategoryItem c = (CategoryItem)cats.Items[e.Index];
            Graphics g = e.Graphics;
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Rectangle r = e.Bounds;

            using (SolidBrush b = new SolidBrush(sel ? Color.FromArgb(207, 228, 251) : Color.FromArgb(236, 243, 250)))
                g.FillRectangle(b, r);
            if (sel)
            {
                using (SolidBrush stripe = new SolidBrush(c.Color)) g.FillRectangle(stripe, r.X, r.Y, 4, r.Height);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawImage(c.Icon, r.X + 14, r.Y + (r.Height - 16) / 2, 16, 16);

            using (Font f = new Font("Segoe UI", 9.5F, sel ? FontStyle.Bold : FontStyle.Regular))
            using (SolidBrush tb = new SolidBrush(sel ? Color.FromArgb(13, 79, 148) : Color.FromArgb(45, 55, 70)))
            {
                g.DrawString(c.Title, f, tb, r.X + 40, r.Y + (r.Height - f.Height) / 2f + 0.5f);
            }

            int count;
            if (counts.TryGetValue(c.Key, out count))
            {
                string text = count.ToString();
                using (Font cf = new Font("Segoe UI", 8F, FontStyle.Bold))
                {
                    SizeF sz = g.MeasureString(text, cf);
                    float bw = Math.Max(24f, sz.Width + 12f);
                    RectangleF badge = new RectangleF(r.Right - bw - 10f, r.Y + (r.Height - 18f) / 2f, bw, 18f);
                    using (GraphicsPath path = UiDraw.RoundPath(Rectangle.Round(badge), 9))
                    using (SolidBrush bb = new SolidBrush(sel ? Color.FromArgb(26, 111, 196) : Color.FromArgb(206, 221, 238)))
                        g.FillPath(bb, path);
                    using (SolidBrush cb = new SolidBrush(sel ? Color.White : Color.FromArgb(55, 75, 100)))
                        g.DrawString(text, cf, cb, badge.X + (bw - sz.Width) / 2f, badge.Y + 1.5f);
                }
            }
            g.SmoothingMode = SmoothingMode.Default;
        }

        private void OnTick(object sender, EventArgs e)
        {
            engine.SampleSpeeds();
            clipCounter++;
            if (engine.State.ClipboardMonitor && (clipCounter % 2 == 0)) CheckClipboard();
            RefreshList();
            UpdateStatus();
            if (waitItemId != null)
            {
                List<DownloadItem> snap = engine.SnapshotItems();
                foreach (DownloadItem it in snap)
                {
                    if (it.Id == waitItemId && (it.Status == "Completed" || it.Status == "Error"))
                    {
                        waitItemId = null;
                        Close();
                        return;
                    }
                }
            }
        }

        private static void SetStatus(ToolStripStatusLabel lbl, string text, Color color)
        {
            if (lbl.Text != text) lbl.Text = text;
            if (lbl.ForeColor != color) lbl.ForeColor = color;
        }

        private void UpdateStatus()
        {
            List<DownloadItem> snap = engine.SnapshotItems();
            long totalSpeed = 0;
            int activeCount = 0;
            foreach (DownloadItem it in snap)
            {
                if (it.Status == "Downloading") { totalSpeed += it.SpeedBps; activeCount++; }
            }
            bool clipOn = engine.State.ClipboardMonitor;
            SetStatus(lblClip, "Clipboard monitor: " + (clipOn ? "On" : "Off"),
                clipOn ? Color.FromArgb(30, 130, 60) : Color.FromArgb(110, 120, 135));
            SetStatus(lblTotal, "Items: " + snap.Count + " | Active: " + activeCount, Color.FromArgb(45, 55, 70));
            SetStatus(lblSpeed, "Total speed: " + DownloadEngine.FormatSpeed(totalSpeed), Color.FromArgb(26, 111, 196));
            if (engine.State.SpeedLimitKBps > 0)
                SetStatus(lblLimit, "Limit: " + engine.State.SpeedLimitKBps + " KB/s", Color.FromArgb(190, 105, 0));
            else
                SetStatus(lblLimit, "Limit: unlimited", Color.FromArgb(110, 120, 135));
        }

        private string SelectedCategory()
        {
            CategoryItem c = cats.SelectedItem as CategoryItem;
            return c != null ? c.Key : "All";
        }

        private bool Matches(DownloadItem it, string cat)
        {
            if (cat == "All") return true;
            if (cat == "Errors") return it.Status == "Error";
            return it.Status == cat;
        }

        private static int IconIndexFor(string status)
        {
            if (status == "Downloading") return 0;
            if (status == "Queued") return 1;
            if (status == "Paused") return 2;
            if (status == "Completed") return 3;
            if (status == "Error") return 4;
            return 1;
        }

        private static Color ColorFor(string status)
        {
            if (status == "Downloading") return Color.FromArgb(20, 85, 150);
            if (status == "Queued") return Color.FromArgb(95, 105, 120);
            if (status == "Paused") return Color.FromArgb(160, 100, 0);
            if (status == "Completed") return Color.FromArgb(28, 120, 55);
            if (status == "Error") return Color.FromArgb(180, 40, 30);
            return Color.FromArgb(45, 55, 70);
        }

        private static string FormatEta(long secs)
        {
            if (secs < 0) secs = 0;
            if (secs < 60) return secs + "s";
            long m = secs / 60;
            if (m < 60) return m + "m " + (secs % 60) + "s";
            long h = m / 60;
            return h + "h " + (m % 60) + "m";
        }

        private string[] RowTexts(DownloadItem it)
        {
            long done = it.TotalDone();
            double pct = (it.FileSize > 0 && it.RangeSupported) ? Math.Min(100.0, done * 100.0 / it.FileSize) : -1;
            string progress = pct >= 0 ? ((int)pct) + "%" : (it.Status == "Completed" ? "100%" : "-");

            string statusText = it.Status;
            if (it.Status == "Error" && !string.IsNullOrEmpty(it.Error)) statusText = "Error: " + it.Error;

            string speed = it.Status == "Downloading" && it.SpeedBps > 0 ? DownloadEngine.FormatSpeed(it.SpeedBps) : "-";
            string eta = "-";
            if (it.Status == "Downloading" && it.SpeedBps > 0 && it.RangeSupported && it.FileSize > done)
            {
                long secs = (it.FileSize - done) / it.SpeedBps;
                eta = FormatEta(secs);
            }

            return new string[] {
                string.IsNullOrEmpty(it.FileName) ? "(resolving)" : it.FileName,
                it.FileSize > 0 ? DownloadEngine.FormatSize(it.FileSize) : "-",
                progress,
                statusText,
                speed,
                eta,
                it.SaveDir,
                it.Url
            };
        }

        private TableRow BuildRow(DownloadItem it)
        {
            string[] v = RowTexts(it);
            TableRow row = new TableRow();
            row.Key = it.Id;
            row.Cells = v;
            row.Icon = stateIcons[IconIndexFor(it.Status)];
            row.TextColor = ColorFor(it.Status);
            row.ProgressCol = 2;
            double pct = (it.FileSize > 0 && it.RangeSupported) ? Math.Min(100.0, it.TotalDone() * 100.0 / it.FileSize) : -1;
            if (pct < 0 && it.Status == "Completed") pct = 100;
            row.ProgressPct = pct >= 0 ? (int)pct : -1;
            row.ProgressText = v[2];
            row.ProgressStatus = it.Status;
            return row;
        }

        private void SetCount(string key, int value)
        {
            int old;
            if (!counts.TryGetValue(key, out old) || old != value)
            {
                counts[key] = value;
                catsDirty = true;
            }
        }

        // Build a fresh row list; the table repaints only when a value actually changed.
        private void RefreshList()
        {
            string cat = SelectedCategory();
            List<DownloadItem> snap = engine.SnapshotItems();
            int cAll = 0, cDown = 0, cQueued = 0, cPaused = 0, cCompleted = 0, cError = 0;
            List<TableRow> rows = new List<TableRow>();
            foreach (DownloadItem it in snap)
            {
                cAll++;
                if (it.Status == "Downloading") cDown++;
                else if (it.Status == "Queued") cQueued++;
                else if (it.Status == "Paused") cPaused++;
                else if (it.Status == "Completed") cCompleted++;
                else if (it.Status == "Error") cError++;
                if (Matches(it, cat)) rows.Add(BuildRow(it));
            }
            SetCount("All", cAll);
            SetCount("Downloading", cDown);
            SetCount("Queued", cQueued);
            SetCount("Paused", cPaused);
            SetCount("Completed", cCompleted);
            SetCount("Errors", cError);
            if (catsDirty)
            {
                cats.Invalidate();
                catsDirty = false;
            }
            list.SetRows(rows);
        }

        private DownloadItem SelectedItem()
        {
            TableRow row = list.SelectedRow;
            if (row == null) return null;
            return engine.FindItem(row.Key);
        }

        private void StartSelected()
        {
            DownloadItem it = SelectedItem();
            if (it != null) engine.StartItem(it);
            RefreshList();
        }

        private void PauseSelected()
        {
            DownloadItem it = SelectedItem();
            if (it != null) engine.PauseItem(it);
            RefreshList();
        }

        private void RestartSelected()
        {
            DownloadItem it = SelectedItem();
            if (it != null) engine.RestartItem(it);
            RefreshList();
        }

        private void RemoveSelected()
        {
            DownloadItem it = SelectedItem();
            if (it != null) engine.RemoveItem(it);
            RefreshList();
        }

        private void ShowDetails()
        {
            DownloadItem it = SelectedItem();
            if (it == null)
            {
                MessageBox.Show(this, "Select a download first.", "Local IDM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DetailsDialog d = new DetailsDialog(engine, it);
            d.Show(this);
        }

        private void OpenSelectedFile()
        {
            DownloadItem it = SelectedItem();
            if (it == null) return;
            try
            {
                string path = Path.Combine(it.SaveDir, it.FileName);
                if (File.Exists(path))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(path);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
            }
            catch { }
        }

        private void OpenSelectedFolder()
        {
            DownloadItem it = SelectedItem();
            if (it == null) return;
            try
            {
                string path = Path.Combine(it.SaveDir, it.FileName ?? "");
                if (File.Exists(path))
                    Process.Start("explorer.exe", "/select,\"" + path + "\"");
                else if (Directory.Exists(it.SaveDir))
                    Process.Start("explorer.exe", "\"" + it.SaveDir + "\"");
            }
            catch { }
        }

        private void CopySelectedUrl()
        {
            DownloadItem it = SelectedItem();
            if (it == null) return;
            try { Clipboard.SetText(it.Url); } catch { }
        }

        private string DefaultDir()
        {
            if (!string.IsNullOrEmpty(engine.State.DefaultSaveDir)) return engine.State.DefaultSaveDir;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }

        private void OnAddUrl(object sender, EventArgs e)
        {
            string clip = "";
            try { clip = Clipboard.GetText(); } catch { }
            string initial = IsUrl(clip) ? clip.Trim() : "";
            using (AddUrlDialog d = new AddUrlDialog(initial, DefaultDir(), engine.State.DefaultConnections, engine.State.StartDownloadsAutomatically))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    DownloadItem it = engine.AddDownload(d.UrlValue, d.SaveDirValue, d.FileNameValue, d.StartNowValue, d.ConnectionsValue);
                    if (it == null)
                        MessageBox.Show(this, "Please enter an http://, https:// or ftp:// URL.", "Local IDM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    RefreshList();
                }
            }
        }

        private static bool IsUrl(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string t = text.Trim();
            return t.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                   t.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                   t.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase);
        }

        private void OnAddBatch(object sender, EventArgs e)
        {
            using (BatchDialog d = new BatchDialog(DefaultDir(), engine.State.DefaultConnections, engine.State.StartDownloadsAutomatically))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    AddUrls(d.UrlsValue, d.SaveDirValue, d.StartNowValue, d.ConnectionsValue);
                }
            }
        }

        private void OnBatchFromClipboard(object sender, EventArgs e)
        {
            string text = "";
            try { text = Clipboard.GetText(); } catch { }
            if (string.IsNullOrEmpty(text))
            {
                MessageBox.Show(this, "The clipboard is empty.", "Local IDM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            int added = AddUrls(ExtractUrls(text), DefaultDir(), true, engine.State.DefaultConnections);
            MessageBox.Show(this, "Added " + added + " URL(s) from the clipboard.", "Local IDM", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static List<string> ExtractUrls(string text)
        {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(text)) return result;
            foreach (Match m in Regex.Matches(text, @"(?:https?|ftp)://[^\s""'<>]+", RegexOptions.IgnoreCase))
            {
                string u = m.Value.TrimEnd('.', ',', ')', ']');
                if (!result.Contains(u)) result.Add(u);
            }
            return result;
        }

        private int AddUrls(List<string> urls, string dir, bool startNow, int conn)
        {
            int added = 0;
            foreach (string u in urls)
            {
                if (engine.AddDownload(u, dir, "", startNow, conn) != null) added++;
            }
            RefreshList();
            return added;
        }

        private void CheckClipboard()
        {
            string text;
            try { text = Clipboard.GetText(); } catch { return; }
            if (string.IsNullOrEmpty(text) || text == lastClipText) return;
            lastClipText = text;
            List<string> urls = ExtractUrls(text);
            if (urls.Count == 0) return;
            string url = urls[0];
            foreach (DownloadItem it in engine.SnapshotItems())
            {
                if (string.Equals(it.Url, url, StringComparison.OrdinalIgnoreCase)) return;
            }
            engine.AddDownload(url, DefaultDir(), "", true, engine.State.DefaultConnections);
        }

        private void OnSpeedLimit(object sender, EventArgs e)
        {
            using (SpeedLimitDialog d = new SpeedLimitDialog(engine.State.SpeedLimitKBps))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    engine.State.SpeedLimitKBps = d.LimitValue;
                    engine.Save();
                    UpdateStatus();
                }
            }
        }

        private void OnOptions(object sender, EventArgs e)
        {
            using (OptionsDialog d = new OptionsDialog(engine.State, DefaultDir()))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    engine.State.DefaultSaveDir = d.FolderValue;
                    engine.State.DefaultConnections = d.ConnectionsValue;
                    engine.State.StartDownloadsAutomatically = d.StartAutomaticallyValue;
                    engine.State.ClipboardMonitor = d.ClipboardValue;
                    engine.State.SpeedLimitKBps = d.SpeedLimitValue;
                    miClipboard.Checked = engine.State.ClipboardMonitor;
                    engine.Save();
                    UpdateStatus();
                }
            }
        }
    }

    public class DetailsDialog : Form
    {
        private DownloadEngine engine;
        private string itemId;
        private System.Windows.Forms.Timer timer;

        private PictureBox pic;
        private Label lblName;
        private Label lblStatus;
        private BufferedPanel pbar;
        private Label valUrl, valFolder, valSize, valDownloaded, valSpeed, valEta, valConn, valRange, valAdded, valCompleted;
        private GridTable segTable;
        private IconButton btnStart, btnStop, btnOpenFile, btnOpenFolder, btnCopy, btnClose;
        private Panel headerPanel, bodyPanel, card1Panel, card2Panel;

        private int curPct = 0;
        private string curPctText = "-";
        private string curStatus = "";
        private string shownStatus = null;

        private const int CardHeader = 27;

        public DetailsDialog(DownloadEngine eng, DownloadItem item)
        {
            engine = eng;
            itemId = item.Id;
            Text = "Download details - Local IDM";
            ClientSize = new Size(740, 680);
            MinimumSize = new Size(700, 620);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(245, 248, 252);
            Icon = Icons.AppIcon();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            // ----- gradient header, same blue as the main window accents -----
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 70;
            header.Paint += new PaintEventHandler(delegate(object s, PaintEventArgs e)
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(header.ClientRectangle, Color.FromArgb(52, 140, 224), Color.FromArgb(14, 84, 160), 0f))
                    e.Graphics.FillRectangle(lb, header.ClientRectangle);
                using (Pen p = new Pen(Color.FromArgb(10, 60, 120)))
                    e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1);
            });

            pic = new PictureBox();
            pic.Location = new Point(16, 17);
            pic.Size = new Size(36, 36);
            pic.SizeMode = PictureBoxSizeMode.CenterImage;
            pic.BackColor = Color.Transparent;

            lblName = new Label();
            lblName.Location = new Point(64, 12);
            lblName.Size = new Size(650, 26);
            lblName.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
            lblName.ForeColor = Color.White;
            lblName.BackColor = Color.Transparent;
            lblName.AutoEllipsis = true;

            lblStatus = new Label();
            lblStatus.Location = new Point(64, 40);
            lblStatus.AutoSize = true;
            lblStatus.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblStatus.ForeColor = Color.FromArgb(220, 236, 255);
            lblStatus.BackColor = Color.Transparent;

            header.Controls.Add(pic);
            header.Controls.Add(lblName);
            header.Controls.Add(lblStatus);
            headerPanel = header;

            // ----- bottom bar with custom icon buttons -----
            FlowLayoutPanel bottom = new FlowLayoutPanel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 54;
            bottom.FlowDirection = FlowDirection.RightToLeft;
            bottom.Padding = new Padding(12, 10, 14, 10);
            bottom.BackColor = Color.FromArgb(236, 242, 250);
            bottom.Paint += new PaintEventHandler(delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(190, 208, 226)))
                    e.Graphics.DrawLine(p, 0, 0, bottom.Width, 0);
            });

            btnClose = MakeButton("Close", 86, new EventHandler(delegate(object s, EventArgs e) { Close(); }), null, false);
            btnCopy = MakeButton("Copy URL", 106, new EventHandler(OnCopyUrl), Icons.Copy(16), false);
            btnOpenFolder = MakeButton("Open Folder", 124, new EventHandler(OnOpenFolder), Icons.Folder(16), false);
            btnOpenFile = MakeButton("Open File", 104, new EventHandler(OnOpenFile), Icons.Document(16), false);
            btnStop = MakeButton("Stop", 86, new EventHandler(OnStop), Icons.Pause(16), false);
            btnStart = MakeButton("Start", 102, new EventHandler(OnStart), Icons.Play(16), true);

            bottom.Controls.Add(btnClose);
            bottom.Controls.Add(btnCopy);
            bottom.Controls.Add(btnOpenFolder);
            bottom.Controls.Add(btnOpenFile);
            bottom.Controls.Add(btnStop);
            bottom.Controls.Add(btnStart);

            // ----- body with two cards -----
            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Color.FromArgb(245, 248, 252);
            bodyPanel = body;

            Panel card1 = new Panel();
            card1.Location = new Point(16, 12);
            card1.Size = new Size(708, 302);
            card1.BackColor = Color.White;
            card1Panel = card1;
            card1.Paint += new PaintEventHandler(delegate(object s, PaintEventArgs e) { PaintCard(card1, e.Graphics, "DOWNLOAD INFORMATION"); });

            pbar = new BufferedPanel();
            pbar.Location = new Point(14, 40);
            pbar.Size = new Size(680, 24);
            pbar.Paint += new PaintEventHandler(OnPaintProgress);

            valUrl = AddRow(card1, 72, "URL");
            valFolder = AddRow(card1, 94, "Save to folder");
            valSize = AddRow(card1, 116, "File size");
            valDownloaded = AddRow(card1, 138, "Downloaded");
            valSpeed = AddRow(card1, 160, "Speed");
            valEta = AddRow(card1, 182, "Time left");
            valConn = AddRow(card1, 204, "Connections");
            valRange = AddRow(card1, 226, "Range support");
            valAdded = AddRow(card1, 248, "Date added");
            valCompleted = AddRow(card1, 270, "Date completed");
            card1.Controls.Add(pbar);

            Panel card2 = new Panel();
            card2.Location = new Point(16, 326);
            card2.Size = new Size(708, 218);
            card2.BackColor = Color.White;
            card2Panel = card2;
            card2.Paint += new PaintEventHandler(delegate(object s, PaintEventArgs e) { PaintCard(card2, e.Graphics, "CONNECTIONS"); });

            segTable = new GridTable();
            segTable.Location = new Point(6, CardHeader + 4);
            segTable.Size = new Size(696, 180);
            segTable.BackColor = Color.White;
            segTable.Font = new Font("Segoe UI", 8.5F);
            segTable.RowHeight = 25;
            segTable.HeaderHeight = 26;
            segTable.EmptyText = "No connections yet";
            segTable.Columns.Add(new TableColumn("#", 34));
            segTable.Columns.Add(new TableColumn("Range (bytes)", 154));
            segTable.Columns.Add(new TableColumn("Size", 78));
            segTable.Columns.Add(new TableColumn("Downloaded", 98));
            segTable.Columns.Add(new TableColumn("Progress", 78));
            segTable.Columns.Add(new TableColumn("Status", 76));
            TableColumn partCol = new TableColumn("Part file", 100);
            partCol.Fill = true;
            segTable.Columns.Add(partCol);
            card2.Controls.Add(segTable);

            body.Controls.Add(card1);
            body.Controls.Add(card2);

            Controls.Add(body);
            Controls.Add(bottom);
            Controls.Add(header);

            Load += new EventHandler(delegate(object s, EventArgs e) { LayoutContent(); });
            Resize += new EventHandler(delegate(object s, EventArgs e) { LayoutContent(); });

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 400;
            timer.Tick += new EventHandler(delegate(object s, EventArgs e) { UpdateView(); });
            timer.Start();
            FormClosed += new FormClosedEventHandler(delegate(object s, FormClosedEventArgs e) { timer.Stop(); timer.Dispose(); });

            UpdateView();
        }

        private IconButton MakeButton(string text, int width, EventHandler click, Bitmap icon, bool primary)
        {
            IconButton b = new IconButton();
            b.Text = text;
            b.Width = width;
            b.Height = 34;
            b.Image = icon;
            b.Primary = primary;
            b.Margin = new Padding(8, 0, 0, 0);
            b.Click += click;
            return b;
        }

        private static void PaintCard(Panel card, Graphics g, string title)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
            using (GraphicsPath path = UiDraw.RoundPath(r, 6))
            {
                using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, path);
                Rectangle hr = new Rectangle(1, 1, card.Width - 2, CardHeader - 1);
                using (LinearGradientBrush lb = new LinearGradientBrush(hr, Color.FromArgb(236, 244, 253), Color.FromArgb(221, 235, 250), 90f))
                    g.FillRectangle(lb, hr);
                using (Pen pn = new Pen(Color.FromArgb(200, 214, 230))) g.DrawPath(pn, path);
            }
            using (Pen pn = new Pen(Color.FromArgb(200, 214, 230)))
                g.DrawLine(pn, 1, CardHeader, card.Width - 2, CardHeader);
            using (Font f = new Font("Segoe UI", 8.25F, FontStyle.Bold))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(18, 66, 116)))
                g.DrawString(title, f, tb, new PointF(12f, 6.5f));
            g.SmoothingMode = SmoothingMode.Default;
        }

        private static Label AddRow(Control parent, int y, string caption)
        {
            Label cap = new Label();
            cap.Text = caption;
            cap.Location = new Point(14, y);
            cap.Size = new Size(118, 18);
            cap.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            cap.ForeColor = Color.FromArgb(90, 105, 125);
            cap.BackColor = Color.White;

            Label val = new Label();
            val.Location = new Point(136, y);
            val.Size = new Size(558, 18);
            val.AutoEllipsis = true;
            val.ForeColor = Color.FromArgb(40, 50, 65);
            val.BackColor = Color.White;
            parent.Controls.Add(cap);
            parent.Controls.Add(val);
            return val;
        }

        private static void SetText(Label l, string text)
        {
            if (l.Text != text) l.Text = text;
        }

        private static Bitmap IconFor(string status, int size)
        {
            if (status == "Downloading") return Icons.Downloading(size);
            if (status == "Queued") return Icons.Queued(size);
            if (status == "Paused") return Icons.Paused(size);
            if (status == "Completed") return Icons.Completed(size);
            if (status == "Error") return Icons.Errors(size);
            return Icons.Queued(size);
        }

        private static Color HeaderStatusColor(string status)
        {
            if (status == "Error") return Color.FromArgb(255, 214, 210);
            if (status == "Paused") return Color.FromArgb(255, 236, 190);
            if (status == "Completed") return Color.FromArgb(206, 255, 218);
            return Color.White;
        }

        private static string SegStatusText(string itemStatus, bool complete, bool hasLen)
        {
            if (complete && hasLen) return "Done";
            if (itemStatus == "Downloading") return "Active";
            if (itemStatus == "Paused") return "Paused";
            if (itemStatus == "Error") return "Error";
            if (itemStatus == "Completed") return "Done";
            return "Waiting";
        }

        private static Color SegColor(string segStatus)
        {
            if (segStatus == "Done") return Color.FromArgb(28, 120, 55);
            if (segStatus == "Active") return Color.FromArgb(20, 85, 150);
            if (segStatus == "Paused") return Color.FromArgb(160, 100, 0);
            if (segStatus == "Error") return Color.FromArgb(180, 40, 30);
            return Color.FromArgb(100, 110, 125);
        }

        private static string FormatEta(long secs)
        {
            if (secs < 0) secs = 0;
            if (secs < 60) return secs + "s";
            long m = secs / 60;
            if (m < 60) return m + "m " + (secs % 60) + "s";
            long h = m / 60;
            return h + "h " + (m % 60) + "m";
        }

        // The cards and rows are laid out here, from the real body size.
        // (WinForms anchors use the size of the parent when the control is added,
        // which is wrong for a form that is not shown yet.)
        private void LayoutContent()
        {
            if (bodyPanel == null || card1Panel == null || card2Panel == null) return;
            int w = bodyPanel.ClientSize.Width;
            int h = bodyPanel.ClientSize.Height;
            if (w < 80 || h < 80) return;
            if (headerPanel != null)
                lblName.Width = Math.Max(120, headerPanel.ClientSize.Width - 64 - 18);
            int cardW = Math.Max(340, w - 32);
            card1Panel.SetBounds(16, 12, cardW, 302);
            pbar.SetBounds(14, 40, card1Panel.Width - 28, 24);
            foreach (Control c in card1Panel.Controls)
            {
                Label l = c as Label;
                if (l != null && l.Left == 136) l.Width = Math.Max(60, card1Panel.Width - 136 - 14);
            }
            int top2 = 326;
            card2Panel.SetBounds(16, top2, cardW, Math.Max(100, h - top2 - 12));
            segTable.SetBounds(6, CardHeader + 4, Math.Max(120, card2Panel.Width - 12), Math.Max(40, card2Panel.Height - CardHeader - 10));
            card1Panel.Invalidate();
            card2Panel.Invalidate();
        }

        private void OnPaintProgress(object sender, PaintEventArgs e)
        {
            Rectangle bar = new Rectangle(0, 0, pbar.Width - 1, pbar.Height - 1);
            using (Font f = new Font("Segoe UI", 9F, FontStyle.Bold))
            {
                if (curPctText == "-")
                    UiDraw.DrawBar(e.Graphics, bar, 0, "-", UiDraw.FillFor(curStatus), f);
                else
                    UiDraw.DrawBar(e.Graphics, bar, curPct, curPctText, UiDraw.FillFor(curStatus), f);
            }
        }

        private void UpdateView()
        {
            DownloadItem live = engine.FindItem(itemId);
            string status = "Removed";
            string err = "";
            string name = "";
            string url = "";
            string folder = "";
            long size = 0;
            long addedT = 0;
            long compT = 0;
            long speedBps = 0;
            bool range = false;
            int maxConn = 1;
            List<Segment> segs = new List<Segment>();
            long done = 0;

            if (live != null)
            {
                lock (engine.Sync)
                {
                    status = live.Status;
                    err = live.Error;
                    name = live.FileName;
                    url = live.Url;
                    folder = live.SaveDir;
                    size = live.FileSize;
                    range = live.RangeSupported;
                    maxConn = live.MaxConnections;
                    addedT = live.AddedTicks;
                    compT = live.CompletedTicks;
                    speedBps = live.SpeedBps;
                    if (live.Segments != null)
                    {
                        foreach (Segment s in live.Segments)
                        {
                            Segment c = new Segment();
                            c.Start = s.Start;
                            c.End = s.End;
                            c.Done = s.Done;
                            c.PartFile = s.PartFile;
                            segs.Add(c);
                            done += s.Done;
                        }
                    }
                }
            }

            if (shownStatus != status)
            {
                shownStatus = status;
                pic.Image = IconFor(status, 36);
            }

            string dispName = string.IsNullOrEmpty(name) ? "(resolving)" : name;
            SetText(lblName, dispName);
            string statusText = status;
            if (status == "Error" && !string.IsNullOrEmpty(err)) statusText = "Error: " + err;
            SetText(lblStatus, statusText);
            lblStatus.ForeColor = HeaderStatusColor(status);

            int pct = -1;
            if (size > 0 && range) pct = (int)Math.Min(100, done * 100 / size);
            else if (status == "Completed") pct = 100;
            int newPct = pct < 0 ? 0 : pct;
            string newPctText = pct >= 0 ? pct + "%" : "-";
            if (newPct != curPct || newPctText != curPctText || status != curStatus)
            {
                curPct = newPct;
                curPctText = newPctText;
                curStatus = status;
                pbar.Invalidate();
            }

            SetText(valUrl, live == null ? "-" : url);
            SetText(valFolder, live == null ? "-" : folder);
            SetText(valSize, size > 0 ? DownloadEngine.FormatSize(size) : "Unknown");
            string doneText = DownloadEngine.FormatSize(done);
            if (size > 0) doneText += " / " + DownloadEngine.FormatSize(size);
            if (pct >= 0) doneText += " (" + pct + "%)";
            SetText(valDownloaded, doneText);
            SetText(valSpeed, status == "Downloading" && speedBps > 0 ? DownloadEngine.FormatSpeed(speedBps) : "-");
            string eta = "-";
            if (status == "Downloading" && speedBps > 0 && range && size > done)
                eta = FormatEta((size - done) / speedBps);
            SetText(valEta, eta);

            int active = 0;
            foreach (Segment s in segs)
            {
                long segLen = s.End >= s.Start ? (s.End - s.Start + 1) : -1;
                bool complete = segLen >= 0 && s.Done >= segLen;
                if (status == "Downloading" && !complete) active++;
            }
            SetText(valConn, active + " active / " + segs.Count + " segment(s), max " + maxConn + " connection(s)");
            SetText(valRange, range ? "Yes" : "No (single stream)");
            SetText(valAdded, addedT > 0 ? new DateTime(addedT).ToString("yyyy-MM-dd HH:mm:ss") : "-");
            SetText(valCompleted, compT > 0 ? new DateTime(compT).ToString("yyyy-MM-dd HH:mm:ss") : "-");

            btnStart.Enabled = live != null && status != "Downloading" && status != "Completed";
            btnStart.Text = (status == "Paused" || status == "Error" || status == "Queued") ? "Resume" : "Start";
            btnStop.Enabled = live != null && (status == "Downloading" || status == "Queued");
            bool fileExists = !string.IsNullOrEmpty(name) && File.Exists(Path.Combine(folder, name));
            btnOpenFile.Enabled = live != null && status == "Completed" && fileExists;
            btnOpenFolder.Enabled = live != null && Directory.Exists(folder);
            btnCopy.Enabled = live != null;
            btnClose.Enabled = true;

            UpdateSegments(segs, status);
        }

        private void UpdateSegments(List<Segment> segs, string itemStatus)
        {
            List<TableRow> rows = new List<TableRow>();
            for (int i = 0; i < segs.Count; i++)
            {
                Segment s = segs[i];
                long segLen = s.End >= s.Start ? (s.End - s.Start + 1) : -1;
                bool hasLen = segLen >= 0;
                bool complete = hasLen && s.Done >= segLen;
                string st = SegStatusText(itemStatus, complete, hasLen);
                int pct = -1;
                if (hasLen && segLen > 0) pct = (int)Math.Min(100, s.Done * 100 / segLen);
                else if (st == "Done") pct = 100;

                string rangeText = s.End >= s.Start ? (s.Start + " - " + s.End) : "whole file";
                string sizeText = hasLen ? DownloadEngine.FormatSize(segLen) : "-";
                string doneText = DownloadEngine.FormatSize(s.Done);
                string pctText = pct >= 0 ? pct + "%" : "-";

                TableRow row = new TableRow();
                row.Key = (s.PartFile ?? "") + "|" + s.Start + "-" + s.End;
                row.Cells = new string[] { (i + 1).ToString(), rangeText, sizeText, doneText, pctText, st, s.PartFile ?? "" };
                row.TextColor = Color.FromArgb(45, 55, 70);
                row.StatusCol = 5;
                row.StatusColor = SegColor(st);
                row.ProgressCol = 4;
                row.ProgressPct = pct;
                row.ProgressText = pctText;
                row.ProgressStatus = st;
                rows.Add(row);
            }
            segTable.SetRows(rows);
        }

        private void OnStart(object sender, EventArgs e)
        {
            DownloadItem it = engine.FindItem(itemId);
            if (it != null) engine.StartItem(it);
            UpdateView();
        }

        private void OnStop(object sender, EventArgs e)
        {
            DownloadItem it = engine.FindItem(itemId);
            if (it != null) engine.PauseItem(it);
            UpdateView();
        }

        private void OnOpenFile(object sender, EventArgs e)
        {
            DownloadItem it = engine.FindItem(itemId);
            if (it == null) return;
            try
            {
                string path = Path.Combine(it.SaveDir, it.FileName);
                if (File.Exists(path))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(path);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
            }
            catch { }
        }

        private void OnOpenFolder(object sender, EventArgs e)
        {
            DownloadItem it = engine.FindItem(itemId);
            if (it == null) return;
            try
            {
                string path = Path.Combine(it.SaveDir, it.FileName);
                if (File.Exists(path)) Process.Start("explorer.exe", "/select,\"" + path + "\"");
                else if (Directory.Exists(it.SaveDir)) Process.Start("explorer.exe", "\"" + it.SaveDir + "\"");
            }
            catch { }
        }

        private void OnCopyUrl(object sender, EventArgs e)
        {
            DownloadItem it = engine.FindItem(itemId);
            if (it == null) return;
            try { Clipboard.SetText(it.Url); } catch { }
        }
    }

    public class AddUrlDialog : Form
    {
        private TextBox tbUrl;
        private TextBox tbFolder;
        private TextBox tbFile;
        private CheckBox cbStart;
        private NumericUpDown numConn;

        public string UrlValue { get { return tbUrl.Text.Trim(); } }
        public string SaveDirValue { get { return tbFolder.Text.Trim(); } }
        public string FileNameValue { get { return tbFile.Text.Trim(); } }
        public bool StartNowValue { get { return cbStart.Checked; } }
        public int ConnectionsValue { get { return (int)numConn.Value; } }

        public AddUrlDialog(string url, string folder, int connections, bool startNow)
        {
            Text = "Add new download";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 240);
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.White;
            Icon = Icons.AppIcon();

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 38;
            header.BackColor = Color.FromArgb(226, 238, 251);
            Label title = new Label();
            title.Text = "Add new download";
            title.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(14, 84, 160);
            title.Location = new Point(14, 9);
            title.AutoSize = true;
            header.Controls.Add(title);

            Label l1 = new Label(); l1.Text = "Address (URL):"; l1.Location = new Point(14, 56); l1.AutoSize = true; l1.ForeColor = Color.FromArgb(45, 55, 70);
            tbUrl = new TextBox(); tbUrl.Location = new Point(120, 52); tbUrl.Width = 384; tbUrl.Text = url;

            Label l2 = new Label(); l2.Text = "Save to folder:"; l2.Location = new Point(14, 92); l2.AutoSize = true; l2.ForeColor = Color.FromArgb(45, 55, 70);
            tbFolder = new TextBox(); tbFolder.Location = new Point(120, 88); tbFolder.Width = 300; tbFolder.Text = folder;
            Button br = new Button(); br.Text = "..."; br.Location = new Point(428, 86); br.Width = 76;
            br.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                using (FolderBrowserDialog fb = new FolderBrowserDialog())
                {
                    fb.SelectedPath = tbFolder.Text;
                    if (fb.ShowDialog(this) == DialogResult.OK) tbFolder.Text = fb.SelectedPath;
                }
            });

            Label l3 = new Label(); l3.Text = "Save as (optional):"; l3.Location = new Point(14, 128); l3.AutoSize = true; l3.ForeColor = Color.FromArgb(45, 55, 70);
            tbFile = new TextBox(); tbFile.Location = new Point(120, 124); tbFile.Width = 384;

            Label l4 = new Label(); l4.Text = "Connections:"; l4.Location = new Point(14, 164); l4.AutoSize = true; l4.ForeColor = Color.FromArgb(45, 55, 70);
            numConn = new NumericUpDown(); numConn.Location = new Point(120, 160); numConn.Width = 70;
            numConn.Minimum = 1; numConn.Maximum = 16; numConn.Value = Math.Max(1, Math.Min(16, connections));

            cbStart = new CheckBox(); cbStart.Text = "Start download now"; cbStart.Location = new Point(210, 162); cbStart.AutoSize = true; cbStart.Checked = startNow;

            Button ok = new Button(); ok.Text = "OK"; ok.Location = new Point(332, 200); ok.Width = 82;
            ok.DialogResult = DialogResult.OK;
            StylePrimary(ok);
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.Location = new Point(422, 200); cancel.Width = 82;
            cancel.DialogResult = DialogResult.Cancel;

            AcceptButton = ok;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { header, l1, tbUrl, l2, tbFolder, br, l3, tbFile, l4, numConn, cbStart, ok, cancel });
        }

        internal static void StylePrimary(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(14, 84, 160);
            b.BackColor = Color.FromArgb(26, 111, 196);
            b.ForeColor = Color.White;
            b.UseVisualStyleBackColor = false;
        }
    }

    public class BatchDialog : Form
    {
        private TextBox tbUrls;
        private TextBox tbFolder;
        private CheckBox cbStart;
        private NumericUpDown numConn;

        public List<string> UrlsValue
        {
            get
            {
                List<string> res = new List<string>();
                foreach (string line in tbUrls.Lines)
                {
                    string t = line.Trim();
                    if (t.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        t.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                        t.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase)) res.Add(t);
                }
                return res;
            }
        }
        public string SaveDirValue { get { return tbFolder.Text.Trim(); } }
        public bool StartNowValue { get { return cbStart.Checked; } }
        public int ConnectionsValue { get { return (int)numConn.Value; } }

        public BatchDialog(string folder, int connections, bool startNow)
        {
            Text = "Add batch download";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 398);
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.White;
            Icon = Icons.AppIcon();

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 38;
            header.BackColor = Color.FromArgb(224, 243, 244);
            Label title = new Label();
            title.Text = "Add batch download";
            title.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(12, 100, 110);
            title.Location = new Point(14, 9);
            title.AutoSize = true;
            header.Controls.Add(title);

            Label l1 = new Label(); l1.Text = "One URL per line:"; l1.Location = new Point(14, 50); l1.AutoSize = true; l1.ForeColor = Color.FromArgb(45, 55, 70);
            tbUrls = new TextBox(); tbUrls.Multiline = true; tbUrls.ScrollBars = ScrollBars.Vertical;
            tbUrls.Location = new Point(14, 72); tbUrls.Size = new Size(530, 170);

            Label l2 = new Label(); l2.Text = "Save to folder:"; l2.Location = new Point(14, 254); l2.AutoSize = true; l2.ForeColor = Color.FromArgb(45, 55, 70);
            tbFolder = new TextBox(); tbFolder.Location = new Point(120, 250); tbFolder.Width = 338; tbFolder.Text = folder;
            Button br = new Button(); br.Text = "..."; br.Location = new Point(466, 248); br.Width = 78;
            br.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                using (FolderBrowserDialog fb = new FolderBrowserDialog())
                {
                    fb.SelectedPath = tbFolder.Text;
                    if (fb.ShowDialog(this) == DialogResult.OK) tbFolder.Text = fb.SelectedPath;
                }
            });

            Label l3 = new Label(); l3.Text = "Connections:"; l3.Location = new Point(14, 288); l3.AutoSize = true; l3.ForeColor = Color.FromArgb(45, 55, 70);
            numConn = new NumericUpDown(); numConn.Location = new Point(120, 284); numConn.Width = 70;
            numConn.Minimum = 1; numConn.Maximum = 16; numConn.Value = Math.Max(1, Math.Min(16, connections));

            cbStart = new CheckBox(); cbStart.Text = "Start downloads now"; cbStart.Location = new Point(210, 286); cbStart.AutoSize = true; cbStart.Checked = startNow;

            Button ok = new Button(); ok.Text = "OK"; ok.Location = new Point(372, 350); ok.Width = 82;
            ok.DialogResult = DialogResult.OK;
            AddUrlDialog.StylePrimary(ok);
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.Location = new Point(462, 350); cancel.Width = 82;
            cancel.DialogResult = DialogResult.Cancel;

            AcceptButton = ok;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { header, l1, tbUrls, l2, tbFolder, br, l3, numConn, cbStart, ok, cancel });
        }
    }

    public class SpeedLimitDialog : Form
    {
        private NumericUpDown num;

        public int LimitValue { get { return (int)num.Value; } }

        public SpeedLimitDialog(int current)
        {
            Text = "Speed Limiter";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(360, 188);
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.White;
            Icon = Icons.AppIcon();

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 38;
            header.BackColor = Color.FromArgb(255, 240, 222);
            Label title = new Label();
            title.Text = "Speed Limiter";
            title.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(170, 90, 0);
            title.Location = new Point(14, 9);
            title.AutoSize = true;
            header.Controls.Add(title);

            Label l1 = new Label(); l1.Text = "Limit speed to (KB/s, 0 = unlimited):";
            l1.Location = new Point(14, 60); l1.AutoSize = true; l1.ForeColor = Color.FromArgb(45, 55, 70);
            num = new NumericUpDown(); num.Location = new Point(280, 58); num.Width = 64;
            num.Minimum = 0; num.Maximum = 1048576; num.Value = Math.Max(0, current);

            Button ok = new Button(); ok.Text = "OK"; ok.Location = new Point(172, 138); ok.Width = 82;
            ok.DialogResult = DialogResult.OK;
            AddUrlDialog.StylePrimary(ok);
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.Location = new Point(262, 138); cancel.Width = 82;
            cancel.DialogResult = DialogResult.Cancel;

            AcceptButton = ok;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { header, l1, num, ok, cancel });
        }
    }

    public class OptionsDialog : Form
    {
        private TextBox tbFolder;
        private NumericUpDown numConn;
        private CheckBox cbStart;
        private CheckBox cbClipboard;
        private NumericUpDown numLimit;

        public string FolderValue { get { return tbFolder.Text.Trim(); } }
        public int ConnectionsValue { get { return (int)numConn.Value; } }
        public bool StartAutomaticallyValue { get { return cbStart.Checked; } }
        public bool ClipboardValue { get { return cbClipboard.Checked; } }
        public int SpeedLimitValue { get { return (int)numLimit.Value; } }

        public OptionsDialog(AppState state, string currentDir)
        {
            Text = "Options - Local IDM";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 396);
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.White;
            Icon = Icons.AppIcon();

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 38;
            header.BackColor = Color.FromArgb(226, 238, 251);
            Label title = new Label();
            title.Text = "Options";
            title.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(14, 84, 160);
            title.Location = new Point(14, 9);
            title.AutoSize = true;
            header.Controls.Add(title);

            GroupBox g1 = new GroupBox();
            g1.Text = "General";
            g1.Location = new Point(14, 46);
            g1.Size = new Size(532, 182);
            g1.ForeColor = Color.FromArgb(20, 70, 120);

            Label l1 = new Label(); l1.Text = "Default download folder:"; l1.Location = new Point(14, 26); l1.AutoSize = true; l1.ForeColor = Color.FromArgb(45, 55, 70);
            tbFolder = new TextBox(); tbFolder.Location = new Point(178, 22); tbFolder.Width = 256;
            tbFolder.Text = string.IsNullOrEmpty(state.DefaultSaveDir) ? currentDir : state.DefaultSaveDir;
            Button br = new Button(); br.Text = "..."; br.Location = new Point(442, 20); br.Width = 76;
            br.Click += new EventHandler(delegate(object s, EventArgs e)
            {
                using (FolderBrowserDialog fb = new FolderBrowserDialog())
                {
                    fb.SelectedPath = tbFolder.Text;
                    if (fb.ShowDialog(this) == DialogResult.OK) tbFolder.Text = fb.SelectedPath;
                }
            });

            Label l2 = new Label(); l2.Text = "Default connections:"; l2.Location = new Point(14, 62); l2.AutoSize = true; l2.ForeColor = Color.FromArgb(45, 55, 70);
            numConn = new NumericUpDown(); numConn.Location = new Point(178, 58); numConn.Width = 70;
            numConn.Minimum = 1; numConn.Maximum = 16; numConn.Value = Math.Max(1, Math.Min(16, state.DefaultConnections));
            Label l2b = new Label(); l2b.Text = "(1 to 16 per download)"; l2b.Location = new Point(258, 62); l2b.AutoSize = true; l2b.ForeColor = Color.FromArgb(110, 120, 135);

            cbStart = new CheckBox(); cbStart.Text = "Start downloads automatically when they are added"; cbStart.Location = new Point(14, 96); cbStart.AutoSize = true;
            cbStart.Checked = state.StartDownloadsAutomatically;

            cbClipboard = new CheckBox(); cbClipboard.Text = "Monitor the clipboard for download links"; cbClipboard.Location = new Point(14, 126); cbClipboard.AutoSize = true;
            cbClipboard.Checked = state.ClipboardMonitor;

            g1.Controls.AddRange(new Control[] { l1, tbFolder, br, l2, numConn, l2b, cbStart, cbClipboard });

            GroupBox g2 = new GroupBox();
            g2.Text = "Speed Limiter";
            g2.Location = new Point(14, 236);
            g2.Size = new Size(532, 76);
            g2.ForeColor = Color.FromArgb(170, 90, 0);

            Label l3 = new Label(); l3.Text = "Limit speed to (KB/s, 0 = unlimited):"; l3.Location = new Point(14, 32); l3.AutoSize = true; l3.ForeColor = Color.FromArgb(45, 55, 70);
            numLimit = new NumericUpDown(); numLimit.Location = new Point(274, 28); numLimit.Width = 76;
            numLimit.Minimum = 0; numLimit.Maximum = 1048576; numLimit.Value = Math.Max(0, state.SpeedLimitKBps);
            Label l3b = new Label(); l3b.Text = "(0 means no limit)"; l3b.Location = new Point(358, 32); l3b.AutoSize = true; l3b.ForeColor = Color.FromArgb(110, 120, 135);
            g2.Controls.AddRange(new Control[] { l3, numLimit, l3b });

            Button ok = new Button(); ok.Text = "OK"; ok.Location = new Point(372, 344); ok.Width = 82;
            ok.DialogResult = DialogResult.OK;
            AddUrlDialog.StylePrimary(ok);
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.Location = new Point(462, 344); cancel.Width = 82;
            cancel.DialogResult = DialogResult.Cancel;

            AcceptButton = ok;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { header, g1, g2, ok, cancel });
        }
    }

    public class AboutDialog : Form
    {
        public AboutDialog()
        {
            Text = "About Local IDM";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(450, 236);
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.White;
            Icon = Icons.AppIcon();

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 46;
            header.BackColor = Color.FromArgb(226, 238, 251);
            PictureBox pic = new PictureBox();
            pic.Image = Icons.AppBitmap(28);
            pic.Location = new Point(14, 9);
            pic.Size = new Size(28, 28);
            header.Controls.Add(pic);
            Label title = new Label();
            title.Text = "Local IDM - Learning Clone";
            title.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(14, 84, 160);
            title.Location = new Point(52, 12); title.AutoSize = true;
            header.Controls.Add(title);

            Label body = new Label();
            body.Text = "A small educational download manager built from scratch.\n" +
                        "It is not connected to Tonec or Internet Download Manager.\n\n" +
                        "Features: multi-connection HTTP/HTTPS downloads, resume,\n" +
                        "queues, categories, details window, options, speed limit,\n" +
                        "clipboard monitor.";
            body.Location = new Point(16, 62); body.AutoSize = true;
            body.ForeColor = Color.FromArgb(45, 55, 70);

            Button ok = new Button(); ok.Text = "OK"; ok.Location = new Point(352, 192); ok.Width = 82;
            ok.DialogResult = DialogResult.OK;
            AddUrlDialog.StylePrimary(ok);
            AcceptButton = ok;
            Controls.AddRange(new Control[] { header, body, ok });
        }
    }
}
