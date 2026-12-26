using System.Collections.Generic;
using HollowPlanet.Core;
using UnityEngine;

namespace HollowPlanet.Game
{
    /// <summary>The inside of the ship: radar, read-outs, messages, aiming marks and the big bomb button.</summary>
    public class CockpitView
    {
        const float Blink = 2f; // flashes per second, kept slow on purpose

        readonly GameSim sim;
        readonly Look look;
        readonly Transform ship, radar, aimMark, hookMark, bombCap, gloveL, gloveR;
        readonly MeshRenderer hookMarkRenderer;
        readonly Label score, left, right, message, hint, warning;
        readonly Mesh[] iconMeshes;
        readonly Material[] iconMaterials;
        readonly List<Transform>[] icons;
        readonly int[] used;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        float bombPress, noteTime;
        bool bombArmed = true;
        string note = "";

        enum Icon { Human, Lander, Mutant, Gate }

        public CockpitView(GameSim sim, Look look, Transform ship, Transform tracking)
        {
            this.sim = sim; this.look = look; this.ship = ship;
            Look.Thing("Cockpit", ship, Look.ToMesh(Models.Cockpit(), "Cockpit"), look.Cockpit);
            bombCap = Look.Thing("Bomb button", ship, Look.ToMesh(Models.BombCap(), "Bomb button"), look.BombCap).transform;
            bombCap.localPosition = Models.BombButton;

            radar = new GameObject("Radar").transform;
            radar.SetParent(ship, false);
            radar.localPosition = Models.RadarCenter;
            Transform globe = Look.Thing("Globe", radar, Look.ToMesh(Models.Ball(2), "Globe"), look.RadarGlobe).transform;
            globe.localScale = Vector3.one * (Models.RadarRadius * 0.72f);
            Transform me = Look.Thing("You", radar, Look.ToMesh(Models.RadarShip(), "You"), look.Text).transform;
            me.localScale = Vector3.one * 0.012f;
            me.localPosition = Vector3.up * (Models.RadarRadius * 0.88f);

            iconMeshes = new[]
            {
                Look.ToMesh(Models.RadarHuman(), "Radar human"), Look.ToMesh(Models.RadarLander(), "Radar lander"),
                Look.ToMesh(Models.RadarMutant(), "Radar mutant"), Look.ToMesh(Models.RadarGate(), "Radar gate")
            };
            iconMaterials = new[] { look.Human, look.Lander, look.Mutant, look.Gate };
            icons = new[] { new List<Transform>(), new List<Transform>(), new List<Transform>(), new List<Transform>() };
            used = new int[4];

            score = new Label("Score", ship, new Vector3(0f, 0.41f, 1.0f), 0.045f, look.Text, true, -20f);
            left = new Label("Ship status", ship, new Vector3(-0.56f, -0.24f, 0.82f), 0.026f, look.Text, false, 15f);
            right = new Label("Cargo status", ship, new Vector3(0.27f, -0.24f, 0.86f), 0.026f, look.Text, false, 15f);
            message = new Label("Message", ship, new Vector3(0f, 0.2f, 2.6f), 0.13f, look.Text, true);
            hint = new Label("Hint", ship, new Vector3(0f, -0.05f, 2.6f), 0.06f, look.Text, true);
            warning = new Label("Warning", ship, new Vector3(0f, 0.31f, 1.0f), 0.035f, look.Warning, true, -20f);

            aimMark = Look.Thing("Gun mark", ship, Look.ToMesh(Models.Ring(0.75f, 1f, 24, true), "Gun mark"), look.Reticle).transform;
            GameObject h = Look.Thing("Hand mark", ship, Look.ToMesh(Models.Ring(0.8f, 1f, 4, false), "Hand mark"), look.Reticle);
            hookMark = h.transform;
            hookMarkRenderer = h.GetComponent<MeshRenderer>();

            gloveL = Look.Thing("Left glove", tracking, Look.ToMesh(Models.Hand(true), "Left glove"), look.Hand).transform;
            gloveR = Look.Thing("Right glove", tracking, Look.ToMesh(Models.Hand(false), "Right glove"), look.Hand).transform;
            gloveL.localScale = new Vector3(-0.045f, 0.045f, 0.045f) * 0.9f;
            gloveR.localScale = Vector3.one * 0.04f;
        }

        /// <summary>Shows a short message under the score.</summary>
        public void Note(string text, float seconds = 1.6f) { note = text; noteTime = seconds; }

        public void MoveGloves(bool visible, PilotControls c)
        {
            MoveGlove(gloveL, visible, c.Left);
            MoveGlove(gloveR, visible, c.Right);
        }

        static void MoveGlove(Transform t, bool visible, PilotControls.Hand h)
        {
            visible = visible && h.Tracked;
            t.gameObject.SetActive(visible);
            if (!visible) return;
            t.localPosition = h.Position;
            t.localRotation = h.Rotation;
        }

        /// <summary>True on the frame a hand pushes the big button down. It must lift off before it works again.</summary>
        public bool BombSlapped()
        {
            bool touching = Touching(gloveL) || Touching(gloveR);
            bombPress = Mathf.MoveTowards(bombPress, touching ? 1f : 0f, Time.deltaTime * 9f);
            bombCap.localPosition = Models.BombButton + Vector3.down * (0.025f * bombPress);
            if (!touching) { if (bombPress <= 0f) bombArmed = true; return false; }
            if (!bombArmed) return false;
            bombArmed = false;
            return true;
        }

        bool Touching(Transform glove)
        {
            if (!glove.gameObject.activeSelf) return false;
            Vector3 d = ship.InverseTransformPoint(glove.position) - Models.BombButton;
            return new Vector2(d.x, d.z).magnitude < 0.085f && d.y < 0.05f && d.y > -0.1f;
        }

        public void Draw(PilotInput input, bool handReady, string bigText, string smallText, Vector3 eye)
        {
            bool on = Time.time * Blink % 1f < 0.6f;
            bool playing = sim.Phase == Phase.Playing || sim.Phase == Phase.WaveClear;

            score.Set(sim.Wave == 0 ? "" : sim.Score.ToString("0000000"));
            left.Set(sim.Wave == 0 ? "" : "SHIELD " + Bar(sim.Shields, Tuning.Shields) + "\nSHIPS  " + sim.Lives + "\nWAVE   " + sim.Wave);
            right.Set(sim.Wave == 0 ? "" : "BOMBS  " + sim.Bombs + "\nABOARD " + sim.Aboard + "/" + Tuning.Seats + "\nPEOPLE " + sim.HumansAlive);
            message.Set(bigText);
            hint.Set(smallText);

            noteTime -= Time.deltaTime;
            bool taken = false;
            foreach (Human h in sim.Humans) if (h.State == HumanState.Carried) taken = true;
            if (noteTime > 0f) warning.Set(note);
            else if (playing && sim.Shields == 1 && on) warning.Set("SHIELD LOW");
            else if (playing && taken && sim.Shields != 1) warning.Set(on ? "ABDUCTION" : "");
            else warning.Set("");

            DrawMarks(input, handReady && playing, playing, eye);
            DrawRadar(on);
        }

        static string Bar(int n, int max) { return new string('+', n) + new string('-', Mathf.Max(0, max - n)); }

        void DrawMarks(PilotInput input, bool handReady, bool visible, Vector3 eye)
        {
            aimMark.gameObject.SetActive(visible);
            hookMark.gameObject.SetActive(visible);
            if (!visible) return;

            Vector3 gun = sim.AimGun(sim.Ship.Pos, input.AimDir);
            Place(aimMark, sim.Ship.Pos + gun * 60f, eye, 0.016f, 0f);

            // The hand's mark is a square. When it can reach someone it snaps onto them, grows and turns.
            Human target = handReady ? sim.FindHookTarget(input.HookDir) : null;
            Vector3 dir = input.HookDir.sqrMagnitude < 0.01f ? sim.Ship.Nose : input.HookDir.normalized;
            Vector3 at = target != null ? target.Pos + target.Pos.normalized * 2f : sim.Ship.Pos + dir * 50f;
            Place(hookMark, at, eye, target != null ? 0.05f : 0.022f, target != null ? Time.time * 120f : 45f);
            block.SetColor("_Color", target != null ? Settings.Palette.Warning : Look.Alpha(Settings.Palette.Text, handReady ? 0.6f : 0.15f));
            hookMarkRenderer.SetPropertyBlock(block);
        }

        /// <summary>Faces the pilot and keeps the same apparent size at any distance.</summary>
        void Place(Transform t, Vector3 at, Vector3 eye, float size, float spin)
        {
            Vector3 d = at - eye;
            t.position = at;
            t.rotation = Quaternion.LookRotation(d, sim.Ship.Roof) * Quaternion.Euler(0f, 0f, spin);
            t.localScale = Vector3.one * (d.magnitude * size);
        }

        void DrawRadar(bool on)
        {
            for (int i = 0; i < used.Length; i++) used[i] = 0;
            // The globe turns under a ship that is always on top, pointing away from you.

            foreach (CaveMouth m in sim.Planet.Mouths) Blip(Icon.Gate, m.Dir * PlanetShape.Radius, 0.009f);
            foreach (Human h in sim.Humans)
            {
                if (h.State == HumanState.Aboard || !h.Alive) continue;
                bool danger = h.State == HumanState.Carried || h.State == HumanState.Falling;
                if (danger && !on) continue;
                Blip(Icon.Human, h.Pos, danger ? 0.013f : 0.007f);
            }
            foreach (Enemy e in sim.Enemies)
            {
                bool carrying = e.State == EnemyState.Carry;
                Blip(e.Kind == EnemyKind.Lander ? Icon.Lander : Icon.Mutant, e.Pos, carrying && on ? 0.014f : 0.0095f);
            }

            for (int i = 0; i < used.Length; i++)
                for (int j = 0; j < icons[i].Count; j++) icons[i][j].gameObject.SetActive(j < used[i]);
        }

        void Blip(Icon kind, Vector3 pos, float size)
        {
            int k = (int)kind;
            if (used[k] == icons[k].Count) icons[k].Add(Look.Thing(iconMeshes[k].name, radar, iconMeshes[k], iconMaterials[k]).transform);
            Transform t = icons[k][used[k]++];
            // Altitude is stretched so a climbing lander stands out clearly from the surface.
            float r = Models.RadarRadius * (0.72f + 0.28f * Mathf.Clamp01((pos.magnitude - PlanetShape.Radius) / Tuning.MutateAltitude));
            Vector3 d = Geo.RadarDirection(pos, sim.Ship.Right, sim.Ship.Up, sim.Ship.Heading);
            t.localPosition = d * r;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, d);
            t.localScale = Vector3.one * (size * Settings.IconScale);
        }
    }
}
