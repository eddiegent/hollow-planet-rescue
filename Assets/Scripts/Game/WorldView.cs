using System.Collections.Generic;
using HollowPlanet.Core;
using UnityEngine;

namespace HollowPlanet.Game
{
    /// <summary>Draws the planet, everything on it, and the effects.</summary>
    public class WorldView
    {
        /// <summary>Keeps one object per id and recycles the ones that are gone.</summary>
        class Pool
        {
            readonly Transform root;
            readonly Mesh mesh;
            readonly Material material;
            readonly Dictionary<int, GameObject> live = new Dictionary<int, GameObject>();
            readonly Stack<GameObject> spare = new Stack<GameObject>();
            readonly HashSet<int> seen = new HashSet<int>();
            readonly List<int> gone = new List<int>();

            public Pool(Transform root, Mesh mesh, Material material) { this.root = root; this.mesh = mesh; this.material = material; }

            public void Begin() { seen.Clear(); }

            public Transform Get(int id)
            {
                seen.Add(id);
                GameObject go;
                if (!live.TryGetValue(id, out go))
                {
                    go = spare.Count > 0 ? spare.Pop() : Look.Thing(mesh.name, root, mesh, material);
                    go.SetActive(true);
                    live[id] = go;
                }
                return go.transform;
            }

            public void End()
            {
                gone.Clear();
                foreach (int id in live.Keys) if (!seen.Contains(id)) gone.Add(id);
                foreach (int id in gone) { live[id].SetActive(false); spare.Push(live[id]); live.Remove(id); }
            }
        }

        readonly GameSim sim;
        readonly Look look;
        readonly Pool humans, landers, mutants, lasers, enemyShots;
        readonly Transform handOpen, handClosed, rope, shockwave, stars;
        readonly ParticleSystem sparks;
        MaterialPropertyBlock block = new MaterialPropertyBlock();

        public WorldView(GameSim sim, Look look, Transform root)
        {
            this.sim = sim; this.look = look;
            foreach (MeshData part in Models.Planet(sim.Planet, 5)) Look.Thing("Ground", root, Look.ToMesh(part, "Ground"), look.Ground);
            Look.Thing("Crystals", root, Look.ToMesh(Models.Crystals(sim.Planet, 7), "Crystals"), look.Crystal);
            foreach (CaveMouth m in sim.Planet.Mouths)
            {
                Transform gate = Look.Thing("Cave gate", root, Look.ToMesh(Models.Gate(m.FloorRadius * 0.9f), "Gate"), look.Gate).transform;
                gate.position = m.Dir * (PlanetShape.Radius - m.Depth);
                gate.rotation = Quaternion.FromToRotation(Vector3.up, m.Dir);
            }

            humans = new Pool(root, Look.ToMesh(Models.Human(), "Human"), look.Human);
            landers = new Pool(root, Look.ToMesh(Models.Lander(), "Lander"), look.Lander);
            mutants = new Pool(root, Look.ToMesh(Models.Mutant(), "Mutant"), look.Mutant);
            lasers = new Pool(root, Look.ToMesh(Models.Laser(), "Laser"), look.Laser);
            enemyShots = new Pool(root, Look.ToMesh(Models.EnemyShot(), "Enemy shot"), look.EnemyShot);

            handOpen = Look.Thing("Hand open", root, Look.ToMesh(Models.Hand(true), "Hand open"), look.Hand).transform;
            handClosed = Look.Thing("Hand closed", root, Look.ToMesh(Models.Hand(false), "Hand closed"), look.Hand).transform;
            var cable = new MeshData();
            cable.Box(Vector3.forward * 0.5f, 1f, 1f, 1f, Color.white);
            rope = Look.Thing("Cable", root, Look.ToMesh(cable, "Cable"), look.Rope).transform;
            shockwave = Look.Thing("Shockwave", root, Look.ToMesh(Models.Ball(3), "Shockwave"), look.Shockwave).transform;
            stars = Look.Thing("Stars", root, Look.ToMesh(Models.Stars(11), "Stars"), look.Stars).transform;
            sparks = MakeSparks(root);
        }

        public void Draw(Vector3 cameraPos)
        {
            stars.position = cameraPos;
            float t = Time.time;

            humans.Begin();
            foreach (Human h in sim.Humans)
            {
                if (h.State == HumanState.Aboard || !h.Alive) continue;
                Transform tr = humans.Get(h.Id);
                Vector3 up = h.Pos.normalized;
                Quaternion q = Quaternion.LookRotation(Geo.Tangent(h.Heading, up), up);
                // Walkers waddle, anyone in the air flails.
                bool air = h.State != HumanState.Walking;
                q *= Quaternion.Euler(air ? Mathf.Sin(t * 9f + h.Id) * 25f : 0f, 0f, Mathf.Sin(t * (air ? 11f : 6f) + h.Id) * (air ? 30f : 7f));
                tr.SetPositionAndRotation(h.Pos, q);
            }
            humans.End();

            landers.Begin(); mutants.Begin();
            foreach (Enemy e in sim.Enemies)
            {
                Vector3 up = e.Pos.normalized;
                if (e.Kind == EnemyKind.Lander)
                {
                    float spin = t * (e.State == EnemyState.Hunt ? 400f : 70f) + e.Seed * 40f;
                    landers.Get(e.Id).SetPositionAndRotation(e.Pos, Quaternion.AngleAxis(spin, up) * Quaternion.FromToRotation(Vector3.up, up));
                }
                else
                {
                    Transform tr = mutants.Get(e.Id);
                    tr.SetPositionAndRotation(e.Pos, Quaternion.Euler(t * 210f + e.Seed * 30f, t * 160f, 0f));
                    tr.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t * 12f + e.Seed));
                }
            }
            landers.End(); mutants.End();

            lasers.Begin(); enemyShots.Begin();
            foreach (Shot s in sim.Shots)
            {
                if (s.Friendly) lasers.Get(s.Id).SetPositionAndRotation(s.Pos, Quaternion.LookRotation(s.Velocity));
                else enemyShots.Get(s.Id).SetPositionAndRotation(s.Pos, Quaternion.Euler(t * 300f, t * 220f, s.Id * 50f));
            }
            lasers.End(); enemyShots.End();

            DrawHook();
            DrawShockwave();
        }

        void DrawHook()
        {
            Hook k = sim.Hook;
            bool on = k.State != HookState.Idle;
            handOpen.gameObject.SetActive(on && k.Held == null);
            handClosed.gameObject.SetActive(on && k.Held != null);
            rope.gameObject.SetActive(on);
            if (!on) return;
            Vector3 from = sim.Ship.Pos - sim.Ship.Roof * 1.4f, along = k.Pos - from;
            if (along.sqrMagnitude < 0.01f) along = sim.Ship.Nose;
            Quaternion q = Quaternion.LookRotation(along, sim.Ship.Roof);
            handOpen.SetPositionAndRotation(k.Pos, q);
            handClosed.SetPositionAndRotation(k.Pos, q);
            rope.SetPositionAndRotation(from, q);
            rope.localScale = new Vector3(0.07f, 0.07f, along.magnitude);
        }

        void DrawShockwave()
        {
            shockwave.gameObject.SetActive(sim.Blast.Active);
            if (!sim.Blast.Active) return;
            shockwave.position = sim.Blast.Center;
            shockwave.localScale = Vector3.one * sim.Blast.Radius;
            block.SetColor("_Color", Look.Alpha(Settings.Palette.Bomb, 0.9f * (1f - sim.Blast.Radius / Tuning.BombRange)));
            shockwave.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }

        public void Burst(Vector3 pos, Color colour, int count, float speed, float size)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = pos;
                p.velocity = Random.onUnitSphere * (speed * Random.Range(0.3f, 1f));
                p.startSize = size * Random.Range(0.5f, 1.2f);
                p.startLifetime = Random.Range(0.5f, 1.3f);
                p.startColor = i % 3 == 0 ? Color.white : colour;
                sparks.Emit(p, 1);
            }
        }

        /// <summary>Sparks that rush inwards: something is arriving.</summary>
        public void Implode(Vector3 pos, Color colour)
        {
            var p = new ParticleSystem.EmitParams { startColor = colour, startLifetime = 0.7f, startSize = 1.6f };
            for (int i = 0; i < 40; i++)
            {
                Vector3 d = Random.onUnitSphere;
                p.position = pos + d * 26f;
                p.velocity = d * -37f;
                sparks.Emit(p, 1);
            }
        }

        ParticleSystem MakeSparks(Transform root)
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3000;
            main.playOnAwake = false;
            main.startSpeed = 0f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 1000f;
            drag.drag = 1.1f;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = look.Spark;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            r.lengthScale = 1.5f;
            ps.Play();
            return ps;
        }
    }
}
