using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// Turns the cave formula into walls to look at. Space is cut into small cubes, every cube the rock surface
    /// passes through gets one corner, and neighbouring corners are joined up. Colours: red is the tone of the
    /// rock, green is lamp light, blue is how far underground it is, alpha is 0 where that light is yellow.
    /// </summary>
    public class CaveWalls
    {
        /// <summary>
        /// The planet's own surface stops this many metres from the edge of a hole, and the cave walls take over.
        /// They carry on underneath it until End.
        /// </summary>
        public const float Cut = 5.5f, End = 16f;
        const float Size = 3.6f;
        const int N = 10, G = N + 2;

        readonly PlanetShape shape;
        readonly float[] field = new float[G * G * G];
        readonly int[] corner = new int[(G - 1) * (G - 1) * (G - 1)];
        readonly List<Vector3> lamps = new List<Vector3>();

        CaveWalls(PlanetShape shape)
        {
            this.shape = shape;
            foreach (Hall h in shape.Cave.Halls)
                if (h.HasBase) for (int i = 0; i < 4; i++) { float a = Mathf.PI * (0.25f + 0.5f * i); lamps.Add(h.Spot(Mathf.Sin(a) * 27f, Mathf.Cos(a) * 27f, 5f)); }
        }

        /// <summary>Metres from the middle of the nearest cave mouth, measured along the ground.</summary>
        public static float FromMouth(PlanetShape shape, Vector3 p)
        {
            return Geo.AngleDeg(p, shape.Mouths[shape.NearestMouthIndex(p)].Dir) * Mathf.Deg2Rad * PlanetShape.Radius;
        }

        /// <summary>Metres of rock between a spot on the ground and the nearest cave. Large when there is none close by.</summary>
        public static float FromHole(PlanetShape shape, Vector3 p)
        {
            return FromMouth(shape, p) > 95f ? 1000f : -shape.Cave.Open(p, false);
        }

        /// <summary>Light from the lamps around a crater's hole on the ground near them.</summary>
        public static float MouthGlow(PlanetShape shape, Vector3 p)
        {
            float d = (FromHole(shape, p) - 5f) / 9f;
            return d > 1.6f ? 0f : Mathf.Exp(-d * d);
        }

        /// <summary>The walls in chunks, so the ones out of view are not drawn.</summary>
        public static List<MeshData> Build(PlanetShape shape)
        {
            var w = new CaveWalls(shape);
            var blocks = new HashSet<long>();
            const float Wide = N * Size;
            foreach (Vector3[] path in shape.Cave.Paths) foreach (Vector3 p in path) w.Mark(blocks, p, p.magnitude > 225f ? 40f : 28f);
            foreach (Hall h in shape.Cave.Halls) w.Mark(blocks, h.Centre, h.Wide + 6f);
            foreach (CaveMouth m in shape.Mouths) w.Mark(blocks, m.Dir * 262f, 49f);

            var chunks = new Dictionary<long, List<long>>();
            foreach (long key in blocks)
            {
                int x, y, z;
                Unpack(key, out x, out y, out z);
                long chunk = Pack(x >> 1, y >> 1, z >> 1);
                if (!chunks.ContainsKey(chunk)) chunks[chunk] = new List<long>();
                chunks[chunk].Add(key);
            }
            var work = new List<List<long>>(chunks.Values);
            var done = new MeshData[work.Count];
            System.Threading.Tasks.Parallel.For(0, work.Count, () => new CaveWalls(shape), (i, state, walls) =>
            {
                done[i] = new MeshData();
                foreach (long key in work[i])
                {
                    int x, y, z;
                    Unpack(key, out x, out y, out z);
                    var middle = new Vector3((x + 0.5f) * Wide, (y + 0.5f) * Wide, (z + 0.5f) * Wide);
                    if (middle.magnitude > 240f || Mathf.Abs(shape.Open(middle)) < Wide * 1.1f) walls.Fill(done[i], x, y, z);
                }
                return walls;
            }, walls => { });
            var parts = new List<MeshData>();
            foreach (MeshData m in done) if (m.Tris.Count > 0) parts.Add(m);
            return parts;
        }

        /// <summary>True for a piece of wall that can be seen from outside, through the hole in a crater.</summary>
        public static bool NearSurface(MeshData part)
        {
            foreach (Vector3 v in part.Verts) if (v.magnitude > 215f) return true;
            return false;
        }

        static long Pack(int x, int y, int z) { return ((long)(x + 512) << 20) | ((long)(y + 512) << 10) | (long)(z + 512); }
        static void Unpack(long k, out int x, out int y, out int z) { x = (int)(k >> 20) - 512; y = (int)(k >> 10 & 1023) - 512; z = (int)(k & 1023) - 512; }

        void Mark(HashSet<long> blocks, Vector3 p, float r)
        {
            const float Wide = N * Size;
            for (int x = Mathf.FloorToInt((p.x - r) / Wide); x <= Mathf.FloorToInt((p.x + r) / Wide); x++)
                for (int y = Mathf.FloorToInt((p.y - r) / Wide); y <= Mathf.FloorToInt((p.y + r) / Wide); y++)
                    for (int z = Mathf.FloorToInt((p.z - r) / Wide); z <= Mathf.FloorToInt((p.z + r) / Wide); z++) blocks.Add(Pack(x, y, z));
        }

        /// <summary>The cave formula, with the ground sunk a little where it runs under the planet's own surface.</summary>
        float Field(Vector3 p)
        {
            float open = shape.Open(p, false);
            if (p.magnitude > 245f) open += 1.1f * Geo.Smooth(Cut - 1f, Cut + 3f, FromHole(shape, p)) * Geo.Smooth(-14f, -6f, shape.Clearance(p));
            return open;
        }

        static int At(int i, int j, int k) { return (i * G + j) * G + k; }
        static int Cell(int i, int j, int k) { return (i * (G - 1) + j) * (G - 1) + k; }

        void Fill(MeshData mesh, int bx, int by, int bz)
        {
            // One extra layer on the low side, so chunks meet without gaps.
            var from = new Vector3((bx * N - 1) * Size, (by * N - 1) * Size, (bz * N - 1) * Size);
            bool open = false, rock = false;
            for (int i = 0; i < G; i++) for (int j = 0; j < G; j++) for (int k = 0; k < G; k++)
            {
                float f = Field(from + new Vector3(i, j, k) * Size);
                field[At(i, j, k)] = f;
                if (f > 0f) open = true; else rock = true;
            }
            if (!open || !rock) return;

            for (int i = 0; i < G - 1; i++) for (int j = 0; j < G - 1; j++) for (int k = 0; k < G - 1; k++) corner[Cell(i, j, k)] = Corner(mesh, from, i, j, k);

            for (int i = 1; i < G - 1; i++) for (int j = 1; j < G - 1; j++) for (int k = 1; k < G - 1; k++)
            {
                float f = field[At(i, j, k)];
                if (f > 0f != field[At(i + 1, j, k)] > 0f) Join(mesh, Cell(i, j - 1, k - 1), Cell(i, j, k - 1), Cell(i, j, k), Cell(i, j - 1, k));
                if (f > 0f != field[At(i, j + 1, k)] > 0f) Join(mesh, Cell(i - 1, j, k - 1), Cell(i, j, k - 1), Cell(i, j, k), Cell(i - 1, j, k));
                if (f > 0f != field[At(i, j, k + 1)] > 0f) Join(mesh, Cell(i - 1, j - 1, k), Cell(i, j - 1, k), Cell(i, j, k), Cell(i - 1, j, k));
            }
        }

        /// <summary>One point on the rock inside this cube, or -1.</summary>
        int Corner(MeshData mesh, Vector3 from, int i, int j, int k)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int e = 0; e < 12; e++)
            {
                // The four edges along each axis.
                int axis = e >> 2, u = e & 1, v = e >> 1 & 1;
                int ax = axis == 0 ? 0 : u, ay = axis == 1 ? 0 : axis == 0 ? u : v, az = axis == 2 ? 0 : v;
                int cx = ax + (axis == 0 ? 1 : 0), cy = ay + (axis == 1 ? 1 : 0), cz = az + (axis == 2 ? 1 : 0);
                float a = field[At(i + ax, j + ay, k + az)], b = field[At(i + cx, j + cy, k + cz)];
                if (a > 0f == b > 0f) continue;
                sum += Vector3.Lerp(new Vector3(i + ax, j + ay, k + az), new Vector3(i + cx, j + cy, k + cz), a / (a - b));
                n++;
            }
            if (n == 0) return -1;
            Vector3 p = from + sum * (Size / n);
            if (p.magnitude > 245f && FromHole(shape, p) > End) return -1;

            // Settle exactly on the surface.
            Vector3 normal = Slope(p);
            p -= normal * Mathf.Clamp(Field(p), -1f, 1f);
            float glow = 0f, yellow = 0f, inside = shape.Depth(p);
            if (inside > 0f)
            {
                foreach (Band b in shape.Cave.Bands)
                {
                    Vector3 to = p - b.Middle;
                    if (to.sqrMagnitude > 900f) continue;
                    float along = Vector3.Dot(to, b.Along);
                    yellow += Mathf.Exp(-along * along / 45f);
                }
                foreach (Vector3 lamp in lamps)
                {
                    Vector3 to = lamp - p;
                    float d = to.sqrMagnitude;
                    if (d < 2500f) glow += Mathf.Exp(-d / 420f) * (0.55f + 0.45f * Mathf.Max(0f, Vector3.Dot(normal, to.normalized)));
                }
            }
            glow = Mathf.Max(glow, MouthGlow(shape, p) * (1f - inside));
            float warm = yellow / Mathf.Max(0.01f, yellow + glow);
            glow += yellow;
            float tone = Mathf.Clamp01(Mathf.Lerp(shape.Tone(p.normalized), 0.6f + 0.6f * shape.Noise(p * 0.045f), inside));
            return mesh.Vert(p, normal, new Color(tone, Mathf.Min(1f, glow), inside, 1f - warm), Vector3.zero);
        }

        Vector3 Slope(Vector3 p)
        {
            const float e = 1.1f;
            return new Vector3(Field(p + Vector3.right * e) - Field(p - Vector3.right * e), Field(p + Vector3.up * e) - Field(p - Vector3.up * e),
                Field(p + Vector3.forward * e) - Field(p - Vector3.forward * e)).normalized;
        }

        void Join(MeshData mesh, int a, int b, int c, int d)
        {
            a = corner[a]; b = corner[b]; c = corner[c]; d = corner[d];
            if (a < 0 || b < 0 || c < 0 || d < 0) return;
            Vector3 way = mesh.Normals[a] + mesh.Normals[b] + mesh.Normals[c] + mesh.Normals[d];
            // Split along the shorter diagonal, which gives smoother walls.
            if ((mesh.Verts[a] - mesh.Verts[c]).sqrMagnitude <= (mesh.Verts[b] - mesh.Verts[d]).sqrMagnitude) { mesh.FaceOut(a, b, c, way); mesh.FaceOut(a, c, d, way); }
            else { mesh.FaceOut(a, b, d, way); mesh.FaceOut(b, c, d, way); }
        }
    }
}
