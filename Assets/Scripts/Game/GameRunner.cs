using HollowPlanet.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace HollowPlanet.Game
{
    /// <summary>
    /// Starts the game in whatever scene is open and ties everything together:
    /// read controls, step the rules, then draw and play sound.
    /// </summary>
    public class GameRunner : MonoBehaviour
    {
        GameSim sim;
        Look look;
        Lighting lighting;
        PilotControls controls;
        WorldView world;
        CockpitView cockpit;
        AudioDirector sound;
        PauseMenu menu;
        Camera cam;
        Transform ship, tracking;
        Renderer comfort;
        bool headset, centred;
        float vignette, fade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { new GameObject("Hollow Planet Rescue").AddComponent<GameRunner>(); }

        void Awake()
        {
            foreach (Camera other in Camera.allCameras) other.gameObject.SetActive(false);

            sim = new GameSim(System.Environment.TickCount);
            look = new Look();
            controls = new PilotControls();

            var worldRoot = new GameObject("World").transform;
            ship = new GameObject("Ship").transform;
            tracking = new GameObject("Tracking space").transform;
            tracking.SetParent(ship, false);

            var eye = new GameObject("Pilot camera");
            eye.transform.SetParent(tracking, false);
            eye.AddComponent<AudioListener>();
            cam = eye.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            cam.fieldOfView = 72f;
            cam.allowHDR = false;

            lighting = new Lighting(worldRoot);
            world = new WorldView(sim, look, lighting, worldRoot);
            cockpit = new CockpitView(sim, look, lighting, ship, tracking);
            sound = new AudioDirector(sim, worldRoot, ship, eye);
            menu = new PauseMenu(() => centred = false);

            var c = Look.Thing("Comfort shade", eye.transform, Look.ToMesh(Models.Ball(3), "Comfort shade"), look.Comfort);
            c.transform.localScale = Vector3.one * 0.12f;
            comfort = c.GetComponent<Renderer>();

            Settings.Changed += ApplySettings;
            ApplySettings();
        }

        void OnDestroy()
        {
            Settings.Changed -= ApplySettings;
            controls.Dispose();
            lighting.Dispose();
            Cursor.lockState = CursorLockMode.None;
        }

        void ApplySettings()
        {
            look.Apply();
            lighting.Apply();
            cockpit.Repaint();
            cam.backgroundColor = Settings.Palette.Space;
        }

        void OnApplicationPause(bool paused) { if (paused && menu != null && InGame) menu.Open = true; }

        bool InGame { get { return sim.Phase != Phase.Title && sim.Phase != Phase.GameOver; } }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            UpdateHeadset();
            if (controls.RecentrePressed) centred = false;
            if (controls.PausePressed) menu.Open = !menu.Open;

            PilotInput input = controls.Read(headset, dt);
            if (headset)
            {
                input.AimDir = Pointing(controls.Right);
                input.HookDir = Pointing(controls.Left);
            }
            cockpit.MoveGloves(headset, controls);
            bool slapped = cockpit.BombSlapped();
            input.Bomb |= slapped;

            if (menu.Open)
            {
                if (menu.Update(controls.MenuMove(dt), controls.ConfirmPressed)) sound.Cockpit(Sfx.Click);
            }
            else
            {
                if (!InGame && (sim.Phase == Phase.Title || sim.PhaseTime > 1.5f) && controls.ConfirmPressed)
                {
                    sim.StartGame();
                    // StartGame's events are read here because Step clears the list.
                    foreach (SimEvent e in sim.Events) React(e);
                    input.Fire = false; input.Flip = false;
                }
                sim.Step(input, dt);
                foreach (SimEvent e in sim.Events) React(e);
            }

            ship.SetPositionAndRotation(sim.Ship.Pos, Quaternion.LookRotation(sim.Ship.Nose, sim.Ship.Roof));
            world.Draw(cam.transform.position);
            cockpit.Draw(input, sim.Hook.State == HookState.Idle && sim.Aboard < Tuning.Seats, BigText(), SmallText(), Sight());
            lighting.Draw(cam.transform.position, ship.position);
            sound.Update(menu.Open);
            UpdateComfort(dt);
        }

        /// <summary>What the player can see. A headset shows more at the edges, but you barely notice things there.</summary>
        View Sight()
        {
            Transform t = cam.transform;
            float half = headset ? 0.9f : Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            if (OneEye)
            {
                // A single eye sees less on the side of the nose, so ask the headset how much.
                Matrix4x4 lens = cam.GetStereoProjectionMatrix(Settings.Eyes == 1 ? Camera.StereoscopicEye.Left : Camera.StereoscopicEye.Right);
                float inside = lens.m00 > 0.01f ? (1f - Mathf.Abs(lens.m02)) / lens.m00 : half;
                return new View { Eye = t.position + t.right * EyeOffset, Forward = t.forward, Right = t.right, Up = t.up, Height = half, Width = Mathf.Clamp(inside, 0.5f, half) };
            }
            return new View { Eye = t.position, Forward = t.forward, Right = t.right, Up = t.up, Height = half, Width = headset ? 0.9f : half * cam.aspect };
        }

        bool OneEye { get { return headset && Settings.Eyes != 0; } }

        /// <summary>Metres from the middle of the head to the eye in use. To the right is positive.</summary>
        float EyeOffset
        {
            get
            {
                if (!OneEye) return 0f;
                Vector3 l = cam.GetStereoViewMatrix(Camera.StereoscopicEye.Left).inverse.GetColumn(3), r = cam.GetStereoViewMatrix(Camera.StereoscopicEye.Right).inverse.GetColumn(3);
                float apart = (r - l).magnitude;
                // Before the first picture the headset may not know yet.
                if (apart < 0.05f || apart > 0.08f) apart = 0.063f;
                return Settings.Eyes == 1 ? -apart * 0.5f : apart * 0.5f;
            }
        }

        Vector3 Pointing(PilotControls.Hand hand)
        {
            return hand.Tracked ? tracking.TransformDirection(hand.Rotation * Vector3.forward) : Vector3.zero;
        }

        // ------------------------------------------------------------------ headset

        void UpdateHeadset()
        {
            bool now = XRSettings.isDeviceActive;
            if (now != headset)
            {
                headset = now;
                centred = false;
                if (now && cam.GetComponent<TrackedPoseDriver>() == null)
                {
                    var driver = cam.gameObject.AddComponent<TrackedPoseDriver>();
                    driver.positionInput = new InputActionProperty(controls.HeadPos);
                    driver.rotationInput = new InputActionProperty(controls.HeadRot);
                }
            }
            if (!headset)
            {
                bool lockMouse = !menu.Open && Application.isFocused;
                Cursor.lockState = lockMouse ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !lockMouse;
                // Look slightly down, so the whole dashboard is on screen.
                cam.transform.localRotation = Quaternion.Euler(6.5f, 0f, 0f);
                return;
            }
            if (centred) return;
            // Put the pilot's eyes at the middle of the cockpit, facing the nose, wherever they sit or stand.
            Vector3 head = controls.HeadPos.ReadValue<Vector3>();
            Quaternion rot = controls.HeadRot.ReadValue<Quaternion>();
            if (head == Vector3.zero) return;
            Vector3 flat = Vector3.ProjectOnPlane(rot * Vector3.forward, Vector3.up);
            if (flat.sqrMagnitude < 0.05f) return;
            Quaternion yaw = Quaternion.Inverse(Quaternion.LookRotation(flat, Vector3.up));
            tracking.localRotation = yaw;
            // With one eye in use, that eye goes in the middle, so the aiming marks and the console line up for it.
            tracking.localPosition = -(yaw * (head + rot * (Vector3.right * EyeOffset)));
            centred = true;
        }

        void UpdateComfort(float dt)
        {
            float speed = sim.Ship.Velocity.magnitude / Tuning.MaxSpeed;
            float want = headset ? Settings.Vignette / 3f * Mathf.Clamp01(sim.Ship.Turning * 1.1f + speed * 0.25f) : 0f;
            if (menu.Open || sim.Phase == Phase.Title) want = 0f;
            vignette = Mathf.MoveTowards(vignette, want, dt * 3f);

            fade = Mathf.MoveTowards(fade, 0f, dt * 4f);
            float black = fade;
            if (sim.Phase == Phase.Dying) black = Mathf.Max(black, Mathf.Clamp01(sim.PhaseTime - Tuning.DyingTime + 1f));
            comfort.enabled = vignette > 0.01f || black > 0.01f;
            look.Comfort.SetFloat("_Vignette", vignette);
            look.Comfort.SetFloat("_Fade", black);
        }

        // ------------------------------------------------------------------ reactions

        void React(SimEvent e)
        {
            sound.Handle(e);
            Palette p = Settings.Palette;
            switch (e.Type)
            {
                case SimEventType.Shoot: controls.Right.Buzz(0.25f, 0.03f); break;
                case SimEventType.ShotHitGround: world.Burst(e.Pos, p.Laser, 6, 14f, 0.7f); break;
                case SimEventType.EnemySpawn: world.Implode(e.Pos, p.LanderEdge); break;
                case SimEventType.EnemyKilled: world.Burst(e.Pos, e.Kind == EnemyKind.Lander ? p.Lander : p.Mutant, 90, 45f, 1.8f); break;
                case SimEventType.Mutated: world.Burst(e.Pos, p.Mutant, 60, 25f, 1.4f); break;
                case SimEventType.HumanDied: world.Burst(e.Pos, p.HumanEdge, 30, 14f, 0.9f); break;
                case SimEventType.HumanLanded: cockpit.Points(e.Value); break;
                case SimEventType.HookLaunch: controls.Left.Buzz(0.5f, 0.08f); break;
                case SimEventType.HookGrab: controls.Left.Buzz(1f, 0.25f); world.Burst(e.Pos, p.HumanEdge, 24, 12f, 0.8f); cockpit.Points(e.Value); break;
                case SimEventType.HookFull: cockpit.Instruments.FlashSeats(); break;
                case SimEventType.Aboard: controls.Left.Buzz(0.4f, 0.1f); break;
                case SimEventType.DropOff: world.Burst(e.Pos, p.HumanEdge, 20, 9f, 0.8f); cockpit.Points(e.Value); break;
                case SimEventType.Bomb: Buzz(1f, 0.6f); break;
                case SimEventType.BombEmpty: cockpit.Instruments.FlashBombs(); break;
                case SimEventType.ShipHit: Buzz(0.9f, 0.25f); break;
                case SimEventType.ShipDestroyed: Buzz(1f, 0.8f); world.Burst(e.Pos + sim.Ship.Nose * 9f, p.Warning, 260, 40f, 1.6f); break;
                case SimEventType.Respawn: fade = 1f; break;
                case SimEventType.Flip: if (headset) fade = 0.85f; break;
                case SimEventType.GameOver:
                    fade = 1f;
                    if (sim.Score > Settings.HighScore) { Settings.HighScore = sim.Score; Settings.Save(); }
                    break;
            }
        }

        void Buzz(float strength, float seconds) { controls.Left.Buzz(strength, seconds); controls.Right.Buzz(strength, seconds); }

        // ------------------------------------------------------------------ words

        string BigText()
        {
            if (menu.Open) return "";
            switch (sim.Phase)
            {
                case Phase.Title: return "HOLLOW PLANET\nRESCUE";
                case Phase.GameOver: return "GAME OVER";
                case Phase.WaveClear: return "WAVE " + sim.Wave + " CLEAR";
                case Phase.Playing: return sim.PhaseTime < 2f && sim.EnemiesLeft > 0 && sim.Invulnerable <= 0f ? "WAVE " + sim.Wave : "";
                default: return "";
            }
        }

        string SmallText()
        {
            if (menu.Open) return menu.Text();
            string start = headset ? "RIGHT TRIGGER TO START" : "CLICK TO START";
            switch (sim.Phase)
            {
                case Phase.Title: return "\n\n\n" + start + "\nBEST " + Settings.HighScore;
                case Phase.GameOver: return "SCORE " + sim.Score + "\nBEST " + Settings.HighScore + "\n" + start;
                case Phase.WaveClear: return sim.HumansAlive + " PEOPLE SAFE. BONUS " + sim.WaveBonus;
                default: return "";
            }
        }
    }
}
