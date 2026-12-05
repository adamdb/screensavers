using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace Savers
{
    /// <summary>
    /// A ride-on mower works across the screen in stripes, turning whatever was there (the
    /// desktop, at first) into a striped lawn. The lawn then grows back shaggy, and the
    /// mower comes round again the other way.
    /// </summary>
    internal sealed class MowerScene : Scene
    {
        enum Stage { Mowing, Admiring, Regrowing }

        const int Angles = 72;                       // sprite headings, 5 degrees apart
        const float AdmireSeconds = 3f;

        readonly Surface ground;                     // the lawn (or desktop) with nothing on it
        readonly Surface[] tiles = new Surface[MowerArt.Lawns];
        readonly Surface[] mowerCells = new Surface[Angles];
        readonly Random random;
        readonly float unit, speedPx;
        readonly int lane, grain, cellPx;

        Stage stage;
        float stageTime, clock;

        // Mowing: lanes run along u; v counts across them. Pass 0 has horizontal stripes.
        int orientation, laneIndex, laneCount, laneDir;
        float u, turnAngle, turnU, alongLength, acrossLength, clipDebt;
        bool turning;
        Rectangle mowerLast;
        bool mowerHasLast;

        // Clippings thrown from the chute.
        sealed class Clip
        {
            public bool Alive, HasLast;
            public float X, Y, Vx, Vy, Age, Life;
            public int Size, Colour;
            public Rectangle Last;
        }
        readonly Clip[] clips = new Clip[600];

        // Regrowth: each small square of lawn grows in two steps, at its own time.
        float[] eventTime;
        int[] eventCell;
        byte[] eventKind;
        int eventNext, gridX, gridY;

        public MowerScene(SceneContext context) : base(context.Width, context.Height)
        {
            random = new Random(context.Seed);

            // About eleven stripes down the screen (six in the little preview). Sizes nest
            // so every boundary lands on whole pixels: a stripe is three "thirds", a third
            // is four regrowth squares, and a lawn tile is eight thirds across.
            int lanes = context.Small ? 6 : 11;
            int third = Math.Max(4, 4 * (int)Math.Round(Height / (lanes * 12.0)));
            lane = third * 3;
            grain = third / 4;
            unit = lane / MowerArt.DeckWidth;
            speedPx = lane * (0.8f + 0.3f * context.Settings["Speed"]);
            cellPx = (int)Math.Ceiling(MowerArt.Cell * unit);

            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = MowerArt.Tile(i, third * 8, unit, context.Seed + 101 * i);

            if (context.Desktop != null && context.Desktop.Width == Width && context.Desktop.Height == Height)
            {
                ground = context.Desktop;
            }
            else
            {
                if (context.Desktop != null) context.Desktop.Dispose();
                ground = new Surface(Width, Height);
                FillFromTile(ground, ground.Bounds, tiles[MowerArt.Shaggy]);
            }
            ground.CopyTo(Back, ground.Bounds);

            for (int i = 0; i < clips.Length; i++) clips[i] = new Clip();
            StartPass(0);
        }

        // ------------------------------------------------------------- per frame

        protected override void Update(float dt)
        {
            clock += dt;
            stageTime += dt;

            // Lift off last frame's sprites.
            if (mowerHasLast) Restore(ground, mowerLast);
            foreach (Clip c in clips)
                if (c.HasLast) Restore(ground, c.Last);

            switch (stage)
            {
                case Stage.Mowing:
                    Drive(dt);
                    break;
                case Stage.Admiring:
                    if (stageTime >= AdmireSeconds) PlanRegrowth();
                    break;
                case Stage.Regrowing:
                    Regrow();
                    break;
            }

            MoveClips(dt);
            if (stage == Stage.Mowing) DrawMower();
            else Gone(ref mowerLast, ref mowerHasLast);
        }

        // ------------------------------------------------------------------ mowing

        void StartPass(int newOrientation)
        {
            orientation = newOrientation;
            alongLength = orientation == 0 ? Width : Height;
            acrossLength = orientation == 0 ? Height : Width;
            laneCount = (int)Math.Ceiling(acrossLength / lane);
            laneIndex = 0;
            laneDir = 1;
            u = -MowerArt.Reach * unit;
            turning = false;
            stage = Stage.Mowing;
            stageTime = 0;
        }

        float LaneCentre { get { return laneIndex * lane + lane / 2f; } }

        void Drive(float dt)
        {
            float step = speedPx * dt;
            if (turning)
            {
                // A U-turn just past the edge, onto the next stripe.
                turnAngle += step / (lane / 2f);
                if (turnAngle >= Math.PI)
                {
                    turning = false;
                    laneIndex++;
                    laneDir = -laneDir;
                    u = turnU;
                }
                return;
            }

            float front = MowerArt.DeckFront * unit;
            float before = u + laneDir * front;
            u += laneDir * step;
            float after = u + laneDir * front;
            Cut(before, after, dt);

            // Turn far enough out that the deck starts the next stripe beyond the edge too.
            float margin = (MowerArt.DeckFront + 2) * unit;
            float turnAt = laneDir > 0 ? alongLength + margin : -margin;
            bool last = laneIndex >= laneCount - 1;
            if (!last && (laneDir > 0 ? u >= turnAt : u <= turnAt))
            {
                turning = true;
                turnAngle = 0;
                turnU = turnAt;
                u = turnAt;
            }
            float gone = MowerArt.Reach * unit;
            if (last && (laneDir > 0 ? u > alongLength + gone : u < -gone))
            {
                stage = Stage.Admiring;
                stageTime = 0;
            }
        }

        /// <summary>Mows the stretch of the current stripe the deck passed over, throwing clippings.</summary>
        void Cut(float from, float to, float dt)
        {
            float a = Math.Max(0, Math.Min(from, to)), b = Math.Min(alongLength, Math.Max(from, to));
            if (b <= a) return;
            int va = laneIndex * lane, vb = (int)Math.Min(acrossLength, va + lane);
            int ua = (int)Math.Floor(a), ub = (int)Math.Ceiling(b);
            Rectangle r = orientation == 0 ? new Rectangle(ua, va, ub - ua, vb - va) : new Rectangle(va, ua, vb - va, ub - ua);

            // Clippings take their colour from what is about to be cut.
            clipDebt += dt * 110 * speedPx / (lane * 2.3f);
            while (clipDebt >= 1)
            {
                clipDebt -= 1;
                float su = to + laneDir * Paint.Range(random, -2, 6) * unit, sv = Paint.Range(random, va, vb);
                int colour = orientation == 0 ? ground.Pixel((int)su, (int)sv) : ground.Pixel((int)sv, (int)su);
                ThrowClip(colour);
            }

            FillFromTile(ground, r, tiles[laneDir > 0 ? MowerArt.Light : MowerArt.Dark]);
            ground.CopyTo(Back, r);
            Dirty.Add(r);
        }

        /// <summary>Where the mower is, in screen pixels, and which way it points (screen vector).</summary>
        void Pose(out float x, out float y, out float hx, out float hy)
        {
            float pu, pv, hu, hv;
            if (turning)
            {
                float r = lane / 2f;
                pu = turnU + laneDir * r * (float)Math.Sin(turnAngle);
                pv = LaneCentre + r - r * (float)Math.Cos(turnAngle);
                hu = laneDir * (float)Math.Cos(turnAngle);
                hv = (float)Math.Sin(turnAngle);
            }
            else
            {
                pu = u;
                pv = LaneCentre;
                hu = laneDir;
                hv = 0;
            }
            if (orientation == 0) { x = pu; y = pv; hx = hu; hy = hv; }
            else { x = pv; y = pu; hx = hv; hy = hu; }
        }

        void DrawMower()
        {
            float x, y, hx, hy;
            Pose(out x, out y, out hx, out hy);
            double degrees = Math.Atan2(hy, hx) * 180 / Math.PI;
            int index = ((int)Math.Round(degrees / (360.0 / Angles)) % Angles + Angles) % Angles;
            Surface cell = MowerCell(index);

            // A little engine shake.
            float shake = 0.45f * unit;
            x += shake * (float)Math.Sin(clock * 113);
            y += shake * (float)Math.Cos(clock * 97);
            Rectangle now = new Rectangle((int)Math.Round(x - cellPx / 2f), (int)Math.Round(y - cellPx / 2f), cellPx, cellPx);
            Blend(cell, now.X, now.Y);
            Moved(ref mowerLast, ref mowerHasLast, now);
        }

        /// <summary>The mower drawn at one heading, made the first time it is needed.</summary>
        Surface MowerCell(int index)
        {
            if (mowerCells[index] != null) return mowerCells[index];
            Surface cell = new Surface(cellPx, cellPx);
            using (Bitmap bitmap = cell.Wrap(PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.TranslateTransform(cellPx / 2f, cellPx / 2f);
                g.ScaleTransform(unit, unit);
                MowerArt.DrawMower(g, index * 360f / Angles);
            }
            mowerCells[index] = cell;
            return cell;
        }

        // --------------------------------------------------------------- clippings

        void ThrowClip(int colour)
        {
            foreach (Clip c in clips)
            {
                if (c.Alive) continue;
                float x, y, hx, hy;
                Pose(out x, out y, out hx, out hy);
                float rx = -hy, ry = hx;  // the mower's right-hand side
                c.Alive = true;
                c.X = x + hx * MowerArt.ChuteAhead * unit + rx * MowerArt.ChuteOut * unit;
                c.Y = y + hy * MowerArt.ChuteAhead * unit + ry * MowerArt.ChuteOut * unit;
                float out1 = Paint.Range(random, 2.2f, 4.6f) * lane, along = Paint.Range(random, -0.7f, 0.4f) * lane;
                c.Vx = rx * out1 + hx * along;
                c.Vy = ry * out1 + hy * along;
                c.Age = 0;
                c.Life = Paint.Range(random, 0.35f, 0.8f);
                c.Size = Math.Max(1, (int)Math.Round(Paint.Range(random, 0.035f, 0.075f) * lane));
                float shade = Paint.Range(random, -0.12f, 0.12f);
                c.Colour = shade < 0 ? Paint.Mix(colour, 0x000000, -shade) : Paint.Mix(colour, 0xFFFFFF, shade);
                return;
            }
        }

        void MoveClips(float dt)
        {
            float drag = (float)Math.Exp(-3.5 * dt);
            foreach (Clip c in clips)
            {
                if (!c.Alive)
                {
                    Gone(ref c.Last, ref c.HasLast);
                    continue;
                }
                c.Age += dt;
                if (c.Age >= c.Life)
                {
                    c.Alive = false;
                    Gone(ref c.Last, ref c.HasLast);
                    continue;
                }
                c.Vx *= drag;
                c.Vy *= drag;
                c.X += c.Vx * dt;
                c.Y += c.Vy * dt;
                float left = (c.Life - c.Age) / c.Life;
                int size = Math.Max(1, (int)Math.Round(c.Size * Math.Min(1f, left / 0.3f)));
                Rectangle now = new Rectangle((int)(c.X - size / 2f), (int)(c.Y - size / 2f), size, size);
                Back.Fill(now, c.Colour);
                Moved(ref c.Last, ref c.HasLast, now);
            }
        }

        // ---------------------------------------------------------------- regrowth

        void PlanRegrowth()
        {
            gridX = (Width + grain - 1) / grain;
            gridY = (Height + grain - 1) / grain;
            int cells = gridX * gridY;

            // Grass comes back in patches: a coarse random field decides which parts first.
            const int coarse = 6;
            float[,] field = new float[coarse + 1, coarse + 1];
            for (int i = 0; i <= coarse; i++)
                for (int j = 0; j <= coarse; j++)
                    field[i, j] = (float)random.NextDouble();

            eventTime = new float[cells * 2];
            eventCell = new int[cells * 2];
            eventKind = new byte[cells * 2];
            for (int c = 0; c < cells; c++)
            {
                float fx = (c % gridX) / (float)gridX * coarse, fy = (c / gridX) / (float)gridY * coarse;
                int ix = (int)fx, iy = (int)fy;
                float n = Paint.Lerp(Paint.Lerp(field[ix, iy], field[ix + 1, iy], fx - ix),
                                     Paint.Lerp(field[ix, iy + 1], field[ix + 1, iy + 1], fx - ix), fy - iy);
                float first = 0.3f + 8f * n + Paint.Range(random, 0, 1.6f);
                eventTime[2 * c] = first;
                eventCell[2 * c] = c;
                eventKind[2 * c] = MowerArt.Growing;
                eventTime[2 * c + 1] = first + Paint.Range(random, 1.2f, 2.8f);
                eventCell[2 * c + 1] = c;
                eventKind[2 * c + 1] = MowerArt.Shaggy;
            }
            int[] order = new int[cells * 2];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            float[] keys = (float[])eventTime.Clone();
            Array.Sort(keys, order);
            int[] cellSorted = new int[order.Length];
            byte[] kindSorted = new byte[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                cellSorted[i] = eventCell[order[i]];
                kindSorted[i] = eventKind[order[i]];
            }
            eventTime = keys;
            eventCell = cellSorted;
            eventKind = kindSorted;
            eventNext = 0;
            stage = Stage.Regrowing;
            stageTime = 0;
        }

        void Regrow()
        {
            while (eventNext < eventTime.Length && eventTime[eventNext] <= stageTime)
            {
                int c = eventCell[eventNext];
                Rectangle r = Rectangle.Intersect(new Rectangle((c % gridX) * grain, (c / gridX) * grain, grain, grain), Back.Bounds);
                FillFromTile(ground, r, tiles[eventKind[eventNext]]);
                ground.CopyTo(Back, r);
                Dirty.Add(r);
                eventNext++;
            }
            if (eventNext >= eventTime.Length && stageTime > eventTime[eventTime.Length - 1] + 1.5f)
                StartPass(1 - orientation);
        }

        /// <summary>Covers a rectangle with a tile, aligned to the screen so neighbouring fills meet seamlessly.</summary>
        static void FillFromTile(Surface target, Rectangle r, Surface tile)
        {
            int size = tile.Width;
            for (int y = r.Top; y < r.Bottom; )
            {
                int ty = ((y % size) + size) % size, h = Math.Min(size - ty, r.Bottom - y);
                for (int x = r.Left; x < r.Right; )
                {
                    int tx = ((x % size) + size) % size, w = Math.Min(size - tx, r.Right - x);
                    Native.BitBlt(target.Dc, x, y, w, h, tile.Dc, tx, ty, Native.SRCCOPY);
                    x += w;
                }
                y += h;
            }
        }

        public override void Dispose()
        {
            ground.Dispose();
            foreach (Surface tile in tiles) tile.Dispose();
            foreach (Surface cell in mowerCells) if (cell != null) cell.Dispose();
            base.Dispose();
        }
    }
}
