using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// A deep crater with a hole in its floor that leads down into the caves.
    /// </summary>
    public struct CaveMouth
    {
        public Vector3 Dir;
        public float FloorRadius, RimRadius, Depth;
    }

    public struct Crater
    {
        public Vector3 Dir;
        public float Radius;
    }

    /// <summary>The planet as pure functions: the surface (direction in, height out) and, with the caves, what is open and what is rock.</summary>
    public class PlanetShape
    {
        public const float Radius = 300f;
        public const float Ceiling = Radius + 150f;
        const float Hills = 17f, CraterReach = 1.5f;
        const int Cells = 14, CraterCount = 300;

        public readonly CaveMouth[] Mouths;
        public readonly List<Crater> Craters = new List<Crater>();
        // Which craters matter where, so finding the ground stays fast. One list per square on a cube around the planet.
        readonly Crater[][] near = new Crater[6 * Cells * Cells][];
        readonly int[] perm = new int[512];
        /// <summary>The caves reach no further out than CaveTop except at the craters, and the ground is always between Shallow and Peak.</summary>
        const float CaveTop = 275f, Shallow = 245f, Peak = 318f, Lip = 5f;
        public const int CellCount = 6 * Cells * Cells;
        /// <summary>More than the angle from a square's middle to its corner.</summary>
        public const float CellReach = 1.5f / Cells;
        public readonly Cave Cave;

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
            MakeCraters(rng);
            Cave = new Cave(this);
        }

        void MakeCraters(System.Random rng)
        {
            for (int i = 0; i < CraterCount; i++)
            {
                // Many small ones, a few big ones, like the real moon.
                float u = Geo.Range(rng, 0f, 1f), r = 11f + 44f * u * u * u * u;
                Vector3 d = Geo.RandomDir(rng);
                if (!NearMouth(d, r * CraterReach + 4f)) Craters.Add(new Crater { Dir = d, Radius = r });
            }
            var found = new List<Crater>();
            for (int k = 0; k < near.Length; k++)
            {
                Vector3 mid = CellMiddle(k);
                found.Clear();
                foreach (Crater c in Craters)
                    if (Geo.AngleDeg(mid, c.Dir) * Mathf.Deg2Rad < c.Radius * CraterReach / Radius + CellReach) found.Add(c);
                near[k] = found.ToArray();
            }
        }

        public static Vector3 CellMiddle(int k)
        {
            int face = k / (Cells * Cells), i = k / Cells % Cells, j = k % Cells;
            float a = (i + 0.5f) / Cells * 2f - 1f, b = (j + 0.5f) / Cells * 2f - 1f, s = face % 2 == 0 ? 1f : -1f;
            return (face < 2 ? new Vector3(s, a, b) : face < 4 ? new Vector3(a, s, b) : new Vector3(a, b, s)).normalized;
        }

        public static int CellOf(Vector3 d)
        {
            float x = Mathf.Abs(d.x), y = Mathf.Abs(d.y), z = Mathf.Abs(d.z);
            int face; float a, b;
            if (x >= y && x >= z) { face = d.x > 0f ? 0 : 1; a = d.y / x; b = d.z / x; }
            else if (y >= z) { face = d.y > 0f ? 2 : 3; a = d.x / y; b = d.z / y; }
            else { face = d.z > 0f ? 4 : 5; a = d.x / z; b = d.y / z; }
            int i = Mathf.Min(Cells - 1, Mathf.FloorToInt((a + 1f) * 0.5f * Cells)), j = Mathf.Min(Cells - 1, Mathf.FloorToInt((b + 1f) * 0.5f * Cells));
            return (face * Cells + Mathf.Max(0, i)) * Cells + Mathf.Max(0, j);
        }

        /// <summary>A bowl with a raised rim that fades into the land around it.</summary>
        static float CraterHeight(float q, float r)
        {
            if (q >= CraterReach) return 0f;
            float rim = 0.055f * r * Geo.Smooth(CraterReach, 1f, q);
            if (q >= 1f) return rim;
            float floor = Mathf.Max(-0.2f, (q * q - 1f) * 0.3f);
            return 0.055f * r + floor * r;
        }

        /// <summary>Distance from the planet's centre to the ground in this (unit) direction.</summary>
        public float Height(Vector3 dir)
        {
            float n = Noise(dir * 4f) + 0.5f * Noise(dir * 8.3f) + 0.2f * Noise(dir * 15f);
            float h = Radius + n * Hills;
            Crater[] here = near[CellOf(dir)];
            for (int i = 0; i < here.Length; i++)
            {
                float q = (dir - here[i].Dir).magnitude * Radius / here[i].Radius;
                h += CraterHeight(q, here[i].Radius);
            }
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

        // ------------------------------------------------------------------ above and below ground

        /// <summary>
        /// Metres of free space around a spot, negative inside rock. In the open this is the height above the
        /// ground, underground it is the distance to the nearest wall.
        /// </summary>
        public float Open(Vector3 pos, bool buildings = true)
        {
            float r = pos.magnitude;
            if (r > Peak || (r > CaveTop && !NearMouth(pos, 20f))) return Clearance(pos);
            float cave = Cave.Open(pos, buildings);
            return r < Shallow ? cave : Cave.Join(Clearance(pos), cave, Lip);
        }

        /// <summary>True below the level of the ground, which means in a cave.</summary>
        public bool Underground(Vector3 pos)
        {
            float r = pos.magnitude;
            return r < Shallow || (r < Peak && Clearance(pos) < -1f);
        }

        /// <summary>0 in the open, 1 deep in a cave.</summary>
        public float Depth(Vector3 pos) { return pos.magnitude > Peak ? 0f : Geo.Smooth(4f, 26f, -Clearance(pos)); }

        /// <summary>True when there is a hole here instead of ground.</summary>
        public bool OverHole(Vector3 dir) { return NearMouth(dir, 20f) && Open(dir * (Height(dir) - 1.5f)) > 0f; }

        /// <summary>What you would land on, straight below.</summary>
        public Vector3 Floor(Vector3 pos)
        {
            float r = pos.magnitude;
            Vector3 dir = pos / r;
            if (!Underground(pos))
            {
                if (!OverHole(dir)) return dir * Height(dir);
                r = Mathf.Min(r, Height(dir));
            }
            for (int i = 0; i < 80; i++)
            {
                float open = Open(dir * r);
                if (open < 0.05f) break;
                r -= Mathf.Clamp(open * 0.8f, 0.05f, 6f);
            }
            return dir * r;
        }

        /// <summary>The way out of the rock from here.</summary>
        public Vector3 Away(Vector3 p)
        {
            const float e = 0.7f;
            return new Vector3(Open(p + Vector3.right * e) - Open(p - Vector3.right * e), Open(p + Vector3.up * e) - Open(p - Vector3.up * e),
                Open(p + Vector3.forward * e) - Open(p - Vector3.forward * e)).normalized;
        }

        /// <summary>Moves something out of the rock until it has this much room. Returns the direction it was pushed, or zero.</summary>
        public Vector3 Push(ref Vector3 pos, float room)
        {
            Vector3 n = Vector3.zero;
            for (int i = 0; i < 5; i++)
            {
                float open = Open(pos);
                if (open >= room) break;
                n = Away(pos);
                pos += n * (room - open + 0.01f);
            }
            return n;
        }

        /// <summary>True when rock is in the way of a straight line.</summary>
        public bool Blocked(Vector3 a, Vector3 b)
        {
            Vector3 way = b - a;
            float length = way.magnitude;
            if (length < 0.01f) return false;
            way = way / length;
            for (float t = 0f; t < length;)
            {
                float open = Open(a + way * t);
                if (open < 0f) return true;
                t += Mathf.Clamp(open * 0.7f, 1f, 14f);
            }
            return false;
        }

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

        /// <summary>Broad light and dark regions, from 0 (dark plains) to 1 (bright highlands).</summary>
        public float Tone(Vector3 dir) { return Mathf.Clamp01(0.62f + 0.9f * Noise(dir * 2.1f + Vector3.up * 7f) + 0.35f * Noise(dir * 5.3f)); }

        /// <summary>Index of the cave mouth whose crater this is in, or -1.</summary>
        public int MouthAt(Vector3 dir)
        {
            for (int i = 0; i < Mouths.Length; i++)
                if (Geo.AngleDeg(dir, Mouths[i].Dir) * Mathf.Deg2Rad * Radius < Mouths[i].RimRadius) return i;
            return -1;
        }

        public int NearestMouthIndex(Vector3 dir) { return Vector3.Dot(Mouths[0].Dir, dir) >= Vector3.Dot(Mouths[1].Dir, dir) ? 0 : 1; }

        public float Noise(Vector3 p)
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
