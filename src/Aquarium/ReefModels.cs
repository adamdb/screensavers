using System;
using System.Collections.Generic;

namespace Savers
{
    /// <summary>
    /// An Indo-Pacific reef in a tank: live rock, Acropora, a Platygyra brain coral, a red
    /// sea fan and a magnificent sea anemone for the clownfish, on rippled sand.
    /// Static vertices: position, normal, colour (linear rgb, ambient occlusion), local position.
    /// </summary>
    internal sealed class Reef : Scenery
    {
        public static readonly int[] TentacleLayout = { 3, 3, 4, 3 };      // the unit tentacle
        public static readonly int[] TentacleInstanceLayout = { 3, 3, 4 }; // base, direction, (length, radius, phase, tint)

        public Vec3 Anemone;
        public float AnemoneRadius = 0.15f;
        public float[] Tentacles;
        public int TentacleCount;

        public Reef(int seed) : base(seed)
        {
            Parts.Add(Sand());

            // Live rock: a wall along the back with a cave between two piles, and a few
            // smaller rocks forward.
            AddRock(new Vec3(-1.35f, 0.18f, -1.25f), new Vec3(0.72f, 0.5f, 0.42f), 0.4f, 11);
            AddRock(new Vec3(-0.45f, 0.26f, -1.55f), new Vec3(0.62f, 0.62f, 0.42f), -0.3f, 12);
            AddRock(new Vec3(0.55f, 0.15f, -1.35f), new Vec3(0.7f, 0.45f, 0.45f), 0.9f, 13);
            AddRock(new Vec3(-0.05f, 0.68f, -1.45f), new Vec3(0.42f, 0.26f, 0.32f), 1.7f, 14);
            AddRock(new Vec3(1.45f, 0.05f, -0.75f), new Vec3(0.42f, 0.3f, 0.38f), 0.2f, 15);
            AddRock(new Vec3(-1.75f, 0.02f, -0.35f), new Vec3(0.38f, 0.26f, 0.34f), 2.4f, 16);
            AddRock(new Vec3(-0.62f, -0.02f, -0.42f), new Vec3(0.2f, 0.1f, 0.18f), 0.7f, 17);
            AddRock(new Vec3(1.25f, 0.42f, -1.6f), new Vec3(0.4f, 0.5f, 0.35f), 1.2f, 18);

            Acropora(new Vec3(-0.18f, 0.88f, -1.42f), 0.82f, 21, Paint3.Rgb(0.42f, 0.55f, 0.98f));
            Acropora(new Vec3(0.7f, 0.5f, -1.2f), 0.7f, 22, Paint3.Rgb(0.7f, 0.45f, 0.9f));
            Acropora(new Vec3(-1.25f, 0.62f, -1.18f), 0.6f, 23, Paint3.Rgb(0.45f, 0.85f, 0.6f));
            BrainCoral(new Vec3(0.55f, 0, -0.55f), 0.17f, 31);
            SeaFan(new Vec3(1.15f, 0.78f, -1.7f), 0.9f, 41);

            Anemone = new Vec3(-0.62f, 0.1f, -0.42f);
            AnemoneBody(Anemone);
        }

        // ------------------------------------------------------------------ sand

        public override float FloorHeight(float x, float z)
        {
            float rise = Smooth(-1.0f, -3.2f, z) * 0.3f + Smooth(1.6f, 3.5f, Math.Abs(x)) * 0.12f;
            return 0.03f * noise.Fractal(x * 0.8f, z * 0.8f, 5.5f, 3) + 0.01f * noise.At(x * 3.1f, z * 3.1f, 9.1f) + rise;
        }

        ScenePart Sand()
        {
            return Floor(delegate(float x, float z)
            {
                float tint = 0.06f * noise.At(x * 1.7f, z * 1.7f, 3.3f);
                return new[] { 0.78f + tint, 0.75f + tint, 0.68f + tint * 0.8f };
            });
        }

        // ----------------------------------------------------------------- rocks

        void AddRock(Vec3 centre, Vec3 size, float turn, int seed)
        {
            List<Vec3> dirs;
            List<uint> tris;
            Icosphere(5, out dirs, out tris);
            float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
            float k = seed * 3.7f;
            Vec3[] pos = new Vec3[dirs.Count];
            float[] disp = new float[dirs.Count];
            for (int i = 0; i < dirs.Count; i++)
            {
                Vec3 d = dirs[i];
                float big = noise.Fractal(d.X * 1.2f + k, d.Y * 1.2f, d.Z * 1.2f, 3);
                float ridge = 1 - Math.Abs(noise.At(d.X * 3.2f + k, d.Y * 3.2f + 1.3f, d.Z * 3.2f));
                float lumps = noise.Fractal(d.X * 6 + k, d.Y * 6, d.Z * 6, 2);
                float holes = Math.Max(0, noise.At(d.X * 7 + k, d.Y * 7 + 2, d.Z * 7) - 0.25f);
                disp[i] = 0.45f * big + 0.1f * ridge * ridge + 0.05f * lumps - 0.22f * holes;
                Vec3 local = d * (1 + disp[i]);
                Vec3 scaled = new Vec3(local.X * size.X, local.Y * size.Y, local.Z * size.Z);
                Vec3 world = new Vec3(scaled.X * cos - scaled.Z * sin, scaled.Y, scaled.X * sin + scaled.Z * cos) + centre;
                float floor = FloorHeight(world.X, world.Z) - 0.04f;
                if (world.Y < floor) world.Y = floor + (world.Y - floor) * 0.05f;
                pos[i] = world;
            }
            Vec3[] normals = Normals(pos, tris);
            List<float> v = new List<float>();
            for (int i = 0; i < pos.Length; i++)
            {
                Vec3 p = pos[i];
                float n1 = noise.Fractal(p.X * 3 + k, p.Y * 3, p.Z * 3, 3);
                float n2 = noise.Fractal(p.X * 5.5f, p.Y * 5.5f + k, p.Z * 5.5f, 3);
                float[] stone = Paint3.Mix(Paint3.Rgb(0.64f, 0.57f, 0.47f), Paint3.Rgb(0.42f, 0.4f, 0.37f), 0.5f + 1.5f * n1);
                // Coralline algae crust the rock in pink and lilac patches; turf algae
                // and a little brown film settle on the tops.
                float crust = Smooth(0.08f, 0.2f, n2);
                float[] coralline = Paint3.Mix(Paint3.Rgb(0.62f, 0.34f, 0.56f), Paint3.Rgb(0.8f, 0.5f, 0.56f), Smooth(-0.2f, 0.2f, n1));
                stone = Paint3.Mix(stone, coralline, crust * 0.85f);
                stone = Paint3.Mix(stone, Paint3.Rgb(0.4f, 0.44f, 0.22f), Smooth(0.6f, 0.9f, normals[i].Y) * Smooth(0f, 0.15f, n1) * 0.7f);
                stone = Paint3.Mix(stone, Paint3.Rgb(0.45f, 0.35f, 0.22f), Smooth(-0.1f, -0.25f, n2) * 0.4f);
                float sand = FloorHeight(p.X, p.Z);
                float ao = Clamp(0.55f + 1.3f * disp[i], 0.3f, 1) * (0.55f + 0.45f * Smooth(sand, sand + 0.18f, p.Y));
                Push(v, p, normals[i], Lin(stone), ao, p);
            }
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = tris.ToArray();
            part.Material = 1;
            Parts.Add(part);
            float radius = (size.X + size.Y + size.Z) / 3 * 1.1f;
            Obstacles.Add(new Obstacle(centre, radius));
        }

        // ---------------------------------------------------------------- corals

        void Acropora(Vec3 root, float size, int seed, float[] tip)
        {
            Random r = new Random(seed);
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            int stems = 5 + r.Next(3);
            for (int i = 0; i < stems; i++)
            {
                double a = i * 2 * Math.PI / stems + r.NextDouble() * 0.6;
                Vec3 dir = new Vec3((float)Math.Cos(a) * 0.6f, 1, (float)Math.Sin(a) * 0.6f).Normalized;
                Branch(root, dir, 0.03f * size, 0, 5, size, r, tip, v, idx);
            }
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = idx.ToArray();
            part.Material = 2;
            part.Glow = 0.5f;
            Parts.Add(part);
            Obstacles.Add(new Obstacle(root + new Vec3(0, 0.12f * size, 0), 0.22f * size));
        }

        void Branch(Vec3 start, Vec3 dir, float radius, int depth, int maxDepth, float size, Random r, float[] tip, List<float> v, List<uint> idx)
        {
            float length = (0.07f + 0.04f * (float)r.NextDouble()) * size;
            Vec3 end = start + dir * length;
            float endRadius = radius * 0.84f;
            float t0 = depth / (float)maxDepth, t1 = (depth + 1) / (float)maxDepth;
            float[] baseColour = Paint3.Rgb(0.8f, 0.72f, 0.58f);
            Tube(start, end, radius, endRadius, Paint3.Mix(baseColour, tip, t0 * t0), Paint3.Mix(baseColour, tip, t1 * t1), v, idx);
            if (depth + 1 >= maxDepth || endRadius < 0.006f)
            {
                Cap(end, dir, endRadius, tip, v, idx);
                return;
            }
            Vec3 up = new Vec3(0, 1, 0);
            Vec3 next = (dir + up * 0.25f + Jitter(r, 0.25f)).Normalized;
            Branch(end, next, endRadius, depth + 1, maxDepth, size, r, tip, v, idx);
            if (r.NextDouble() < 0.4)
            {
                Vec3 side = (dir + Jitter(r, 1.2f) + up * 0.3f).Normalized;
                Branch(end, side, endRadius * 0.8f, depth + 1, maxDepth, size, r, tip, v, idx);
            }
        }

        void BrainCoral(Vec3 at, float radius, int seed)
        {
            List<Vec3> dirs;
            List<uint> tris;
            Icosphere(4, out dirs, out tris);
            float baseY = FloorHeight(at.X, at.Z) - 0.02f;
            Vec3[] pos = new Vec3[dirs.Count];
            for (int i = 0; i < dirs.Count; i++)
            {
                Vec3 d = dirs[i];
                float bump = 1 + 0.06f * noise.At(d.X * 2 + seed, d.Y * 2, d.Z * 2);
                float y = Math.Max(d.Y, -0.15f);
                pos[i] = new Vec3(at.X + d.X * radius * bump, baseY + (y + 0.15f) * radius * 0.78f * bump, at.Z + d.Z * radius * bump);
            }
            Vec3[] normals = Normals(pos, tris);
            List<float> v = new List<float>();
            for (int i = 0; i < pos.Length; i++)
            {
                float ao = 0.6f + 0.4f * Smooth(-0.15f, 0.3f, dirs[i].Y);
                Push(v, pos[i], normals[i], Lin(Paint3.Rgb(0.6f, 0.5f, 0.32f)), ao, dirs[i]);
            }
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = tris.ToArray();
            part.Material = 3;
            part.Glow = 0.15f;
            Parts.Add(part);
            Obstacles.Add(new Obstacle(new Vec3(at.X, baseY + radius * 0.3f, at.Z), radius * 1.05f));
        }

        void SeaFan(Vec3 root, float size, int seed)
        {
            Random r = new Random(seed);
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            float[] red = Paint3.Rgb(0.86f, 0.24f, 0.12f);
            Fan(root, new Vec3(0, 1, 0), 0.02f * size, 0, r, size, red, v, idx);
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = idx.ToArray();
            part.Material = 4;
            part.Glow = 0.15f;
            part.SwayOrigin = root;
            part.Sway = 0.06f;
            Parts.Add(part);
        }

        void Fan(Vec3 start, Vec3 dir, float radius, int depth, Random r, float size, float[] colour, List<float> v, List<uint> idx)
        {
            float length = (0.06f + 0.035f * (float)r.NextDouble()) * size;
            Vec3 end = start + dir * length;
            float endRadius = Math.Max(0.0025f, radius * 0.86f);
            Tube(start, end, radius, endRadius, colour, colour, v, idx);
            if (depth >= 9) return;
            // Branches stay in the fan's plane (x, y), spreading as they rise.
            double angle = Math.Atan2(dir.X, dir.Y);
            int children = depth < 3 ? 2 : (r.NextDouble() < 0.6 ? 2 : 1);
            for (int c = 0; c < children; c++)
            {
                double spread = (children == 1 ? 0 : (c == 0 ? -1 : 1)) * (0.25 + 0.3 * r.NextDouble());
                double a = angle * 0.9 + spread;
                Vec3 next = new Vec3((float)Math.Sin(a), (float)Math.Cos(a), (float)(r.NextDouble() - 0.5) * 0.08f).Normalized;
                Fan(end, next, endRadius, depth + 1, r, size, colour, v, idx);
            }
        }

        // --------------------------------------------------------------- anemone

        void AnemoneBody(Vec3 at)
        {
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            float floor = FloorHeight(at.X, at.Z);
            at.Y = Math.Max(at.Y, floor + 0.03f);
            Anemone = at;
            // The column: purple, flaring out to the oral disc.
            const int around = 28, up = 6;
            float[] column = Paint3.Rgb(0.55f, 0.12f, 0.42f);
            for (int j = 0; j <= up; j++)
            {
                float t = j / (float)up;
                float rad = 0.08f + 0.05f * t * t;
                float y = at.Y - 0.05f + 0.07f * t;
                for (int i = 0; i <= around; i++)
                {
                    double a = 2 * Math.PI * i / around;
                    float wob = 1 + 0.08f * (float)Math.Sin(a * 5 + t * 2);
                    Vec3 n = new Vec3((float)Math.Cos(a), -0.3f * t, (float)Math.Sin(a)).Normalized;
                    Vec3 p = new Vec3(at.X + (float)Math.Cos(a) * rad * wob, y, at.Z + (float)Math.Sin(a) * rad * wob);
                    Push(v, p, n, Lin(column), 0.6f + 0.4f * t, p - at);
                }
            }
            for (int j = 0; j < up; j++)
                for (int i = 0; i < around; i++)
                {
                    uint a = (uint)(j * (around + 1) + i), b = a + 1, c = a + (uint)(around + 1), d = c + 1;
                    idx.Add(a); idx.Add(c); idx.Add(b);
                    idx.Add(b); idx.Add(c); idx.Add(d);
                }
            // The oral disc.
            uint centre = (uint)(v.Count / 13);
            Vec3 top = new Vec3(at.X, at.Y + 0.02f, at.Z);
            Push(v, top, new Vec3(0, 1, 0), Lin(Paint3.Rgb(0.75f, 0.6f, 0.45f)), 0.8f, new Vec3(0, 0.02f, 0));
            for (int i = 0; i <= around; i++)
            {
                double a = 2 * Math.PI * i / around;
                float wob = 1 + 0.08f * (float)Math.Sin(a * 5 + 2);
                Vec3 p = new Vec3(at.X + (float)Math.Cos(a) * 0.13f * wob, at.Y + 0.02f, at.Z + (float)Math.Sin(a) * 0.13f * wob);
                Push(v, p, new Vec3(0, 1, 0), Lin(Paint3.Rgb(0.62f, 0.55f, 0.36f)), 0.7f, p - at);
            }
            for (int i = 0; i < around; i++)
            {
                idx.Add(centre); idx.Add(centre + 1 + (uint)i + 1); idx.Add(centre + 1 + (uint)i);
            }
            ScenePart part = new ScenePart();
            part.Vertices = v.ToArray();
            part.Indices = idx.ToArray();
            part.Material = 5;
            part.Glow = 0.2f;
            Parts.Add(part);

            // Tentacles: long fingers with blunt tips over the whole disc.
            List<float> inst = new List<float>();
            int count = 0;
            for (int ring = 0; ring < 9; ring++)
            {
                float rad = 0.02f + ring * 0.0135f;
                int n = 6 + ring * 7;
                for (int i = 0; i < n; i++)
                {
                    double a = (i + 0.5 * (ring % 2)) * 2 * Math.PI / n + random.NextDouble() * 0.2;
                    Vec3 basePoint = new Vec3(at.X + (float)Math.Cos(a) * rad, at.Y + 0.02f, at.Z + (float)Math.Sin(a) * rad);
                    float outward = 0.25f + 0.9f * ring / 8f;
                    Vec3 dir = new Vec3((float)Math.Cos(a) * outward, 1, (float)Math.Sin(a) * outward).Normalized;
                    float length = 0.075f + 0.035f * (float)random.NextDouble() - 0.01f * ring / 8f;
                    inst.Add(basePoint.X); inst.Add(basePoint.Y); inst.Add(basePoint.Z);
                    inst.Add(dir.X); inst.Add(dir.Y); inst.Add(dir.Z);
                    inst.Add(length); inst.Add(0.0095f); inst.Add((float)(random.NextDouble() * 6.283)); inst.Add((float)random.NextDouble());
                    count++;
                }
            }
            Tentacles = inst.ToArray();
            TentacleCount = count;
        }

        /// <summary>A unit tentacle along +y, radius 1, with a rounded tip; local.y runs 0..1.</summary>
        public static float[] TentacleMesh(out uint[] indices)
        {
            const int around = 8, along = 10, cap = 4;
            List<float> v = new List<float>();
            List<uint> idx = new List<uint>();
            int rows = along + cap;
            for (int j = 0; j <= rows; j++)
            {
                float y, rad, ny;
                if (j <= along)
                {
                    float t = j / (float)along;
                    y = t;
                    rad = 1 - 0.2f * t * t;
                    rad *= 1.25f;
                    ny = 0.1f;
                }
                else
                {
                    float c = (j - along) / (float)cap;
                    double a = c * Math.PI / 2;
                    y = 1 + 0.75f * (float)Math.Sin(a);
                    rad = 1.25f * 0.8f * (float)Math.Cos(a);
                    ny = (float)Math.Sin(a);
                }
                for (int i = 0; i <= around; i++)
                {
                    double a = 2 * Math.PI * i / around;
                    Vec3 n = new Vec3((float)Math.Cos(a) * (1 - ny), ny, (float)Math.Sin(a) * (1 - ny)).Normalized;
                    Vec3 p = new Vec3((float)Math.Cos(a) * rad, y, (float)Math.Sin(a) * rad);
                    Push(v, p, n, new[] { 1f, 1f, 1f }, 1, new Vec3(0, y, 0));
                }
            }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < around; i++)
                {
                    uint a = (uint)(j * (around + 1) + i), b = a + 1, c = a + (uint)(around + 1), d = c + 1;
                    idx.Add(a); idx.Add(c); idx.Add(b);
                    idx.Add(b); idx.Add(c); idx.Add(d);
                }
            indices = idx.ToArray();
            return v.ToArray();
        }

        // --------------------------------------------------------------- helpers

    }
}
