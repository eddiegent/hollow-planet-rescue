using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// Works out how much sky each corner of a model can see, by sending out rays. Gaps and corners come out
    /// darker, which is most of what makes separate parts look like one solid object. Done once, while loading.
    /// </summary>
    public static class Occlusion
    {
        const int Rays = 40;

        /// <summary>reach is how far away a surface can be and still shade another, in the model's own units.</summary>
        public static MeshData Bake(MeshData m, float reach)
        {
            var open = new float[m.Verts.Count];
            var grid = new Grid(m, reach / 5f);
            float lift = reach * 0.012f;
            Parallel.For(0, open.Length, i =>
            {
                Vector3 n = m.Normals[i].normalized, u = Geo.AnyTangent(n), v = Vector3.Cross(n, u), from = m.Verts[i] + n * lift;
                float dark = 0f;
                for (int k = 0; k < Rays; k++)
                {
                    // Spread evenly, and closer together straight up, where light counts for more.
                    float r = Mathf.Sqrt((k + 0.5f) / Rays) * 0.985f, a = k * 2.399963f;
                    float hit = grid.Hit(from, u * (r * Mathf.Cos(a)) + v * (r * Mathf.Sin(a)) + n * Mathf.Sqrt(1f - r * r), reach);
                    if (hit < reach) dark += 1f - hit / reach;
                }
                open[i] = Mathf.Clamp01(1f - dark / Rays);
            });
            m.Open = open;
            return m;
        }

        /// <summary>The same model in another pose: its corners are in the same order, so the result can be shared.</summary>
        public static MeshData Share(MeshData m, MeshData from, float reach)
        {
            if (from.Open == null || from.Open.Length != m.Verts.Count) return Bake(m, reach);
            m.Open = from.Open;
            return m;
        }

        /// <summary>Triangles sorted into cubes of space, so a ray only tests the ones it passes near.</summary>
        class Grid
        {
            readonly MeshData m;
            readonly float size;
            readonly Vector3 low;
            readonly int nx, ny, nz;
            readonly List<int>[] cells;

            public Grid(MeshData m, float wanted)
            {
                this.m = m;
                Vector3 a = m.Verts[0], b = a;
                foreach (Vector3 v in m.Verts) { a = Vector3.Min(a, v); b = Vector3.Max(b, v); }
                float widest = Mathf.Max(b.x - a.x, Mathf.Max(b.y - a.y, b.z - a.z));
                size = Mathf.Max(wanted, widest / 48f);
                low = a;
                nx = (int)((b.x - a.x) / size) + 1; ny = (int)((b.y - a.y) / size) + 1; nz = (int)((b.z - a.z) / size) + 1;
                cells = new List<int>[nx * ny * nz];
                for (int t = 0; t < m.Tris.Count; t += 3)
                {
                    Vector3 p = m.Verts[m.Tris[t]], q = m.Verts[m.Tris[t + 1]], r = m.Verts[m.Tris[t + 2]];
                    Vector3 lo = Vector3.Min(p, Vector3.Min(q, r)) - low, hi = Vector3.Max(p, Vector3.Max(q, r)) - low;
                    for (int x = At(lo.x, nx); x <= At(hi.x, nx); x++)
                        for (int y = At(lo.y, ny); y <= At(hi.y, ny); y++)
                            for (int z = At(lo.z, nz); z <= At(hi.z, nz); z++)
                                (cells[(x * ny + y) * nz + z] ?? (cells[(x * ny + y) * nz + z] = new List<int>())).Add(t);
                }
            }

            int At(float v, int n) { return Math.Max(0, Math.Min(n - 1, (int)(v / size))); }

            /// <summary>Distance to the first triangle, or "reach" if there is none.</summary>
            public float Hit(Vector3 from, Vector3 dir, float reach)
            {
                // Walk through the cubes in half steps. A few are visited twice, which does no harm.
                float best = reach;
                int last = -1;
                for (float d = 0f; d <= reach && d < best + size; d += size * 0.5f)
                {
                    Vector3 p = from + dir * d - low;
                    int x = (int)Mathf.Floor(p.x / size), y = (int)Mathf.Floor(p.y / size), z = (int)Mathf.Floor(p.z / size);
                    if (x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz) continue;
                    int c = (x * ny + y) * nz + z;
                    if (c == last || cells[c] == null) continue;
                    last = c;
                    foreach (int t in cells[c]) best = Mathf.Min(best, Cross(from, dir, m.Verts[m.Tris[t]], m.Verts[m.Tris[t + 1]], m.Verts[m.Tris[t + 2]]));
                }
                return best;
            }

            static float Cross(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, p);
                if (Mathf.Abs(det) < 1e-12f) return float.MaxValue;
                Vector3 s = o - a;
                float u = Vector3.Dot(s, p) / det;
                if (u < 0f || u > 1f) return float.MaxValue;
                Vector3 q = Vector3.Cross(s, e1);
                float v = Vector3.Dot(d, q) / det;
                if (v < 0f || u + v > 1f) return float.MaxValue;
                float t = Vector3.Dot(e2, q) / det;
                return t > 1e-6f ? t : float.MaxValue;
            }
        }
    }
}
