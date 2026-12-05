using System;
using System.Collections.Generic;

namespace Savers
{
    /// <summary>
    /// An Indo-Pacific reef tank: a pair of clownfish in their anemone, tangs patrolling the
    /// open water, firefish hovering by the rock, a copperband picking over it and a school of
    /// green chromis. Clear blue water under strong light.
    /// </summary>
    internal sealed class ReefScene : TankScene
    {
        readonly Reef reef;
        Shader tentacleShader, tentacleDepth;
        Mesh tentacles;

        public ReefScene(SceneContext context) : this(context, new Reef(4242)) { }

        ReefScene(SceneContext context, Reef reef) : base(context, ReefSpecies.All(), reef, () => new AquaScene(context, true))
        {
            this.reef = reef;
            Stock(context.Settings["Fish"]);
        }

        protected override void Populate(int count)
        {
            List<int> plan = new List<int>();
            plan.Add(ReefSpecies.ClownIndex);
            plan.Add(ReefSpecies.ClownIndex);
            if (count >= 3) plan.Add(ReefSpecies.BlueTangIndex);
            if (count >= 4) plan.Add(ReefSpecies.YellowTangIndex);
            if (count >= 6) plan.Add(ReefSpecies.FirefishIndex);
            if (count >= 9) plan.Add(ReefSpecies.CopperbandIndex);
            if (count >= 18) plan.Add(ReefSpecies.BlueTangIndex);
            if (count >= 22) plan.Add(ReefSpecies.FirefishIndex);
            int rest = count - plan.Count;
            int[] singles = { ReefSpecies.FirefishIndex, ReefSpecies.CopperbandIndex };
            if (rest > 0 && rest < 3)
            {
                for (int i = 0; i < rest; i++) plan.Add(singles[i]);
                rest = 0;
            }
            foreach (int k in plan) Spawn(k, -1);
            // Green chromis: one school, or two if there are many.
            int schools = rest > 14 ? 2 : 1;
            for (int s = 0; s < schools && rest > 0; s++)
            {
                int members = s == schools - 1 ? rest : rest / 2;
                SpawnSchool(ReefSpecies.ChromisIndex, s, members, 0.25f);
                rest -= members;
            }
        }

        protected override Vec3 PickGoal(Fish f)
        {
            switch (f.KindIndex)
            {
                case ReefSpecies.ClownIndex:
                    // Clownfish never stray far from their anemone.
                    return reef.Anemone + new Vec3(Range(-0.22f, 0.22f), Range(0.07f, 0.3f), Range(-0.18f, 0.2f));
                case ReefSpecies.FirefishIndex:
                    // Firefish hover low, close to the rock they shelter under.
                    for (int i = 0; i < 20; i++)
                    {
                        Obstacle o = reef.Obstacles[random.Next(Math.Min(6, reef.Obstacles.Count))];
                        Vec3 p = new Vec3(o.Centre.X + Range(-0.5f, 0.5f), 0, o.Centre.Z + o.Radius * 0.8f + Range(0.05f, 0.3f));
                        p.Y = reef.FloorHeight(p.X, p.Z) + Range(0.08f, 0.22f);
                        if (Clear(p, 0.05f)) return p;
                    }
                    break;
                case ReefSpecies.CopperbandIndex:
                    // Copperbands pick along the rockwork.
                    for (int i = 0; i < 20; i++)
                    {
                        Obstacle o = reef.Obstacles[random.Next(reef.Obstacles.Count)];
                        Vec3 dir = new Vec3(Range(-1, 1), Range(-0.2f, 0.7f), Range(0.2f, 1)).Normalized;
                        Vec3 p = o.Centre + dir * (o.Radius + Range(0.08f, 0.2f));
                        if (p.Z < ZMax && p.Z > ZMin - 0.3f && p.Y < YMax && Clear(p, 0.05f)) return p;
                    }
                    break;
                case ReefSpecies.ChromisIndex:
                    return new Vec3(Range(-1.6f, 1.6f), Range(0.45f, 0.95f), Range(-0.95f, 0.05f));
            }
            // Tangs patrol the open water, often right across and out of view.
            return OpenWater();
        }

        /// <summary>Only the clownfish go into the anemone; it stings anything else.</summary>
        protected override void Avoid(Fish f, ref Vec3 desired)
        {
            if (f.KindIndex == ReefSpecies.ClownIndex) return;
            Vec3 d = f.Pos - (reef.Anemone + new Vec3(0, 0.05f, 0));
            float clearance = d.Length - reef.AnemoneRadius;
            if (clearance < 0.2f) desired += d.Normalized * (0.2f - clearance) * 12;
        }

        protected override string SceneryFragment { get { return ReefShaders.StaticFragment; } }

        protected override void SetupExtras()
        {
            tentacleShader = new Shader("tentacles", ReefShaders.TentacleVertex, ReefShaders.TentacleFragment);
            tentacleDepth = new Shader("tentacles depth", ReefShaders.TentacleVertex, TankShaders.DepthFragment);
            uint[] indices;
            float[] tentacle = Reef.TentacleMesh(out indices);
            tentacles = new Mesh(tentacle, Reef.TentacleLayout, indices);
            tentacles.SetInstances(reef.Tentacles, Reef.TentacleInstanceLayout);
        }

        protected override void DrawExtras(Mat4 viewProj, bool depthOnly)
        {
            Shader s = depthOnly ? tentacleDepth : tentacleShader;
            s.Use();
            if (!depthOnly) Lighting(s);
            s.Set("uViewProj", viewProj);
            s.Set("uTime", Time);
            tentacles.Draw(reef.TentacleCount);
        }

        protected override void TeardownExtras()
        {
            if (tentacles != null) tentacles.Dispose();
            if (tentacleShader != null) GL.DeleteProgram(tentacleShader.Id);
            if (tentacleDepth != null) GL.DeleteProgram(tentacleDepth.Id);
        }
    }
}
