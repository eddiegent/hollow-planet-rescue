using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// The shape of the console: one curved surface from the canopy rail down to the pilot's knees.
    /// Instruments are laid out flat, in units where the radar's radius is 450, X to the right and Y down
    /// from the middle of the radar. This class finds where each point ends up on the curved surface.
    /// All positions are metres from the pilot's eyes.
    /// </summary>
    public static class Dashboard
    {
        public const float Unit = 0.195f / 450f;
        const int NX = 240, NY = 16;

        public static readonly Vector3[] Top =
        {
            new Vector3(-0.74f, -0.4f, 0f), new Vector3(-0.62f, -0.41f, 0.62f), new Vector3(-0.42f, -0.37f, 0.98f), new Vector3(0f, -0.345f, 1.16f),
            new Vector3(0.42f, -0.37f, 0.98f), new Vector3(0.62f, -0.41f, 0.62f), new Vector3(0.74f, -0.4f, 0f)
        };
        public static readonly Vector3[] Bottom =
        {
            new Vector3(-0.46f, -0.7f, 0f), new Vector3(-0.43f, -0.68f, 0.42f), new Vector3(-0.27f, -0.67f, 0.64f), new Vector3(0f, -0.665f, 0.73f),
            new Vector3(0.27f, -0.67f, 0.64f), new Vector3(0.43f, -0.68f, 0.42f), new Vector3(0.46f, -0.7f, 0f)
        };

        /// <summary>Surface points, evenly spaced along the console.</summary>
        public static readonly Vector3[,] Grid = new Vector3[NX + 1, NY + 1];
        static readonly float width, height;

        public static readonly Vector2 ButtonSpot = new Vector2(1696f, -245f), ThrottleSpot = new Vector2(-1696f, -245f);

        static Dashboard()
        {
            const int N = 480;
            var along = new float[N + 1];
            for (int i = 1; i <= N; i++) along[i] = along[i - 1] + (Raw((float)i / N, 0.45f) - Raw((i - 1f) / N, 0.45f)).magnitude;
            width = along[N];
            height = (Raw(0.5f, 0f) - Raw(0.5f, 1f)).magnitude;
            int at = 1;
            for (int i = 0; i <= NX; i++)
            {
                float want = width * i / NX;
                while (at < N && along[at] < want) at++;
                float t = (at - 1 + Mathf.Clamp01((want - along[at - 1]) / (along[at] - along[at - 1]))) / N;
                for (int j = 0; j <= NY; j++) Grid[i, j] = Raw(t, (float)j / NY);
            }
        }

        static Vector3 Raw(float t, float v)
        {
            return Vector3.Lerp(Curve.Through(Top, t), Curve.Through(Bottom, t), v) + Vector3.up * (0.022f * Mathf.Sin(Mathf.PI * v));
        }

        /// <summary>A point on the console, raised a little towards the pilot.</summary>
        public static Vector3 Point(float x, float y, float lift)
        {
            float u = Mathf.Clamp((x * Unit / width + 0.5f) * NX, 0f, NX - 0.001f), v = Mathf.Clamp((0.5f + y * Unit / height) * NY, 0f, NY - 0.001f);
            int i = (int)u, j = (int)v;
            u -= i; v -= j;
            Vector3 a = Grid[i, j], b = Grid[i + 1, j], c = Grid[i, j + 1], d = Grid[i + 1, j + 1];
            Vector3 p = a * ((1f - u) * (1f - v)) + b * (u * (1f - v)) + c * ((1f - u) * v) + d * (u * v);
            return p + Vector3.Cross(b - a, c - a).normalized * lift;
        }

        public static Vector3 Normal(float x, float y) { return (Point(x, y, 1f) - Point(x, y, 0f)).normalized; }

        static readonly Vector3[] edge = Edge();

        static Vector3[] Edge()
        {
            var p = new List<Vector3> { new Vector3(-0.74f, -0.4f, -0.9f) };
            p.AddRange(Curve.Sample(Top, 48));
            p.Add(new Vector3(0.74f, -0.4f, -0.9f));
            return p.ToArray();
        }

        /// <summary>True when the dashboard, a side rail or the seat back is in the way of something far off. In ship axes.</summary>
        public static bool Hides(Vector3 eye, Vector3 way, float margin)
        {
            const float Pad = 0.03f;
            for (int i = 1; i < edge.Length; i++)
            {
                Vector3 a = edge[i - 1] - eye, b = edge[i] - eye;
                // Find where the edge passes above or below the line of sight.
                float ca = a.x * way.z - a.z * way.x, cb = b.x * way.z - b.z * way.x;
                if (ca > 0f || cb <= 0f) continue;
                Vector3 p = Vector3.Lerp(a, b, ca / (ca - cb));
                float flat = way.x * way.x + way.z * way.z, reach = (p.x * way.x + p.z * way.z) / flat;
                if (reach > 0f) return way.y * reach < p.y + Pad + margin;
            }
            // Only the seat back is left. It closes the gap behind the pilot, up to a little above the head.
            return way.y * 0.92f < -way.z;
        }

        /// <summary>A frame standing on the console, for buttons and levers. Z points forward along the surface.</summary>
        public static Frame Mount(Vector2 at)
        {
            Vector3 up = Normal(at.x, at.y), ahead = Geo.Tangent(Point(at.x, at.y - 40f, 0f) - Point(at.x, at.y + 40f, 0f), up);
            return new Frame { O = Point(at.x, at.y, 0f), X = Vector3.Cross(up, ahead), Y = up, Z = ahead };
        }

        /// <summary>The outline of the glass: round in the middle for the radar, sweeping out into two wings.</summary>
        public static List<Vector2> Glass(float grow)
        {
            float o = grow;
            var r = new List<Vector2>();
            Bend(r, 0, -520 - o, 230, -520 - o, 330, -400 - o, 520, -372 - o);
            Bend(r, 520, -372 - o, 800, -335 - o, 1080, -318 - o, 1270, -262 - o);
            Hook(r, 1270, -262 - o, 1385 + o, -225 - o, 1360 + o, -90);
            Hook(r, 1318 + o, 90, 1290 + o, 215 + o, 1150, 232 + o);
            Bend(r, 1150, 232 + o, 900, 262 + o, 640, 300 + o, 520, 352 + o);
            Bend(r, 520, 352 + o, 330, 432 + o, 230, 520 + o, 0, 520 + o);
            int half = r.Count;
            r.Add(new Vector2(0, 520 + o));
            for (int i = half - 1; i > 0; i--) r.Add(new Vector2(-r[i].x, r[i].y));
            return r;
        }

        static void Bend(List<Vector2> r, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy)
        {
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n, k = 1f - t, a = k * k * k, b = 3f * k * k * t, c = 3f * k * t * t, d = t * t * t;
                r.Add(new Vector2(a * ax + b * bx + c * cx + d * dx, a * ay + b * by + c * cy + d * dy));
            }
        }

        static void Hook(List<Vector2> r, float ax, float ay, float bx, float by, float cx, float cy)
        {
            Bend(r, ax, ay, ax + (bx - ax) * 2f / 3f, ay + (by - ay) * 2f / 3f, cx + (bx - cx) * 2f / 3f, cy + (by - cy) * 2f / 3f, cx, cy);
            r.Add(new Vector2(cx, cy));
        }
    }
}
