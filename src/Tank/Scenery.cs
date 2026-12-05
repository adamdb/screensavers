using System;
using System.Collections.Generic;

namespace Savers
{
    /// <summary>One piece of scenery: vertices in the static layout and how to shade it.</summary>
    internal sealed class ScenePart
    {
        public float[] Vertices;
        public uint[] Indices;
        public int Material;          // chooses the shading in the tank's scenery shader
        public float Glow = 0;        // fluorescence under the blue light
        public Vec3 SwayOrigin;
        public float Sway;
    }

    internal struct Obstacle
    {
        public Vec3 Centre;
        public float Radius;
        public Obstacle(Vec3 centre, float radius) { Centre = centre; Radius = radius; }
    }

    /// <summary>
    /// The fixed contents of a tank, built once on the CPU: the floor, rock or wood, plants
    /// or corals. Static vertices: position, normal, colour (linear rgb, ambient occlusion),
    /// local position. The helpers build tubes, caps and lumpy spheres in that layout.
    /// </summary>
    internal abstract class Scenery
    {
        public static readonly int[] Layout = { 3, 3, 4, 3 };

        public readonly List<ScenePart> Parts = new List<ScenePart>();
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();

        protected readonly Noise noise;
        protected readonly Random random;

        protected Scenery(int seed)
        {
            noise = new Noise(seed);
            random = new Random(seed);
        }

        /// <summary>Height of the tank floor.</summary>
        public abstract float FloorHeight(float x, float z);

        /// <summary>The floor as a grid, coloured by <paramref name="srgb"/>.</summary>
        protected ScenePart Floor(Func<float, float, float[]> srgb)
        {
            const int nx = 200, nz = 130;
            const float x0 = -7, x1 = 7, z0 = -6, z1 = 2.6f;
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            for (int j = 0; j <= nz; j++)
            {
                for (int i = 0; i <= nx; i++)
                {
                    float x = x0 + (x1 - x0) * i / nx;
                    float z = z0 + (z1 - z0) * Ease(j / (float)nz);
                    float y = FloorHeight(x, z);
                    const float e = 0.01f;
                    Vec3 n = new Vec3(FloorHeight(x - e, z) - FloorHeight(x + e, z), 2 * e, FloorHeight(x, z - e) - FloorHeight(x, z + e)).Normalized;
                    Push(v, new Vec3(x, y, z), n, Lin(srgb(x, z)), 1, new Vec3(x, y, z));
                }
            }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    uint a = (uint)(j * (nx + 1) + i), b = a + 1, c = a + (uint)(nx + 1), d = c + 1;
                    idx.Add(a); idx.Add(c); idx.Add(b);
                    idx.Add(b); idx.Add(c); idx.Add(d);
                }
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = idx.ToArray();
            part.Material = 0;
            return part;
        }


        /// <summary>Rows bunch up toward the back, where the floor is seen edge-on.</summary>
        static float Ease(float t) { return (float)Math.Pow(t, 0.7); }

        protected static void Tube(Vec3 a, Vec3 b, float ra, float rb, float[] ca, float[] cb, List<float> v, List<uint> idx)
        {
            const int around = 7;
            Vec3 axis = (b - a).Normalized;
            Vec3 helper = Math.Abs(axis.Y) < 0.9f ? new Vec3(0, 1, 0) : new Vec3(1, 0, 0);
            Vec3 u = Vec3.Cross(axis, helper).Normalized, w = Vec3.Cross(axis, u);
            uint first = (uint)(v.Count / 13);
            for (int end = 0; end < 2; end++)
            {
                Vec3 c = end == 0 ? a : b;
                float rad = end == 0 ? ra : rb;
                float[] col = end == 0 ? ca : cb;
                for (int i = 0; i <= around; i++)
                {
                    double t = 2 * Math.PI * i / around;
                    Vec3 n = u * (float)Math.Cos(t) + w * (float)Math.Sin(t);
                    Push(v, c + n * rad, n, Lin(col), end == 0 ? 0.8f : 1f, c + n * rad);
                }
            }
            for (int i = 0; i < around; i++)
            {
                uint p = first + (uint)i, q = p + 1, s = p + (uint)(around + 1), t = s + 1;
                idx.Add(p); idx.Add(q); idx.Add(s);   // outward-facing
                idx.Add(q); idx.Add(t); idx.Add(s);
            }
        }

        protected static void Cap(Vec3 at, Vec3 dir, float radius, float[] colour, List<float> v, List<uint> idx)
        {
            uint first = (uint)(v.Count / 13);
            Vec3 tip = at + dir * radius * 1.2f;
            Push(v, tip, dir, Lin(colour), 1, tip);
            Vec3 helper = Math.Abs(dir.Y) < 0.9f ? new Vec3(0, 1, 0) : new Vec3(1, 0, 0);
            Vec3 u = Vec3.Cross(dir, helper).Normalized, w = Vec3.Cross(dir, u);
            const int around = 7;
            for (int i = 0; i <= around; i++)
            {
                double t = 2 * Math.PI * i / around;
                Vec3 n = u * (float)Math.Cos(t) + w * (float)Math.Sin(t);
                Push(v, at + n * radius, (n + dir).Normalized, Lin(colour), 1, at + n * radius);
            }
            for (int i = 0; i < around; i++)
            {
                idx.Add(first); idx.Add(first + 1 + (uint)i); idx.Add(first + 2 + (uint)i);
            }
        }

        protected static Vec3 Jitter(Random r, float amount)
        {
            return new Vec3((float)(r.NextDouble() - 0.5), (float)(r.NextDouble() - 0.5), (float)(r.NextDouble() - 0.5)) * amount;
        }

        protected static void Push(List<float> v, Vec3 p, Vec3 n, float[] linear, float ao, Vec3 local)
        {
            v.Add(p.X); v.Add(p.Y); v.Add(p.Z);
            v.Add(n.X); v.Add(n.Y); v.Add(n.Z);
            v.Add(linear[0]); v.Add(linear[1]); v.Add(linear[2]); v.Add(ao);
            v.Add(local.X); v.Add(local.Y); v.Add(local.Z);
        }

        protected static float[] Lin(float[] srgb)
        {
            return new[] { Paint3.Linear(Clamp(srgb[0], 0, 1)), Paint3.Linear(Clamp(srgb[1], 0, 1)), Paint3.Linear(Clamp(srgb[2], 0, 1)) };
        }

        protected static Vec3[] Normals(Vec3[] pos, List<uint> tris)
        {
            Vec3[] n = new Vec3[pos.Length];
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vec3 a = pos[tris[i]], b = pos[tris[i + 1]], c = pos[tris[i + 2]];
                Vec3 f = Vec3.Cross(b - a, c - a);
                n[tris[i]] += f; n[tris[i + 1]] += f; n[tris[i + 2]] += f;
            }
            for (int i = 0; i < n.Length; i++) n[i] = n[i].Normalized;
            return n;
        }

        /// <summary>A subdivided icosahedron: unit directions, outward-facing triangles.</summary>
        protected static void Icosphere(int levels, out List<Vec3> dirs, out List<uint> tris)
        {
            float t = (1 + (float)Math.Sqrt(5)) / 2;
            dirs = new List<Vec3>
            {
                new Vec3(-1, t, 0), new Vec3(1, t, 0), new Vec3(-1, -t, 0), new Vec3(1, -t, 0),
                new Vec3(0, -1, t), new Vec3(0, 1, t), new Vec3(0, -1, -t), new Vec3(0, 1, -t),
                new Vec3(t, 0, -1), new Vec3(t, 0, 1), new Vec3(-t, 0, -1), new Vec3(-t, 0, 1)
            };
            for (int i = 0; i < dirs.Count; i++) dirs[i] = dirs[i].Normalized;
            uint[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            tris = new List<uint>(faces);
            for (int level = 0; level < levels; level++)
            {
                Dictionary<long, uint> middle = new Dictionary<long, uint>();
                List<uint> next = new List<uint>();
                for (int i = 0; i < tris.Count; i += 3)
                {
                    uint a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    uint ab = Mid(a, b, dirs, middle), bc = Mid(b, c, dirs, middle), ca = Mid(c, a, dirs, middle);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }
            // Wind every triangle outward.
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vec3 a = dirs[(int)tris[i]], b = dirs[(int)tris[i + 1]], c = dirs[(int)tris[i + 2]];
                if (Vec3.Dot(Vec3.Cross(b - a, c - a), a) < 0)
                {
                    uint swap = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = swap;
                }
            }
        }

        protected static uint Mid(uint a, uint b, List<Vec3> dirs, Dictionary<long, uint> cache)
        {
            long key = a < b ? ((long)a << 32) | b : ((long)b << 32) | a;
            uint index;
            if (cache.TryGetValue(key, out index)) return index;
            dirs.Add(((dirs[(int)a] + dirs[(int)b]) * 0.5f).Normalized);
            index = (uint)(dirs.Count - 1);
            cache[key] = index;
            return index;
        }

        protected static float Smooth(float e0, float e1, float x) { return Paint3.Smooth(e0, e1, x); }
        protected static float Clamp(float x, float lo, float hi) { return Math.Max(lo, Math.Min(hi, x)); }
    }
}
