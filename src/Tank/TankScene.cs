using System;
using System.Collections.Generic;

namespace Savers
{
    /// <summary>
    /// A tank drawn in 3D with OpenGL: fish that keep to their species' habits, in water lit
    /// from above with caustics, shadows and light shafts. A subclass supplies the habitat:
    /// its species, scenery, water colour and where each kind of fish likes to be.
    /// World units are about half a metre; y is up and the camera looks toward -z.
    /// </summary>
    internal abstract class TankScene : GlScene
    {
        // ------------------------------------------------------------ the habitat

        protected float Surface = 1.25f;
        protected Vec3 SunDir = new Vec3(-0.32f, 1f, 0.42f).Normalized;
        protected Vec3 SunColor = new Vec3(2.7f, 2.85f, 3.0f);
        protected Vec3 Absorb = new Vec3(0.32f, 0.1f, 0.08f);       // per world unit, red first
        protected Vec3 Deep = new Vec3(0.0015f, 0.011f, 0.03f);     // the water looking down
        protected Vec3 Shallow = new Vec3(0.012f, 0.085f, 0.17f);   // and looking up
        protected float CausticScale = 1.1f, Scatter = 0.028f, Exposure = 1.05f;
        protected float HazeStart = 2.6f, Haze = 0.55f;               // murk beyond a distance
        protected float XMin = -2.3f, XMax = 2.3f, YMax = 1.02f, ZMin = -1.25f, ZMax = 0.3f;

        protected sealed class Fish
        {
            public int KindIndex;
            public Kind Kind;
            public Vec3 Pos, Fwd;
            public float Speed, TargetSpeed, Size;
            public Vec3 Goal;
            public float GoalTime, Hover;
            public float Phase, FinPhase, Bend, Roll;
            public int School = -1;
            public bool Leader;
            public float Length { get { return Kind.Length * Size; } }
        }

        protected readonly Kind[] kinds;
        protected readonly Scenery scenery;
        protected readonly List<Fish> fish = new List<Fish>();
        protected readonly Random random;
        readonly float pace;
        readonly bool showcase, small;
        readonly int showcaseAngle;
        readonly int skip; // developer switch for measuring: 1 shafts, 2 bloom, 4 shadows, 8 multisampling, 16 scenery, 32 fish, 64 composite
        float time;

        protected TankScene(SceneContext context, Kind[] kinds, Scenery scenery, Func<Scene> makeFallback) : base(context, makeFallback)
        {
            this.kinds = kinds;
            this.scenery = scenery;
            random = new Random(context.Seed);
            small = context.Small;
            pace = 0.5f + 0.1f * context.Settings["Speed"];
            showcase = context.Settings.Extra("Showcase", 0) != 0;
            showcaseAngle = context.Settings.Extra("Angle", 20);
            time = context.Settings.Extra("Start", 0);
            skip = context.Settings.Extra("Skip", 0);
        }

        protected float Time { get { return time; } }

        /// <summary>Puts the fish in. Subclasses call this at the end of their constructor.</summary>
        protected void Stock(int count)
        {
            if (showcase) Showcase();
            else Populate(count);
        }

        /// <summary>Chooses the fish for a tank of <paramref name="count"/>, using <see cref="Spawn"/>.</summary>
        protected abstract void Populate(int count);

        /// <summary>Where a fish heads next: each species has its own part of the tank.</summary>
        protected abstract Vec3 PickGoal(Fish f);

        /// <summary>Anything else a fish should keep away from.</summary>
        protected virtual void Avoid(Fish f, ref Vec3 desired) { }

        protected Fish Spawn(int kindIndex, int school)
        {
            Fish f = new Fish();
            f.KindIndex = kindIndex;
            f.Kind = kinds[kindIndex];
            f.School = school;
            f.Size = Range(0.85f, 1.12f);
            f.Phase = Range(0, 6.28f);
            f.FinPhase = Range(0, 6.28f);
            for (int tries = 0; tries < 40; tries++)
            {
                f.Pos = PickGoal(f);
                if (Clear(f.Pos, f.Length, 0.02f)) break;
            }
            double a = random.NextDouble() * Math.PI * 2;
            f.Fwd = new Vec3((float)Math.Cos(a), 0, (float)Math.Sin(a) * 0.5f).Normalized;
            NewGoal(f);
            f.Speed = f.TargetSpeed;
            fish.Add(f);
            return f;
        }

        /// <summary>A school of one species, its first fish leading.</summary>
        protected void SpawnSchool(int kindIndex, int school, int members, float spread)
        {
            Fish leader = null;
            for (int i = 0; i < members; i++)
            {
                Fish f = Spawn(kindIndex, school);
                if (leader == null)
                {
                    leader = f;
                    f.Leader = true;
                }
                else
                {
                    f.Pos = leader.Pos + new Vec3(Range(-spread, spread), Range(-spread * 0.5f, spread * 0.5f), Range(-spread * 0.8f, spread * 0.8f));
                    f.Fwd = leader.Fwd;
                }
            }
        }

        void Showcase()
        {
            for (int i = 0; i < kinds.Length; i++)
            {
                Fish f = new Fish();
                f.KindIndex = i;
                f.Kind = kinds[i];
                f.Size = 1;
                f.Pos = new Vec3(-0.42f + (i % 3) * 0.42f, 0.78f - (i / 3) * 0.36f, 0);
                double a = showcaseAngle * Math.PI / 180;
                f.Fwd = new Vec3((float)Math.Cos(a), 0, (float)Math.Sin(a));
                f.Speed = 0.4f * f.Kind.Cruise * f.Kind.Length;
                fish.Add(f);
            }
        }

        protected float Range(float lo, float hi) { return lo + (float)random.NextDouble() * (hi - lo); }

        /// <summary>Whether a point is out of the scenery and at least <paramref name="above"/> over the floor.</summary>
        protected bool Clear(Vec3 p, float margin, float above)
        {
            foreach (Obstacle o in scenery.Obstacles)
                if ((p - o.Centre).Length < o.Radius + margin) return false;
            return p.Y > scenery.FloorHeight(p.X, p.Z) + above;
        }

        protected bool Clear(Vec3 p, float margin) { return Clear(p, margin, 0.08f); }

        /// <summary>Anywhere in the open water of the tank.</summary>
        protected Vec3 OpenWater()
        {
            return new Vec3(Range(XMin + 0.1f, XMax - 0.1f), Range(0.3f, 0.92f), Range(-1.0f, 0.2f));
        }

        void NewGoal(Fish f)
        {
            f.Goal = PickGoal(f);
            f.GoalTime = Range(f.Kind.GoalMin, f.Kind.GoalMax);
            float cruise = f.Kind.Cruise * f.Length;
            float burst = random.NextDouble() < 0.12 ? 1.8f : 1;
            f.TargetSpeed = cruise * Range(0.6f, 1.15f) * burst;
        }

        // ------------------------------------------------------------ behaviour

        protected override void Simulate(float dt)
        {
            time += dt;
            if (showcase)
            {
                foreach (Fish f in fish)
                {
                    f.Phase += dt * 6.2831853f * f.Kind.Beat * 0.6f;
                    f.FinPhase += dt * 6.2831853f * 1.6f;
                }
                return;
            }
            float step = dt * pace;
            foreach (Fish f in fish) Steer(f, step);
        }

        void Steer(Fish f, float dt)
        {
            Kind k = f.Kind;
            float length = f.Length;
            Vec3 desired;
            Fish leader = null;
            if (f.School >= 0 && !f.Leader)
            {
                // A school: keep together, match heading, don't crowd.
                Vec3 centre = Vec3.Zero, heading = Vec3.Zero, apart = Vec3.Zero;
                int n = 0;
                float reach = Math.Max(0.7f, length * 8);
                foreach (Fish o in fish)
                {
                    if (o == f || o.School != f.School) continue;
                    if (o.Leader) leader = o;
                    Vec3 d = f.Pos - o.Pos;
                    float dist = d.Length;
                    if (dist > reach) continue;
                    centre += o.Pos;
                    heading += o.Fwd;
                    n++;
                    if (dist < length * 1.4f) apart += d.Normalized * ((length * 1.4f - dist) / (length * 1.4f));
                }
                desired = f.Fwd;
                if (n > 0) desired = (centre / n - f.Pos) * 1.2f + heading.Normalized * 1.1f + apart * 2.5f;
                if (leader != null) desired += (leader.Goal - f.Pos).Normalized * 0.35f;
                f.TargetSpeed = leader != null ? leader.Speed * Range(0.95f, 1.12f) : f.TargetSpeed;
            }
            else
            {
                Vec3 toGoal = f.Goal - f.Pos;
                float dist = toGoal.Length;
                f.GoalTime -= dt;
                if (f.Hover > 0)
                {
                    f.Hover -= dt;
                    if (f.Hover <= 0) NewGoal(f);
                }
                else if (dist < length * 1.2f || f.GoalTime <= 0)
                {
                    if (k.Hovers && dist < length * 2) f.Hover = Range(1, k.HoverMax);
                    else NewGoal(f);
                }
                desired = dist > 1e-4f ? toGoal / dist : f.Fwd;
                if (f.Hover > 0) desired = f.Fwd + toGoal * 2;
            }

            // Stay out of the scenery and off the floor.
            foreach (Obstacle o in scenery.Obstacles)
            {
                Vec3 d = f.Pos - o.Centre;
                float clearance = d.Length - o.Radius;
                float reach = 0.18f + length;
                if (clearance < reach) desired += d.Normalized * ((reach - clearance) / reach) * 3.5f;
            }
            Avoid(f, ref desired);
            float floor = scenery.FloorHeight(f.Pos.X, f.Pos.Z) + (k.Clearance >= 0 ? k.Clearance : 0.06f + length * 0.3f);
            float lift = k.Clearance >= 0 ? 0.004f : 0.1f;   // bottom dwellers stay right down on it
            if (f.Pos.Y < floor + lift) desired.Y += (floor + lift - f.Pos.Y) * 12;
            // Other fish: a little personal space, more from other species.
            foreach (Fish o in fish)
            {
                if (o == f) continue;
                Vec3 d = f.Pos - o.Pos;
                float dist = d.Length;
                float room = (length + o.Length) * (o.School == f.School && f.School >= 0 ? 0.45f : 0.75f);
                if (dist < room && dist > 1e-5f) desired += d / dist * ((room - dist) / room) * 2.5f;
            }
            // The tank walls, the front glass and the surface.
            float ceiling = k.Ceiling >= 0 ? k.Ceiling : YMax;
            if (f.Pos.X < XMin) desired.X += (XMin - f.Pos.X) * 6;
            if (f.Pos.X > XMax) desired.X -= (f.Pos.X - XMax) * 6;
            if (f.Pos.Y > ceiling) desired.Y -= (f.Pos.Y - ceiling) * 8;
            if (f.Pos.Z > ZMax) desired.Z -= (f.Pos.Z - ZMax) * 8;
            if (f.Pos.Z < ZMin - 0.4f) desired.Z += (ZMin - 0.4f - f.Pos.Z) * 6;

            // Fish swim mostly level.
            Vec3 want = desired.Normalized;
            if (want.LengthSquared < 0.5f) want = f.Fwd;
            want.Y = Math.Max(-k.MaxPitch, Math.Min(k.MaxPitch, want.Y));
            want = want.Normalized;

            Vec3 before = f.Fwd;
            float cos = Math.Max(-1, Math.Min(1, Vec3.Dot(f.Fwd, want)));
            float angle = (float)Math.Acos(cos);
            float turn = k.TurnRate * dt * (f.Hover > 0 ? 0.6f : 1);
            if (angle > 1e-4f)
            {
                Vec3 perp = (want - f.Fwd * cos);
                if (perp.LengthSquared < 1e-8f) perp = Vec3.Cross(f.Fwd, Vec3.Up);
                perp = perp.Normalized;
                float a = Math.Min(angle, turn);
                f.Fwd = (f.Fwd * (float)Math.Cos(a) + perp * (float)Math.Sin(a)).Normalized;
            }
            Vec3 side = Vec3.Cross(before, Vec3.Up).Normalized;
            float yawRate = dt > 0 ? Vec3.Dot(f.Fwd - before, side) / dt : 0;
            f.Bend += (Clamp(yawRate * 0.12f, -0.35f, 0.35f) - f.Bend) * Math.Min(1, dt * 5);
            f.Roll += (Clamp(-yawRate * 0.08f, -0.3f, 0.3f) - f.Roll) * Math.Min(1, dt * 3);

            float target = f.Hover > 0 ? k.Cruise * length * 0.08f : f.TargetSpeed;
            f.Speed += (target - f.Speed) * Math.Min(1, dt * 1.5f);
            f.Pos += f.Fwd * (f.Speed * dt);

            float effort = f.Speed / (k.Cruise * length);
            f.Phase += dt * 6.2831853f * k.Beat * (0.3f + 0.7f * Math.Min(1.6f, effort)) + Math.Abs(yawRate) * dt * 2;
            f.FinPhase += dt * 6.2831853f * (f.Hover > 0 ? 2.8f : 1.5f);
        }

        protected static float Clamp(float x, float lo, float hi) { return Math.Max(lo, Math.Min(hi, x)); }

        // ---------------------------------------------------------- GPU objects

        /// <summary>The fragment shader for the scenery parts, which picks its look from uMaterial.</summary>
        protected abstract string SceneryFragment { get; }

        /// <summary>Anything drawn apart from the scenery parts and fish, such as instanced tentacles or leaves.</summary>
        protected virtual void SetupExtras() { }
        protected virtual void DrawExtras(Mat4 viewProj, bool depthOnly) { }
        protected virtual void TeardownExtras() { }

        Shader staticShader, staticDepth, bodyShader, finShader, eyeShader, fishDepth;
        Shader snowShader, backgroundShader, causticShader, raysShader, downShader, upShader, compositeShader;
        readonly List<Mesh> partMeshes = new List<Mesh>();
        Mesh snow;
        Mesh[] bodies, finMeshes, eyes;
        uint[] skins;
        uint emptyVao;
        Target shadowMap, caustics, scene, resolved, rays;
        Target[] bloom;
        int builtWidth, builtHeight, samples;
        const int ShadowSize = 2048, CausticSize = 512, SnowCount = 700;

        protected override void Setup()
        {
            string[] staticAttributes = { "aPos", "aNormal", "aColor", "aLocal" };
            staticShader = new Shader("scenery", TankShaders.StaticVertex, SceneryFragment, staticAttributes);
            staticDepth = new Shader("scenery depth", TankShaders.StaticVertex, TankShaders.DepthFragment, staticAttributes);
            bodyShader = new Shader("fish body", TankShaders.FishVertex, TankShaders.BodyFragment);
            finShader = new Shader("fish fins", TankShaders.FishVertex, TankShaders.FinFragment);
            eyeShader = new Shader("fish eyes", TankShaders.FishVertex, TankShaders.EyeFragment);
            fishDepth = new Shader("fish depth", TankShaders.FishVertex, TankShaders.DepthFragment);
            snowShader = new Shader("particles", TankShaders.SnowVertex, TankShaders.SnowFragment);
            backgroundShader = new Shader("background", TankShaders.ScreenVertex, TankShaders.BackgroundFragment);
            causticShader = new Shader("caustics", TankShaders.ScreenVertex, TankShaders.CausticFragment);
            raysShader = new Shader("light shafts", TankShaders.ScreenVertex, TankShaders.RaysFragment);
            downShader = new Shader("bloom down", TankShaders.ScreenVertex, TankShaders.DownFragment);
            upShader = new Shader("bloom up", TankShaders.ScreenVertex, TankShaders.UpFragment);
            compositeShader = new Shader("composite", TankShaders.ScreenVertex, TankShaders.CompositeFragment);

            foreach (ScenePart part in scenery.Parts) partMeshes.Add(new Mesh(part.Vertices, Scenery.Layout, part.Indices));

            float[] quad = { -1, -1, 1, -1, 1, 1, -1, -1, 1, 1, -1, 1 };
            snow = new Mesh(quad, new[] { 2 }, null);
            Random r = new Random(77);
            float[] seeds = new float[SnowCount * 4];
            for (int i = 0; i < seeds.Length; i++) seeds[i] = (float)r.NextDouble();
            snow.SetInstances(seeds, new[] { 4 });

            uint[] indices;
            bodies = new Mesh[kinds.Length];
            finMeshes = new Mesh[kinds.Length];
            eyes = new Mesh[kinds.Length];
            skins = new uint[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                bodies[i] = new Mesh(kinds[i].BodyVertices(out indices), Kind.Layout, indices);
                finMeshes[i] = new Mesh(kinds[i].FinVertices(out indices), Kind.Layout, indices);
                eyes[i] = new Mesh(kinds[i].EyeVertices(out indices), Kind.Layout, indices);
                skins[i] = GL.Texture(512, 256, GL.SRGB8_ALPHA8, GL.RGBA, GL.UNSIGNED_BYTE, kinds[i].SkinPixels(512, 256, 100 + i), GL.LINEAR_MIPMAP_LINEAR, GL.CLAMP_TO_EDGE);
            }

            GL.GenVertexArrays(1, out emptyVao);

            shadowMap = new Target(ShadowSize, ShadowSize, 0, true, 0);
            GL.BindTexture(GL.TEXTURE_2D, shadowMap.Depth);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MIN_FILTER, (int)GL.LINEAR);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MAG_FILTER, (int)GL.LINEAR);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_S, (int)GL.CLAMP_TO_BORDER);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_T, (int)GL.CLAMP_TO_BORDER);
            GL.TexParameterfv(GL.TEXTURE_2D, GL.TEXTURE_BORDER_COLOR, new float[] { 1, 1, 1, 1 });
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_COMPARE_MODE, (int)GL.COMPARE_REF_TO_TEXTURE);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_COMPARE_FUNC, (int)GL.LEQUAL);

            caustics = new Target(CausticSize, CausticSize, GL.RGBA16F, false, 0);
            GL.BindTexture(GL.TEXTURE_2D, caustics.Color);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MIN_FILTER, (int)GL.LINEAR_MIPMAP_LINEAR);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_S, (int)GL.REPEAT);
            GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_T, (int)GL.REPEAT);
            GL.GenerateMipmap(GL.TEXTURE_2D);

            int maxSamples;
            GL.GetIntegerv(GL.MAX_SAMPLES, out maxSamples);
            samples = (skip & 8) != 0 ? 1 : Math.Min(4, maxSamples);

            SetupExtras();
        }

        /// <summary>Screen-sized targets, rebuilt only when the size changes. Very large screens render at up to 1440p and are scaled up.</summary>
        void EnsureTargets(int width, int height)
        {
            if (width == builtWidth && height == builtHeight) return;
            DisposeTargets();
            builtWidth = width;
            builtHeight = height;
            double scale = Math.Min(1.0, Math.Sqrt(2560.0 * 1440.0 / ((double)width * height)));
            int w = Math.Max(1, (int)Math.Round(width * scale)), h = Math.Max(1, (int)Math.Round(height * scale));
            scene = new Target(w, h, GL.RGBA16F, true, samples > 1 ? samples : 0);
            resolved = new Target(w, h, GL.RGBA16F, true, 0);
            rays = new Target(Math.Max(1, w / 2), Math.Max(1, h / 2), GL.RGBA16F, false, 0);
            List<Target> chain = new List<Target>();
            int bw = Math.Max(1, w / 2), bh = Math.Max(1, h / 2);
            for (int i = 0; i < 6 && bw >= 4 && bh >= 4; i++)
            {
                chain.Add(new Target(bw, bh, GL.RGBA16F, false, 0));
                bw /= 2;
                bh /= 2;
            }
            bloom = chain.ToArray();
        }

        void DisposeTargets()
        {
            if (scene != null) scene.Dispose();
            if (resolved != null) resolved.Dispose();
            if (rays != null) rays.Dispose();
            if (bloom != null) foreach (Target t in bloom) t.Dispose();
            scene = resolved = rays = null;
            bloom = null;
        }

        protected override void Teardown()
        {
            TeardownExtras();
            DisposeTargets();
            if (shadowMap != null) shadowMap.Dispose();
            if (caustics != null) caustics.Dispose();
            foreach (Mesh m in partMeshes) m.Dispose();
            if (snow != null) snow.Dispose();
            if (bodies != null)
                for (int i = 0; i < kinds.Length; i++)
                {
                    if (bodies[i] != null) bodies[i].Dispose();
                    if (finMeshes[i] != null) finMeshes[i].Dispose();
                    if (eyes[i] != null) eyes[i].Dispose();
                    if (skins[i] != 0) GL.DeleteTextures(1, ref skins[i]);
                }
            if (emptyVao != 0) GL.DeleteVertexArrays(1, ref emptyVao);
            foreach (Shader s in new[] { staticShader, staticDepth, bodyShader, finShader, eyeShader, fishDepth,
                                         snowShader, backgroundShader, causticShader, raysShader, downShader, upShader, compositeShader })
                if (s != null) GL.DeleteProgram(s.Id);
        }

        // -------------------------------------------------------------- drawing

        Mat4 viewProj, lightViewProj, shadowMat;
        Vec3 camPos, camRight, camUp;

        void Camera(int width, int height)
        {
            float aspect = width / (float)height;
            Vec3 target;
            float fov;
            if (showcase)
            {
                camPos = new Vec3(0, 0.6f, 1.15f);
                target = new Vec3(0, 0.6f, 0);
                fov = 38;
            }
            else
            {
                float t = time;
                camPos = new Vec3(0.2f * (float)Math.Sin(t * 0.031), 0.5f + 0.05f * (float)Math.Sin(t * 0.047), 1.5f + 0.1f * (float)Math.Sin(t * 0.023));
                target = new Vec3(0.12f * (float)Math.Sin(t * 0.027 + 1), 0.44f + 0.03f * (float)Math.Sin(t * 0.039), -0.5f);
                fov = 36;
            }
            // Keep the view's width on narrow screens instead of zooming in.
            if (aspect < 1.5f) fov = (float)(2 * Math.Atan(Math.Tan(fov * Math.PI / 360) * 1.5f / aspect) * 180 / Math.PI);
            Mat4 view = Mat4.LookAt(camPos, target, Vec3.Up);
            Mat4 proj = Mat4.Perspective(fov * (float)Math.PI / 180, aspect, 0.05f, 30f);
            viewProj = proj * view;
            camRight = new Vec3(view[0, 0], view[0, 1], view[0, 2]);
            camUp = new Vec3(view[1, 0], view[1, 1], view[1, 2]);

            Vec3 centre = new Vec3(0, 0.4f, -0.6f);
            Mat4 lightView = Mat4.LookAt(centre + SunDir * 6, centre, new Vec3(0, 0, -1));
            Mat4 lightProj = Mat4.Ortho(-3.6f, 3.6f, -3.2f, 3.2f, 0.5f, 12f);
            lightViewProj = lightProj * lightView;
            Mat4 bias = Mat4.Identity();
            bias[0, 0] = bias[1, 1] = bias[2, 2] = 0.5f;
            bias[0, 3] = bias[1, 3] = bias[2, 3] = 0.5f;
            shadowMat = bias * lightViewProj;
        }

        /// <summary>The light and water uniforms every lit shader shares. Shadows are on unit 0, caustics on 1.</summary>
        protected void Lighting(Shader s)
        {
            s.Set("uCamPos", camPos);
            s.Set("uTime", time);
            s.Set("uSunDir", SunDir);
            s.Set("uSunColor", SunColor);
            s.Set("uSurface", Surface);
            s.Set("uAbsorb", Absorb);
            s.Set("uDeep", Deep);
            s.Set("uShallow", Shallow);
            s.Set("uShadowMat", shadowMat);
            s.Set("uShadowTexel", 1f / ShadowSize, 1f / ShadowSize);
            s.Set("uShadowMap", 0);
            s.Set("uCaustics", 1);
            s.Set("uCausticScale", CausticScale);
            s.Set("uHaze", HazeStart, Haze);
        }

        void Screen()
        {
            GL.BindVertexArray(emptyVao);
            GL.DrawArrays(GL.TRIANGLES, 0, 3);
        }

        protected override void Render(uint framebuffer, int width, int height)
        {
            EnsureTargets(width, height);
            Camera(width, height);
            GL.Disable(GL.CULL_FACE);

            // Caustics for this moment, with blurred levels for deep water and shafts.
            caustics.Bind();
            GL.Disable(GL.DEPTH_TEST);
            GL.Disable(GL.BLEND);
            causticShader.Use();
            causticShader.Set("uTime", time);
            Screen();
            GL.Bind(1, caustics.Color);
            GL.GenerateMipmap(GL.TEXTURE_2D);

            // Shadows from the sun.
            shadowMap.Bind();
            GL.Enable(GL.DEPTH_TEST);
            GL.DepthFunc(GL.LEQUAL);
            GL.DepthMask(1);
            GL.Clear(GL.DEPTH_BUFFER_BIT);
            GL.Enable(GL.POLYGON_OFFSET_FILL);
            GL.PolygonOffset(2f, 4f);
            if ((skip & 4) == 0) DrawWorld(lightViewProj, true);
            GL.Disable(GL.POLYGON_OFFSET_FILL);

            // The scene itself, in high dynamic range.
            scene.Bind();
            GL.ClearColor(0, 0, 0, 1);
            GL.Clear(GL.COLOR_BUFFER_BIT | GL.DEPTH_BUFFER_BIT);
            GL.Bind(0, shadowMap.Depth);
            GL.Bind(1, caustics.Color);
            GL.Disable(GL.DEPTH_TEST);
            GL.DepthMask(0);
            backgroundShader.Use();
            Lighting(backgroundShader);
            backgroundShader.Set("uInvViewProj", viewProj.Inverse());
            Screen();
            GL.DepthMask(1);
            GL.Enable(GL.DEPTH_TEST);
            DrawWorld(viewProj, false);

            GL.Enable(GL.BLEND);
            GL.BlendFunc(GL.ONE, GL.ONE);
            GL.DepthMask(0);
            snowShader.Use();
            Lighting(snowShader);
            snowShader.Set("uViewProj", viewProj);
            snowShader.Set("uBoxMin", new Vec3(-2.2f, 0.0f, -1.8f));
            snowShader.Set("uBoxSize", new Vec3(4.4f, Surface, 3.4f));
            snowShader.Set("uRight", camRight);
            snowShader.Set("uUp", camUp);
            snow.Draw(SnowCount);
            GL.DepthMask(1);
            GL.Disable(GL.BLEND);

            // Resolve the multisampled picture.
            GL.BindFramebuffer(GL.READ_FRAMEBUFFER, scene.Fbo);
            GL.BindFramebuffer(GL.DRAW_FRAMEBUFFER, resolved.Fbo);
            GL.BlitFramebuffer(0, 0, scene.Width, scene.Height, 0, 0, resolved.Width, resolved.Height, GL.COLOR_BUFFER_BIT | GL.DEPTH_BUFFER_BIT, GL.NEAREST);
            GL.Disable(GL.DEPTH_TEST);

            // Light shafts at half size.
            rays.Bind();
            raysShader.Use();
            Lighting(raysShader);
            GL.Bind(0, shadowMap.Depth);
            GL.Bind(1, caustics.Color);
            GL.Bind(2, resolved.Depth);
            raysShader.Set("uDepth", 2);
            raysShader.Set("uInvViewProj", viewProj.Inverse());
            raysShader.Set("uScatter", Scatter * (small ? 0.8f : 1f));
            if ((skip & 1) == 0) Screen();

            // Bloom: a chain of halvings, then back up, adding as it goes.
            downShader.Use();
            downShader.Set("uSource", 0);
            for (int i = 0; i < bloom.Length && (skip & 2) == 0; i++)
            {
                Target from = i == 0 ? resolved : bloom[i - 1];
                bloom[i].Bind();
                GL.Bind(0, from.Color);
                downShader.Set("uTexel", 0.5f / from.Width, 0.5f / from.Height);
                downShader.Set("uThreshold", i == 0 ? 0.9f : 0f);
                Screen();
            }
            upShader.Use();
            upShader.Set("uSource", 0);
            GL.Enable(GL.BLEND);
            GL.BlendFunc(GL.ONE, GL.ONE);
            for (int i = bloom.Length - 2; i >= 0 && (skip & 2) == 0; i--)
            {
                bloom[i].Bind();
                GL.Bind(0, bloom[i + 1].Color);
                upShader.Set("uTexel", 0.5f / bloom[i + 1].Width, 0.5f / bloom[i + 1].Height);
                Screen();
            }
            GL.Disable(GL.BLEND);

            // Everything together, tone-mapped, onto the screen.
            GL.BindFramebuffer(GL.FRAMEBUFFER, framebuffer);
            GL.Viewport(0, 0, width, height);
            compositeShader.Use();
            GL.Bind(0, resolved.Color);
            GL.Bind(1, rays.Color);
            GL.Bind(2, bloom.Length > 0 ? bloom[0].Color : resolved.Color);
            compositeShader.Set("uHdr", 0);
            compositeShader.Set("uRays", 1);
            compositeShader.Set("uBloom", 2);
            compositeShader.Set("uRayTexel", 1f / rays.Width, 1f / rays.Height);
            compositeShader.Set("uExposure", Exposure);
            compositeShader.Set("uBloomAmount", bloom.Length > 0 ? 0.06f : 0f);
            compositeShader.Set("uTime", time);
            if ((skip & 64) == 0) Screen();
            GL.BindVertexArray(0);
        }

        void DrawWorld(Mat4 vp, bool depthOnly)
        {
            Shader s = depthOnly ? staticDepth : staticShader;
            s.Use();
            if (!depthOnly) Lighting(s);
            s.Set("uViewProj", vp);
            s.Set("uTime", time);
            for (int i = 0; i < partMeshes.Count && (skip & 16) == 0; i++)
            {
                ScenePart part = scenery.Parts[i];
                if (depthOnly && part.Material == 0) continue; // the floor only receives shadows
                s.Set("uMaterial", part.Material);
                s.Set("uGlow", part.Glow);
                s.Set("uSway", part.SwayOrigin.X, part.SwayOrigin.Y, part.SwayOrigin.Z, part.Sway);
                partMeshes[i].Draw();
            }

            if ((skip & 16) == 0) DrawExtras(vp, depthOnly);

            // Fish: all bodies, then all eyes, then all fins (which fade at their edges).
            s = depthOnly ? fishDepth : bodyShader;
            s.Use();
            if (!depthOnly)
            {
                Lighting(s);
                s.Set("uSkin", 2);
            }
            s.Set("uViewProj", vp);
            foreach (Fish f in fish)
            {
                if ((skip & 32) != 0) break;
                FishUniforms(s, f);
                if (!depthOnly)
                {
                    GL.Bind(2, skins[f.KindIndex]);
                    s.Set("uIridescence", f.Kind.Iridescence);
                    s.Set("uScales", f.Kind.ScaleCount);
                    s.Set("uLength", f.Kind.Scale * f.Size);
                }
                bodies[f.KindIndex].Draw();
                if (depthOnly) finMeshes[f.KindIndex].Draw();
            }
            if (depthOnly) return;

            eyeShader.Use();
            Lighting(eyeShader);
            eyeShader.Set("uViewProj", vp);
            foreach (Fish f in fish)
            {
                FishUniforms(eyeShader, f);
                eyeShader.Set("uIris", Linear(f.Kind.Iris));
                eyeShader.Set("uRim", Linear(f.Kind.EyeRim));
                eyes[f.KindIndex].Draw();
            }

            // Fins are thin and partly clear: blend them, farthest fish first.
            List<Fish> order = new List<Fish>(fish);
            Vec3 eye = camPos;
            order.Sort((a, b) => (b.Pos - eye).LengthSquared.CompareTo((a.Pos - eye).LengthSquared));
            GL.Enable(GL.BLEND);
            GL.BlendFuncSeparate(GL.SRC_ALPHA, GL.ONE_MINUS_SRC_ALPHA, GL.ZERO, GL.ONE);
            finShader.Use();
            Lighting(finShader);
            finShader.Set("uViewProj", vp);
            foreach (Fish f in order)
            {
                FishUniforms(finShader, f);
                finMeshes[f.KindIndex].Draw();
            }
            GL.Disable(GL.BLEND);
        }

        static Vec3 Linear(float[] srgb) { return new Vec3(Paint3.Linear(srgb[0]), Paint3.Linear(srgb[1]), Paint3.Linear(srgb[2])); }

        void FishUniforms(Shader s, Fish f)
        {
            Vec3 x = f.Fwd;
            Vec3 y = (Vec3.Up - x * Vec3.Dot(x, Vec3.Up)).Normalized;
            Vec3 z = Vec3.Cross(x, y);
            float c = (float)Math.Cos(f.Roll), sn = (float)Math.Sin(f.Roll);
            Vec3 yr = y * c + z * sn, zr = z * c - y * sn;
            float scale = f.Kind.Scale * f.Size;
            s.Set("uModel", Mat4.Basis(x * scale, yr * scale, zr * scale, f.Pos));
            float effort = Math.Min(1.4f, f.Speed / (f.Kind.Cruise * f.Length));
            float amplitude = f.Kind.Amplitude * (0.3f + 0.7f * effort) + Math.Abs(f.Bend) * 0.1f;
            s.Set("uSwim", f.Phase, amplitude, f.Bend, f.FinPhase);
            s.Set("uWaves", f.Kind.Waves);
        }
    }
}
