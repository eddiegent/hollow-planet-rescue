using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>Your ship from the inside.</summary>
    public static partial class Models
    {
        /// <summary>Metres from the pilot's eyes.</summary>
        public static MeshData Cockpit()
        {
            var s = new Solid { Rim = false };
            Vector3 eye = Vector3.zero;

            s.Sheet(Dashboard.Grid, eye, Solid.Main);
            // Padded edge along the top of the console, thinning out where it meets the side rails, with a seam in it.
            Vector3[] pad = Curve.Sample(Dashboard.Top, 64, 0.15f, 0.85f);
            s.Pipe(pad, 0.03f, 14, false, Solid.Black);
            var seam = new List<Vector3>();
            foreach (Vector3 p in Curve.Sample(Dashboard.Top, 64, 0.17f, 0.83f)) seam.Add(p + V(0f, 0.021f, 0f) - V(p.x, 0f, p.z).normalized * 0.022f);
            s.Pipe(seam, 0.0028f, 6, false, Solid.Metal);
            // Moulded rim around the glass, held by screws.
            foreach (Vector2 k in new[] { P(13f, 0.0055f), P(34f, 0.0032f) })
            {
                var rim = new List<Vector3>();
                foreach (Vector2 p in Dashboard.Glass(k.x)) rim.Add(Dashboard.Point(p.x, p.y, 0.002f));
                s.Pipe(rim, k.y, 8, true, k.x < 20f ? Solid.Steel : Solid.Black);
            }
            foreach (float x in new[] { -1f, 1f })
            {
                foreach (Vector2 p in new[] { P(470f, -440f), P(1240f, -345f), P(1455f, -95f), P(1330f, 300f), P(700f, 370f) }) Screw(s, p.x * x, p.y);
                // Speaker slits at both ends of the console, and a row of switches under the glass.
                for (int i = 0; i < 6; i++) Slot(s, (1545f + i * 9f) * x, 60f + i * 38f, 74f, 13f);
                for (int i = 0; i < 4; i++) Switch(s, (830f + i * 105f) * x, 405f - i * 13f, i == 2);
            }

            // Canopy frame, with a bright seal against the glass and rivets along it.
            var arch = new[] { V(-0.62f, -0.42f, 0.62f), V(-0.56f, 0.05f, 0.72f), V(-0.34f, 0.42f, 0.74f), V(0f, 0.54f, 0.74f), V(0.34f, 0.42f, 0.74f), V(0.56f, 0.05f, 0.72f), V(0.62f, -0.42f, 0.62f) };
            s.Pipe(Curve.Sample(arch, 60), 0.022f, 14, false, Solid.Main);
            s.Pipe(Shift(Curve.Sample(arch, 60), 0.018f, 0.014f), 0.006f, 8, false, Solid.Black);
            foreach (Vector3 p in Curve.Sample(arch, 25, 0.04f, 0.96f)) Rivet(s, p, 0.0212f, 0.0042f);
            foreach (float x in new[] { -1f, 1f })
            {
                var front = new[] { V(0.24f * x, -0.36f, 1.12f), V(0.33f * x, 0f, 0.98f), V(0.34f * x, 0.42f, 0.74f) };
                var rail = new[] { V(0.62f * x, -0.41f, 0.62f), V(0.72f * x, -0.4f, 0.1f), V(0.72f * x, -0.4f, -0.8f) };
                s.Pipe(Curve.Sample(front, 24), 0.013f, 10, false, Solid.Main);
                s.Pipe(Shift(Curve.Sample(front, 24), 0.0105f, 0.008f), 0.0035f, 6, false, Solid.Black);
                s.Pipe(Curve.Sample(rail, 24), 0.032f, 14, false, Solid.Main);
                foreach (Vector3 p in Curve.Sample(rail, 13, 0.06f, 0.94f)) Rivet(s, p, 0.031f, 0.005f);
                s.Pipe(Curve.Sample(new[] { V(0.34f * x, 0.42f, 0.74f), V(0.36f * x, 0.6f, 0.1f), V(0.36f * x, 0.5f, -0.8f) }, 24), 0.016f, 10, false, Solid.Main);
                // Joints where the frames meet.
                s.Ball(V(0.34f * x, 0.42f, 0.74f), 0.031f, Solid.Metal, 1f, 1f, 1f, 16);
                s.Ball(V(0.62f * x, -0.41f, 0.62f), 0.042f, Solid.Metal, 1f, 0.9f, 1f, 16);
                // Posts of the head-up glass, on small feet.
                s.Pipe(Curve.Sample(new[] { V(0.2f * x, -0.34f, 1f), V(0.2f * x, -0.05f, 0.96f), V(0.2f * x, 0.12f, 0.91f) }, 14), 0.0045f, 8, false, Solid.Accent);
                s.Block(V(0.2f * x, -0.335f, 1.005f), 0.03f, 0.03f, 0.045f, 0.007f, Solid.Metal);
                s.Ball(V(0.2f * x, 0.121f, 0.9097f), 0.0065f, Solid.Steel, 1f, 1f, 1f, 8);
                // A handle and two boxes on each side wall.
                s.Pipe(Curve.Sample(new[] { V(0.7f * x, -0.37f, 0.3f), V(0.66f * x, -0.335f, 0.27f), V(0.66f * x, -0.335f, 0.12f), V(0.7f * x, -0.37f, 0.09f) }, 16), 0.0085f, 8, false, Solid.Steel);
                foreach (float z in new[] { -0.12f, -0.38f })
                {
                    s.Block(V(0.61f * x, -0.52f, z), V(0.05f, 0.055f * x, 0f), V(-0.02f * x, 0.018f, 0f), V(0f, 0f, 0.1f), 0.008f, Solid.Metal);
                    for (int i = 0; i < 3; i++) s.Block(V(0.585f * x, -0.497f, z - 0.05f + i * 0.05f), V(0.022f, 0.024f * x, 0f), V(-0.006f * x, 0.0055f, 0f), V(0f, 0f, 0.012f), 0.003f, i == 1 ? Solid.Accent : Solid.Black);
                }
            }

            // Projector for the head-up glass, low on the console's edge.
            s.Block(V(0f, -0.318f, 1.085f), 0.13f, 0.022f, 0.06f, 0.008f, Solid.Metal);
            s.Block(V(0f, -0.307f, 1.08f), 0.09f, 0.006f, 0.035f, 0.002f, Solid.Glass);

            // Footwell below the console, side shelves and floor, so there is no hole when you look down.
            var well = new List<Vector3> { V(-0.46f, -0.7f, -0.9f) };
            well.AddRange(Curve.Sample(Dashboard.Bottom, 48));
            well.Add(V(0.46f, -0.7f, -0.9f));
            var wall = new Vector3[well.Count, 5];
            for (int i = 0; i < well.Count; i++) for (int j = 0; j < 5; j++) wall[i, j] = well[i] + V(0f, -0.125f * j, 0f);
            s.Sheet(wall, V(0f, -0.9f, 0f), Solid.Main);
            s.Pipe(Curve.Sample(Dashboard.Bottom, 48), 0.011f, 10, false, Solid.Black);
            foreach (float x in new[] { -1f, 1f })
            {
                var shelf = new Vector3[10, 5];
                for (int i = 0; i < 10; i++) for (int j = 0; j < 5; j++) shelf[i, j] = Vector3.Lerp(V(0.74f * x, -0.4f, -0.1f * i), V(0.46f * x, -0.7f, -0.1f * i), j / 4f);
                s.Sheet(shelf, eye, Solid.Main);
                // Pedals.
                s.Block(V(0.13f * x, -1.06f, 0.46f), V(0.055f, 0f, 0f), V(0f, 0.075f, 0.035f), V(0f, -0.006f, 0.012f), 0.006f, Solid.Metal);
                for (int i = 0; i < 4; i++) s.Block(V(0.13f * x, -1.105f + i * 0.03f, 0.427f + i * 0.014f), 0.09f, 0.008f, 0.01f, 0.002f, Solid.Black);
            }
            s.Box(V(0f, -1.17f, -0.05f), 1.1f, 0.04f, 1.75f, Solid.Black);
            s.Box(V(0f, -0.1f, -0.92f), 1.7f, 2.2f, 0.06f, Solid.Main);
            // Seat back and headrest.
            s.Block(V(0f, -0.32f, -0.42f), 0.46f, 0.62f, 0.12f, 0.035f, Solid.Black);
            s.Block(V(0f, 0.1f, -0.42f), 0.26f, 0.17f, 0.1f, 0.035f, Solid.Black);
            foreach (float x in new[] { -1f, 1f }) { s.Block(V(0.19f * x, -0.3f, -0.36f), 0.07f, 0.56f, 0.07f, 0.03f, Solid.Black); s.Rod(V(0.07f * x, -0.05f, -0.43f), V(0.07f * x, 0.08f, -0.43f), 0.01f, 0.01f, Solid.Steel, 8); }

            // The nose beyond the glass, with panel seams and an aerial.
            Frame nose = new Frame { O = V(0f, -0.86f, 1.3f), X = Vector3.right, Y = Vector3.forward, Z = Vector3.down };
            s.Turn(nose, 32, Solid.Main, false, 1f, 0.42f, P(0.55f, 0f), P(0.505f, 0.3f), P(0.42f, 0.86f), P(0.28f, 1.75f), P(0.14f, 2.62f), P(0f, 3.4f));
            foreach (Vector2 k in new[] { P(0.507f, 0.3f), P(0.348f, 1.32f), P(0.183f, 2.35f) })
            {
                var hoop = new List<Vector3>();
                for (int i = 0; i <= 20; i++) { float a = Mathf.PI * i / 20f; hoop.Add(nose.Point(V(Mathf.Cos(a) * k.x, k.y, -Mathf.Sin(a) * k.x * 0.42f))); }
                s.Pipe(hoop, 0.004f, 5, false, Solid.Black);
            }
            s.Bar(V(0f, -0.63f, 1.45f), V(0f, -0.79f, 3.6f), 0.05f, 0.02f, Solid.Accent);

            // Socket for the bomb button, with a ring of warning stripes, and slot for the throttle.
            s.At = Dashboard.Mount(Dashboard.ButtonSpot);
            s.Turn(Frame.World, 36, Solid.Metal, false, 1f, 1f, P(0.074f, -0.01f), P(0.074f, 0.006f), P(0.07f, 0.011f), P(0.061f, 0.013f), P(0.053f, 0.013f), P(0.05f, 0.004f), P(0f, 0.004f));
            for (int i = 0; i < 16; i++) s.Panel(i * 22.5f + 1f, i * 22.5f + 21.5f, 0.0014f, 0.0012f, i % 2 == 0 ? Solid.Steel : Solid.Black, P(0.0695f, 0.0115f), P(0.0645f, 0.0128f), P(0.059f, 0.0135f));
            s.At = Dashboard.Mount(Dashboard.ThrottleSpot);
            s.Block(V(0f, 0.002f, 0f), 0.062f, 0.012f, 0.18f, 0.004f, Solid.Metal);
            s.Block(V(0f, 0.0072f, 0f), 0.034f, 0.006f, 0.15f, 0.002f, Solid.Black);
            for (int i = 0; i < 7; i++) s.Block(V(0.0245f, 0.0085f, -0.066f + i * 0.022f), 0.008f, 0.002f, i % 3 == 0 ? 0.004f : 0.002f, 0.0008f, Solid.Steel);
            return s.Mesh;
        }

        /// <summary>The same curve, moved out towards the glass: away from the eye, and a little outwards.</summary>
        static Vector3[] Shift(Vector3[] line, float ahead, float side)
        {
            for (int i = 0; i < line.Length; i++) line[i] = line[i] + line[i].normalized * ahead + V(line[i].x, line[i].y, 0f).normalized * side;
            return line;
        }

        static void Rivet(Solid s, Vector3 on, float r, float size) { Vector3 to = -on.normalized; s.Bolt(on + to * r, to, size, Solid.Steel); }

        static void Screw(Solid s, float x, float y)
        {
            s.At = Dashboard.Mount(P(x, y));
            s.Turn(Frame.World, 12, Solid.Steel, false, 1f, 1f, P(0.0075f, -0.002f), P(0.0072f, 0.0012f), P(0.0055f, 0.0024f), P(0f, 0.0027f));
            s.Block(V(0f, 0.0026f, 0f), 0.009f, 0.0008f, 0.0016f, 0.0003f, Solid.Black);
            s.At = Frame.World;
        }

        static void Slot(Solid s, float x, float y, float wide, float tall)
        {
            s.At = Dashboard.Mount(P(x, y));
            s.Block(Vector3.zero, wide * Dashboard.Unit, 0.003f, tall * Dashboard.Unit, 0.001f, Solid.Black);
            s.At = Frame.World;
        }

        /// <summary>A toggle switch between two guards.</summary>
        static void Switch(Solid s, float x, float y, bool up)
        {
            s.At = Dashboard.Mount(P(x, y));
            s.Block(Vector3.zero, 0.028f, 0.004f, 0.034f, 0.0015f, Solid.Metal);
            s.Turn(Frame.World, 10, Solid.Steel, false, 1f, 1f, P(0.0055f, 0f), P(0.0055f, 0.005f), P(0.004f, 0.006f), P(0f, 0.006f));
            s.Capsule(V(0f, 0.004f, 0f), V(0f, 0.019f, up ? 0.009f : -0.009f), 0.0026f, Solid.Steel, 8);
            foreach (float g in new[] { -0.0115f, 0.0115f }) s.Pipe(Curve.Sample(new[] { V(g, 0f, -0.013f), V(g, 0.016f, -0.008f), V(g, 0.016f, 0.008f), V(g, 0f, 0.013f) }, 8), 0.0013f, 5, false, Solid.Accent);
            s.At = Frame.World;
        }

        /// <summary>The yellow cap. Its base sits at the origin and it is pressed along -Y.</summary>
        public static MeshData BombCap()
        {
            var s = new Solid { Rim = false };
            s.Turn(Frame.World, 40, Solid.Main, false, 1f, 1f, P(0f, 0f), P(0.0435f, 0f), P(0.044f, 0.006f), P(0.0435f, 0.02f), P(0.0415f, 0.028f), P(0.0375f, 0.0325f), P(0.033f, 0.0338f), P(0.03f, 0.0325f), P(0.022f, 0.0312f), P(0f, 0.0305f));
            return s.Mesh;
        }

        /// <summary>The throttle lever. It tips forward and back around the origin.</summary>
        public static MeshData Throttle()
        {
            var s = new Solid { Rim = false };
            s.Block(V(0f, 0.04f, 0f), 0.02f, 0.1f, 0.026f, 0.005f, Solid.Metal);
            s.Block(V(0f, 0.045f, 0f), 0.022f, 0.05f, 0.012f, 0.003f, Solid.Black);
            s.Capsule(V(-0.03f, 0.095f, 0f), V(0.03f, 0.095f, 0f), 0.022f, Solid.Accent, 20);
            for (int i = 0; i < 5; i++) s.Rod(V(-0.022f + i * 0.0095f, 0.095f, 0f), V(-0.018f + i * 0.0095f, 0.095f, 0f), 0.0232f, 0.0232f, Solid.Black, 20);
            s.Rod(V(0.05f, 0.095f, 0f), V(0.0545f, 0.095f, 0f), 0.009f, 0.0075f, Solid.Steel, 14);
            return s.Mesh;
        }
    }
}
