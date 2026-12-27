using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>A 14-segment display font drawn with bars, like an old arcade cabinet's score panel.</summary>
    public static class SegmentFont
    {
        const float W = 0.6f, H = 1f, Gap = 0.3f;
        public const float Thick = 0.11f, Width = W;
        public const float Advance = W + Gap;
        public const float LineHeight = 1.6f;

        static readonly Dictionary<char, string> Map = new Dictionary<char, string>
        {
            {'0',"ABCDEFJK"},{'1',"BCJ"},{'2',"ABDEGg"},{'3',"ABCDg"},{'4',"BCFGg"},{'5',"ACDFGg"},{'6',"ACDEFGg"},{'7',"ABC"},
            {'8',"ABCDEFGg"},{'9',"ABCDFGg"},{'A',"ABCEFGg"},{'B',"b"},{'C',"ADEF"},{'D',"d"},{'E',"ADEFGg"},{'F',"AEFGg"},
            {'G',"ACDEFg"},{'H',"BCEFGg"},{'I',"ADIL"},{'J',"BCDE"},{'K',"EFGJM"},{'L',"DEF"},{'M',"BCEFHJ"},{'N',"BCEFHM"},
            {'O',"ABCDEF"},{'P',"ABEFGg"},{'Q',"ABCDEFM"},{'R',"ABEFGgM"},{'S',"ACDFGg"},{'T',"AIL"},{'U',"BCDEF"},{'V',"EFJK"},
            {'W',"BCEFKM"},{'X',"HJKM"},{'Y',"HJL"},{'Z',"ADJK"},{'-',"Gg"},{'+',"GgIL"},{'/',"JK"},{'>',"HK"},{'<',"JM"},
            {'*',"GgHIJKLM"},{'.',"."},{':',":"},{'!',"I."},{'%',"JK:"},{' ',""}
        };

        public static bool Has(char c) { return Map.ContainsKey(char.ToUpperInvariant(c)); }

        /// <summary>Text centred on the origin (or starting there), one unit tall per line, facing -Z.</summary>
        public static MeshData Build(string text, bool centred)
        {
            var m = new MeshData();
            string[] lines = text.ToUpperInvariant().Split('\n');
            float y = centred ? (lines.Length - 1) * LineHeight / 2f - H / 2f : -H;
            foreach (string line in lines)
            {
                float x = centred ? -(line.Length * Advance - Gap) / 2f : 0f;
                foreach (char c in line)
                {
                    float[] b = Bars(c);
                    for (int i = 0; i < b.Length; i += 4) Bar(m, new Vector3(x, y, 0f), b[i], b[i + 1], b[i + 2], b[i + 3]);
                    x += Advance;
                }
                y -= LineHeight;
            }
            return m;
        }

        static readonly Dictionary<char, float[]> bars = new Dictionary<char, float[]>();

        public static IEnumerable<char> Supported { get { return Map.Keys; } }

        /// <summary>The strokes of a character as x, y, x, y in a cell 0.6 wide and 1 tall, with Y up.</summary>
        public static float[] Bars(char c)
        {
            float[] found;
            if (bars.TryGetValue(c, out found)) return found;
            string segments;
            if (!Map.TryGetValue(char.ToUpperInvariant(c), out segments)) segments = "GgHIJKLM";
            var list = new List<float>();
            foreach (char s in segments) Segment(list, s);
            return bars[c] = list.ToArray();
        }

        static void Segment(List<float> m, char s)
        {
            const float w = W, h = H, mid = H / 2f, c = W / 2f;
            switch (s)
            {
                case 'A': Stroke(m, 0, h, w, h); break;
                case 'B': Stroke(m, w, h, w, mid); break;
                case 'C': Stroke(m, w, mid, w, 0); break;
                case 'D': Stroke(m, 0, 0, w, 0); break;
                case 'E': Stroke(m, 0, 0, 0, mid); break;
                case 'F': Stroke(m, 0, mid, 0, h); break;
                case 'G': Stroke(m, 0, mid, c, mid); break;
                case 'g': Stroke(m, c, mid, w, mid); break;
                case 'H': Stroke(m, 0, h, c, mid); break;
                case 'I': Stroke(m, c, h, c, mid); break;
                case 'J': Stroke(m, w, h, c, mid); break;
                case 'K': Stroke(m, 0, 0, c, mid); break;
                case 'L': Stroke(m, c, 0, c, mid); break;
                case 'M': Stroke(m, w, 0, c, mid); break;
                case '.': Stroke(m, c, 0, c, 0.02f); break;
                // B and D get cut corners, because on a real segment display they look like 8 and 0.
                case 'd': Path(m, 0, 0, 0, h, 0.36f, h, w, 0.74f, w, 0.26f, 0.36f, 0, 0, 0); break;
                case 'b':
                    Path(m, 0, 0, 0, h, 0.4f, h, 0.54f, 0.87f, 0.54f, 0.65f, 0.4f, mid, 0, mid);
                    Path(m, 0.4f, mid, w, 0.36f, w, 0.14f, 0.44f, 0, 0, 0);
                    break;
                case ':': Stroke(m, c, 0.22f, c, 0.24f); Stroke(m, c, 0.76f, c, 0.78f); break;
            }
        }

        static void Path(List<float> m, params float[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2) Stroke(m, xy[i], xy[i + 1], xy[i + 2], xy[i + 3]);
        }

        static void Stroke(List<float> m, float x0, float y0, float x1, float y1) { m.Add(x0); m.Add(y0); m.Add(x1); m.Add(y1); }

        static void Bar(MeshData m, Vector3 o, float x0, float y0, float x1, float y1)
        {
            Vector3 a = new Vector3(x0, y0, 0), b = new Vector3(x1, y1, 0), d = (b - a).normalized * (Thick / 2f);
            Vector3 n = new Vector3(-d.y, d.x, 0);
            a += o - d; b += o + d;
            m.Tri(a + n, b + n, b - n, Color.white);
            m.Tri(a + n, b - n, a - n, Color.white);
        }
    }
}
