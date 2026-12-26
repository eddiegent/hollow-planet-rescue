using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// Every object in the game, built in code. Colours here are only light and dark shades: the material
    /// supplies the actual colour, so palettes can change while playing. Each kind has its own silhouette.
    /// </summary>
    public static class Models
    {
        static Color Shade(float v) { return new Color(v, v, v, 1f); }
        static Vector2 P(float r, float y) { return new Vector2(r, y); }

        /// <summary>Triangular body on three legs.</summary>
        public static MeshData Lander()
        {
            var m = new MeshData();
            m.Lathe(Vector3.zero, 3, Shade(1f), P(0f, -0.4f), P(3.4f, 0f), P(0f, 3.6f));
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / 3f;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                m.Strut(d * 1.2f, d * 2.6f + Vector3.down * 1.6f, 0.4f, Shade(0.75f));
                m.Strut(d * 2.6f + Vector3.down * 1.6f, d * 1.5f + Vector3.down * 3.4f, 0.35f, Shade(0.75f));
            }
            return m;
        }

        /// <summary>A star with spikes in every direction.</summary>
        public static MeshData Mutant()
        {
            var m = new MeshData();
            foreach (Vector3[] f in MeshData.Icosahedron())
            {
                Vector3 c = (f[0] + f[1] + f[2]).normalized;
                Vector3 tip = c * 4.2f;
                float r = 1.7f;
                m.TriOut(f[0] * r, f[1] * r, tip, Vector3.zero, Shade(1f));
                m.TriOut(f[1] * r, f[2] * r, tip, Vector3.zero, Shade(0.85f));
                m.TriOut(f[2] * r, f[0] * r, tip, Vector3.zero, Shade(0.7f));
            }
            return m;
        }

        /// <summary>A little figure with its arms up. Feet at the origin, larger than life so you can spot it.</summary>
        public static MeshData Human()
        {
            var m = new MeshData();
            Color c = Shade(1f);
            m.Box(new Vector3(0, 1.9f, 0), 1.1f, 1.4f, 0.6f, c);
            m.Lathe(new Vector3(0, 3.2f, 0), 6, c, P(0f, -0.5f), P(0.55f, 0f), P(0f, 0.55f));
            m.Strut(new Vector3(0.3f, 1.2f, 0), new Vector3(0.45f, 0f, 0), 0.38f, Shade(0.8f));
            m.Strut(new Vector3(-0.3f, 1.2f, 0), new Vector3(-0.45f, 0f, 0), 0.38f, Shade(0.8f));
            m.Strut(new Vector3(0.55f, 2.4f, 0), new Vector3(1.3f, 3.7f, 0), 0.3f, c);
            m.Strut(new Vector3(-0.55f, 2.4f, 0), new Vector3(-1.3f, 3.7f, 0), 0.3f, c);
            return m;
        }

        /// <summary>The grappling hand, pointing along +Z.</summary>
        public static MeshData Hand(bool open)
        {
            var m = new MeshData();
            Color c = Shade(1f), d = Shade(0.8f);
            m.Box(new Vector3(0, 0, 0.2f), 1.5f, 0.5f, 1.3f, c);
            m.Lathe(new Vector3(0, 0, -0.9f), 6, d, P(0f, -0.4f), P(0.45f, 0f), P(0f, 0.6f));
            for (int i = 0; i < 4; i++)
            {
                float x = -0.6f + 0.4f * i;
                float spread = open ? x * 0.5f : 0f;
                var knuckle = new Vector3(x, 0, 0.85f);
                var mid = new Vector3(x + spread, open ? 0.15f : -0.1f, 1.7f);
                var tip = open ? new Vector3(x + spread * 1.8f, -0.1f, 2.4f) : new Vector3(x, -0.85f, 1.4f);
                m.Strut(knuckle, mid, 0.28f, c);
                m.Strut(mid, tip, 0.24f, d);
            }
            m.Strut(new Vector3(0.7f, 0, 0), open ? new Vector3(1.7f, 0, 0.8f) : new Vector3(1f, -0.6f, 0.8f), 0.3f, d);
            return m;
        }

        public static MeshData Laser()
        {
            var m = new MeshData();
            m.Spike(Vector3.zero, Vector3.forward * 4f, 0.22f, 4, Shade(1f));
            m.Spike(Vector3.zero, Vector3.back * 4f, 0.22f, 4, Shade(1f));
            return m;
        }

        /// <summary>A six-pointed jack: nothing the player fires looks like it.</summary>
        public static MeshData EnemyShot()
        {
            var m = new MeshData();
            foreach (Vector3 d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                m.Spike(d * 0.25f, d * 1.7f, 0.45f, 4, Shade(1f));
            return m;
        }

        /// <summary>The planet's surface in 20 pieces, so the ones behind you are not drawn.</summary>
        public static List<MeshData> Planet(PlanetShape shape, int detail)
        {
            var parts = new List<MeshData>();
            foreach (Vector3[] f in MeshData.Icosahedron())
            {
                var m = new MeshData();
                MeshData.Subdivide(f[0], f[1], f[2], detail, (a, b, c) =>
                {
                    Vector3 pa = shape.Ground(a), pb = shape.Ground(b), pc = shape.Ground(c);
                    float h = ((pa + pb + pc) / 3f).magnitude - PlanetShape.Radius;
                    m.TriOut(pa, pb, pc, Vector3.zero, Shade(Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((h + 26f) / 52f))));
                });
                parts.Add(m);
            }
            return parts;
        }

        /// <summary>Crystal clusters that give a sense of speed close to the ground.</summary>
        public static MeshData Crystals(PlanetShape shape, int seed)
        {
            var rng = new System.Random(seed);
            var m = new MeshData();
            for (int i = 0; i < 110; i++)
            {
                Vector3 d = Geo.RandomDir(rng);
                if (shape.NearMouth(d, 5f)) continue;
                for (int j = 0; j < 3; j++)
                {
                    Vector3 up = (d + Geo.RandomDir(rng) * 0.012f).normalized;
                    Vector3 foot = shape.Ground(up) - up * 1.5f;
                    float h = Geo.Range(rng, 4f, 11f);
                    m.Spike(foot, foot + (up + Geo.RandomDir(rng) * 0.25f).normalized * h, h * 0.16f, 4, Shade(Geo.Range(rng, 0.7f, 1f)));
                }
            }
            return m;
        }

        /// <summary>Sealed gate at the bottom of a cave mouth. Sits at the origin facing +Y.</summary>
        public static MeshData Gate(float radius)
        {
            var m = new MeshData();
            m.Lathe(Vector3.zero, 12, Shade(0.6f), P(radius, -3f), P(radius, 2.5f), P(radius * 0.86f, 2.5f), P(0f, 3.2f));
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * 2f * i / 6f;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                m.Strut(d * radius * 0.15f + Vector3.up * 3.3f, d * radius * 0.82f + Vector3.up * 2.8f, 1.1f, Shade(1f));
            }
            return m;
        }

        // Cockpit layout, in metres from the pilot's eyes.
        public static readonly Vector3 RadarCenter = new Vector3(0f, -0.3f, 0.72f);
        public static readonly Vector3 BombButton = new Vector3(0.33f, -0.36f, 0.55f);
        public const float RadarRadius = 0.12f;

        public static MeshData Cockpit()
        {
            var m = new MeshData();
            Color dark = Shade(0.55f), light = Shade(1f);
            // Dashboard: a sloped slab that wraps around the pilot.
            m.Box(new Vector3(0, -0.52f, 0.78f), new Vector3(0.62f, 0, 0), new Vector3(0, 0.035f, 0.02f), new Vector3(0, -0.05f, 0.2f), dark);
            m.Box(new Vector3(0.62f, -0.55f, 0.2f), 0.2f, 0.07f, 0.95f, dark);
            m.Box(new Vector3(-0.62f, -0.55f, 0.2f), 0.2f, 0.07f, 0.95f, dark);
            m.Box(new Vector3(0, -1.1f, 0.2f), 1.4f, 0.05f, 1.6f, dark);
            // Radar plinth and bomb pedestal.
            m.Lathe(new Vector3(0, -0.5f, 0.72f), 12, light, P(0.11f, 0f), P(0.075f, 0.06f), P(0f, 0.06f));
            m.Lathe(BombButton + Vector3.down * 0.13f, 8, light, P(0.075f, -0.03f), P(0.07f, 0.1f), P(0f, 0.1f));
            // Canopy: thin bars that stay still in your view while the world moves.
            float[] side = { -1f, 1f };
            foreach (float s in side)
            {
                m.Strut(new Vector3(0.66f * s, -0.5f, 0.95f), new Vector3(0.42f * s, 0.62f, 0.55f), 0.028f, light);
                m.Strut(new Vector3(0.42f * s, 0.62f, 0.55f), new Vector3(0.42f * s, 0.66f, -0.5f), 0.028f, light);
                m.Strut(new Vector3(0.72f * s, -0.5f, 0.5f), new Vector3(0.72f * s, -0.5f, -0.4f), 0.03f, light);
                m.Strut(new Vector3(0.66f * s, -0.5f, 0.95f), new Vector3(0.72f * s, -0.5f, 0.5f), 0.028f, light);
            }
            m.Strut(new Vector3(-0.42f, 0.62f, 0.55f), new Vector3(0.42f, 0.62f, 0.55f), 0.028f, light);
            m.Strut(new Vector3(-0.66f, -0.5f, 0.95f), new Vector3(0.66f, -0.5f, 0.95f), 0.028f, light);
            return m;
        }

        public static MeshData BombCap()
        {
            var m = new MeshData();
            m.Lathe(Vector3.zero, 10, Shade(1f), P(0.055f, -0.035f), P(0.055f, 0.01f), P(0.035f, 0.025f), P(0f, 0.027f));
            return m;
        }

        /// <summary>Plain unit sphere for the radar globe and the bomb's shockwave.</summary>
        public static MeshData Ball(int detail)
        {
            var m = new MeshData();
            foreach (Vector3[] f in MeshData.Icosahedron())
                MeshData.Subdivide(f[0], f[1], f[2], detail, (a, b, c) => m.TriOut(a, b, c, Vector3.zero, Shade(1f)));
            return m;
        }

        // Radar symbols: circle-like, triangle, star, diamond. About one unit across.
        public static MeshData RadarHuman() { var m = new MeshData(); m.Lathe(Vector3.zero, 8, Shade(1f), P(0f, -0.4f), P(0.4f, 0f), P(0f, 0.4f)); return m; }
        public static MeshData RadarLander() { var m = new MeshData(); m.Lathe(Vector3.zero, 3, Shade(1f), P(0f, -0.35f), P(0.75f, -0.35f), P(0f, 0.8f)); return m; }

        public static MeshData RadarMutant()
        {
            var m = new MeshData();
            foreach (Vector3 d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                m.Spike(Vector3.zero, d * 1.05f, 0.26f, 4, Shade(1f));
            return m;
        }

        public static MeshData RadarGate() { var m = new MeshData(); m.Box(Vector3.zero, 0.9f, 0.25f, 0.9f, Shade(1f)); return m; }

        public static MeshData RadarShip()
        {
            var m = new MeshData();
            m.Spike(Vector3.back * 0.5f, Vector3.forward * 1.1f, 0.45f, 3, Shade(1f));
            return m;
        }

        public static MeshData Stars(int seed)
        {
            var rng = new System.Random(seed);
            var m = new MeshData();
            for (int i = 0; i < 700; i++)
            {
                Vector3 d = Geo.RandomDir(rng), u = Geo.AnyTangent(d), v = Vector3.Cross(d, u);
                float s = Geo.Range(rng, 0.7f, 2.2f);
                m.Tri(d * 1200f + u * s, d * 1200f - u * s + v * s, d * 1200f - u * s - v * s, Shade(Geo.Range(rng, 0.35f, 1f)), true, true, true);
            }
            return m;
        }

        /// <summary>A flat ring in the XY plane, made of separate dashes if gaps is true.</summary>
        public static MeshData Ring(float inner, float outer, int sides, bool gaps)
        {
            var m = new MeshData();
            for (int i = 0; i < sides; i++)
            {
                if (gaps && i % 2 == 1) continue;
                float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * 2f * (i + 1) / sides;
                Vector3 p = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0), q = new Vector3(Mathf.Sin(b), Mathf.Cos(b), 0);
                m.Tri(p * inner, p * outer, q * outer, Shade(1f), true, true, true);
                m.Tri(p * inner, q * outer, q * inner, Shade(1f), true, true, true);
            }
            return m;
        }
    }
}
