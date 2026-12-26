using HollowPlanet.Core;
using UnityEngine;

namespace HollowPlanet.Game
{
    /// <summary>Materials and meshes. One material per kind of object, recoloured when the palette changes.</summary>
    public class Look
    {
        public readonly Material Ground, Crystal, Gate, Human, Lander, Mutant, Hand, Cockpit, BombCap, EnemyShot;
        public readonly Material Laser, Rope, Text, Warning, Stars, Spark, Shockwave, RadarGlobe, Reticle, Comfort;

        readonly Material[] solids;

        public Look()
        {
            Ground = Neon(0.1f); Crystal = Neon(0.5f); Gate = Neon(0.4f); Human = Neon(0.9f); Lander = Neon(0.8f); Mutant = Neon(0.8f);
            Hand = Neon(0.7f); Cockpit = Neon(0.2f); BombCap = Neon(0.8f); EnemyShot = Neon(0.9f);
            solids = new[] { Ground, Crystal, Gate, Human, Lander, Mutant, Hand, Cockpit, BombCap, EnemyShot };

            Laser = Glow(true); Rope = Glow(false); Text = Glow(false); Warning = Glow(false); Stars = Glow(true);
            Spark = Glow(true); Spark.SetFloat("_Soft", 1f);
            Shockwave = Glow(true); Shockwave.SetFloat("_Rim", 1f);
            RadarGlobe = Glow(true); RadarGlobe.SetFloat("_Rim", 0.85f);
            Reticle = Glow(false); Reticle.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            // Drawn in this order when see-through things overlap in the cockpit.
            RadarGlobe.renderQueue = 3010; Reticle.renderQueue = 3020;
            Comfort = new Material(Load("Comfort"));
            Apply();
        }

        public void Apply()
        {
            Palette p = Settings.Palette;
            Paint(Ground, p.Ground, p.GroundEdge); Paint(Crystal, p.Crystal * 0.6f, p.Crystal); Paint(Gate, p.Gate * 0.45f, p.Gate);
            Paint(Human, p.Human, p.HumanEdge); Paint(Lander, p.Lander, p.LanderEdge); Paint(Mutant, p.Mutant, p.MutantEdge);
            Paint(Hand, p.Hook, p.CockpitEdge); Paint(Cockpit, p.Cockpit, p.CockpitEdge); Paint(BombCap, p.Warning, p.Text);
            Paint(EnemyShot, p.EnemyShot, p.Text);
            foreach (Material m in solids) m.SetFloat("_EdgeWidth", Settings.OutlinePixels);
            foreach (Material m in new[] { Ground, Crystal, Gate }) { m.SetColor("_FogColor", p.Space); m.SetFloat("_FogEnd", 420f); }

            Laser.color = p.Laser; Rope.color = p.Hook; Text.color = p.Text; Warning.color = p.Warning; Reticle.color = p.Text;
            Stars.color = Alpha(p.Text, 0.8f); Spark.color = Color.white; Shockwave.color = p.Bomb; RadarGlobe.color = Alpha(p.GroundEdge, 0.8f);
        }

        public static Color Alpha(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

        static void Paint(Material m, Color fill, Color edge) { fill.a = 1f; m.SetColor("_Color", fill); m.SetColor("_EdgeColor", edge); }

        static Shader Load(string name) { return Resources.Load<Shader>("Shaders/" + name); }

        static Material Neon(float glow)
        {
            var m = new Material(Load("Neon")) { enableInstancing = true };
            m.SetFloat("_Glow", glow);
            return m;
        }

        static Material Glow(bool additive)
        {
            var m = new Material(Load("Glow")) { enableInstancing = true };
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            return m;
        }

        public static Mesh ToMesh(MeshData d, string name, Mesh reuse = null)
        {
            Mesh m = reuse != null ? reuse : new Mesh();
            m.Clear();
            m.name = name;
            m.indexFormat = d.Verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(d.Verts);
            m.SetNormals(d.Normals);
            m.SetColors(d.Colors);
            m.SetUVs(0, d.Bary);
            m.SetTriangles(d.Tris, 0);
            m.RecalculateBounds();
            return m;
        }

        public static GameObject Thing(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }

    /// <summary>A line of text in the segment font. Rebuilds its mesh only when the words change.</summary>
    public class Label
    {
        public readonly Transform Transform;
        readonly GameObject go;
        readonly Mesh mesh;
        readonly bool centred;
        string shown;

        public Label(string name, Transform parent, Vector3 pos, float size, Material material, bool centred, float tilt = 0f)
        {
            mesh = new Mesh();
            go = Look.Thing(name, parent, mesh, material);
            Transform = go.transform;
            Transform.localPosition = pos;
            Transform.localScale = Vector3.one * size;
            Transform.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            this.centred = centred;
        }

        public void Set(string text)
        {
            if (text == shown) return;
            shown = text;
            bool any = !string.IsNullOrEmpty(text);
            go.SetActive(any);
            if (any) Look.ToMesh(SegmentFont.Build(text, centred), "Text", mesh);
        }
    }
}
