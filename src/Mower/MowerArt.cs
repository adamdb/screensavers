using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Savers
{
    /// <summary>
    /// A ride-on mower seen from above, and the lawn it works on. Design units: the cutting
    /// deck is 72 units wide, which the scene matches to the width of one stripe.
    /// </summary>
    internal static class MowerArt
    {
        public const float Cell = 176f;           // square sprite cell, mower centred
        public const float DeckWidth = 72f;
        public const float DeckFront = 22f;       // where the blades stop, ahead of centre
        public const float Reach = 82f;           // centre to the furthest painted point
        public const float ChuteAhead = 4f, ChuteOut = 46f;

        public const int Shaggy = 0, Light = 1, Dark = 2, Growing = 3, Lawns = 4;

        static readonly Color Ink = Paint.Rgb(0x1D1A17);

        // ---------------------------------------------------------------- mower

        /// <summary>The mower centred on the origin, nose toward <paramref name="heading"/> degrees (0 = right, 90 = down).</summary>
        public static void DrawMower(Graphics g, float heading)
        {
            // The shadow falls the same way whichever way the mower points.
            GraphicsState state = g.Save();
            g.TranslateTransform(6f, 8f);
            g.RotateTransform(heading);
            using (GraphicsPath outline = Silhouette())
            using (SolidBrush shadow = new SolidBrush(Paint.Rgb(85, 0x000000)))
                g.FillPath(shadow, outline);
            g.Restore(state);

            state = g.Save();
            g.RotateTransform(heading);
            using (Pen edge = Paint.Edge(Ink, 2.2f))
            {
                // Wheels, with tread across them.
                using (SolidBrush rubber = new SolidBrush(Paint.Rgb(0x232323)))
                using (Pen tread = Paint.Edge(Paint.Rgb(0x484848), 1.3f))
                {
                    foreach (RectangleF wheel in new[]
                    {
                        new RectangleF(-49, -46, 27, 17), new RectangleF(-49, 29, 27, 17),
                        new RectangleF(29, -35, 15, 11), new RectangleF(29, 24, 15, 11)
                    })
                    {
                        using (GraphicsPath path = Paint.RoundRect(wheel.X, wheel.Y, wheel.Width, wheel.Height, 4))
                        {
                            g.FillPath(rubber, path);
                            for (float x = wheel.Left + 3; x < wheel.Right - 1; x += 4)
                                g.DrawLine(tread, x, wheel.Top + 2, x, wheel.Bottom - 2);
                            g.DrawPath(edge, path);
                        }
                    }
                }

                // Cutting deck and its side chute, on the right.
                using (GraphicsPath chute = Paint.Blob(0.2f, Paint.P(-5, 34, 15, 34, 21, 50, -9, 50)))
                using (SolidBrush steel = new SolidBrush(Paint.Rgb(0x2E333A)))
                    Paint.FillDraw(g, chute, steel, edge);
                using (GraphicsPath deck = Paint.RoundRect(-13, -DeckWidth / 2, 36, DeckWidth, 11))
                using (LinearGradientBrush steel = new LinearGradientBrush(new PointF(0, -37), new PointF(0, 37), Paint.Rgb(0x6A727D), Paint.Rgb(0x3A4048)))
                {
                    Paint.FillDraw(g, deck, steel, edge);
                    using (SolidBrush bolt = new SolidBrush(Paint.Rgb(0xA9B0B8)))
                        foreach (PointF p in Paint.P(-7, -30, 17, -30, -7, 30, 17, 30))
                            g.FillEllipse(bolt, p.X - 1.6f, p.Y - 1.6f, 3.2f, 3.2f);
                }

                // Body: fenders over the back wheels, the platform, then the hood.
                ColorBlend paintwork = new ColorBlend(4);
                paintwork.Colors = new[] { Paint.Rgb(0x9C2318), Paint.Rgb(0xF07A62), Paint.Rgb(0xD8412F), Paint.Rgb(0x8E1F15) };
                paintwork.Positions = new[] { 0f, 0.38f, 0.62f, 1f };
                foreach (RectangleF fender in new[] { new RectangleF(-51, -48, 33, 20), new RectangleF(-51, 28, 33, 20) })
                {
                    using (GraphicsPath path = Paint.RoundRect(fender.X, fender.Y, fender.Width, fender.Height, 9))
                    using (SolidBrush red = new SolidBrush(Paint.Rgb(0xC23527)))
                        Paint.FillDraw(g, path, red, edge);
                }
                using (GraphicsPath platform = Paint.RoundRect(-47, -28, 52, 56, 9))
                using (LinearGradientBrush red = new LinearGradientBrush(new PointF(0, -29), new PointF(0, 29), Color.Black, Color.Black))
                {
                    red.InterpolationColors = paintwork;
                    Paint.FillDraw(g, platform, red, edge);
                }
                using (GraphicsPath hood = Hood())
                using (LinearGradientBrush red = new LinearGradientBrush(new PointF(0, -22), new PointF(0, 22), Color.Black, Color.Black))
                {
                    red.InterpolationColors = paintwork;
                    Paint.FillDraw(g, hood, red, edge);
                }
                using (Pen vent = Paint.Edge(Paint.Rgb(0x6E1A13), 2.2f))
                    for (int i = 0; i < 3; i++) g.DrawLine(vent, 34 + i * 5, -11, 34 + i * 5, 11);
                using (GraphicsPath grille = Paint.RoundRect(55, -8, 4, 16, 2))
                using (SolidBrush dark = new SolidBrush(Paint.Rgb(0x2A1512)))
                    g.FillPath(dark, grille);
                using (SolidBrush lamp = new SolidBrush(Paint.Rgb(0xFFF2B0)))
                using (Pen thin = Paint.Edge(Ink, 1.2f))
                {
                    foreach (float y in new[] { -14f, 14f })
                    {
                        g.FillEllipse(lamp, 50, y - 3.2f, 6.4f, 6.4f);
                        g.DrawEllipse(thin, 50, y - 3.2f, 6.4f, 6.4f);
                    }
                }

                // Seat and steering wheel.
                using (GraphicsPath back = Paint.RoundRect(-47, -17, 7, 34, 3))
                using (SolidBrush vinyl = new SolidBrush(Paint.Rgb(0x1F1F23)))
                    Paint.FillDraw(g, back, vinyl, edge);
                using (GraphicsPath seat = Paint.RoundRect(-42, -15, 22, 30, 6))
                using (SolidBrush vinyl = new SolidBrush(Paint.Rgb(0x2C2C31)))
                    Paint.FillDraw(g, seat, vinyl, edge);
                using (Pen wheel = Paint.Edge(Paint.Rgb(0x1B1B1B), 2.6f))
                {
                    g.DrawEllipse(wheel, -12, -8, 16, 16);
                    g.DrawLine(wheel, -4, -8, -4, 8);
                }

                // The driver: arms out to the wheel, shoulders, and a big straw hat.
                using (Pen sleeve = Paint.Edge(Paint.Rgb(0x3D74C4), 5.5f))
                {
                    g.DrawLine(sleeve, -27, -13, -9, -7);
                    g.DrawLine(sleeve, -27, 13, -9, 7);
                }
                using (SolidBrush skin = new SolidBrush(Paint.Rgb(0xF0BE90)))
                {
                    g.FillEllipse(skin, -10, -10, 5.6f, 5.6f);
                    g.FillEllipse(skin, -10, 4.4f, 5.6f, 5.6f);
                }
                using (SolidBrush shirt = new SolidBrush(Paint.Rgb(0x3D74C4)))
                {
                    g.FillEllipse(shirt, -37, -17, 19, 34);
                    g.DrawEllipse(edge, -37, -17, 19, 34);
                }
                using (SolidBrush straw = new SolidBrush(Paint.Rgb(0xEDCC7A)))
                using (SolidBrush crown = new SolidBrush(Paint.Rgb(0xE0B758)))
                using (Pen weave = Paint.Edge(Paint.Rgb(140, 0xB98F3C), 0.8f))
                using (Pen band = Paint.Edge(Paint.Rgb(0xB8322A), 2.2f))
                using (SolidBrush shine = new SolidBrush(Paint.Rgb(90, 0xFFFFFF)))
                {
                    const float cx = -27, r = 15.5f;
                    g.FillEllipse(straw, cx - r, -r, 2 * r, 2 * r);
                    for (float w = r - 2.5f; w > 9; w -= 2.2f) g.DrawEllipse(weave, cx - w, -w, 2 * w, 2 * w);
                    g.DrawEllipse(edge, cx - r, -r, 2 * r, 2 * r);
                    g.FillEllipse(crown, cx - 8.5f, -8.5f, 17, 17);
                    g.DrawEllipse(band, cx - 8.5f, -8.5f, 17, 17);
                    g.FillEllipse(shine, cx - 6, -6.5f, 7, 5);
                }
            }
            g.Restore(state);
        }

        static GraphicsPath Hood()
        {
            GraphicsPath hood = new GraphicsPath();
            hood.AddArc(-2, -22, 8, 8, 180, 90);
            hood.AddArc(30, -22, 30, 30, 270, 90);
            hood.AddArc(30, 14 - 22, 30, 30, 0, 90);
            hood.AddArc(-2, 14, 8, 8, 90, 90);
            hood.CloseFigure();
            return hood;
        }

        static GraphicsPath Silhouette()
        {
            GraphicsPath path = new GraphicsPath(FillMode.Winding);
            path.AddPath(Paint.RoundRect(-51, -48, 33, 96, 9), false);
            path.AddPath(Paint.RoundRect(-47, -28, 52, 56, 9), false);
            path.AddPath(Paint.RoundRect(-13, -36, 36, 72, 11), false);
            path.AddPath(Paint.RoundRect(29, -35, 15, 70, 4), false);
            path.AddPath(Hood(), false);
            path.AddPolygon(Paint.P(-5, 34, 15, 34, 21, 50, -9, 50));
            return path;
        }

        // ----------------------------------------------------------------- lawns

        static readonly int[] Base = { 0x2E6420, 0x6CAE48, 0x4A8A33, 0x559638 };
        static readonly int[][][] Blades =
        {
            new[] { new[] { 0x22501A, 0x2A5B1E, 0x31631F }, new[] { 0x3D7E2A, 0x48892F, 0x3B8634 }, new[] { 0x66A742, 0x7AB64E, 0x8DC15A } },
            new[] { new[] { 0x80BF58, 0x92CB64, 0x5E9E3D } },
            new[] { new[] { 0x3E7A2B, 0x55903A, 0x376E27 } },
            new[] { new[] { 0x3F7F2A, 0x4C8E31 }, new[] { 0x66A544, 0x79B451 } }
        };
        // Blades per square design unit, and their length range in design units, per pass.
        static readonly float[][] Density = { new[] { 0.05f, 0.05f, 0.025f }, new[] { 0.05f }, new[] { 0.05f }, new[] { 0.04f, 0.025f } };
        static readonly float[][] Length = { new[] { 7f, 13f }, new[] { 1.6f, 3.4f }, new[] { 1.6f, 3.4f }, new[] { 3.5f, 7.5f } };

        /// <summary>
        /// A square of lawn that tiles seamlessly: noise for the ground colour, then blades
        /// (and, on long grass, a few weeds in flower).
        /// </summary>
        public static Surface Tile(int kind, int size, float unit, int seed)
        {
            Random random = new Random(seed);
            Surface tile = new Surface(size, size);
            Ground(tile, Base[kind], kind == Shaggy ? 16 : 9, kind == Shaggy ? 14 : 7, random);

            using (Bitmap bitmap = tile.Wrap(PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float area = size * size / (unit * unit);
                float lean = Paint.Rad(-62);
                for (int pass = 0; pass < Blades[kind].Length; pass++)
                {
                    int[] colours = Blades[kind][pass];
                    Pen[] pens = new Pen[colours.Length * 2];
                    for (int i = 0; i < pens.Length; i++)
                    {
                        pens[i] = new Pen(Paint.Rgb(colours[i % colours.Length]), unit * (i < colours.Length ? 0.9f : 1.4f));
                        pens[i].StartCap = LineCap.Round;
                        pens[i].EndCap = LineCap.Triangle;
                    }
                    int count = (int)(area * Density[kind][pass]);
                    float spread = kind == Shaggy || kind == Growing ? 0.9f : 3.2f;
                    for (int i = 0; i < count; i++)
                    {
                        float x = Paint.Range(random, 0, size), y = Paint.Range(random, 0, size);
                        float angle = lean + (float)((random.NextDouble() - 0.5) * 2 * spread);
                        float length = unit * Paint.Range(random, Length[kind][0], Length[kind][1]);
                        float dx = (float)Math.Cos(angle) * length, dy = (float)Math.Sin(angle) * length;
                        Pen pen = pens[random.Next(pens.Length)];
                        Wrapped(size, x, y, length, delegate(float ox, float oy) { g.DrawLine(pen, x + ox, y + oy, x + ox + dx, y + oy + dy); });
                    }
                    foreach (Pen pen in pens) pen.Dispose();
                }
                if (kind == Shaggy) Flowers(g, size, unit, random);
            }
            tile.MakeOpaque();
            return tile;
        }

        static void Flowers(Graphics g, int size, float unit, Random random)
        {
            float area = size * size / (unit * unit);
            using (SolidBrush leaf = new SolidBrush(Paint.Rgb(0x3F9138)))
            using (SolidBrush leafLight = new SolidBrush(Paint.Rgb(0x5BAA4A)))
            using (SolidBrush yellow = new SolidBrush(Paint.Rgb(0xF4CF2C)))
            using (SolidBrush amber = new SolidBrush(Paint.Rgb(0xD9A21C)))
            using (SolidBrush white = new SolidBrush(Paint.Rgb(0xFAFAF4)))
            {
                int clover = (int)(area / 2500), dandelions = (int)(area / 6000), daisies = (int)(area / 9000);
                for (int i = 0; i < clover; i++)
                {
                    float x = Paint.Range(random, 0, size), y = Paint.Range(random, 0, size), r = unit * 1.5f;
                    Wrapped(size, x, y, r * 3, delegate(float ox, float oy)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            double a = k * 2.09 + 0.4;
                            float cx = x + ox + (float)Math.Cos(a) * r, cy = y + oy + (float)Math.Sin(a) * r;
                            g.FillEllipse(k == 0 ? leafLight : leaf, cx - r, cy - r, 2 * r, 2 * r);
                        }
                    });
                }
                for (int i = 0; i < dandelions; i++)
                {
                    float x = Paint.Range(random, 0, size), y = Paint.Range(random, 0, size), r = unit * 2.4f;
                    Wrapped(size, x, y, r, delegate(float ox, float oy)
                    {
                        g.FillEllipse(yellow, x + ox - r, y + oy - r, 2 * r, 2 * r);
                        g.FillEllipse(amber, x + ox - r * 0.45f, y + oy - r * 0.45f, r * 0.9f, r * 0.9f);
                    });
                }
                for (int i = 0; i < daisies; i++)
                {
                    float x = Paint.Range(random, 0, size), y = Paint.Range(random, 0, size), r = unit * 2.6f;
                    Wrapped(size, x, y, r * 1.5f, delegate(float ox, float oy)
                    {
                        for (int k = 0; k < 8; k++)
                        {
                            double a = k * Math.PI / 4;
                            float cx = x + ox + (float)Math.Cos(a) * r * 0.75f, cy = y + oy + (float)Math.Sin(a) * r * 0.75f;
                            g.FillEllipse(white, cx - r * 0.42f, cy - r * 0.42f, r * 0.84f, r * 0.84f);
                        }
                        g.FillEllipse(yellow, x + ox - r * 0.4f, y + oy - r * 0.4f, r * 0.8f, r * 0.8f);
                    });
                }
            }
        }

        /// <summary>Draws something once, plus again on the far side of any tile edge it crosses.</summary>
        static void Wrapped(int size, float x, float y, float radius, Action<float, float> draw)
        {
            int x0 = x - radius < 0 ? 1 : 0, x1 = x + radius > size ? 1 : 0;
            int y0 = y - radius < 0 ? 1 : 0, y1 = y + radius > size ? 1 : 0;
            for (int ox = -x1; ox <= x0; ox++)
                for (int oy = -y1; oy <= y0; oy++)
                    draw(ox * size, oy * size);
        }

        /// <summary>The base colour with per-pixel speckle and soft, tileable blotches.</summary>
        static unsafe void Ground(Surface tile, int colour, int speckle, int blotch, Random random)
        {
            const int grid = 6;
            float[,] noise = new float[grid, grid];
            for (int i = 0; i < grid; i++)
                for (int j = 0; j < grid; j++)
                    noise[i, j] = (float)random.NextDouble() * 2 - 1;

            int size = tile.Width;
            int r0 = (colour >> 16) & 255, g0 = (colour >> 8) & 255, b0 = colour & 255;
            Native.GdiFlush();
            uint* p = (uint*)tile.Bits;
            for (int y = 0; y < size; y++)
            {
                float fy = y * grid / (float)size;
                int iy = (int)fy;
                float ty = fy - iy;
                for (int x = 0; x < size; x++)
                {
                    float fx = x * grid / (float)size;
                    int ix = (int)fx;
                    float tx = fx - ix;
                    float n = Paint.Lerp(
                        Paint.Lerp(noise[ix % grid, iy % grid], noise[(ix + 1) % grid, iy % grid], tx),
                        Paint.Lerp(noise[ix % grid, (iy + 1) % grid], noise[(ix + 1) % grid, (iy + 1) % grid], tx), ty);
                    int d = (int)(n * blotch) + random.Next(-speckle, speckle + 1);
                    int r = Math.Max(0, Math.Min(255, r0 + d / 2)), gr = Math.Max(0, Math.Min(255, g0 + d)), b = Math.Max(0, Math.Min(255, b0 + d / 2));
                    p[y * size + x] = 0xFF000000u | (uint)(r << 16) | (uint)(gr << 8) | (uint)b;
                }
            }
        }
    }
}
