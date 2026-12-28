using System.Collections.Generic;
using HollowPlanet.Core;
using UnityEngine;

namespace HollowPlanet.Game
{
    /// <summary>Materials and meshes. One material per kind of object, recoloured when the palette changes.</summary>
    public class Look
    {
        public readonly Material Ground, Base, Bands, Human, Lander, Mutant, Hand, Cockpit, BombCap, EnemyShot;
        public readonly Material Laser, Rope, Text, Stars, Spark, Shockwave, Shadow, Console, Screens, Hud, Comfort;

        const int CockpitStencil = 1;
        readonly Material[] rimmed;
        readonly Texture2D rock, hull;

        public Look()
        {
            const int size = 512;
            rock = Tile("Moon rock", MoonTexture.Build(size, 3), size);
            hull = Tile("Hull", HullTexture.Build(size, 4), size);
            Ground = new Material(Load("Moon"));
            Ground.SetTexture("_MainTex", rock);

            // Light from the pilot's side far away and close up, then metres per tile, seams, grime, roughness, metal in the paint.
            Base = Solid(0.35f, 0.05f, 11f, 0.35f, 0.4f, 0.34f, 0.45f); Bands = Solid(1f, 1f, 4f, 0f, 0f, 0.5f, 0f);
            Human = Solid(0.75f, 0.2f, 1.6f, 0f, 0.3f, 0.14f, 0f); Hand = Solid(0.7f, 0.2f, 2.4f, 0f, 0.4f, 0.2f, 0.6f);
            Lander = Solid(0.6f, 0.1f, 5f, 0.4f, 0.8f, 0.2f, 1f); Mutant = Solid(0.65f, 0.1f, 4.4f, 0.4f, 0.8f, 0.2f, 1f);
            EnemyShot = Solid(0.9f, 0.9f, 4f, 0f, 0f, 0.3f, 0f);
            Cockpit = Solid(0.22f, 0.22f, 1.3f, 0.3f, 0.35f, 0.32f, 0.6f); BombCap = Solid(0.25f, 0.25f, 0.6f, 0f, 0.3f, 0.12f, 0f);
            rimmed = new[] { Base, Human, Lander, Mutant, Hand, EnemyShot };
            // The cockpit leaves a mark so that the far-away aiming marks are never drawn on top of it.
            Cockpit.SetFloat("_Stencil", CockpitStencil); BombCap.SetFloat("_Stencil", CockpitStencil);

            Laser = Glow(true); Rope = Glow(false); Text = Glow(false); Stars = Glow(true);
            Spark = Glow(true); Spark.SetFloat("_Soft", 1f);
            Shockwave = Glow(true); Shockwave.SetFloat("_Rim", 1f);
            Shadow = Glow(false); Shadow.SetFloat("_Offset", -2f); Shadow.renderQueue = 2900;
            Console = Glow(false); Screens = Glow(false); Hud = Glow(false);
            foreach (Material m in new[] { Console, Screens, Hud }) m.SetFloat("_Painted", 1f);
            Hud.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            Hud.SetFloat("_Stencil", CockpitStencil);
            // Drawn in this order when see-through things overlap in the cockpit.
            Console.renderQueue = 3010; Screens.renderQueue = 3011; Hud.renderQueue = 3020; Text.renderQueue = 3030;
            Comfort = new Material(Load("Comfort"));
            Apply();
        }

        public void Apply()
        {
            Palette p = Settings.Palette;
            Ground.SetColor("_Color", p.Ground); Ground.SetColor("_Shade", p.GroundShade); Ground.SetColor("_Rock", p.Rock); Ground.SetColor("_BandRock", p.BandRock); Ground.SetColor("_FogColor", p.Space); Ground.SetFloat("_FogEnd", 620f);
            Paint(Base, p.Pad, p.PadLight, p.PadLight); Paint(Bands, p.Band, p.Band, p.Band); Paint(Human, p.Human, p.HumanAccent, p.HumanEdge);
            Paint(Lander, p.Lander, p.LanderAccent, p.LanderEdge); Paint(Mutant, p.Mutant, p.MutantAccent, p.MutantEdge);
            Paint(Hand, p.Hook, p.HookAccent, p.HookEdge); Paint(EnemyShot, p.EnemyShot, p.EnemyShot, p.EnemyShotEdge);
            Paint(Cockpit, p.Cockpit, p.CockpitAccent, p.CockpitAccent); Paint(BombCap, p.Warning, p.Warning, p.Text);
            foreach (Material m in rimmed) { m.SetFloat("_EdgeWidth", Settings.OutlinePixels); m.SetFloat("_EdgeNear", Settings.Outline >= 4 ? 0f : 14f); }

            Laser.color = p.Laser; Rope.color = p.Hook; Text.color = p.Text; Shadow.color = Alpha(Color.black, 0.55f);
            Stars.color = Alpha(p.Text, 0.8f); Shockwave.color = p.Bomb;
            Spark.color = Color.white; Console.color = Color.white; Screens.color = Color.white; Hud.color = Color.white;
        }

        public static Color Alpha(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

        static void Paint(Material m, Color main, Color accent, Color rim) { m.SetColor("_Color", main); m.SetColor("_Accent", accent); m.SetColor("_EdgeColor", rim); m.SetColor("_Metal", Settings.Palette.Metal); }

        static Shader Load(string name) { return Resources.Load<Shader>("Shaders/" + name); }

        static Texture2D Tile(string name, byte[] dots, int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixelData(dots, 0);
            t.Apply(true, true);
            return t;
        }

        Material Solid(float fill, float near, float tile, float plates, float grime, float rough, float flake)
        {
            var m = new Material(Load("Solid")) { enableInstancing = true };
            m.SetTexture("_Hull", hull);
            m.SetFloat("_Fill", fill); m.SetFloat("_FillNear", near); m.SetFloat("_Tile", tile); m.SetFloat("_Plates", plates);
            m.SetFloat("_Grime", grime); m.SetFloat("_Rough", rough); m.SetFloat("_Flake", flake);
            return m;
        }

        static Material Glow(bool additive)
        {
            var m = new Material(Load("Glow")) { enableInstancing = true };
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            return m;
        }

        static readonly List<Vector4> extra = new List<Vector4>();

        public static Mesh ToMesh(MeshData d, string name, Mesh reuse = null)
        {
            Mesh m = reuse != null ? reuse : new Mesh();
            m.Clear();
            m.name = name;
            m.indexFormat = d.Verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(d.Verts);
            m.SetNormals(d.Normals);
            m.SetColors(d.Colors);
            // How open each corner is to the sky travels with the outline.
            extra.Clear();
            for (int i = 0; i < d.Outline.Count; i++) extra.Add(new Vector4(d.Outline[i].x, d.Outline[i].y, d.Outline[i].z, d.Open == null ? 1f : d.Open[i]));
            m.SetUVs(0, extra);
            m.SetTriangles(d.Tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A mesh that is redrawn every frame.</summary>
        public static Mesh Canvas(string name)
        {
            var m = new Mesh { name = name };
            m.MarkDynamic();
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
