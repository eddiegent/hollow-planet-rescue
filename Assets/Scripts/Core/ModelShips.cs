using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>The two enemy ships.</summary>
    public static partial class Models
    {
        static readonly Color MainDark = new Color(0.82f, 0f, 0f, 1f), AccentDark = new Color(0.86f, 1f, 0f, 1f);

        /// <summary>A builder for one of two versions of a shape: full detail, or a lighter one for when it is far away.</summary>
        static Solid Part(bool far, float near, float coarse, float least) { return far ? new Solid(coarse, least) : new Solid(near); }

        /// <summary>A saucer with a glass canopy, three engine pods and three folding arms that hold a person.</summary>
        public static MeshData Lander(bool far = false)
        {
            Solid s = Part(far, 0.8f, 0.4f, 0.45f);
            s.Turn(Frame.World, 40, Solid.Main, false, 1f, 1f, P(0f, -0.74f), P(1.3f, -0.74f), P(1.36f, -0.68f), P(2.3f, -0.47f), P(3f, -0.24f), P(3.2f, -0.14f), P(3.2f, -0.13f),
                P(3.12f, -0.1f), P(3.12f, 0.02f), P(3.2f, 0.05f), P(3.2f, 0.06f), P(3.02f, 0.17f), P(2.5f, 0.49f), P(1.7f, 0.87f), P(0.9f, 1.08f), P(0f, 1.12f));

            s.Rim = false;
            // Armour plates in two rings, with dark gaps between them.
            for (int i = 0; i < 12; i++)
                s.Panel(i * 30f + 1.6f, i * 30f + 28.4f, 0.055f, 0.04f, i % 4 == 1 ? MainDark : Solid.Main, P(3.03f, 0.165f), P(2.78f, 0.32f), P(2.54f, 0.465f));
            for (int i = 0; i < 8; i++)
                s.Panel(i * 45f + 2f, i * 45f + 43f, 0.06f, 0.045f, i == 4 ? Solid.Accent : i % 3 == 0 ? MainDark : Solid.Main, P(2.44f, 0.52f), P(2.1f, 0.69f), P(1.78f, 0.835f));
            for (int i = 0; i < 9; i++)
                s.Panel(i * 40f + 2f, i * 40f + 38f, 0.05f, 0.04f, i % 3 == 0 ? AccentDark : MainDark, P(1.45f, -0.665f), P(1.9f, -0.565f), P(2.35f, -0.465f));
            // A row of lit ports around the waist.
            for (int i = 0; i < 30; i++)
            {
                Vector3 d = Spoke(i * 12f + 6f), side = V(d.z, 0f, -d.x);
                s.Block(d * 3.12f + V(0f, -0.04f, 0f), side * 0.085f, V(0f, 0.028f, 0f), d * 0.025f, 0.012f, i % 5 == 0 ? Solid.Lamp : Solid.Light);
            }
            // Cooling slits behind the canopy.
            foreach (float a in new[] { 152f, 208f })
                for (int k = 0; k < 4; k++)
                {
                    Vector3 d = Spoke(a + (k - 1.5f) * 5.5f), t = (d * -0.36f + V(0f, 0.17f, 0f)).normalized;
                    s.Block(d * 2.12f + V(0f, 0.75f, 0f), t * 0.2f, V(d.z, 0f, -d.x) * 0.045f, Vector3.Cross(t, V(d.z, 0f, -d.x)) * 0.03f, 0.015f, Solid.Black);
                }

            // The canopy sits in a metal ring, held by three ribs.
            s.Rim = true;
            s.Ball(V(0f, 0.85f, 0.55f), 0.95f, Solid.Glass, 1f, 0.72f, 1.25f, 28);
            s.Rim = false;
            var ring = new List<Vector3>();
            for (int i = 0; i < 36; i++) { float a = i * Mathf.PI / 18f; ring.Add(V(Mathf.Sin(a) * 0.93f, 0.99f - 0.1f * Mathf.Cos(a), 0.55f + Mathf.Cos(a) * 1.17f)); }
            s.Pipe(ring, 0.065f, 8, true, Solid.Metal);
            foreach (float x in new[] { -0.42f, 0f, 0.42f })
            {
                var rib = new List<Vector3>();
                float wide = Mathf.Sqrt(1f - x * x / 0.9f);
                for (int i = 0; i <= 14; i++) { float a = Mathf.Lerp(-1.35f, 1.35f, i / 14f); rib.Add(V(x, 0.85f + Mathf.Cos(a) * 0.695f * wide, 0.55f + Mathf.Sin(a) * 1.2f * wide)); }
                s.Pipe(rib, 0.032f, 6, false, Solid.Metal);
            }
            // Something inside is awake.
            s.Ball(V(0f, 1.3f, 1.42f), 0.075f, Solid.Light, 4.2f, 0.7f, 1f, 12);

            // A fin and two aerials at the back.
            s.Rim = true;
            s.Loft(new[] { Fin(1f, -1.95f, -0.42f, 0.13f, 0.95f), Fin(1.3f, -1.95f, -0.75f, 0.11f, 1f), Fin(1.62f, -1.95f, -1.35f, 0.05f, 1f) }, Solid.Accent, 30f);
            s.Rim = false;
            s.Rod(V(0.32f, 1.05f, -1.1f), V(0.42f, 1.95f, -1.35f), 0.035f, 0.012f, Solid.Metal, 6);
            s.Ball(V(0.42f, 1.96f, -1.35f), 0.045f, Solid.Lamp, 1f, 1f, 1f, 8);
            s.Block(V(-0.42f, 1.12f, -0.75f), 0.34f, 0.16f, 0.5f, 0.05f, Solid.Metal);

            for (int i = 0; i < 3; i++)
            {
                s.At = Frame.Turned(Vector3.up, i * 120f + 180f);
                Pod(s);
                s.At = Frame.Turned(Vector3.up, i * 120f + 240f);
                Arm(s);
            }

            // Underneath: a lens to search with, ribs, and pipes between the arms.
            s.At = Frame.World;
            s.Rim = true;
            s.Turn(Frame.World, 24, Solid.Metal, false, 1f, 1f, P(0f, -1.08f), P(0.42f, -1.08f), P(0.52f, -1.02f), P(0.56f, -0.92f), P(0.86f, -0.86f), P(0.94f, -0.78f), P(0.94f, -0.7f), P(0f, -0.7f));
            s.Rim = false;
            s.Ball(V(0f, -1.06f, 0f), 0.3f, Solid.Glass, 1f, 0.6f, 1f, 16);
            s.Pipe(Circle(0.36f, -1.09f, 24), 0.04f, 6, true, Solid.Lamp);
            s.Pipe(Circle(1.12f, -0.78f, 32), 0.05f, 6, true, Solid.Black);
            for (int i = 0; i < 12; i++) s.Bolt(Spoke(i * 30f) * 0.75f + V(0f, -0.9f, 0f), Vector3.down, 0.045f, Solid.Steel);
            return s.Mesh;
        }

        static Vector3 Spoke(float degrees) { return V(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad)); }

        /// <summary>One level of a tail fin: a long, thin wedge from z0 to z1.</summary>
        static Vector3[] Fin(float y, float z0, float z1, float half, float round)
        {
            float l = z1 - z0;
            return new[] { V(-half * 0.6f, y, z0), V(half * 0.6f, y, z0), V(half, y, z0 + l * 0.3f), V(half * 0.8f * round, y, z0 + l * 0.7f), V(0f, y, z1), V(-half * 0.8f * round, y, z0 + l * 0.7f), V(-half, y, z0 + l * 0.3f) };
        }

        /// <summary>An engine pod on the edge of the saucer, along +Z, with a thruster below.</summary>
        static void Pod(Solid s)
        {
            Frame along = Frame.Along(V(0f, -0.1f, 1.95f), Vector3.forward);
            s.Rim = true;
            s.Turn(along, 20, Solid.Accent, false, 1f, 1f, P(0f, 0f), P(0.2f, 0f), P(0.4f, 0.22f), P(0.48f, 0.55f), P(0.485f, 0.72f));
            s.Turn(along, 20, Solid.Accent, false, 1f, 1f, P(0.485f, 0.78f), P(0.49f, 1f), P(0.485f, 1.3f), P(0.45f, 1.62f), P(0.4f, 1.8f), P(0.36f, 1.83f), P(0.31f, 1.8f), P(0.29f, 1.66f), P(0f, 1.66f));
            s.Rim = false;
            s.Turn(along, 20, Solid.Black, false, 1f, 1f, P(0f, 0.7f), P(0.455f, 0.7f), P(0.455f, 0.8f), P(0f, 0.8f));
            // Fan blades in the mouth.
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 d = V(Mathf.Cos(a), Mathf.Sin(a), 0f), e = V(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                s.Block(d * 0.17f + V(0f, -0.1f, 3.64f), d * 0.12f, (e + V(0f, 0f, 0.6f)).normalized * 0.05f, (V(0f, 0f, 1f) - e * 0.6f).normalized * 0.012f, 0.006f, Solid.Steel);
            }
            s.Ball(V(0f, -0.1f, 3.64f), 0.09f, Solid.Steel, 1f, 1f, 1.5f, 12);
            foreach (float x in new[] { -1f, 1f })
                for (int k = 0; k < 3; k++) s.Block(V(0.475f * x, -0.02f, 2.95f + k * 0.13f), 0.05f, 0.24f, 0.05f, 0.015f, Solid.Black);
            s.Rim = true;
            Frame down = Frame.Along(V(0f, -0.4f, 2.95f), Vector3.down);
            s.Turn(down, 20, Solid.Metal, false, 1f, 1f, P(0f, 0f), P(0.3f, 0f), P(0.34f, 0.12f), P(0.34f, 0.16f), P(0.43f, 0.36f), P(0.43f, 0.4f), P(0.37f, 0.4f), P(0.26f, 0.2f), P(0f, 0.2f));
            s.Rim = false;
            s.Turn(down, 16, Solid.Light, false, 1f, 1f, P(0f, 0.21f), P(0.24f, 0.21f), P(0.16f, 0.3f), P(0f, 0.36f));
            // The bracket that holds it on.
            s.Block(V(0f, -0.2f, 2.3f), 0.46f, 0.36f, 0.5f, 0.07f, Solid.Metal);
        }

        /// <summary>A folding arm along +Z: two struts, a piston, a forearm and a pair of padded claws.</summary>
        static void Arm(Solid s)
        {
            Vector3 a = V(0f, -0.6f, 1.2f), b = V(0f, -1.75f, 2.15f), c = V(0f, -3.5f, 1.55f), d = V(0f, -4.25f, 0.72f), x = Vector3.right;
            s.Rim = true;
            s.Block(a + V(0f, 0.02f, 0f), 0.62f, 0.4f, 0.5f, 0.08f, Solid.Metal);
            foreach (float side in new[] { -0.2f, 0.2f }) Strut(s, a + x * side, b + x * side, 0.1f, 0.24f, Solid.Metal);
            Joint(s, b, 0.34f, 0.29f, Solid.Accent);
            // Forearm, thicker towards the elbow.
            Vector3 y = (c - b).normalized, z = Vector3.Cross(x, y);
            float l = (c - b).magnitude;
            var rings = new List<Vector3[]>();
            foreach (Vector3 k in new[] { V(0.12f, 0.1f, 0.14f), V(0.2f, 0.19f, 0.23f), V(0.45f, 0.2f, 0.22f), V(0.8f, 0.15f, 0.15f), V(0.92f, 0.1f, 0.1f) }) rings.Add(Oct(b + y * (l * k.x), x * k.y, z * k.z, 0.35f));
            s.Loft(rings, Solid.Main, 25f);
            Joint(s, c, 0.25f, 0.2f, Solid.Metal);
            s.Rim = false;
            // Piston: a dark sleeve and a bright rod.
            Vector3 from = a + V(0f, -0.14f, 0.32f), to = b + y * 0.5f + z * (Vector3.Dot(z, Vector3.forward) > 0f ? 0.26f : -0.26f);
            s.Rod(from, Vector3.Lerp(from, to, 0.6f), 0.085f, 0.085f, Solid.Metal, 10);
            s.Rod(Vector3.Lerp(from, to, 0.5f), to, 0.045f, 0.045f, Solid.Steel, 8);
            s.Ball(to, 0.09f, Solid.Metal, 1f, 1f, 1f, 10);
            s.Block(Vector3.Lerp(b, c, 0.42f) - z * (Vector3.Dot(z, Vector3.forward) > 0f ? -0.2f : 0.2f), x * 0.11f, y * 0.3f, z * 0.03f, 0.02f, Solid.Black);
            s.Rim = true;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 root = c + x * (0.1f * side), knuckle = Vector3.Lerp(c, d, 0.55f) + x * (0.24f * side) + V(0f, -0.05f, 0.12f), tip = d + x * (0.12f * side);
                Strut(s, root, knuckle, 0.12f, 0.17f, Solid.Accent);
                Strut(s, knuckle, tip, 0.1f, 0.13f, Solid.Accent);
                s.Ball(knuckle, 0.1f, Solid.Metal, 1f, 1f, 1f, 10);
                s.Rim = false;
                s.Ball(tip + V(0f, 0.02f, -0.03f), 0.1f, Solid.Black, 0.9f, 1.2f, 0.7f, 10);
                s.Rim = true;
            }
        }

        /// <summary>A drum joint across X with a capped pin through it.</summary>
        static void Joint(Solid s, Vector3 at, float half, float r, Color c)
        {
            Vector3 x = Vector3.right;
            s.Sleeve(at - x * half, at + x * half, r, r, c, 18);
            s.Rim = false;
            s.Rod(at - x * (half + 0.04f), at + x * (half + 0.04f), r * 0.5f, r * 0.5f, Solid.Steel, 6);
            s.Rod(at - x * (half * 0.12f), at + x * (half * 0.12f), r * 1.04f, r * 1.04f, Solid.Black, 18);
            s.Rim = true;
        }

        /// <summary>A bevelled bar between two points, w across X and d the other way.</summary>
        static void Strut(Solid s, Vector3 a, Vector3 b, float w, float d, Color c)
        {
            Vector3 y = (b - a).normalized, x = Geo.Tangent(Vector3.right, y), z = Vector3.Cross(x, y);
            s.Block((a + b) * 0.5f, x * (w / 2f), (b - a) * 0.5f, z * (d / 2f), Mathf.Min(w, d) * 0.25f, c);
        }

        /// <summary>Eight points around a box with its corners cut off.</summary>
        static Vector3[] Oct(Vector3 at, Vector3 x, Vector3 y, float cut)
        {
            float k = 1f - cut;
            return new[] { at + x + y * k, at + x * k + y, at - x * k + y, at - x + y * k, at - x - y * k, at - x * k - y, at + x * k - y, at + x - y * k };
        }

        /// <summary>One cut through a round-cornered body: a squashed circle that is flatter on its sides.</summary>
        static Vector3[] Rib(float z, float half, float tall, float low, float y, int n)
        {
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / n, c = Mathf.Cos(a), q = Mathf.Sin(a);
                p[i] = V(Squash(c) * half, y + Squash(q) * (q > 0f ? tall : low), z);
            }
            return p;
        }

        static float Squash(float v) { return (v < 0f ? -1f : 1f) * Mathf.Sqrt(Mathf.Sqrt(Mathf.Abs(v) * Mathf.Abs(v) * Mathf.Abs(v))); }

        /// <summary>A hard-edged attack ship with four forward-swept wings. Nose along +Z.</summary>
        public static MeshData Mutant(bool far = false)
        {
            Solid s = Part(far, 0.85f, 0.45f, 0.4f);
            s.Loft(new[]
            {
                Rib(-1.75f, 0.62f, 0.4f, 0.4f, 0f, 16), Rib(-1.6f, 0.76f, 0.5f, 0.48f, 0f, 16), Rib(-0.9f, 0.84f, 0.56f, 0.5f, 0f, 16), Rib(0.3f, 0.82f, 0.56f, 0.5f, 0f, 16),
                Rib(1.2f, 0.58f, 0.44f, 0.4f, -0.02f, 16), Rib(2.2f, 0.34f, 0.27f, 0.28f, -0.05f, 16), Rib(3.2f, 0.18f, 0.15f, 0.17f, -0.07f, 16), Rib(4f, 0.07f, 0.06f, 0.06f, -0.08f, 16), Rib(4.1f, 0.03f, 0.03f, 0.03f, -0.08f, 16)
            }, Solid.Main, 32f);
            // A raised spine, running back from the canopy.
            s.Loft(new[] { Rib(-1.85f, 0.16f, 0.5f, 0.3f, 0.52f, 10), Rib(-1.2f, 0.2f, 0.5f, 0.3f, 0.5f, 10), Rib(0f, 0.2f, 0.34f, 0.3f, 0.5f, 10), Rib(0.85f, 0.16f, 0.22f, 0.3f, 0.42f, 10) }, Solid.Accent, 35f);
            // Canopy: dark glass in a frame.
            s.Ball(V(0f, 0.34f, 1.35f), 0.36f, Solid.Glass, 0.9f, 0.95f, 2.6f, 24);
            s.Rim = false;
            foreach (float z in new[] { 0.95f, 1.45f, 1.9f })
            {
                float k = Mathf.Sqrt(1f - (z - 1.35f) * (z - 1.35f) / 0.876f);
                var hoop = new List<Vector3>();
                for (int i = 0; i <= 12; i++) { float a = Mathf.PI * i / 12f; hoop.Add(V(Mathf.Cos(a) * 0.332f * k, 0.34f + Mathf.Sin(a) * 0.35f * k, z)); }
                s.Pipe(hoop, 0.025f, 6, false, Solid.Metal);
            }
            s.Block(V(0f, 0.36f, 2.02f), 0.36f, 0.045f, 0.05f, 0.015f, Solid.Light);
            // Sensors under the nose, and slits on its flanks.
            s.Ball(V(0f, -0.3f, 2.1f), 0.14f, Solid.Glass, 1f, 0.8f, 1.4f, 12);
            foreach (float x in new[] { -1f, 1f })
            {
                for (int k = 0; k < 4; k++) s.Block(V(x * (0.83f - 0.01f * k), 0.12f, -0.95f + k * 0.2f), 0.07f, 0.2f, 0.07f, 0.015f, Solid.Black);
                // Air intakes at the shoulders.
                s.Rim = true;
                s.Block(V(x * 0.78f, -0.18f, 0.55f), 0.4f, 0.4f, 1.1f, 0.09f, AccentDark);
                s.Rim = false;
                s.Block(V(x * 0.78f, -0.18f, 1.09f), 0.28f, 0.28f, 0.06f, 0.03f, Solid.Black);
                foreach (float y in new[] { -0.26f, -0.1f }) s.Block(V(x * 0.78f, y, 1.12f), 0.3f, 0.025f, 0.05f, 0.008f, Solid.Steel);
            }
            s.Rim = true;

            foreach (float roll in new[] { 28f, -28f, 152f, 208f })
            {
                s.At = Frame.Turned(Vector3.forward, roll);
                Wing(s);
            }
            s.At = Frame.World;
            foreach (float x in new[] { -0.55f, 0.55f })
            {
                Frame back = Frame.Along(V(x, 0f, -1.45f), Vector3.back);
                s.Turn(back, 20, Solid.Metal, false, 1f, 1f, P(0f, 0f), P(0.36f, 0f), P(0.4f, 0.1f), P(0.4f, 0.35f), P(0.44f, 0.38f), P(0.44f, 0.5f), P(0.4f, 0.53f), P(0.41f, 1.08f), P(0.44f, 1.12f), P(0.44f, 1.2f), P(0.36f, 1.2f), P(0.28f, 0.85f), P(0f, 0.85f));
                s.Rim = false;
                s.Turn(back, 16, Solid.Light, false, 1f, 1f, P(0f, 0.86f), P(0.26f, 0.86f), P(0.16f, 1f), P(0f, 1.16f));
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI / 5f;
                    Vector3 d = V(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    s.Block(V(x, 0f, -2.26f) + d * 0.41f, V(-d.y, d.x, 0f) * 0.035f, d * 0.03f, V(0f, 0f, 0.25f), 0.014f, Solid.Black);
                }
                s.Rim = true;
            }
            return s.Mesh;
        }

        /// <summary>One wing along +X, swept forward, with a gun on it.</summary>
        static void Wing(Solid s)
        {
            // For each cut: how far out, back edge, front edge, thickness.
            var cut = new[] { new[] { 0.4f, -1.5f, 0.9f, 0.3f }, new[] { 1.1f, -1.34f, 0.84f, 0.25f }, new[] { 1.75f, -1.1f, 0.78f, 0.2f }, new[] { 2.15f, -0.55f, 0.86f, 0.17f }, new[] { 3f, 0.7f, 1.52f, 0.12f }, new[] { 4.05f, 2.24f, 2.45f, 0.05f }, new[] { 4.3f, 2.6f, 2.66f, 0.02f } };
            var skin = new List<Vector3[]>(); var edge = new List<Vector3[]>();
            foreach (float[] k in cut)
            {
                float x = k[0], b = k[1], l = k[2] - k[1], t = k[3] * 0.5f;
                skin.Add(new[] { V(x, t * 0.3f, b), V(x, t * 0.85f, b + l * 0.22f), V(x, t, b + l * 0.5f), V(x, t * 0.7f, b + l * 0.82f), V(x, 0f, b + l), V(x, -t * 0.7f, b + l * 0.82f), V(x, -t, b + l * 0.5f), V(x, -t * 0.85f, b + l * 0.22f), V(x, -t * 0.3f, b) });
                edge.Add(new[] { V(x, t * 0.8f, b + l * 0.8f), V(x, t * 0.42f, b + l * 0.95f), V(x, 0f, b + l * 1.03f), V(x, -t * 0.42f, b + l * 0.95f), V(x, -t * 0.8f, b + l * 0.8f) });
            }
            s.Loft(skin, Solid.Main, 28f);
            s.Rim = false;
            // A bright leading edge on the outer part.
            edge.RemoveRange(0, 3);
            s.Loft(edge, Solid.Accent, 28f);
            foreach (float y in new[] { -1f, 1f })
            {
                // A raised plate, a flap line, and a pair of bars that say which wing is which.
                s.Block(V(1.1f, y * 0.115f, -0.42f), 0.95f, 0.04f, 0.8f, 0.018f, MainDark);
                s.Block(V(1.05f, y * 0.137f, -0.55f), 0.62f, 0.02f, 0.07f, 0.008f, Solid.Black);
                s.Block(V(1.05f, y * 0.137f, -0.36f), 0.62f, 0.02f, 0.07f, 0.008f, Solid.Black);
                foreach (float x in new[] { 0.72f, 1.48f }) foreach (float z in new[] { -0.74f, -0.1f }) s.Bolt(V(x, y * 0.135f, z), V(0f, y, 0f), 0.03f, Solid.Steel);
                s.Bar(V(1f, y * 0.075f, -1.16f), V(2.05f, y * 0.055f, -0.5f), 0.03f, 0.03f, Solid.Black);
            }
            s.Rim = true;
            // Gun: a housing through the wing, a cooling jacket and a muzzle.
            s.Sleeve(V(1.75f, 0f, -0.75f), V(1.75f, 0f, 0.55f), 0.2f, 0.17f, Solid.Metal, 14);
            s.Rod(V(1.75f, 0f, 0.5f), V(1.75f, 0f, 1.62f), 0.085f, 0.085f, Solid.Metal, 10);
            s.Rim = false;
            for (int k = 0; k < 4; k++) s.Rod(V(1.75f, 0f, 0.72f + k * 0.18f), V(1.75f, 0f, 0.8f + k * 0.18f), 0.12f, 0.12f, Solid.Black, 12);
            s.Rod(V(1.75f, 0f, 1.55f), V(1.75f, 0f, 1.8f), 0.12f, 0.1f, Solid.Steel, 12);
            s.Rod(V(1.75f, 0f, 1.75f), V(1.75f, 0f, 1.81f), 0.06f, 0.06f, Solid.Black, 10);
            s.Ball(V(4.22f, 0f, 2.52f), 0.06f, Solid.Lamp, 1f, 1f, 1.6f, 10);
            s.Rim = true;
        }
    }
}
