using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// A mesh being built in code. For solid objects the vertex colour is a recipe, not a colour:
    /// red = brightness, green = how much accent colour, blue = how much it glows, alpha = 1 for painted
    /// parts and 0 for bare dark metal. The Solid shader mixes the palette's colours from that.
    /// Outline is the direction the bright rim is pushed out in, or zero for parts without one.
    /// </summary>
    public class MeshData
    {
        public readonly List<Vector3> Verts = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<Vector3> Outline = new List<Vector3>();
        public readonly List<int> Tris = new List<int>();
        /// <summary>How open each corner is to the sky: 1 in the open, less in gaps. See Occlusion. Null until it is worked out.</summary>
        public float[] Open;

        public void Clear() { Open = null; Verts.Clear(); Normals.Clear(); Colors.Clear(); Outline.Clear(); Tris.Clear(); }

        public int Vert(Vector3 p, Vector3 n, Color c, Vector3 outline)
        {
            Verts.Add(p); Normals.Add(n); Colors.Add(c); Outline.Add(outline);
            return Verts.Count - 1;
        }

        public void Face(int a, int b, int c) { Tris.Add(a); Tris.Add(b); Tris.Add(c); }

        /// <summary>A face turned so that it can be seen from the side "outward" points to.</summary>
        public void FaceOut(int a, int b, int c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(Verts[b] - Verts[a], Verts[c] - Verts[a]);
            if (n.sqrMagnitude < 1e-18f) return;
            if (Vector3.Dot(n, outward) >= 0f) Face(a, b, c); else Face(a, c, b);
        }

        /// <summary>A separate flat triangle.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = Vert(a, n, col, Vector3.zero);
            Vert(b, n, col, Vector3.zero); Vert(c, n, col, Vector3.zero);
            Face(i, i + 1, i + 2);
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
    }
}
