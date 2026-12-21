using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace LocalIdm
{
    // All icons are drawn by code with GDI+. No image files are used.
    public static class Icons
    {
        private delegate void Painter(Graphics g);

        private static readonly Color Blue = Color.FromArgb(26, 111, 196);
        private static readonly Color Green = Color.FromArgb(46, 158, 68);
        private static readonly Color Amber = Color.FromArgb(224, 138, 0);
        private static readonly Color Red = Color.FromArgb(200, 55, 45);
        private static readonly Color Slate = Color.FromArgb(90, 110, 132);

        private static Bitmap Build(int size, Color fill, Color ring, Painter paint)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                float s = size / 16f;
                if (fill != Color.Empty)
                {
                    using (SolidBrush b = new SolidBrush(fill)) g.FillEllipse(b, 0.5f * s, 0.5f * s, 15f * s, 15f * s);
                }
                if (ring != Color.Empty)
                {
                    using (Pen p = new Pen(ring, 1.2f * s))
                        g.DrawEllipse(p, 0.8f * s, 0.8f * s, 14.4f * s, 14.4f * s);
                }
                if (paint != null)
                {
                    GraphicsState state = g.Save();
                    g.ScaleTransform(s, s);
                    paint(g);
                    g.Restore(state);
                }
            }
            return bmp;
        }

        private static Pen WhitePen(float w)
        {
            Pen p = new Pen(Color.White, w);
            p.StartCap = LineCap.Round;
            p.EndCap = LineCap.Round;
            p.LineJoin = LineJoin.Round;
            return p;
        }

        private static void Cross(Graphics g, float x1, float y1, float x2, float y2, float w)
        {
            using (Pen p = WhitePen(w)) g.DrawLine(p, x1, y1, x2, y2);
        }

        private static void Plus(Graphics g)
        {
            Cross(g, 4.6f, 8f, 11.4f, 8f, 2.4f);
            Cross(g, 8f, 4.6f, 8f, 11.4f, 2.4f);
        }

        private static void DownArrow(Graphics g)
        {
            Cross(g, 8f, 3.4f, 8f, 9.2f, 2.2f);
            using (SolidBrush b = new SolidBrush(Color.White))
                g.FillPolygon(b, new PointF[] { new PointF(4.7f, 8.2f), new PointF(11.3f, 8.2f), new PointF(8f, 11.8f) });
        }

        private static void Triangle(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.White))
                g.FillPolygon(b, new PointF[] { new PointF(5.8f, 4.3f), new PointF(11.8f, 8f), new PointF(5.8f, 11.7f) });
        }

        private static void PauseBars(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillRectangle(b, 5.0f, 4.6f, 2.1f, 6.8f);
                g.FillRectangle(b, 8.9f, 4.6f, 2.1f, 6.8f);
            }
        }

        private static void Check(Graphics g)
        {
            using (Pen p = WhitePen(2.2f))
                g.DrawLines(p, new PointF[] { new PointF(4.2f, 8.3f), new PointF(6.9f, 10.9f), new PointF(11.8f, 5.4f) });
        }

        private static void Clock(Graphics g)
        {
            using (Pen p = WhitePen(1.6f))
            {
                g.DrawEllipse(p, 3.6f, 3.6f, 8.8f, 8.8f);
                g.DrawLine(p, 8f, 8f, 8f, 5.3f);
                g.DrawLine(p, 8f, 8f, 10.3f, 9.2f);
            }
        }

        private static void Bolt(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.White))
                g.FillPolygon(b, new PointF[] {
                    new PointF(9.2f, 3.0f), new PointF(4.6f, 8.8f), new PointF(7.4f, 8.8f),
                    new PointF(6.8f, 13.0f), new PointF(11.4f, 7.2f), new PointF(8.6f, 7.2f) });
        }

        private static void Grid(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillRectangle(b, 4.0f, 4.0f, 3.3f, 3.3f);
                g.FillRectangle(b, 8.7f, 4.0f, 3.3f, 3.3f);
                g.FillRectangle(b, 4.0f, 8.7f, 3.3f, 3.3f);
                g.FillRectangle(b, 8.7f, 8.7f, 3.3f, 3.3f);
            }
        }

        private static void ListLines(Graphics g)
        {
            Cross(g, 4.2f, 5.2f, 11.8f, 5.2f, 1.7f);
            Cross(g, 4.2f, 8.0f, 11.8f, 8.0f, 1.7f);
            Cross(g, 4.2f, 10.8f, 8.2f, 10.8f, 1.7f);
        }

        private static void Bang(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillRectangle(b, 7.0f, 3.8f, 2.0f, 5.4f);
                g.FillEllipse(b, 6.9f, 10.3f, 2.2f, 2.2f);
            }
        }

        public static Bitmap Add(int size) { return Build(size, Blue, Color.Empty, Plus); }
        public static Bitmap Batch(int size) { return Build(size, Color.FromArgb(15, 130, 140), Color.Empty, ListLines); }
        public static Bitmap Play(int size) { return Build(size, Green, Color.Empty, Triangle); }
        public static Bitmap Pause(int size) { return Build(size, Amber, Color.Empty, PauseBars); }
        public static Bitmap Remove(int size) { return Build(size, Red, Color.Empty, delegate(Graphics g) { Cross(g, 5.2f, 5.2f, 10.8f, 10.8f, 2.2f); Cross(g, 10.8f, 5.2f, 5.2f, 10.8f, 2.2f); }); }
        public static Bitmap RemoveDone(int size) { return Build(size, Slate, Color.Empty, Check); }
        public static Bitmap Speed(int size) { return Build(size, Color.FromArgb(230, 110, 20), Color.Empty, Bolt); }
        public static Bitmap All(int size) { return Build(size, Blue, Color.Empty, Grid); }
        public static Bitmap Downloading(int size) { return Build(size, Green, Color.Empty, DownArrow); }
        public static Bitmap Queued(int size) { return Build(size, Color.FromArgb(64, 120, 190), Color.Empty, Clock); }
        public static Bitmap Paused(int size) { return Build(size, Amber, Color.Empty, PauseBars); }
        public static Bitmap Completed(int size) { return Build(size, Green, Color.Empty, Check); }
        public static Bitmap Errors(int size) { return Build(size, Red, Color.Empty, Bang); }
        public static Bitmap BatchQueue(int size) { return Build(size, Color.FromArgb(60, 140, 90), Color.Empty, ListLines); }

        private static void InfoMark(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillEllipse(b, 7.0f, 3.6f, 2.0f, 2.0f);
                g.FillRectangle(b, 7.0f, 6.8f, 2.0f, 5.6f);
            }
        }

        private static void GearMark(Graphics g)
        {
            using (Pen p = WhitePen(1.5f))
            {
                g.DrawEllipse(p, 5.3f, 5.3f, 5.4f, 5.4f);
                g.DrawLine(p, 8f, 2.6f, 8f, 4.6f);
                g.DrawLine(p, 8f, 11.4f, 8f, 13.4f);
                g.DrawLine(p, 2.6f, 8f, 4.6f, 8f);
                g.DrawLine(p, 11.4f, 8f, 13.4f, 8f);
                g.DrawLine(p, 4.2f, 4.2f, 5.6f, 5.6f);
                g.DrawLine(p, 10.4f, 10.4f, 11.8f, 11.8f);
                g.DrawLine(p, 11.8f, 4.2f, 10.4f, 5.6f);
                g.DrawLine(p, 5.6f, 10.4f, 4.2f, 11.8f);
            }
        }

        private static void FolderMark(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillRectangle(b, 3.6f, 5.2f, 4.6f, 2.0f);
                g.FillRectangle(b, 3.6f, 6.6f, 8.8f, 5.2f);
            }
        }

        private static void CopyMark(Graphics g)
        {
            using (Pen p = WhitePen(1.4f))
            {
                g.DrawRectangle(p, 5.6f, 3.6f, 5.8f, 7.2f);
                g.DrawRectangle(p, 4.2f, 5.6f, 5.8f, 7.2f);
            }
        }

        private static void RestartMark(Graphics g)
        {
            using (Pen p = WhitePen(1.8f))
                g.DrawArc(p, 4.2f, 4.2f, 7.6f, 7.6f, -40f, 285f);
            using (SolidBrush b = new SolidBrush(Color.White))
                g.FillPolygon(b, new PointF[] { new PointF(9.2f, 3.0f), new PointF(12.2f, 5.0f), new PointF(9.0f, 6.2f) });
        }

        public static Bitmap Info(int size) { return Build(size, Color.FromArgb(26, 111, 196), Color.Empty, InfoMark); }
        public static Bitmap Options(int size) { return Build(size, Slate, Color.Empty, GearMark); }
        public static Bitmap Folder(int size) { return Build(size, Color.FromArgb(224, 158, 30), Color.Empty, FolderMark); }
        public static Bitmap Copy(int size) { return Build(size, Color.FromArgb(15, 130, 140), Color.Empty, CopyMark); }
        public static Bitmap Restart(int size) { return Build(size, Color.FromArgb(43, 107, 178), Color.Empty, RestartMark); }
        public static Bitmap Document(int size) { return Build(size, Color.FromArgb(70, 110, 160), Color.Empty, ListLines); }

        // Application icon: blue rounded tile with a white download arrow.
        public static Bitmap AppBitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                RectangleF r = new RectangleF(0.6f, 0.6f, size - 1.2f, size - 1.2f);
                using (GraphicsPath path = Rounded(r, size * 0.22f))
                using (LinearGradientBrush lb = new LinearGradientBrush(r, Color.FromArgb(52, 140, 224), Color.FromArgb(14, 84, 160), 90f))
                    g.FillPath(lb, path);
                float s = size / 16f;
                GraphicsState st = g.Save();
                g.ScaleTransform(s, s);
                using (Pen p = WhitePen(2.0f)) g.DrawLine(p, 8f, 3.0f, 8f, 9.6f);
                using (SolidBrush b = new SolidBrush(Color.White))
                {
                    g.FillPolygon(b, new PointF[] { new PointF(4.5f, 8.6f), new PointF(11.5f, 8.6f), new PointF(8f, 12.6f) });
                    g.FillRectangle(b, 3.4f, 13.2f, 9.2f, 1.5f);
                }
                g.Restore(st);
            }
            return bmp;
        }

        public static Icon AppIcon()
        {
            Bitmap bmp = AppBitmap(32);
            IntPtr h = bmp.GetHicon();
            return Icon.FromHandle(h);
        }

        private static GraphicsPath Rounded(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
