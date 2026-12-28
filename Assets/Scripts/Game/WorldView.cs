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

            readonly int layer;

            public Pool(Transform root, Mesh mesh, Material material, int layer = 0) { this.root = root; this.mesh = mesh; this.material = material; this.layer = layer; }

            public void Begin() { seen.Clear(); }

            /// <summary>Shows one of several shapes, for things that move their arms and legs.</summary>
            public Transform Get(int id, Mesh shape)
            {
                Transform t = Get(id);
                live[id].GetComponent<MeshFilter>().sharedMesh = shape;
                return t;
            }

            public bool Has(int id) { return live.ContainsKey(id); }

            public Transform Get(int id)
            {
                seen.Add(id);
                GameObject go;
                if (!live.TryGetValue(id, out go))
                {
                    go = spare.Count > 0 ? spare.Pop() : Look.Thing(mesh.name, root, mesh, material);
                    go.layer = layer;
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
        readonly Pool humans, landers, mutants, lasers, enemyShots, shadows;
        readonly Mesh[] walk = new Mesh[Models.StepFrames], flail = new Mesh[Models.StepFrames], walkFar = new Mesh[Models.StepFrames], flailFar = new Mesh[Models.StepFrames];
        readonly Mesh lander, landerFar, mutant, mutantFar;
        readonly Lighting lighting;
        readonly List<Lighting.Caster> bases = new List<Lighting.Caster>();
        readonly Transform handOpen, handClosed, rope, shockwave, stars;
        readonly ParticleSystem sparks;
        Transform deep;
        MaterialPropertyBlock block = new MaterialPropertyBlock();

        public WorldView(GameSim sim, Look look, Lighting lighting, Transform root)
        {
            this.sim = sim; this.look = look; this.lighting = lighting;
            foreach (MeshData part in Models.Planet(sim.Planet, 32)) Scenery("Ground", root, Look.ToMesh(part, "Ground"), look.Ground);
            Scenery("Rocks", root, Look.ToMesh(Models.Rocks(sim.Planet, 7), "Rocks"), look.Ground);
            BuildCaves(root);

            // Every step of a person has the same corners, so the shade in the gaps is only worked out once.
            const float gap = 0.45f;
            MeshData still = Occlusion.Bake(Models.Human(false, 0), gap), stillFar = Occlusion.Bake(Models.Human(false, 0, true), gap);
            for (int i = 0; i < Models.StepFrames; i++)
            {
                walk[i] = Look.ToMesh(Occlusion.Share(Models.Human(false, i), still, gap), "Person walking " + i);
                flail[i] = Look.ToMesh(Occlusion.Share(Models.Human(true, i), still, gap), "Person in the air " + i);
                walkFar[i] = Look.ToMesh(Occlusion.Share(Models.Human(false, i, true), stillFar, gap), "Far person walking " + i);
                flailFar[i] = Look.ToMesh(Occlusion.Share(Models.Human(true, i, true), stillFar, gap), "Far person in the air " + i);
            }
            lander = Look.ToMesh(Occlusion.Bake(Models.Lander(), 1.3f), "Lander"); landerFar = Look.ToMesh(Occlusion.Bake(Models.Lander(true), 1.3f), "Far lander");
            mutant = Look.ToMesh(Occlusion.Bake(Models.Mutant(), 0.9f), "Mutant"); mutantFar = Look.ToMesh(Occlusion.Bake(Models.Mutant(true), 0.9f), "Far mutant");
            humans = new Pool(root, walk[0], look.Human);
            shadows = new Pool(root, Look.ToMesh(Models.Shadow(), "Shadow"), look.Shadow);
            landers = new Pool(root, landerFar, look.Lander);
            mutants = new Pool(root, mutantFar, look.Mutant);
            lasers = new Pool(root, Look.ToMesh(Models.Laser(), "Laser"), look.Laser, Lighting.Scenery);
            enemyShots = new Pool(root, Look.ToMesh(Models.EnemyShot(), "Enemy shot"), look.EnemyShot, Lighting.Scenery);

            handOpen = Look.Thing("Hand open", root, Look.ToMesh(Occlusion.Bake(Models.Hand(true), 0.5f), "Hand open"), look.Hand).transform;
            handClosed = Look.Thing("Hand closed", root, Look.ToMesh(Occlusion.Bake(Models.Hand(false), 0.5f), "Hand closed"), look.Hand).transform;
            var cable = new Solid();
            cable.Box(Vector3.forward * 0.5f, 1f, 1f, 1f, Color.white);
            rope = Look.Thing("Cable", root, Look.ToMesh(cable.Mesh, "Cable"), look.Rope).transform;
            shockwave = Scenery("Shockwave", root, Look.ToMesh(Models.Ball(3), "Shockwave"), look.Shockwave).transform;
            stars = Scenery("Stars", root, Look.ToMesh(Models.Stars(11), "Stars"), look.Stars).transform;
            sparks = MakeSparks(root);
        }

        /// <summary>A thing that shows up in reflections.</summary>
        static GameObject Scenery(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject go = Look.Thing(name, parent, mesh, material);
            go.layer = Lighting.Scenery;
            return go;
        }

        void BuildCaves(Transform root)
        {
            deep = new GameObject("Caves").transform;
            deep.SetParent(root, false);
            foreach (MeshData part in CaveWalls.Build(sim.Planet)) Scenery("Cave wall", CaveWalls.NearSurface(part) ? root : deep, Look.ToMesh(part, "Cave wall"), look.Ground);
            Scenery("Cave lights", root, Look.ToMesh(Models.CaveLights(sim.Planet), "Cave lights"), look.Base);
            Scenery("Cave bands", deep, Look.ToMesh(Models.CaveBands(sim.Planet), "Cave bands"), look.Bands);

            Cave cave = sim.Planet.Cave;
            Mesh shelter = Look.ToMesh(Occlusion.Bake(Models.Shelter(Cave.ShelterRadius), 3f), "Shelter");
            foreach (Hall h in cave.Halls)
            {
                if (!h.HasBase) continue;
                Mesh plate = Look.ToMesh(Occlusion.Bake(Models.Pad(Cave.PadRadius, h.Floor), 3f), "Landing pad");
                Transform pad = Scenery("Landing pad", deep, plate, look.Base).transform;
                bases.Add(new Lighting.Caster { At = pad, Shape = plate, Reach = Cave.PadRadius * 1.15f });
                pad.SetPositionAndRotation(h.Pad, Quaternion.LookRotation(h.Along, h.Dir));
            }
            foreach (Vector3 at in cave.Shelters)
            {
                // The doors face the landing pad.
                Vector3 up = at.normalized, pad = Vector3.Dot(up, cave.Halls[0].Dir) > Vector3.Dot(up, cave.Halls[1].Dir) ? cave.Halls[0].Dir : cave.Halls[1].Dir;
                Transform t = Scenery("Shelter", deep, shelter, look.Base).transform;
                t.SetPositionAndRotation(at, Quaternion.LookRotation(Geo.Tangent(pad, up), up));
                bases.Add(new Lighting.Caster { At = t, Shape = shelter, Reach = Cave.ShelterRadius * 1.6f });
            }
        }

        public void Draw(Vector3 cameraPos)
        {
            stars.position = cameraPos;
            // The deep parts cannot be seen from outside, so they are only drawn when you are in or near a crater.
            bool near = sim.Planet.Underground(sim.Ship.Pos) || CaveWalls.FromMouth(sim.Planet, sim.Ship.Pos) < 150f;
            if (deep.gameObject.activeSelf != near) deep.gameObject.SetActive(near);
            if (near) lighting.Casters.AddRange(bases);
            float t = Time.time;

            humans.Begin(); shadows.Begin();
            foreach (Human h in sim.Humans)
            {
                if (h.State == HumanState.Aboard || !h.Alive) continue;
                bool air = h.State != HumanState.Walking;
                int frame = (int)((t * (air || (h.Home >= 0 && h.Trail < Human.Arrived) ? 1.6f : 0.95f) + h.Id * 0.37f) * Models.StepFrames) % Models.StepFrames;
                bool close = (h.Pos - cameraPos).magnitude < 34f;
                Mesh shape = close ? (air ? flail[frame] : walk[frame]) : (air ? flailFar[frame] : walkFar[frame]);
                Transform tr = humans.Get(h.Id, shape);
                Vector3 up = h.Pos.normalized;
                Quaternion q = Quaternion.LookRotation(Geo.Tangent(h.Heading, up), up);
                if (h.State == HumanState.Falling) q *= Quaternion.Euler(Mathf.Sin(t * 2.1f + h.Id) * 35f, 0f, Mathf.Sin(t * 2.7f + h.Id) * 30f);
                tr.SetPositionAndRotation(h.Pos, q);
                lighting.Casters.Add(new Lighting.Caster { At = tr, Shape = shape, Reach = 3.9f });
                Shade(h.Id, h.Pos, 1.7f);
            }
            humans.End();

            float follow = 1f - Mathf.Exp(-5f * Time.deltaTime);
            landers.Begin(); mutants.Begin();
            foreach (Enemy e in sim.Enemies)
            {
                Vector3 up = e.Pos.normalized, ahead = Geo.Tangent(e.Velocity, up);
                float wave = t + e.Seed;
                Pool pool = e.Kind == EnemyKind.Lander ? landers : mutants;
                bool isNew = !pool.Has(e.Id);
                bool close = (e.Pos - cameraPos).magnitude < 65f;
                Mesh shape = e.Kind == EnemyKind.Lander ? (close ? lander : landerFar) : (close ? mutant : mutantFar);
                Transform tr = pool.Get(e.Id, shape);
                Quaternion want;
                if (e.Kind == EnemyKind.Lander)
                {
                    // Leans into its flight. Turns slowly while climbing with someone.
                    float level = Vector3.Dot(e.Velocity, ahead);
                    if (level < 3f) ahead = Geo.Rotate(Geo.AnyTangent(up), up, wave * 25f % 360f);
                    want = Quaternion.LookRotation(ahead, up) * Quaternion.Euler(Mathf.Min(level, 30f) * 0.7f + Mathf.Sin(wave * 1.3f) * 3f, 0f, Mathf.Sin(wave * 1.9f) * 5f);
                }
                else
                {
                    // Nose along its path, rolling as it weaves.
                    Vector3 nose = e.Velocity.sqrMagnitude > 1f ? e.Velocity.normalized : ahead;
                    if (Mathf.Abs(Vector3.Dot(nose, up)) > 0.95f) nose = ahead;
                    want = Quaternion.LookRotation(nose, up) * Quaternion.Euler(0f, 0f, Mathf.Sin(wave * 2.3f) * 50f);
                }
                tr.SetPositionAndRotation(e.Pos, isNew ? want : Quaternion.Slerp(tr.rotation, want, follow));
                lighting.Casters.Add(new Lighting.Caster { At = tr, Shape = shape, Reach = 5.3f });
                Shade(e.Id, e.Pos, 4f);
            }
            landers.End(); mutants.End(); shadows.End();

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

        /// <summary>A soft shadow straight below. It shows how high things are.</summary>
        void Shade(int id, Vector3 pos, float size)
        {
            PlanetShape planet = sim.Planet;
            float height = planet.Clearance(pos);
            Vector3 up = pos.normalized, floor, normal;
            if (height < -1f || (height < 70f && planet.OverHole(up)))
            {
                floor = planet.Floor(pos);
                height = pos.magnitude - floor.magnitude;
                if (height > 70f) return;
                normal = planet.Away(floor);
            }
            else
            {
                if (height > 70f) return;
                floor = planet.Ground(up); normal = planet.Normal(up);
            }
            Transform s = shadows.Get(id);
            s.SetPositionAndRotation(floor + normal * 0.25f, Quaternion.FromToRotation(Vector3.up, normal));
            s.localScale = Vector3.one * (size * (1f - height / 110f));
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
