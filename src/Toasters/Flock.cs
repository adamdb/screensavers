using System;
using System.Drawing;

namespace Savers
{
    internal sealed class Flyer
    {
        public int Id, Layer;
        public bool IsToast;
        public int Row;               // which style row of the atlas to draw from
        public float X, Y;            // top-left of the sprite cell, in pixels
        public float Cruise, Speed;   // pixels per second along the flight path
        public float Phase, FlapRate;
        public Rectangle Last;
        public bool HasLast;

        public int Frame
        {
            get
            {
                if (IsToast) return Art.ToastColumn;
                double lift = 0.5 - 0.5 * Math.Cos(Phase);
                return (int)(lift * (Art.WingFrames - 1) + 0.5);
            }
        }
    }

    /// <summary>
    /// Three depth layers of flyers crossing the screen from the top right to the bottom
    /// left. Nearer layers are bigger and faster; within a layer a flyer that catches up
    /// with another settles in behind it instead of flying through it.
    /// </summary>
    internal sealed class Flock
    {
        public const int Layers = 3;
        public static readonly float[] LayerScale = { 0.6f, 0.8f, 1f };
        public static readonly float[] LayerBrightness = { 0.64f, 0.82f, 1f };

        const float DirX = -0.8660254f, DirY = 0.5f;

        public readonly Flyer[] Flyers;
        readonly Flyer[] order;
        readonly int width, height, rows;
        readonly int[] cellW, cellH;
        readonly float nearSpeed;
        readonly Random random;

        public Flock(int width, int height, int[] cellW, int[] cellH, int count, int speed, int rows, int seed)
        {
            this.width = width;
            this.height = height;
            this.cellW = cellW;
            this.cellH = cellH;
            this.rows = rows;
            random = new Random(seed);
            nearSpeed = height * 0.17f * (0.4f + speed * 0.12f);

            int near = Math.Max(1, (int)Math.Round(count * 0.25));
            int middle = Math.Max(1, (int)Math.Round(count * 0.35));
            int far = Math.Max(1, count - near - middle);
            int[] perLayer = { far, middle, near };

            Flyers = new Flyer[far + middle + near];
            int index = 0;
            for (int layer = 0; layer < Layers; layer++)
            {
                for (int i = 0; i < perLayer[layer]; i++)
                {
                    Flyer flyer = new Flyer();
                    flyer.Id = index;
                    flyer.Layer = layer;
                    flyer.IsToast = i % 3 == 2;
                    Flyers[index++] = flyer;
                    Launch(flyer, true);
                }
            }
            order = (Flyer[])Flyers.Clone();
        }

        public void Step(float dt)
        {
            foreach (Flyer flyer in Flyers)
            {
                float clear = Clearance(flyer.Layer);
                float target = flyer.Cruise;
                bool crowded = false;
                foreach (Flyer other in Flyers)
                {
                    if (other == flyer || other.Layer != flyer.Layer) continue;
                    float dx = other.X - flyer.X, dy = other.Y - flyer.Y;
                    float ahead = dx * DirX + dy * DirY;
                    float aside = Math.Abs(dx * DirY - dy * DirX);
                    if (ahead <= 0 || aside >= clear || ahead >= clear * 1.4f) continue;
                    target = Math.Min(target, other.Speed);
                    if (ahead < clear)
                    {
                        crowded = true;
                        target = Math.Min(target, other.Speed * 0.85f);
                    }
                }
                if (crowded) flyer.Speed = Math.Min(flyer.Speed, target);
                else flyer.Speed += (target - flyer.Speed) * Math.Min(1f, dt * 3f);

                flyer.X += DirX * flyer.Speed * dt;
                flyer.Y += DirY * flyer.Speed * dt;
                flyer.Phase += flyer.FlapRate * dt * (float)(2 * Math.PI);
                if (flyer.Phase > 2 * Math.PI) flyer.Phase -= (float)(2 * Math.PI);

                if (flyer.X + cellW[flyer.Layer] < 0 || flyer.Y > height) Launch(flyer, false);
            }
        }

        /// <summary>Far layers first; within a layer, lower on screen draws on top.</summary>
        public Flyer[] DrawOrder()
        {
            Array.Sort(order, delegate(Flyer a, Flyer b)
            {
                if (a.Layer != b.Layer) return a.Layer.CompareTo(b.Layer);
                int byHeight = a.Y.CompareTo(b.Y);
                return byHeight != 0 ? byHeight : a.Id.CompareTo(b.Id);
            });
            return order;
        }

        float Clearance(int layer) { return cellW[layer] * 0.62f; }

        void Launch(Flyer flyer, bool anywhere)
        {
            int cw = cellW[flyer.Layer], ch = cellH[flyer.Layer];
            float layerSpeed = nearSpeed * LayerScale[flyer.Layer];
            flyer.Cruise = layerSpeed * (0.85f + (float)random.NextDouble() * 0.3f) * (flyer.IsToast ? 0.8f : 1f);
            flyer.Speed = flyer.Cruise;
            flyer.Phase = (float)(random.NextDouble() * 2 * Math.PI);
            flyer.FlapRate = 1.5f + (float)random.NextDouble() * 0.8f;
            flyer.Row = random.Next(rows);

            if (anywhere)
            {
                // Opening scatter: some already on screen, the rest queued up beyond the top right.
                for (int attempt = 0; attempt < 60; attempt++)
                {
                    flyer.X = (float)random.NextDouble() * (width * 1.5f) - cw * 0.5f;
                    flyer.Y = (float)random.NextDouble() * (height * 1.5f) - height * 0.5f - ch;
                    if (!Blocked(flyer)) return;
                }
                return;
            }

            // Enter along the top or right edge, weighted so the paths are evenly spread.
            float topShare = width * 0.5f / (width * 0.5f + height * 0.866f);
            if (random.NextDouble() < topShare)
            {
                flyer.X = (float)random.NextDouble() * width;
                flyer.Y = -ch;
            }
            else
            {
                flyer.X = width;
                flyer.Y = (float)random.NextDouble() * height - ch;
            }
            for (int attempt = 0; attempt < 24 && Blocked(flyer); attempt++)
            {
                flyer.X -= DirX * cw * 0.5f;
                flyer.Y -= DirY * cw * 0.5f;
            }
        }

        bool Blocked(Flyer flyer)
        {
            float clear = Clearance(flyer.Layer) * 1.05f;
            foreach (Flyer other in Flyers)
            {
                if (other == null || other == flyer || other.Layer != flyer.Layer) continue;
                float dx = other.X - flyer.X, dy = other.Y - flyer.Y;
                if (Math.Abs(dx * DirX + dy * DirY) < clear && Math.Abs(dx * DirY - dy * DirX) < clear) return true;
            }
            return false;
        }
    }
}
