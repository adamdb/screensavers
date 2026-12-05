using System;

namespace Savers
{
    /// <summary>
    /// The fish of one South American blackwater river, the Rio Negro: all of them live
    /// there together in the wild. No marine fish, and nothing from other continents.
    /// </summary>
    internal static class RiverSpecies
    {
        public static Kind[] All()
        {
            return new[] { Cardinal(), RummyNose(), Angelfish(), Discus(), Corydoras(), Hatchetfish() };
        }

        public const int CardinalIndex = 0, RummyNoseIndex = 1, AngelfishIndex = 2, DiscusIndex = 3, CorydorasIndex = 4, HatchetfishIndex = 5;

        static float[] Clear(float[] c, float a) { return Paint3.Rgba(c, a); }

        /// <summary>Cardinal tetra, Paracheirodon axelrodi: a neon-blue stripe over red that runs the whole length.</summary>
        static Kind Cardinal()
        {
            Kind k = new Kind();
            k.Name = "Cardinal tetra";
            k.Length = 0.085f;
            k.S = new[] { 0f, 0.03f, 0.08f, 0.15f, 0.25f, 0.4f, 0.55f, 0.7f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.03f, 0.07f, 0.1f, 0.12f, 0.135f, 0.14f, 0.13f, 0.11f, 0.085f, 0.07f, 0.065f };
            k.W = new[] { 0.02f, 0.045f, 0.06f, 0.068f, 0.072f, 0.07f, 0.062f, 0.05f, 0.038f, 0.03f, 0.026f };
            k.C = new[] { -0.01f, -0.01f, -0.005f, 0f, 0.005f, 0.005f, 0f, 0f, 0f, 0f, 0f };
            k.TailLength = 0.28f; k.TailHeight = 0.19f; k.TailShape = 3;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.44f, 0.54f, 0.35f, 9, 0.1f, 0.14f, 0.1f, 0.05f),
                new FinSpec(FinType.Dorsal, 0.8f, 0.85f, 0.2f, 2, 0.03f, 0.04f, 0.02f),   // adipose
                new FinSpec(FinType.Anal, 0.6f, 0.84f, 0.3f, 14, 0.07f, 0.09f, 0.06f, 0.04f),
                new FinSpec(FinType.Pectoral, 0.24f, 0.24f, 0f, 9, 0.12f),
                new FinSpec(FinType.Pelvic, 0.45f, 0.45f, 0f, 6, 0.08f)
            };
            k.EyeS = 0.12f; k.EyeY = 0.22f; k.EyeR = 0.06f;
            k.Iris = new[] { 0.55f, 0.6f, 0.66f }; k.EyeRim = new[] { 0.1f, 0.1f, 0.12f };
            k.Iridescence = 0.35f; k.ScaleCount = 28;
            k.Cruise = 1.7f; k.Beat = 6f; k.Amplitude = 0.05f; k.TurnRate = 5f;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] back = { 0.42f, 0.39f, 0.3f }, red = { 0.86f, 0.1f, 0.07f }, belly = { 0.88f, 0.86f, 0.84f };
                float[] neon = { 0.22f, 0.9f, 1f }, head = { 0.7f, 0.7f, 0.68f };
                float[] c = Paint3.Mix(red, back, Paint3.Smooth(0.6f, 0.7f, v));
                c = Paint3.Mix(c, belly, Paint3.Smooth(0.3f, 0.16f, v) * Paint3.Smooth(0.62f, 0.48f, s));
                c = Paint3.Mix(Paint3.Mix(head, back, Paint3.Smooth(0.55f, 0.8f, v)), c, Paint3.Smooth(0.1f, 0.17f, s));
                c = Paint3.Shade(c, 1 + 0.05f * n.At(s * 30, v * 10, 1));
                float centre = 0.63f - 0.03f * Paint3.Smooth(0.5f, 1f, s);
                float half = 0.065f * (1 - Paint3.Smooth(0.86f, 0.97f, s));
                float stripe = Paint3.Smooth(0.015f, -0.01f, Math.Abs(v - centre) - half) * Paint3.Smooth(0.1f, 0.15f, s);
                c = Paint3.Mix(c, neon, stripe);
                return Paint3.Rgba(c, 0.45f + 0.5f * stripe);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                if (fin == FinType.Caudal) return Clear(Paint3.Mix(Paint3.Rgb(0.85f, 0.45f, 0.4f), Paint3.Rgb(0.9f, 0.9f, 0.88f), Paint3.Smooth(0.1f, 0.4f, r)), 0.28f);
                if (fin == FinType.Anal) return Clear(Paint3.Rgb(0.92f, 0.9f, 0.88f), Paint3.Smooth(0.9f, 0.6f, r) * 0.35f);
                return Clear(Paint3.Rgb(0.9f, 0.9f, 0.88f), 0.22f);
            };
            return k;
        }

        /// <summary>Rummy-nose tetra, Hemigrammus bleheri: blood-red head, black and white barred tail.</summary>
        static Kind RummyNose()
        {
            Kind k = new Kind();
            k.Name = "Rummy-nose tetra";
            k.Length = 0.1f;
            k.S = new[] { 0f, 0.03f, 0.08f, 0.15f, 0.25f, 0.4f, 0.55f, 0.7f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.03f, 0.075f, 0.11f, 0.13f, 0.145f, 0.15f, 0.14f, 0.115f, 0.085f, 0.068f, 0.062f };
            k.W = new[] { 0.02f, 0.045f, 0.058f, 0.064f, 0.066f, 0.064f, 0.057f, 0.046f, 0.035f, 0.028f, 0.024f };
            k.C = new[] { -0.01f, -0.01f, -0.005f, 0f, 0.005f, 0.005f, 0f, 0f, 0f, 0f, 0f };
            k.TailLength = 0.3f; k.TailHeight = 0.2f; k.TailShape = 3;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.44f, 0.54f, 0.35f, 9, 0.1f, 0.13f, 0.1f, 0.05f),
                new FinSpec(FinType.Dorsal, 0.8f, 0.85f, 0.2f, 2, 0.03f, 0.04f, 0.02f),   // adipose
                new FinSpec(FinType.Anal, 0.6f, 0.84f, 0.3f, 14, 0.06f, 0.08f, 0.06f, 0.04f),
                new FinSpec(FinType.Pectoral, 0.24f, 0.24f, 0f, 9, 0.12f),
                new FinSpec(FinType.Pelvic, 0.45f, 0.45f, 0f, 6, 0.08f)
            };
            k.EyeS = 0.12f; k.EyeY = 0.2f; k.EyeR = 0.055f;
            k.Iris = new[] { 0.8f, 0.25f, 0.2f }; k.EyeRim = new[] { 0.35f, 0.06f, 0.05f };
            k.Iridescence = 0.3f; k.ScaleCount = 30;
            k.Cruise = 2f; k.Beat = 6.5f; k.Amplitude = 0.05f; k.TurnRate = 5.5f;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] silver = { 0.8f, 0.82f, 0.78f }, back = { 0.64f, 0.66f, 0.52f }, red = { 0.86f, 0.1f, 0.12f };
                float[] c = Paint3.Mix(silver, back, Paint3.Smooth(0.62f, 0.92f, v));
                c = Paint3.Shade(c, 1 + 0.04f * n.At(s * 30, v * 10, 2));
                float red1 = Paint3.Smooth(0.27f, 0.14f, s + 0.06f * Math.Abs(v - 0.5f));
                c = Paint3.Mix(c, red, red1 * 0.95f);
                // The black wedge at the base of the tail leads into the tail's centre bar.
                float wedge = Paint3.Smooth(0.86f, 0.94f, s) * Paint3.Smooth(0.01f, -0.01f, Math.Abs(v - 0.5f) - 0.1f * (s - 0.86f) / 0.14f);
                c = Paint3.Mix(c, Paint3.Rgb(0.04f, 0.04f, 0.05f), wedge);
                return Paint3.Rgba(c, 0.6f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                if (fin != FinType.Caudal) return Clear(Paint3.Rgb(0.92f, 0.9f, 0.88f), 0.2f);
                float y = Math.Abs(2 * t - 1);
                float[] black = { 0.04f, 0.04f, 0.05f }, white = { 0.95f, 0.95f, 0.92f };
                float centre = Paint3.Smooth(0.17f, 0.11f, y) * Paint3.Smooth(0.85f, 0.7f, r);
                float lobe = Paint3.Smooth(0.08f, 0.0f, Math.Abs(y - 0.3f - 0.32f * r) - 0.07f) * Paint3.Smooth(0.12f, 0.25f, r) * Paint3.Smooth(0.92f, 0.8f, r);
                float[] c = Paint3.Mix(white, black, Math.Max(centre, lobe));
                return Clear(c, 0.9f * Paint3.Smooth(1f, 0.88f, r) + 0.1f);
            };
            return k;
        }

        /// <summary>Altum angelfish, Pterophyllum altum: very tall, silver with brown-red bars, long trailing fins.</summary>
        static Kind Angelfish()
        {
            Kind k = new Kind();
            k.Name = "Altum angelfish";
            k.Length = 0.26f;
            k.S = new[] { 0f, 0.03f, 0.08f, 0.15f, 0.25f, 0.4f, 0.55f, 0.7f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.025f, 0.07f, 0.15f, 0.24f, 0.31f, 0.345f, 0.32f, 0.25f, 0.16f, 0.09f, 0.07f };
            k.W = new[] { 0.012f, 0.03f, 0.045f, 0.055f, 0.06f, 0.06f, 0.055f, 0.045f, 0.033f, 0.025f, 0.02f };
            k.C = new[] { -0.07f, -0.07f, -0.06f, -0.03f, 0f, 0.015f, 0.015f, 0.01f, 0f, 0f, 0f };
            k.WidthPower = 0.6f;
            k.TailLength = 0.38f; k.TailHeight = 0.34f; k.TailShape = 2;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.3f, 0.88f, 0.75f, 30, 0.3f, 0.62f, 0.82f, 0.88f, 0.78f, 0.6f, 0.42f, 0.26f),
                new FinSpec(FinType.Anal, 0.4f, 0.9f, 0.75f, 26, 0.32f, 0.62f, 0.8f, 0.8f, 0.65f, 0.45f, 0.26f),
                new FinSpec(FinType.Pectoral, 0.25f, 0.25f, 0f, 10, 0.15f),
                new FinSpec(FinType.Pelvic, 0.32f, 0.32f, 0f, 4, 0.85f)
            };
            k.EyeS = 0.15f; k.EyeY = 0.12f; k.EyeR = 0.045f;
            k.Iris = new[] { 0.85f, 0.22f, 0.08f }; k.EyeRim = new[] { 0.2f, 0.08f, 0.05f };
            k.Iridescence = 0.25f; k.ScaleCount = 40;
            k.Cruise = 0.6f; k.Beat = 1.6f; k.Amplitude = 0.03f; k.Waves = 0.7f; k.TurnRate = 1.6f;
            k.Hovers = true; k.HoverMax = 6; k.GoalMin = 6; k.GoalMax = 14;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] belly = { 0.82f, 0.8f, 0.74f }, silver = { 0.72f, 0.71f, 0.66f }, back = { 0.58f, 0.54f, 0.45f };
                float[] c = Paint3.Mix(belly, silver, Paint3.Smooth(0.1f, 0.4f, v));
                c = Paint3.Mix(c, back, Paint3.Smooth(0.72f, 1f, v) * 0.6f);
                c = Paint3.Shade(c, 1 + 0.05f * n.At(s * 24, v * 12, 3));
                float[] barColour = { 0.36f, 0.2f, 0.13f };
                float[] centres = { 0.16f, 0.4f, 0.7f, 0.95f }, halves = { 0.035f, 0.05f, 0.045f, 0.02f }, strengths = { 0.9f, 0.85f, 0.8f, 0.5f };
                for (int i = 0; i < 4; i++)
                {
                    float d = Math.Abs(s - centres[i] + 0.03f * (v - 0.5f) + 0.006f * n.At(v * 14, i * 3.1f, 4)) - halves[i];
                    c = Paint3.Mix(c, barColour, Paint3.Smooth(0.012f, -0.008f, d) * strengths[i]);
                }
                return Paint3.Rgba(c, 0.65f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                float[] fin1 = { 0.56f, 0.54f, 0.48f }, bar = { 0.3f, 0.18f, 0.12f };
                switch (fin)
                {
                    case FinType.Dorsal:
                    case FinType.Anal:
                        float inBar = Math.Max(Paint3.Smooth(0.08f, 0.05f, Math.Abs(s - 0.42f)), Paint3.Smooth(0.07f, 0.045f, Math.Abs(s - 0.71f)));
                        float[] c = Paint3.Mix(fin1, bar, inBar * Paint3.Smooth(0.95f, 0.6f, r));
                        c = Paint3.Mix(c, Paint3.Rgb(0.6f, 0.35f, 0.25f), 0.25f * Paint3.Smooth(0.6f, 0.9f, (float)Math.Sin(r * 40 + t * 9) * 0.5f + 0.5f));
                        return Clear(c, 0.3f + 0.4f * inBar);
                    case FinType.Pelvic:
                        return Clear(Paint3.Rgb(0.93f, 0.9f, 0.84f), 0.85f * Paint3.Smooth(1f, 0.9f, r) + 0.1f);
                    case FinType.Caudal:
                        return Clear(Paint3.Mix(bar, fin1, Paint3.Smooth(0.08f, 0.2f, r)), 0.45f);
                    default:
                        return Clear(fin1, 0.15f);
                }
            };
            return k;
        }

        /// <summary>Heckel discus, Symphysodon discus: a round disc, red-brown with blue lines and the dark fifth bar.</summary>
        static Kind Discus()
        {
            Kind k = new Kind();
            k.Name = "Heckel discus";
            k.Length = 0.28f;
            k.S = new[] { 0f, 0.03f, 0.08f, 0.15f, 0.25f, 0.4f, 0.55f, 0.7f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.03f, 0.1f, 0.2f, 0.29f, 0.36f, 0.4f, 0.39f, 0.33f, 0.24f, 0.13f, 0.08f };
            k.W = new[] { 0.015f, 0.04f, 0.06f, 0.075f, 0.085f, 0.088f, 0.082f, 0.068f, 0.05f, 0.034f, 0.026f };
            k.C = new[] { -0.07f, -0.07f, -0.06f, -0.035f, -0.01f, 0f, 0f, 0f, 0f, 0f, 0f };
            k.WidthPower = 0.65f;
            k.TailLength = 0.22f; k.TailHeight = 0.18f; k.TailShape = 0;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.24f, 0.94f, 0.15f, 34, 0.05f, 0.1f, 0.12f, 0.13f, 0.13f, 0.12f, 0.1f, 0.06f),
                new FinSpec(FinType.Anal, 0.42f, 0.94f, 0.15f, 28, 0.05f, 0.1f, 0.12f, 0.12f, 0.1f, 0.06f),
                new FinSpec(FinType.Pectoral, 0.24f, 0.24f, 0f, 10, 0.13f),
                new FinSpec(FinType.Pelvic, 0.33f, 0.33f, 0f, 5, 0.13f)
            };
            k.EyeS = 0.14f; k.EyeY = 0.17f; k.EyeR = 0.04f;
            k.Iris = new[] { 0.9f, 0.14f, 0.06f }; k.EyeRim = new[] { 0.3f, 0.08f, 0.05f };
            k.Iridescence = 0.1f; k.ScaleCount = 60;
            k.Cruise = 0.5f; k.Beat = 1.4f; k.Amplitude = 0.025f; k.Waves = 0.7f; k.TurnRate = 1.3f;
            k.Hovers = true; k.HoverMax = 7; k.GoalMin = 6; k.GoalMax = 14;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] belly = { 0.66f, 0.4f, 0.27f }, body = { 0.55f, 0.28f, 0.17f }, back = { 0.44f, 0.23f, 0.14f };
                float[] c = Paint3.Mix(belly, body, Paint3.Smooth(0f, 0.4f, v));
                c = Paint3.Mix(c, back, Paint3.Smooth(0.7f, 1f, v));
                c = Paint3.Shade(c, 1 + 0.05f * n.At(s * 20, v * 20, 5));
                // Wavy blue-green lines on the head and toward the fins.
                float wave = (float)Math.Sin(v * 46 + 1.5f * Math.Sin(s * 14) + 2 * n.At(s * 8, v * 8, 6));
                float region = Math.Max(Paint3.Smooth(0.34f, 0.18f, s), Math.Max(Paint3.Smooth(0.76f, 0.9f, v), Paint3.Smooth(0.24f, 0.1f, v)));
                c = Paint3.Mix(c, Paint3.Rgb(0.3f, 0.5f, 0.55f), Paint3.Smooth(0.55f, 0.8f, wave) * region * 0.6f);
                // Nine bars: the first through the eye, the fifth (the "Heckel" bar) dark and wide, the last at the tail.
                for (int i = 0; i < 9; i++)
                {
                    float centre = 0.13f + i * 0.1f;
                    float strength = i == 0 ? 0.75f : i == 4 ? 0.95f : i == 8 ? 0.7f : 0.22f;
                    float half = i == 4 ? 0.045f : 0.02f;
                    float d = Math.Abs(s - centre + 0.02f * (v - 0.5f)) - half;
                    c = Paint3.Mix(c, Paint3.Rgb(0.12f, 0.06f, 0.04f), Paint3.Smooth(0.01f, -0.006f, d) * strength);
                }
                return Paint3.Rgba(c, 0.4f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                switch (fin)
                {
                    case FinType.Dorsal:
                    case FinType.Anal:
                        float[] c = Paint3.Mix(Paint3.Rgb(0.48f, 0.3f, 0.2f), Paint3.Rgb(0.25f, 0.55f, 0.6f), Paint3.Smooth(0.5f, 0.85f, (float)Math.Sin(r * 26 + t * 30) * 0.5f + 0.5f) * 0.7f);
                        c = Paint3.Mix(c, Paint3.Rgb(0.12f, 0.06f, 0.04f), Paint3.Smooth(0.06f, 0.03f, Math.Abs(s - 0.53f)));
                        c = Paint3.Mix(c, Paint3.Rgb(0.15f, 0.08f, 0.06f), Paint3.Smooth(0.72f, 0.82f, r));
                        c = Paint3.Mix(c, Paint3.Rgb(0.8f, 0.28f, 0.1f), Paint3.Smooth(0.88f, 0.96f, r));
                        return Clear(c, 0.93f);
                    case FinType.Pelvic:
                        return Clear(Paint3.Mix(Paint3.Rgb(0.4f, 0.6f, 0.65f), Paint3.Rgb(0.85f, 0.3f, 0.12f), Paint3.Smooth(0.2f, 0.5f, t)), 0.9f);
                    case FinType.Caudal:
                        return Clear(Paint3.Rgb(0.55f, 0.36f, 0.26f), 0.6f * Paint3.Smooth(1f, 0.7f, r) + 0.15f);
                    default:
                        return Clear(Paint3.Rgb(0.8f, 0.7f, 0.65f), 0.15f);
                }
            };
            return k;
        }

        /// <summary>Corydoras adolfoi: an armoured catfish, cream with a black eye mask, orange forehead and black back stripe.</summary>
        static Kind Corydoras()
        {
            Kind k = new Kind();
            k.Name = "Adolfo's corydoras";
            k.Length = 0.11f;
            k.S = new[] { 0f, 0.03f, 0.08f, 0.15f, 0.25f, 0.4f, 0.55f, 0.7f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.03f, 0.1f, 0.17f, 0.22f, 0.24f, 0.24f, 0.21f, 0.17f, 0.12f, 0.09f, 0.08f };
            k.W = new[] { 0.03f, 0.09f, 0.13f, 0.15f, 0.15f, 0.14f, 0.12f, 0.09f, 0.06f, 0.045f, 0.04f };
            k.C = new[] { -0.07f, -0.08f, -0.04f, 0f, 0.02f, 0.02f, 0f, -0.02f, -0.02f, -0.02f, -0.02f };
            k.WidthPower = 1f;
            k.TailLength = 0.3f; k.TailHeight = 0.22f; k.TailShape = 3;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.3f, 0.44f, 0.35f, 8, 0.32f, 0.3f, 0.18f),
                new FinSpec(FinType.Dorsal, 0.8f, 0.87f, 0.2f, 2, 0.05f, 0.06f, 0.03f),   // adipose
                new FinSpec(FinType.Anal, 0.66f, 0.78f, 0.3f, 7, 0.1f, 0.1f, 0.05f),
                new FinSpec(FinType.Pectoral, 0.22f, 0.22f, 0f, 8, 0.22f),
                new FinSpec(FinType.Pelvic, 0.45f, 0.45f, 0f, 6, 0.12f)
            };
            k.EyeS = 0.17f; k.EyeY = 0.42f; k.EyeR = 0.04f;
            k.Iris = new[] { 0.6f, 0.55f, 0.45f }; k.EyeRim = new[] { 0.05f, 0.05f, 0.05f };
            k.Iridescence = 0.15f; k.ScaleCount = 22;
            k.Cruise = 1f; k.Beat = 4f; k.Amplitude = 0.04f; k.TurnRate = 3f;
            k.Hovers = true; k.HoverMax = 4; k.GoalMin = 2; k.GoalMax = 6;
            k.Clearance = 0.026f; k.MaxPitch = 0.8f; k.Ceiling = 1.22f;   // up to the surface for air
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] belly = { 0.86f, 0.82f, 0.75f }, cream = { 0.78f, 0.73f, 0.64f }, black = { 0.06f, 0.05f, 0.05f };
                float[] c = Paint3.Mix(belly, cream, Paint3.Smooth(0.1f, 0.4f, v));
                c = Paint3.Shade(c, 1 + 0.05f * n.At(s * 26, v * 12, 7));
                // The seam between the two rows of armour plates.
                float seam = Paint3.Smooth(0.012f, 0f, Math.Abs(v - 0.52f)) * Paint3.Smooth(0.22f, 0.3f, s);
                c = Paint3.Shade(c, 1 - 0.25f * seam);
                float mask = Paint3.Smooth(0.015f, -0.01f, Math.Abs(s - 0.165f) - 0.045f) * Paint3.Smooth(0.3f, 0.4f, v);
                c = Paint3.Mix(c, black, mask);
                float spot = Paint3.Smooth(1.1f, 0.8f, Paint3.Ellipse(s, v, 0.08f, 0.95f, 0.05f, 0.14f));
                c = Paint3.Mix(c, Paint3.Rgb(0.95f, 0.5f, 0.1f), spot * (1 - mask));
                float band = Paint3.Smooth(0.72f, 0.78f, v) * Paint3.Smooth(0.3f, 0.36f, s) * (1 - Paint3.Smooth(0.95f, 0.99f, s));
                c = Paint3.Mix(c, black, band);
                return Paint3.Rgba(c, 0.5f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                if (fin == FinType.Dorsal && s < 0.5f) return Clear(Paint3.Mix(Paint3.Rgb(0.08f, 0.07f, 0.07f), Paint3.Rgb(0.85f, 0.85f, 0.82f), Paint3.Smooth(0.45f, 0.7f, t)), 0.8f - 0.45f * Paint3.Smooth(0.45f, 0.7f, t));
                if (fin == FinType.Pectoral) return Clear(Paint3.Rgb(0.88f, 0.85f, 0.8f), Paint3.Smooth(0.3f, 0f, t) * 0.5f + 0.25f);
                return Clear(Paint3.Rgb(0.88f, 0.86f, 0.82f), 0.25f);
            };
            return k;
        }

        /// <summary>Marbled hatchetfish, Carnegiella strigata: a deep keel, straight back, marbled flanks; lives at the surface.</summary>
        static Kind Hatchetfish()
        {
            Kind k = new Kind();
            k.Name = "Marbled hatchetfish";
            k.Length = 0.075f;
            k.S = new[] { 0f, 0.03f, 0.08f, 0.15f, 0.25f, 0.4f, 0.55f, 0.7f, 0.82f, 0.92f, 1f };
            k.H = new[] { 0.03f, 0.08f, 0.14f, 0.21f, 0.265f, 0.275f, 0.24f, 0.16f, 0.1f, 0.075f, 0.06f };
            k.W = new[] { 0.02f, 0.04f, 0.05f, 0.055f, 0.055f, 0.05f, 0.045f, 0.04f, 0.03f, 0.025f, 0.02f };
            k.C = new[] { 0.01f, 0f, -0.04f, -0.09f, -0.135f, -0.145f, -0.12f, -0.06f, -0.02f, -0.005f, 0f };
            k.WidthPower = 0.6f;
            k.TailLength = 0.3f; k.TailHeight = 0.18f; k.TailShape = 3;
            k.Fins = new[]
            {
                new FinSpec(FinType.Dorsal, 0.7f, 0.78f, 0.3f, 8, 0.1f, 0.1f, 0.05f),
                new FinSpec(FinType.Anal, 0.62f, 0.86f, 0.3f, 14, 0.08f, 0.08f, 0.05f),
                new FinSpec(FinType.Pectoral, 0.2f, 0.2f, 0f, 10, 0.45f),
                new FinSpec(FinType.Pelvic, 0.5f, 0.5f, 0f, 4, 0.05f)
            };
            k.EyeS = 0.12f; k.EyeY = 0.25f; k.EyeR = 0.06f;
            k.Iris = new[] { 0.78f, 0.78f, 0.74f }; k.EyeRim = new[] { 0.12f, 0.12f, 0.1f };
            k.Iridescence = 0.45f; k.ScaleCount = 30;
            k.Cruise = 1.5f; k.Beat = 5f; k.Amplitude = 0.04f; k.TurnRate = 4f;
            k.MaxPitch = 0.2f; k.Ceiling = 1.215f;
            k.Skin = delegate(float s, float v, Noise n)
            {
                float[] silver = { 0.86f, 0.87f, 0.85f }, back = { 0.55f, 0.54f, 0.46f }, dark = { 0.12f, 0.1f, 0.08f };
                float[] c = Paint3.Mix(silver, back, Paint3.Smooth(0.82f, 0.95f, v));
                float m = (float)Math.Sin((s * 1.3f - v * 0.8f) * 28 + 3 * n.At(s * 6, v * 6, 8));
                float marble = Paint3.Smooth(0.35f, 0.7f, m) * Paint3.Smooth(0.66f, 0.55f, v) * Paint3.Smooth(0.12f, 0.25f, s);
                c = Paint3.Mix(c, dark, marble * 0.85f);
                float line = Paint3.Smooth(0.014f, 0.005f, Math.Abs(v - 0.68f + 0.04f * s)) * Paint3.Smooth(0.12f, 0.2f, s);
                c = Paint3.Mix(c, Paint3.Rgb(0.08f, 0.08f, 0.07f), line);
                return Paint3.Rgba(c, 0.85f);
            };
            k.FinColour = delegate(FinType fin, float s, float t, float r)
            {
                return Clear(Paint3.Rgb(0.9f, 0.9f, 0.88f), fin == FinType.Pectoral ? 0.3f : 0.2f);
            };
            return k;
        }
    }
}
