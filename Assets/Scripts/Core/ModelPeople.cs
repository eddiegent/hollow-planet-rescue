using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>The people you rescue, and the hand that catches them.</summary>
    public static partial class Models
    {
        public const int StepFrames = 8;

        static Frame Upright(float y) { return new Frame { O = V(0f, y, 0f), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }; }

        /// <summary>
        /// A trooper in white armour over a black suit, larger than life so you can spot them. Feet at the origin.
        /// Frames 0 to 7 make a full step, or a full kick when they are in the air.
        /// </summary>
        public static MeshData Human(bool inAir, int frame, bool far = false)
        {
            Solid s = Part(far, 0.85f, 0.42f, 0.26f);
            float phase = Mathf.PI * 2f * frame / StepFrames;
            var foot = new Vector3[2]; var knee = new Vector3[2]; var hand = new Vector3[2]; var elbow = new Vector3[2];
            float low = 9f;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f, p = phase + (i == 0 ? 0f : Mathf.PI), swing = Mathf.Sin(p), lift = Mathf.Max(0f, Mathf.Cos(p));
                float thigh = (inAir ? 20f + 32f * swing : 30f * swing) * Mathf.Deg2Rad, bend = (inAir ? 45f - 30f * swing : 10f + 48f * lift) * Mathf.Deg2Rad;
                float wide = inAir ? 0.24f : 0.04f;
                knee[i] = V(side * (0.22f + wide), 1.24f - 0.52f * Mathf.Cos(thigh), 0.52f * Mathf.Sin(thigh));
                foot[i] = knee[i] + V(side * wide * 0.8f, -0.56f * Mathf.Cos(thigh - bend), 0.56f * Mathf.Sin(thigh - bend));
                low = Mathf.Min(low, foot[i].y);
                if (inAir)
                {
                    elbow[i] = V(side * 0.98f, 2.88f + 0.08f * swing, 0.08f);
                    hand[i] = V(side * (0.8f + 0.18f * swing), 3.5f, 0.1f + 0.15f * swing);
                }
                else
                {
                    float arm = -32f * swing * Mathf.Deg2Rad;
                    elbow[i] = V(side * 0.8f, 2.42f - 0.5f * Mathf.Cos(arm), 0.5f * Mathf.Sin(arm));
                    hand[i] = elbow[i] + V(-side * 0.08f, -0.46f * Mathf.Cos(arm + 0.9f), 0.46f * Mathf.Sin(arm + 0.9f));
                }
            }
            // Keep the lowest foot on the ground.
            s.At.O = V(0f, inAir ? 0f : 0.14f - low, 0f);

            Body(s);
            Helmet(s);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                Vector3 hip = V(side * 0.22f, 1.24f, 0f), shoulder = V(side * 0.62f, 2.42f, 0f);
                Limb(s, hip, knee[i], foot[i], 0.2f);
                Limb(s, shoulder, elbow[i], hand[i], 0.155f);
                // Knee guard and boot.
                s.Ball(knee[i] + V(0f, 0f, 0.07f), 0.155f, Solid.Main, 0.95f, 1.15f, 0.85f, 14);
                s.Block(foot[i] + V(0f, -0.115f, 0.09f), 0.33f, 0.07f, 0.56f, 0.03f, Solid.Black);
                s.Ball(foot[i] + V(0f, -0.02f, 0.11f), 0.18f, Solid.Main, 0.88f, 0.8f, 1.5f, 16);
                s.Rim = false;
                s.Block(foot[i] + V(0f, 0.03f, -0.07f), 0.33f, 0.1f, 0.2f, 0.04f, Solid.Main);
                s.Rim = true;
                // Shoulder guard: a dome over a dark ring.
                Vector3 cap = shoulder + V(side * 0.05f, 0.02f, 0f);
                s.Ball(cap, 0.255f, Solid.Main, 1f, 0.95f, 1.05f, 18);
                s.Rim = false;
                s.Turn(Frame.Along(cap + V(side * 0.03f, -0.12f, 0f), V(side * 0.25f, 1f, 0f)), 18, Solid.Black, false, 1f, 1f, P(0f, 0f), P(0.232f, 0f), P(0.262f, 0.03f), P(0.262f, 0.06f), P(0f, 0.06f));
                s.Block(shoulder + V(side * 0.29f, 0.05f, 0f), 0.05f, 0.13f, 0.17f, 0.02f, Solid.Accent);
                Glove(s, elbow[i], hand[i], side);
                s.Rim = true;
            }
            return s.Mesh;
        }

        static void Body(Solid s)
        {
            // Dark suit with ribs at the waist, where it has to bend.
            s.Rim = false;
            var suit = new List<Vector2> { P(0f, 1.3f) };
            for (int i = 0; i <= 10; i++) suit.Add(P(i % 2 == 0 ? 0.335f : 0.365f, 1.45f + i * 0.05f));
            suit.Add(P(0f, 1.96f));
            s.Turn(new Frame { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }, 18, Solid.Black, false, 1f, 0.78f, suit.ToArray());
            s.Rim = true;

            // Chest and back armour in one shell, wider at the shoulders.
            s.Loft(new[] { Ring(1.74f, 0.4f, 0.27f, 0f), Ring(1.78f, 0.44f, 0.3f, 0f), Ring(2f, 0.5f, 0.345f, 0.01f), Ring(2.28f, 0.57f, 0.375f, 0.015f), Ring(2.46f, 0.55f, 0.345f, 0f), Ring(2.58f, 0.4f, 0.27f, -0.01f), Ring(2.65f, 0.25f, 0.2f, -0.02f) }, Solid.Main, 40f);
            s.Loft(new[] { Ring(1.12f, 0.2f, 0.18f, 0f), Ring(1.17f, 0.32f, 0.245f, 0f), Ring(1.3f, 0.39f, 0.285f, 0f), Ring(1.42f, 0.385f, 0.285f, 0f), Ring(1.46f, 0.35f, 0.26f, 0f) }, Solid.Main, 40f);
            s.Rim = false;
            foreach (float x in new[] { -1f, 1f })
            {
                s.Block(V(0.235f * x, 2.29f, 0.35f), V(0.2f, 0f, -0.045f * x), V(0f, 0.155f, 0.012f), V(0.045f * x * 0.25f, 0f, 0.05f), 0.035f, Solid.Main);
                s.Block(V(0.13f * x, 1.86f, 0.285f), 0.22f, 0.13f, 0.09f, 0.03f, Solid.Main);
                // Belt pouches.
                s.Block(V(0.27f * x, 1.45f, 0.24f), V(0.085f, 0f, -0.045f * x), V(0f, 0.075f, 0f), V(0.02f * x, 0f, 0.05f), 0.02f, Solid.Metal);
                s.Block(V(0.37f * x, 1.45f, 0.02f), 0.09f, 0.16f, 0.2f, 0.025f, Solid.Metal);
            }
            s.Turn(new Frame { O = V(0f, 1.46f, 0f), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }, 20, Solid.Black, false, 1f, 0.76f, P(0f, -0.06f), P(0.385f, -0.06f), P(0.4f, -0.04f), P(0.4f, 0.04f), P(0.385f, 0.06f), P(0f, 0.06f));
            s.Block(V(0f, 1.46f, 0.32f), 0.2f, 0.15f, 0.07f, 0.025f, Solid.Steel);
            s.Block(V(0f, 1.46f, 0.355f), 0.08f, 0.05f, 0.02f, 0.008f, Solid.Lamp);
            // Chest controls: a small lit panel and a stripe of colour.
            s.Block(V(-0.2f, 2.07f, 0.355f), 0.2f, 0.1f, 0.05f, 0.015f, Solid.Black);
            for (int i = 0; i < 3; i++) s.Block(V(-0.255f + i * 0.055f, 2.07f, 0.382f), 0.03f, 0.035f, 0.02f, 0.006f, i == 1 ? Solid.Lamp : Solid.Steel);
            s.Block(V(0.24f, 2.355f, 0.4f), V(0.13f, 0f, -0.03f), V(0f, 0.035f, 0f), V(0f, 0f, 0.02f), 0.01f, Solid.Accent);

            // Life support on the back, with two tanks and hoses to the helmet.
            s.Rim = true;
            s.Block(V(0f, 2.16f, -0.46f), 0.62f, 0.7f, 0.24f, 0.06f, Solid.Metal);
            foreach (float x in new[] { -1f, 1f }) s.Capsule(V(0.185f * x, 1.93f, -0.6f), V(0.185f * x, 2.38f, -0.6f), 0.115f, Solid.Main, 14);
            s.Rim = false;
            foreach (float x in new[] { -1f, 1f })
            {
                s.Rod(V(0.185f * x, 2.03f, -0.6f), V(0.185f * x, 2.08f, -0.6f), 0.122f, 0.122f, Solid.Accent, 14);
                s.Pipe(Curve.Sample(new[] { V(0.2f * x, 2.46f, -0.5f), V(0.34f * x, 2.68f, -0.34f), V(0.34f * x, 2.78f, -0.02f), V(0.27f * x, 2.79f, 0.2f) }, 10), 0.038f, 8, false, Solid.Black);
            }
            for (int i = 0; i < 4; i++) s.Block(V(0f, 1.95f + i * 0.09f, -0.585f), 0.13f, 0.035f, 0.03f, 0.01f, Solid.Black);
            s.Turn(new Frame { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }, 14, Solid.Black, false, 1f, 1f, P(0f, 2.55f), P(0.22f, 2.55f), P(0.24f, 2.6f), P(0.2f, 2.64f), P(0.225f, 2.69f), P(0.19f, 2.73f), P(0f, 2.78f));
            s.Rim = true;
        }

        /// <summary>One level of the body armour.</summary>
        static Vector3[] Ring(float y, float half, float deep, float z)
        {
            const int n = 22;
            var p = new Vector3[n];
            for (int i = 0; i < n; i++) { float a = Mathf.PI * 2f * i / n; p[i] = V(Squash(Mathf.Sin(a)) * half, y, z + Squash(Mathf.Cos(a)) * deep); }
            return p;
        }

        /// <summary>A smooth shell with a brow, one wide dark visor, a jaw guard with side filters, and a crest.</summary>
        static void Helmet(Solid s)
        {
            Frame f = new Frame { O = V(0f, 0f, 0f), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward };
            s.Turn(f, 26, Solid.Main, false, 1f, 1.06f, P(0f, 2.68f), P(0.33f, 2.68f), P(0.375f, 2.71f), P(0.395f, 2.8f), P(0.415f, 2.95f), P(0.42f, 3.08f), P(0.405f, 3.2f), P(0.36f, 3.32f), P(0.28f, 3.42f), P(0.16f, 3.49f), P(0f, 3.515f));
            s.Rim = false;
            // Visor, with a dark seal around it and a brow above.
            Vector3 centre = V(0f, 3.05f, 0.02f);
            var seal = new List<Vector3>();
            for (int i = 0; i <= 14; i++) seal.Add(Face(Mathf.Lerp(-1.2f, 1.2f, i / 14f), 3.16f, 0.438f));
            for (int i = 14; i >= 0; i--) seal.Add(Face(Mathf.Lerp(-1.2f, 1.2f, i / 14f), 2.965f - 0.03f * Mathf.Cos(Mathf.Lerp(-1.2f, 1.2f, i / 14f) * 2.6f), 0.438f));
            s.Pipe(seal, 0.022f, 6, true, Solid.Black);
            const int n = 14;
            var glass = new Vector3[n + 1, 5];
            for (int i = 0; i <= n; i++)
                for (int j = 0; j < 5; j++)
                {
                    float a = Mathf.Lerp(-1.19f, 1.19f, (float)i / n), v = j / 4f;
                    glass[i, j] = Face(a, Mathf.Lerp(2.965f - 0.03f * Mathf.Cos(a * 2.6f), 3.16f, v), 0.436f + 0.02f * Mathf.Sin(v * Mathf.PI));
                }
            s.Sheet(glass, centre + V(0f, 0f, 9f), Solid.Glass);
            s.Pipe(Curve.Sample(new[] { Face(-1.35f, 3.13f, 0.43f), Face(-0.7f, 3.215f, 0.44f), Face(0f, 3.235f, 0.445f), Face(0.7f, 3.215f, 0.44f), Face(1.35f, 3.13f, 0.43f) }, 14), 0.032f, 8, false, Solid.Main);
            // Jaw, breathing slits, filters and ear pieces.
            s.Block(V(0f, 2.81f, 0.4f), 0.24f, 0.17f, 0.13f, 0.045f, Solid.Main);
            for (int i = 0; i < 4; i++) s.Block(V(-0.066f + i * 0.044f, 2.81f, 0.467f), 0.02f, 0.1f, 0.02f, 0.006f, Solid.Black);
            foreach (float x in new[] { -1f, 1f })
            {
                Vector3 at = V(0.25f * x, 2.79f, 0.27f), way = V(0.42f * x, -0.06f, 1f).normalized;
                s.Turn(Frame.Along(at, way), 14, Solid.Steel, false, 1f, 1f, P(0f, 0f), P(0.088f, 0f), P(0.088f, 0.11f), P(0.075f, 0.13f), P(0.06f, 0.13f), P(0.055f, 0.105f), P(0f, 0.105f));
                s.Rod(at + way * 0.09f, at + way * 0.112f, 0.055f, 0.055f, Solid.Black, 10);
                s.Turn(Frame.Along(V(0.38f * x, 3.02f, -0.03f), V(x, 0f, 0f)), 16, Solid.Metal, false, 1f, 1f, P(0f, 0f), P(0.13f, 0f), P(0.13f, 0.06f), P(0.11f, 0.08f), P(0f, 0.08f));
                s.Rod(V(0.45f * x, 3.02f, -0.03f), V(0.475f * x, 3.02f, -0.03f), 0.055f, 0.05f, Solid.Accent, 12);
            }
            s.Rod(V(0.42f, 3.06f, -0.1f), V(0.45f, 3.62f, -0.2f), 0.016f, 0.008f, Solid.Metal, 6);
            // Crest, so you can tell which way they are facing.
            s.Rim = true;
            s.Loft(new[] { Crest(3.4f, 0.055f, 0.3f), Crest(3.52f, 0.048f, 0.29f), Crest(3.57f, 0.03f, 0.22f) }, Solid.Accent, 30f);
        }

        static Vector3 Face(float a, float y, float r) { return V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r * 1.06f); }

        static Vector3[] Crest(float y, float half, float deep) { return Oct(V(0f, y, -0.03f), Vector3.right * half, Vector3.forward * deep, 0.3f); }

        static void Limb(Solid s, Vector3 a, Vector3 b, Vector3 c, float r)
        {
            s.Rim = false;
            s.Capsule(a, b, r * 0.72f, Solid.Black, 10); s.Capsule(b, c, r * 0.68f, Solid.Black, 10);
            s.Rim = true;
            s.Sleeve(Vector3.Lerp(a, b, 0.14f), Vector3.Lerp(a, b, 0.82f), r * 1.14f, r, Solid.Main, 16);
            s.Sleeve(Vector3.Lerp(b, c, 0.18f), Vector3.Lerp(b, c, 0.88f), r * 1.12f, r * 0.9f, Solid.Main, 16);
            s.Rim = false;
            Vector3 way = (c - b).normalized, mid = Vector3.Lerp(b, c, 0.72f);
            s.Rod(mid, mid + way * (r * 0.22f), r * 1.03f, r * 1.02f, Solid.Metal, 16);
            s.Rim = true;
        }

        /// <summary>A fist in a dark glove.</summary>
        static void Glove(Solid s, Vector3 elbow, Vector3 hand, float side)
        {
            Vector3 way = (hand - elbow).normalized, x = Geo.Tangent(V(1f, 0f, 0f), way), z = Vector3.Cross(x, way);
            s.Block(hand + way * 0.05f, x * 0.055f, way * 0.09f, z * 0.095f, 0.03f, Solid.Black);
            for (int i = 0; i < 4; i++)
            {
                Vector3 k = hand + way * 0.13f + z * (-0.072f + i * 0.048f), tip = k + way * 0.035f - x * (0.075f * side);
                s.Capsule(k, tip, 0.03f, Solid.Black, 7);
            }
            s.Capsule(hand + z * 0.09f, hand + way * 0.09f + z * 0.13f - x * (0.03f * side), 0.032f, Solid.Black, 7);
            s.Block(hand + way * 0.05f + x * (0.062f * side), x * 0.012f, way * 0.055f, z * 0.06f, 0.008f, Solid.Main);
        }

        /// <summary>The grappling hand, pointing along +Z.</summary>
        public static MeshData Hand(bool open)
        {
            var s = new Solid();
            // Palm, with a plate on its back and a pad and a lamp inside.
            s.Loft(new[] { Palm(-0.45f, 0.5f, 0.2f), Palm(-0.35f, 0.6f, 0.25f), Palm(0.3f, 0.76f, 0.27f), Palm(0.75f, 0.78f, 0.24f), Palm(0.88f, 0.72f, 0.17f) }, Solid.Main, 25f);
            s.Rim = false;
            s.Block(V(0f, 0.27f, 0.2f), 1.05f, 0.1f, 0.8f, 0.045f, Solid.Accent);
            foreach (float x in new[] { -0.42f, 0.42f }) foreach (float z in new[] { -0.08f, 0.48f }) s.Bolt(V(x, 0.32f, z), Vector3.up, 0.045f, Solid.Steel);
            s.Block(V(0f, -0.25f, 0.2f), 1.1f, 0.08f, 0.85f, 0.04f, Solid.Black);
            s.Turn(Frame.Along(V(0f, -0.26f, 0.2f), Vector3.down), 18, Solid.Steel, false, 1f, 1f, P(0f, 0f), P(0.24f, 0f), P(0.24f, 0.07f), P(0.19f, 0.07f), P(0.17f, 0.04f), P(0f, 0.04f));
            s.Rod(V(0f, -0.29f, 0.2f), V(0f, -0.32f, 0.2f), 0.16f, 0.14f, Solid.Lamp, 16);
            s.Rim = true;

            // Wrist: a swivel, a cuff and the end of the cable.
            Frame back = Frame.Along(V(0f, 0f, -0.4f), Vector3.back);
            s.Turn(back, 22, Solid.Accent, false, 1f, 1f, P(0f, -0.1f), P(0.34f, -0.1f), P(0.34f, 0.08f), P(0.47f, 0.12f), P(0.5f, 0.2f), P(0.5f, 0.42f), P(0.46f, 0.5f), P(0.38f, 0.55f), P(0.3f, 0.95f), P(0.26f, 1.02f), P(0.2f, 1.1f), P(0f, 1.1f));
            s.Rim = false;
            s.Turn(back, 22, Solid.Black, false, 1f, 1f, P(0f, 0.27f), P(0.515f, 0.27f), P(0.515f, 0.35f), P(0f, 0.35f));
            for (int i = 0; i < 6; i++) { Vector3 d = V(Mathf.Cos(i * 1.047f), Mathf.Sin(i * 1.047f), 0f); s.Rod(d * 0.36f + V(0f, 0f, -0.92f), d * 0.27f + V(0f, 0f, -1.38f), 0.035f, 0.035f, Solid.Steel, 6); }
            s.Rim = true;

            for (int i = 0; i < 4; i++)
            {
                float x = -0.6f + 0.4f * i, spread = open ? x * 0.5f : 0f;
                Vector3 knuckle = V(x, 0f, 0.85f), mid = V(x + spread, open ? 0.15f : -0.1f, 1.7f), tip = open ? V(x + spread * 1.8f, -0.1f, 2.4f) : V(x, -0.85f, 1.4f);
                Finger(s, knuckle, mid, tip, 0.17f);
            }
            Vector3 root = V(0.62f, -0.05f, -0.05f), bend = open ? V(1.25f, -0.02f, 0.3f) : V(0.98f, -0.32f, 0.35f);
            Finger(s, root, bend, open ? V(1.75f, -0.05f, 0.85f) : V(0.72f, -0.68f, 0.85f), 0.18f);
            return s.Mesh;
        }

        static Vector3[] Palm(float z, float half, float tall) { return Oct(V(0f, 0f, z), Vector3.right * half, Vector3.up * tall, 0.35f); }

        /// <summary>Two armoured bones, with metal knuckles between them and a dark, soft tip.</summary>
        static void Finger(Solid s, Vector3 a, Vector3 b, Vector3 c, float r)
        {
            s.Sleeve(Vector3.Lerp(a, b, 0.14f), Vector3.Lerp(a, b, 0.86f), r, r * 0.92f, Solid.Main, 12);
            s.Sleeve(Vector3.Lerp(b, c, 0.18f), Vector3.Lerp(b, c, 0.8f), r * 0.88f, r * 0.76f, Solid.Accent, 12);
            s.Ball(c + (b - c) * 0.1f, r * 0.72f, Solid.Black, 1f, 1f, 1f, 10);
            s.Rim = false;
            foreach (Vector3 j in new[] { a, b })
            {
                s.Ball(j, r * 0.8f, Solid.Metal, 1f, 1f, 1f, 12);
                Vector3 x = Geo.Tangent(Vector3.right, (b - a).normalized);
                s.Rod(j - x * r * 0.98f, j + x * r * 0.98f, r * 0.42f, r * 0.42f, Solid.Steel, 8);
            }
            s.Rod(Vector3.Lerp(a, c, 0.02f) + V(0f, r * 0.75f, 0f), b + V(0f, r * 0.8f, 0f), r * 0.16f, r * 0.16f, Solid.Steel, 6);
            s.Rim = true;
        }
    }
}
