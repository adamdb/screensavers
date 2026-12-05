using System;
using System.Collections.Generic;

namespace Savers
{
    internal enum FinType { Dorsal, Anal, Caudal, Pectoral, Pelvic }

    internal sealed class FinSpec
    {
        public FinType Type;
        public float Start, End;      // along the body, 0 = snout, 1 = tail base
        public float[] Heights;       // fin height along its base, as a fraction of body length
        public float Sweep;           // how far the fin leans back
        public int Rays;

        public FinSpec(FinType type, float start, float end, float sweep, int rays, params float[] heights)
        {
            Type = type; Start = start; End = end; Sweep = sweep; Rays = rays; Heights = heights;
        }
    }

    /// <summary>
    /// One species. Shapes are in body lengths: the body runs from the snout at x = +0.5
    /// to the tail base at x = -0.5, the tail fin beyond that. Colours are sRGB.
    /// </summary>
    internal sealed class Kind
    {
        public string Name;
        public float Length;                          // nose to tail tip, world units
        public float[] S, H, W, C;                    // body profile: position, half height, half width, centre
        public float WidthPower = 0.75f;              // under 1 gives flatter flanks
        public float TailLength, TailHeight;
        public int TailShape;                         // 0 rounded, 1 straight, 2 crescent, 3 forked
        public FinSpec[] Fins;
        public float EyeS, EyeY, EyeR;
        public float[] Iris, EyeRim;
        public float Iridescence, ScaleCount = 26;
        public float Cruise, Beat, Amplitude, Waves = 0.9f, TurnRate;
        // Habits: fish that hover stop at each goal for a while before picking the next.
        public bool Hovers;
        public float HoverMax = 4;
        public float GoalMin = 4, GoalMax = 12;      // seconds before giving up on a goal
        public float Clearance = -1;                 // kept above the floor; -1 for the usual
        public float Ceiling = -1;                   // highest it swims; -1 for the tank's
        public float MaxPitch = 0.45f;               // how steeply it climbs or dives
        public Func<float, float, Noise, float[]> Skin; // (s, v) -> rgba, v = 0 belly .. 1 back; a = gloss
        public Func<FinType, float, float, float, float[]> FinColour; // (fin, s, t, r) -> rgba

        public float Scale { get { return Length / (1 + TailLength); } }

        const float Nose = 0.05f;

        /// <summary>The first few percent of the body close in as a rounded cap.</summary>
        static float Cap(float s) { float t = 1 - s / Nose; return s >= Nose ? 1 : (float)Math.Sqrt(Math.Max(0, 1 - t * t)); }

        public float HalfHeight(float s) { return Curve.At(S, H, Math.Max(s, Nose)) * Cap(s); }
        public float HalfWidth(float s) { return Curve.At(S, W, Math.Max(s, Nose)) * Cap(s); }
        public float Centre(float s) { return Curve.At(S, C, s); }


        // ------------------------------------------------------------------ meshes
        // Every fish part uses the same vertex layout: position, normal, A, B.
        //  body: A = (s, v, 0, 0)            fins: A = colour (linear rgba), B = (r, t, rays, flap)
        //  eyes: A = position on a unit sphere whose pole looks outward

        public static readonly int[] Layout = { 3, 3, 4, 4 };

        public float[] BodyVertices(out uint[] indices)
        {
            const int rings = 56, around = 32;
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            for (int i = 0; i <= rings; i++)
            {
                float u = i / (float)rings;
                float s = 0.003f + 0.997f * (0.5f - 0.5f * (float)Math.Cos(Math.PI * u));
                for (int j = 0; j <= around; j++)
                {
                    float phi = (float)(2 * Math.PI * j / around);
                    Vec3 p = Surface(s, phi);
                    Vec3 ds = Surface(s + 0.002f, phi) - Surface(Math.Max(0.0005f, s - 0.002f), phi);
                    Vec3 dphi = Surface(s, phi + 0.01f) - Surface(s, phi - 0.01f);
                    Vec3 n = Vec3.Cross(dphi, ds).Normalized;
                    if (Vec3.Dot(n, new Vec3(0, p.Y - Centre(s), p.Z)) < 0 && s > 0.02f) n = -n;
                    if (s <= 0.004f) n = new Vec3(1, 0, 0);
                    float vv = 0.5f + 0.5f * Sine(phi, 1f);
                    Add(v, p, n, s, vv, 0, 0, 0, 0, 0, 0);
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < around; j++)
                {
                    uint a = (uint)(i * (around + 1) + j), b = a + 1, c = a + (uint)(around + 1), d = c + 1;
                    idx.Add(a); idx.Add(c); idx.Add(b);
                    idx.Add(b); idx.Add(c); idx.Add(d);
                }
            indices = idx.ToArray();
            return v.ToArray();
        }

        static float Sine(float phi, float power)
        {
            float s = (float)Math.Sin(phi);
            return Math.Sign(s) * (float)Math.Pow(Math.Abs(s), power);
        }

        /// <summary>A point on the body skin. phi = 0 is the right flank, pi/2 the back.</summary>
        public Vec3 Surface(float s, float phi)
        {
            float h = HalfHeight(s), w = HalfWidth(s), c = Centre(s);
            float cos = (float)Math.Cos(phi);
            float z = Math.Sign(cos) * (float)Math.Pow(Math.Abs(cos), WidthPower) * w;
            return new Vec3(0.5f - s, c + Sine(phi, 1f) * h, z);
        }

        public float[] FinVertices(out uint[] indices)
        {
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            foreach (FinSpec fin in Fins)
            {
                if (fin.Type == FinType.Pectoral || fin.Type == FinType.Pelvic)
                {
                    PairedFin(fin, 1, v, idx);
                    PairedFin(fin, -1, v, idx);
                }
                else
                {
                    MedianFin(fin, v, idx);
                }
            }
            Caudal(v, idx);
            indices = idx.ToArray();
            return v.ToArray();
        }

        const int FinAlong = 28, FinOut = 8;

        void MedianFin(FinSpec fin, List<float> v, List<uint> idx)
        {
            uint first = (uint)(v.Count / 14);
            float sign = fin.Type == FinType.Dorsal ? 1 : -1;
            for (int i = 0; i <= FinAlong; i++)
            {
                float t = i / (float)FinAlong;
                float s = fin.Start + (fin.End - fin.Start) * t;
                float height = Curve.Even(fin.Heights, t);
                Vec3 basePoint = new Vec3(0.5f - s, Centre(s) + sign * HalfHeight(s) * 0.96f, 0);
                for (int j = 0; j <= FinOut; j++)
                {
                    float r = j / (float)FinOut;
                    float lean = fin.Sweep * r * height + 0.25f * r * r * height * t;
                    Vec3 p = basePoint + new Vec3(-lean, sign * r * height, 0);
                    Add(v, p, new Vec3(0, 0, 1), FinColour(fin.Type, s, t, r), r, t, fin.Rays, 0);
                }
            }
            Grid(first, FinAlong, FinOut, idx);
        }

        void PairedFin(FinSpec fin, float side, List<float> v, List<uint> idx)
        {
            uint first = (uint)(v.Count / 14);
            float s = fin.Start, length = fin.Heights[0];
            bool pectoral = fin.Type == FinType.Pectoral;
            float h = HalfHeight(s), w = HalfWidth(s), c = Centre(s);
            Vec3 root = pectoral ? new Vec3(0.5f - s, c - 0.15f * h, side * w * 0.92f)
                                 : new Vec3(0.5f - s, c - h * 0.88f, side * w * 0.35f);
            Vec3 dir = pectoral ? new Vec3(-0.92f, -0.12f, side * 0.38f).Normalized
                                : new Vec3(-0.7f, -0.68f, side * 0.2f).Normalized;
            Vec3 across = pectoral ? new Vec3(0.15f, 1, 0).Normalized : new Vec3(1, -0.2f, 0).Normalized;
            Vec3 normal = Vec3.Cross(dir, across).Normalized;
            float baseLength = pectoral ? 0.06f : 0.035f;
            for (int i = 0; i <= FinAlong / 2; i++)
            {
                float t = i / (float)(FinAlong / 2);
                float shape = pectoral ? (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow(2 * t - 1.1, 2))) * 0.7f + 0.3f
                                       : 1 - 0.6f * t;
                for (int j = 0; j <= FinOut; j++)
                {
                    float r = j / (float)FinOut;
                    Vec3 p = root + across * ((t - 0.5f) * (baseLength + r * length * 0.5f)) + dir * (r * length * shape);
                    Add(v, p, normal, FinColour(fin.Type, s, t, r), r, t, fin.Rays, pectoral ? 1 : 0.4f);
                }
            }
            Grid(first, FinAlong / 2, FinOut, idx);
        }

        void Caudal(List<float> v, List<uint> idx)
        {
            uint first = (uint)(v.Count / 14);
            float h = HalfHeight(1), c = Centre(1);
            for (int i = 0; i <= FinAlong; i++)
            {
                float t = i / (float)FinAlong;
                float y = 2 * t - 1;
                float depth;
                switch (TailShape)
                {
                    case 0: depth = 0.55f + 0.45f * (float)Math.Sqrt(Math.Max(0, 1 - y * y)); break;          // rounded
                    case 1: depth = 0.92f + 0.08f * Math.Abs(y); break;                                       // straight
                    case 2: depth = 0.6f + 0.4f * (float)Math.Pow(Math.Abs(y), 1.6); break;                   // crescent
                    default: depth = 0.42f + 0.58f * (float)Math.Pow(Math.Abs(y), 1.3); break;                // forked
                }
                Vec3 root = new Vec3(-0.49f, c + y * h * 0.95f, 0);
                Vec3 tip = new Vec3(-0.5f - TailLength * depth, c + y * TailHeight, 0);
                for (int j = 0; j <= FinOut; j++)
                {
                    float r = j / (float)FinOut;
                    float bulge = (float)Math.Sin(Math.PI * r) * 0.04f * y * TailHeight;
                    Vec3 p = Vec3.Lerp(root, tip, r) + new Vec3(0, bulge, 0);
                    Add(v, p, new Vec3(0, 0, 1), FinColour(FinType.Caudal, 1, t, r), r, t, 18, 0);
                }
            }
            Grid(first, FinAlong, FinOut, idx);
        }

        public float[] EyeVertices(out uint[] indices)
        {
            const int around = 20, down = 14;
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            float h = HalfHeight(EyeS), w = HalfWidth(EyeS), c = Centre(EyeS);
            for (int side = -1; side <= 1; side += 2)
            {
                uint first = (uint)(v.Count / 14);
                Vec3 centre = new Vec3(0.5f - EyeS, c + EyeY * h, side * w * 0.68f);
                for (int i = 0; i <= down; i++)
                {
                    float theta = (float)(Math.PI * i / down);           // 0 at the outward pole
                    for (int j = 0; j <= around; j++)
                    {
                        float phi = (float)(2 * Math.PI * j / around);
                        Vec3 local = new Vec3((float)(Math.Sin(theta) * Math.Cos(phi)), (float)(Math.Sin(theta) * Math.Sin(phi)), (float)Math.Cos(theta));
                        Vec3 world = new Vec3(local.X, local.Y, local.Z * side);
                        Vec3 p = centre + world * EyeR;
                        Add(v, p, world, local.X, local.Y, local.Z, 0, 0, 0, 0, 0);
                    }
                }
                for (int i = 0; i < down; i++)
                    for (int j = 0; j < around; j++)
                    {
                        uint a = first + (uint)(i * (around + 1) + j), b = a + 1, cc = a + (uint)(around + 1), d = cc + 1;
                        idx.Add(a); idx.Add(cc); idx.Add(b);
                        idx.Add(b); idx.Add(cc); idx.Add(d);
                    }
            }
            indices = idx.ToArray();
            return v.ToArray();
        }

        static void Grid(uint first, int along, int across, List<uint> idx)
        {
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across; j++)
                {
                    uint a = first + (uint)(i * (across + 1) + j), b = a + 1, c = a + (uint)(across + 1), d = c + 1;
                    idx.Add(a); idx.Add(c); idx.Add(b);
                    idx.Add(b); idx.Add(c); idx.Add(d);
                }
        }

        static void Add(List<float> v, Vec3 p, Vec3 n, float a0, float a1, float a2, float a3, float b0, float b1, float b2, float b3)
        {
            v.Add(p.X); v.Add(p.Y); v.Add(p.Z);
            v.Add(n.X); v.Add(n.Y); v.Add(n.Z);
            v.Add(a0); v.Add(a1); v.Add(a2); v.Add(a3);
            v.Add(b0); v.Add(b1); v.Add(b2); v.Add(b3);
        }

        static void Add(List<float> v, Vec3 p, Vec3 n, float[] srgba, float r, float t, float rays, float flap)
        {
            Add(v, p, n, Paint3.Linear(srgba[0]), Paint3.Linear(srgba[1]), Paint3.Linear(srgba[2]), srgba[3], r, t, rays, flap);
        }

        /// <summary>The skin as an RGBA image (sRGB colour, gloss in alpha), s across, v up.</summary>
        public byte[] SkinPixels(int width, int height, int seed)
        {
            Noise noise = new Noise(seed);
            byte[] pixels = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float s = (x + 0.5f) / width;
                    float[] c = Skin(s, v, noise);
                    int o = (y * width + x) * 4;
                    for (int k = 0; k < 4; k++) pixels[o + k] = (byte)Math.Max(0, Math.Min(255, (int)(c[k] * 255 + 0.5f)));
                }
            }
            return pixels;
        }
    }

    /// <summary>Colour helpers for the painters, on float[] rgb or rgba in 0..1.</summary>
    internal static class Paint3
    {
        /// <summary>Distance from (cx, cy) in units of an ellipse's radii: 1 on its edge.</summary>
        public static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float[] Rgb(float r, float g, float b) { return new[] { r, g, b }; }
        public static float[] Rgba(float[] c, float a) { return new[] { c[0], c[1], c[2], a }; }

        public static float[] Mix(float[] a, float[] b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return new[] { a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t };
        }

        public static float[] Shade(float[] c, float k)
        {
            return new[] { Math.Min(1, c[0] * k), Math.Min(1, c[1] * k), Math.Min(1, c[2] * k) };
        }

        /// <summary>Smoothstep from e0 to e1; e1 may be below e0 to fall instead of rise.</summary>
        public static float Smooth(float e0, float e1, float x)
        {
            float t = (x - e0) / (e1 - e0);
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        public static float Linear(float c)
        {
            return c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4f);
        }
    }

    /// <summary>Smooth curves through knots.</summary>
    internal static class Curve
    {
        /// <summary>Catmull-Rom through (xs, ys), xs increasing; clamped at the ends.</summary>
        public static float At(float[] xs, float[] ys, float x)
        {
            int n = xs.Length;
            if (x <= xs[0]) return ys[0];
            if (x >= xs[n - 1]) return ys[n - 1];
            int i = 0;
            while (i < n - 2 && x > xs[i + 1]) i++;
            float x0 = xs[i], x1 = xs[i + 1];
            float t = (x - x0) / (x1 - x0);
            float m0 = i > 0 ? (ys[i + 1] - ys[i - 1]) / (xs[i + 1] - xs[i - 1]) * (x1 - x0) : ys[i + 1] - ys[i];
            float m1 = i < n - 2 ? (ys[i + 2] - ys[i]) / (xs[i + 2] - xs[i]) * (x1 - x0) : ys[i + 1] - ys[i];
            float t2 = t * t, t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * ys[i] + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * ys[i + 1] + (t3 - t2) * m1;
        }

        /// <summary>The same, for values spaced evenly over 0..1.</summary>
        public static float Even(float[] ys, float t)
        {
            if (ys.Length == 1) return ys[0];
            float[] xs = new float[ys.Length];
            for (int i = 0; i < xs.Length; i++) xs[i] = i / (float)(xs.Length - 1);
            return At(xs, ys, t);
        }
    }
}
