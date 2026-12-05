using System;
using System.Collections.Generic;

namespace Savers
{
    /// <summary>
    /// A Rio Negro blackwater tank: cardinal and rummy-nose tetras schooling in the open,
    /// angelfish and discus holding station by the wood, corydoras rooting over the sand
    /// and dashing up for air, and hatchetfish just under the floating plants. The water is
    /// stained the colour of tea by fallen leaves.
    /// </summary>
    internal sealed class RiverScene : TankScene
    {
        readonly River river;

        public RiverScene(SceneContext context) : this(context, new River(5151)) { }

        RiverScene(SceneContext context, River river) : base(context, RiverSpecies.All(), river, () => new AquaScene(context, false))
        {
            this.river = river;
            Surface = River.Surface;
            SunColor = new Vec3(2.4f, 2.35f, 2.25f);
            Absorb = new Vec3(0.14f, 0.24f, 0.5f);        // tannins take the blue first
            Deep = new Vec3(0.005f, 0.0045f, 0.002f);
            Shallow = new Vec3(0.06f, 0.052f, 0.022f);
            HazeStart = 1.9f; Haze = 0.8f;
            Scatter = 0.026f;
            Exposure = 1.1f;
            Stock(context.Settings["Fish"]);
        }

        protected override void Populate(int count)
        {
            // Tetras are tiny and live in big schools, so most of the fish are tetras.
            int angels = count >= 36 ? 3 : count >= 16 ? 2 : 1;
            int discus = count >= 30 ? 3 : count >= 20 ? 2 : count >= 10 ? 1 : 0;
            int corys = count >= 40 ? 6 : count >= 24 ? 5 : count >= 12 ? 4 : count >= 8 ? 3 : 0;
            int hatchets = count >= 34 ? 5 : count >= 22 ? 4 : 0;
            for (int i = 0; i < angels; i++) Spawn(RiverSpecies.AngelfishIndex, -1);
            for (int i = 0; i < discus; i++) Spawn(RiverSpecies.DiscusIndex, -1);
            for (int i = 0; i < corys; i++) Spawn(RiverSpecies.CorydorasIndex, -1);
            int school = 0;
            if (hatchets > 0) SpawnSchool(RiverSpecies.HatchetfishIndex, school++, hatchets, 0.12f);
            int rest = count - angels - discus - corys - hatchets;
            int rummies = rest >= 16 ? rest / 3 : 0;
            if (rummies > 0) SpawnSchool(RiverSpecies.RummyNoseIndex, school++, rummies, 0.15f);
            if (rest - rummies > 0) SpawnSchool(RiverSpecies.CardinalIndex, school++, rest - rummies, 0.18f);
        }

        protected override Vec3 PickGoal(Fish f)
        {
            float floor;
            switch (f.KindIndex)
            {
                case RiverSpecies.CardinalIndex:
                    // Cardinals keep to the lower middle, out in front of the plants.
                    return Open(-1.3f, 1.3f, 0.18f, 0.55f, -1.0f, 0.05f);
                case RiverSpecies.RummyNoseIndex:
                    return Open(-1.6f, 1.6f, 0.3f, 0.8f, -1.1f, 0.1f);
                case RiverSpecies.AngelfishIndex:
                    // Angelfish hang among the branches, high up, nose to the wood.
                    if (random.NextDouble() < 0.75) return NearWood(0.4f, 0.98f);
                    return Open(-1.4f, 1.4f, 0.45f, 0.95f, -1.0f, -0.1f);
                case RiverSpecies.DiscusIndex:
                    // Discus stay low and close to cover.
                    return NearWood(0.18f, 0.6f);
                case RiverSpecies.CorydorasIndex:
                    // Now and then a corydoras darts up for a gulp of air.
                    if (random.NextDouble() < 0.05) return new Vec3(f.Pos.X + Range(-0.2f, 0.2f), Surface - 0.04f, Clamp(f.Pos.Z + Range(-0.1f, 0.1f), -1.1f, 0.2f));
                    float x = Clamp(f.Pos.X + Range(-0.5f, 0.5f), -1.5f, 1.5f), z = Clamp(f.Pos.Z + Range(-0.35f, 0.35f), -0.95f, 0.2f);
                    floor = river.FloorHeight(x, z);
                    return new Vec3(x, floor + 0.03f, z);
                case RiverSpecies.HatchetfishIndex:
                    return new Vec3(Range(-1.8f, 1.8f), Surface - Range(0.05f, 0.08f), Range(-1.6f, -0.7f));
            }
            return OpenWater();
        }

        Vec3 Open(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Vec3 p = Vec3.Zero;
            for (int i = 0; i < 20; i++)
            {
                p = new Vec3(Range(x0, x1), Range(y0, y1), Range(z0, z1));
                if (Clear(p, 0.08f)) break;
            }
            return p;
        }

        Vec3 NearWood(float y0, float y1)
        {
            Vec3 p = Vec3.Zero;
            for (int i = 0; i < 30; i++)
            {
                Vec3 w = river.Wood[random.Next(river.Wood.Count)];
                p = w + new Vec3(Range(-0.25f, 0.25f), Range(-0.1f, 0.2f), Range(0.12f, 0.35f));
                if (p.Y >= y0 && p.Y <= y1 && p.Z < ZMax && Clear(p, 0.1f)) return p;
            }
            return Open(-1.2f, 1.2f, y0, y1, -1.0f, 0f);
        }

        protected override string SceneryFragment { get { return RiverShaders.StaticFragment; } }
    }
}
