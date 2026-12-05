using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace Savers
{
    /// <summary>
    /// A tank seen through the glass: fish at three depths, a jellyfish, swaying weed
    /// and a stream of bubbles, over a still background that is painted once.
    /// </summary>
    internal sealed class AquaScene : Scene
    {
        sealed class Actor
        {
            public float Z;
            public SpriteSheet Sheet;
            public int Index, X, Y;
            public bool Visible;
            public Rectangle Last;
            public bool HasLast;
        }

        sealed class Swimmer
        {
            public readonly Actor Actor = new Actor();
            public int Species, Layer;
            public Swimmer Leader;
            public float OffsetX, OffsetY;
            public bool Active = true;
            public float Delay;
            public float X, Y, BaseY, TargetY, Cruise, Vx;
            public int Facing = 1, TurnFrom;
            public float TurnT = -1f;
            public float BobPhase, BobRate, BobAmp, Wag;

            public float VisualFacing
            {
                get { return TurnT < 0 ? Facing : TurnFrom * (float)Math.Cos(Math.PI * TurnT); }
            }
        }

        sealed class Bubble
        {
            public readonly Actor Actor = new Actor();
            public bool Alive;
            public float X, Y, Speed, Phase, Wobble, StartY;
            public int Size;
        }

        sealed class Weed
        {
            public readonly Actor Actor = new Actor();
            public float Phase, Rate;
            public int Kind;
        }

        const int Layers = 3;
        static readonly float[] LayerScale = { 0.5f, 0.72f, 1f };
        static readonly float[] LayerFog = { 0.55f, 0.28f, 0f };
        static readonly float[] LayerZ = { 100, 200, 300 };
        // Design units per second, at the nearest depth.
        static readonly float[] Cruise = { 34, 28, 17, 21, 12, 46 };
        // Each tank keeps to its own water: sea fish in the reef, river fish in the freshwater tank.
        static readonly int[] Marine = { AquaArt.Clown, AquaArt.Clown, AquaArt.Clown, AquaArt.Tang, AquaArt.Tang, AquaArt.Puffer };
        static readonly int[] River = { AquaArt.Angel };
        readonly bool marine;
        readonly int[] Common;

        readonly Surface water;
        readonly SpriteSheet[] fish = new SpriteSheet[Layers];
        readonly SpriteSheet backWeeds, frontWeeds, jellies, bubbles;
        readonly List<Actor> actors = new List<Actor>();
        readonly List<Swimmer> swimmers = new List<Swimmer>();
        readonly List<Bubble> bubblePool = new List<Bubble>();
        readonly List<Weed> weeds = new List<Weed>();
        readonly Random random;
        readonly float unit, speed, waterTop, floorTop;
        readonly PointF bubbler;
        float bubbleClock, clock;

        readonly Actor jelly = new Actor();
        float jellyX, jellyY, jellyPulse, jellyDrift;
        bool jellySinking;

        public AquaScene(SceneContext context, bool marine) : base(context.Width, context.Height)
        {
            this.marine = marine;
            Common = marine ? Marine : River;
            random = new Random(context.Seed);
            unit = Height / (context.Small ? 330f : 760f);
            speed = 0.35f + 0.13f * context.Settings["Speed"];

            water = new Surface(Width, Height);
            float floor;
            PointF stone;
            using (Bitmap bitmap = water.Wrap(PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bitmap))
                AquaArt.PaintTank(g, Width, Height, unit, random, out floor, out stone);
            water.MakeOpaque();
            floorTop = floor;
            bubbler = stone;
            waterTop = Height * 0.03f;
            water.CopyTo(Back, water.Bounds);

            for (int layer = 0; layer < Layers; layer++)
            {
                fish[layer] = AquaArt.FishSheet(unit * LayerScale[layer]);
                if (LayerFog[layer] > 0) fish[layer].Surface.Fog(AquaArt.WaterTone, LayerFog[layer]);
            }
            backWeeds = AquaArt.WeedSheet(unit * 0.62f);
            backWeeds.Surface.Fog(AquaArt.WaterTone, 0.42f);
            frontWeeds = AquaArt.WeedSheet(unit * 1.05f);
            jellies = AquaArt.JellySheet(unit * 0.72f);
            jellies.Surface.Fog(AquaArt.WaterTone, 0.15f);
            bubbles = AquaArt.BubbleSheet(unit);

            Populate(context.Settings["Fish"]);
            actors.Sort(delegate(Actor a, Actor b) { return a.Z.CompareTo(b.Z); });
        }

        // --------------------------------------------------------------- set-up

        void Populate(int count)
        {
            float order = 0;

            // Weed at the back, rooted along the sand.
            int backCount = Math.Max(2, (int)(Width / (Height * 0.22f)));
            for (int i = 0; i < backCount; i++)
            {
                float x = (i + Paint.Range(random, 0.1f, 0.9f)) * Width / backCount;
                AddWeed(backWeeds, i % 3 == 1 ? AquaArt.Grass : AquaArt.Kelp, x, floorTop + (Height - floorTop) * Paint.Range(random, 0.05f, 0.3f), 150 + i * 0.01f);
            }
            // A couple of clumps right against the glass, at the edges.
            AddWeed(frontWeeds, AquaArt.Kelp, Width * Paint.Range(random, 0.02f, 0.08f), Height + unit * 8, 400);
            AddWeed(frontWeeds, AquaArt.Grass, Width * Paint.Range(random, 0.86f, 0.96f), Height + unit * 4, 401);

            // In fresh water most of the fish are in the tetra schools; a few angelfish swim alone.
            int solos = marine ? count : Math.Max(1, count / 4);
            for (int i = 0; i < solos; i++)
            {
                Swimmer s = new Swimmer();
                s.Species = Common[random.Next(Common.Length)];
                double depth = random.NextDouble();
                s.Layer = depth < 0.35 ? 0 : depth < 0.7 ? 1 : 2;
                AddSwimmer(s, order++);
                Launch(s, true);
            }

            // Tetras school, but only in fresh water.
            int schools = marine ? 0 : count >= 16 ? 2 : count >= 4 ? 1 : 0;
            for (int school = 0; school < schools; school++)
            {
                Swimmer leader = new Swimmer();
                leader.Species = AquaArt.Tetra;
                leader.Layer = 1 + school % 2;
                AddSwimmer(leader, order++);
                Launch(leader, true);
                float spread = unit * LayerScale[leader.Layer];
                for (int i = 0; i < 7; i++)
                {
                    Swimmer member = new Swimmer();
                    member.Species = AquaArt.Tetra;
                    member.Layer = leader.Layer;
                    member.Leader = leader;
                    member.OffsetX = Paint.Range(random, -110, 40) * spread;
                    member.OffsetY = Paint.Range(random, -38, 38) * spread;
                    member.BobPhase = Paint.Range(random, 0, 6.28f);
                    member.BobRate = Paint.Range(random, 1.2f, 2.2f);
                    member.BobAmp = Paint.Range(random, 2, 6) * spread;
                    member.Wag = Paint.Range(random, 0, 1);
                    AddSwimmer(member, order++);
                }
            }

            if (marine && count >= 6)
            {
                jelly.Sheet = jellies;
                jelly.Z = 190;
                actors.Add(jelly);
                Rectangle cell = jellies[0];
                jellyX = Paint.Range(random, 0.2f, 0.8f) * Width;
                jellyY = Paint.Range(random, 0.2f, 0.5f) * Height;
                jellyDrift = (random.Next(2) * 2 - 1) * Paint.Range(random, 3, 7);
                jellyPulse = Paint.Range(random, 0, 1);
                jellySinking = random.Next(2) == 0;
                if (jellyX < cell.Width) jellyX = cell.Width;
            }

            for (int i = 0; i < 70; i++)
            {
                Bubble b = new Bubble();
                b.Actor.Sheet = bubbles;
                b.Actor.Z = 250 + i * 0.001f;
                bubblePool.Add(b);
                actors.Add(b.Actor);
            }
        }

        void AddWeed(SpriteSheet sheet, int kind, float x, float rootY, float z)
        {
            Weed weed = new Weed();
            weed.Kind = kind;
            weed.Phase = Paint.Range(random, 0, 1);
            weed.Rate = Paint.Range(random, 0.16f, 0.26f);
            Rectangle cell = sheet[kind * AquaArt.WeedFrames];
            weed.Actor.Sheet = sheet;
            weed.Actor.Z = z;
            weed.Actor.X = (int)(x - cell.Width / 2f);
            weed.Actor.Y = (int)(rootY - cell.Height);
            weed.Actor.Visible = true;
            weeds.Add(weed);
            actors.Add(weed.Actor);
        }

        void AddSwimmer(Swimmer s, float order)
        {
            s.Actor.Sheet = fish[s.Layer];
            s.Actor.Z = LayerZ[s.Layer] + order * 0.001f;
            swimmers.Add(s);
            actors.Add(s.Actor);
        }

        float HalfWidth(Swimmer s) { return fish[s.Layer][s.Species * AquaArt.FramesPerFish].Width / 2f; }
        float HalfHeight(Swimmer s) { return fish[s.Layer][s.Species * AquaArt.FramesPerFish].Height / 2f; }

        void Band(Swimmer s, out float low, out float high)
        {
            float h = HalfHeight(s);
            low = waterTop + h;
            high = floorTop - h * (s.Layer == 0 ? 1.1f : 0.5f);
            if (high < low) high = low;
        }

        /// <summary>Starts a fish off: anywhere in the tank at first, later from just beyond a side.</summary>
        void Launch(Swimmer s, bool anywhere)
        {
            s.Active = true;
            s.Facing = random.Next(2) == 0 ? 1 : -1;
            s.TurnT = -1;
            s.Cruise = Cruise[s.Species] * unit * LayerScale[s.Layer] * speed * Paint.Range(random, 0.85f, 1.15f);
            s.Vx = s.Facing * s.Cruise;
            float half = HalfWidth(s), low, high;
            Band(s, out low, out high);
            s.X = anywhere ? Paint.Range(random, 0, Width) : (s.Facing > 0 ? -half : Width + half);
            s.BaseY = s.TargetY = Paint.Range(random, low, high);
            s.BobPhase = Paint.Range(random, 0, 6.28f);
            s.BobRate = Paint.Range(random, 0.6f, 1.3f);
            s.BobAmp = Paint.Range(random, 3, 8) * unit * LayerScale[s.Layer];
            s.Wag = Paint.Range(random, 0, 1);
        }

        // ------------------------------------------------------------- per frame

        protected override void Update(float dt)
        {
            clock += dt;
            foreach (Swimmer s in swimmers) if (s.Leader == null) Swim(s, dt);
            foreach (Swimmer s in swimmers) if (s.Leader != null) Follow(s, dt);
            foreach (Swimmer s in swimmers) Pose(s);
            MoveBubbles(dt);
            if (jelly.Sheet != null) MoveJelly(dt);
            foreach (Weed weed in weeds)
            {
                weed.Phase = (weed.Phase + weed.Rate * dt) % 1f;
                weed.Actor.Index = weed.Kind * AquaArt.WeedFrames + (int)(weed.Phase * AquaArt.WeedFrames) % AquaArt.WeedFrames;
            }

            // Erase everything drawn last frame, then draw back to front.
            foreach (Actor a in actors)
                if (a.HasLast) Restore(water, a.Last);
            foreach (Actor a in actors)
            {
                if (!a.Visible)
                {
                    Gone(ref a.Last, ref a.HasLast);
                    continue;
                }
                Rectangle cell = a.Sheet[a.Index];
                Blend(a.Sheet, a.Index, a.X, a.Y);
                Moved(ref a.Last, ref a.HasLast, new Rectangle(a.X, a.Y, cell.Width, cell.Height));
            }
        }

        void Swim(Swimmer s, float dt)
        {
            if (!s.Active)
            {
                s.Delay -= dt;
                if (s.Delay > 0) return;
                Launch(s, false);
            }

            float half = HalfWidth(s);
            if (s.TurnT >= 0)
            {
                s.TurnT += dt / 0.9f;
                if (s.TurnT >= 1)
                {
                    s.Facing = -s.TurnFrom;
                    s.TurnT = -1;
                    s.Vx = s.Facing * s.Cruise * 0.3f;
                }
                else
                {
                    s.Vx = s.TurnFrom * s.Cruise * 0.5f * (float)Math.Cos(Math.PI * s.TurnT);
                }
            }
            else
            {
                s.Vx += (s.Facing * s.Cruise - s.Vx) * Math.Min(1f, dt * 1.5f);
                bool roomy = s.X > Width * 0.15f && s.X < Width * 0.85f;
                if (roomy && random.NextDouble() < dt * 0.035)
                {
                    s.TurnFrom = s.Facing;
                    s.TurnT = 0;
                }
            }
            s.X += s.Vx * dt;

            float low, high;
            Band(s, out low, out high);
            if (Math.Abs(s.BaseY - s.TargetY) < unit * 2 || random.NextDouble() < dt * 0.04)
                s.TargetY = Paint.Range(random, low, high);
            s.BaseY += (s.TargetY - s.BaseY) * Math.Min(1f, dt * 0.25f);
            s.BobPhase += s.BobRate * dt;
            s.Y = s.BaseY + (float)Math.Sin(s.BobPhase) * s.BobAmp;
            s.Wag = (s.Wag + dt * (1.1f + 2.4f * Math.Abs(s.Vx) / s.Cruise) * (0.6f + 0.4f * speed)) % 1f;

            // Now and then a fish breathes out a couple of bubbles.
            if (s.Layer > 0 && random.NextDouble() < dt * 0.025)
            {
                float mouthX = s.X + s.VisualFacing * half * 0.8f;
                for (int i = 0; i < 2; i++) SpawnBubble(mouthX, s.Y - i * unit * 4, 0);
            }

            if (s.TurnT < 0 && ((s.Facing > 0 && s.X - half > Width) || (s.Facing < 0 && s.X + half < 0)))
            {
                s.Active = false;
                s.Delay = Paint.Range(random, 0.5f, 6f);
            }
        }

        void Follow(Swimmer s, float dt)
        {
            Swimmer leader = s.Leader;
            s.Active = leader.Active;
            s.Facing = leader.Facing;
            s.TurnT = leader.TurnT;
            s.TurnFrom = leader.TurnFrom;
            s.BobPhase += s.BobRate * dt;
            s.X = leader.X + s.OffsetX * leader.VisualFacing;
            s.Y = leader.Y + s.OffsetY + (float)Math.Sin(s.BobPhase) * s.BobAmp;
            s.Wag = (s.Wag + dt * 3.2f * (0.6f + 0.4f * speed)) % 1f;
        }

        void Pose(Swimmer s)
        {
            Actor a = s.Actor;
            a.Visible = s.Active;
            if (!s.Active) return;
            int frame;
            if (s.TurnT >= 0)
            {
                int k = Math.Min(AquaArt.TurnFrames - 1, (int)(s.TurnT * AquaArt.TurnFrames));
                frame = AquaArt.WagFrames * 2 + (s.TurnFrom > 0 ? k : AquaArt.TurnFrames - 1 - k);
            }
            else
            {
                frame = (s.Facing > 0 ? 0 : AquaArt.WagFrames) + (int)(s.Wag * AquaArt.WagFrames) % AquaArt.WagFrames;
            }
            a.Index = s.Species * AquaArt.FramesPerFish + frame;
            Rectangle cell = a.Sheet[a.Index];
            a.X = (int)Math.Round(s.X - cell.Width / 2f);
            a.Y = (int)Math.Round(s.Y - cell.Height / 2f);
        }

        void SpawnBubble(float x, float y, int size)
        {
            foreach (Bubble b in bubblePool)
            {
                if (b.Alive) continue;
                b.Alive = true;
                b.X = x;
                b.Y = b.StartY = y;
                b.Size = size;
                b.Speed = (50 + 9 * size) * unit * (float)Math.Sqrt(speed) * Paint.Range(random, 0.85f, 1.15f);
                b.Phase = Paint.Range(random, 0, 6.28f);
                b.Wobble = unit * Paint.Range(random, 1.5f, 3.5f);
                return;
            }
        }

        void MoveBubbles(float dt)
        {
            bubbleClock -= dt;
            if (bubbleClock <= 0)
            {
                SpawnBubble(bubbler.X + Paint.Range(random, -3, 3) * unit, bubbler.Y - unit * 3, random.Next(3));
                bubbleClock = Paint.Range(random, 0.08f, 0.3f);
            }
            foreach (Bubble b in bubblePool)
            {
                Actor a = b.Actor;
                if (!b.Alive)
                {
                    a.Visible = false;
                    continue;
                }
                b.Y -= b.Speed * dt;
                b.Phase += dt * 3.5f;
                // Bubbles swell a little as they rise.
                if (b.Size < AquaArt.BubbleSizes - 1 && b.StartY - b.Y > (b.Size + 1) * Height * 0.16f) b.Size++;
                Rectangle cell = bubbles[b.Size];
                a.Index = b.Size;
                a.X = (int)Math.Round(b.X + Math.Sin(b.Phase) * b.Wobble - cell.Width / 2f);
                a.Y = (int)Math.Round(b.Y - cell.Height / 2f);
                a.Visible = true;
                if (b.Y < waterTop - cell.Height)
                {
                    b.Alive = false;
                    a.Visible = false;
                }
            }
        }

        void MoveJelly(float dt)
        {
            float u = unit * 0.72f;
            float pace = (float)Math.Sqrt(speed);
            jellyPulse = (jellyPulse + dt * (jellySinking ? 0.16f : 0.42f) * pace) % 1f;
            double beat = 2 * Math.PI * jellyPulse;
            float vy = jellySinking ? 9f : -3f - 26f * Math.Max(0f, (float)Math.Sin(beat));
            jellyY += vy * u * dt * pace;
            jellyX += (jellyDrift + 4f * (float)Math.Sin(clock * 0.2)) * u * dt * pace;

            Rectangle cell = jellies[0];
            if (!jellySinking && jellyY < waterTop) jellySinking = true;
            if (jellySinking && jellyY > floorTop - Height * 0.42f) jellySinking = false;
            if ((jellyX < cell.Width * 0.6f && jellyDrift < 0) || (jellyX > Width - cell.Width * 0.6f && jellyDrift > 0)) jellyDrift = -jellyDrift;

            jelly.Index = (int)(jellyPulse * AquaArt.JellyFrames) % AquaArt.JellyFrames;
            jelly.X = (int)Math.Round(jellyX - cell.Width / 2f);
            jelly.Y = (int)Math.Round(jellyY);
            jelly.Visible = true;
        }

        public override void Dispose()
        {
            water.Dispose();
            foreach (SpriteSheet sheet in fish) sheet.Dispose();
            backWeeds.Dispose();
            frontWeeds.Dispose();
            jellies.Dispose();
            bubbles.Dispose();
            base.Dispose();
        }
    }
}
