using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Savers
{
    internal struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V3 operator *(V3 a, float k) { return new V3(a.X * k, a.Y * k, a.Z * k); }
    }

    /// <summary>
    /// Fixed axonometric camera. +X is the direction of flight (down-left on screen),
    /// +Y comes toward the viewer's right, +Z is up.
    /// </summary>
    internal sealed class Iso
    {
        readonly float ox, oy;
        public Iso(float originX, float originY) { ox = originX; oy = originY; }
        public PointF P(float x, float y, float z) { return new PointF(ox + (y - x) * 0.866f, oy + (x + y) * 0.5f - z); }
        public PointF P(V3 v) { return P(v.X, v.Y, v.Z); }
    }

    /// <summary>All artwork is drawn procedurally, in design units, into a fixed-size cell.</summary>
    internal static class Art
    {
        public const float CellW = 176f, CellH = 164f;
        public const int WingFrames = 10;

        // A style dresses the toasters and the toast alike: four finishes that go with how
        // well done the toast is, plus the mid-90s pixel-art look.
        public const int Light = 0, Golden = 1, Dark = 2, Burnt = 3, Retro = 4;
        public const int Styles = 5;

        // One atlas row per style in use: the wing frames, then that style's slice of toast.
        public const int ToastColumn = WingFrames;
        public const int Columns = WingFrames + 1;

        // Toaster body, in design units.
        const float L = 62f, W = 36f, H = 46f;
        const float Outline = 3.6f;

        static readonly Color Ink = Rgb(0x141B2B);

        static Color Rgb(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        static Color Rgb(int alpha, int rgb) { return Color.FromArgb(alpha, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        static float Rad(float degrees) { return degrees * (float)Math.PI / 180f; }

        // ------------------------------------------------------------------ atlas

        /// <summary>
        /// Renders every animation frame at <paramref name="unit"/> pixels per design unit
        /// into one premultiplied sheet, with a row for each of the given styles.
        /// </summary>
        public static Surface BuildAtlas(float unit, float brightness, int[] styles, out int cellW, out int cellH)
        {
            cellW = Math.Max(2, (int)Math.Ceiling(CellW * unit));
            cellH = Math.Max(2, (int)Math.Ceiling(CellH * unit));
            Surface surface = new Surface(cellW * Columns, cellH * styles.Length);
            using (Bitmap bitmap = surface.Wrap(PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                for (int row = 0; row < styles.Length; row++)
                    for (int column = 0; column < Columns; column++)
                        DrawCell(g, styles[row], column, column * cellW, row * cellH, cellW, cellH, unit);
            }
            if (brightness < 0.999f)
                surface.Tint(brightness * 0.92f, brightness * 0.97f, brightness);
            return surface;
        }

        public static void DrawCell(Graphics g, int style, int column, int x, int y, int cellW, int cellH, float unit)
        {
            GraphicsState state = g.Save();
            g.SetClip(new Rectangle(x, y, cellW, cellH));
            if (style == Retro && column == ToastColumn)
            {
                DrawRetro(g, x, y, cellW, cellH, unit, ToastPalette, delegate(Graphics small) { DrawToast(small, Retro); });
            }
            else if (style == Retro)
            {
                // Sprites of the time had four wing positions, not ten.
                float lift = (float)Math.Round(column * (RetroWingPoses - 1) / (double)(WingFrames - 1)) / (RetroWingPoses - 1);
                DrawRetro(g, x, y, cellW, cellH, unit, ChromePalette, delegate(Graphics small) { DrawToaster(small, lift, Light); });
            }
            else
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TranslateTransform(x, y);
                g.ScaleTransform(unit, unit);
                if (column == ToastColumn) DrawToast(g, style);
                else DrawToaster(g, column / (float)(WingFrames - 1), style);
            }
            g.Restore(state);
        }

        // ---------------------------------------------------------------- toaster

        /// <param name="lift">0 = wings at the bottom of the stroke, 1 = fully raised.</param>
        /// <param name="finish">Light is polished chrome, Golden brass, Dark bronze, Burnt scorched steel.</param>
        public static void DrawToaster(Graphics g, float lift, int finish)
        {
            Iso iso = new Iso(94f, 108f);
            // The near wing stops short of the angle where the camera would see it edge-on.
            DrawWing(g, iso, true, Lerp(-30f, 62f, lift), finish);
            DrawBody(g, iso, finish);
            DrawWing(g, iso, false, Lerp(-30f, 24f, lift), finish);
        }

        // Shadow, mid-tone and highlight of each metal. The body is painted as chrome and
        // re-toned through these, so every finish keeps the same banding and reflections.
        static readonly int[][] Metals =
        {
            null,
            new[] { 0x6A4508, 0xD9A52E, 0xFFF4C8 },
            new[] { 0x2B170A, 0x8C5527, 0xE9BC8C },
            new[] { 0x0D0D10, 0x34353B, 0x8B8E97 }
        };

        static readonly int[] WingTop = { 0xFFFFFF, 0xFFFAEE, 0xF7EBDC, 0xB9B4AE };
        static readonly int[] WingUnder = { 0xE2E8F2, 0xEFE5CE, 0xDDCEBA, 0x98938D };
        static readonly int[] VaneTop = { 0xB7C2D4, 0xD3C5A3, 0xBDAA90, 0x7D7974 };
        static readonly int[] VaneUnder = { 0xA3AFC4, 0xBFB08C, 0xA8967D, 0x6B6762 };

        static Color Metal(int chrome, int finish)
        {
            int[] ramp = Metals[finish];
            if (ramp == null) return Rgb(chrome);
            float brightness = (((chrome >> 16) & 255) * 0.30f + ((chrome >> 8) & 255) * 0.59f + (chrome & 255) * 0.11f) / 255f;
            float t = Math.Max(0f, Math.Min(1f, (brightness - 0.42f) / 0.58f)) * 2f;
            int from = t < 1f ? ramp[0] : ramp[1], to = t < 1f ? ramp[1] : ramp[2];
            float k = t < 1f ? t : t - 1f;
            return Color.FromArgb(255,
                (int)Lerp((from >> 16) & 255, (to >> 16) & 255, k),
                (int)Lerp((from >> 8) & 255, (to >> 8) & 255, k),
                (int)Lerp(from & 255, to & 255, k));
        }

        /// <summary>A reflection: bright on polished metal, muted on the scorched finish.</summary>
        static Color Shine(int alpha, int finish)
        {
            return Rgb(finish == Burnt ? alpha * 2 / 5 : alpha, finish == Golden ? 0xFFF8DC : 0xFFFFFF);
        }

        static void DrawBody(Graphics g, Iso iso, int finish)
        {
            PointF a = iso.P(0, 0, H), b = iso.P(L, 0, H), c = iso.P(L, 0, 0);
            PointF d = iso.P(L, W, 0), e = iso.P(0, W, 0), f = iso.P(0, W, H);
            PointF corner = iso.P(L, W, H);
            float depth = H * 0.866f;

            using (GraphicsPath silhouette = Rounded(new[] { a, b, c, d, e, f }, 9f))
            {
                GraphicsState state = g.Save();
                g.SetClip(silhouette, CombineMode.Intersect);

                using (LinearGradientBrush top = new LinearGradientBrush(a, corner, Metal(0xFBFDFF, finish), Metal(0xC9D2DF, finish)))
                {
                    top.WrapMode = WrapMode.TileFlipXY;
                    g.FillPolygon(top, new[] { a, b, corner, f });
                }

                // Long side: bands run parallel to the top edge, with a dark "horizon" for the chrome.
                using (LinearGradientBrush side = Banded(f, 0.5f, 0.866f, depth, finish,
                    new[] { 0xF4F7FB, 0xC3CCDA, 0x8391A8, 0xD6DEE9, 0x9BA7BB },
                    new[] { 0f, 0.30f, 0.52f, 0.58f, 1f }))
                    g.FillPolygon(side, new[] { corner, d, e, f });

                using (LinearGradientBrush nose = Banded(corner, -0.5f, 0.866f, depth, finish,
                    new[] { 0xD9E0EA, 0xAAB5C6, 0x6C7A92, 0xB1BBCC, 0x808DA4 },
                    new[] { 0f, 0.30f, 0.52f, 0.58f, 1f }))
                    g.FillPolygon(nose, new[] { b, c, d, corner });

                // Glint across the long side.
                using (SolidBrush glint = new SolidBrush(Shine(120, finish)))
                {
                    g.FillPolygon(glint, new[] { iso.P(L - 6, W, H - 7), iso.P(L - 15, W, H - 7), iso.P(L - 21, W, H - 19), iso.P(L - 12, W, H - 19) });
                    g.FillPolygon(glint, new[] { iso.P(L - 18, W, H - 7), iso.P(L - 21, W, H - 7), iso.P(L - 27, W, H - 19), iso.P(L - 24, W, H - 19) });
                }

                // Plastic base.
                using (SolidBrush baseSide = new SolidBrush(Rgb(0x2B3446)))
                using (SolidBrush baseNose = new SolidBrush(Rgb(0x1E2533)))
                {
                    g.FillPolygon(baseSide, new[] { iso.P(L, W, 6), d, e, iso.P(0, W, 6) });
                    g.FillPolygon(baseNose, new[] { iso.P(L, 0, 6), c, d, iso.P(L, W, 6) });
                }
                g.Restore(state);

                // Soft highlights where the faces meet.
                using (Pen bright = new Pen(Shine(215, finish), 1.7f))
                using (Pen soft = new Pen(Shine(130, finish), 1.5f))
                {
                    bright.StartCap = bright.EndCap = LineCap.Round;
                    soft.StartCap = soft.EndCap = LineCap.Round;
                    g.DrawLine(bright, Toward(corner, b, 2f), Toward(b, corner, 5f));
                    g.DrawLine(bright, Toward(corner, f, 2f), Toward(f, corner, 5f));
                    g.DrawLine(soft, Toward(corner, d, 2f), iso.P(L, W, 7));
                }

                // Bread slots.
                using (SolidBrush slot = new SolidBrush(Rgb(0x131926)))
                using (Pen lip = new Pen(Metal(0x8E9AAF, finish), 1.1f))
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float y0 = 6.5f + i * 15f, y1 = y0 + 8f;
                        using (GraphicsPath path = Rounded(new[] { iso.P(9, y0, H), iso.P(L - 9, y0, H), iso.P(L - 9, y1, H), iso.P(9, y1, H) }, 2.4f))
                        {
                            g.FillPath(slot, path);
                            g.DrawPath(lip, path);
                        }
                    }
                }

                // Lever on the nose.
                using (Pen track = new Pen(Rgb(0x1E2533), 3f))
                {
                    track.StartCap = track.EndCap = LineCap.Round;
                    g.DrawLine(track, iso.P(L, W / 2, 13), iso.P(L, W / 2, 34));
                }
                PointF knob = iso.P(L + 4, W / 2, 29);
                using (SolidBrush knobFill = new SolidBrush(Rgb(0x2B3446)))
                using (SolidBrush knobShine = new SolidBrush(Rgb(150, 0xFFFFFF)))
                using (Pen knobEdge = new Pen(Ink, 1.6f))
                {
                    g.FillEllipse(knobFill, knob.X - 6.5f, knob.Y - 4.5f, 13f, 9f);
                    g.DrawEllipse(knobEdge, knob.X - 6.5f, knob.Y - 4.5f, 13f, 9f);
                    g.FillEllipse(knobShine, knob.X - 4.2f, knob.Y - 3.2f, 5f, 2.4f);
                }

                using (Pen outline = new Pen(Ink, Outline))
                {
                    outline.LineJoin = LineJoin.Round;
                    g.DrawPath(outline, silhouette);
                }
            }
        }

        /// <summary>
        /// A wing is a flat fan of feathers built in 3D and projected, so it foreshortens
        /// properly as it sweeps: the near wing shows its top, the far wing its underside.
        /// </summary>
        static void DrawWing(Graphics g, Iso iso, bool far, float angleDegrees, int finish)
        {
            float angle = Rad(angleDegrees);
            float sign = far ? -1f : 1f;
            V3 pivot = new V3(L * 0.40f, far ? 0f : W, H * 0.80f);
            V3 span = new V3(0f, sign * (float)Math.Cos(angle), (float)Math.Sin(angle));
            V3 tail = new V3(-1f, 0f, 0f);
            bool topSide = sign * Math.Cos(angle) - Math.Sin(angle) > 0;

            const int feathers = 6;
            const float arm = 31f;
            List<PointF[]> shapes = new List<PointF[]>();
            for (int i = 0; i < feathers; i++)
            {
                float along = (i + 0.6f) / feathers;
                float sweep = Rad(Lerp(82f, 6f, (float)Math.Pow(along, 0.8)));
                float length = Lerp(25f, 40f, along);
                V3 axis = span * (float)Math.Cos(sweep) + tail * (float)Math.Sin(sweep);
                V3 across = tail * (float)Math.Cos(sweep) + span * (-(float)Math.Sin(sweep));
                V3 root = pivot + span * (arm * along);
                shapes.Add(Ellipse(iso, root + axis * (length * 0.5f - 3f), axis * (length * 0.5f), across * 6.6f));
            }
            shapes.Add(Ellipse(iso, pivot + span * (arm * 0.5f), span * (arm * 0.5f + 6f), tail * 6.6f));

            using (Pen outline = new Pen(Ink, Outline + 0.6f))
            using (SolidBrush fill = new SolidBrush(Rgb(topSide ? WingTop[finish] : WingUnder[finish])))
            using (Pen vane = new Pen(Rgb(topSide ? VaneTop[finish] : VaneUnder[finish]), 0.9f))
            {
                outline.LineJoin = LineJoin.Round;
                foreach (PointF[] shape in shapes) g.DrawPolygon(outline, shape);
                foreach (PointF[] shape in shapes)
                {
                    g.FillPolygon(fill, shape);
                    g.DrawPolygon(vane, shape);
                }
            }
        }

        // ------------------------------------------------------------- retro look

        const int RetroWingPoses = 4;

        // The few colours a sprite is allowed when it is drawn the 1995 way.
        static readonly int[] ToastPalette =
        {
            0x2A1400, 0x5A2E06, 0x8A4A12, 0xA8651E, 0xC88A3C, 0xDDA85A, 0xF0C680, 0xFFE2A8, 0xFFF4D6
        };

        static readonly int[] ChromePalette =
        {
            0x10141C, 0x2A3140, 0x4A5263, 0x6C7587, 0x8E97A8, 0xB0B8C6, 0xD0D6E0, 0xECEFF4, 0xFFFFFF
        };

        static readonly int[,] Bayer =
        {
            { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 }
        };

        /// <summary>
        /// Draws something as a mid-90s sprite: small and hard-edged, reduced to a handful
        /// of colours with ordered dithering, then blown up into whole-number square pixels.
        /// </summary>
        static void DrawRetro(Graphics g, int x, int y, int cellW, int cellH, float unit, int[] palette, Action<Graphics> draw)
        {
            const float spriteUnit = 0.42f;   // about a 74-pixel-wide cell, as on a 640x480 desktop
            int block = Math.Max(1, (int)Math.Round(unit / spriteUnit));
            int width = (cellW + block - 1) / block, height = (cellH + block - 1) / block;

            using (Bitmap sprite = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                using (Graphics small = Graphics.FromImage(sprite))
                {
                    small.SmoothingMode = SmoothingMode.None;
                    small.PixelOffsetMode = PixelOffsetMode.Half;
                    small.ScaleTransform(unit / block, unit / block);
                    draw(small);
                }
                Posterise(sprite, palette);

                g.SmoothingMode = SmoothingMode.None;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(sprite, new Rectangle(x, y, width * block, height * block), 0, 0, width, height, GraphicsUnit.Pixel);
            }
        }

        /// <summary>Snaps every pixel to fully on or off and to the nearest palette colour, dithering between them.</summary>
        static void Posterise(Bitmap bitmap, int[] palette)
        {
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            byte[] px = new byte[data.Stride * data.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, px, 0, px.Length);
            for (int y = 0; y < data.Height; y++)
            {
                for (int x = 0; x < data.Width; x++)
                {
                    int i = y * data.Stride + x * 4;
                    if (px[i + 3] < 128)
                    {
                        px[i] = px[i + 1] = px[i + 2] = px[i + 3] = 0;
                        continue;
                    }
                    int nudge = (Bayer[y & 3, x & 3] - 8) * 3;
                    int b = px[i] + nudge, gr = px[i + 1] + nudge, r = px[i + 2] + nudge;
                    int best = 0, bestError = int.MaxValue;
                    foreach (int colour in palette)
                    {
                        int dr = r - ((colour >> 16) & 255), dg = gr - ((colour >> 8) & 255), db = b - (colour & 255);
                        int error = dr * dr * 3 + dg * dg * 4 + db * db * 2;
                        if (error < bestError) { bestError = error; best = colour; }
                    }
                    px[i] = (byte)(best & 255);
                    px[i + 1] = (byte)((best >> 8) & 255);
                    px[i + 2] = (byte)((best >> 16) & 255);
                    px[i + 3] = 255;
                }
            }
            System.Runtime.InteropServices.Marshal.Copy(px, 0, data.Scan0, px.Length);
            bitmap.UnlockBits(data);
        }

        // ------------------------------------------------------------------ toast

        static readonly int[] Crumb = { 0xF3DDA6, 0xDDA650, 0xA2672A, 0x5A4335, 0xFFE2A8 };
        static readonly int[] CrustTop = { 0xC48A45, 0xB57534, 0x8A5222, 0x402D24, 0xC88A3C };
        static readonly int[] CrustSide = { 0x9A6630, 0x8A5526, 0x673A17, 0x261A15, 0x8A4A12 };

        /// <param name="kind">A style: Light to Burnt, or Retro (which <see cref="DrawRetro"/> then pixelates).</param>
        public static void DrawToast(Graphics g, int kind)
        {
            bool retro = kind == Retro;
            // Drawn a third larger than its plan so a slice holds its own next to a toaster.
            g.TranslateTransform(CellW / 2f, CellH / 2f);
            g.ScaleTransform(1.35f, 1.35f);
            g.TranslateTransform(-CellW / 2f, -CellH / 2f);
            Iso iso = new Iso(91f, 64f);
            const float thickness = 7f;
            PointF[] plan = SlicePlan();

            // A retro sprite gets an outline about one of its own pixels wide.
            float edge = retro ? 2.2f / g.Transform.Elements[0] : Outline;
            using (Pen outline = new Pen(Rgb(retro ? 0x2A1400 : 0x1B120C), edge))
            {
                outline.LineJoin = LineJoin.Round;
                g.DrawPolygon(outline, Project(iso, plan, 0f));
                g.DrawPolygon(outline, Project(iso, plan, thickness));
            }
            for (float z = 0f; z < thickness; z += 0.5f)
            {
                using (SolidBrush side = new SolidBrush(Shade(Rgb(CrustSide[kind]), Lerp(0.72f, 1f, z / thickness))))
                    g.FillPolygon(side, Project(iso, plan, z));
            }
            using (SolidBrush crust = new SolidBrush(Rgb(CrustTop[kind])))
                g.FillPolygon(crust, Project(iso, plan, thickness));

            PointF[] inner = new PointF[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                inner[i] = new PointF(22.5f + (plan[i].X - 22.5f) * 0.80f, 20f + (plan[i].Y - 20f) * 0.80f);
            PointF[] face = Project(iso, inner, thickness);
            using (SolidBrush crumb = new SolidBrush(Rgb(Crumb[kind])))
                g.FillPolygon(crumb, face);
            if (retro)
            {
                // A browned middle; the dithering turns this fade into a checkered blush.
                using (PathGradientBrush browned = new PathGradientBrush(face))
                {
                    browned.CenterColor = Rgb(0xC98F45);
                    browned.SurroundColors = new[] { Rgb(Crumb[kind]) };
                    browned.FocusScales = new PointF(0.25f, 0.25f);
                    g.FillPolygon(browned, face);
                }
                return;
            }

            // Air pockets and scorch flecks, placed the same way every time.
            Random random = new Random(1234 + kind * 77);
            using (GraphicsPath bounds = new GraphicsPath())
            using (SolidBrush dark = new SolidBrush(Rgb(kind == 3 ? 150 : 70, kind == 3 ? 0x120C09 : 0x6B3F14)))
            using (SolidBrush pale = new SolidBrush(Rgb(kind == 3 ? 40 : 90, 0xFFF3D0)))
            {
                bounds.AddPolygon(inner);
                int placed = 0;
                for (int attempt = 0; attempt < 400 && placed < 22; attempt++)
                {
                    float x = 4f + (float)random.NextDouble() * 38f;
                    float y = 4f + (float)random.NextDouble() * 32f;
                    float size = 0.9f + (float)random.NextDouble() * 1.3f;
                    if (!bounds.IsVisible(x, y) || !bounds.IsVisible(x + 2.5f, y) || !bounds.IsVisible(x - 2.5f, y) ||
                        !bounds.IsVisible(x, y + 2.5f) || !bounds.IsVisible(x, y - 2.5f)) continue;
                    PointF p = iso.P(x, y, thickness);
                    g.FillEllipse(placed % 3 == 0 ? pale : dark, p.X - size, p.Y - size * 0.6f, size * 2f, size * 1.2f);
                    placed++;
                }
            }
        }

        /// <summary>Outline of a slice seen from above: square tail, domed top toward +X.</summary>
        static PointF[] SlicePlan()
        {
            List<PointF> points = new List<PointF>();
            AddArc(points, 6f, 30f, 6f, 6f, 90f, 180f);      // tail corner
            AddArc(points, 6f, 10f, 6f, 6f, 180f, 270f);     // tail corner
            points.Add(new PointF(26f, 4f));
            AddArc(points, 33f, 20f, 13f, 20f, 250f, 470f);  // domed top
            points.Add(new PointF(26f, 36f));
            return points.ToArray();
        }

        static void AddArc(List<PointF> points, float cx, float cy, float rx, float ry, float from, float to)
        {
            const int steps = 14;
            for (int i = 0; i <= steps; i++)
            {
                float t = Rad(Lerp(from, to, i / (float)steps));
                points.Add(new PointF(cx + rx * (float)Math.Cos(t), cy + ry * (float)Math.Sin(t)));
            }
        }

        static PointF[] Project(Iso iso, PointF[] plan, float z)
        {
            PointF[] result = new PointF[plan.Length];
            for (int i = 0; i < plan.Length; i++) result[i] = iso.P(plan[i].X, plan[i].Y, z);
            return result;
        }

        // ---------------------------------------------------------------- helpers

        static PointF[] Ellipse(Iso iso, V3 centre, V3 major, V3 minor)
        {
            const int steps = 28;
            PointF[] result = new PointF[steps];
            for (int i = 0; i < steps; i++)
            {
                double t = i * 2 * Math.PI / steps;
                result[i] = iso.P(centre + major * (float)Math.Cos(t) + minor * (float)Math.Sin(t));
            }
            return result;
        }

        static PointF Toward(PointF from, PointF to, float distance)
        {
            float dx = to.X - from.X, dy = to.Y - from.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.001f) return from;
            float k = Math.Min(distance / length, 0.5f);
            return new PointF(from.X + dx * k, from.Y + dy * k);
        }

        static PointF Mix(PointF a, PointF b, float t) { return new PointF(Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t)); }

        static GraphicsPath Rounded(PointF[] points, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            int n = points.Length;
            for (int i = 0; i < n; i++)
            {
                PointF vertex = points[i];
                PointF enter = Toward(vertex, points[(i + n - 1) % n], radius);
                PointF leave = Toward(vertex, points[(i + 1) % n], radius);
                path.AddBezier(enter, Mix(enter, vertex, 0.55f), Mix(leave, vertex, 0.55f), leave);
            }
            path.CloseFigure();
            return path;
        }

        /// <summary>A multi-stop gradient running <paramref name="distance"/> units along (dx, dy).</summary>
        static LinearGradientBrush Banded(PointF start, float dx, float dy, float distance, int finish, int[] colours, float[] stops)
        {
            PointF end = new PointF(start.X + dx * distance, start.Y + dy * distance);
            LinearGradientBrush brush = new LinearGradientBrush(start, end, Color.Black, Color.White);
            ColorBlend blend = new ColorBlend(colours.Length);
            for (int i = 0; i < colours.Length; i++) blend.Colors[i] = Metal(colours[i], finish);
            blend.Positions = stops;
            brush.InterpolationColors = blend;
            brush.WrapMode = WrapMode.TileFlipXY;
            return brush;
        }

        static Color Shade(Color colour, float k)
        {
            return Color.FromArgb(colour.A, (int)(colour.R * k), (int)(colour.G * k), (int)(colour.B * k));
        }
    }
}
