using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// Every object in the game, built in code. These shapes only say which parts are main colour, accent or
    /// bare metal: the palette supplies the colours, so they can change while playing. Each kind of object
    /// has its own silhouette.
    /// </summary>
    public static class Models
    {
        static Vector2 P(float x, float y) { return new Vector2(x, y); }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        // ------------------------------------------------------------------ enemies

        /// <summary>A saucer with a glass canopy, three engine pods and three folding arms that hold a person.</summary>
        public static MeshData Lander()
        {
            var s = new Solid();
            var hull = new[] { P(0f, -0.8f), P(1.4f, -0.75f), P(2.3f, -0.5f), P(3f, -0.24f), P(3.25f, -0.05f), P(3.1f, 0.12f), P(2.5f, 0.52f), P(1.7f, 0.9f), P(0.9f, 1.1f), P(0f, 1.15f) };
            s.Turn(Frame.World, 28, Solid.Main, false, 1f, 1f, hull);
            s.Rim = false;
            s.Pipe(Circle(1.95f, 0.79f, 28), 0.04f, 5, true, Solid.Black);
            s.Pipe(Circle(3.2f, -0.05f, 28), 0.07f, 5, true, Solid.Black);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f + 0.13f;
                var d = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
                s.Bar(d * 2.05f + V(0f, 0.76f, 0f), d * 2.9f + V(0f, 0.3f, 0f), 0.05f, 0.05f, Solid.Black);
            }
            s.Rim = true;
            s.Ball(V(0f, 0.85f, 0.55f), 0.95f, Solid.Black, 1f, 0.72f, 1.25f, 18);
            s.Rim = false;
            s.Ball(V(-0.3f, 1.42f, 1.15f), 0.09f, Solid.Light, 2f, 0.6f, 1f, 8);
            s.Rim = true;
            s.Box(V(0f, 1.25f, -1.15f), V(0.15f, 0f, 0f), V(0f, 0.24f, 0.06f), V(0f, -0.2f, 0.78f), Solid.Accent);
            for (int i = 0; i < 3; i++)
            {
                s.At = Frame.Turned(Vector3.up, i * 120f + 180f);
                s.Capsule(V(0f, -0.1f, 2.3f), V(0f, -0.1f, 3.6f), 0.48f, Solid.Accent, 14);
                s.Rod(V(0f, -0.7f, 2.95f), V(0f, -0.4f, 2.95f), 0.44f, 0.36f, Solid.Metal, 14);
                s.Rim = false;
                s.Rod(V(0f, -0.74f, 2.95f), V(0f, -0.45f, 2.95f), 0.27f, 0.27f, Solid.Light, 12);
                s.Rim = true;

                s.At = Frame.Turned(Vector3.up, i * 120f + 240f);
                Vector3 a = V(0f, -0.6f, 1.2f), b = V(0f, -1.75f, 2.15f), c = V(0f, -3.5f, 1.55f), d = V(0f, -4.25f, 0.72f);
                s.Bar(a, b, 0.3f, 0.24f, Solid.Metal);
                s.Bar(b, c, 0.4f, 0.3f, Solid.Main);
                s.Bar(c, d, 0.24f, 0.18f, Solid.Accent);
                s.Rod(b + V(-0.26f, 0f, 0f), b + V(0.26f, 0f, 0f), 0.28f, 0.28f, Solid.Accent, 12);
                s.Rod(c + V(-0.22f, 0f, 0f), c + V(0.22f, 0f, 0f), 0.2f, 0.2f, Solid.Metal, 10);
            }
            return s.Mesh;
        }

        static List<Vector3> Circle(float r, float y, int n)
        {
            var p = new List<Vector3>();
            for (int i = 0; i < n; i++) { float a = Mathf.PI * 2f * i / n; p.Add(V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r)); }
            return p;
        }

        /// <summary>A hard-edged attack ship with four forward-swept wings. Nose along +Z.</summary>
        public static MeshData Mutant()
        {
            var s = new Solid();
            Frame along = new Frame { O = V(0f, 0f, 0.5f), X = Vector3.right, Y = Vector3.forward, Z = Vector3.down };
            s.Turn(along, 6, Solid.Main, true, 1f, 0.72f, P(0f, -2.2f), P(0.75f, -2.2f), P(0.95f, 0f), P(0.08f, 3.6f), P(0f, 3.6f));
            s.Box(V(0f, 0.72f, -0.5f), V(0.12f, 0f, 0f), V(0f, 0.25f, 0f), V(0f, -0.1f, 1.2f), Solid.Accent);
            s.Rim = false;
            s.Box(V(0f, 0.45f, 1.55f), V(0.42f, 0f, 0f), V(0f, 0.05f, 0.012f), V(0f, -0.07f, 0.26f), Solid.Light);
            s.Rim = true;
            foreach (float roll in new[] { 28f, -28f, 152f, 208f })
            {
                s.At = Frame.Turned(Vector3.forward, roll);
                s.Plate(0.2f, Solid.Main, P(0.4f, -1.5f), P(1.7f, -1.2f), P(4.3f, 2.6f), P(2f, 0.75f), P(0.4f, 0.9f));
                s.Rim = false;
                s.Plate(0.3f, Solid.Accent, P(2f, 0.75f), P(2.25f, 0.45f), P(4.3f, 2.6f));
                s.Bar(V(1.05f, 0.12f, -0.55f), V(1.85f, 0.12f, -0.25f), 0.08f, 0.04f, Solid.Black);
                s.Rim = true;
                s.Rod(V(1.75f, 0f, -0.25f), V(1.75f, 0f, 1.75f), 0.14f, 0.12f, Solid.Metal, 8);
            }
            s.At = Frame.World;
            foreach (float x in new[] { -0.55f, 0.55f })
            {
                s.Rod(V(x, 0f, -2.6f), V(x, 0f, -1.4f), 0.42f, 0.36f, Solid.Metal, 12);
                s.Rim = false;
                s.Rod(V(x, 0f, -2.64f), V(x, 0f, -2f), 0.28f, 0.28f, Solid.Light, 10);
                s.Rim = true;
            }
            return s.Mesh;
        }

        // ------------------------------------------------------------------ people

        public const int StepFrames = 8;

        /// <summary>
        /// A trooper in white armour over a black suit, larger than life so you can spot them. Feet at the origin.
        /// Frames 0 to 7 make a full step, or a full kick when they are in the air.
        /// </summary>
        public static MeshData Human(bool inAir, int frame)
        {
            var s = new Solid();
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

            s.Rod(V(0f, 1.3f, 0f), V(0f, 1.95f, 0f), 0.36f, 0.34f, Solid.Black, 14);
            s.Turn(new Frame { O = V(0f, 1.76f, 0f), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }, 18, Solid.Main, false, 1f, 0.7f,
                P(0f, 0f), P(0.42f, 0f), P(0.56f, 0.64f), P(0.5f, 0.78f), P(0.3f, 0.88f), P(0f, 0.9f));
            s.Turn(new Frame { O = V(0f, 1.14f, 0f), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }, 16, Solid.Main, false, 1f, 0.74f,
                P(0f, 0f), P(0.33f, 0f), P(0.42f, 0.3f), P(0f, 0.31f));
            s.Box(V(0f, 2.12f, -0.47f), 0.62f, 0.72f, 0.3f, Solid.Metal);
            s.Rim = false;
            s.Rod(V(0f, 1.44f, 0f), V(0f, 1.56f, 0f), 0.385f, 0.385f, Solid.Black, 14);
            s.Box(V(0f, 1.5f, 0.36f), 0.22f, 0.16f, 0.08f, Solid.Steel);
            s.Box(V(0f, 2.1f, 0.345f), 0.03f, 0.56f, 0.06f, Solid.Black);
            s.Box(V(0.24f, 2.26f, 0.35f), 0.3f, 0.09f, 0.08f, Solid.Accent);
            s.Rod(V(0f, 2.5f, 0f), V(0f, 2.8f, 0f), 0.2f, 0.17f, Solid.Black, 10);
            s.Rim = true;

            // Helmet: a smooth shell, one wide dark visor, a jaw guard with side filters and a crest.
            s.Ball(V(0f, 3.08f, 0f), 0.42f, Solid.Main, 1f, 1.05f, 1.06f, 18);
            s.Rod(V(0f, 2.69f, 0.03f), V(0f, 3.03f, 0.03f), 0.31f, 0.41f, Solid.Main, 16);
            s.Rim = false;
            Visor(s);
            s.Box(V(0f, 2.82f, 0.38f), 0.2f, 0.13f, 0.06f, Solid.Black);
            foreach (float x in new[] { -0.26f, 0.26f }) s.Rod(V(x, 2.8f, 0.24f), V(x, 2.8f, 0.4f), 0.09f, 0.09f, Solid.Steel, 10);
            s.Box(V(0f, 3.5f, -0.02f), 0.1f, 0.12f, 0.75f, Solid.Accent);
            s.Rim = true;

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                var hip = V(side * 0.22f, 1.24f, 0f); var shoulder = V(side * 0.62f, 2.42f, 0f);
                Limb(s, hip, knee[i], foot[i], 0.2f);
                Limb(s, shoulder, elbow[i], hand[i], 0.155f);
                s.Ball(knee[i] + V(0f, 0f, 0.1f), 0.13f, Solid.Main, 1f, 1.1f, 0.7f, 10);
                s.Ball(foot[i] + V(0f, 0f, 0.09f), 0.19f, Solid.Main, 0.95f, 0.72f, 1.5f, 12);
                s.Ball(shoulder + V(side * 0.05f, 0.03f, 0f), 0.25f, Solid.Main, 1f, 0.9f, 1f, 12);
                s.Ball(hand[i], 0.13f, Solid.Black, 1f, 1f, 1f, 10);
            }
            return s.Mesh;
        }

        static void Limb(Solid s, Vector3 a, Vector3 b, Vector3 c, float r)
        {
            s.Rim = false;
            s.Capsule(a, b, r * 0.7f, Solid.Black, 8); s.Capsule(b, c, r * 0.7f, Solid.Black, 8);
            s.Rim = true;
            s.Rod(Vector3.Lerp(a, b, 0.18f), Vector3.Lerp(a, b, 0.84f), r * 1.12f, r * 0.98f, Solid.Main, 12);
            s.Rod(Vector3.Lerp(b, c, 0.16f), Vector3.Lerp(b, c, 0.88f), r * 1.08f, r * 0.92f, Solid.Main, 12);
        }

        static void Visor(Solid s)
        {
            const int n = 12;
            var p = new Vector3[n + 1, 3];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, (float)i / n);
                for (int j = 0; j < 3; j++) p[i, j] = V(Mathf.Sin(a) * 0.445f, 2.98f + j * 0.1f, 0.03f + Mathf.Cos(a) * 0.455f);
            }
            s.Sheet(p, V(0f, 3.08f, 9f), Solid.Black);
        }

        // ------------------------------------------------------------------ things that fly about

        /// <summary>The grappling hand, pointing along +Z.</summary>
        public static MeshData Hand(bool open)
        {
            var s = new Solid();
            s.Box(V(0f, 0f, 0.2f), 1.5f, 0.5f, 1.3f, Solid.Main);
            s.Rod(V(0f, 0f, -1.5f), V(0f, 0f, -0.4f), 0.3f, 0.5f, Solid.Accent, 12);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.6f + 0.4f * i, spread = open ? x * 0.5f : 0f;
                Vector3 knuckle = V(x, 0f, 0.85f), mid = V(x + spread, open ? 0.15f : -0.1f, 1.7f);
                Vector3 tip = open ? V(x + spread * 1.8f, -0.1f, 2.4f) : V(x, -0.85f, 1.4f);
                s.Capsule(knuckle, mid, 0.15f, Solid.Main, 8);
                s.Capsule(mid, tip, 0.13f, Solid.Accent, 8);
            }
            s.Capsule(V(0.7f, 0f, 0f), open ? V(1.7f, 0f, 0.8f) : V(1f, -0.6f, 0.8f), 0.17f, Solid.Accent, 8);
            return s.Mesh;
        }

        public static MeshData Laser()
        {
            var s = new Solid { Rim = false };
            s.Rod(V(0f, 0f, -4f), Vector3.zero, 0.02f, 0.2f, Color.white, 6);
            s.Rod(Vector3.zero, V(0f, 0f, 4f), 0.2f, 0.02f, Color.white, 6);
            return s.Mesh;
        }

        /// <summary>A six-pointed jack: nothing the player fires looks like it.</summary>
        public static MeshData EnemyShot()
        {
            var s = new Solid();
            var glow = new Color(1f, 0f, 0.7f, 1f);
            foreach (Vector3 d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                s.Rod(d * 0.1f, d * 1.7f, 0.42f, 0.05f, glow, 6);
            return s.Mesh;
        }

        // ------------------------------------------------------------------ the moon

        /// <summary>The surface in 80 pieces, so the ones out of view are not drawn. Red is the tone of the rock.</summary>
        public static List<MeshData> Planet(PlanetShape shape, int cuts)
        {
            var parts = new List<MeshData>();
            foreach (Vector3[] f in MeshData.Icosahedron())
                MeshData.Subdivide(f[0], f[1], f[2], 1, (a, b, c) => parts.Add(Patch(shape, a, b, c, cuts)));
            Hem(shape, parts);
            return parts;
        }

        static MeshData Patch(PlanetShape shape, Vector3 a, Vector3 b, Vector3 c, int n)
        {
            var m = new MeshData();
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n - i; j++)
                {
                    Vector3 d = (a * ((float)(n - i - j) / n) + b * ((float)i / n) + c * ((float)j / n)).normalized;
                    float tone = shape.Tone(d);
                    m.Vert(shape.Ground(d), shape.Normal(d), new Color(tone, CaveWalls.MouthGlow(shape, shape.Ground(d)), 0f, 1f), Vector3.zero);
                }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n - i; j++)
                {
                    int p = Row(i, n) + j, q = Row(i + 1, n) + j;
                    if (!InMouth(shape, m, p, q, p + 1)) m.FaceOut(p, q, p + 1, m.Verts[p]);
                    if (j < n - i - 1 && !InMouth(shape, m, q, q + 1, p + 1)) m.FaceOut(q, q + 1, p + 1, m.Verts[p]);
                }
            return m;
        }

        /// <summary>The cave walls carry on where the ground meets a hole, so the ground is left out there.</summary>
        static bool InMouth(PlanetShape shape, MeshData m, int a, int b, int c)
        {
            return CaveWalls.FromHole(shape, m.Verts[a]) < CaveWalls.Cut || CaveWalls.FromHole(shape, m.Verts[b]) < CaveWalls.Cut || CaveWalls.FromHole(shape, m.Verts[c]) < CaveWalls.Cut;
        }

        /// <summary>Folds the ground down along the holes, so no gap shows between it and the cave walls.</summary>
        static void Hem(PlanetShape shape, List<MeshData> parts)
        {
            // An edge that only one triangle has is an edge of the hole. Corners are matched by where they are.
            var count = new Dictionary<Vector3Pair, int>();
            var edges = new List<KeyValuePair<MeshData, int[]>>();
            foreach (MeshData m in parts)
                for (int i = 0; i < m.Tris.Count; i++)
                {
                    int a = m.Tris[i], b = m.Tris[i % 3 == 2 ? i - 2 : i + 1], c = m.Tris[i - i % 3 + (i + 2) % 3];
                    if (CaveWalls.FromMouth(shape, m.Verts[a]) > 90f) continue;
                    var key = new Vector3Pair(m.Verts[a], m.Verts[b]);
                    int n;
                    count.TryGetValue(key, out n);
                    count[key] = n + 1;
                    if (CaveWalls.FromHole(shape, m.Verts[a]) < 17f && CaveWalls.FromHole(shape, m.Verts[b]) < 17f) edges.Add(new KeyValuePair<MeshData, int[]>(m, new[] { a, b, c }));
                }
            foreach (KeyValuePair<MeshData, int[]> e in edges)
            {
                MeshData m = e.Key;
                int a = e.Value[0], b = e.Value[1];
                if (count[new Vector3Pair(m.Verts[a], m.Verts[b])] != 1) continue;
                Vector3 up = m.Verts[a].normalized, way = (m.Verts[a] + m.Verts[b]) * 0.5f - m.Verts[e.Value[2]];
                int c = m.Vert(m.Verts[a] - up * 3.5f, m.Normals[a], m.Colors[a], Vector3.zero), d = m.Vert(m.Verts[b] - up * 3.5f, m.Normals[b], m.Colors[b], Vector3.zero);
                way -= up * Vector3.Dot(way, up);
                m.FaceOut(a, b, c, way); m.FaceOut(b, d, c, way);
            }
        }

        /// <summary>The two ends of an edge, whichever way round, to the nearest few centimetres.</summary>
        struct Vector3Pair : System.IEquatable<Vector3Pair>
        {
            readonly long a, b;
            public Vector3Pair(Vector3 p, Vector3 q) { long x = Key(p), y = Key(q); a = x < y ? x : y; b = x < y ? y : x; }
            static long Key(Vector3 v) { return ((long)Mathf.FloorToInt(v.x * 20f + 0.5f) + 100000) * 1000000000000L + ((long)Mathf.FloorToInt(v.y * 20f + 0.5f) + 100000) * 1000000L + Mathf.FloorToInt(v.z * 20f + 0.5f) + 100000; }
            public bool Equals(Vector3Pair o) { return a == o.a && b == o.b; }
            public override bool Equals(object o) { return o is Vector3Pair && Equals((Vector3Pair)o); }
            public override int GetHashCode() { return (a * 31 + b).GetHashCode(); }
        }

        static int Row(int i, int n) { return i * (n + 1) - i * (i - 1) / 2; }

        /// <summary>Boulders. Red is the tone, like the ground. They give a sense of speed close to the ground.</summary>
        public static MeshData Rocks(PlanetShape shape, int seed)
        {
            var rng = new System.Random(seed);
            var m = new MeshData();
            List<Vector3[]> ball = MeshData.Icosahedron();
            for (int i = 0; i < 520; i++)
            {
                Vector3 d = Geo.RandomDir(rng);
                float u = Geo.Range(rng, 0f, 1f), r = 0.6f + 2.6f * u * u * u;
                if (shape.NearMouth(d, 4f)) continue;
                Vector3 at = shape.Ground(d) + d * (r * 0.15f);
                Vector3 x = Geo.RandomDir(rng), y = Geo.AnyTangent(x), z = Vector3.Cross(x, y);
                float sx = r * Geo.Range(rng, 0.7f, 1.2f), sy = r * Geo.Range(rng, 0.5f, 0.9f), sz = r * Geo.Range(rng, 0.7f, 1.1f), tone = Geo.Range(rng, 0.45f, 0.9f);
                var c = new Color(tone, 0f, 0f, 1f);
                foreach (Vector3[] f in ball)
                {
                    var p = new Vector3[3];
                    for (int k = 0; k < 3; k++) p[k] = at + x * (f[k].x * sx) + y * (f[k].y * sy) + z * (f[k].z * sz);
                    Vector3 mid = (p[0] + p[1] + p[2]) / 3f;
                    if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), mid - at) > 0f) m.Tri(p[0], p[1], p[2], c); else m.Tri(p[0], p[2], p[1], c);
                }
            }
            return m;
        }

        /// <summary>A landing pad with lights. The origin is on top of it, in the middle, facing +Y.</summary>
        public static MeshData Pad(float radius, float floor)
        {
            var s = new Solid();
            s.Turn(Frame.World, 36, Solid.Main, false, 1f, 1f, P(0f, -4f), P(radius * 1.06f, -4f), P(radius * 1.06f, -0.5f), P(radius, 0f), P(0f, 0f));
            s.Rim = false;
            s.Pipe(Circle(radius * 0.92f, 0.03f, 40), 0.3f, 6, true, Lamp);
            s.Pipe(Circle(radius * 0.42f, 0.03f, 30), 0.3f, 6, true, Lamp);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * 2f * i / 6f;
                Vector3 d = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
                s.Bar(d * radius * 0.48f, d * radius * 0.84f, 0.5f, 0.3f, i % 2 == 0 ? Lamp : Solid.Metal);
            }
            s.Rim = true;
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / 4f;
                Post(s, V(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (radius * 1.03f), 5f);
            }
            // The floor of a hall curves like the planet does.
            for (int i = 0; i < s.Mesh.Verts.Count; i++)
            {
                Vector3 v = s.Mesh.Verts[i];
                s.Mesh.Verts[i] = V(v.x, v.y - (v.x * v.x + v.z * v.z) / (2f * floor), v.z);
            }
            return s.Mesh;
        }

        static readonly Color Lamp = new Color(1f, 1f, 1f, 1f);

        static void Post(Solid s, Vector3 at, float tall)
        {
            s.Rod(at - V(0f, 2f, 0f), at + V(0f, tall, 0f), 0.6f, 0.35f, Solid.Main, 10);
            s.Ball(at + V(0f, tall + 0.6f, 0f), 0.9f, Lamp, 1f, 1f, 1f, 12);
        }

        /// <summary>A round shelter with a door and lit windows. The door faces +Z.</summary>
        public static MeshData Shelter(float radius)
        {
            var s = new Solid();
            s.Turn(Frame.World, 28, Solid.Accent, false, 1f, 1f, P(0f, -3f), P(radius * 1.04f, -3f), P(radius * 1.04f, 0.7f), P(radius * 0.97f, 0.9f), P(0f, 0.9f));
            s.Ball(Vector3.zero, radius, Solid.Main, 1f, 0.92f, 1f, 28);
            s.Rim = false;
            for (int i = 1; i < 9; i++)
            {
                // Windows sit on the curve of the wall, all round except at the door.
                float a = Mathf.PI * 2f * i / 9f, up = 0.42f;
                Vector3 n = V(Mathf.Sin(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(a) * Mathf.Cos(up)), side = V(Mathf.Cos(a), 0f, -Mathf.Sin(a));
                s.Box(n * (radius * 0.985f), side * 0.85f, Vector3.Cross(n, side) * 0.5f, n * 0.12f, Lamp);
            }
            s.Pipe(Circle(radius * 0.62f, radius * 0.74f, 28), 0.14f, 6, true, Solid.Accent);
            s.Box(V(0f, 1.9f, radius * 0.93f), 3.4f, 4.6f, 1.4f, Solid.Accent);
            s.Box(V(0f, 1.8f, radius * 0.93f + 0.68f), 2.5f, 3.8f, 0.12f, Solid.Black);
            s.Box(V(0f, 4f, radius * 0.93f + 0.75f), 2.5f, 0.3f, 0.12f, Lamp);
            s.Rod(V(0f, radius * 0.9f, 0f), V(0f, radius * 1.25f, 0f), 0.18f, 0.08f, Solid.Steel, 6);
            s.Ball(V(0f, radius * 1.27f, 0f), 0.35f, Lamp, 1f, 1f, 1f, 8);
            return s.Mesh;
        }

        /// <summary>Direction of a lamp at the edge of a cave mouth. Number 0 is where the ramp starts.</summary>
        public static Vector3 MouthLamp(PlanetShape shape, int mouth, int i)
        {
            Vector3 up = shape.Mouths[mouth].Dir, side = Geo.Rotate(Geo.Tangent(shape.Cave.Paths[mouth][0], up), up, i * 36f), d = up;
            for (float metres = 24f; metres < 75f; metres += 1.5f)
            {
                float arc = metres / PlanetShape.Radius;
                d = up * Mathf.Cos(arc) + side * Mathf.Sin(arc);
                // Far enough back to stand on solid ground.
                if (!shape.OverHole(d) && !shape.OverHole((up * Mathf.Cos(arc - 0.012f) + side * Mathf.Sin(arc - 0.012f)).normalized)) break;
            }
            return d.normalized;
        }

        /// <summary>Lamps around the holes in the craters.</summary>
        public static MeshData CaveLights(PlanetShape shape)
        {
            var s = new Solid();
            for (int m = 0; m < shape.Mouths.Length; m++)
                for (int i = 0; i < 10; i++)
                {
                    // Two tall ones stand on either side of the ramp, like gate posts.
                    Vector3 d = MouthLamp(shape, m, i), side = Geo.Tangent(d, shape.Mouths[m].Dir);
                    s.At = new Frame { O = shape.Ground(d), X = Vector3.Cross(d, side), Y = d, Z = Geo.Tangent(side, d) };
                    Post(s, Vector3.zero, i == 1 || i == 9 ? 12f : 4f);
                }
            return s.Mesh;
        }

        /// <summary>Bands of light around the tunnels.</summary>
        public static MeshData CaveBands(PlanetShape shape)
        {
            const float Half = 0.7f, Thick = 0.55f, Buried = 0.9f;
            var m = new MeshData();
            foreach (Band b in shape.Cave.Bands)
            {
                int n = b.Wall.Length;
                for (int side = 0; side < 3; side++)
                {
                    // The face towards the middle of the tunnel, then the two edges, which reach into the rock.
                    int first = m.Verts.Count;
                    for (int j = 0; j < n; j++)
                    {
                        Vector3 way = (b.Middle - b.Wall[j]).normalized, face = b.Wall[j] + way * Thick, back = b.Wall[j] - way * Buried, half = b.Along * Half;
                        if (side == 0) { m.Vert(face - half, way, Lamp, Vector3.zero); m.Vert(face + half, way, Lamp, Vector3.zero); }
                        else
                        {
                            Vector3 edge = side == 1 ? half : -half;
                            m.Vert(face + edge, edge.normalized, Lamp, Vector3.zero); m.Vert(back + edge, edge.normalized, Lamp, Vector3.zero);
                        }
                    }
                    for (int j = 0; j < n; j++)
                    {
                        int p = first + j * 2, q = first + (j + 1) % n * 2;
                        m.FaceOut(p, p + 1, q, m.Normals[p]); m.FaceOut(q, p + 1, q + 1, m.Normals[p]);
                    }
                }
            }
            return m;
        }

        // ------------------------------------------------------------------ the ship from inside

        /// <summary>Metres from the pilot's eyes.</summary>
        public static MeshData Cockpit()
        {
            var s = new Solid { Rim = false };
            Vector3 eye = Vector3.zero;

            s.Sheet(Dashboard.Grid, eye, Solid.Main);
            // Padded edge along the top of the console, thinning out where it meets the side rails.
            Vector3[] pad = Curve.Sample(Dashboard.Top, 48, 0.15f, 0.85f);
            s.Pipe(pad, 0.03f, 10, false, Solid.Black);
            // Moulded rim around the glass.
            var rim = new List<Vector3>();
            foreach (Vector2 p in Dashboard.Glass(13f)) rim.Add(Dashboard.Point(p.x, p.y, 0.002f));
            s.Pipe(rim, 0.0055f, 6, true, Solid.Steel);

            // Canopy frame.
            s.Pipe(Curve.Sample(new[] { V(-0.62f, -0.42f, 0.62f), V(-0.56f, 0.05f, 0.72f), V(-0.34f, 0.42f, 0.74f), V(0f, 0.54f, 0.74f), V(0.34f, 0.42f, 0.74f), V(0.56f, 0.05f, 0.72f), V(0.62f, -0.42f, 0.62f) }, 48), 0.022f, 10, false, Solid.Main);
            foreach (float x in new[] { -1f, 1f })
            {
                s.Pipe(Curve.Sample(new[] { V(0.24f * x, -0.36f, 1.12f), V(0.33f * x, 0f, 0.98f), V(0.34f * x, 0.42f, 0.74f) }, 16), 0.013f, 8, false, Solid.Main);
                s.Pipe(Curve.Sample(new[] { V(0.62f * x, -0.41f, 0.62f), V(0.72f * x, -0.4f, 0.1f), V(0.72f * x, -0.4f, -0.8f) }, 16), 0.032f, 10, false, Solid.Main);
                s.Pipe(Curve.Sample(new[] { V(0.34f * x, 0.42f, 0.74f), V(0.36f * x, 0.6f, 0.1f), V(0.36f * x, 0.5f, -0.8f) }, 16), 0.016f, 8, false, Solid.Main);
                // Posts of the head-up glass.
                s.Pipe(Curve.Sample(new[] { V(0.2f * x, -0.34f, 1f), V(0.2f * x, -0.05f, 0.96f), V(0.2f * x, 0.12f, 0.91f) }, 10), 0.0045f, 6, false, Solid.Accent);
            }

            // Footwell below the console, side shelves and floor, so there is no hole when you look down.
            var well = new List<Vector3> { V(-0.46f, -0.7f, -0.9f) };
            well.AddRange(Curve.Sample(Dashboard.Bottom, 48));
            well.Add(V(0.46f, -0.7f, -0.9f));
            var wall = new Vector3[well.Count, 5];
            for (int i = 0; i < well.Count; i++) for (int j = 0; j < 5; j++) wall[i, j] = well[i] + V(0f, -0.125f * j, 0f);
            s.Sheet(wall, V(0f, -0.9f, 0f), Solid.Main);
            foreach (float x in new[] { -1f, 1f })
                s.Sheet(new[,] { { V(0.74f * x, -0.4f, 0f), V(0.46f * x, -0.7f, 0f) }, { V(0.74f * x, -0.4f, -0.9f), V(0.46f * x, -0.7f, -0.9f) } }, eye, Solid.Main);
            s.Box(V(0f, -1.17f, -0.05f), 1.1f, 0.04f, 1.75f, Solid.Black);
            s.Box(V(0f, -0.1f, -0.92f), 1.7f, 2.2f, 0.06f, Solid.Main);
            s.Box(V(0f, -0.05f, -0.42f), 0.46f, 0.9f, 0.12f, Solid.Black);

            // The nose beyond the glass.
            Frame nose = new Frame { O = V(0f, -0.86f, 1.3f), X = Vector3.right, Y = Vector3.forward, Z = Vector3.down };
            s.Turn(nose, 24, Solid.Main, false, 1f, 0.42f, P(0.55f, 0f), P(0.28f, 1.75f), P(0f, 3.4f));
            s.Bar(V(0f, -0.63f, 1.45f), V(0f, -0.79f, 3.6f), 0.05f, 0.02f, Solid.Accent);

            // Socket for the bomb button and slot for the throttle.
            s.At = Dashboard.Mount(Dashboard.ButtonSpot);
            s.Rod(V(0f, -0.01f, 0f), V(0f, 0.015f, 0f), 0.07f, 0.058f, Solid.Main, 28);
            s.At = Dashboard.Mount(Dashboard.ThrottleSpot);
            s.Box(V(0f, 0.002f, 0f), 0.05f, 0.012f, 0.16f, Solid.Black);
            return s.Mesh;
        }

        /// <summary>The yellow cap. Its base sits at the origin and it is pressed along -Y.</summary>
        public static MeshData BombCap()
        {
            var s = new Solid { Rim = false };
            s.Turn(Frame.World, 28, Solid.Main, false, 1f, 1f, P(0f, 0f), P(0.043f, 0f), P(0.041f, 0.026f), P(0.034f, 0.033f), P(0f, 0.035f));
            return s.Mesh;
        }

        /// <summary>The throttle lever. It tips forward and back around the origin.</summary>
        public static MeshData Throttle()
        {
            var s = new Solid { Rim = false };
            s.Bar(V(0f, -0.01f, 0f), V(0f, 0.09f, 0f), 0.022f, 0.03f, Solid.Metal);
            s.Capsule(V(-0.03f, 0.095f, 0f), V(0.03f, 0.095f, 0f), 0.022f, Solid.Accent, 14);
            return s.Mesh;
        }

        // ------------------------------------------------------------------ simple shapes

        /// <summary>Plain unit sphere, for the bomb's shockwave and the comfort shade.</summary>
        public static MeshData Ball(int detail)
        {
            var m = new MeshData();
            foreach (Vector3[] f in MeshData.Icosahedron())
                MeshData.Subdivide(f[0], f[1], f[2], detail, (a, b, c) =>
                {
                    int i = m.Vert(a, a, Color.white, Vector3.zero);
                    m.Vert(b, b, Color.white, Vector3.zero); m.Vert(c, c, Color.white, Vector3.zero);
                    m.FaceOut(i, i + 1, i + 2, a);
                });
            return m;
        }

        /// <summary>A soft round shadow lying in the XZ plane.</summary>
        public static MeshData Shadow()
        {
            var m = new MeshData();
            const int n = 20;
            Color mid = new Color(1f, 1f, 1f, 1f), clear = new Color(1f, 1f, 1f, 0f);
            m.Vert(Vector3.zero, Vector3.up, mid, Vector3.zero);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 2f * i / n;
                Vector3 d = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
                m.Vert(d * 0.7f, Vector3.up, mid, Vector3.zero); m.Vert(d, Vector3.up, clear, Vector3.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = 1 + i * 2, b = 1 + (i + 1) % n * 2;
                m.FaceOut(0, a, b, Vector3.up); m.FaceOut(a, a + 1, b, Vector3.up); m.FaceOut(b, a + 1, b + 1, Vector3.up);
            }
            return m;
        }

        public static MeshData Stars(int seed)
        {
            var rng = new System.Random(seed);
            var m = new MeshData();
            for (int i = 0; i < 700; i++)
            {
                Vector3 d = Geo.RandomDir(rng), u = Geo.AnyTangent(d), v = Vector3.Cross(d, u);
                float s = Geo.Range(rng, 0.7f, 2.2f), b = Geo.Range(rng, 0.35f, 1f);
                m.Tri(d * 1200f + u * s, d * 1200f - u * s + v * s, d * 1200f - u * s - v * s, new Color(b, b, b, 1f));
            }
            return m;
        }
    }
}
