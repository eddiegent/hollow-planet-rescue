using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>A position and three square axes, for building a part in its own space.</summary>
    public struct Frame
    {
        public Vector3 O, X, Y, Z;

        public static Frame World { get { return new Frame { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }; } }

        /// <summary>A frame whose Y axis runs along a direction.</summary>
        public static Frame Along(Vector3 origin, Vector3 dir)
        {
            dir = dir.normalized;
            Vector3 x = Geo.AnyTangent(dir);
            return new Frame { O = origin, X = x, Y = dir, Z = Vector3.Cross(x, dir) };
        }

        public Vector3 Dir(Vector3 v) { return X * v.x + Y * v.y + Z * v.z; }
        public Vector3 Point(Vector3 v) { return O + Dir(v); }
        public Frame Inside(Frame parent)
        {
            return new Frame { O = parent.Point(O), X = parent.Dir(X), Y = parent.Dir(Y), Z = parent.Dir(Z) };
        }

        public static Frame Turned(Vector3 axis, float degrees)
        {
            return new Frame { X = Geo.Rotate(Vector3.right, axis, degrees), Y = Geo.Rotate(Vector3.up, axis, degrees), Z = Geo.Rotate(Vector3.forward, axis, degrees) };
        }
    }

    /// <summary>Builds smooth, outlined parts: turned shapes, limbs, boxes, plates and pipes.</summary>
    public class Solid
    {
        // Recipes for the Solid shader. See MeshData.
        public static readonly Color Main = new Color(1f, 0f, 0f, 1f), Accent = new Color(1f, 1f, 0f, 1f), Metal = new Color(0.35f, 0f, 0f, 0f);
        public static readonly Color Black = new Color(0.06f, 0f, 0f, 0f), Steel = new Color(1f, 0f, 0f, 0f), Light = new Color(1f, 0f, 1f, 0f);

        public readonly MeshData Mesh = new MeshData();
        public Frame At = Frame.World;
        /// <summary>Turn off for small details that sit on a bigger part.</summary>
        public bool Rim = true;

        int Put(Vector3 p, Vector3 n, Vector3 rim, Color c)
        {
            return Mesh.Vert(At.Point(p), At.Dir(n).normalized, c, Rim ? At.Dir(rim).normalized : Vector3.zero);
        }

        /// <summary>
        /// Spins (radius, height) points around the Y axis of a frame. List them from the bottom up.
        /// Corners sharper than about 40 degrees stay sharp. sx and sz squash the shape.
        /// </summary>
        public void Turn(Frame f, int sides, Color c, bool flat, float sx, float sz, params Vector2[] pts)
        {
            Frame keep = At;
            At = f.Inside(keep);
            int n = pts.Length;
            var seg = new Vector2[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                float dr = pts[i + 1].x - pts[i].x, dy = pts[i + 1].y - pts[i].y, l = Mathf.Max(1e-6f, Mathf.Sqrt(dr * dr + dy * dy));
                seg[i] = new Vector2(dy / l, -dr / l);
            }
            for (int i = 0; i < n - 1; i++)
            {
                if (seg[i].magnitude < 0.5f) continue; // two points in the same place
                Vector2 lo = Joint(seg, i - 1, i, i), hi = Joint(seg, i, i + 1, i);
                Vector2 rimLo = i > 0 ? seg[i - 1] + seg[i] : seg[i], rimHi = i < n - 2 ? seg[i + 1] + seg[i] : seg[i];
                if (pts[i].x < 1e-5f) rimLo = new Vector2(0f, seg[i].y < 0f ? -1f : 1f);
                if (pts[i + 1].x < 1e-5f) rimHi = new Vector2(0f, seg[i].y < 0f ? -1f : 1f);
                int first = Mesh.Verts.Count;
                for (int s = 0; s <= (flat ? sides * 2 - 1 : sides); s++)
                {
                    // Flat shapes get their own two columns per side, sharing one normal.
                    int col = flat ? s / 2 + s % 2 : s;
                    float a = Mathf.PI * 2f * col / sides, face = flat ? Mathf.PI * 2f * (s / 2 + 0.5f) / sides : a;
                    var ring = new Vector3(Mathf.Sin(a) * sx, 0f, Mathf.Cos(a) * sz);
                    var side = new Vector3(Mathf.Sin(face) / sx, 0f, Mathf.Cos(face) / sz);
                    var rim = new Vector3(Mathf.Sin(a) / sx, 0f, Mathf.Cos(a) / sz);
                    Put(ring * pts[i].x + Vector3.up * pts[i].y, side * lo.x + Vector3.up * lo.y, rim * rimLo.x + Vector3.up * rimLo.y, c);
                    Put(ring * pts[i + 1].x + Vector3.up * pts[i + 1].y, side * hi.x + Vector3.up * hi.y, rim * rimHi.x + Vector3.up * rimHi.y, c);
                }
                for (int s = 0; s < sides; s++)
                {
                    int k = first + s * (flat ? 4 : 2);
                    Vector3 o = Mesh.Normals[k] + Mesh.Normals[k + 1] + Mesh.Normals[k + 2] + Mesh.Normals[k + 3];
                    Mesh.FaceOut(k, k + 1, k + 2, o);
                    Mesh.FaceOut(k + 1, k + 3, k + 2, o);
                }
            }
            At = keep;
        }

        static Vector2 Joint(Vector2[] seg, int a, int b, int mine)
        {
            if (a < 0 || b >= seg.Length) return seg[mine];
            float dot = seg[a].x * seg[b].x + seg[a].y * seg[b].y;
            return dot > 0.76f ? seg[a] + seg[b] : seg[mine];
        }

        static Frame Move(Vector3 at) { Frame f = Frame.World; f.O = at; return f; }

        public void Ball(Vector3 at, float r, Color c, float sx = 1f, float sy = 1f, float sz = 1f, int sides = 14)
        {
            int rows = Mathf.Max(4, sides / 2);
            var p = new Vector2[rows + 1];
            for (int i = 0; i <= rows; i++)
            {
                float a = Mathf.PI * i / rows;
                p[i] = new Vector2(i == 0 || i == rows ? 0f : r * Mathf.Sin(a), -r * sy * Mathf.Cos(a));
            }
            Turn(Move(at), sides, c, false, sx, sz, p);
        }

        /// <summary>A rod or cone between two points, closed at both ends.</summary>
        public void Rod(Vector3 a, Vector3 b, float ra, float rb, Color c, int sides = 10, bool flat = false)
        {
            float l = (b - a).magnitude;
            Turn(Frame.Along(a, b - a), sides, c, flat, 1f, 1f, new Vector2(0f, 0f), new Vector2(ra, 0f), new Vector2(rb, l), new Vector2(0f, l));
        }

        public void Capsule(Vector3 a, Vector3 b, float r, Color c, int sides = 12)
        {
            float l = (b - a).magnitude;
            var p = new List<Vector2>();
            for (int i = 0; i <= 4; i++) { float t = Mathf.PI * 0.5f * i / 4f; p.Add(new Vector2(i == 0 ? 0f : r * Mathf.Sin(t), -r * Mathf.Cos(t))); }
            for (int i = 4; i >= 0; i--) { float t = Mathf.PI * 0.5f * i / 4f; p.Add(new Vector2(i == 0 ? 0f : r * Mathf.Sin(t), l + r * Mathf.Cos(t))); }
            Turn(Frame.Along(a, b - a), sides, c, false, 1f, 1f, p.ToArray());
        }

        public void Box(Vector3 at, float w, float h, float d, Color c) { Box(at, Vector3.right * (w / 2f), Vector3.up * (h / 2f), Vector3.forward * (d / 2f), c); }

        /// <summary>A box from its centre and three half-axes.</summary>
        public void Box(Vector3 at, Vector3 x, Vector3 y, Vector3 z, Color c)
        {
            Side(at, x, y, z, c); Side(at, -x, y, z, c); Side(at, y, x, z, c); Side(at, -y, x, z, c); Side(at, z, x, y, c); Side(at, -z, x, y, c);
        }

        void Side(Vector3 at, Vector3 n, Vector3 u, Vector3 v, Color c)
        {
            int k = Mesh.Verts.Count;
            Vector3 un = u.normalized, vn = v.normalized, nn = n.normalized;
            Put(at + n - u - v, n, nn - un - vn, c); Put(at + n + u - v, n, nn + un - vn, c);
            Put(at + n + u + v, n, nn + un + vn, c); Put(at + n - u + v, n, nn - un + vn, c);
            Vector3 o = At.Dir(n);
            Mesh.FaceOut(k, k + 1, k + 2, o); Mesh.FaceOut(k, k + 2, k + 3, o);
        }

        /// <summary>A square bar between two points, wide across "flat" and thin the other way.</summary>
        public void Bar(Vector3 a, Vector3 b, float w, float d, Color c)
        {
            Vector3 y = (b - a).normalized, x = Mathf.Abs(y.x) < 0.9f ? Vector3.Cross(y, Vector3.Cross(Vector3.right, y)).normalized : Vector3.forward;
            Vector3 z = Vector3.Cross(x, y);
            Box((a + b) * 0.5f, x * (w / 2f), (b - a) * 0.5f, z * (d / 2f), c);
        }

        /// <summary>A flat plate in the XZ plane, cut to a shape that can be seen whole from its first corner.</summary>
        public void Plate(float thick, Color c, params Vector2[] shape)
        {
            Vector3 mid = Vector3.zero;
            foreach (Vector2 p in shape) mid += new Vector3(p.x, 0f, p.y) / shape.Length;
            Vector3 up = Vector3.up * (thick / 2f);
            for (int s = -1; s <= 1; s += 2)
            {
                int k = Mesh.Verts.Count;
                foreach (Vector2 p in shape)
                {
                    var v = new Vector3(p.x, 0f, p.y);
                    Put(v + up * s, up * s, (v - mid).normalized + Vector3.up * s, c);
                }
                for (int i = 1; i < shape.Length - 1; i++) Mesh.FaceOut(k, k + i, k + i + 1, At.Dir(up * s));
            }
            float area = 0f;
            for (int i = 0; i < shape.Length; i++) { Vector2 a = shape[i], b = shape[(i + 1) % shape.Length]; area += a.x * b.y - b.x * a.y; }
            for (int i = 0; i < shape.Length; i++)
            {
                Vector2 a = shape[i], b = shape[(i + 1) % shape.Length];
                Vector3 va = new Vector3(a.x, 0f, a.y), vb = new Vector3(b.x, 0f, b.y), n = new Vector3(b.y - a.y, 0f, a.x - b.x).normalized * (area > 0f ? 1f : -1f);
                int k = Mesh.Verts.Count;
                Put(va - up, n, (va - mid).normalized + Vector3.down, c); Put(vb - up, n, (vb - mid).normalized + Vector3.down, c);
                Put(vb + up, n, (vb - mid).normalized + Vector3.up, c); Put(va + up, n, (va - mid).normalized + Vector3.up, c);
                Mesh.FaceOut(k, k + 1, k + 2, At.Dir(n)); Mesh.FaceOut(k, k + 2, k + 3, At.Dir(n));
            }
        }

        /// <summary>A round pipe through a row of points.</summary>
        public void Pipe(IList<Vector3> path, float r, int sides, bool closed, Color c)
        {
            int n = path.Count, first = Mesh.Verts.Count;
            Vector3 u = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 prev = path[closed ? (i + n - 1) % n : Mathf.Max(0, i - 1)], next = path[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)];
                Vector3 d = (next - prev).normalized;
                u = i == 0 ? Geo.AnyTangent(d) : Geo.Tangent(u, d);
                Vector3 v = Vector3.Cross(d, u);
                for (int s = 0; s < sides; s++)
                {
                    float a = Mathf.PI * 2f * s / sides;
                    Vector3 o = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Put(path[i] + o * r, o, o, c);
                }
            }
            for (int i = 0; i < (closed ? n : n - 1); i++)
            {
                // A closed pipe may come back twisted, so match each end to its nearest corner.
                int j = (i + 1) % n, shift = 0;
                if (closed && j == 0)
                {
                    float best = float.MaxValue;
                    for (int s = 0; s < sides; s++)
                    {
                        float d = (Mesh.Verts[first + s] - Mesh.Verts[first + i * sides]).sqrMagnitude;
                        if (d < best) { best = d; shift = s; }
                    }
                }
                for (int s = 0; s < sides; s++)
                {
                    int a = first + i * sides + s, b = first + i * sides + (s + 1) % sides;
                    int e = first + j * sides + (s + shift) % sides, f = first + j * sides + (s + 1 + shift) % sides;
                    Vector3 o = Mesh.Normals[a] + Mesh.Normals[b];
                    Mesh.FaceOut(a, b, e, o); Mesh.FaceOut(b, f, e, o);
                }
            }
        }

        /// <summary>A smooth sheet through a grid of points, seen from "viewer".</summary>
        public void Sheet(Vector3[,] p, Vector3 viewer, Color c)
        {
            int w = p.GetLength(0), h = p.GetLength(1), first = Mesh.Verts.Count;
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                {
                    Vector3 n = Vector3.Cross(p[Mathf.Min(w - 1, i + 1), j] - p[Mathf.Max(0, i - 1), j], p[i, Mathf.Min(h - 1, j + 1)] - p[i, Mathf.Max(0, j - 1)]).normalized;
                    if (Vector3.Dot(n, viewer - p[i, j]) < 0f) n = -n;
                    Mesh.Vert(At.Point(p[i, j]), At.Dir(n), c, Vector3.zero);
                }
            for (int i = 0; i < w - 1; i++)
                for (int j = 0; j < h - 1; j++)
                {
                    int a = first + i * h + j;
                    Vector3 o = Mesh.Normals[a] + Mesh.Normals[a + h + 1];
                    Mesh.FaceOut(a, a + 1, a + h, o); Mesh.FaceOut(a + 1, a + h + 1, a + h, o);
                }
        }
    }

    /// <summary>Smooth curves through points.</summary>
    public static class Curve
    {
        public static Vector3 Through(Vector3[] p, float t)
        {
            float x = Mathf.Clamp01(t) * (p.Length - 1);
            int i = Mathf.Min(p.Length - 2, Mathf.FloorToInt(x));
            float u = x - i;
            Vector3 a = i > 0 ? p[i - 1] : p[0] * 2f - p[1], b = p[i], c = p[i + 1], d = i + 2 < p.Length ? p[i + 2] : p[i + 1] * 2f - p[i];
            return (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * (u * u) + (b * 3f - a - c * 3f + d) * (u * u * u)) * 0.5f;
        }

        public static Vector3[] Sample(Vector3[] p, int count, float from = 0f, float to = 1f)
        {
            var r = new Vector3[count];
            for (int i = 0; i < count; i++) r[i] = Through(p, Mathf.Lerp(from, to, i / (count - 1f)));
            return r;
        }
    }
}
