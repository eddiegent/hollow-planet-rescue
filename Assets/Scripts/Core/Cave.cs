using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>A large chamber. Halls with a base have a flat floor, a landing pad and shelters.</summary>
    public class Hall
    {
        public Vector3 Dir, Along;
        public float Floor, Middle, Wide, Tall;
        public bool HasBase;
        public Vector3 Centre { get { return Dir * Middle; } }
        public Vector3 Pad { get { return Dir * Floor; } }
        /// <summary>A spot on the floor, in metres along the hall and to its side.</summary>
        public Vector3 Spot(float along, float side, float height)
        {
            return (Dir * Floor + Along * along + Vector3.Cross(Dir, Along) * side).normalized * (Floor + height);
        }
    }

    /// <summary>A band of light all the way around a tunnel: points on the wall, and the direction the tunnel runs in.</summary>
    public class Band { public Vector3 Middle, Along; public Vector3[] Wall; }

    /// <summary>
    /// The caves: a shaft under each deep crater leads to a hall with a base, and two tunnels join the halls,
    /// so you can fly all the way round. Everything is one formula, "how far is the rock from here", which both
    /// the drawn walls and the collisions use.
    /// </summary>
    public class Cave
    {
        const float NodeGap = 12f, Bumps = 2f;
        public const float PadRadius = 18f, ShelterRadius = 7.5f, Nowhere = -1000f;

        struct Piece { public Vector3 A, Along; public float Scale, R, Grow; }

        public readonly List<Hall> Halls = new List<Hall>();
        public readonly List<Band> Bands = new List<Band>();
        /// <summary>Points down the middle of each tunnel. The first two are the shafts, from the open air to the hall.</summary>
        public readonly List<Vector3[]> Paths = new List<Vector3[]>();
        public readonly List<Vector3> Shelters = new List<Vector3>();
        readonly List<Vector3> pillars = new List<Vector3>();
        readonly List<Piece> pieces = new List<Piece>();
        readonly Piece[][] near;
        readonly PlanetShape planet;

        // The network, for finding the way: points, the distance between any two, and the first step from one to another.
        public readonly List<Vector3> Nodes = new List<Vector3>();
        float[,] far;
        int[,] first;
        readonly int[] entrance = new int[2], hallNode = new int[3];
        readonly Vector3[] approach = new Vector3[2];

        public Cave(PlanetShape planet)
        {
            this.planet = planet;
            Vector3 a = planet.Mouths[0].Dir, b = planet.Mouths[1].Dir;
            Vector3 toB = Geo.Tangent(b, a), toA = Geo.Tangent(a, b), side = Vector3.Cross(a, toB);

            Hall one = AddHall(Turn(a, toB, 33f), 186f, 12f, 46f, 30f, true), two = AddHall(Turn(b, toA, 33f), 186f, 12f, 46f, 30f, true);
            Vector3 mid = (side - toB * 0.35f).normalized;
            Hall cavern = AddHall(mid, 178f, 20f, 58f, 34f, false);
            one.Along = Geo.Tangent(two.Dir, one.Dir); two.Along = Geo.Tangent(one.Dir, two.Dir); cavern.Along = Geo.Tangent(two.Dir, mid);

            foreach (Hall h in new[] { one, two })
            {
                // Shelters stand on the side without a tunnel.
                float quiet = Vector3.Dot(Vector3.Cross(h.Dir, h.Along), side) > 0f ? -1f : 1f;
                for (int i = -1; i <= 1; i++)
                {
                    float turn = i * 42f * Mathf.Deg2Rad;
                    Shelters.Add(h.Spot(Mathf.Sin(turn) * 31f, Mathf.Cos(turn) * 31f * quiet, 0f));
                }
            }

            Shaft(a, toB, one); Shaft(b, toA, two);
            approach[0] = Turn(a, toB, -14.5f); approach[1] = Turn(b, toA, -14.5f);
            Vector3 p = one.Dir, q = two.Dir;
            Tunnel(new[] { one.Centre, On(p, q, 0.22f, 7f, 203f), On(p, q, 0.42f, -5f, 191f), On(p, q, 0.62f, 6f, 212f), On(p, q, 0.8f, -4f, 201f), two.Centre },
                new[] { 17f, 17f, 16f, 19f, 17f, 17f });
            Tunnel(new[] { one.Centre, On(p, mid, 0.25f, 4f, 201f), On(p, mid, 0.45f, -8f, 214f), On(p, mid, 0.68f, 6f, 196f), On(p, mid, 0.85f, 0f, 193f), cavern.Centre,
                On(mid, q, 0.17f, 0f, 199f), On(mid, q, 0.36f, 9f, 188f), On(mid, q, 0.57f, -6f, 208f), On(mid, q, 0.78f, 3f, 202f), two.Centre },
                new[] { 17f, 17f, 16f, 19f, 18f, 20f, 18f, 17f, 20f, 17f, 17f });

            RaisePillars(cavern);
            near = Lookup();
            Connect();
            PlaceBands();
        }

        Hall AddHall(Vector3 dir, float floor, float rise, float wide, float tall, bool hasBase)
        {
            var h = new Hall { Dir = dir, Floor = floor, Middle = floor + rise, Wide = wide, Tall = tall, HasBase = hasBase };
            Halls.Add(h);
            return h;
        }

        static Vector3 Turn(Vector3 from, Vector3 towards, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return from * Mathf.Cos(r) + towards * Mathf.Sin(r);
        }

        /// <summary>Part of the way from one direction to another, pushed sideways, at a distance from the planet's centre.</summary>
        static Vector3 On(Vector3 from, Vector3 to, float share, float sideways, float radius)
        {
            Vector3 along = Geo.Tangent(to, from), d = Turn(from, along, Geo.AngleDeg(from, to) * share);
            return Turn(d, Vector3.Cross(from, along), sideways) * radius;
        }

        void Shaft(Vector3 mouth, Vector3 along, Hall hall)
        {
            Tunnel(new[] { Turn(mouth, along, -7.5f) * 290f, mouth * 258f, Turn(mouth, along, 7f) * 230f, Turn(mouth, along, 14f) * 209f, Turn(mouth, along, 22f) * 201f, hall.Centre },
                new[] { 21f, 20f, 18f, 17f, 16f, 16f });
        }

        void Tunnel(Vector3[] points, float[] widths)
        {
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += (points[i] - points[i - 1]).magnitude;
            int n = Mathf.Max(4, (int)(length / NodeGap));
            var path = new Vector3[n + 1];
            var wide = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n, k = t * (points.Length - 1);
                int j = Mathf.Min(points.Length - 2, (int)k);
                path[i] = Curve.Through(points, t);
                wide[i] = Mathf.Lerp(widths[j], widths[j + 1], k - j);
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 step = path[i + 1] - path[i];
                pieces.Add(new Piece { A = path[i], Along = step, Scale = 1f / step.sqrMagnitude, R = wide[i], Grow = wide[i + 1] - wide[i] });
            }
            Paths.Add(path);
        }

        /// <summary>Rock pillars in the cavern, well away from the way through and from each other.</summary>
        void RaisePillars(Hall h)
        {
            for (int i = 0; i < 60 && pillars.Count < 6; i++)
            {
                float turn = i * 2.4f, away = 14f + i % 7 * 5f;
                Vector3 at = h.Spot(Mathf.Cos(turn) * away, Mathf.Sin(turn) * away, 0f);
                bool clear = true;
                foreach (Vector3 p in pillars) if ((p - at).magnitude < 21f) clear = false;
                foreach (Vector3[] path in Paths)
                    foreach (Vector3 p in path) if (Geo.AngleDeg(p, at) * Mathf.Deg2Rad * h.Floor < 19f) clear = false;
                if (clear) pillars.Add(at);
            }
        }

        Piece[][] Lookup()
        {
            var table = new Piece[PlanetShape.CellCount][];
            var found = new List<Piece>();
            for (int k = 0; k < table.Length; k++)
            {
                Vector3 mid = PlanetShape.CellMiddle(k);
                found.Clear();
                foreach (Piece p in pieces)
                {
                    float reach = (p.Along.magnitude * 0.5f + Mathf.Max(p.R, p.R + p.Grow) + 24f) / 175f + PlanetShape.CellReach;
                    if (Geo.AngleDeg(mid, p.A + p.Along * 0.5f) * Mathf.Deg2Rad < reach) found.Add(p);
                }
                table[k] = found.ToArray();
            }
            return table;
        }

        // ------------------------------------------------------------------ the shape

        /// <summary>Joins two spaces with a rounded edge.</summary>
        public static float Join(float a, float b, float round)
        {
            float h = Mathf.Max(round - Mathf.Abs(a - b), 0f) / round;
            return Mathf.Max(a, b) + h * h * round * 0.25f;
        }

        /// <summary>
        /// Metres to the nearest rock when inside a cave, negative inside the rock. Without buildings it is the bare
        /// rock, with the floor sunk a little under the landing pads. That is what gets drawn.
        /// </summary>
        public float Open(Vector3 p, bool buildings = true)
        {
            float best = Nowhere, r = p.magnitude;
            foreach (Piece s in near[PlanetShape.CellOf(p / r)])
            {
                Vector3 to = p - s.A;
                float t = Mathf.Clamp01(Vector3.Dot(to, s.Along) * s.Scale), d = s.R + s.Grow * t - (to - s.Along * t).magnitude;
                if (d > best) best = d;
            }
            Hall floor = null;
            float across = 0f;
            foreach (Hall h in Halls)
            {
                Vector3 q = p - h.Centre;
                float all = q.sqrMagnitude;
                if (all > (h.Wide + 25f) * (h.Wide + 25f)) continue;
                float y = Vector3.Dot(q, h.Dir), x = Mathf.Sqrt(Mathf.Max(0f, all - y * y));
                float ax = x / h.Wide, ay = y / h.Tall, k = Mathf.Sqrt(ax * ax + ay * ay);
                float bx = ax / h.Wide, by = ay / h.Tall, g = Mathf.Sqrt(bx * bx + by * by);
                best = Join(best, k < 0.05f ? h.Tall : (1f - k) * k / g, 9f);
                floor = h; across = x;
            }
            if (best < -22f) return best;
            best += Bumps * planet.Noise(p * (1f / 13f));
            if (floor == null) return best;
            if (floor.HasBase)
            {
                float sunk = buildings ? 0f : 1f - Geo.Smooth(PadRadius - 3f, PadRadius + 2f, across);
                best = Mathf.Min(best, r - floor.Floor + sunk + 6f * Geo.Smooth(floor.Wide - 8f, floor.Wide + 8f, across));
                if (buildings) foreach (Vector3 s in Shelters) best = Mathf.Min(best, (p - s).magnitude - ShelterRadius);
            }
            else
                foreach (Vector3 s in pillars)
                {
                    Vector3 to = p - s, up = floor.Dir;
                    float h = Vector3.Dot(to, up), thick = 4.2f + 0.012f * (h - 32f) * (h - 32f);
                    best = Mathf.Min(best, (to - up * h).magnitude - thick);
                }
            return best;
        }

        // ------------------------------------------------------------------ finding the way

        void Connect()
        {
            var links = new List<int[]>();
            for (int i = 0; i < Halls.Count; i++) { hallNode[i] = Nodes.Count; Nodes.Add(Halls[i].Centre); }
            for (int k = 0; k < Paths.Count; k++)
            {
                int last = -1;
                foreach (Vector3 p in Paths[k])
                {
                    int here = -1;
                    for (int i = 0; i < Halls.Count; i++) if ((Halls[i].Centre - p).magnitude < NodeGap * 0.6f) here = hallNode[i];
                    if (here < 0) { here = Nodes.Count; Nodes.Add(p); }
                    if (last >= 0 && last != here) links.Add(new[] { last, here });
                    if (last < 0 && k < 2) entrance[k] = here;
                    last = here;
                }
            }
            int n = Nodes.Count;
            far = new float[n, n]; first = new int[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { far[i, j] = i == j ? 0f : 1e9f; first[i, j] = j; }
            foreach (int[] l in links) far[l[0], l[1]] = far[l[1], l[0]] = (Nodes[l[0]] - Nodes[l[1]]).magnitude;
            for (int k = 0; k < n; k++)
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        float d = far[i, k] + far[k, j];
                        if (d < far[i, j]) { far[i, j] = d; first[i, j] = first[i, k]; }
                    }
        }

        int Nearest(Vector3 p)
        {
            int best = 0;
            float d = float.MaxValue;
            for (int i = 0; i < Nodes.Count; i++)
            {
                float q = (Nodes[i] - p).sqrMagnitude;
                if (q < d) { d = q; best = i; }
            }
            return best;
        }

        /// <summary>
        /// The next point to fly to on the way to a goal when at least one end is underground, and the length of
        /// the whole way. The point is as far ahead as you can fly to in a straight line.
        /// </summary>
        public Vector3 Route(Vector3 from, Vector3 to, out float length)
        {
            bool inFrom = planet.Underground(from), inTo = planet.Underground(to);
            int start = Nearest(from), goal = Nearest(to), via = 0;
            if (inFrom && inTo) length = (from - Nodes[start]).magnitude + far[start, goal] + (to - Nodes[goal]).magnitude;
            else
            {
                length = float.MaxValue;
                for (int i = 0; i < 2; i++)
                {
                    int e = entrance[i];
                    float d = inFrom ? (from - Nodes[start]).magnitude + far[start, e] + Over(Nodes[e], to) : Over(from, Nodes[e]) + far[e, goal] + (to - Nodes[goal]).magnitude;
                    if (d < length) { length = d; via = i; }
                }
                if (inFrom) goal = entrance[via];
                else
                {
                    // Still in the open. If the ramp can be flown down from here, go for the furthest point in view.
                    int down = entrance[via];
                    bool found = false;
                    Vector3 best = from;
                    if (Over(from, planet.Mouths[via].Dir) < 110f)
                        for (int i = 0; i < 9 && down != goal; i++, down = first[down, goal])
                        {
                            if (Geo.AngleDeg(from - Nodes[down], from) < 32f || planet.Blocked(from, Nodes[down])) continue;
                            best = Nodes[down]; found = true;
                        }
                    if (found) return best;
                    // Otherwise to the side of the crater where the ramp starts.
                    float arc = Over(from, approach[via]);
                    if (arc < 20f) return approach[via] * 335f;
                    return (from + Geo.Tangent(approach[via], from.normalized) * Mathf.Min(arc, 50f)).normalized * Mathf.Lerp(335f, from.magnitude, arc / 150f);
                }
            }
            Vector3 next = Nodes[start];
            for (int i = 0, at = start; i < 9; i++)
            {
                if (at == goal) { if (inTo && !planet.Blocked(from, to)) next = to; break; }
                at = first[at, goal];
                if (planet.Blocked(from, Nodes[at])) break;
                next = Nodes[at];
            }
            return next;
        }

        static float Over(Vector3 a, Vector3 b) { return Geo.AngleDeg(a, b) * Mathf.Deg2Rad * PlanetShape.Radius; }

        /// <summary>The base that is the shortest way away.</summary>
        public int NearestBase(Vector3 from, out Vector3 next, out float length)
        {
            Vector3 n; float d;
            next = Route(from, Halls[0].Pad + Halls[0].Dir * 5f, out length);
            n = Route(from, Halls[1].Pad + Halls[1].Dir * 5f, out d);
            if (d >= length) return 0;
            next = n; length = d;
            return 1;
        }

        /// <summary>The base whose landing pad is right below, or -1.</summary>
        public int PadBelow(Vector3 p, float margin)
        {
            for (int i = 0; i < 2; i++)
            {
                Hall h = Halls[i];
                float up = p.magnitude - h.Floor;
                if (up > -2f && up < 45f && Geo.AngleDeg(p, h.Dir) * Mathf.Deg2Rad * h.Floor < PadRadius + margin) return i;
            }
            return -1;
        }

        void PlaceBands()
        {
            const int Points = 48;
            for (int k = 0; k < Paths.Count; k++)
            {
                Vector3[] path = Paths[k];
                for (int i = 3; i < path.Length - 2; i += 2)
                {
                    bool inHall = false;
                    foreach (Hall h in Halls) if ((h.Centre - path[i]).magnitude < h.Wide + 4f) inHall = true;
                    if (inHall) continue;
                    var band = new Band { Middle = path[i], Along = (path[i + 1] - path[i - 1]).normalized, Wall = new Vector3[Points] };
                    Vector3 side = Geo.Tangent(path[i], band.Along);
                    bool closed = true;
                    for (int j = 0; j < Points && closed; j++)
                    {
                        Vector3 way = Geo.Rotate(side, band.Along, j * 360f / Points), at = path[i];
                        for (int step = 0; step < 80 && Open(at) > 0.05f; step++) at += way * Mathf.Max(0.05f, Open(at) * 0.7f);
                        band.Wall[j] = at;
                        // Not where the tunnel opens into something else, or out into the crater.
                        closed = (at - path[i]).magnitude < 27f && planet.Clearance(at) < -4f;
                    }
                    if (closed) Bands.Add(band);
                }
            }
        }
    }
}
