using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// A tile of ship's plating. Red is grime, green is how much a seam or bolt darkens it, blue and alpha hold
    /// the slope of the surface. The Solid shader wraps it around each object from three sides.
    /// </summary>
    public static class HullTexture
    {
        /// <summary>Four bytes per pixel. The tile repeats without a seam.</summary>
        public static byte[] Build(int size, int seed)
        {
            var rng = new System.Random(seed);
            var h = new float[size * size]; var line = new float[size * size]; var grime = new float[size * size];

            for (int octave = 0; octave < 5; octave++)
            {
                int cells = 3 << octave;
                var g = new float[cells * cells];
                for (int i = 0; i < g.Length; i++) g[i] = Geo.Range(rng, -1f, 1f);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++) grime[y * size + x] += MoonTexture.Sample(g, cells, (float)x / size * cells, (float)y / size * cells) * 0.34f / (1 + octave);
            }
            // Fine scratches from years of dust.
            for (int i = 0; i < 90; i++)
            {
                float x = Geo.Range(rng, 0f, size), y = Geo.Range(rng, 0f, size), a = Geo.Range(rng, -0.5f, 0.5f), faint = Geo.Range(rng, 0.05f, 0.16f);
                int length = (int)Geo.Range(rng, size * 0.04f, size * 0.2f);
                for (int k = 0; k < length; k++) grime[At(x + Mathf.Cos(a) * k, y + Mathf.Sin(a) * k, size)] += faint;
            }

            // Rows of plates, each row cut in different places, with bolts along the edges.
            const int Rows = 5;
            float edge = 0.0042f * size, top = 0f;
            for (int r = 0; r < Rows; r++)
            {
                float tall = size / (float)Rows * (r % 2 == 0 ? 1.22f : 0.7f), next = r == Rows - 1 ? size : top + tall;
                Seam(line, h, size, 0f, top, size, true, edge);
                int plates = 2 + rng.Next(3);
                float x = Geo.Range(rng, 0f, size * 0.3f), first = x;
                for (int p = 0; p < plates; p++)
                {
                    float end = p == plates - 1 ? first + size : x + size / (float)plates * Geo.Range(rng, 0.75f, 1.2f), shade = Geo.Range(rng, -0.09f, 0.09f);
                    Seam(line, h, size, x, top, next - top, false, edge);
                    for (int yy = (int)top; yy < (int)next; yy++) for (int xx = (int)x; xx < (int)end; xx++) grime[At(xx, yy, size)] += shade;
                    float inset = size * 0.018f, step = size * 0.048f;
                    for (float b = x + inset; b < end - inset * 0.5f; b += step) { Bolt(line, h, size, b, top + inset); Bolt(line, h, size, b, next - inset); }
                    x = end;
                }
                top = next;
            }

            var bytes = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int k = y * size + x;
                    float sx = h[At(x + 1, y, size)] - h[At(x - 1, y, size)], sy = h[At(x, y + 1, size)] - h[At(x, y - 1, size)];
                    bytes[k * 4] = MoonTexture.Pack(0.5f + grime[k]); bytes[k * 4 + 1] = MoonTexture.Pack(line[k]);
                    bytes[k * 4 + 2] = MoonTexture.Pack(0.5f + sx * 0.5f); bytes[k * 4 + 3] = MoonTexture.Pack(0.5f + sy * 0.5f);
                }
            return bytes;
        }

        static int At(float x, float y, int size) { return MoonTexture.Wrap(Mathf.FloorToInt(y), size) * size + MoonTexture.Wrap(Mathf.FloorToInt(x), size); }

        static void Seam(float[] line, float[] h, int size, float x, float y, float length, bool across, float wide)
        {
            int reach = Mathf.CeilToInt(wide) + 1;
            for (int k = 0; k < (int)length; k++)
                for (int o = -reach; o <= reach; o++)
                {
                    float deep = Mathf.Clamp01(wide + 0.5f - Mathf.Abs(o));
                    int i = across ? At(x + k, y + o, size) : At(x + o, y + k, size);
                    line[i] = Mathf.Max(line[i], deep);
                    h[i] = Mathf.Min(h[i], -0.55f * deep);
                }
        }

        static void Bolt(float[] line, float[] h, int size, float x, float y)
        {
            float r = size * 0.0062f;
            int reach = Mathf.CeilToInt(r * 1.6f);
            for (int j = -reach; j <= reach; j++)
                for (int i = -reach; i <= reach; i++)
                {
                    float q = Mathf.Sqrt(i * i + j * j) / r;
                    int k = At(x + i, y + j, size);
                    h[k] += 0.8f * Mathf.Max(0f, 1f - q * q);
                    if (q > 0.8f && q < 1.6f) line[k] = Mathf.Max(line[k], 0.55f * (1f - Mathf.Abs(q - 1.15f) / 0.45f));
                }
        }
    }
}
