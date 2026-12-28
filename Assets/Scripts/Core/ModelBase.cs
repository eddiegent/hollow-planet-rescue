using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>The bases in the caves, and the lamps that show the way in.</summary>
    public static partial class Models
    {
        /// <summary>A landing pad with lights. The origin is on top of it, in the middle, facing +Y.</summary>
        public static MeshData Pad(float radius, float floor)
        {
            var s = new Solid(0.85f);
            float r = radius;
            s.Turn(Frame.World, 60, Solid.Main, false, 1f, 1f, P(0f, -4f), P(r * 1.06f, -4f), P(r * 1.06f, -0.75f), P(r * 1.05f, -0.6f), P(r * 1.01f, -0.18f), P(r * 0.995f, -0.12f), P(0f, -0.12f));
            s.Rim = false;
            // Deck plates in three rings, with the gaps showing between them.
            for (int i = 0; i < 24; i++) s.Panel(i * 15f + 0.35f, i * 15f + 14.65f, 0.1f, 0.07f, i % 6 == 0 ? MainDark : Solid.Main, P(r * 0.99f, -0.1f), P(r * 0.97f, -0.1f), P(r * 0.955f, -0.1f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f + 15f;
                foreach (float k in new[] { 0f, 1f })
                {
                    float o = Mathf.Lerp(r * 0.885f, r * 0.645f, k), n = Mathf.Lerp(r * 0.655f, r * 0.455f, k);
                    s.Panel(a - 14.2f, a + 14.2f, 0.1f, 0.07f, (i + (int)k) % 3 == 0 ? MainDark : Solid.Main, P(o, -0.1f), P((o + n) * 0.5f, -0.1f), P(n, -0.1f));
                }
                foreach (float w in new[] { -11.5f, 11.5f }) foreach (float d in new[] { 0.86f, 0.68f, 0.62f, 0.49f }) s.Bolt(Spoke(a + w) * (r * d), Vector3.up, 0.11f, Solid.Steel);
            }
            s.Turn(Frame.World, 40, MainDark, false, 1f, 1f, P(r * 0.385f, -0.12f), P(r * 0.38f, -0.03f), P(r * 0.375f, 0f), P(0f, 0f));
            // Rings and bars of light to line up with.
            s.Pipe(Circle(r * 0.92f, 0.03f, 60), 0.28f, 8, true, Solid.Lamp);
            s.Pipe(Circle(r * 0.42f, 0.03f, 44), 0.28f, 8, true, Solid.Lamp);
            for (int i = 0; i < 6; i++)
            {
                Vector3 d = Spoke(i * 60f), side = V(d.z, 0f, -d.x);
                s.Block(d * (r * 0.67f), side * 0.42f, V(0f, 0.12f, 0f), d * (r * 0.19f), 0.08f, Solid.Metal);
                if (i % 2 == 0) s.Block(d * (r * 0.67f) + V(0f, 0.05f, 0f), side * 0.24f, V(0f, 0.12f, 0f), d * (r * 0.18f), 0.05f, Solid.Lamp);
            }
            // The lift in the middle that takes people down.
            for (int i = 0; i < 6; i++) s.Panel(i * 60f + 1.5f, i * 60f + 58.5f, 0.1f, 0.06f, Solid.Metal, P(r * 0.3f, 0f), P(r * 0.19f, 0f), P(r * 0.08f, 0f));
            s.Turn(Frame.World, 20, Solid.Metal, false, 1f, 1f, P(r * 0.066f, 0f), P(r * 0.06f, 0.16f), P(0f, 0.18f));
            // Small lights in the slope around the edge.
            for (int i = 0; i < 24; i++)
            {
                Vector3 d = Spoke(i * 15f + 7.5f), side = V(d.z, 0f, -d.x);
                s.Block(d * (r * 1.035f) + V(0f, -0.38f, 0f), side * 0.42f, V(0f, 0.08f, 0f), d * 0.13f, 0.04f, i % 2 == 0 ? Solid.Lamp : Solid.Black);
            }
            s.Rim = true;
            for (int i = 0; i < 4; i++) Post(s, Spoke(i * 90f + 45f) * (r * 1.03f), 5f);
            // The floor of a hall curves like the planet does.
            for (int i = 0; i < s.Mesh.Verts.Count; i++)
            {
                Vector3 v = s.Mesh.Verts[i];
                s.Mesh.Verts[i] = V(v.x, v.y - (v.x * v.x + v.z * v.z) / (2f * floor), v.z);
            }
            return s.Mesh;
        }

        /// <summary>A lamp on a post, with a foot, a collar and a cage around the light.</summary>
        static void Post(Solid s, Vector3 at, float tall)
        {
            Vector3 up = Vector3.up;
            s.Turn(new Frame { O = at, X = Vector3.right, Y = up, Z = Vector3.forward }, 12, Solid.Main, false, 1f, 1f,
                P(0f, -2f), P(0.95f, -2f), P(0.95f, 0.1f), P(0.85f, 0.22f), P(0.5f, 0.45f), P(0.42f, 0.8f), P(0.3f, tall - 0.55f), P(0.5f, tall - 0.4f), P(0.62f, tall - 0.2f), P(0.62f, tall - 0.05f), P(0f, tall - 0.05f));
            s.Rim = false;
            s.Rod(at + up * (tall * 0.45f), at + up * (tall * 0.45f + 0.3f), 0.46f, 0.46f, Solid.Metal, 12);
            for (int i = 0; i < 4; i++)
            {
                Vector3 d = Spoke(i * 90f);
                s.Pipe(Curve.Sample(new[] { at + up * (tall - 0.1f) + d * 0.6f, at + up * (tall + 0.6f) + d * 0.98f, at + up * (tall + 1.3f) + d * 0.62f, at + up * (tall + 1.58f) }, 7), 0.07f, 5, false, Solid.Metal);
            }
            s.Rim = true;
            s.Ball(at + up * (tall + 0.65f), 0.82f, Solid.Lamp, 1f, 1f, 1f, 14);
        }

        /// <summary>A round shelter with an airlock and lit windows. The door faces +Z.</summary>
        public static MeshData Shelter(float radius)
        {
            var s = new Solid(0.85f);
            float r = radius;
            // Footing with a step, then the shell.
            s.Turn(Frame.World, 44, Solid.Accent, false, 1f, 1f, P(0f, -3f), P(r * 1.09f, -3f), P(r * 1.09f, 0.2f), P(r * 1.075f, 0.3f), P(r * 1.045f, 0.3f), P(r * 1.045f, 0.75f), P(r * 1.02f, 0.92f), P(r * 0.95f, 0.95f), P(0f, 0.95f));
            s.Ball(Vector3.zero, r, Solid.Main, 1f, 0.92f, 1f, 44);
            s.Rim = false;
            for (int i = 0; i < 9; i++)
            {
                // Ribs between the windows, except where the door is.
                float a = (i + 0.5f) * 40f;
                Vector3 d = Spoke(a);
                var rib = new List<Vector3>();
                for (int k = 0; k <= 12; k++) { float t = Mathf.Lerp(0.12f, 1.22f, k / 12f); rib.Add(d * (r * 1.005f * Mathf.Cos(t)) + V(0f, r * 0.925f * Mathf.Sin(t), 0f)); }
                s.Pipe(rib, 0.13f, 7, false, Solid.Metal);
                if (i == 0) continue;
                // A window with a frame, a sill and glass that is lit from inside.
                float b = i * 40f * Mathf.Deg2Rad, up = 0.42f;
                Vector3 n = V(Mathf.Sin(b) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(b) * Mathf.Cos(up)), side = V(Mathf.Cos(b), 0f, -Mathf.Sin(b)), v = Vector3.Cross(n, side);
                Vector3 at = V(n.x, n.y * 0.95f, n.z) * r;
                s.Block(at, side * 1.12f, v * 0.74f, n * 0.2f, 0.1f, Solid.Accent);
                s.Block(at + n * 0.1f, side * 0.85f, v * 0.5f, n * 0.14f, 0.06f, Solid.Lamp);
                s.Block(at + n * 0.22f, side * 0.04f, v * 0.5f, n * 0.05f, 0.02f, Solid.Metal);
                // A lower row of dark panels, some with a pipe or a vent.
                Vector3 low = Spoke(i * 40f);
                if (i % 3 == 1) { for (int k = 0; k < 4; k++) s.Block(low * (r * 1.0f) + V(0f, 1.15f + k * 0.24f, 0f), side * 0.7f, V(0f, 0.06f, 0f), low * 0.13f, 0.03f, Solid.Black); }
                else if (i % 3 == 2)
                {
                    s.Block(low * (r * 1.03f) + V(0f, 1.05f, 0f), side * 0.7f, V(0f, 0.7f, 0f), low * 0.42f, 0.12f, Solid.Metal);
                    s.Block(low * (r * 1.03f) + low * 0.42f + V(0f, 1.3f, 0f), side * 0.3f, V(0f, 0.12f, 0f), low * 0.03f, 0.03f, Solid.Lamp);
                    s.Pipe(Curve.Sample(new[] { low * (r * 1.05f) + side * 0.4f + V(0f, 1.6f, 0f), low * (r * 1.02f) + side * 0.5f + V(0f, 2.5f, 0f), low * (r * 0.86f) + side * 0.6f + V(0f, 3.3f, 0f) }, 8), 0.11f, 7, false, Solid.Metal);
                }
            }
            // Roof: a collar, a hatch, an aerial and a dish.
            s.Pipe(Circle(r * 0.62f, r * 0.735f, 44), 0.15f, 8, true, Solid.Accent);
            s.Turn(Frame.World, 28, Solid.Metal, false, 1f, 1f, P(r * 0.3f, r * 0.84f), P(r * 0.3f, r * 0.93f), P(r * 0.28f, r * 0.95f), P(r * 0.2f, r * 0.97f), P(0f, r * 0.98f));
            for (int i = 0; i < 8; i++) s.Bolt(Spoke(i * 45f) * (r * 0.25f) + V(0f, r * 0.955f, 0f), Vector3.up, 0.1f, Solid.Steel);
            s.Rod(V(0f, r * 0.95f, 0f), V(0f, r * 1.25f, 0f), 0.16f, 0.07f, Solid.Steel, 8);
            foreach (float h in new[] { 1.08f, 1.15f }) s.Rod(V(-0.7f, r * h, 0f), V(0.7f, r * h, 0f), 0.05f, 0.05f, Solid.Steel, 6);
            s.Ball(V(0f, r * 1.27f, 0f), 0.35f, Solid.Lamp, 1f, 1f, 1f, 12);
            Frame dish = Frame.Along(V(-r * 0.42f, r * 0.9f, -r * 0.18f), V(-0.6f, 0.75f, -0.3f));
            s.Rod(V(-r * 0.4f, r * 0.72f, -r * 0.17f), dish.O, 0.12f, 0.1f, Solid.Metal, 8);
            s.Turn(dish, 24, Solid.Accent, false, 1f, 1f, P(0f, 0f), P(0.45f, 0.1f), P(0.85f, 0.36f), P(1.05f, 0.62f), P(1f, 0.64f), P(0.8f, 0.44f), P(0.42f, 0.2f), P(0f, 0.1f));
            s.Rod(dish.Point(V(0f, 0.1f, 0f)), dish.Point(V(0f, 0.85f, 0f)), 0.05f, 0.03f, Solid.Steel, 6);

            // Airlock: a deep frame, two sliding doors with small windows, a light above and a ramp.
            s.Rim = true;
            float front = r * 0.93f;
            s.Block(V(0f, 1.9f, front - 0.2f), 3.7f, 4.8f, 1.9f, 0.28f, Solid.Accent);
            s.Rim = false;
            s.Block(V(0f, 1.8f, front + 0.7f), 2.66f, 3.96f, 0.16f, 0.06f, Solid.Black);
            foreach (float x in new[] { -1f, 1f })
            {
                s.Block(V(0.62f * x, 1.75f, front + 0.77f), 1.16f, 3.7f, 0.14f, 0.06f, Solid.Metal);
                s.Block(V(0.62f * x, 2.75f, front + 0.83f), 0.62f, 0.7f, 0.08f, 0.03f, Solid.Lamp);
                for (int k = 0; k < 3; k++) s.Block(V(0.62f * x, 0.6f + k * 0.42f, front + 0.85f), 0.9f, 0.09f, 0.05f, 0.02f, Solid.Black);
                s.Block(V(1.62f * x, 1.9f, front + 0.77f), 0.12f, 3.4f, 0.1f, 0.03f, Solid.Lamp);
            }
            s.Block(V(0f, 4.05f, front + 0.78f), 2.5f, 0.3f, 0.2f, 0.06f, Solid.Lamp);
            s.Block(V(0f, 4.42f, front + 0.5f), 3.1f, 0.14f, 1.5f, 0.05f, Solid.Metal);
            s.Block(V(0f, -0.35f, front + 1.1f), V(1.5f, 0f, 0f), V(0f, 0.16f, 0.04f), V(0f, -0.12f, 0.95f), 0.06f, Solid.Metal);
            return s.Mesh;
        }
    }
}
