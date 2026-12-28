using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// A tile of moon rock covered in small craters. Red and green hold the slope of the ground, blue holds
    /// how bright the rock is. The Moon shader wraps it around the planet at two sizes.
    /// </summary>
    public static class MoonTexture
    {
        /// <summary>Four bytes per pixel. The tile repeats without a seam.</summary>
        public static byte[] Build(int size, int seed)
        {
            var rng = new System.Random(seed);
            var h = new float[size * size];
            var tone = new float[size * size];

            for (int octave = 0; octave < 6; octave++)
            {
                int cells = 4 << octave;
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++) grid[i] = Geo.Range(rng, -1f, 1f);
                float amp = 0.011f / (1 << octave);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float v = Sample(grid, cells, (float)x / size * cells, (float)y / size * cells);
                        h[y * size + x] += v * amp;
                        tone[y * size + x] += v * 0.3f / (1 + octave);
                    }
            }

            for (int i = 0; i < 620; i++)
            {
                // Radius as a share of the tile: a few big ones, hundreds of tiny ones.
                float u = Geo.Range(rng, 0f, 1f), r = 0.0065f + 0.075f * u * u * u * u * u;
                float cx = Geo.Range(rng, 0f, 1f), cy = Geo.Range(rng, 0f, 1f), fresh = Geo.Range(rng, 0.45f, 1f);
                int reach = Mathf.FloorToInt(r * 1.7f * size) + 1, px = Mathf.FloorToInt(cx * size), py = Mathf.FloorToInt(cy * size);
                for (int y = py - reach; y <= py + reach; y++)
                    for (int x = px - reach; x <= px + reach; x++)
                    {
                        float dx = (float)x / size - cx, dy = (float)y / size - cy, q = Mathf.Sqrt(dx * dx + dy * dy) / r;
                        if (q > 1.7f) continue;
                        float rim = 0.09f * Geo.Smooth(1.7f, 1f, q);
                        float bump = q < 1f ? 0.09f + Mathf.Max(-0.3f, (q * q - 1f) * 0.42f) : rim;
                        int k = Wrap(y, size) * size + Wrap(x, size);
                        h[k] += bump * r * fresh;
                        tone[k] += (q < 1f ? -0.07f : 0.13f * Geo.Smooth(1.7f, 1f, q)) * fresh;
                    }
            }

            var bytes = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sx = (h[y * size + Wrap(x + 1, size)] - h[y * size + Wrap(x - 1, size)]) * size * 0.5f;
                    float sy = (h[Wrap(y + 1, size) * size + x] - h[Wrap(y - 1, size) * size + x]) * size * 0.5f;
                    int k = (y * size + x) * 4;
                    bytes[k] = Pack(0.5f + sx * 0.5f); bytes[k + 1] = Pack(0.5f + sy * 0.5f);
                    bytes[k + 2] = Pack(0.62f + tone[y * size + x]); bytes[k + 3] = 255;
                }
            return bytes;
        }

        internal static byte Pack(float v) { return (byte)(Mathf.Clamp01(v) * 255f + 0.5f); }
        internal static int Wrap(int i, int n) { return (i % n + n) % n; }

        internal static float Sample(float[] g, int n, float x, float y)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = Geo.Smooth(0f, 1f, x - i), v = Geo.Smooth(0f, 1f, y - j);
            int i1 = Wrap(i + 1, n), j1 = Wrap(j + 1, n);
            i = Wrap(i, n); j = Wrap(j, n);
            return Mathf.Lerp(Mathf.Lerp(g[j * n + i], g[j * n + i1], u), Mathf.Lerp(g[j1 * n + i], g[j1 * n + i1], u), v);
        }
    }
}
