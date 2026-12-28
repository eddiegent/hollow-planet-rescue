using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// Every object in the game, built in code. These shapes only say which parts are main colour, accent or
    /// bare metal: the palette supplies the colours, so they can change while playing. Each kind of object
    /// has its own silhouette.
    /// </summary>
    public static partial class Models
    {
        static Vector2 P(float x, float y) { return new Vector2(x, y); }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        static List<Vector3> Circle(float r, float y, int n)
        {
            var p = new List<Vector3>();
            for (int i = 0; i < n; i++) { float a = Mathf.PI * 2f * i / n; p.Add(V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r)); }
            return p;
        }

        // ------------------------------------------------------------------ things that fly about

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
                        if (side == 0) { m.Vert(face - half, way, Solid.Lamp, Vector3.zero); m.Vert(face + half, way, Solid.Lamp, Vector3.zero); }
                        else
                        {
                            Vector3 edge = side == 1 ? half : -half;
                            m.Vert(face + edge, edge.normalized, Solid.Lamp, Vector3.zero); m.Vert(back + edge, edge.normalized, Solid.Lamp, Vector3.zero);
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
