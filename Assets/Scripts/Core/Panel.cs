using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// A sheet you can draw flat shapes on: lines, circles, symbols and numbers. The sheet can be flat, or
    /// lie on the curved dashboard. X goes right and Y goes down. Later shapes cover earlier ones.
    /// Vertex colours are real colours here.
    /// </summary>
    public class Panel
    {
        public readonly MeshData Mesh = new MeshData();
        readonly List<Vector2> path = new List<Vector2>();
        Vector3 origin, axisX, axisY;
        float lift, longest;
        bool curved;

        public void Clear() { Mesh.Clear(); }

        /// <summary>Draw on the dashboard, raised by "height" metres.</summary>
        public Panel OnDashboard(float height) { curved = true; lift = height; longest = 64f; return this; }

        /// <summary>Draw on a flat sheet. x and y are the steps for one unit right and one unit down.</summary>
        public Panel OnSheet(Vector3 middle, Vector3 x, Vector3 y) { curved = false; origin = middle; axisX = x; axisY = y; longest = float.MaxValue; return this; }

        Vector3 Place(Vector2 p) { return curved ? Dashboard.Point(p.x, p.y, lift) : origin + axisX * p.x + axisY * p.y; }
        int Put(Vector2 p, Color c) { return Mesh.Vert(Place(p), Vector3.back, c, Vector3.zero); }

        public static Color Fade(Color c, float a) { return new Color(c.r, c.g, c.b, c.a * a); }
        static Color Blend(Color a, Color b) { return new Color((a.r + b.r) / 2f, (a.g + b.g) / 2f, (a.b + b.b) / 2f, (a.a + b.a) / 2f); }

        public void Tri(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
        {
            // Long edges are cut in half until they follow the curve of the dashboard.
            float ab = Far(a, b), bc = Far(b, c), ac = Far(a, c), most = Mathf.Max(ab, Mathf.Max(bc, ac));
            if (most > longest)
            {
                if (ab >= most) { Vector2 m = Mid(a, b); Color k = Blend(ca, cb); Tri(a, m, c, ca, k, cc); Tri(m, b, c, k, cb, cc); }
                else if (bc >= most) { Vector2 m = Mid(b, c); Color k = Blend(cb, cc); Tri(a, b, m, ca, cb, k); Tri(a, m, c, ca, k, cc); }
                else { Vector2 m = Mid(a, c); Color k = Blend(ca, cc); Tri(a, b, m, ca, cb, k); Tri(m, b, c, k, cb, cc); }
                return;
            }
            Mesh.Face(Put(a, ca), Put(b, cb), Put(c, cc));
        }

        static float Far(Vector2 a, Vector2 b) { float x = a.x - b.x, y = a.y - b.y; return Mathf.Sqrt(x * x + y * y); }
        static Vector2 Mid(Vector2 a, Vector2 b) { return new Vector2((a.x + b.x) / 2f, (a.y + b.y) / 2f); }

        // ------------------------------------------------------------------ paths

        public Panel Begin() { path.Clear(); return this; }
        public Panel To(float x, float y) { path.Add(new Vector2(x, y)); return this; }
        public Panel Along(List<Vector2> points) { path.AddRange(points); return this; }

        /// <summary>Part of a circle. Angles in degrees: 0 is right, 90 is down.</summary>
        public Panel Arc(float x, float y, float r, float from, float to, int steps)
        {
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / steps) * Mathf.Deg2Rad;
                path.Add(new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r));
            }
            return this;
        }

        /// <summary>Fills the path. Every corner must be visible from (cx, cy).</summary>
        public void Fill(float cx, float cy, Color middle, Color edge)
        {
            var m = new Vector2(cx, cy);
            int n = path.Count;
            if (curved && n > 40)
            {
                // A big shape with many corners is filled in rings, which takes far fewer triangles than long thin ones.
                float reach = 0f;
                foreach (Vector2 p in path) reach = Mathf.Max(reach, Far(p, m));
                int rings = Mathf.CeilToInt(reach / longest), first = Mesh.Verts.Count;
                for (int r = 1; r <= rings; r++)
                {
                    float k = (float)r / rings;
                    foreach (Vector2 p in path) Put(new Vector2(cx + (p.x - cx) * k, cy + (p.y - cy) * k), Color.Lerp(middle, edge, k));
                }
                int hub = Put(m, middle);
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Mesh.Face(hub, first + i, first + j);
                    for (int r = 1; r < rings; r++)
                    {
                        int a = first + (r - 1) * n, b = first + r * n;
                        Mesh.Face(a + i, b + i, b + j); Mesh.Face(a + i, b + j, a + j);
                    }
                }
                return;
            }
            for (int i = 0; i < path.Count; i++) Tri(m, path[i], path[(i + 1) % path.Count], middle, edge, edge);
        }

        public void Fill(Color c)
        {
            float x = 0f, y = 0f;
            foreach (Vector2 p in path) { x += p.x / path.Count; y += p.y / path.Count; }
            Fill(x, y, c, c);
        }

        /// <summary>Adds points along long straight stretches, so lines follow the curve of the dashboard.</summary>
        void Densify(bool closed)
        {
            int n = path.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = path[i], b = path[(i + 1) % n];
                path.Add(a);
                if (i == n - 1 && !closed) break;
                int cuts = (int)(Far(a, b) / longest);
                for (int k = 1; k <= cuts; k++) { float t = k / (cuts + 1f); path.Add(new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t)); }
            }
            path.RemoveRange(0, n);
        }

        /// <summary>Draws a line of even width along the path, with clean corners.</summary>
        public void Line(float width, bool closed, Color c)
        {
            if (curved) Densify(closed);
            int n = path.Count, first = Mesh.Verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = path[i > 0 ? i - 1 : closed ? n - 1 : 0], b = path[i], d = path[i < n - 1 ? i + 1 : closed ? 0 : n - 1];
                float ux = b.x - a.x, uy = b.y - a.y, vx = d.x - b.x, vy = d.y - b.y, ul = Mathf.Sqrt(ux * ux + uy * uy), vl = Mathf.Sqrt(vx * vx + vy * vy);
                if (ul < 1e-4f) { ux = vx; uy = vy; ul = vl; }
                if (vl < 1e-4f) { vx = ux; vy = uy; vl = ul; }
                if (ul < 1e-4f) continue;
                ux /= ul; uy /= ul; vx /= vl; vy /= vl;
                float nx = -(uy + vy), ny = ux + vx, l = Mathf.Max(0.35f, Mathf.Sqrt(nx * nx + ny * ny));
                float half = width / 2f * Mathf.Min(2f / l, 2f) / l;
                Put(new Vector2(b.x + nx * half, b.y + ny * half), c);
                Put(new Vector2(b.x - nx * half, b.y - ny * half), c);
            }
            int pairs = (Mesh.Verts.Count - first) / 2;
            for (int i = 0; i < (closed ? pairs : pairs - 1); i++)
            {
                int a = first + i * 2, b = first + (i + 1) % pairs * 2;
                Mesh.Face(a, a + 1, b); Mesh.Face(a + 1, b + 1, b);
            }
        }

        // ------------------------------------------------------------------ shapes

        public void Segment(float x0, float y0, float x1, float y1, float width, Color c) { Begin().To(x0, y0).To(x1, y1).Line(width, false, c); }
        public void Disc(float x, float y, float r, Color c, int sides = 20) { Begin().Arc(x, y, r, 0f, 360f - 360f / sides, sides - 1).Fill(x, y, c, c); }
        public void Ring(float x, float y, float r, float width, Color c, int sides = 24) { Begin().Arc(x, y, r, 0f, 360f - 360f / sides, sides - 1).Line(width, true, c); }

        // ------------------------------------------------------------------ symbols, about 2r across

        public void Triangle(float x, float y, float r, Color fill, Color rim)
        {
            Begin().To(x, y - r).To(x + r * 0.95f, y + r * 0.7f).To(x - r * 0.95f, y + r * 0.7f).Fill(fill);
            Line(r * 0.13f, true, rim);
        }

        public void Star(float x, float y, float r, Color fill, Color rim)
        {
            Begin();
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f, q = i % 2 == 1 ? r * 0.45f : r; To(x + Mathf.Sin(a) * q, y - Mathf.Cos(a) * q); }
            Fill(x, y, fill, fill);
            Line(r * 0.13f, true, rim);
        }

        public void Person(float x, float y, float r, Color fill, Color rim)
        {
            Begin().Arc(x, y - r * 0.62f, r * 0.36f, 0f, 330f, 11).Fill(fill);
            Line(r * 0.1f, true, rim);
            Begin().Arc(x - r * 0.12f, y + r * 0.2f, r * 0.32f, 180f, 270f, 3).Arc(x + r * 0.12f, y + r * 0.2f, r * 0.32f, 270f, 360f, 3)
                .To(x + r * 0.44f, y + r * 0.95f).To(x - r * 0.44f, y + r * 0.95f).Fill(fill);
            Line(r * 0.1f, true, rim);
        }

        public void Ship(float x, float y, float r, Color c)
        {
            Begin().To(x, y - r).To(x + r * 0.8f, y + r * 0.75f).To(x, y + r * 0.35f).To(x - r * 0.8f, y + r * 0.75f).Fill(x, y, c, c);
        }

        /// <summary>A base: a dome with a door.</summary>
        public void Home(float x, float y, float r, Color c)
        {
            Begin().Arc(x, y, r, 180f, 360f, 10).To(x + r, y + r * 0.55f).To(x - r, y + r * 0.55f).Line(r * 0.22f, true, c);
            Begin().To(x - r * 0.22f, y - r * 0.05f).To(x + r * 0.22f, y - r * 0.05f).To(x + r * 0.22f, y + r * 0.55f).To(x - r * 0.22f, y + r * 0.55f).Fill(c);
        }

        /// <summary>A dart pointing along an angle in radians: 0 is right, a quarter turn is up.</summary>
        public void Dart(float x, float y, float r, float angle, Color fill, Color rim, float rimWidth)
        {
            float c = Mathf.Cos(angle), s = -Mathf.Sin(angle);
            Begin();
            Spun(x, y, c, s, r, 0f); Spun(x, y, c, s, -r * 0.6f, r * 0.8f); Spun(x, y, c, s, -r * 0.2f, 0f); Spun(x, y, c, s, -r * 0.6f, -r * 0.8f);
            Fill(x, y, fill, fill);
            Line(rimWidth, true, rim);
        }

        /// <summary>A plain arrow with a shaft, pointing along an angle like Dart.</summary>
        public void Arrow(float x, float y, float r, float angle, Color c)
        {
            float k = Mathf.Cos(angle), s = -Mathf.Sin(angle);
            Begin(); Spun(x, y, k, s, r, 0f); Spun(x, y, k, s, 0f, r * 0.75f); Spun(x, y, k, s, 0f, -r * 0.75f); Fill(c);
            Begin(); Spun(x, y, k, s, 0.05f * r, r * 0.26f); Spun(x, y, k, s, -r, r * 0.26f); Spun(x, y, k, s, -r, -r * 0.26f); Spun(x, y, k, s, 0.05f * r, -r * 0.26f); Fill(c);
        }

        void Spun(float x, float y, float c, float s, float px, float py) { To(x + px * c - py * s, y + px * s + py * c); }

        // ------------------------------------------------------------------ numbers

        /// <summary>Words or numbers in the segment font. (x, y) is the left, middle or right end of the baseline.</summary>
        public void Text(string text, float x, float y, float size, Color c, int align = -1)
        {
            float wide = (text.Length * SegmentFont.Advance - (SegmentFont.Advance - SegmentFont.Width)) * size;
            x -= align < 0 ? 0f : align == 0 ? wide / 2f : wide;
            foreach (char ch in text)
            {
                float[] b = SegmentFont.Bars(ch);
                for (int i = 0; i + 3 < b.Length; i += 4) Bar(x + b[i] * size, y - b[i + 1] * size, x + b[i + 2] * size, y - b[i + 3] * size, SegmentFont.Thick * 1.25f * size, c);
                x += SegmentFont.Advance * size;
            }
        }

        void Bar(float x0, float y0, float x1, float y1, float w, Color c)
        {
            float dx = x1 - x0, dy = y1 - y0, l = Mathf.Max(1e-4f, Mathf.Sqrt(dx * dx + dy * dy)), k = w / 2f / l;
            dx *= k; dy *= k;
            int a = Put(new Vector2(x0 - dx - dy, y0 - dy + dx), c);
            Put(new Vector2(x0 - dx + dy, y0 - dy - dx), c); Put(new Vector2(x1 + dx + dy, y1 + dy - dx), c); Put(new Vector2(x1 + dx - dy, y1 + dy + dx), c);
            Mesh.Face(a, a + 1, a + 2); Mesh.Face(a, a + 2, a + 3);
        }
    }
}
