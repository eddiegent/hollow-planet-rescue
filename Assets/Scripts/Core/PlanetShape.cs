using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>A pit in the surface. Sealed in this version; the cave system will open behind it.</summary>
    public struct CaveMouth
    {
        public Vector3 Dir;
        public float FloorRadius, RimRadius, Depth;
    }

    /// <summary>The planet's surface as a pure function: direction in, distance from the centre out.</summary>
    public class PlanetShape
    {
        public const float Radius = 300f;
        public const float Ceiling = Radius + 150f;
        const float Hills = 24f;

        public readonly CaveMouth[] Mouths;
        readonly int[] perm = new int[512];

        public PlanetShape(int seed)
        {
            var rng = new System.Random(seed);
            var p = new int[256];
            for (int i = 0; i < 256; i++) p[i] = i;
            for (int i = 255; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int t = p[i]; p[i] = p[j]; p[j] = t;
            }
            for (int i = 0; i < 512; i++) perm[i] = p[i & 255];

            Mouths = new[]
            {
                new CaveMouth { Dir = new Vector3(0.45f, 0.35f, 1f).normalized, FloorRadius = 30f, RimRadius = 62f, Depth = 40f },
                new CaveMouth { Dir = new Vector3(-0.7f, -0.3f, -0.8f).normalized, FloorRadius = 30f, RimRadius = 62f, Depth = 40f }
            };
        }

        /// <summary>Distance from the planet's centre to the ground in this (unit) direction.</summary>
        public float Height(Vector3 dir)
        {
            float n = Noise(dir * 4f) + 0.5f * Noise(dir * 8.3f) + 0.2f * Noise(dir * 15f);
            float h = Radius + n * Hills;
            for (int i = 0; i < Mouths.Length; i++)
            {
                CaveMouth m = Mouths[i];
                float d = Geo.AngleDeg(dir, m.Dir) * Mathf.Deg2Rad * Radius;
                if (d < m.RimRadius) h = Mathf.Lerp(Radius - m.Depth, h, Geo.Smooth(m.FloorRadius, m.RimRadius, d));
            }
            return h;
        }

        public Vector3 Ground(Vector3 anywhere)
        {
            Vector3 d = anywhere.normalized;
            return d * Height(d);
        }

        public float Clearance(Vector3 pos) { return pos.magnitude - Height(pos.normalized); }

        public Vector3 Normal(Vector3 dir)
        {
            Vector3 u = Geo.AnyTangent(dir), v = Vector3.Cross(dir, u);
            const float e = 0.008f;
            Vector3 a = Ground(dir + u * e) - Ground(dir - u * e);
            Vector3 b = Ground(dir + v * e) - Ground(dir - v * e);
            Vector3 n = Vector3.Cross(a, b).normalized;
            return Vector3.Dot(n, dir) < 0f ? -n : n;
        }

        public bool NearMouth(Vector3 dir, float margin)
        {
            for (int i = 0; i < Mouths.Length; i++)
                if (Geo.AngleDeg(dir, Mouths[i].Dir) * Mathf.Deg2Rad * Radius < Mouths[i].RimRadius + margin) return true;
            return false;
        }

        float Noise(Vector3 p)
        {
            int xi = Mathf.FloorToInt(p.x), yi = Mathf.FloorToInt(p.y), zi = Mathf.FloorToInt(p.z);
            float x = p.x - xi, y = p.y - yi, z = p.z - zi;
            xi &= 255; yi &= 255; zi &= 255;
            float u = Fade(x), v = Fade(y), w = Fade(z);
            int a = perm[xi] + yi, aa = perm[a] + zi, ab = perm[a + 1] + zi;
            int b = perm[xi + 1] + yi, ba = perm[b] + zi, bb = perm[b + 1] + zi;
            return Mathf.Lerp(
                Mathf.Lerp(Mathf.Lerp(Grad(perm[aa], x, y, z), Grad(perm[ba], x - 1, y, z), u),
                           Mathf.Lerp(Grad(perm[ab], x, y - 1, z), Grad(perm[bb], x - 1, y - 1, z), u), v),
                Mathf.Lerp(Mathf.Lerp(Grad(perm[aa + 1], x, y, z - 1), Grad(perm[ba + 1], x - 1, y, z - 1), u),
                           Mathf.Lerp(Grad(perm[ab + 1], x, y - 1, z - 1), Grad(perm[bb + 1], x - 1, y - 1, z - 1), u), v), w);
        }

        static float Fade(float t) { return t * t * t * (t * (t * 6f - 15f) + 10f); }

        static float Grad(int hash, float x, float y, float z)
        {
            int h = hash & 15;
            float u = h < 8 ? x : y;
            float v = h < 4 ? y : (h == 12 || h == 14 ? x : z);
            return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
        }
    }
}
