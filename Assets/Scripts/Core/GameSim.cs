using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// The whole game without graphics or sound: rules, movement, enemies and score.
    /// Call Step once per frame, then read the lists and Events to draw and play sounds.
    /// </summary>
    public class GameSim
    {
        public readonly PlanetShape Planet;
        public readonly Ship Ship = new Ship();
        public readonly Hook Hook = new Hook();
        public readonly Blast Blast = new Blast();
        public readonly List<Human> Humans = new List<Human>();
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<SimEvent> Events = new List<SimEvent>();

        public Phase Phase { get; private set; }
        public int Score { get; private set; }
        public int Wave { get; private set; }
        public int Lives { get; private set; }
        public int Shields { get; private set; }
        public int Bombs { get; private set; }
        public int Aboard { get; private set; }
        public int WaveBonus { get; private set; }
        public float PhaseTime { get; private set; }
        public float Invulnerable { get; private set; }
        public float Clock { get; private set; }
        public int EnemiesLeft { get { return Enemies.Count + toSpawn; } }

        readonly System.Random rng;
        int nextId = 1, toSpawn, nextBombAt, nextLifeAt;
        float spawnTimer, fireTimer, dropTimer;
        bool planetLost;

        public GameSim(int seed)
        {
            rng = new System.Random(seed);
            Planet = new PlanetShape(seed);
            Phase = Phase.Title;
            FillHumans();
            PlaceShip(new Vector3(0.45f, 0.75f, 0.6f).normalized);
        }

        public int HumansAlive
        {
            get { int n = 0; foreach (Human h in Humans) if (h.Alive) n++; return n; }
        }

        public void StartGame()
        {
            Events.Clear();
            Score = 0; Wave = 0; Lives = Tuning.Lives; Bombs = Tuning.Bombs; Aboard = 0;
            nextBombAt = Tuning.BombEvery; nextLifeAt = Tuning.LifeEvery;
            Humans.Clear(); Enemies.Clear(); Shots.Clear();
            ResetHook(); Blast.Active = false;
            PlaceShip(new Vector3(0.45f, 0.75f, 0.6f).normalized);
            Emit(SimEventType.GameStart, Ship.Pos);
            NextWave();
        }

        public void Step(PilotInput input, float dt)
        {
            Events.Clear();
            if (dt <= 0f) return;
            Clock += dt; PhaseTime += dt;
            Invulnerable = Mathf.Max(0f, Invulnerable - dt);

            switch (Phase)
            {
                case Phase.Title:
                case Phase.GameOver:
                    // Drift gently behind the title and game over screens.
                    Ship.Step(new PilotInput { Throttle = 0.2f }, Planet, dt);
                    break;
                case Phase.Dying:
                    if (PhaseTime > Tuning.DyingTime) AfterDeath();
                    break;
                default:
                    StepShip(input, dt);
                    break;
            }

            StepBlast(dt);
            if (Phase == Phase.Playing || Phase == Phase.Dying) StepSpawning(dt);
            StepEnemies(dt);
            StepHumans(dt);
            if (Flying) StepHook(input, dt);
            StepShots(dt);
            Cleanup();

            if (Phase == Phase.Playing && Enemies.Count == 0 && toSpawn == 0) ClearWave();
            else if (Phase == Phase.WaveClear && PhaseTime > 5f) NextWave();
        }

        bool Flying { get { return Phase == Phase.Playing || Phase == Phase.WaveClear; } }

        // ------------------------------------------------------------------ ship

        void StepShip(PilotInput input, float dt)
        {
            if (input.Flip && Ship.TryFlip()) Emit(SimEventType.Flip, Ship.Pos);
            float impact = Ship.Step(input, Planet, dt);
            if (impact > Tuning.CrashSpeed) DamageShip();
            if (!Flying) return;

            fireTimer -= dt;
            if (input.Fire && fireTimer <= 0f)
            {
                fireTimer = Tuning.FireInterval;
                Vector3 from = Ship.Pos - Ship.Roof * 1.2f + Ship.Nose * 2f;
                Shots.Add(new Shot { Id = nextId++, Friendly = true, Life = Tuning.ShotLife, Pos = from, Velocity = AimGun(from, input.AimDir) * Tuning.ShotSpeed });
                Emit(SimEventType.Shoot, from);
            }

            if (input.Bomb) FireBomb();
            StepDropOff(dt);
        }

        /// <summary>Where the gun points: the pilot's aim, kept within reach of the nose.</summary>
        public Vector3 GunDirection(Vector3 dir)
        {
            dir = dir.sqrMagnitude < 0.01f ? Ship.Nose : dir.normalized;
            float off = Geo.AngleDeg(dir, Ship.Nose);
            return off > Tuning.AimCone ? Vector3.Slerp(Ship.Nose, dir, Tuning.AimCone / off).normalized : dir;
        }

        /// <summary>The spot to shoot at so that the shot and a moving enemy meet.</summary>
        public static Vector3 LeadPoint(Vector3 from, Enemy e)
        {
            return e.Pos + e.Velocity * ((e.Pos - from).magnitude / Tuning.ShotSpeed);
        }

        /// <summary>The gun's direction, nudged onto an enemy it almost points at.</summary>
        public Vector3 AimGun(Vector3 from, Vector3 dir)
        {
            dir = GunDirection(dir);

            float best = Tuning.AimAssist;
            Vector3 result = dir;
            foreach (Enemy e in Enemies)
            {
                float dist = (e.Pos - from).magnitude;
                if (dist > Tuning.AssistRange) continue;
                Vector3 lead = (LeadPoint(from, e) - from).normalized;
                float a = Geo.AngleDeg(dir, lead);
                if (a < best && !Walled(from, e.Pos)) { best = a; result = lead; }
            }
            return result;
        }

        /// <summary>True when a cave wall is between two spots.</summary>
        bool Walled(Vector3 a, Vector3 b) { return (Planet.Underground(a) || Planet.Underground(b)) && Planet.Blocked(a, b); }

        void DamageShip()
        {
            if (Invulnerable > 0f || !Flying) return;
            Shields--;
            Invulnerable = Tuning.HitInvulnerable;
            if (Shields > 0) { Emit(SimEventType.ShipHit, Ship.Pos, Shields); return; }

            Shields = 0; Lives--;
            foreach (Human h in Humans)
            {
                if (h.State != HumanState.Aboard && h.State != HumanState.Hooked) continue;
                h.State = HumanState.Dead;
                Emit(SimEventType.HumanDied, Ship.Pos);
            }
            Aboard = 0;
            ResetHook();
            Emit(SimEventType.ShipDestroyed, Ship.Pos, Lives);
            SetPhase(Phase.Dying);
        }

        void AfterDeath()
        {
            Shots.RemoveAll(s => !s.Friendly);
            if (Lives <= 0) { SetPhase(Phase.GameOver); Emit(SimEventType.GameOver, Ship.Pos, Score); return; }
            Vector3 heading = Ship.Heading;
            PlaceShip(Ship.Up);
            Ship.Place(Ship.Pos, heading);
            Shields = Tuning.Shields;
            Invulnerable = Tuning.SpawnInvulnerable;
            SetPhase(Phase.Playing);
            Emit(SimEventType.Respawn, Ship.Pos);
        }

        void PlaceShip(Vector3 dir) { Ship.Place(dir * (Planet.Height(dir) + 45f), Geo.AnyTangent(dir)); }

        void StepDropOff(float dt)
        {
            dropTimer -= dt;
            if (Aboard == 0 || dropTimer > 0f) return;
            if (Ship.Velocity.magnitude > Tuning.DropSpeed) return;
            int home = PadInReach;
            // Outside, anywhere low will do except over the craters. In the caves, only a base.
            if (home < 0 && (Planet.Clearance(Ship.Pos) > Tuning.DropClearance || Planet.MouthAt(Ship.Up) >= 0 || Planet.Underground(Ship.Pos))) return;
            Human h = Humans.Find(x => x.State == HumanState.Aboard);
            if (h == null) return;
            dropTimer = Tuning.DropInterval;
            Aboard--;
            h.State = HumanState.Walking;
            h.Heading = Geo.RandomDir(rng);
            h.Home = home;
            if (home >= 0)
            {
                h.Trail = Human.Arrived;
                h.Pos = Planet.Cave.Halls[home].Spot(Geo.Range(rng, -10f, 10f), Geo.Range(rng, -10f, 10f), 0f);
            }
            else h.Pos = Planet.Ground(Ship.Pos + Ship.Right * Geo.Range(rng, -5f, 5f) + Ship.Heading * Geo.Range(rng, 6f, 12f));
            int points = home >= 0 ? Tuning.BasePoints : Tuning.DropPoints;
            AddScore(points);
            Emit(SimEventType.DropOff, h.Pos, points);
        }

        /// <summary>The base you can set people down at from here, or -1.</summary>
        public int PadInReach
        {
            get
            {
                int i = Planet.Cave.PadBelow(Ship.Pos, 6f);
                return i >= 0 && Ship.Pos.magnitude - Planet.Cave.Halls[i].Floor < Tuning.DropClearance + 4f ? i : -1;
            }
        }

        // ------------------------------------------------------------------ smart bomb

        void FireBomb()
        {
            if (Blast.Active) return;
            if (Bombs <= 0) { Emit(SimEventType.BombEmpty, Ship.Pos); return; }
            Bombs--;
            Blast.Active = true; Blast.Center = Ship.Pos; Blast.Radius = 0f;
            Emit(SimEventType.Bomb, Ship.Pos, Bombs);
        }

        void StepBlast(float dt)
        {
            if (!Blast.Active) return;
            Blast.Radius += Tuning.BombSpeed * dt;
            foreach (Enemy e in Enemies)
                if (e.Alive && (e.Pos - Blast.Center).magnitude < Blast.Radius && !Walled(Blast.Center, e.Pos)) Kill(e);
            foreach (Shot s in Shots)
                if (!s.Friendly && (s.Pos - Blast.Center).magnitude < Blast.Radius) s.Alive = false;
            if (Blast.Radius >= Tuning.BombRange) Blast.Active = false;
        }

        // ------------------------------------------------------------------ grappling hand

        /// <summary>The person the hand would go for if launched now, or null.</summary>
        public Human FindHookTarget(Vector3 dir)
        {
            dir = dir.sqrMagnitude < 0.01f ? Ship.Nose : dir;
            Human best = null;
            float bestAngle = Tuning.HookAssist;
            foreach (Human h in Humans)
            {
                if (!h.CanBeHooked || (h.Pos - Ship.Pos).magnitude > Tuning.HookRange) continue;
                float a = Geo.AngleDeg(dir, h.Pos - Ship.Pos);
                if (a < bestAngle && !Walled(Ship.Pos, h.Pos)) { bestAngle = a; best = h; }
            }
            return best;
        }

        void StepHook(PilotInput input, float dt)
        {
            Hook.Cooldown -= dt;
            switch (Hook.State)
            {
                case HookState.Idle:
                    Hook.Pos = Ship.Pos;
                    if (!input.Hook || Hook.Cooldown > 0f) return;
                    if (Aboard >= Tuning.Seats) { Hook.Cooldown = 0.5f; Emit(SimEventType.HookFull, Ship.Pos); return; }
                    Hook.Dir = input.HookDir.sqrMagnitude < 0.01f ? Ship.Nose : input.HookDir.normalized;
                    Hook.Target = FindHookTarget(Hook.Dir);
                    Hook.State = HookState.Out;
                    Emit(SimEventType.HookLaunch, Ship.Pos);
                    break;

                case HookState.Out:
                    if (Hook.Target != null && !Hook.Target.CanBeHooked) Hook.Target = null;
                    if (Hook.Target != null) Hook.Dir = (Hook.Target.Pos - Hook.Pos).normalized;
                    Vector3 before = Hook.Pos;
                    // The hand also keeps the ship's own speed, so it behaves the same at a hover and at full throttle.
                    Hook.Pos += (Hook.Dir * Tuning.HookSpeed + Ship.Velocity) * dt;
                    foreach (Human h in Humans)
                    {
                        if (!h.CanBeHooked || Geo.SegmentDistance(before, Hook.Pos, h.Pos) > Tuning.HookGrabRadius) continue;
                        Grab(h);
                        return;
                    }
                    if ((Hook.Pos - Ship.Pos).magnitude > Tuning.HookRange + 5f || Planet.Open(Hook.Pos) < 0f)
                    {
                        Hook.State = HookState.Reel;
                        Emit(SimEventType.HookMiss, Hook.Pos);
                    }
                    break;

                case HookState.Reel:
                    Vector3 home = Ship.Pos - Hook.Pos;
                    float step = Tuning.ReelSpeed * dt;
                    Hook.Pos += Ship.Velocity * dt + home.normalized * Mathf.Min(step, home.magnitude);
                    if (Hook.Held != null) Hook.Held.Pos = Hook.Pos;
                    if (home.magnitude > 3f + step) return;
                    if (Hook.Held != null)
                    {
                        Hook.Held.State = HumanState.Aboard;
                        Aboard++;
                        Emit(SimEventType.Aboard, Ship.Pos, Aboard);
                    }
                    float wait = Hook.Held != null ? Tuning.HookHitCooldown : Tuning.HookMissCooldown;
                    ResetHook();
                    Hook.Cooldown = wait;
                    break;
            }
        }

        void Grab(Human h)
        {
            int points = Tuning.CatchPoints;
            if (h.State == HumanState.Carried)
            {
                // Snatched straight from a lander: it survives, and it is not happy.
                points = Tuning.SnatchPoints;
                Enemy e = h.Carrier;
                e.Target = null; e.State = EnemyState.Hunt; e.HuntTimer = Tuning.HuntTime; e.FireTimer = 0.8f;
            }
            h.Carrier = null; h.Home = -1;
            h.State = HumanState.Hooked;
            h.Pos = Hook.Pos;
            Hook.Held = h; Hook.Target = null; Hook.State = HookState.Reel;
            AddScore(points);
            Emit(SimEventType.HookGrab, h.Pos, points);
        }

        /// <summary>
        /// The way to look for something: straight at it if nothing is in the way, or along the surface
        /// or through the caves if the planet is. Also gives the distance on that route.
        /// </summary>
        public Vector3 WayTo(Vector3 pos, out float distance, out bool clear)
        {
            Vector3 to = pos - Ship.Pos;
            if (Planet.Underground(Ship.Pos) || Planet.Underground(pos))
            {
                clear = !Planet.Blocked(Ship.Pos, pos);
                distance = to.magnitude;
                if (clear) return to / Mathf.Max(0.001f, distance);
                Vector3 next = Planet.Cave.Route(Ship.Pos, pos, out distance) - Ship.Pos;
                return next.sqrMagnitude < 0.01f ? Ship.Nose : next.normalized;
            }
            clear = Geo.SegmentDistance(Ship.Pos, pos, Vector3.zero) > PlanetShape.Radius - 8f;
            if (clear) { distance = to.magnitude; return to / Mathf.Max(0.001f, distance); }
            distance = Geo.AngleDeg(Ship.Pos, pos) * Mathf.Deg2Rad * Ship.Pos.magnitude;
            return Geo.Tangent(pos, Ship.Up);
        }

        void ResetHook()
        {
            Hook.State = HookState.Idle; Hook.Held = null; Hook.Target = null; Hook.Pos = Ship.Pos; Hook.Cooldown = 0f;
        }

        // ------------------------------------------------------------------ humans

        void FillHumans()
        {
            Humans.RemoveAll(h => !h.Alive);
            while (Humans.Count < Tuning.Humans)
            {
                Vector3 d = Geo.RandomDir(rng);
                if (Planet.NearMouth(d, 8f)) continue;
                Humans.Add(new Human { Id = nextId++, Pos = Planet.Ground(d), Heading = Geo.Tangent(Geo.RandomDir(rng), d) });
            }
        }

        void StepHumans(float dt)
        {
            foreach (Human h in Humans)
            {
                if (h.State == HumanState.Walking && h.Home >= 0) StepHome(h, dt);
                else if (h.State == HumanState.Walking)
                {
                    Vector3 up = h.Pos.normalized;
                    h.TurnTimer -= dt;
                    if (h.TurnTimer <= 0f)
                    {
                        h.TurnTimer = Geo.Range(rng, 2f, 7f);
                        h.Heading = Geo.Rotate(h.Heading, up, Geo.Range(rng, -70f, 70f));
                    }
                    h.Heading = Geo.Tangent(h.Heading, up);
                    Vector3 next = (h.Pos + h.Heading * (Tuning.WalkSpeed * dt)).normalized;
                    if (Planet.NearMouth(next, 2f) && !Planet.NearMouth(up, 2f)) h.Heading = -h.Heading;
                    else h.Pos = Planet.Ground(next);
                }
                else if (h.State == HumanState.Falling)
                {
                    Vector3 up = h.Pos.normalized;
                    h.FallSpeed = Mathf.Min(Tuning.FallMaxSpeed, h.FallSpeed + Tuning.FallGravity * dt);
                    h.Pos -= up * (h.FallSpeed * dt);
                    if (Planet.Open(h.Pos) > 0.2f) continue;
                    h.Pos = Planet.Floor(h.Pos);
                    // Whoever lands in a crater runs down to the base by themselves.
                    h.Home = Planet.Underground(h.Pos) ? Planet.NearestMouthIndex(h.Pos) : Planet.MouthAt(h.Pos.normalized);
                    h.Trail = -1f;
                    if (h.FallHeight <= Tuning.SafeFall)
                    {
                        h.State = HumanState.Walking;
                        AddScore(Tuning.SoftLandingPoints);
                        Emit(SimEventType.HumanLanded, h.Pos, Tuning.SoftLandingPoints);
                    }
                    else
                    {
                        h.State = HumanState.Dead;
                        Emit(SimEventType.HumanDied, h.Pos);
                    }
                }
            }
        }

        /// <summary>Runs around the hole to the top of the shaft, down it, and then strolls about on the landing pad.</summary>
        void StepHome(Human h, float dt)
        {
            Vector3 up = h.Pos.normalized;
            Hall hall = Planet.Cave.Halls[h.Home];
            Vector3[] path = Planet.Cave.Paths[h.Home];
            if (h.Trail >= Human.Arrived)
            {
                h.TurnTimer -= dt;
                if (h.TurnTimer <= 0f) { h.TurnTimer = Geo.Range(rng, 2f, 7f); h.Heading = Geo.Rotate(h.Heading, up, Geo.Range(rng, -70f, 70f)); }
                h.Heading = Geo.Tangent(h.Heading, up);
                if (Geo.AngleDeg(up, hall.Dir) * Mathf.Deg2Rad * hall.Floor > Cave.PadRadius - 4f) h.Heading = Geo.Tangent(hall.Dir, up);
                h.Pos = (h.Pos + h.Heading * (Tuning.WalkSpeed * dt)).normalized * hall.Floor;
                return;
            }

            float step = Tuning.RunSpeed * dt;
            if (h.Trail < 0f)
            {
                if (Planet.Underground(h.Pos))
                {
                    // Fell straight into the shaft: go on from there.
                    for (int i = 0; i < path.Length; i++)
                        if (h.Trail < 0f || Geo.AngleDeg(path[i], up) < Geo.AngleDeg(path[(int)h.Trail], up)) h.Trail = i;
                    return;
                }
                Vector3 lip = path[0].normalized, way = Geo.Tangent(lip, up);
                if (Geo.AngleDeg(up, lip) * Mathf.Deg2Rad * PlanetShape.Radius < 22f) { h.Trail = 0f; return; }
                // Turn aside until there is ground to run on.
                float turn = 0f, sign = h.Id % 2 == 0 ? 1f : -1f;
                while (turn < 170f && Planet.OverHole((h.Pos + Geo.Rotate(way, up, turn * sign) * 5f).normalized)) turn += 15f;
                h.Heading = Geo.Rotate(way, up, turn * sign);
                h.Pos = Planet.Ground(h.Pos + h.Heading * step);
                return;
            }

            int at = Mathf.Min((int)h.Trail, path.Length - 2);
            Vector3 along = path[at + 1] - path[at];
            h.Trail += step / along.magnitude;
            Vector3 goal = path[at] + along * Mathf.Min(1f, h.Trail - at);
            h.Heading = Geo.Tangent(along, up);
            // Join the middle of the path bit by bit, so nobody jumps sideways.
            Vector3 aside = goal.normalized * h.Pos.magnitude - h.Pos;
            Vector3 to = h.Pos + aside.normalized * Mathf.Min(aside.magnitude, step * 1.6f), floor = Planet.Floor(to + up * 2f);
            // Slide down steep parts instead of dropping.
            h.Pos = floor.normalized * Mathf.Max(floor.magnitude, h.Pos.magnitude - Tuning.SlideSpeed * dt);
            if (h.Trail >= path.Length - 1.05f || Geo.AngleDeg(up, hall.Dir) * Mathf.Deg2Rad * hall.Floor < Cave.PadRadius - 5f) h.Trail = Human.Arrived;
        }

        // ------------------------------------------------------------------ enemies

        void StepSpawning(float dt)
        {
            if (toSpawn <= 0) return;
            spawnTimer -= dt;
            // Never leave the player waiting around once the current group is gone.
            if (Enemies.Count == 0) spawnTimer = Mathf.Min(spawnTimer, 1.5f);
            if (spawnTimer > 0f) return;
            spawnTimer = Mathf.Max(6f, 13f - Wave);
            int group = Mathf.Min(toSpawn, 3 + Wave / 3);
            for (int i = 0; i < group; i++) { Spawn(); toSpawn--; }
        }

        void Spawn()
        {
            Vector3 d = Geo.RandomDir(rng);
            for (int i = 0; i < 20 && Geo.AngleDeg(d, Ship.Pos) < 35f; i++) d = Geo.RandomDir(rng);
            var e = new Enemy
            {
                Id = nextId++, Kind = planetLost ? EnemyKind.Mutant : EnemyKind.Lander,
                Pos = d * (PlanetShape.Radius + Geo.Range(rng, 85f, 115f)),
                Seed = Geo.Range(rng, 0f, 100f), FireTimer = Geo.Range(rng, 2f, 5f)
            };
            Enemies.Add(e);
            Emit(SimEventType.EnemySpawn, e.Pos, 0, e.Kind);
        }

        void StepEnemies(float dt)
        {
            foreach (Enemy e in Enemies)
            {
                if (!e.Alive) continue;
                Vector3 before = e.Pos;
                if (e.Kind == EnemyKind.Mutant) StepMutant(e, dt); else StepLander(e, dt);
                e.Velocity = (e.Pos - before) / dt;
                if (Phase != Phase.Playing && Phase != Phase.WaveClear) continue;

                if ((e.Pos - Ship.Pos).magnitude < e.Radius + Tuning.ShipRadius)
                {
                    Kill(e);
                    DamageShip();
                    continue;
                }
                EnemyFire(e, dt);
            }
        }

        void StepLander(Enemy e, float dt)
        {
            float haste = 1f + 0.05f * (Wave - 1);
            if (e.State == EnemyState.Carry)
            {
                Vector3 up = e.Pos.normalized;
                e.Pos += up * (Tuning.LanderClimb * haste * dt);
                e.Target.Pos = e.Pos - e.Pos.normalized * Tuning.CarryHang;
                if (e.Pos.magnitude < PlanetShape.Radius + Tuning.MutateAltitude) return;
                e.Target.State = HumanState.Dead;
                Emit(SimEventType.HumanDied, e.Target.Pos);
                Mutate(e);
                return;
            }

            if (e.State == EnemyState.Hunt)
            {
                e.HuntTimer -= dt;
                Chase(e, Tuning.HuntSpeed * haste, dt);
                if (e.HuntTimer <= 0f) e.State = EnemyState.Seek;
                return;
            }

            if (e.Target == null || e.Target.State != HumanState.Walking) e.Target = PickVictim(e);
            if (e.Target == null) { e.State = EnemyState.Hunt; e.HuntTimer = 3f; return; }

            float ground = Planet.Height(e.Pos.normalized);
            float arc = Geo.AngleDeg(e.Pos, e.Target.Pos) * Mathf.Deg2Rad * PlanetShape.Radius;
            float goal = arc < 5f ? ground + Tuning.CarryHang - 1f : ground + Mathf.Lerp(12f, Tuning.CruiseAltitude, Mathf.Clamp01(arc / 90f));
            e.Pos = Geo.StepOver(e.Pos, e.Target.Pos, Tuning.LanderSpeed * haste * dt, goal, 18f * haste * dt);
            if ((e.Pos - e.Target.Pos).magnitude > Tuning.CarryHang + 1.5f) return;

            e.State = EnemyState.Carry;
            e.Target.State = HumanState.Carried;
            e.Target.Carrier = e;
            Emit(SimEventType.Abduct, e.Target.Pos);
        }

        Human PickVictim(Enemy e)
        {
            Human best = null;
            float bestAngle = 999f;
            foreach (Human h in Humans)
            {
                if (h.State != HumanState.Walking || h.Home >= 0) continue; // at a base, or nearly there
                bool taken = false;
                foreach (Enemy o in Enemies) if (o != e && o.Alive && o.Target == h) { taken = true; break; }
                if (taken) continue;
                float a = Geo.AngleDeg(e.Pos, h.Pos);
                if (a < bestAngle) { bestAngle = a; best = h; }
            }
            return best;
        }

        void StepMutant(Enemy e, float dt) { Chase(e, Tuning.MutantSpeed + 1.5f * Mathf.Min(Wave, 10), dt); }

        void Chase(Enemy e, float speed, float dt)
        {
            // Weave from side to side on the way in, so it is not a straight-line target.
            Vector3 up = e.Pos.normalized;
            Vector3 to = Geo.Tangent(Ship.Pos, up);
            float t = Clock + e.Seed;
            if (e.Kind == EnemyKind.Mutant && (Planet.Underground(Ship.Pos) || Planet.Underground(e.Pos))) { ChaseInside(e, speed, t, dt); return; }
            float away = Mathf.Clamp01((e.Pos - Ship.Pos).magnitude / 60f);
            Vector3 weave = Vector3.Cross(up, to) * (Mathf.Sin(t * 2.3f) * 45f * away);
            float radius = Ship.Pos.magnitude + Mathf.Sin(t * 1.7f) * 18f * away;
            radius = Mathf.Max(radius, Planet.Height(up) + 5f);
            e.Pos = Geo.StepOver(e.Pos, Ship.Pos + weave, speed * dt, radius, speed * 0.6f * dt);
        }

        /// <summary>Mutants follow you into the caves. Landers never do.</summary>
        void ChaseInside(Enemy e, float speed, float t, float dt)
        {
            float length;
            bool below = Planet.Underground(e.Pos), seen = !Planet.Blocked(e.Pos, Ship.Pos);
            Vector3 goal = seen ? Ship.Pos : Planet.Cave.Route(e.Pos, Ship.Pos, out length), up = e.Pos.normalized;
            int mouth = Planet.MouthAt(up);
            if (!below && mouth < 0)
            {
                // Out in the open: cross the ground to the crater first.
                e.Pos = Geo.StepOver(e.Pos, goal, speed * dt, Planet.Height(up) + 25f, speed * 0.6f * dt);
                return;
            }
            speed = Mathf.Min(speed, Tuning.CaveChase + 0.6f * Mathf.Min(Wave, 10));
            Vector3 way = (goal - e.Pos).normalized, side = Vector3.Cross(up, way);
            way = (way + side * (0.35f * Mathf.Sin(t * 2.3f)) + up * (0.2f * Mathf.Sin(t * 1.7f))).normalized;
            Vector3 pos = e.Pos + way * (speed * dt);
            Planet.Push(ref pos, e.Radius * 0.8f);
            e.Pos = pos;
        }

        void EnemyFire(Enemy e, float dt)
        {
            e.FireTimer -= dt;
            Vector3 to = Ship.Pos - e.Pos;
            float dist = to.magnitude;
            if (e.FireTimer > 0f || dist > Tuning.EnemyRange || e.State == EnemyState.Carry) return;
            // Not over the horizon, and not through the walls of a cave.
            if (Planet.Underground(e.Pos) || Planet.Underground(Ship.Pos)) { if (Planet.Blocked(e.Pos, Ship.Pos)) return; }
            else if (Geo.SegmentDistance(e.Pos, Ship.Pos, Vector3.zero) < PlanetShape.Radius) return;
            e.FireTimer = Geo.Range(rng, 2.6f, 4.6f) / (1f + 0.08f * (Wave - 1)) * (e.Kind == EnemyKind.Mutant ? 0.8f : 1f);
            Vector3 dir = (to + Ship.Velocity * (0.5f * dist / Tuning.EnemyShotSpeed)).normalized;
            dir = (dir + Geo.RandomDir(rng) * 0.05f).normalized;
            Shots.Add(new Shot { Id = nextId++, Pos = e.Pos + dir * 4f, Velocity = dir * Tuning.EnemyShotSpeed, Life = Tuning.EnemyShotLife });
            Emit(SimEventType.EnemyShoot, e.Pos, 0, e.Kind);
        }

        void Mutate(Enemy e)
        {
            e.Kind = EnemyKind.Mutant; e.State = EnemyState.Hunt; e.Target = null; e.FireTimer = 1.5f;
            Emit(SimEventType.Mutated, e.Pos);
        }

        void Kill(Enemy e)
        {
            if (!e.Alive) return;
            e.Alive = false;
            if (e.State == EnemyState.Carry && e.Target != null)
            {
                Human h = e.Target;
                h.Carrier = null; h.State = HumanState.Falling; h.FallSpeed = 0f;
                h.FallHeight = Planet.Clearance(h.Pos);
                Emit(SimEventType.HumanFalling, h.Pos);
            }
            int points = e.Kind == EnemyKind.Lander ? Tuning.LanderPoints : Tuning.MutantPoints;
            AddScore(points);
            Emit(SimEventType.EnemyKilled, e.Pos, points, e.Kind);
        }

        // ------------------------------------------------------------------ shots

        void StepShots(float dt)
        {
            foreach (Shot s in Shots)
            {
                if (!s.Alive) continue;
                Vector3 before = s.Pos;
                s.Pos += s.Velocity * dt;
                s.Life -= dt;
                if (s.Life <= 0f) { s.Alive = false; continue; }

                if (s.Friendly)
                {
                    foreach (Enemy e in Enemies)
                    {
                        if (!e.Alive || Geo.SegmentDistance(before, s.Pos, e.Pos) > e.Radius) continue;
                        Kill(e);
                        s.Alive = false;
                        break;
                    }
                }
                else if (Flying && Geo.SegmentDistance(before, s.Pos, Ship.Pos) < Tuning.ShipRadius)
                {
                    s.Alive = false;
                    DamageShip();
                }

                if (s.Alive && Planet.Open(s.Pos) < 0f)
                {
                    s.Alive = false;
                    if (s.Friendly) Emit(SimEventType.ShotHitGround, Planet.Underground(s.Pos) ? before : Planet.Ground(s.Pos));
                }
            }
        }

        // ------------------------------------------------------------------ waves and score

        void NextWave()
        {
            Wave++;
            Shields = Tuning.Shields;
            if (Wave % 5 == 1) { planetLost = false; FillHumans(); }
            toSpawn = Mathf.Min(4 + 2 * Wave, 24);
            spawnTimer = 2f;
            SetPhase(Phase.Playing);
            Emit(SimEventType.WaveStart, Ship.Pos, Wave);
        }

        void ClearWave()
        {
            WaveBonus = 100 * Mathf.Min(Wave, 5) * HumansAlive;
            AddScore(WaveBonus);
            SetPhase(Phase.WaveClear);
            Emit(SimEventType.WaveClear, Ship.Pos, WaveBonus);
        }

        void Cleanup()
        {
            Enemies.RemoveAll(e => !e.Alive);
            Shots.RemoveAll(s => !s.Alive);
            Humans.RemoveAll(h => !h.Alive);
            if (planetLost || Wave == 0 || Humans.Count > 0) return;
            planetLost = true;
            foreach (Enemy e in Enemies) if (e.Kind == EnemyKind.Lander) Mutate(e);
            Emit(SimEventType.PlanetLost, Ship.Pos);
        }

        void AddScore(int points)
        {
            Score += points;
            while (Score >= nextBombAt) { nextBombAt += Tuning.BombEvery; Bombs++; Emit(SimEventType.ExtraBomb, Ship.Pos); }
            while (Score >= nextLifeAt) { nextLifeAt += Tuning.LifeEvery; Lives++; Emit(SimEventType.ExtraLife, Ship.Pos); }
        }

        void SetPhase(Phase p) { Phase = p; PhaseTime = 0f; }

        void Emit(SimEventType type, Vector3 pos, int value = 0, EnemyKind kind = EnemyKind.Lander)
        {
            Events.Add(new SimEvent { Type = type, Pos = pos, Value = value, Kind = kind });
        }
    }
}
