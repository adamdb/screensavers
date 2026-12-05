using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Savers
{
    /// <summary>
    /// The tank and everything in it, drawn procedurally in design units. Fish are drawn
    /// facing right, centred on the origin; a negative horizontal scale turns them round.
    /// </summary>
    internal static class AquaArt
    {
        public const int Clown = 0, Tang = 1, Angel = 2, Gold = 3, Puffer = 4, Tetra = 5, Species = 6;

        // Per fish: six tail-beat frames facing right, six facing left, four turning round.
        public const int WagFrames = 6, TurnFrames = 4, FramesPerFish = WagFrames * 2 + TurnFrames;

        public static readonly SizeF[] FishCell =
        {
            new SizeF(132, 80), new SizeF(124, 108), new SizeF(116, 156), new SizeF(170, 120), new SizeF(104, 90), new SizeF(66, 32)
        };

        public const int JellyFrames = 12;
        public static readonly SizeF JellyCell = new SizeF(110, 200);

        public const int Kelp = 0, Grass = 1, WeedKinds = 2, WeedFrames = 12;
        public static readonly SizeF[] WeedCell = { new SizeF(150, 430), new SizeF(120, 200) };

        public const int BubbleSizes = 6;

        /// <summary>The colour distant things fade toward.</summary>
        public const int WaterTone = 0x0F4466;

        static readonly Color Ink = Paint.Rgb(0x0A1828);

        // ------------------------------------------------------------------ sheets

        public static SpriteSheet FishSheet(float unit)
        {
            Size[] sizes = new Size[Species * FramesPerFish];
            for (int i = 0; i < sizes.Length; i++)
            {
                SizeF cell = FishCell[i / FramesPerFish];
                sizes[i] = new Size((int)Math.Ceiling(cell.Width * unit), (int)Math.Ceiling(cell.Height * unit));
            }
            return new SpriteSheet(sizes, delegate(Graphics g, int i)
            {
                int species = i / FramesPerFish, frame = i % FramesPerFish;
                SizeF cell = FishCell[species];
                float facing, wag;
                FramePose(frame, out facing, out wag);
                g.ScaleTransform(unit, unit);
                g.TranslateTransform(cell.Width / 2f, cell.Height / 2f);
                DrawFish(g, species, wag, facing);
            });
        }

        /// <summary>What a frame index means: which way the fish faces and where its tail is.</summary>
        public static void FramePose(int frame, out float facing, out float wag)
        {
            if (frame < WagFrames) { facing = 1; wag = frame / (float)WagFrames; }
            else if (frame < WagFrames * 2) { facing = -1; wag = (frame - WagFrames) / (float)WagFrames; }
            else
            {
                facing = (float)Math.Cos(Math.PI * (frame - WagFrames * 2 + 1) / (TurnFrames + 1));
                wag = 0.25f;
            }
        }

        public static SpriteSheet JellySheet(float unit)
        {
            Size[] sizes = new Size[JellyFrames];
            for (int i = 0; i < sizes.Length; i++)
                sizes[i] = new Size((int)Math.Ceiling(JellyCell.Width * unit), (int)Math.Ceiling(JellyCell.Height * unit));
            return new SpriteSheet(sizes, delegate(Graphics g, int i)
            {
                g.ScaleTransform(unit, unit);
                g.TranslateTransform(JellyCell.Width / 2f, 0);
                DrawJelly(g, i / (float)JellyFrames);
            });
        }

        public static SpriteSheet WeedSheet(float unit)
        {
            Size[] sizes = new Size[WeedKinds * WeedFrames];
            for (int i = 0; i < sizes.Length; i++)
            {
                SizeF cell = WeedCell[i / WeedFrames];
                sizes[i] = new Size((int)Math.Ceiling(cell.Width * unit), (int)Math.Ceiling(cell.Height * unit));
            }
            return new SpriteSheet(sizes, delegate(Graphics g, int i)
            {
                int kind = i / WeedFrames;
                SizeF cell = WeedCell[kind];
                g.ScaleTransform(unit, unit);
                g.TranslateTransform(cell.Width / 2f, cell.Height);
                DrawWeed(g, kind, (i % WeedFrames) / (float)WeedFrames);
            });
        }

        public static float BubbleRadius(int size, float unit) { return unit * (2.2f + 1.2f * size); }

        public static SpriteSheet BubbleSheet(float unit)
        {
            Size[] sizes = new Size[BubbleSizes];
            for (int i = 0; i < sizes.Length; i++)
            {
                int d = (int)Math.Ceiling(BubbleRadius(i, unit) * 2 + 4);
                sizes[i] = new Size(d, d);
            }
            return new SpriteSheet(sizes, delegate(Graphics g, int i)
            {
                float r = BubbleRadius(i, unit);
                g.TranslateTransform(r + 2, r + 2);
                DrawBubble(g, r);
            });
        }

        // ------------------------------------------------------------------- fish

        sealed class Look
        {
            public PointF[] Body, Tail, Pectoral;
            public PointF[][] Fins;
            public PointF TailBase, PectoralPivot, Eye;
            public float EyeRadius, Edge = 2.2f, TailSquash = 0.4f, PectoralLength = 14f;
            public int Top, Belly, Fin, FinAlpha = 235, Iris = 0x101820;
            public Color EdgeColour = Ink;
        }

        /// <param name="wag">Where the tail is in its beat, 0 to 1.</param>
        /// <param name="facing">1 faces right, -1 left; values between are mid-turn.</param>
        public static void DrawFish(Graphics g, int species, float wag, float facing)
        {
            GraphicsState state = g.Save();
            g.ScaleTransform(Math.Abs(facing) < 0.05f ? 0.05f * Math.Sign(facing + 0.0001f) : facing, 1f);
            Look look = LookOf(species, wag);
            float beat = (float)(2 * Math.PI * wag);

            using (Pen edge = Paint.Edge(look.EdgeColour, look.Edge))
            using (Pen rays = Paint.Edge(Paint.Rgb(70, Paint.Mix(look.Fin, 0x000000, 0.45f)), look.Edge * 0.35f))
            using (SolidBrush fin = new SolidBrush(Paint.Rgb(look.FinAlpha, look.Fin)))
            {
                // Tail: seen side-on, a sweeping tail looks narrower, so it is squashed along
                // the body and given a little vertical flutter.
                GraphicsState tailState = g.Save();
                g.TranslateTransform(look.TailBase.X, look.TailBase.Y);
                g.ScaleTransform(1f - look.TailSquash * (0.5f - 0.5f * (float)Math.Cos(beat)), 1f);
                g.MultiplyTransform(new Matrix(1, 0.12f * (float)Math.Sin(beat), 0, 1, 0, 0));
                g.TranslateTransform(-look.TailBase.X, -look.TailBase.Y);
                using (GraphicsPath tail = Paint.Blob(0.5f, look.Tail))
                {
                    g.FillPath(fin, tail);
                    Decorate(g, species, tail, false);
                    foreach (PointF tip in look.Tail) g.DrawLine(rays, look.TailBase, tip);
                    g.DrawPath(edge, tail);
                }
                g.Restore(tailState);

                foreach (PointF[] shape in look.Fins)
                {
                    using (GraphicsPath path = Paint.Blob(0.5f, shape))
                    {
                        g.FillPath(fin, path);
                        Decorate(g, species, path, false);
                        PointF root = new PointF((shape[0].X + shape[shape.Length - 1].X) / 2f, (shape[0].Y + shape[shape.Length - 1].Y) / 2f);
                        for (int i = 1; i < shape.Length - 1; i++) g.DrawLine(rays, root, shape[i]);
                        g.DrawPath(edge, path);
                    }
                }

                using (GraphicsPath body = Paint.Blob(0.55f, look.Body))
                {
                    RectangleF box = body.GetBounds();
                    using (LinearGradientBrush skin = new LinearGradientBrush(
                        new PointF(0, box.Top - 1), new PointF(0, box.Bottom + 1), Paint.Rgb(look.Top), Paint.Rgb(look.Belly)))
                        g.FillPath(skin, body);

                    GraphicsState inside = g.Save();
                    g.SetClip(body, CombineMode.Intersect);
                    Decorate(g, species, body, true);
                    using (SolidBrush gloss = new SolidBrush(Paint.Rgb(70, 0xFFFFFF)))
                        g.FillEllipse(gloss, box.Left + box.Width * 0.25f, box.Top + box.Height * 0.1f, box.Width * 0.55f, box.Height * 0.22f);
                    g.Restore(inside);
                    g.DrawPath(edge, body);
                }

                // Pectoral fin, paddling.
                GraphicsState paddle = g.Save();
                g.TranslateTransform(look.PectoralPivot.X, look.PectoralPivot.Y);
                g.RotateTransform(22f * (float)Math.Sin(beat + 1f));
                g.TranslateTransform(-look.PectoralPivot.X, -look.PectoralPivot.Y);
                using (GraphicsPath pectoral = Paint.Blob(0.4f, look.Pectoral))
                using (SolidBrush clear = new SolidBrush(Paint.Rgb(Math.Min(look.FinAlpha, 215), Paint.Mix(look.Fin, 0xFFFFFF, 0.3f))))
                using (Pen thin = Paint.Edge(look.EdgeColour, look.Edge * 0.6f))
                {
                    g.FillPath(clear, pectoral);
                    for (int i = 2; i < look.Pectoral.Length - 1; i++) g.DrawLine(rays, look.Pectoral[0], look.Pectoral[i]);
                    g.DrawPath(thin, pectoral);
                }
                g.Restore(paddle);

                // Eye.
                float r = look.EyeRadius;
                PointF e = look.Eye;
                using (SolidBrush white = new SolidBrush(Paint.Rgb(0xFBFCFD)))
                using (SolidBrush iris = new SolidBrush(Paint.Rgb(look.Iris)))
                using (SolidBrush pupil = new SolidBrush(Paint.Rgb(0x05080C)))
                using (SolidBrush glint = new SolidBrush(Paint.Rgb(0xFFFFFF)))
                using (Pen ring = Paint.Edge(look.EdgeColour, look.Edge * 0.6f))
                {
                    g.FillEllipse(white, e.X - r, e.Y - r, 2 * r, 2 * r);
                    g.FillEllipse(iris, e.X - r * 0.45f, e.Y - r * 0.68f, r * 1.36f, r * 1.36f);
                    g.FillEllipse(pupil, e.X - r * 0.2f, e.Y - r * 0.42f, r * 0.84f, r * 0.84f);
                    g.FillEllipse(glint, e.X + r * 0.05f, e.Y - r * 0.55f, r * 0.38f, r * 0.38f);
                    g.DrawEllipse(ring, e.X - r, e.Y - r, 2 * r, 2 * r);
                }
            }
            g.Restore(state);
        }

        static Look LookOf(int species, float wag)
        {
            Look k = new Look();
            float ripple = (float)Math.Sin(2 * Math.PI * wag);
            switch (species)
            {
                case Clown:
                    k.Body = Paint.P(46, 1, 38, -13, 18, -21, -6, -21, -24, -14, -34, -5, -34, 5, -24, 13, -4, 19, 20, 18, 38, 11);
                    k.TailBase = new PointF(-33, 0);
                    k.Tail = Paint.P(-33, -6, -48, -17, -58, -9, -55, 0, -58, 9, -48, 17, -33, 6);
                    k.Fins = new[]
                    {
                        Paint.P(-22, -12, -16, -26, -2, -30, 10, -25, 16, -18),
                        Paint.P(-20, 12, -16, 24, -6, 26, 4, 17),
                        Paint.P(10, 16, 6, 28, 16, 24)
                    };
                    k.PectoralPivot = new PointF(14, 4);
                    k.Eye = new PointF(33, -4);
                    k.EyeRadius = 4.8f;
                    k.Top = 0xE0500C; k.Belly = 0xFF9E48; k.Fin = 0xF27424; k.FinAlpha = 255;
                    k.EdgeColour = Paint.Rgb(0x14100C); k.Edge = 2.6f;
                    break;

                case Tang:
                    k.Body = Paint.P(47, -1, 40, -8, 26, -24, 4, -32, -16, -27, -30, -12, -35, -3, -35, 3, -30, 12, -16, 27, 4, 32, 26, 24, 40, 8);
                    k.TailBase = new PointF(-34, 0);
                    k.Tail = Paint.P(-34, -6, -46, -18, -55, -21, -50, -8, -48, 0, -50, 8, -55, 21, -46, 18, -34, 6);
                    k.Fins = new[]
                    {
                        Paint.P(24, -24, 10, -39, -8, -44, -25, -34, -33, -16, -24, -12, -4, -26, 16, -22),
                        Paint.P(20, 24, 6, 37, -10, 42, -25, 31, -33, 16, -24, 12, -4, 24, 14, 20)
                    };
                    k.PectoralPivot = new PointF(14, 3);
                    k.Eye = new PointF(28, -9);
                    k.EyeRadius = 4.4f;
                    k.Top = 0xF0B000; k.Belly = 0xFFE866; k.Fin = 0xFFCF1A; k.FinAlpha = 235;
                    break;

                case Angel:
                    k.Body = Paint.P(37, -1, 28, -12, 12, -22, -8, -22, -24, -12, -30, -3, -30, 3, -24, 12, -8, 22, 12, 22, 28, 12);
                    k.TailBase = new PointF(-29, 0);
                    k.Tail = Paint.P(-29, -5, -44, -20, -52, -22, -48, 0, -52, 22, -44, 20, -29, 5);
                    k.Fins = new[]
                    {
                        Paint.P(18, -20, 6, -48, -10, -72, -17, -68, -21, -40, -26, -12, -6, -18),
                        Paint.P(18, 20, 6, 48, -10, 72, -17, 68, -21, 40, -26, 12, -6, 18)
                    };
                    k.PectoralPivot = new PointF(12, 5);
                    k.Eye = new PointF(26, -5);
                    k.EyeRadius = 4.6f;
                    k.Iris = 0xC8402A;
                    k.Top = 0xC9D3DB; k.Belly = 0xF8FBFD; k.Fin = 0xDDE5EB; k.FinAlpha = 205;
                    break;

                case Gold:
                    k.Body = Paint.P(37, 2, 30, -12, 14, -24, -8, -24, -22, -15, -28, -3, -28, 4, -22, 14, -6, 23, 14, 23, 30, 13);
                    k.TailBase = new PointF(-26, 0);
                    float a = 4 * ripple, b = 4 * (float)Math.Sin(2 * Math.PI * wag + 1.3);
                    k.Tail = Paint.P(-26, -6, -42, -22, -60, -33 + a, -80, -30 + b, -74, -14 + a, -60, -5, -56, 0,
                                     -60, 5, -74, 14 - a, -80, 30 - b, -60, 33 - a, -42, 22, -26, 6);
                    k.TailSquash = 0.25f;
                    k.Fins = new[]
                    {
                        Paint.P(10, -23, 2, -40, -12, -41, -20, -22),
                        Paint.P(6, 22, 0, 33, -7, 24),
                        Paint.P(-12, 20, -19, 31, -23, 17)
                    };
                    k.PectoralPivot = new PointF(14, 6);
                    k.Eye = new PointF(24, -6);
                    k.EyeRadius = 5.6f;
                    k.Top = 0xE46F0C; k.Belly = 0xFFC45C; k.Fin = 0xFFAE45; k.FinAlpha = 225;
                    break;

                case Puffer:
                    k.Body = Paint.P(33, 0, 28, -16, 12, -28, -8, -28, -24, -18, -30, -6, -30, 6, -24, 18, -8, 28, 12, 28, 28, 16);
                    k.TailBase = new PointF(-29, 0);
                    k.Tail = Paint.P(-29, -5, -41, -11, -45, 0, -41, 11, -29, 5);
                    k.Fins = new[]
                    {
                        Paint.P(-12, -26, -20, -38, -27, -22),
                        Paint.P(-12, 26, -20, 38, -27, 22)
                    };
                    k.PectoralPivot = new PointF(8, 2);
                    k.Eye = new PointF(18, -9);
                    k.EyeRadius = 6.5f;
                    k.PectoralLength = 11f;
                    k.Iris = 0x4E9A5E;
                    k.Top = 0xB39548; k.Belly = 0xFFFFFF; k.Fin = 0xE2CC86; k.FinAlpha = 210;
                    break;

                default: // Tetra
                    k.Body = Paint.P(24, 1, 19, -5, 6, -8, -10, -6, -19, -2, -19, 2, -10, 6, 6, 8, 19, 5);
                    k.TailBase = new PointF(-18, 0);
                    k.Tail = Paint.P(-18, -2, -27, -8, -25, 0, -27, 8, -18, 2);
                    k.Fins = new[] { Paint.P(-1, -7, -6, -13, -10, -6) };
                    k.PectoralPivot = new PointF(10, 3);
                    k.Eye = new PointF(17, -1);
                    k.EyeRadius = 2.5f;
                    k.Top = 0x5C7A82; k.Belly = 0xDCE6E4; k.Fin = 0xC8D6D8; k.FinAlpha = 130;
                    k.Edge = 1.4f;
                    k.PectoralLength = 6f;
                    break;
            }
            // The pectoral fin: a small fan swept back from its root behind the gills.
            List<PointF> fan = new List<PointF>();
            fan.Add(k.PectoralPivot);
            for (int i = 0; i <= 4; i++)
            {
                double angle = Math.PI * (150 + i * 16) / 180;
                float reach = k.PectoralLength * (i == 0 || i == 4 ? 0.8f : 1f);
                fan.Add(new PointF(k.PectoralPivot.X + reach * (float)Math.Cos(angle), k.PectoralPivot.Y + reach * (float)Math.Sin(angle) * 0.75f + reach * 0.35f));
            }
            k.Pectoral = fan.ToArray();
            return k;
        }

        /// <summary>Markings, clipped to the body or a fin.</summary>
        static void Decorate(Graphics g, int species, GraphicsPath region, bool body)
        {
            GraphicsState state = g.Save();
            g.SetClip(region, CombineMode.Intersect);
            switch (species)
            {
                case Clown:
                    if (!body) break;
                    using (SolidBrush white = new SolidBrush(Paint.Rgb(0xFFFFFF)))
                    using (Pen black = Paint.Edge(Paint.Rgb(0x14100C), 1.8f))
                    {
                        foreach (PointF[] band in new[]
                        {
                            Paint.P(16, -30, 24, -30, 22, -10, 24, 10, 25, 30, 17, 30, 14, 10, 14, -10),
                            Paint.P(-10, -30, 0, -30, 4, -10, 2, 10, -2, 30, -12, 30, -8, 10, -6, -10),
                            Paint.P(-31, -14, -26, -14, -27, 14, -32, 14)
                        })
                        {
                            using (GraphicsPath path = Paint.Blob(0.4f, band))
                            {
                                g.FillPath(white, path);
                                g.DrawPath(black, path);
                            }
                        }
                    }
                    break;

                case Tang:
                    if (!body) break;
                    using (SolidBrush spine = new SolidBrush(Paint.Rgb(0xFFFDF2)))
                        g.FillEllipse(spine, -33, -1.6f, 7, 3.2f);
                    break;

                case Angel:
                    using (SolidBrush bar = new SolidBrush(Paint.Rgb(body ? 205 : 150, 0x262A33)))
                    {
                        g.FillPolygon(bar, Paint.P(18, -40, 23, -40, 24, 40, 19, 40));
                        g.FillPolygon(bar, Paint.P(-1, -80, 6, -80, 7, 80, 0, 80));
                        g.FillPolygon(bar, Paint.P(-19, -80, -13, -80, -12, 80, -18, 80));
                    }
                    break;

                case Gold:
                    if (!body) break;
                    using (Pen scale = Paint.Edge(Paint.Rgb(55, 0xFFE9A8), 0.9f))
                        for (float x = -22; x < 30; x += 6)
                            for (float y = -22; y < 22; y += 6)
                                g.DrawArc(scale, x + ((int)((y + 22) / 6) % 2) * 3, y, 6, 6, 70, 220);
                    break;

                case Puffer:
                    if (!body) break;
                    using (SolidBrush spot = new SolidBrush(Paint.Rgb(0x6B4A22)))
                    {
                        Random random = new Random(9);
                        for (int i = 0; i < 26; i++)
                        {
                            float x = -26 + (float)random.NextDouble() * 52, y = -28 + (float)random.NextDouble() * 22;
                            float r = 1.2f + (float)random.NextDouble() * 1.6f;
                            g.FillEllipse(spot, x - r, y - r, 2 * r, 2 * r);
                        }
                    }
                    using (SolidBrush mouth = new SolidBrush(Paint.Rgb(0x7A5A2E)))
                        g.FillEllipse(mouth, 30, 0, 3.4f, 3.4f);
                    break;

                case Tetra:
                    if (!body) break;
                    using (GraphicsPath stripe = Paint.Blob(0.5f, Paint.P(19, -3.4f, 6, -4.8f, -10, -3.2f, -15, -1.2f, -10, 0.4f, 6, -0.2f, 19, -1.2f)))
                    using (LinearGradientBrush blue = new LinearGradientBrush(new PointF(-15, 0), new PointF(19, 0), Paint.Rgb(0x2E6BFF), Paint.Rgb(0x3BEBFF)))
                        g.FillPath(blue, stripe);
                    using (GraphicsPath red = Paint.Blob(0.5f, Paint.P(2, 1.4f, -10, 1, -17, 1.6f, -16, 4.6f, -8, 6.2f, 2, 6.6f)))
                    using (SolidBrush crimson = new SolidBrush(Paint.Rgb(0xE3263A)))
                        g.FillPath(crimson, red);
                    break;
            }
            g.Restore(state);
        }

        // ---------------------------------------------------------------- jelly

        /// <summary>A jellyfish, bell top-centre at the origin. Pulse 0 is relaxed, 0.5 fully contracted.</summary>
        public static void DrawJelly(Graphics g, float pulse)
        {
            double beat = 2 * Math.PI * pulse;
            float c = 0.5f - 0.5f * (float)Math.Cos(beat);
            float halfW = Paint.Lerp(46, 33, c), height = Paint.Lerp(30, 40, c);
            const float top = 10;
            float rim = top + height;

            // Tentacles and oral arms trail behind, lagging the pulse.
            using (Pen tentacle = Paint.Edge(Paint.Rgb(130, 0xF5C2FF), 1.1f))
            {
                for (int i = 0; i < 11; i++)
                {
                    float x0 = Paint.Lerp(-halfW * 0.92f, halfW * 0.92f, i / 10f);
                    float length = 95 + 22 * (float)Math.Sin(i * 2.1);
                    PointF[] line = new PointF[8];
                    for (int j = 0; j < line.Length; j++)
                    {
                        float t = j / (float)(line.Length - 1);
                        float sway = 7 * t * (float)Math.Sin(beat - t * 3.2 + i);
                        line[j] = new PointF(x0 * (1 - 0.35f * t) + sway, rim + t * length);
                    }
                    g.DrawCurve(tentacle, line);
                }
            }
            using (SolidBrush arm = new SolidBrush(Paint.Rgb(140, 0xF0A2E4)))
            using (Pen armEdge = Paint.Edge(Paint.Rgb(150, 0xFFD3F6), 0.9f))
            {
                for (int i = 0; i < 4; i++)
                {
                    float x0 = -9 + i * 6;
                    const int n = 10;
                    PointF[] ribbon = new PointF[n * 2];
                    for (int j = 0; j < n; j++)
                    {
                        float t = j / (float)(n - 1);
                        float x = x0 + 7 * t * (float)Math.Sin(beat - t * 2.6 + i * 1.7);
                        float y = rim - 4 + t * 72;
                        float w = 4.5f * (1 - t * 0.75f) * (1 + 0.3f * (float)Math.Sin(t * 14 + i));
                        ribbon[j] = new PointF(x - w, y);
                        ribbon[n * 2 - 1 - j] = new PointF(x + w, y);
                    }
                    using (GraphicsPath path = Paint.Blob(0.5f, ribbon))
                    {
                        g.FillPath(arm, path);
                        g.DrawPath(armEdge, path);
                    }
                }
            }

            using (GraphicsPath bell = new GraphicsPath())
            {
                bell.AddBezier(-halfW, rim, -halfW * 1.02f, top + height * 0.15f, -halfW * 0.55f, top, 0, top);
                bell.AddBezier(0, top, halfW * 0.55f, top, halfW * 1.02f, top + height * 0.15f, halfW, rim);
                const int scallops = 8;
                for (int i = 0; i < scallops; i++)
                {
                    float x1 = halfW - 2 * halfW * i / scallops, x2 = halfW - 2 * halfW * (i + 1) / scallops;
                    bell.AddBezier(x1, rim, x1 - (x1 - x2) * 0.2f, rim + 4, x2 + (x1 - x2) * 0.2f, rim + 4, x2, rim);
                }
                bell.CloseFigure();
                using (PathGradientBrush glow = new PathGradientBrush(bell))
                using (Pen edge = Paint.Edge(Paint.Rgb(210, 0xF6D2FF), 1.5f))
                {
                    glow.CenterPoint = new PointF(0, top + height * 0.45f);
                    glow.CenterColor = Paint.Rgb(170, 0xFFE2F4);
                    glow.SurroundColors = new[] { Paint.Rgb(120, 0xB874F0) };
                    g.FillPath(glow, bell);
                    g.DrawPath(edge, bell);
                }
            }
            using (Pen gonad = Paint.Edge(Paint.Rgb(150, 0xFF8FD0), 2f))
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * halfW * 0.32f;
                    g.DrawEllipse(gonad, x - halfW * 0.13f, top + height * 0.42f, halfW * 0.26f, height * 0.32f);
                }
            }
            using (SolidBrush shine = new SolidBrush(Paint.Rgb(90, 0xFFFFFF)))
                g.FillEllipse(shine, -halfW * 0.6f, top + height * 0.12f, halfW * 0.55f, height * 0.25f);
        }

        // ---------------------------------------------------------------- weeds

        /// <summary>A clump of weed rooted at the origin, growing upward. Sway runs 0 to 1 and loops.</summary>
        public static void DrawWeed(Graphics g, int kind, float sway)
        {
            double phase = 2 * Math.PI * sway;
            Random random = new Random(kind == Kelp ? 31 : 57);
            if (kind == Kelp)
            {
                for (int s = 0; s < 4; s++)
                {
                    float x0 = -30 + s * 20 + Paint.Range(random, -6, 6);
                    float height = Paint.Range(random, 330, 410);
                    float offset = Paint.Range(random, 0, 6.28f);
                    DrawStrand(g, x0, height, 9f, 3.5f, 24f, phase, offset, 0x23531F, 0x74B444, true, random);
                }
            }
            else
            {
                for (int s = 0; s < 13; s++)
                {
                    float x0 = Paint.Range(random, -34, 34);
                    float height = Paint.Range(random, 90, 185);
                    float offset = Paint.Range(random, 0, 6.28f);
                    int[] tips = { 0x7FC24A, 0x5DAA3F, 0x92C95A, 0x4E9A3A };
                    DrawStrand(g, x0, height, 6f, 0.6f, 16f, phase, offset, 0x2C6424, tips[s % tips.Length], false, random);
                }
            }
        }

        static void DrawStrand(Graphics g, float x0, float height, float baseWidth, float tipWidth, float amplitude,
            double phase, float offset, int rootColour, int tipColour, bool leaves, Random random)
        {
            const int n = 22;
            PointF[] centre = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float x = x0 + amplitude * (float)Math.Pow(t, 1.4) * (float)Math.Sin(phase + offset + t * 2.3)
                    + 8 * t * (float)Math.Sin(offset);
                centre[i] = new PointF(x, -t * height);
            }
            PointF[] outline = new PointF[n * 2];
            for (int i = 0; i < n; i++)
            {
                PointF a = centre[Math.Max(0, i - 1)], b = centre[Math.Min(n - 1, i + 1)];
                float dx = b.X - a.X, dy = b.Y - a.Y, len = (float)Math.Sqrt(dx * dx + dy * dy) + 0.0001f;
                float nx = -dy / len, ny = dx / len;
                float w = Paint.Lerp(baseWidth, tipWidth, i / (float)(n - 1)) / 2f;
                outline[i] = new PointF(centre[i].X + nx * w, centre[i].Y + ny * w);
                outline[n * 2 - 1 - i] = new PointF(centre[i].X - nx * w, centre[i].Y - ny * w);
            }

            using (LinearGradientBrush fill = new LinearGradientBrush(new PointF(0, 1), new PointF(0, -height - 1), Paint.Rgb(rootColour), Paint.Rgb(tipColour)))
            using (Pen edge = Paint.Edge(Paint.Rgb(0x123010), 1.3f))
            {
                if (leaves)
                {
                    using (SolidBrush leaf = new SolidBrush(Paint.Rgb(235, Paint.Mix(rootColour, tipColour, 0.6f))))
                    using (Pen rib = Paint.Edge(Paint.Rgb(120, 0x1E4A18), 0.8f))
                    {
                        for (int i = 3; i < n - 1; i += 3)
                        {
                            PointF at = centre[i];
                            PointF next = centre[i + 1];
                            float angle = (float)Math.Atan2(next.Y - at.Y, next.X - at.X);
                            float side = (i / 3) % 2 == 0 ? 1 : -1;
                            float a2 = angle + side * 0.6f;
                            float length = 34 - i * 0.6f;
                            PointF tip = new PointF(at.X + (float)Math.Cos(a2) * length, at.Y + (float)Math.Sin(a2) * length);
                            PointF mid = new PointF((at.X + tip.X) / 2, (at.Y + tip.Y) / 2);
                            float px = -(tip.Y - at.Y) / length * 6, py = (tip.X - at.X) / length * 6;
                            using (GraphicsPath blade = Paint.Blob(0.6f, at, new PointF(mid.X + px, mid.Y + py), tip, new PointF(mid.X - px, mid.Y - py)))
                            {
                                g.FillPath(leaf, blade);
                                g.DrawPath(edge, blade);
                            }
                            g.DrawLine(rib, at, tip);
                        }
                    }
                }
                using (GraphicsPath strand = new GraphicsPath())
                {
                    strand.AddPolygon(outline);
                    g.FillPath(fill, strand);
                    g.DrawPath(edge, strand);
                }
            }
        }

        // ---------------------------------------------------------------- bubble

        public static void DrawBubble(Graphics g, float r)
        {
            using (SolidBrush inside = new SolidBrush(Paint.Rgb(34, 0xBFEFFF)))
            using (Pen rim = new Pen(Paint.Rgb(175, 0xDDF7FF), Math.Max(1f, r * 0.13f)))
            using (Pen shade = new Pen(Paint.Rgb(90, 0xFFFFFF), Math.Max(1f, r * 0.1f)))
            using (SolidBrush glint = new SolidBrush(Paint.Rgb(225, 0xFFFFFF)))
            {
                g.FillEllipse(inside, -r, -r, 2 * r, 2 * r);
                g.DrawEllipse(rim, -r, -r, 2 * r, 2 * r);
                g.DrawArc(shade, -r * 0.7f, -r * 0.7f, r * 1.4f, r * 1.4f, 20, 70);
                g.FillEllipse(glint, -r * 0.55f, -r * 0.6f, r * 0.42f, r * 0.28f);
            }
        }

        // ------------------------------------------------------------------ tank

        /// <summary>
        /// The still parts of the tank, at full size: water, light from above, distant rocks,
        /// the sand floor, pebbles and the stone the bubbles rise from.
        /// </summary>
        public static void PaintTank(Graphics g, int width, int height, float unit, Random random,
            out float floorTop, out PointF bubbler)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            floorTop = height * 0.84f;

            using (LinearGradientBrush water = new LinearGradientBrush(new Point(0, -1), new Point(0, height + 1), Color.Black, Color.Black))
            {
                ColorBlend blend = new ColorBlend(4);
                blend.Colors = new[] { Paint.Rgb(0x2A8BAA), Paint.Rgb(0x14597F), Paint.Rgb(0x0A3456), Paint.Rgb(0x06223A) };
                blend.Positions = new[] { 0f, 0.35f, 0.75f, 1f };
                water.InterpolationColors = blend;
                g.FillRectangle(water, 0, 0, width, height);
            }

            // Shafts of light from the surface, slanting a little.
            for (int i = 0; i < 6; i++)
            {
                float x = Paint.Range(random, -0.1f, 1.0f) * width, w = Paint.Range(random, 0.03f, 0.09f) * width;
                float lean = height * 0.35f;
                PointF[] shaft = { new PointF(x, 0), new PointF(x + w, 0), new PointF(x + w * 1.8f + lean, height * 0.8f), new PointF(x + lean, height * 0.8f) };
                using (LinearGradientBrush light = new LinearGradientBrush(new PointF(0, -1), new PointF(0, height * 0.8f), Paint.Rgb(46, 0xCFF6FF), Paint.Rgb(0, 0xCFF6FF)))
                    g.FillPolygon(light, shaft);
            }

            // Far rocks, half lost in the blue.
            for (int i = 0; i < 9; i++)
            {
                float cx = Paint.Range(random, -0.05f, 1.05f) * width, w = Paint.Range(random, 0.08f, 0.2f) * width;
                float h = Paint.Range(random, 0.06f, 0.16f) * height;
                using (GraphicsPath rock = Paint.Blob(0.6f, Paint.P(cx - w / 2, floorTop + 4, cx - w * 0.35f, floorTop - h * 0.7f,
                    cx - w * 0.05f, floorTop - h, cx + w * 0.3f, floorTop - h * 0.8f, cx + w / 2, floorTop + 4)))
                using (SolidBrush fill = new SolidBrush(Paint.Rgb(0x0C3650)))
                    g.FillPath(fill, rock);
            }

            // Sand.
            using (GraphicsPath sand = new GraphicsPath())
            {
                List<PointF> edge = new List<PointF>();
                for (int i = 0; i <= 24; i++)
                    edge.Add(new PointF(width * i / 24f, floorTop + height * 0.012f * (float)Math.Sin(i * 0.9 + 1)));
                edge.Add(new PointF(width, height));
                edge.Add(new PointF(0, height));
                sand.AddCurve(edge.GetRange(0, 25).ToArray(), 0.5f);
                sand.AddLine(width, floorTop, width, height);
                sand.AddLine(width, height, 0, height);
                sand.CloseFigure();
                using (LinearGradientBrush fill = new LinearGradientBrush(new PointF(0, floorTop - height * 0.02f), new PointF(0, height + 1), Paint.Rgb(0x7E7A5E), Paint.Rgb(0xD8C08A)))
                    g.FillPath(fill, sand);

                GraphicsState state = g.Save();
                g.SetClip(sand, CombineMode.Intersect);
                using (Pen ripple = new Pen(Paint.Rgb(60, 0xFFF1C8), Math.Max(1f, unit * 1.2f)))
                {
                    for (int i = 0; i < 40; i++)
                    {
                        float y = Paint.Range(random, floorTop, height), x = Paint.Range(random, -0.1f, 1f) * width;
                        float w = Paint.Range(random, 0.05f, 0.14f) * width;
                        g.DrawBezier(ripple, x, y, x + w * 0.3f, y - unit * 3, x + w * 0.7f, y + unit * 3, x + w, y);
                    }
                }
                int grains = (int)(width * (height - floorTop) / (unit * unit * 30));
                using (SolidBrush dark = new SolidBrush(Paint.Rgb(90, 0x6E5A38)))
                using (SolidBrush light = new SolidBrush(Paint.Rgb(110, 0xFFF4D6)))
                {
                    for (int i = 0; i < grains; i++)
                    {
                        float x = Paint.Range(random, 0, width), y = Paint.Range(random, floorTop, height);
                        float r = unit * Paint.Range(random, 0.4f, 0.9f);
                        g.FillEllipse(i % 3 == 0 ? light : dark, x - r, y - r, 2 * r, 2 * r);
                    }
                }

                // Pebbles, more and bigger toward the front.
                int[] stones = { 0x8C8478, 0x6F6A63, 0xA47B5A, 0x5E6670, 0xB8AE9C };
                for (int i = 0; i < 70; i++)
                {
                    float depth = (float)Math.Pow(random.NextDouble(), 0.7);
                    float y = floorTop + depth * (height - floorTop), x = Paint.Range(random, 0, width);
                    float r = unit * Paint.Range(random, 3f, 7f) * (0.5f + depth);
                    int colour = stones[random.Next(stones.Length)];
                    using (LinearGradientBrush stone = new LinearGradientBrush(new PointF(x - r, y - r), new PointF(x + r, y + r),
                        Paint.Rgb(Paint.Mix(colour, 0xFFFFFF, 0.3f)), Paint.Rgb(Paint.Mix(colour, 0x000000, 0.35f))))
                    using (Pen edge2 = new Pen(Paint.Rgb(120, 0x1A1712), Math.Max(1f, unit * 0.8f)))
                    {
                        g.FillEllipse(stone, x - r, y - r * 0.62f, 2 * r, r * 1.24f);
                        g.DrawEllipse(edge2, x - r, y - r * 0.62f, 2 * r, r * 1.24f);
                    }
                }
                g.Restore(state);
            }

            // Two nearer rocks.
            for (int i = 0; i < 2; i++)
            {
                float cx = width * (i == 0 ? Paint.Range(random, 0.15f, 0.35f) : Paint.Range(random, 0.6f, 0.85f));
                float w = unit * Paint.Range(random, 120, 190), h = unit * Paint.Range(random, 70, 120);
                float baseY = floorTop + (height - floorTop) * 0.35f;
                using (GraphicsPath rock = Paint.Blob(0.55f, Paint.P(cx - w / 2, baseY, cx - w * 0.42f, baseY - h * 0.6f, cx - w * 0.12f, baseY - h,
                    cx + w * 0.22f, baseY - h * 0.85f, cx + w * 0.46f, baseY - h * 0.35f, cx + w / 2, baseY)))
                using (LinearGradientBrush fill = new LinearGradientBrush(new PointF(cx - w / 2, baseY - h), new PointF(cx + w / 2, baseY), Paint.Rgb(0x5D6E78), Paint.Rgb(0x26313A)))
                using (Pen edge = new Pen(Paint.Rgb(0x141C22), unit * 2f))
                {
                    g.FillPath(fill, rock);
                    g.DrawPath(edge, rock);
                }
            }

            // The air stone.
            bubbler = new PointF(width * Paint.Range(random, 0.42f, 0.58f), floorTop + (height - floorTop) * 0.3f);
            using (SolidBrush stone = new SolidBrush(Paint.Rgb(0x8A8F96)))
            using (Pen edge = new Pen(Paint.Rgb(0x2A2F36), unit * 1.6f))
            {
                float r = unit * 9;
                g.FillEllipse(stone, bubbler.X - r, bubbler.Y - r * 0.5f, 2 * r, r);
                g.DrawEllipse(edge, bubbler.X - r, bubbler.Y - r * 0.5f, 2 * r, r);
            }
        }
    }
}
