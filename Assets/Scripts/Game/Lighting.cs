using System.Collections.Generic;
using HollowPlanet.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowPlanet.Game
{
    /// <summary>
    /// Draws the two pictures the Solid shader needs: the world around the ship, for reflections, and how far
    /// things are from the sun, for shadows. Both are spread out so that they stay cheap in a headset.
    /// </summary>
    public class Lighting
    {
        /// <summary>Only things on this layer show up in reflections: the ground, the caves, shots and stars.</summary>
        public const int Scenery = 8;

        const int CubeSize = 128, AtlasWidth = 2048, AtlasHeight = 1024, Tiles = 5;
        /// <summary>Metres around the pilot that count as the cockpit.</summary>
        const float CockpitReach = 1.75f, ShadowRange = 90f;

        public struct Caster { public Transform At; public Mesh Shape; public float Reach; }
        struct Spot { public Vector3 Centre; public float Reach, Score; }

        /// <summary>Everything that can throw a shadow this frame. WorldView and CockpitView fill it in.</summary>
        public readonly List<Caster> Casters = new List<Caster>();

        readonly Camera camera;
        readonly RenderTexture[] around = new RenderTexture[2];
        readonly RenderTexture atlas;
        readonly Material depth;
        readonly CommandBuffer orders = new CommandBuffer { name = "Shadows" };
        readonly Matrix4x4[] from = new Matrix4x4[Tiles];
        readonly Vector4[] balls = new Vector4[Tiles];
        readonly List<Spot> spots = new List<Spot>();
        int face, drawing;
        bool filled;

        public Lighting(Transform root)
        {
            var go = new GameObject("Reflection camera");
            go.transform.SetParent(root, false);
            camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.cullingMask = 1 << Scenery;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 1500f;
            camera.allowMSAA = false;
            camera.allowHDR = false;
            for (int i = 0; i < 2; i++)
            {
                around[i] = new RenderTexture(CubeSize, CubeSize, 16) { name = "Surroundings " + i, dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear };
                around[i].Create();
            }
            RenderTextureFormat format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf) ? RenderTextureFormat.RHalf : RenderTextureFormat.ARGBHalf;
            atlas = new RenderTexture(AtlasWidth, AtlasHeight, 16, format, RenderTextureReadWrite.Linear) { name = "Shadows", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            atlas.Create();
            depth = new Material(Resources.Load<Shader>("Shaders/Shadow"));
            Shader.SetGlobalTexture("_ShadowAtlas", atlas);
            Shader.SetGlobalVector("_ShadowSize", new Vector4(AtlasWidth, AtlasHeight, 0f, 0f));
            Shader.SetGlobalTexture("_Around", around[1]);
        }

        public void Dispose()
        {
            orders.Release();
            foreach (RenderTexture t in around) t.Release();
            atlas.Release();
        }

        public void Apply()
        {
            Palette p = Settings.Palette;
            camera.backgroundColor = p.Space;
            Shader.SetGlobalColor("_SkyColor", p.Space);
            Shader.SetGlobalColor("_GroundColor", p.GroundShade);
            Shader.SetGlobalFloat("_EyeOnly", Settings.Eyes);
            Shader.SetGlobalFloat("_Shadows", Settings.Shadows ? 1f : 0f);
            if (!Settings.Reflections) filled = false;
        }

        /// <summary>Call once a frame, after everything has moved and before the cameras draw.</summary>
        public void Draw(Vector3 eye, Vector3 shipPos)
        {
            if (Settings.Reflections) Capture(eye);
            Shader.SetGlobalFloat("_Reflect", Settings.Reflections && filled ? 1f : 0f);
            if (Settings.Shadows) DrawShadows(shipPos);
            Casters.Clear();
        }

        /// <summary>One side of the cube per frame. The finished cube is shown while the other one is being drawn.</summary>
        void Capture(Vector3 eye)
        {
            // All six at once the first time, or there would be nothing to show.
            camera.transform.position = eye;
            camera.RenderToCubemap(around[drawing], filled ? 1 << face : 63);
            face = filled ? face + 1 : 6;
            if (face < 6) return;
            around[drawing].GenerateMips();
            Shader.SetGlobalTexture("_Around", around[drawing]);
            drawing = 1 - drawing;
            face = 0;
            filled = true;
        }

        void DrawShadows(Vector3 shipPos)
        {
            spots.Clear();
            foreach (Caster c in Casters)
            {
                Vector3 at = c.At.position;
                float away = (at - shipPos).magnitude;
                // Parts of the cockpit all belong to its own tile.
                if (away < CockpitReach || away - c.Reach > ShadowRange) continue;
                spots.Add(new Spot { Centre = at, Reach = c.Reach, Score = (away - c.Reach) / Mathf.Sqrt(c.Reach) });
            }
            spots.Sort((a, b) => a.Score.CompareTo(b.Score));
            spots.Insert(0, new Spot { Centre = shipPos, Reach = CockpitReach });

            orders.Clear();
            orders.SetRenderTarget(atlas);
            orders.ClearRenderTarget(true, true, Color.white);
            for (int i = 0; i < Tiles; i++)
            {
                balls[i] = Vector4.zero;
                if (i >= spots.Count) continue;
                Spot s = spots[i];
                Vector3 sun = Geo.Sun(s.Centre), side = Geo.AnyTangent(sun), top = Vector3.Cross(sun, side);
                // The big tile on the left is the cockpit's.
                int size = i == 0 ? AtlasHeight : AtlasHeight / 2, x = i == 0 ? 0 : AtlasHeight + (i - 1) % 2 * size, y = i == 0 ? 0 : (i - 1) / 2 * size;
                balls[i] = new Vector4(s.Centre.x, s.Centre.y, s.Centre.z, s.Reach * s.Reach);

                // Rows of the way into the sun's view. A little room is left around the edge for the soft samples.
                float k = 1f / (s.Reach * 1.03f);
                Matrix4x4 view = Matrix4x4.identity;
                view.SetRow(0, Row(side, s.Centre));
                view.SetRow(1, Row(top, s.Centre));
                view.SetRow(2, Row(sun, s.Centre));
                Matrix4x4 flat = Matrix4x4.Ortho(-1f / k, 1f / k, -1f / k, 1f / k, -s.Reach * 1.1f, s.Reach * 1.1f);
                var into = Matrix4x4.identity;
                into.SetRow(0, Place(side, s.Centre, k * 0.5f * size / AtlasWidth, (x + size * 0.5f) / AtlasWidth));
                into.SetRow(1, Place(top, s.Centre, k * 0.5f * size / AtlasHeight, (y + size * 0.5f) / AtlasHeight));
                into.SetRow(2, Place(sun, s.Centre, -0.45f / s.Reach, 0.5f));
                from[i] = into;

                orders.SetViewport(new Rect(x, y, size, size));
                orders.SetViewProjectionMatrices(view, flat);
                orders.SetGlobalMatrix("_ShadowInto", into);
                foreach (Caster c in Casters)
                    if ((c.At.position - s.Centre).magnitude < s.Reach + c.Reach) orders.DrawMesh(c.Shape, c.At.localToWorldMatrix, depth);
            }
            Graphics.ExecuteCommandBuffer(orders);
            Shader.SetGlobalMatrixArray("_ShadowFrom", from);
            Shader.SetGlobalVectorArray("_ShadowBall", balls);
        }

        static Vector4 Row(Vector3 axis, Vector3 centre) { return Place(axis, centre, 1f, 0f); }
        static Vector4 Place(Vector3 axis, Vector3 centre, float scale, float middle) { return new Vector4(axis.x * scale, axis.y * scale, axis.z * scale, middle - Vector3.Dot(axis, centre) * scale); }
    }
}
