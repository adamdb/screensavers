using System;
using System.Collections.Generic;

namespace Savers
{
    /// <summary>
    /// A Rio Negro tank: fine sand scattered with fallen leaves, waterlogged branches and
    /// roots, Amazon sword plants at the back, a carpet of pygmy chain sword in front and
    /// floating Salvinia at the surface trailing its roots. All of it South American.
    /// Materials (see RiverShaders): 0 sand, 1 wood, 2 leaf, 3 fallen leaf, 4 floating leaf, 5 root.
    /// </summary>
    internal sealed class River : Scenery
    {
        public const float Surface = 1.25f;

        /// <summary>Points along the wood, for fish that like to stay close to it.</summary>
        public readonly List<Vec3> Wood = new List<Vec3>();

        public River(int seed) : base(seed)
        {
            Parts.Add(Floor(SandColour));
            Driftwood();
            // A row of big swords along the back, smaller ones in front of them.
            Sword(-2.0f, -1.95f, 1.8f, 24, 51);
            Sword(-1.25f, -2.1f, 2.0f, 26, 52);
            Sword(-0.45f, -2.05f, 1.7f, 24, 53);
            Sword(0.35f, -2.15f, 2.1f, 26, 54);
            Sword(1.15f, -2.0f, 1.85f, 24, 55);
            Sword(1.95f, -1.9f, 1.7f, 22, 56);
            Sword(-0.95f, -1.55f, 1.25f, 20, 57);
            Sword(0.9f, -1.55f, 1.35f, 22, 58);
            Sword(-1.8f, -0.95f, 0.95f, 16, 59);
            Sword(1.7f, -0.75f, 0.9f, 16, 60);
            Carpet();
            Litter();
            Floaters();
        }

        // ------------------------------------------------------------------ sand

        public override float FloorHeight(float x, float z)
        {
            float rise = Smooth(-0.6f, -2.6f, z) * 0.34f + Smooth(1.6f, 3.5f, Math.Abs(x)) * 0.1f;
            return 0.025f * noise.Fractal(x * 0.9f, z * 0.9f, 2.5f, 3) + 0.008f * noise.At(x * 3.3f, z * 3.3f, 7.7f) + rise;
        }

        float[] SandColour(float x, float z)
        {
            float tint = 0.05f * noise.At(x * 1.9f, z * 1.9f, 4.4f);
            return new[] { 0.58f + tint, 0.52f + tint, 0.43f + tint * 0.8f };
        }

        // ------------------------------------------------------------------ wood

        void Driftwood()
        {
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            // A tangle of roots on the left, reaching up and over toward the middle.
            Limb(new[] { P(-1.6f, -0.02f, -1.28f), P(-1.22f, 0.25f, -1.32f), P(-0.78f, 0.6f, -1.22f), P(-0.38f, 0.94f, -1.1f), P(-0.12f, 1.14f, -1.0f) }, 0.075f, 0.022f, 1, v, idx);
            Limb(new[] { P(-1.22f, 0.25f, -1.32f), P(-1.12f, 0.72f, -1.46f), P(-0.98f, 1.1f, -1.56f) }, 0.042f, 0.014f, 2, v, idx);
            Limb(new[] { P(-0.78f, 0.6f, -1.22f), P(-0.56f, 0.74f, -0.88f), P(-0.3f, 0.8f, -0.66f), P(-0.16f, 0.88f, -0.6f) }, 0.032f, 0.011f, 3, v, idx);
            Limb(new[] { P(-1.42f, 0.06f, -1.24f), P(-1.62f, 0.38f, -1.06f), P(-1.86f, 0.72f, -1.2f), P(-1.95f, 0.98f, -1.3f) }, 0.046f, 0.014f, 4, v, idx);
            Limb(new[] { P(-1.55f, 0f, -1.22f), P(-1.25f, -0.005f, -0.96f), P(-0.98f, 0.01f, -0.8f), P(-0.8f, 0.03f, -0.74f) }, 0.042f, 0.016f, 5, v, idx);
            Limb(new[] { P(-0.38f, 0.94f, -1.1f), P(-0.3f, 1.08f, -1.3f), P(-0.36f, 1.2f, -1.45f) }, 0.02f, 0.009f, 6, v, idx);
            // A branch lying across the sand on the right, with a few twigs rising from it.
            Limb(new[] { P(0.32f, 0.04f, -0.72f), P(0.9f, 0.08f, -0.96f), P(1.5f, 0.15f, -1.26f), P(2.05f, 0.22f, -1.52f) }, 0.062f, 0.04f, 7, v, idx);
            Limb(new[] { P(0.9f, 0.08f, -0.96f), P(1.0f, 0.45f, -1.06f), P(1.18f, 0.8f, -1.2f), P(1.24f, 1.04f, -1.3f) }, 0.036f, 0.012f, 8, v, idx);
            Limb(new[] { P(1.5f, 0.15f, -1.26f), P(1.46f, 0.4f, -1.02f), P(1.64f, 0.6f, -0.82f) }, 0.028f, 0.01f, 9, v, idx);
            Limb(new[] { P(0.32f, 0.04f, -0.72f), P(0.12f, 0.08f, -0.55f), P(-0.05f, 0.06f, -0.47f) }, 0.032f, 0.014f, 10, v, idx);
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = idx.ToArray();
            part.Material = 1;
            Parts.Add(part);
        }

        Vec3 P(float x, float y, float z) { return new Vec3(x, Math.Max(y, FloorHeight(x, z) + 0.01f) , z); }

        static Vec3 CatmullRom(Vec3[] p, int i, float t)
        {
            Vec3 p0 = p[Math.Max(i - 1, 0)], p1 = p[i], p2 = p[i + 1], p3 = p[Math.Min(i + 2, p.Length - 1)];
            float t2 = t * t, t3 = t2 * t;
            return (p1 * 2 + (p2 - p0) * t + (p0 * 2 - p1 * 5 + p2 * 4 - p3) * t2 + (p1 * 3 - p0 - p2 * 3 + p3) * t3) * 0.5f;
        }

        /// <summary>A smooth, barked limb along a path, tapering from r0 to r1 and closed at the tip.</summary>
        void Limb(Vec3[] path, float r0, float r1, int id, List<float> v, List<uint> idx)
        {
            List<Vec3> pts = new List<Vec3>();
            for (int i = 0; i < path.Length - 1; i++)
            {
                int steps = Math.Max(3, (int)((path[i + 1] - path[i]).Length / 0.025f));
                for (int k = 0; k < steps; k++) pts.Add(CatmullRom(path, i, k / (float)steps));
            }
            pts.Add(path[path.Length - 1]);
            // Close both ends with a few shrinking rings.
            Vec3 lastDir = (pts[pts.Count - 1] - pts[pts.Count - 2]).Normalized;
            Vec3 firstDir = (pts[1] - pts[0]).Normalized;
            const int capRings = 3;
            for (int k = 1; k <= capRings; k++) pts.Insert(0, path[0] - firstDir * (r0 * 1.3f * 0.45f * k / capRings));
            int body = pts.Count;
            for (int k = 1; k <= capRings; k++) pts.Add(path[path.Length - 1] + lastDir * (r1 * 0.45f * k / capRings));

            float[] along = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) along[i] = along[i - 1] + (pts[i] - pts[i - 1]).Length;
            float total = along[body - 1] - along[capRings];

            const int around = 14;
            Vec3 t0 = (pts[1] - pts[0]).Normalized;
            Vec3 u = Vec3.Cross(t0, Math.Abs(t0.Y) < 0.9f ? Vec3.Up : new Vec3(1, 0, 0)).Normalized;
            Vec3[] pos = new Vec3[pts.Count * (around + 1)];
            Vec3[] locals = new Vec3[pos.Length];
            float[] shade = new float[pos.Length];
            float k0 = id * 17.3f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vec3 t = (pts[Math.Min(i + 1, pts.Count - 1)] - pts[Math.Max(i - 1, 0)]).Normalized;
                u = (u - t * Vec3.Dot(u, t)).Normalized;
                Vec3 w = Vec3.Cross(t, u);
                float f = Clamp((along[i] - along[capRings]) / total, 0, 1);
                float r = r0 + (r1 - r0) * f;
                r *= 1 + 0.3f * Smooth(0.1f, 0f, f);                     // flared where it starts
                if (i >= body) r *= (float)Math.Sqrt(1 - Math.Pow((i - body + 1) / 3.2f, 2));
                if (i < capRings) r *= (float)Math.Sqrt(1 - Math.Pow((capRings - i) / 3.2f, 2));
                for (int j = 0; j <= around; j++)
                {
                    double a = 2 * Math.PI * j / around;
                    Vec3 dir = u * (float)Math.Cos(a) + w * (float)Math.Sin(a);
                    float bark = 1 + 0.09f * noise.At(along[i] * 12 + k0, (float)Math.Cos(a) * 1.6f, (float)Math.Sin(a) * 1.6f)
                                   + 0.05f * noise.At(along[i] * 40 + k0, (float)Math.Cos(a) * 4, (float)Math.Sin(a) * 4);
                    int o = i * (around + 1) + j;
                    pos[o] = pts[i] + dir * (r * bark);
                    locals[o] = new Vec3(along[i], (float)a * Math.Max(r, 0.01f), id * 7.3f);
                    shade[o] = noise.At(along[i] * 3 + k0, (float)a, 2.5f);
                }
                if (i % 5 == 0 && i >= capRings && i < body)
                {
                    Obstacles.Add(new Obstacle(pts[i], r + 0.03f));
                    Wood.Add(pts[i]);
                }
            }
            List<uint> tris = new List<uint>();
            for (int i = 0; i < pts.Count - 1; i++)
                for (int j = 0; j < around; j++)
                {
                    uint a = (uint)(i * (around + 1) + j), b = a + 1, c = a + (uint)(around + 1), d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            Vec3[] normals = Normals(pos, tris);
            for (int i = 0; i < pts.Count; i++)
            {
                int a = i * (around + 1), b = a + around;
                Vec3 n = (normals[a] + normals[b]).Normalized;
                normals[a] = normals[b] = n;
            }
            uint first = (uint)(v.Count / 13);
            for (int i = 0; i < pos.Length; i++)
            {
                float[] c = Paint3.Mix(Paint3.Rgb(0.15f, 0.105f, 0.07f), Paint3.Rgb(0.32f, 0.25f, 0.18f), Clamp(0.45f + shade[i], 0, 1));
                float ao = 0.5f + 0.5f * Smooth(0f, 0.16f, pos[i].Y - FloorHeight(pos[i].X, pos[i].Z));
                Push(v, pos[i], normals[i], Lin(c), ao, locals[i]);
            }
            foreach (uint t in tris) idx.Add(first + t);
        }

        // ---------------------------------------------------------------- plants

        /// <summary>
        /// One leaf as a strip: a stalk, then a blade that arches outward as it grows. The
        /// local coordinate is (u: -1..0 on the stalk, 0..1 on the blade; v: -1..1 across; seed).
        /// </summary>
        void Leaf(Vec3 root, Vec3 outward, float incline, float stalk, float blade, float width, float droop, float cup,
                  float[] young, float[] old, float age, float seed, int along, int across, List<float> v, List<uint> idx)
        {
            uint first = (uint)(v.Count / 13);
            float total = stalk + blade;
            Vec3 side = Vec3.Cross(Vec3.Up, outward).Normalized;
            Vec3 dir = (outward * (float)Math.Sin(incline) + Vec3.Up * (float)Math.Cos(incline)).Normalized;
            Vec3 bend = (outward * 0.55f - Vec3.Up * 0.45f).Normalized;
            Vec3 pos = root;
            float step = total / along;
            for (int i = 0; i <= along; i++)
            {
                float s = step * i;
                float u = s < stalk ? s / stalk - 1 : (s - stalk) / blade;
                float half;
                if (s < stalk) half = Math.Max(0.0025f, width * 0.06f);
                else
                {
                    // Lanceolate: widest about a third of the way, pointed at the tip.
                    float shape = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(Math.Min(u, 1), 0.7)), 0.8);
                    half = Math.Max(0.0015f, width * 0.5f * shape);
                }
                Vec3 n = Vec3.Cross(side, dir).Normalized;
                float[] col = Paint3.Mix(young, old, age);
                // Older leaves brown a little at the tips.
                col = Paint3.Mix(col, Paint3.Rgb(0.42f, 0.36f, 0.16f), age * age * Smooth(0.75f, 1f, u) * 0.6f);
                float ao = 0.45f + 0.55f * Smooth(0f, 0.35f, s / total);
                for (int j = 0; j <= across; j++)
                {
                    float vv = -1 + 2f * j / across;
                    Vec3 p = pos + side * (vv * half) + n * (cup * vv * vv * half);
                    Vec3 nn = (n - side * (cup * 2 * vv)).Normalized;
                    Push(v, p, nn, Lin(col), ao, new Vec3(u, vv, seed));
                }
                pos += dir * step;
                dir = (dir + bend * (droop * step)).Normalized;
            }
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across; j++)
                {
                    uint a = first + (uint)(i * (across + 1) + j), b = a + 1, c = a + (uint)(across + 1), d = c + 1;
                    idx.Add(a); idx.Add(b); idx.Add(c);   // front faces on the side the normal points
                    idx.Add(b); idx.Add(d); idx.Add(c);
                }
        }

        /// <summary>An Amazon sword (Echinodorus): a rosette of long arching leaves on stalks.</summary>
        void Sword(float x, float z, float size, int leaves, int seed)
        {
            Random r = new Random(seed);
            Vec3 crown = new Vec3(x, FloorHeight(x, z) + 0.01f, z);
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            float[] young = { 0.48f, 0.64f, 0.22f }, old = { 0.2f, 0.36f, 0.11f };
            for (int i = 0; i < leaves; i++)
            {
                float age = 1 - i / (float)(leaves - 1);                  // the first leaves are the oldest, outermost
                double theta = i * 2.39996 + r.NextDouble() * 0.4;
                Vec3 outward = new Vec3((float)Math.Cos(theta), 0, (float)Math.Sin(theta));
                float incline = 0.12f + 0.7f * age + (float)(r.NextDouble() - 0.5) * 0.2f;
                float stalk = (0.07f + 0.1f * age) * size;
                float blade = (0.3f + 0.1f * (float)r.NextDouble() - 0.06f * age) * size;
                float width = (0.06f + 0.025f * (float)r.NextDouble()) * size;
                float droop = (0.6f + 2.4f * age) / size;
                Vec3 root = crown + outward * (0.008f * size);
                Leaf(root, outward, incline, stalk, blade, width, droop, 0.18f, young, old, age, seed * 31 + i, 20, 6, v, idx);
            }
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = idx.ToArray();
            part.Material = 2;
            part.SwayOrigin = crown;
            part.Sway = 0.1f / size;
            Parts.Add(part);
            Obstacles.Add(new Obstacle(crown + new Vec3(0, 0.22f * size, 0), 0.2f * size));
        }

        /// <summary>Pygmy chain sword (Helanthium tenellum): tufts of narrow leaves spread by runners into a lawn.</summary>
        void Carpet()
        {
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            float[] young = { 0.36f, 0.52f, 0.16f }, old = { 0.2f, 0.34f, 0.1f };
            float[][] patches = { new[] { -0.95f, -0.25f, 0.45f }, new[] { 0.75f, -0.15f, 0.4f }, new[] { -0.15f, -0.85f, 0.35f }, new[] { 1.35f, 0.15f, 0.3f }, new[] { -1.6f, 0.05f, 0.3f } };
            Random r = new Random(61);
            foreach (float[] patch in patches)
            {
                int tufts = (int)(patch[2] * patch[2] * 900);
                for (int t = 0; t < tufts; t++)
                {
                    double a = r.NextDouble() * Math.PI * 2;
                    float d = patch[2] * (float)Math.Sqrt(r.NextDouble());
                    float x = patch[0] + (float)Math.Cos(a) * d, z = patch[1] + (float)Math.Sin(a) * d * 0.8f;
                    float edge = 1 - d / patch[2];
                    Vec3 root = new Vec3(x, FloorHeight(x, z) - 0.002f, z);
                    int blades = 4 + r.Next(5);
                    for (int b = 0; b < blades; b++)
                    {
                        double theta = r.NextDouble() * Math.PI * 2;
                        Vec3 outward = new Vec3((float)Math.Cos(theta), 0, (float)Math.Sin(theta));
                        float length = (0.03f + 0.04f * (float)r.NextDouble()) * (0.55f + 0.45f * edge);
                        float age = (float)r.NextDouble();
                        Leaf(root, outward, 0.2f + 0.5f * (float)r.NextDouble(), 0.004f, length, 0.007f, 3f + 4 * age, 0.1f,
                             young, old, age, t * 13 + b, 5, 2, v, idx);
                    }
                }
            }
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = idx.ToArray();
            part.Material = 2;
            Parts.Add(part);
        }

        /// <summary>Fallen leaves on the sand, which tint blackwater rivers the colour of tea.</summary>
        void Litter()
        {
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            float[][] browns = { Paint3.Rgb(0.3f, 0.2f, 0.11f), Paint3.Rgb(0.4f, 0.28f, 0.16f), Paint3.Rgb(0.2f, 0.14f, 0.08f), Paint3.Rgb(0.46f, 0.36f, 0.22f), Paint3.Rgb(0.34f, 0.18f, 0.09f), Paint3.Rgb(0.15f, 0.11f, 0.07f) };
            Random r = new Random(71);
            for (int i = 0; i < 700; i++)
            {
                float x = -2.3f + 4.6f * (float)r.NextDouble();
                float z = -1.95f + 2.2f * (float)Math.Pow(r.NextDouble(), 0.7);
                float length = 0.05f + 0.06f * (float)r.NextDouble(), width = length * (0.35f + 0.2f * (float)r.NextDouble());
                double a = r.NextDouble() * Math.PI * 2;
                Vec3 dir = new Vec3((float)Math.Cos(a), 0, (float)Math.Sin(a)), side = new Vec3(-dir.Z, 0, dir.X);
                float curl = 0.05f + 0.25f * (float)r.NextDouble();
                float[] colour = browns[r.Next(browns.Length)];
                const int along = 6, across = 4;
                uint first = (uint)(v.Count / 13);
                for (int p = 0; p <= along; p++)
                {
                    float u = p / (float)along;
                    float half = width * 0.5f * (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.8)), 0.7);
                    for (int q = 0; q <= across; q++)
                    {
                        float vv = -1 + 2f * q / across;
                        Vec3 at = new Vec3(x, 0, z) + dir * ((u - 0.5f) * length) + side * (vv * half);
                        at.Y = FloorHeight(at.X, at.Z) + 0.004f + i * 0.000004f + curl * vv * vv * half + 0.08f * width * (float)Math.Sin(Math.PI * u);
                        Vec3 n = (Vec3.Up - side * (curl * 2 * vv * 0.5f)).Normalized;
                        Push(v, at, n, Lin(colour), 0.85f, new Vec3(u, vv, i * 1.7f));
                    }
                }
                for (int p = 0; p < along; p++)
                    for (int q = 0; q < across; q++)
                    {
                        uint aa = first + (uint)(p * (across + 1) + q), b = aa + 1, c = aa + (uint)(across + 1), d = c + 1;
                        idx.Add(aa); idx.Add(b); idx.Add(c);
                        idx.Add(b); idx.Add(d); idx.Add(c);
                    }
            }
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = idx.ToArray();
            part.Material = 3;
            Parts.Add(part);
        }

        /// <summary>Floating Salvinia: pairs of small round leaves on the surface, with feathery roots hanging below.</summary>
        void Floaters()
        {
            List<float> leaves = new List<float>(), roots = new List<float>();
            List<uint> leafIdx = new List<uint>(), rootIdx = new List<uint>();
            float[] young = { 0.36f, 0.5f, 0.16f }, old = { 0.24f, 0.34f, 0.1f };
            float[] rootColour = { 0.26f, 0.19f, 0.12f };
            float[][] rafts = { new[] { -1.3f, -1.25f, 0.65f }, new[] { 0.7f, -1.5f, 0.55f }, new[] { -0.2f, -0.55f, 0.35f }, new[] { 1.7f, -0.4f, 0.4f } };
            Random r = new Random(81);
            foreach (float[] raft in rafts)
            {
                int plants = (int)(raft[2] * raft[2] * 900);
                for (int i = 0; i < plants; i++)
                {
                    double a = r.NextDouble() * Math.PI * 2;
                    float d = raft[2] * (float)Math.Pow(r.NextDouble(), 0.6);
                    float x = raft[0] + (float)Math.Cos(a) * d, z = raft[1] + (float)Math.Sin(a) * d * 0.7f;
                    if (noise.At(x * 2.5f, z * 2.5f, 12) < -0.25f) continue;      // ragged edges and gaps
                    double heading = r.NextDouble() * Math.PI * 2;
                    Vec3 along = new Vec3((float)Math.Cos(heading), 0, (float)Math.Sin(heading));
                    Vec3 across = new Vec3(-along.Z, 0, along.X);
                    float size = 0.018f + 0.014f * (float)r.NextDouble();
                    float age = (float)r.NextDouble();
                    Vec3 stem = new Vec3(x, Surface - 0.004f, z);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec3 root = stem + across * (side * 0.003f);
                        Leaf(root, across * side, 1.35f, 0.001f, size, size * 0.85f, 0.8f, -0.25f, young, old, age, i * 3 + side, 4, 4, leaves, leafIdx);
                    }
                    if (r.NextDouble() < 0.6)
                    {
                        Vec3 top = stem - new Vec3(0, 0.004f, 0);
                        float length = 0.03f + 0.1f * (float)Math.Pow(r.NextDouble(), 1.5);
                        Vec3 drift = new Vec3((float)(r.NextDouble() - 0.5) * 0.3f, -1, (float)(r.NextDouble() - 0.5) * 0.3f).Normalized;
                        Vec3 prev = top;
                        float radius = 0.004f;
                        for (int k = 1; k <= 3; k++)
                        {
                            Vec3 next = top + drift * (length * k / 3) + new Vec3((float)(r.NextDouble() - 0.5) * 0.01f, 0, (float)(r.NextDouble() - 0.5) * 0.01f);
                            Tube(prev, next, radius, radius * 0.7f, rootColour, rootColour, roots, rootIdx);
                            prev = next;
                            radius *= 0.7f;
                        }
                    }
                }
            }
            ScenePart leafPart = new ScenePart();
            leafPart.Vertices = leaves.ToArray();
            leafPart.Indices = leafIdx.ToArray();
            leafPart.Material = 4;
            Parts.Add(leafPart);
            ScenePart rootPart = new ScenePart();
            rootPart.Vertices = roots.ToArray();
            rootPart.Indices = rootIdx.ToArray();
            rootPart.Material = 5;
            Parts.Add(rootPart);
        }
    }
}
