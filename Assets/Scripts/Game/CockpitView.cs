using System.Collections.Generic;
using HollowPlanet.Core;
using UnityEngine;

namespace HollowPlanet.Game
{
    /// <summary>The inside of the ship: console, screens, aiming marks, the bomb button and your hands.</summary>
    public class CockpitView
    {
        public readonly Instruments Instruments = new Instruments();

        readonly GameSim sim;
        readonly Look look;
        readonly Lighting lighting;
        readonly List<Transform> casters = new List<Transform>();
        readonly Targeting aim = new Targeting();
        readonly Transform ship, hud, bombCap, throttle, gloveL, gloveR;
        readonly Mesh console, screens, hudMesh;
        readonly Label score, message, hint, points;
        readonly Frame button, lever;
        float bombPress, pointsTime;
        bool bombArmed = true;

        public CockpitView(GameSim sim, Look look, Lighting lighting, Transform ship, Transform tracking)
        {
            this.sim = sim; this.look = look; this.lighting = lighting; this.ship = ship;
            Mesh shell = Look.ToMesh(Occlusion.Bake(Models.Cockpit(), 0.22f), "Cockpit");
            Look.Thing("Cockpit", ship, shell, look.Cockpit);
            console = new Mesh();
            Look.Thing("Console", ship, console, look.Console);
            screens = Look.Canvas("Screens");
            Look.Thing("Screens", ship, screens, look.Screens);
            hudMesh = Look.Canvas("Aiming marks");
            hud = Look.Thing("Aiming marks", ship, hudMesh, look.Hud).transform;

            button = Dashboard.Mount(Dashboard.ButtonSpot);
            lever = Dashboard.Mount(Dashboard.ThrottleSpot);
            bombCap = Look.Thing("Bomb button", ship, Look.ToMesh(Occlusion.Bake(Models.BombCap(), 0.03f), "Bomb button"), look.BombCap).transform;
            bombCap.localRotation = Quaternion.LookRotation(button.Z, button.Y);
            throttle = Look.Thing("Throttle", ship, Look.ToMesh(Occlusion.Bake(Models.Throttle(), 0.03f), "Throttle"), look.Cockpit).transform;
            throttle.localPosition = lever.O;

            score = new Label("Score", ship, new Vector3(0f, 0.405f, 1.0f), 0.045f, look.Text, true, -20f);
            points = new Label("Points", ship, new Vector3(0f, 0.325f, 1.0f), 0.032f, look.Text, true, -20f);
            message = new Label("Message", ship, new Vector3(0f, 0.32f, 2.6f), 0.13f, look.Text, true);
            hint = new Label("Hint", ship, new Vector3(0f, -0.05f, 2.6f), 0.06f, look.Text, true);

            gloveL = Look.Thing("Left glove", tracking, Look.ToMesh(Occlusion.Bake(Models.Hand(true), 0.5f), "Left glove"), look.Hand).transform;
            gloveR = Look.Thing("Right glove", tracking, Look.ToMesh(Occlusion.Bake(Models.Hand(false), 0.5f), "Right glove"), look.Hand).transform;
            gloveL.localScale = Vector3.one * 0.0405f;
            gloveR.localScale = new Vector3(-0.04f, 0.04f, 0.04f); // the hand is modelled as a left one
            foreach (Transform t in new[] { ship.Find("Cockpit"), bombCap, throttle, gloveL, gloveR }) casters.Add(t);
            Repaint();
        }

        /// <summary>Redraws the parts of the console that never move, after the palette changes.</summary>
        public void Repaint()
        {
            Instruments.DrawConsole(Settings.Palette);
            Look.ToMesh(Instruments.Console.Mesh, "Console", console);
        }

        /// <summary>Shows points under the score for a moment.</summary>
        public void Points(int value) { points.Set("+" + value); pointsTime = 1.6f; }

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
            bombCap.localPosition = button.O + button.Y * (0.015f - 0.018f * bombPress);
            if (!touching) { if (bombPress <= 0f) bombArmed = true; return false; }
            if (!bombArmed) return false;
            bombArmed = false;
            return true;
        }

        bool Touching(Transform glove)
        {
            if (!glove.gameObject.activeSelf) return false;
            Vector3 d = ship.InverseTransformPoint(glove.position) - button.O;
            float height = Vector3.Dot(d, button.Y);
            return (d - button.Y * height).magnitude < 0.085f && height < 0.08f && height > -0.08f;
        }

        public void Draw(PilotInput input, bool handReady, string bigText, string smallText, View view)
        {
            bool playing = sim.Phase == Phase.Playing || sim.Phase == Phase.WaveClear;
            Palette p = Settings.Palette;

            score.Set(sim.Wave == 0 ? "" : sim.Score.ToString("0000000"));
            message.Set(bigText);
            hint.Set(smallText);
            pointsTime -= Time.deltaTime;
            if (pointsTime <= 0f) points.Set("");

            aim.Update(sim, input.AimDir, view);
            Instruments.IconScale = Settings.IconScale;
            Instruments.DrawScreens(sim, aim, p, Time.time, Time.deltaTime);
            Look.ToMesh(Instruments.Screens.Mesh, "Screens", screens);

            bool marks = playing && smallText == "";
            hud.gameObject.SetActive(marks);
            if (marks)
            {
                hud.localPosition = ship.InverseTransformPoint(view.Eye);
                Instruments.DrawHud(sim, aim, input, handReady, view.Eye, p, Time.time);
                Look.ToMesh(Instruments.Hud.Mesh, "Aiming marks", hudMesh);
            }

            // The lever follows your speed, tipping about its foot.
            float speed = Mathf.Clamp(Vector3.Dot(sim.Ship.Velocity, sim.Ship.Nose) / Tuning.MaxSpeed, -0.3f, 1f);
            throttle.localRotation = Quaternion.LookRotation(lever.Z, lever.Y) * Quaternion.Euler(-28f + 56f * speed, 0f, 0f);
            foreach (Transform t in casters)
                if (t.gameObject.activeSelf) lighting.Casters.Add(new Lighting.Caster { At = t, Shape = t.GetComponent<MeshFilter>().sharedMesh, Reach = 0.1f });
        }
    }
}
