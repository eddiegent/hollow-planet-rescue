using System;
using System.Collections.Generic;
using HollowPlanet.Core;
using UnityEngine;

namespace HollowPlanet.Game
{
    /// <summary>Plays the generated effects, placed in 3D so you can hear where trouble is.</summary>
    public class AudioDirector
    {
        const int Voices = 20, Hums = 5;

        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly AudioSource[] hums = new AudioSource[Hums];
        readonly AudioSource cockpit, engine, alarm, wind;
        readonly AudioReverbFilter echo;
        readonly List<Enemy> nearest = new List<Enemy>();
        readonly GameSim sim;
        int next;
        float depth;

        public AudioDirector(GameSim sim, Transform root, Transform ship, GameObject ears)
        {
            this.sim = sim;
            foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
            {
                float[] data = SoundBank.Create(s);
                AudioClip clip = AudioClip.Create(s.ToString(), data.Length, 1, SoundBank.Rate, false);
                clip.SetData(data, 0);
                clips[s] = clip;
            }
            for (int i = 0; i < Voices; i++) voices[i] = Source("Voice", root, true);
            for (int i = 0; i < Hums; i++) { hums[i] = Source("Enemy hum", root, true); hums[i].loop = true; }
            cockpit = Source("Cockpit speaker", ship, false);
            engine = Source("Engine", ship, false);
            engine.clip = clips[Sfx.EngineLoop]; engine.loop = true; engine.volume = 0f; engine.Play();
            alarm = Source("Alarm", ship, false);
            alarm.clip = clips[Sfx.AlarmLoop]; alarm.loop = true; alarm.volume = 0.16f;
            wind = Source("Cave wind", ship, false);
            wind.clip = clips[Sfx.CaveLoop]; wind.loop = true; wind.volume = 0f;

            // Everything you hear gets an echo in the caves.
            echo = ears.AddComponent<AudioReverbFilter>();
            echo.reverbPreset = AudioReverbPreset.User;
            echo.decayTime = 2.6f; echo.decayHFRatio = 0.5f; echo.reflectionsLevel = -600f; echo.reflectionsDelay = 0.03f; echo.reverbLevel = -200f;
            echo.enabled = false;
        }

        static AudioSource Source(string name, Transform parent, bool spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = spatial ? 1f : 0f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = 22f; a.maxDistance = 500f;
            a.dopplerLevel = 0f; // the ship turns on the spot, which makes doppler sound wrong
            return a;
        }

        public void Cockpit(Sfx s, float volume = 0.6f)
        {
            cockpit.PlayOneShot(clips[s], volume);
        }

        public AudioSource At(Sfx s, Vector3 pos, float volume = 1f, float spread = 0.06f)
        {
            AudioSource a = voices[next];
            next = (next + 1) % Voices;
            a.Stop();
            a.transform.position = pos;
            a.clip = clips[s];
            a.volume = volume;
            a.pitch = 1f + UnityEngine.Random.Range(-spread, spread);
            a.Play();
            return a;
        }

        public void Handle(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Shoot: Cockpit(Sfx.Laser, 0.32f); break;
                case SimEventType.ShotHitGround: At(Sfx.HookMiss, e.Pos, 0.25f); break;
                case SimEventType.EnemyShoot: At(Sfx.EnemyShot, e.Pos, 0.8f); break;
                case SimEventType.EnemySpawn: At(Sfx.Warp, e.Pos, 0.7f); break;
                case SimEventType.EnemyKilled: At(e.Kind == EnemyKind.Lander ? Sfx.Explosion : Sfx.BigExplosion, e.Pos); break;
                case SimEventType.Abduct: Cockpit(Sfx.Abduct, 0.35f); At(Sfx.Scream, e.Pos); break;
                case SimEventType.HumanFalling: At(Sfx.Scream, e.Pos); break;
                case SimEventType.HumanDied: At(Sfx.Death, e.Pos); break;
                case SimEventType.HumanLanded: Cockpit(Sfx.Land, 0.5f); break;
                case SimEventType.Mutated: At(Sfx.Mutate, e.Pos); break;
                case SimEventType.PlanetLost: Cockpit(Sfx.BigExplosion, 0.9f); break;
                case SimEventType.HookLaunch: Cockpit(Sfx.HookOut, 0.55f); break;
                case SimEventType.HookGrab: Cockpit(Sfx.HookGrab, 0.7f); break;
                case SimEventType.HookMiss: Cockpit(Sfx.HookMiss, 0.4f); break;
                case SimEventType.HookFull: Cockpit(Sfx.HookFull, 0.5f); break;
                case SimEventType.Aboard: Cockpit(Sfx.Aboard, 0.6f); break;
                case SimEventType.DropOff: Cockpit(Sfx.DropOff, 0.6f); break;
                case SimEventType.Bomb: Cockpit(Sfx.Bomb, 1f); break;
                case SimEventType.BombEmpty: Cockpit(Sfx.Empty, 0.5f); break;
                case SimEventType.ShipHit: Cockpit(Sfx.Hit, 0.85f); break;
                case SimEventType.ShipDestroyed: Cockpit(Sfx.BigExplosion, 1f); break;
                case SimEventType.Flip: Cockpit(Sfx.Flip, 0.5f); break;
                case SimEventType.WaveStart: Cockpit(Sfx.WaveStart, 0.55f); break;
                case SimEventType.WaveClear: Cockpit(Sfx.WaveClear, 0.6f); break;
                case SimEventType.ExtraBomb:
                case SimEventType.ExtraLife: Cockpit(Sfx.Extra, 0.7f); break;
                case SimEventType.GameOver: Cockpit(Sfx.GameOver, 0.8f); break;
            }
        }

        public void Update(bool paused)
        {
            AudioListener.volume = Settings.Volume / 10f;
            AudioListener.pause = paused;
            if (paused) return;

            bool alive = sim.Phase != Phase.Dying && sim.Phase != Phase.GameOver;
            float speed = Mathf.Clamp01(sim.Ship.Velocity.magnitude / Tuning.MaxSpeed);
            engine.volume = Mathf.Lerp(engine.volume, alive ? 0.1f + 0.22f * speed : 0f, Time.deltaTime * 4f);
            engine.pitch = 0.7f + 0.9f * speed;

            depth = Mathf.MoveTowards(depth, sim.Planet.Depth(sim.Ship.Pos), Time.deltaTime * 1.5f);
            bool below = depth > 0.01f;
            if (below != wind.isPlaying) { if (below) wind.Play(); else wind.Stop(); }
            wind.volume = 0.3f * depth;
            if (echo.enabled != below) echo.enabled = below;
            if (below) echo.room = Mathf.Lerp(-4000f, -900f, depth);

            bool danger = sim.Phase == Phase.Playing && sim.Shields == 1;
            if (danger != alarm.isPlaying) { if (danger) alarm.Play(); else alarm.Stop(); }

            // Only the closest few enemies hum, so a big wave stays readable.
            nearest.Clear();
            nearest.AddRange(sim.Enemies);
            Vector3 me = sim.Ship.Pos;
            nearest.Sort((a, b) => (a.Pos - me).sqrMagnitude.CompareTo((b.Pos - me).sqrMagnitude));
            for (int i = 0; i < Hums; i++)
            {
                AudioSource a = hums[i];
                if (i >= nearest.Count) { a.Stop(); continue; }
                AudioClip want = clips[nearest[i].Kind == EnemyKind.Lander ? Sfx.LanderLoop : Sfx.MutantLoop];
                if (a.clip != want) { a.Stop(); a.clip = want; }
                a.volume = 0.5f;
                a.transform.position = nearest[i].Pos;
                if (!a.isPlaying) a.Play();
            }
        }
    }
}
