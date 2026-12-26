using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// Builds flat-shaded shapes in code. Each triangle carries barycentric coordinates, which the Neon
    /// shader turns into glowing edges. Raising a coordinate hides the edge opposite that corner.
    /// </summary>
    public class MeshData
    {
        public readonly List<Vector3> Verts = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<Vector3> Bary = new List<Vector3>();
        public readonly List<int> Tris = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, bool hideA = false, bool hideB = false, bool hideC = false)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            var hide = new Vector3(hideA ? 1f : 0f, hideB ? 1f : 0f, hideC ? 1f : 0f);
            Add(a, n, col, new Vector3(1, 0, 0) + hide);
            Add(b, n, col, new Vector3(0, 1, 0) + hide);
            Add(c, n, col, new Vector3(0, 0, 1) + hide);
        }

        /// <summary>A triangle that faces away from "inside", whatever order its corners come in.</summary>
        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Color col, bool hideA = false, bool hideB = false, bool hideC = false)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a - inside) >= 0f) Tri(a, b, c, col, hideA, hideB, hideC);
            else Tri(a, c, b, col, hideA, hideC, hideB);
        }

        public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, Color col)
        {
            TriOut(a, b, c, inside, col, false, true);
            TriOut(a, c, d, inside, col, false, false, true);
        }

        /// <summary>A box from its centre and three half-axes.</summary>
        public void Box(Vector3 c, Vector3 x, Vector3 y, Vector3 z, Color col)
        {
            QuadOut(c + x - y - z, c + x + y - z, c + x + y + z, c + x - y + z, c, col);
            QuadOut(c - x - y - z, c - x + y - z, c - x + y + z, c - x - y + z, c, col);
            QuadOut(c + y - x - z, c + y + x - z, c + y + x + z, c + y - x + z, c, col);
            QuadOut(c - y - x - z, c - y + x - z, c - y + x + z, c - y - x + z, c, col);
            QuadOut(c + z - x - y, c + z + x - y, c + z + x + y, c + z - x + y, c, col);
            QuadOut(c - z - x - y, c - z + x - y, c - z + x + y, c - z - x + y, c, col);
        }

        public void Box(Vector3 c, float w, float h, float d, Color col)
        {
            Box(c, Vector3.right * (w / 2f), Vector3.up * (h / 2f), Vector3.forward * (d / 2f), col);
        }

        /// <summary>A square bar between two points.</summary>
        public void Strut(Vector3 a, Vector3 b, float width, Color col)
        {
            Vector3 dir = (b - a).normalized, u = Geo.AnyTangent(dir), v = Vector3.Cross(dir, u);
            Box((a + b) * 0.5f, u * (width / 2f), v * (width / 2f), (b - a) * 0.5f, col);
        }

        /// <summary>Spins a profile of (radius, height) points around the Y axis.</summary>
        public void Lathe(Vector3 origin, int sides, Color col, params Vector2[] profile)
        {
            for (int p = 0; p < profile.Length - 1; p++)
            {
                Vector2 lo = profile[p], hi = profile[p + 1];
                Vector3 inside = origin + Vector3.up * ((lo.y + hi.y) * 0.5f);
                if (Mathf.Abs(lo.y - hi.y) < 1e-4f)
                {
                    // A flat ring or cap: the bottom one faces down, all others face up.
                    inside += Vector3.up * (p == 0 && profile.Length > 2 && profile[profile.Length - 1].y > lo.y ? 1f : -1f);
                }
                for (int s = 0; s < sides; s++)
                {
                    Vector3 r0 = Spoke(s, sides), r1 = Spoke(s + 1, sides);
                    Vector3 a = origin + r0 * lo.x + Vector3.up * lo.y, b = origin + r1 * lo.x + Vector3.up * lo.y;
                    Vector3 c = origin + r1 * hi.x + Vector3.up * hi.y, d = origin + r0 * hi.x + Vector3.up * hi.y;
                    if (lo.x < 1e-4f) TriOut(a, c, d, inside, col);
                    else if (hi.x < 1e-4f) TriOut(a, b, c, inside, col);
                    else QuadOut(a, b, c, d, inside, col);
                }
            }
        }

        static Vector3 Spoke(int i, int sides)
        {
            float a = Mathf.PI * 2f * i / sides;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>A pyramid standing on a direction, used for crystals and spikes.</summary>
        public void Spike(Vector3 foot, Vector3 tip, float radius, int sides, Color col)
        {
            Vector3 dir = (tip - foot).normalized, u = Geo.AnyTangent(dir), v = Vector3.Cross(dir, u);
            Vector3 inside = Vector3.Lerp(foot, tip, 0.2f);
            for (int s = 0; s < sides; s++)
            {
                float a0 = Mathf.PI * 2f * s / sides, a1 = Mathf.PI * 2f * (s + 1) / sides;
                TriOut(foot + (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * radius, foot + (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * radius, tip, inside, col);
            }
        }

        /// <summary>The 20 triangles of an icosahedron as unit vectors.</summary>
        public static List<Vector3[]> Icosahedron()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            var faces = new List<Vector3[]>();
            for (int i = 0; i < f.Length; i += 3)
                faces.Add(new[] { v[f[i]].normalized, v[f[i + 1]].normalized, v[f[i + 2]].normalized });
            return faces;
        }

        /// <summary>Splits a triangle on the unit sphere and hands every small piece to "leaf".</summary>
        public static void Subdivide(Vector3 a, Vector3 b, Vector3 c, int depth, Action<Vector3, Vector3, Vector3> leaf)
        {
            if (depth == 0) { leaf(a, b, c); return; }
            Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
            Subdivide(a, ab, ca, depth - 1, leaf);
            Subdivide(ab, b, bc, depth - 1, leaf);
            Subdivide(ca, bc, c, depth - 1, leaf);
            Subdivide(ab, bc, ca, depth - 1, leaf);
        }

        void Add(Vector3 p, Vector3 n, Color c, Vector3 b)
        {
            Tris.Add(Verts.Count);
            Verts.Add(p); Normals.Add(n); Colors.Add(c); Bary.Add(b);
        }
    }
}
