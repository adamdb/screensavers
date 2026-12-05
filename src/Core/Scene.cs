using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Savers
{
    /// <summary>What a scene is given to build itself for one screen.</summary>
    internal sealed class SceneContext
    {
        public int Width, Height, Seed;
        public Settings Settings;

        /// <summary>
        /// What this screen showed when the saver started, if the product asked for it.
        /// The scene takes ownership.
        /// </summary>
        public Surface Desktop;

        /// <summary>True for the thumbnail in the Screen Saver Settings dialog.</summary>
        public bool Small { get { return Height < 400; } }
    }

    /// <summary>
    /// One screen's animation. A scene keeps a back buffer, and each step records the
    /// rectangles it changed so only those are copied to the window.
    /// </summary>
    internal abstract class Scene : IDisposable
    {
        public readonly int Width, Height;
        public readonly Surface Back;
        protected readonly List<Rectangle> Dirty = new List<Rectangle>();
        protected static readonly Native.BLENDFUNCTION Over = MakeOver();

        protected Scene(int width, int height) : this(width, height, true) { }

        /// <summary>Scenes that draw with the graphics card pass false: they keep no back buffer here.</summary>
        protected Scene(int width, int height, bool backBuffer)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            if (backBuffer) Back = new Surface(Width, Height);
        }

        /// <summary>True when the window should keep one device context for its whole life (OpenGL needs it).</summary>
        public virtual bool OwnDc { get { return false; } }

        /// <summary>Called once the scene's window exists.</summary>
        public virtual void Attach(IntPtr window) { }

        /// <summary>What draws the scene, for test reports.</summary>
        public virtual string Describe() { return "GDI"; }

        /// <summary>The current picture. The caller disposes it before the scene.</summary>
        public virtual Bitmap Snapshot() { return Back.Wrap(PixelFormat.Format32bppRgb); }

        public void Step(float dt)
        {
            Dirty.Clear();
            Update(dt);
        }

        protected abstract void Update(float dt);

        public virtual void Present(IntPtr target, bool everything)
        {
            if (everything)
            {
                Native.BitBlt(target, 0, 0, Width, Height, Back.Dc, 0, 0, Native.SRCCOPY);
                return;
            }
            Rectangle bounds = new Rectangle(0, 0, Width, Height);
            foreach (Rectangle rect in Dirty)
            {
                Rectangle r = Rectangle.Intersect(rect, bounds);
                if (r.Width > 0 && r.Height > 0)
                    Native.BitBlt(target, r.X, r.Y, r.Width, r.Height, Back.Dc, r.X, r.Y, Native.SRCCOPY);
            }
        }

        /// <summary>Composites one premultiplied sprite onto the back buffer.</summary>
        protected void Blend(SpriteSheet sheet, int index, int x, int y)
        {
            Rectangle c = sheet[index];
            Native.AlphaBlend(Back.Dc, x, y, c.Width, c.Height, sheet.Surface.Dc, c.X, c.Y, c.Width, c.Height, Over);
        }

        protected void Blend(Surface source, int x, int y)
        {
            Native.AlphaBlend(Back.Dc, x, y, source.Width, source.Height, source.Dc, 0, 0, source.Width, source.Height, Over);
        }

        /// <summary>Puts back what lies under a sprite: from a surface the size of the screen, or black.</summary>
        protected void Restore(Surface from, Rectangle r)
        {
            if (from == null) Native.PatBlt(Back.Dc, r.X, r.Y, r.Width, r.Height, Native.BLACKNESS);
            else Native.BitBlt(Back.Dc, r.X, r.Y, r.Width, r.Height, from.Dc, r.X, r.Y, Native.SRCCOPY);
        }

        /// <summary>Records that something moved from <paramref name="last"/> to <paramref name="now"/>.</summary>
        protected void Moved(ref Rectangle last, ref bool hasLast, Rectangle now)
        {
            if (!hasLast) Dirty.Add(now);
            else if (last.IntersectsWith(now)) Dirty.Add(Rectangle.Union(last, now));
            else { Dirty.Add(last); Dirty.Add(now); }
            last = now;
            hasLast = true;
        }

        /// <summary>Records that something drawn last frame is no longer drawn.</summary>
        protected void Gone(ref Rectangle last, ref bool hasLast)
        {
            if (hasLast) Dirty.Add(last);
            hasLast = false;
        }

        public virtual void Dispose()
        {
            if (Back != null) Back.Dispose();
        }

        static Native.BLENDFUNCTION MakeOver()
        {
            Native.BLENDFUNCTION blend = new Native.BLENDFUNCTION();
            blend.BlendOp = 0;              // AC_SRC_OVER
            blend.SourceConstantAlpha = 255;
            blend.AlphaFormat = 1;          // AC_SRC_ALPHA
            return blend;
        }
    }

    /// <summary>
    /// Sprites of any sizes, painted once with GDI+ and packed into one premultiplied
    /// surface. The painter draws each cell with its top-left at the origin.
    /// </summary>
    internal sealed class SpriteSheet : IDisposable
    {
        public readonly Surface Surface;
        readonly Rectangle[] cells;

        public SpriteSheet(Size[] sizes, Action<Graphics, int> paint)
        {
            int limit = 4096;
            foreach (Size size in sizes) limit = Math.Max(limit, size.Width);

            cells = new Rectangle[sizes.Length];
            int x = 0, y = 0, rowHeight = 0, width = 1;
            for (int i = 0; i < sizes.Length; i++)
            {
                int w = Math.Max(1, sizes[i].Width), h = Math.Max(1, sizes[i].Height);
                if (x + w > limit)
                {
                    x = 0;
                    y += rowHeight;
                    rowHeight = 0;
                }
                cells[i] = new Rectangle(x, y, w, h);
                x += w;
                rowHeight = Math.Max(rowHeight, h);
                width = Math.Max(width, x);
            }
            Surface = new Surface(width, y + rowHeight);

            using (Bitmap bitmap = Surface.Wrap(PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                for (int i = 0; i < cells.Length; i++)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(cells[i]);
                    g.TranslateTransform(cells[i].X, cells[i].Y);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    paint(g, i);
                    g.Restore(state);
                }
            }
        }

        public Rectangle this[int index] { get { return cells[index]; } }
        public int Count { get { return cells.Length; } }

        public void Dispose()
        {
            Surface.Dispose();
        }
    }

    /// <summary>Small drawing helpers shared by the artwork.</summary>
    internal static class Paint
    {
        public static Color Rgb(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        public static Color Rgb(int alpha, int rgb) { return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Rad(float degrees) { return degrees * (float)Math.PI / 180f; }
        public static float Range(Random r, float min, float max) { return min + (float)r.NextDouble() * (max - min); }

        public static int Mix(int a, int b, float t)
        {
            int r = (int)Lerp((a >> 16) & 255, (b >> 16) & 255, t);
            int g = (int)Lerp((a >> 8) & 255, (b >> 8) & 255, t);
            int bl = (int)Lerp(a & 255, b & 255, t);
            return (r << 16) | (g << 8) | bl;
        }

        public static GraphicsPath Blob(float tension, params PointF[] points)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddClosedCurve(points, tension);
            return path;
        }

        public static PointF[] P(params float[] xy)
        {
            PointF[] points = new PointF[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new PointF(xy[2 * i], xy[2 * i + 1]);
            return points;
        }

        public static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath path = new GraphicsPath();
            r = Math.Min(r, Math.Min(w, h) / 2f);
            if (r <= 0.01f)
            {
                path.AddRectangle(new RectangleF(x, y, w, h));
                return path;
            }
            float d = r * 2;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillDraw(Graphics g, GraphicsPath path, Brush fill, Pen edge)
        {
            if (fill != null) g.FillPath(fill, path);
            if (edge != null) g.DrawPath(edge, path);
        }

        public static Pen Edge(Color colour, float width)
        {
            Pen pen = new Pen(colour, width);
            pen.LineJoin = LineJoin.Round;
            pen.StartCap = pen.EndCap = LineCap.Round;
            return pen;
        }
    }
}
