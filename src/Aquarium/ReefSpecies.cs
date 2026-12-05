using System;

namespace Savers
{
    /// <summary>The fish of one Indo-Pacific reef. No freshwater fish, and nothing from other oceans.</summary>
    internal static class ReefSpecies
    {
        public static Kind[] All()
        {
            return new[] { Clown(), BlueTang(), YellowTang(), Firefish(), Chromis(), Copperband() };
        }

        public const int ClownIndex = 0, BlueTangIndex = 1, YellowTangIndex = 2, FirefishIndex = 3, ChromisIndex = 4, CopperbandIndex = 5;

        static Kind Clown()
        {
            Kind k = new Kind();
            k.Name = "Clownfish";
            k.Length = 0.19f;
            k.S = new[] { 0f, 0.02f, 0.06f, 0.12f, 0.25f, 0.4f, 0.55f, 0.7f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.02f, 0.075f, 0.135f, 0.19f, 0.24f, 0.25f, 0.23f, 0.185f, 0.13f, 0.095f, 0.09f };
            k.W = new[] { 0.015f, 0.05f, 0.08f, 0.1f, 0.115f, 0.115f, 0.1f, 0.08f, 0.055f, 0.042f, 0.036f };
            k.C = new[] { -0.03f, -0.03f, -0.02f, -0.005f, 0.005f, 0.01f, 0.005f, 0f, 0f, 0f, 0f };
            k.TailLength = 0.3f; k.TailHeight = 0.22f; k.TailShape = 0;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.24f, 0.86f, 0.25f, 16, 0.07f, 0.1f, 0.09f, 0.08f, 0.13f, 0.16f, 0.15f, 0.1f, 0.03f),
                new FinSpec(FinType.Anal, 0.56f, 0.86f, 0.35f, 11, 0.06f, 0.15f, 0.16f, 0.12f, 0.03f),
                new FinSpec(FinType.Pectoral, 0.27f, 0.27f, 0f, 12, 0.17f),
                new FinSpec(FinType.Pelvic, 0.33f, 0.33f, 0f, 6, 0.15f)
            };
            k.EyeS = 0.125f; k.EyeY = 0.42f; k.EyeR = 0.052f;
            k.Iris = new[] { 0.85f, 0.42f, 0.08f }; k.EyeRim = new[] { 0.15f, 0.08f, 0.04f };
            k.Cruise = 1.3f; k.Beat = 3.2f; k.Amplitude = 0.05f; k.TurnRate = 3.2f;
            k.Hovers = true; k.HoverMax = 2.5f; k.GoalMin = 1.5f; k.GoalMax = 4;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] belly = { 1f, 0.56f, 0.18f }, orange = { 0.98f, 0.42f, 0.05f }, back = { 0.84f, 0.29f, 0.02f };
                float[] c = Paint3.Mix(belly, orange, Paint3.Smooth(0.05f, 0.5f, v));
                c = Paint3.Mix(c, back, Paint3.Smooth(0.6f, 1f, v) * 0.7f);
                c = Paint3.Shade(c, 1 + 0.05f * n.At(s * 30, v * 12, 1));
                float gloss = 0.55f;
                float y = 2 * v - 1;
                float[] centre = { 0.235f + 0.05f * y * y, 0.5f - 0.07f * (float)Math.Exp(-Math.Pow((v - 0.55f) / 0.2f, 2)), 0.895f + 0.01f * y * y };
                float[] half = { 0.033f, 0.038f + 0.02f * (float)Math.Exp(-Math.Pow((v - 0.55f) / 0.22f, 2)), 0.026f };
                for (int i = 0; i < 3; i++)
                {
                    float wobble = 0.004f * n.At(v * 18, i * 7.1f, 3);
                    float d = Math.Abs(s - centre[i] + wobble) - half[i];
                    c = Paint3.Mix(c, Paint3.Rgb(0.02f, 0.02f, 0.025f), Paint3.Smooth(0.022f, 0.016f, d));
                    float white = Paint3.Smooth(0.002f, -0.002f, d);
                    c = Paint3.Mix(c, Paint3.Rgb(0.97f, 0.97f, 0.95f), white);
                    if (white > 0.5f) gloss = 0.45f;
                }
                return Paint3.Rgba(c, gloss);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                float[] c = { 0.98f, 0.45f, 0.06f };
                float edge = fin == FinType.Pectoral ? 0.86f : 0.78f;
                c = Paint3.Mix(c, Paint3.Rgb(0.02f, 0.02f, 0.02f), Paint3.Smooth(edge, edge + 0.05f, r));
                if (fin == FinType.Caudal || fin == FinType.Dorsal) c = Paint3.Mix(c, Paint3.Rgb(0.95f, 0.95f, 0.95f), Paint3.Smooth(0.95f, 0.99f, r));
                if (fin == FinType.Dorsal && s > 0.48f && s < 0.56f) c = Paint3.Mix(c, Paint3.Rgb(0.97f, 0.97f, 0.95f), 0.85f * (1 - Paint3.Smooth(0.6f, 0.75f, r)));
                return Paint3.Rgba(c, fin == FinType.Pectoral ? 0.75f : 0.92f);
            };
            return k;
        }

        static Kind BlueTang()
        {
            Kind k = new Kind();
            k.Name = "Blue tang";
            k.Length = 0.33f;
            k.S = new[] { 0f, 0.02f, 0.05f, 0.1f, 0.2f, 0.35f, 0.5f, 0.65f, 0.8f, 0.92f, 1f };
            k.H = new[] { 0.02f, 0.085f, 0.145f, 0.2f, 0.255f, 0.275f, 0.265f, 0.215f, 0.14f, 0.08f, 0.065f };
            k.W = new[] { 0.012f, 0.04f, 0.058f, 0.072f, 0.082f, 0.082f, 0.076f, 0.062f, 0.043f, 0.03f, 0.025f };
            k.C = new[] { -0.04f, -0.04f, -0.03f, -0.015f, 0f, 0.005f, 0.005f, 0f, 0f, 0f, 0f };
            k.TailLength = 0.3f; k.TailHeight = 0.27f; k.TailShape = 2;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.2f, 0.93f, 0.2f, 26, 0.04f, 0.07f, 0.085f, 0.09f, 0.095f, 0.1f, 0.09f, 0.05f),
                new FinSpec(FinType.Anal, 0.42f, 0.92f, 0.25f, 18, 0.04f, 0.08f, 0.09f, 0.085f, 0.05f),
                new FinSpec(FinType.Pectoral, 0.24f, 0.24f, 0f, 14, 0.2f),
                new FinSpec(FinType.Pelvic, 0.3f, 0.3f, 0f, 6, 0.1f)
            };
            k.EyeS = 0.115f; k.EyeY = 0.36f; k.EyeR = 0.046f;
            k.Iris = new[] { 0.08f, 0.12f, 0.3f }; k.EyeRim = new[] { 0.02f, 0.02f, 0.05f };
            k.Iridescence = 0.35f;
            k.Cruise = 1.1f; k.Beat = 2.2f; k.Amplitude = 0.045f; k.TurnRate = 2.2f;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] light = { 0.16f, 0.47f, 0.97f }, blue = { 0.04f, 0.27f, 0.86f }, black = { 0.015f, 0.02f, 0.05f };
                float[] c = Paint3.Mix(light, blue, Paint3.Smooth(0.1f, 0.55f, v));
                c = Paint3.Shade(c, 1 + 0.06f * n.At(s * 25, v * 10, 2));
                float wob = 0.012f * n.At(s * 14, v * 6, 9);
                // The "palette": a black band from the eye along the back, sweeping down
                // to the tail, with a loop below it and a blue patch held inside.
                float line = 0.66f - 0.16f * Paint3.Smooth(0.55f, 1f, s);
                float thick = 0.12f + 0.08f * Paint3.Smooth(0.25f, 0.6f, s) - 0.06f * Paint3.Smooth(0.85f, 1f, s);
                float band = Math.Abs(v - line + wob) - thick;
                float loop = Paint3.Ellipse(s, v, 0.7f, 0.45f, 0.15f, 0.22f) - 1;
                float hole = Paint3.Ellipse(s, v, 0.68f, 0.5f, 0.075f, 0.12f) - 1;
                float patch = Paint3.Ellipse(s, v, 0.44f, 0.68f, 0.14f, 0.06f) - 1;
                float inBlack = Math.Max(Paint3.Smooth(0.006f, -0.006f, band), Paint3.Smooth(0.03f, -0.03f, loop) * Paint3.Smooth(-0.03f, 0.03f, hole));
                inBlack *= Paint3.Smooth(0.09f, 0.13f, s);
                inBlack *= 1 - Paint3.Smooth(0.03f, -0.03f, patch);
                c = Paint3.Mix(c, black, inBlack);
                // Yellow wedge at the base of the tail.
                c = Paint3.Mix(c, Paint3.Rgb(1f, 0.82f, 0.08f), Paint3.Smooth(0.9f, 0.97f, s) * Paint3.Smooth(0.25f, 0.18f, Math.Abs(v - 0.5f)));
                return Paint3.Rgba(c, 0.75f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                float[] blue = { 0.05f, 0.3f, 0.9f }, black = { 0.02f, 0.02f, 0.05f }, yellow = { 1f, 0.82f, 0.08f };
                switch (fin)
                {
                    case FinType.Caudal:
                        float side = Math.Abs(2 * t - 1);
                        float[] tail = Paint3.Mix(yellow, black, Paint3.Smooth(0.62f, 0.72f, side) * Paint3.Smooth(0.15f, 0.35f, r));
                        return Paint3.Rgba(tail, 0.95f);
                    case FinType.Pectoral:
                        return Paint3.Rgba(Paint3.Mix(blue, yellow, Paint3.Smooth(0.35f, 0.6f, r)), 0.8f);
                    default:
                        return Paint3.Rgba(Paint3.Mix(blue, black, Paint3.Smooth(0.55f, 0.75f, r)), 0.93f);
                }
            };
            return k;
        }

        static Kind YellowTang()
        {
            Kind k = new Kind();
            k.Name = "Yellow tang";
            k.Length = 0.3f;
            k.S = new[] { 0f, 0.02f, 0.06f, 0.12f, 0.2f, 0.35f, 0.5f, 0.65f, 0.8f, 0.92f, 1f };
            k.H = new[] { 0.015f, 0.04f, 0.07f, 0.15f, 0.25f, 0.32f, 0.32f, 0.26f, 0.15f, 0.075f, 0.058f };
            k.W = new[] { 0.01f, 0.025f, 0.04f, 0.055f, 0.066f, 0.068f, 0.064f, 0.054f, 0.04f, 0.028f, 0.022f };
            k.C = new[] { -0.06f, -0.06f, -0.055f, -0.02f, 0.015f, 0.02f, 0.015f, 0.005f, 0f, 0f, 0f };
            k.TailLength = 0.26f; k.TailHeight = 0.23f; k.TailShape = 1;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.2f, 0.9f, 0.15f, 24, 0.06f, 0.12f, 0.17f, 0.2f, 0.2f, 0.17f, 0.11f, 0.04f),
                new FinSpec(FinType.Anal, 0.38f, 0.88f, 0.2f, 20, 0.07f, 0.15f, 0.17f, 0.15f, 0.1f, 0.04f),
                new FinSpec(FinType.Pectoral, 0.25f, 0.25f, 0f, 12, 0.17f),
                new FinSpec(FinType.Pelvic, 0.27f, 0.27f, 0f, 6, 0.11f)
            };
            k.EyeS = 0.19f; k.EyeY = 0.4f; k.EyeR = 0.042f;
            k.Iris = new[] { 0.55f, 0.45f, 0.1f }; k.EyeRim = new[] { 0.2f, 0.16f, 0.03f };
            k.Cruise = 1.1f; k.Beat = 2.4f; k.Amplitude = 0.045f; k.TurnRate = 2.4f;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] pale = { 1f, 0.9f, 0.32f }, yellow = { 1f, 0.82f, 0.04f }, deep = { 0.96f, 0.72f, 0.02f };
                float[] c = Paint3.Mix(pale, yellow, Paint3.Smooth(0.05f, 0.45f, v));
                c = Paint3.Mix(c, deep, Paint3.Smooth(0.6f, 1f, v) * 0.6f);
                c = Paint3.Shade(c, 1 + 0.04f * (float)Math.Sin(v * 70 + 3 * n.At(s * 6, v * 3, 4)) + 0.04f * n.At(s * 30, v * 15, 5));
                // The white scalpel at the base of the tail.
                float spine = Paint3.Ellipse(s, v, 0.935f, 0.5f, 0.025f, 0.045f);
                c = Paint3.Mix(c, Paint3.Rgb(0.98f, 0.98f, 0.93f), Paint3.Smooth(1.1f, 0.9f, spine));
                if (s < 0.03f) c = Paint3.Shade(c, 0.8f);
                return Paint3.Rgba(c, 0.6f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                float[] c = Paint3.Mix(Paint3.Rgb(1f, 0.8f, 0.03f), Paint3.Rgb(1f, 0.88f, 0.3f), Paint3.Smooth(0.6f, 1f, r));
                return Paint3.Rgba(c, fin == FinType.Pectoral ? 0.7f : 0.9f - 0.15f * r);
            };
            return k;
        }

        static Kind Firefish()
        {
            // Nemateleotris magnifica: slender, pale yellow in front, fading through orange
            // to red at the back, with a tall first dorsal spine it flicks up and down.
            Kind k = new Kind();
            k.Name = "Firefish";
            k.Length = 0.15f;
            k.S = new[] { 0f, 0.02f, 0.06f, 0.12f, 0.25f, 0.45f, 0.65f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.02f, 0.05f, 0.08f, 0.1f, 0.112f, 0.112f, 0.1f, 0.085f, 0.075f, 0.07f };
            k.W = new[] { 0.015f, 0.04f, 0.06f, 0.072f, 0.078f, 0.075f, 0.065f, 0.05f, 0.042f, 0.038f };
            k.C = new[] { -0.012f, -0.012f, -0.006f, 0f, 0f, 0f, 0f, 0f, 0f, 0f };
            k.WidthPower = 0.85f;
            k.TailLength = 0.24f; k.TailHeight = 0.12f; k.TailShape = 0;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.27f, 0.37f, 0.12f, 6, 0.18f, 0.46f, 0.34f, 0.12f, 0.03f),
                new FinSpec(FinType.Dorsal, 0.5f, 0.95f, 0.25f, 16, 0.05f, 0.08f, 0.09f, 0.1f, 0.09f, 0.04f),
                new FinSpec(FinType.Anal, 0.52f, 0.93f, 0.25f, 14, 0.05f, 0.08f, 0.09f, 0.08f, 0.03f),
                new FinSpec(FinType.Pectoral, 0.24f, 0.24f, 0f, 12, 0.13f),
                new FinSpec(FinType.Pelvic, 0.27f, 0.27f, 0f, 5, 0.12f)
            };
            k.EyeS = 0.115f; k.EyeY = 0.3f; k.EyeR = 0.06f;
            k.Iris = new[] { 0.95f, 0.72f, 0.2f }; k.EyeRim = new[] { 0.35f, 0.25f, 0.1f };
            k.Cruise = 0.8f; k.Beat = 3.4f; k.Amplitude = 0.05f; k.TurnRate = 3.5f;
            k.Hovers = true; k.HoverMax = 5;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] cream = { 0.98f, 0.94f, 0.74f }, head = { 1f, 0.84f, 0.32f }, orange = { 0.97f, 0.42f, 0.1f }, red = { 0.78f, 0.1f, 0.07f };
                float[] c = Paint3.Mix(head, cream, Paint3.Smooth(0.08f, 0.24f, s));
                c = Paint3.Mix(c, orange, Paint3.Smooth(0.45f, 0.7f, s));
                c = Paint3.Mix(c, red, Paint3.Smooth(0.68f, 0.92f, s));
                c = Paint3.Mix(c, Paint3.Rgb(0.72f, 0.55f, 0.75f), Paint3.Smooth(0.05f, 0f, s) * 0.6f); // violet snout
                c = Paint3.Shade(c, 1 + 0.04f * n.At(s * 30, v * 14, 3) - 0.08f * Paint3.Smooth(0.6f, 1f, v));
                return Paint3.Rgba(c, 0.6f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                float[] red = { 0.85f, 0.15f, 0.08f }, dark = { 0.18f, 0.03f, 0.04f };
                switch (fin)
                {
                    case FinType.Dorsal:
                        if (s < 0.4f) // the tall spine: pale, blushing red toward its tip
                            return Paint3.Rgba(Paint3.Mix(Paint3.Rgb(1f, 0.93f, 0.7f), Paint3.Rgb(0.95f, 0.45f, 0.3f), Paint3.Smooth(0.5f, 1f, r)), 0.85f);
                        return Paint3.Rgba(Paint3.Mix(Paint3.Mix(Paint3.Rgb(0.98f, 0.55f, 0.2f), red, Paint3.Smooth(0.6f, 0.85f, s)), dark, Paint3.Smooth(0.65f, 0.85f, r) * Paint3.Smooth(0.7f, 0.85f, s)), 0.85f);
                    case FinType.Anal:
                        return Paint3.Rgba(Paint3.Mix(red, dark, Paint3.Smooth(0.6f, 0.85f, r) * Paint3.Smooth(0.7f, 0.85f, s)), 0.85f);
                    case FinType.Caudal:
                        float edge = Paint3.Smooth(0.6f, 0.75f, Math.Abs(2 * t - 1));
                        return Paint3.Rgba(Paint3.Mix(red, dark, edge), 0.88f);
                    case FinType.Pectoral:
                        return Paint3.Rgba(Paint3.Rgb(1f, 0.85f, 0.6f), 0.35f);
                    default:
                        return Paint3.Rgba(Paint3.Rgb(1f, 0.85f, 0.55f), 0.7f);
                }
            };
            return k;
        }

        static Kind Chromis()
        {
            Kind k = new Kind();
            k.Name = "Green chromis";
            k.Length = 0.12f;
            k.S = new[] { 0f, 0.02f, 0.06f, 0.12f, 0.25f, 0.4f, 0.55f, 0.7f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.02f, 0.065f, 0.12f, 0.17f, 0.215f, 0.222f, 0.2f, 0.16f, 0.11f, 0.08f, 0.07f };
            k.W = new[] { 0.015f, 0.04f, 0.06f, 0.075f, 0.085f, 0.085f, 0.075f, 0.06f, 0.045f, 0.035f, 0.03f };
            k.C = new[] { -0.02f, -0.02f, -0.01f, 0f, 0.005f, 0.005f, 0f, 0f, 0f, 0f, 0f };
            k.TailLength = 0.4f; k.TailHeight = 0.3f; k.TailShape = 3;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.28f, 0.84f, 0.3f, 16, 0.05f, 0.12f, 0.12f, 0.1f, 0.12f, 0.14f, 0.05f),
                new FinSpec(FinType.Anal, 0.56f, 0.84f, 0.35f, 10, 0.06f, 0.13f, 0.12f, 0.04f),
                new FinSpec(FinType.Pectoral, 0.27f, 0.27f, 0f, 12, 0.18f),
                new FinSpec(FinType.Pelvic, 0.3f, 0.3f, 0f, 5, 0.15f)
            };
            k.EyeS = 0.12f; k.EyeY = 0.38f; k.EyeR = 0.06f;
            k.Iris = new[] { 0.3f, 0.5f, 0.45f }; k.EyeRim = new[] { 0.15f, 0.2f, 0.2f };
            k.Iridescence = 0.55f;
            k.Cruise = 1.6f; k.Beat = 4.2f; k.Amplitude = 0.055f; k.TurnRate = 4.5f;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] belly = { 0.78f, 0.9f, 0.84f }, side = { 0.52f, 0.78f, 0.66f }, back = { 0.34f, 0.58f, 0.58f };
                float[] c = Paint3.Mix(belly, side, Paint3.Smooth(0.05f, 0.45f, v));
                c = Paint3.Mix(c, back, Paint3.Smooth(0.6f, 1f, v));
                c = Paint3.Shade(c, 1 + 0.06f * n.At(s * 30, v * 14, 8));
                return Paint3.Rgba(c, 1f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                return Paint3.Rgba(Paint3.Rgb(0.6f, 0.82f, 0.76f), fin == FinType.Caudal ? 0.6f : 0.45f);
            };
            return k;
        }

        static Kind Copperband()
        {
            Kind k = new Kind();
            k.Name = "Copperband butterflyfish";
            k.Length = 0.27f;
            k.S = new[] { 0f, 0.03f, 0.08f, 0.14f, 0.2f, 0.3f, 0.45f, 0.6f, 0.75f, 0.88f, 0.95f, 1f };
            k.H = new[] { 0.012f, 0.016f, 0.024f, 0.06f, 0.15f, 0.27f, 0.32f, 0.31f, 0.24f, 0.14f, 0.09f, 0.08f };
            k.W = new[] { 0.01f, 0.013f, 0.018f, 0.03f, 0.048f, 0.062f, 0.064f, 0.06f, 0.05f, 0.035f, 0.028f, 0.025f };
            k.C = new[] { -0.035f, -0.035f, -0.035f, -0.03f, -0.01f, 0.01f, 0.02f, 0.02f, 0.01f, 0f, 0f, 0f };
            k.TailLength = 0.22f; k.TailHeight = 0.18f; k.TailShape = 1;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.28f, 0.92f, 0.25f, 24, 0.06f, 0.1f, 0.12f, 0.14f, 0.16f, 0.17f, 0.12f, 0.04f),
                new FinSpec(FinType.Anal, 0.45f, 0.9f, 0.3f, 18, 0.06f, 0.12f, 0.15f, 0.15f, 0.1f, 0.04f),
                new FinSpec(FinType.Pectoral, 0.3f, 0.3f, 0f, 12, 0.14f),
                new FinSpec(FinType.Pelvic, 0.33f, 0.33f, 0f, 6, 0.13f)
            };
            k.EyeS = 0.215f; k.EyeY = 0.3f; k.EyeR = 0.04f;
            k.Iris = new[] { 0.1f, 0.08f, 0.06f }; k.EyeRim = new[] { 0.9f, 0.5f, 0.12f };
            k.Cruise = 0.9f; k.Beat = 2.4f; k.Amplitude = 0.04f; k.TurnRate = 2.6f;
            k.Hovers = true; k.HoverMax = 5;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] c = Paint3.Mix(Paint3.Rgb(0.96f, 0.95f, 0.9f), Paint3.Rgb(0.86f, 0.86f, 0.83f), Paint3.Smooth(0.3f, 1f, v));
                c = Paint3.Shade(c, 1 + 0.04f * n.At(s * 30, v * 14, 6));
                float[] centres = { 0.215f, 0.4f, 0.6f, 0.79f };
                float[] halves = { 0.032f, 0.05f, 0.052f, 0.038f };
                for (int i = 0; i < centres.Length; i++)
                {
                    float lean = 0.03f * (v - 0.5f) * (i == 0 ? -1 : 1);
                    float d = Math.Abs(s - centres[i] + lean + 0.004f * n.At(v * 15, i * 3, 2)) - halves[i];
                    c = Paint3.Mix(c, Paint3.Rgb(0.12f, 0.08f, 0.06f), Paint3.Smooth(0.01f, 0.004f, d));
                    c = Paint3.Mix(c, Paint3.Rgb(0.95f, 0.52f, 0.1f), Paint3.Smooth(0.002f, -0.004f, d));
                }
                if (s < 0.16f) c = Paint3.Mix(c, Paint3.Rgb(0.95f, 0.75f, 0.3f), Paint3.Smooth(0.16f, 0.08f, s) * 0.7f);
                c = Paint3.Mix(c, Paint3.Rgb(0.05f, 0.05f, 0.05f), Paint3.Smooth(0.94f, 0.965f, s));
                return Paint3.Rgba(c, 0.55f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                float[] white = { 0.93f, 0.92f, 0.88f }, orange = { 0.95f, 0.52f, 0.1f };
                float[] c = white;
                if (fin == FinType.Dorsal || fin == FinType.Anal)
                {
                    float[] centres = { 0.4f, 0.6f, 0.79f };
                    foreach (float centre in centres)
                        c = Paint3.Mix(c, orange, Paint3.Smooth(0.06f, 0.04f, Math.Abs(s - centre)) * (1 - Paint3.Smooth(0.6f, 0.9f, r)));
                    c = Paint3.Mix(c, Paint3.Rgb(0.95f, 0.85f, 0.4f), Paint3.Smooth(0.8f, 0.95f, r));
                    if (fin == FinType.Dorsal)
                    {
                        float spot = Paint3.Ellipse(s, r, 0.83f, 0.45f, 0.035f, 0.22f);
                        c = Paint3.Mix(c, Paint3.Rgb(0.96f, 0.96f, 0.95f), Paint3.Smooth(1.45f, 1.2f, spot));
                        c = Paint3.Mix(c, Paint3.Rgb(0.02f, 0.02f, 0.03f), Paint3.Smooth(1.05f, 0.85f, spot));
                    }
                }
                if (fin == FinType.Caudal) c = Paint3.Mix(Paint3.Rgb(0.9f, 0.9f, 0.86f), Paint3.Rgb(0.6f, 0.6f, 0.58f), r);
                return Paint3.Rgba(c, fin == FinType.Caudal || fin == FinType.Pectoral ? 0.55f : 0.9f);
            };
            return k;
        }
    }
}
