using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HollowPlanet.Core;
using UnityEngine;

/// <summary>Checks the game rules without Unity. Run: dotnet run --project Tools/SimTests [parts to run] [folder/ for sound files]</summary>
static class Program
{
    static int failed;
    [ThreadStatic] static StringBuilder log;
    const float Dt = 1f / 72f;

    static void Say(string line) { log.AppendLine(line); }

    static void Check(string name, bool ok, string detail = "")
    {
        if (!ok) System.Threading.Interlocked.Increment(ref failed);
        Say((ok ? "ok    " : "FAIL  ") + name + (detail == "" ? "" : "  (" + detail + ")"));
    }

    static int Main(string[] args)
    {
        string folder = args.FirstOrDefault(a => a.Contains('/') || a.Contains('\\'));
        foreach (char c in SegmentFont.Supported) SegmentFont.Bars(c); // shared, so fill it before going parallel
        var parts = new Dictionary<string, Action>
        {
            { "rules", () => { Flight(); Rescue(); Snatch(); Falls(); Bomb(); DropOffAndCrash(); PlanetLost(); } },
            { "caves", Caves }, { "bases", Bases }, { "walls", Walls }, { "aiming", Aiming }, { "bot", Bot },
            { "drawing", () => { Meshes(); Drawing(); Font(); Colours(); } }, { "sounds", () => Sounds(folder) }
        };
        var chosen = parts.Where(p => !args.Any(parts.ContainsKey) || args.Contains(p.Key)).ToList();
        var results = new string[chosen.Count];
        System.Threading.Tasks.Parallel.For(0, chosen.Count, i =>
        {
            log = new StringBuilder();
            try { chosen[i].Value(); } catch (Exception e) { Check(chosen[i].Key + " ran to the end", false, e.ToString()); }
            results[i] = log.ToString();
        });
        foreach (string r in results) Console.Write(r);
        Console.WriteLine(failed == 0 ? "All checks passed" : failed + " checks failed");
        return failed;
    }

    static GameSim Started(int seed = 5)
    {
        var s = new GameSim(seed);
        s.StartGame();
        return s;
    }

    static void Flight()
    {
        var s = Started();
        Vector3 start = s.Ship.Up;
        float alt = s.Ship.Pos.magnitude, drift = 0, lap = -1, angle = 0;
        Vector3 last = start;
        for (int i = 0; i < 72 * 40; i++)
        {
            s.Ship.Pos = s.Ship.Up * alt; // hold height so hills do not interfere
            s.Ship.Step(new PilotInput { Throttle = 1 }, s.Planet, Dt);
            drift = Math.Max(drift, Math.Abs(s.Ship.Pos.magnitude - alt));
            angle += Geo.AngleDeg(last, s.Ship.Up); last = s.Ship.Up;
            if (lap < 0 && angle >= 360) lap = i * Dt;
        }
        Check("a lap of the planet takes 20 to 45 seconds", lap > 20 && lap < 45, lap.ToString("0.0") + " s");
        s.Ship.Place(start * 380f, s.Ship.Heading);
        for (int i = 0; i < 72 * 33; i++) s.Ship.Step(new PilotInput { Throttle = 1 }, s.Planet, Dt);
        Check("level flight keeps its altitude", Math.Abs(s.Ship.Pos.magnitude - 380) < 0.5f, s.Ship.Pos.magnitude.ToString("0.00"));
        Check("ship axes stay square", Math.Abs(s.Ship.Nose.magnitude - 1) < 1e-3 && Math.Abs(Vector3.Dot(s.Ship.Nose, s.Ship.Roof)) < 1e-3);

        Vector3 nose = s.Ship.Nose, right = s.Ship.Right;
        for (int i = 0; i < 20; i++) s.Ship.Step(new PilotInput { Steer = new Vector2(1, 0) }, s.Planet, Dt);
        Check("steering right turns right", Vector3.Dot(s.Ship.Nose, right) > 0.05f);
        Vector3 blip = Geo.RadarDirection(s.Ship.Pos + s.Ship.Right * 60 + s.Ship.Heading * 60, s.Ship.Right, s.Ship.Up, s.Ship.Heading);
        Check("radar shows ahead and right correctly", blip.x > 0.2f && blip.z > 0.2f && Math.Abs(blip.magnitude - 1) < 1e-3);
        nose = s.Ship.Nose; s.Ship.TryFlip();
        Check("flip faces the other way", Vector3.Dot(nose, s.Ship.Nose) < -0.99f);

        s = Started();
        bool inside = false;
        for (int i = 0; i < 72 * 30; i++)
        {
            s.Ship.Step(new PilotInput { Throttle = 1, Steer = new Vector2(0.1f, -1) }, s.Planet, Dt);
            if (s.Planet.Clearance(s.Ship.Pos) < Tuning.GroundGap - 0.1f) inside = true;
        }
        Check("diving never goes through the ground", !inside);
    }

    /// <summary>A lander carrying someone, a little ahead of the ship and at its height.</summary>
    static Human Abducted(GameSim s, float ahead)
    {
        Human h = s.Humans[0];
        foreach (Human o in s.Humans) if (o != h) { o.State = HumanState.Walking; o.Carrier = null; }
        s.Enemies.Clear();
        Vector3 at = s.Ship.Pos + s.Ship.Nose * ahead;
        var e = new Enemy { Id = 9000, Pos = at, State = EnemyState.Carry, Target = h, FireTimer = 99 };
        h.State = HumanState.Carried; h.Carrier = e; h.Pos = at - at.normalized * 4;
        s.Enemies.Add(e);
        return h;
    }

    static void Rescue()
    {
        var s = Started();
        Human h = Abducted(s, 50);
        bool fell = false, grabbed = false;
        for (int i = 0; i < 72 * 6 && h.State != HumanState.Aboard; i++)
        {
            Vector3 dir = h.Pos - s.Ship.Pos;
            s.Step(new PilotInput { Fire = h.State == HumanState.Carried, Hook = h.State == HumanState.Falling, HookDir = dir }, Dt);
            fell |= s.Events.Any(e => e.Type == SimEventType.HumanFalling);
            grabbed |= s.Events.Any(e => e.Type == SimEventType.HookGrab);
        }
        Check("shoot the lander, catch the person, reel them in", fell && grabbed && h.State == HumanState.Aboard && s.Aboard == 1, h.State.ToString());
        Check("rescue score", s.Score == Tuning.LanderPoints + Tuning.CatchPoints, s.Score.ToString());
    }

    static void Snatch()
    {
        var s = Started();
        Human h = Abducted(s, 50);
        Enemy e = s.Enemies[0];
        for (int i = 0; i < 72 * 3 && h.State != HumanState.Aboard; i++)
            s.Step(new PilotInput { Hook = i == 0, HookDir = h.Pos - s.Ship.Pos }, Dt);
        Check("snatching leaves an angry lander", h.State == HumanState.Aboard && e.Alive && e.State == EnemyState.Hunt && e.Target == null);

        s = Started();
        s.Enemies.Clear();
        bool missed = false;
        for (int i = 0; i < 72 * 3; i++) { s.Step(new PilotInput { Hook = i == 0, HookDir = s.Ship.Up }, Dt); missed |= s.Events.Any(x => x.Type == SimEventType.HookMiss); }
        Check("a missed hand comes back", missed && s.Hook.State == HookState.Idle);
    }

    static void Falls()
    {
        foreach (float height in new[] { 12f, 90f })
        {
            var s = Started();
            Human h = s.Humans[0];
            Vector3 up = h.Pos.normalized;
            h.Pos = s.Planet.Ground(up) + up * height; h.State = HumanState.Falling; h.FallHeight = height;
            float t = 0;
            for (; h.State == HumanState.Falling && t < 20; t += Dt) s.Step(default, Dt);
            Check("fall from " + height + " m", h.State == (height < Tuning.SafeFall ? HumanState.Walking : HumanState.Dead), h.State + " after " + t.ToString("0.0") + " s");
        }
    }

    static void Bomb()
    {
        var s = Started();
        Human h = Abducted(s, 60);
        s.Enemies.Add(new Enemy { Id = 9001, Kind = EnemyKind.Mutant, Pos = s.Ship.Pos + s.Ship.Right * 120, FireTimer = 99 });
        var far = new Enemy { Id = 9002, Kind = EnemyKind.Mutant, Pos = s.Ship.Pos * -1f, FireTimer = 99 };
        s.Enemies.Add(far);
        for (int i = 0; i < 72; i++) s.Step(new PilotInput { Bomb = i == 0 }, Dt);
        Check("bomb clears nearby enemies only", s.Enemies.Contains(far) && s.Enemies.All(e => e.Id != 9000 && e.Id != 9001));
        Check("bomb frees the person unhurt", h.State == HumanState.Falling);
        Check("bomb is used up", s.Bombs == Tuning.Bombs - 1);
        for (int k = 0; k < 4; k++) for (int i = 0; i < 80; i++) s.Step(new PilotInput { Bomb = i == 0 }, Dt);
        Check("bombs run out", s.Bombs == 0);
    }

    static void DropOffAndCrash()
    {
        var s = Started();
        Human h = Abducted(s, 50);
        for (int i = 0; i < 200 && h.State != HumanState.Aboard; i++) s.Step(new PilotInput { Hook = true, HookDir = h.Pos - s.Ship.Pos }, Dt);
        s.Enemies.Clear();
        s.Ship.Place(s.Planet.Ground(s.Ship.Pos) + s.Ship.Up * 8, s.Ship.Heading);
        int before = s.Score;
        for (int i = 0; i < 72 && s.Aboard > 0; i++) s.Step(default, Dt);
        Check("low and slow lands people", h.State == HumanState.Walking && s.Score == before + Tuning.DropPoints);

        h = Abducted(s, 50);
        s.Ship.Place(s.Ship.Up * 400, s.Ship.Heading);
        h = Abducted(s, 50);
        for (int i = 0; i < 200 && h.State != HumanState.Aboard; i++) s.Step(new PilotInput { Hook = true, HookDir = h.Pos - s.Ship.Pos }, Dt);
        int lives = s.Lives;
        for (int i = 0; i < 72 * 12 && s.Phase != Phase.Dying; i++)
        {
            s.Enemies.Clear();
            // One ram per hit: ramming every frame would score enough for an extra ship.
            if (s.Invulnerable <= 0) s.Enemies.Add(new Enemy { Id = 9100 + i, Kind = EnemyKind.Mutant, Pos = s.Ship.Pos + s.Ship.Nose * 2, FireTimer = 99 });
            s.Step(default, Dt);
        }
        Check("three hits destroy the ship and lose its passengers", s.Phase == Phase.Dying && s.Lives == lives - 1 && s.Aboard == 0 && h.State == HumanState.Dead);
        for (int i = 0; i < 72 * 4; i++) s.Step(default, Dt);
        Check("the next ship appears", (s.Phase == Phase.Playing || s.Phase == Phase.WaveClear) && s.Shields == Tuning.Shields);
    }

    static void PlanetLost()
    {
        var s = Started();
        Human last = Abducted(s, 50);
        s.Humans.RemoveAll(h => h != last);
        s.Enemies.Add(new Enemy { Id = 9200, Pos = s.Ship.Pos * -1.1f, FireTimer = 99 });
        s.Ship.Place(s.Ship.Pos * -1f, s.Ship.Heading);
        bool lost = false;
        for (int i = 0; i < 72 * 30 && !lost; i++) { s.Step(default, Dt); lost = s.Events.Any(e => e.Type == SimEventType.PlanetLost); }
        Check("losing everyone turns every lander into a mutant", lost && s.Enemies.All(e => e.Kind == EnemyKind.Mutant));
    }

    /// <summary>Steers along the caves towards a goal, the way the arrow on the dashboard says.</summary>
    static PilotInput Fly(GameSim s, Vector3 goal)
    {
        float length;
        Vector3 next = s.Planet.Cave.Route(s.Ship.Pos, goal, out length), way = (next - s.Ship.Pos).normalized;
        float yaw = Vector3.Dot(way, s.Ship.Right), ahead = Vector3.Dot(way, s.Ship.Heading), pitch = Geo.AngleDeg(s.Ship.Up, s.Ship.Nose) - Geo.AngleDeg(s.Ship.Up, way);
        bool behind = ahead < 0 && Math.Abs(Vector3.Dot(way, s.Ship.Up)) < 0.8f;
        return new PilotInput { Steer = new Vector2(behind ? (yaw < 0 ? -1 : 1) : Math.Clamp(yaw * 3, -1, 1), Math.Clamp(pitch / 12, -1, 1)), Throttle = ahead > 0.4f || Math.Abs(pitch) < 15 ? 0.9f : 0.15f };
    }

    static void Caves()
    {
        var s = Started();
        Cave cave = s.Planet.Cave;
        Check("the ground is never lower than the caves reach", Enumerable.Range(0, 40000).Select(i => Geo.RandomDir(rnd)).Min(d => s.Planet.Height(d)) > 246);
        double widest = 999; string where = "";
        for (int k = 0; k < cave.Paths.Count; k++)
            for (int i = 0; i < cave.Paths[k].Length; i++)
            {
                double open = s.Planet.Open(cave.Paths[k][i]);
                if (open < widest) { widest = open; where = "tunnel " + k + " at " + i; }
            }
        Check("every tunnel is wide enough to fly down", widest > 9, "narrowest " + (widest * 2).ToString("0") + " m, " + where);
        Check("tunnel lengths", cave.Paths.Count == 4, string.Join(", ", cave.Paths.Select(p => p.Zip(p.Skip(1), (a, b) => (a - b).magnitude).Sum().ToString("0") + " m")));

        // In through one crater, set someone down at the base, on to the other base, and out of the other crater.
        Vector3 m0 = s.Planet.Mouths[0].Dir, m1 = s.Planet.Mouths[1].Dir;
        s.Enemies.Clear();
        s.Humans[0].State = HumanState.Aboard; typeof(GameSim).GetProperty("Aboard").SetValue(s, 1);
        Vector3 down = Geo.Tangent(cave.Halls[0].Dir, m0);
        s.Ship.Place(m0 * 325 - down * 110, down);
        var legs = new List<string>();
        float least = 99; int hits = 0, paid = 0;
        Vector3[] goals = { cave.Halls[0].Spot(0, 0, 9), cave.Halls[1].Spot(0, 0, 14), m1 * 330 };
        bool home = false, all = true;
        for (int leg = 0; leg < goals.Length; leg++)
        {
            float t = 0;
            for (; t < 120 && (leg == 2 ? s.Planet.Underground(s.Ship.Pos) : (s.Ship.Pos - goals[leg]).magnitude > 9); t += Dt)
            {
                s.Enemies.Clear();
                s.Step(Fly(s, goals[leg]), Dt);
                least = Math.Min(least, s.Planet.Open(s.Ship.Pos));
                hits += s.Events.Count(e => e.Type == SimEventType.ShipHit);
                paid += s.Events.Where(e => e.Type == SimEventType.DropOff).Sum(e => e.Value);
            }
            all &= t < 120;
            legs.Add(t.ToString("0") + " s");
            if (leg == 0)
            {
                for (int i = 0; i < 72 * 3; i++) { s.Enemies.Clear(); s.Step(default, Dt); paid += s.Events.Where(e => e.Type == SimEventType.DropOff).Sum(e => e.Value); }
                home = s.Aboard == 0 && s.Humans[0].Home == 0 && paid == Tuning.BasePoints;
            }
        }
        Check("in one crater, past both bases, out of the other", all, string.Join(", ", legs));
        Check("people get out at the base", home);
        Check("the ship never enters rock", least > Tuning.GroundGap - 0.35f, least.ToString("0.00") + " m");
        Check("a careful pilot takes no damage", hits == 0, hits.ToString());

        // The long way round.
        float far; var mid = cave.Halls[2];
        s = Started(); s.Enemies.Clear();
        s.Ship.Place(cave.Halls[0].Centre, cave.Halls[0].Along);
        float time = 0;
        for (int leg = 0; leg < 2; leg++)
            for (Vector3 goal = leg == 0 ? mid.Centre : cave.Halls[1].Centre; time < 90 && (s.Ship.Pos - goal).magnitude > 10; time += Dt) { s.Enemies.Clear(); s.Step(Fly(s, goal), Dt); }
        Check("round the long tunnel through the cavern", time < 90, time.ToString("0") + " s");

        // Flying about wildly must never get through a wall.
        float worst = 99;
        for (int run = 0; run < 24; run++)
        {
            Vector3[] path = cave.Paths[run % 4];
            s.Ship.Place(path[2 + rnd.Next(path.Length - 3)], Geo.RandomDir(rnd));
            var input = new PilotInput { Throttle = 1 };
            for (int i = 0; i < 72 * 8; i++)
            {
                if (i % 40 == 0) input = new PilotInput { Throttle = rnd.Next(3) - 0.5f, Strafe = rnd.Next(3) - 1, Steer = new Vector2(rnd.Next(3) - 1, rnd.Next(3) - 1) };
                s.Ship.Step(input, s.Planet, run % 2 == 0 ? Dt : 0.05f);
                worst = Math.Min(worst, s.Planet.Open(s.Ship.Pos));
            }
        }
        Check("reckless flying stays out of the rock, also at 20 frames a second", worst > 2.2f, worst.ToString("0.00") + " m");

        s.Ship.Place(cave.Paths[2][cave.Paths[2].Length / 2], Vector3.up);
        cave.NearestBase(s.Ship.Pos, out _, out far);
        Check("the way home is known in a tunnel", far > 50 && far < 400, far.ToString("0") + " m");

        bool firm = true; float reach = 0;
        for (int m = 0; m < 2; m++) for (int i = 0; i < 10; i++)
        {
            Vector3 d = Models.MouthLamp(s.Planet, m, i);
            firm &= !s.Planet.OverHole(d);
            reach = Math.Max(reach, CaveWalls.FromMouth(s.Planet, d));
        }
        Check("lamps at the cave mouths stand on the ground", firm && reach < 74, "at most " + reach.ToString("0") + " m out");

        // The yellow bands stay flat against the walls, clear of the ship, in every tunnel.
        MeshData bands = Models.CaveBands(s.Planet);
        float outmost = bands.Verts.Max(v => s.Planet.Open(v)), gap = cave.Bands.SelectMany(b => b.Wall).Max(v => Math.Abs(s.Planet.Open(v)));
        var perTunnel = cave.Paths.Select(p => cave.Bands.Count(b => p.Contains(b.Middle))).ToArray();
        Check("light bands lie against the tunnel walls", Finite(bands) && gap < 0.3f && outmost < 1.2f, cave.Bands.Count + " bands, up to " + outmost.ToString("0.0") + " m out");
        Check("every tunnel has light bands", perTunnel.All(c => c >= 2), string.Join(", ", perTunnel));

        // Losing the ship in a cave puts the next one outside.
        s = Started(); s.Ship.Place(cave.Halls[2].Centre, Vector3.up);
        for (int i = 0; i < 72 * 12 && s.Lives == Tuning.Lives; i++) { s.Enemies.Clear(); s.Shots.Add(new Shot { Id = 9500 + i, Pos = s.Ship.Pos + s.Ship.Nose, Velocity = -s.Ship.Nose * 48, Life = 1 }); s.Step(default, Dt); }
        for (int i = 0; i < 72 * 4; i++) { s.Enemies.Clear(); s.Step(default, Dt); }
        Check("after a crash in a cave you start again outside", s.Phase != Phase.Dying && !s.Planet.Underground(s.Ship.Pos) && s.Planet.Clearance(s.Ship.Pos) > 20);

        // Passing slowly over the crater or down the shaft must not tip people out.
        s = Started(); s.Enemies.Clear();
        s.Humans[0].State = HumanState.Aboard; typeof(GameSim).GetProperty("Aboard").SetValue(s, 1);
        foreach (Vector3 p in cave.Paths[0].Take(8)) { s.Ship.Place(p, Vector3.up); for (int i = 0; i < 40; i++) { s.Enemies.Clear(); s.Step(default, Dt); } }
        Check("nobody gets out in the shaft", s.Aboard == 1);
    }

    static readonly Random rnd = new Random(12);

    static void Bases()
    {
        // People who land anywhere in the crater run down to the base and stay there.
        var s = Started();
        CaveMouth m = s.Planet.Mouths[0];
        Hall hall = s.Planet.Cave.Halls[0];
        s.Ship.Place(m.Dir * -400f, Vector3.up);
        int k = 0;
        float jump = 0;
        foreach (Human h in s.Humans)
        {
            Vector3 side = Geo.Rotate(Geo.AnyTangent(m.Dir), m.Dir, k * 36);
            h.Pos = (m.Dir * 300f + side * (k % 3 * 22f)).normalized * 285f; k++;
            h.State = HumanState.Falling; h.FallHeight = 5; h.FallSpeed = 0;
        }
        var last = s.Humans.ToDictionary(h => h, h => h.Pos);
        int count = s.Humans.Count;
        float time = 0; bool left = false;
        for (; time < 120; time += Dt)
        {
            s.Enemies.Clear();
            s.Step(default, Dt);
            foreach (Human h in s.Humans)
            {
                if (h.State == HumanState.Walking) jump = Math.Max(jump, (h.Pos - last[h]).magnitude);
                last[h] = h.Pos;
                if (h.Trail >= Human.Arrived && (Geo.AngleDeg(h.Pos, hall.Dir) * Mathf.Deg2Rad * hall.Floor > Cave.PadRadius || Math.Abs(h.Pos.magnitude - hall.Floor) > 0.1f)) left = true;
            }
        }
        Check("everyone who lands in the crater reaches the base", s.Humans.Count == count && s.Humans.All(h => h.Home == 0 && h.Trail >= Human.Arrived), s.Humans.Count(h => h.Trail >= Human.Arrived) + " of " + count);
        Check("they stay on the landing pad", !left);
        Check("they run, they do not jump", jump < 1.5f, jump.ToString("0.0") + " m");

        s.Enemies.Clear();
        s.Enemies.Add(new Enemy { Id = 9300, Pos = m.Dir * 380f, FireTimer = 99 });
        bool taken = false;
        for (int i = 0; i < 72 * 20; i++) { s.Step(default, Dt); taken |= s.Humans.Any(o => o.State == HumanState.Carried); }
        Check("nobody is taken from a base", !taken);

        // A mutant follows you in, and shots stop at the walls.
        s = Started();
        s.Ship.Place(hall.Centre, hall.Along);
        s.Enemies.Clear();
        var e = new Enemy { Id = 9400, Kind = EnemyKind.Mutant, State = EnemyState.Hunt, Pos = m.Dir * 370f, FireTimer = 99 };
        s.Enemies.Add(e);
        float least = 99; time = 0;
        for (; time < 60 && e.Alive; time += Dt) { s.Step(default, Dt); if (e.Alive) least = Math.Min(least, s.Planet.Open(e.Pos)); e.FireTimer = 99; }
        Check("a mutant finds you in the caves", !e.Alive, time.ToString("0") + " s");
        Check("it flies through the tunnels, not the rock", least > 0.5f, least.ToString("0.0") + " m");
        s.Enemies.Clear();
        s.Ship.Place(s.Planet.Cave.Paths[2][8], hall.Along);
        for (int i = 0; i < 72; i++) s.Step(new PilotInput { Fire = true }, Dt);
        Check("shots stop at the walls", s.Shots.All(x => s.Planet.Open(x.Pos) > 0));
    }

    static void Walls()
    {
        var shape = Started().Planet;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        List<MeshData> parts = CaveWalls.Build(shape);
        clock.Stop();
        int tris = parts.Sum(p => p.Tris.Count / 3);
        Check("cave walls", parts.All(Finite), tris + " triangles in " + parts.Count + " parts, " + clock.ElapsedMilliseconds + " ms");
        double off = 0, ship = 0; int inwards = 0;
        var edges = new Dictionary<(long, long), int>();
        long Key(Vector3 v) => ((long)Math.Round(v.x * 50) + 100000) * 1000000000000 + ((long)Math.Round(v.y * 50) + 100000) * 1000000 + (long)Math.Round(v.z * 50) + 100000;
        var at = new Dictionary<long, Vector3>();
        foreach (MeshData p in parts)
        {
            for (int i = 0; i < p.Verts.Count; i++)
            {
                double open = shape.Open(p.Verts[i], false);
                if (CaveWalls.FromHole(shape, p.Verts[i]) < 4 || p.Verts[i].magnitude < 245) off = Math.Max(off, Math.Abs(open));
                at[Key(p.Verts[i])] = p.Verts[i];
            }
            for (int i = 0; i < p.Tris.Count; i += 3)
            {
                Vector3 a = p.Verts[p.Tris[i]], b = p.Verts[p.Tris[i + 1]], c = p.Verts[p.Tris[i + 2]], n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, p.Normals[p.Tris[i]]) < 0) inwards++;
                ship = Math.Max(ship, shape.Open((a + b + c) / 3));
                foreach (var (x, y) in new[] { (a, b), (b, c), (c, a) }) { long q = Key(x), w = Key(y); if (q == w) continue; var e = q < w ? (q, w) : (w, q); edges[e] = edges.TryGetValue(e, out int v) ? v + 1 : 1; }
            }
        }
        // Ground must not be drawn across the holes, where the ship can fly.
        float cover = -99;
        foreach (MeshData g in Models.Planet(shape, 32))
            for (int i = 0; i < g.Tris.Count; i += 3)
            {
                Vector3 mid = (g.Verts[g.Tris[i]] + g.Verts[g.Tris[i + 1]] + g.Verts[g.Tris[i + 2]]) / 3;
                if (CaveWalls.FromMouth(shape, mid) < 90) cover = Math.Max(cover, shape.Open(mid));
            }
        Check("no ground is drawn across a hole", cover < Tuning.GroundGap - 0.8, cover.ToString("0.0") + " m");
        Check("walls are where the rock is", off < 1, off.ToString("0.00") + " m");
        Check("walls never stand out as far as the ship can go", ship < Tuning.GroundGap - 0.8, ship.ToString("0.00") + " m");
        Check("walls face the open", inwards < tris / 200, inwards.ToString());
        int holes = 0; double high = -99;
        foreach (var e in edges.Where(e => e.Value == 1))
            foreach (long k in new[] { e.Key.Item1, e.Key.Item2 })
            {
                Vector3 v = at[k];
                if (CaveWalls.FromHole(shape, v) < CaveWalls.Cut + 5.5f || v.magnitude < 245) holes++;
                else high = Math.Max(high, shape.Clearance(v));
            }
        Check("no holes, and the only edges are tucked under the ground", holes == 0 && high < 0, holes + ", highest " + high.ToString("0.0") + " m");
    }

    static void Aiming()
    {
        var s = Started();
        var t = new Targeting();
        s.Enemies.Clear();
        Ship me = s.Ship;
        var ahead = new Enemy { Id = 1, Pos = me.Pos + me.Nose * 100 + me.Right * 10, Velocity = me.Right * 20 };
        var right = new Enemy { Id = 2, Pos = me.Pos + me.Right * 90 + me.Up * 10 };
        var behind = new Enemy { Id = 3, Kind = EnemyKind.Mutant, Pos = me.Pos - me.Nose * 80 - me.Right * 30 };
        s.Enemies.AddRange(new[] { ahead, right, behind });
        t.Update(s, default, View.Screen(me));
        Check("locks the enemy ahead", t.Lock == ahead);
        Vector3 lead = GameSim.LeadPoint(me.Pos, ahead);
        float hit = (lead - me.Pos).magnitude / Tuning.ShotSpeed;
        Check("a shot at the lead circle hits", (ahead.Pos + ahead.Velocity * hit - lead).magnitude < ahead.Radius);
        t.Update(s, lead - me.Pos, View.Screen(me));
        Check("crosshair closes when on target", t.OnTarget);
        Check("arrows for what is out of view", t.Threats.Count == 2, t.Threats.Count.ToString());
        Check("an enemy on screen has no arrow and no radar symbol, one off screen has both", t.InSight(ahead) && !t.InSight(right) && !t.InSight(behind));
        Check("arrow points right for right", t.Threats.Any(x => x.Kind == ThreatKind.Lander && Math.Cos(x.Angle) > 0.95));
        Check("arrow points left for behind and left", t.Threats.Any(x => x.Kind == ThreatKind.Mutant && Math.Cos(x.Angle) < -0.9));
        // Follow the arrow until each enemy is in view, the way a player would.
        bool found = true;
        foreach (Enemy e in new[] { right, behind })
        {
            s.Enemies.Clear(); s.Enemies.Add(e); e.Velocity = default;
            Vector3 pos = me.Pos, heading = me.Heading;
            int i = 0;
            for (t.Update(s, default, View.Screen(me)); t.Threats.Count > 0 && i < 72 * 5; i++)
            {
                float a = t.Threats[0].Angle;
                me.Step(new PilotInput { Steer = new Vector2(MathF.Cos(a), MathF.Sin(a)) }, s.Planet, Dt);
                t.Update(s, default, View.Screen(me));
            }
            if (!t.InSight(e)) found = false;
            me.Place(pos, heading);
        }
        Check("following an arrow brings the enemy into view", found);

        var far = new Enemy { Id = 4, Pos = Geo.Rotate(me.Pos, me.Right, 100) };
        s.Enemies.Clear(); s.Enemies.Add(far);
        t.Update(s, default, View.Screen(me));
        bool ahead4 = Vector3.Dot(Geo.Tangent(far.Pos, me.Up), me.Heading) > 0;
        Check("nothing locks through the planet", t.Lock == null && t.Threats.Count == 1, "distance " + (t.Threats.Count > 0 ? t.Threats[0].Distance.ToString("0") : "") + (ahead4 ? " ahead" : " behind"));

        s.Enemies.Clear();
        var carrier = new Enemy { Id = 5, State = EnemyState.Carry, Target = s.Humans[0], Pos = Geo.Rotate(me.Pos, me.Up, 0) + me.Right * 250 };
        s.Enemies.Add(new Enemy { Id = 6, Pos = me.Pos + me.Right * 60 }); s.Enemies.Add(carrier);
        t.Update(s, default, View.Screen(me));
        Check("abductions come first", t.Threats.Count > 0 && t.Threats[0].Carrying);
    
        // What counts as on screen, from a level ship.
        bool Seen(Vector3 to) { return Targeting.Sees(s, View.Screen(me), me.Pos + to, 0f); }
        me.Place(me.Up * (s.Planet.Height(me.Up) + 60f), me.Heading);
        Check("near the edge of the screen is on screen", Seen(me.Nose * 60 + me.Right * 70) && Seen(me.Nose * 60 - me.Right * 70) && Seen(me.Nose * 60 + me.Roof * 33));
        Check("past the edge of the screen is not", !Seen(me.Nose * 60 + me.Right * 85) && !Seen(me.Nose * 60 - me.Right * 85) && !Seen(me.Nose * 60 + me.Roof * 42));
        Check("behind the dashboard is not", !Seen(me.Nose * 60 - me.Roof * 28) && Seen(me.Nose * 60 - me.Roof * 8));
        Vector3 low = s.Planet.Ground(Geo.Rotate(me.Up, me.Right, 38));
        Check("over the horizon is not", !Targeting.Sees(s, View.Screen(me), low, 0f));
        // Looking over your shoulder in a headset.
        var side = new View { Eye = me.Pos, Forward = me.Right, Right = -me.Nose, Up = me.Roof, Width = 0.9f, Height = 0.9f };
        Check("follows where you look", Targeting.Sees(s, side, me.Pos + me.Right * 60, 0f) && !Targeting.Sees(s, side, me.Pos + me.Nose * 60, 0f));
        side.Forward = -me.Nose; side.Right = -me.Right;
        Check("the seat is in the way behind you", !Targeting.Sees(s, side, me.Pos - me.Nose * 60, 0f));

        s.Enemies.Clear();
        for (int i = 0; i < 12; i++) s.Enemies.Add(new Enemy { Id = 20 + i, Pos = me.Pos + Geo.Rotate(-me.Nose, me.Roof, i * 10 - 55) * 90 + me.Roof * (i * 13 % 60) });
        t.Update(s, default, View.Screen(me));
        Check("never more than two arrows on a side", t.Threats.Count(x => x.OnLeft) <= 2 && t.Threats.Count(x => !x.OnLeft) <= 2 && t.Threats.Count >= 2, t.Threats.Count.ToString());
    }

    static void Drawing()
    {
        var s = Started();
        var t = new Targeting();
        var ins = new Instruments();
        int most = 0; bool fine = true;
        for (int i = 0; i < 72 * 60; i++)
        {
            PilotInput input = Pilot(s);
            s.Step(input, Dt);
            t.Update(s, input.AimDir, View.Screen(s.Ship));
            ins.DrawScreens(s, t, Palette.All[0], i * Dt, Dt);
            ins.DrawHud(s, t, input, true, s.Ship.Pos, Palette.All[0], i * Dt);
            most = Math.Max(most, ins.Screens.Mesh.Verts.Count + ins.Hud.Mesh.Verts.Count);
            fine &= Finite(ins.Screens.Mesh) && Finite(ins.Hud.Mesh);
        }
        ins.DrawConsole(Palette.All[0]);
        Check("instruments draw cleanly for a minute of play", fine && Finite(ins.Console.Mesh), "at most " + most + " corners");

        // Everything on the screens must stay on the glass.
        List<Vector2> glass = Dashboard.Glass(0);
        double last = -99; bool star = true;
        for (int i = 0; i < glass.Count; i++)
        {
            double a = Math.Atan2(glass[i].x, -glass[i].y);
            if (i > 0 && i <= glass.Count / 2 && a < last - 1e-4) star = false;
            last = a;
        }
        Check("glass shape can be filled from its middle", star);
        var dials = new Instruments(); dials.DrawConsole(Palette.All[0]);
        Check("the fixed part of the console stays light", Finite(dials.Console.Mesh) && dials.Console.Mesh.Verts.Count < 12000, dials.Console.Mesh.Verts.Count + " corners");
        float bend = 0;
        for (float x = -1600; x <= 1600; x += 40) for (float y = -500; y <= 500; y += 40)
            {
            Vector3 mid = Dashboard.Point(x, y, 0), up = Dashboard.Normal(x, y);
            bend = Math.Max(bend, Vector3.Dot(mid - (Dashboard.Point(x - 32, y, 0) + Dashboard.Point(x + 32, y, 0)) * 0.5f, up));
            bend = Math.Max(bend, Vector3.Dot(mid - (Dashboard.Point(x, y - 32, 0) + Dashboard.Point(x, y + 32, 0)) * 0.5f, up));
        }
        Check("instruments lie flat on the console", bend < 0.0008f, (bend * 1000).ToString("0.00") + " mm");
        byte[] rock = MoonTexture.Build(256, 3);
        Check("moon texture has light and shade", rock.Where((v, i) => i % 4 == 2).Average(v => (double)v) is > 90 and < 220);
    }

    /// <summary>A simple computer pilot plays whole games, to find crashes, stalls and wild difficulty.</summary>
    static void Bot()
    {
        var waves = new List<int>();
        bool finite = true, consistent = true, stalled = false;
        float rescues = 0, abductions = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            var s = Started(seed);
            float waveStart = 0; int wave = 1, frame = 0;
            for (; frame < 72 * 60 * 12 && s.Phase != Phase.GameOver; frame++)
            {
                s.Step(Pilot(s), Dt);
                rescues += s.Events.Count(e => e.Type == SimEventType.HookGrab);
                abductions += s.Events.Count(e => e.Type == SimEventType.Abduct);
                if (s.Wave != wave) { wave = s.Wave; waveStart = s.Clock; }
                if (s.Clock - waveStart > 400) stalled = true;
                if (float.IsNaN(s.Ship.Pos.sqrMagnitude) || s.Enemies.Any(e => float.IsNaN(e.Pos.sqrMagnitude))) finite = false;
                if (s.Aboard != s.Humans.Count(h => h.State == HumanState.Aboard)) consistent = false;
                if (s.Humans.Any(h => h.State == HumanState.Carried && (h.Carrier == null || !h.Carrier.Alive || h.Carrier.Target != h))) consistent = false;
                if (s.Humans.Any(h => h.State == HumanState.Hooked && s.Hook.Held != h)) consistent = false;
            }
            waves.Add(s.Wave);
            Say("      bot game " + seed + ": wave " + s.Wave + ", score " + s.Score + ", " + (frame * Dt / 60).ToString("0.0") + " min, people left " + s.HumansAlive);
        }
        Check("positions stay valid", finite);
        Check("nobody gets stuck between states", consistent);
        Check("no wave ever stalls", !stalled);
        Check("bot reaches at least wave 2 on average", waves.Average() >= 2, waves.Average().ToString("0.0"));
        Check("abductions and rescues both happen", abductions > 10 && rescues > 3, abductions + " abductions, " + rescues + " grabs");
    }

    static PilotInput Pilot(GameSim s)
    {
        Ship me = s.Ship;
        Human save = s.Humans.Where(h => h.State == HumanState.Falling).OrderBy(h => (h.Pos - me.Pos).sqrMagnitude).FirstOrDefault();
        Enemy foe = s.Enemies.OrderBy(e => (e.Pos - me.Pos).magnitude - (e.State == EnemyState.Carry ? 150 : 0)).FirstOrDefault();
        Vector3 goal = save != null ? save.Pos : foe != null ? foe.Pos : me.Pos + me.Heading;
        Vector3 to = goal - me.Pos;
        float dist = to.magnitude;
        // Follow the surface when the goal is beyond the horizon.
        Vector3 flat = Geo.Tangent(goal, me.Up);
        Vector3 aim = dist < 150 ? to.normalized : (flat + me.Up * Mathf.Clamp((375 - me.Pos.magnitude) * 0.01f, -0.4f, 0.4f)).normalized;
        float x = Vector3.Dot(aim, me.Right), y = Vector3.Dot(aim, me.Roof), z = Vector3.Dot(aim, me.Nose);
        var input = new PilotInput
        {
            Steer = new Vector2(Mathf.Clamp(z < 0 ? (x < 0 ? -1 : 1) : x * 3, -1, 1), Mathf.Clamp(y * 3, -1, 1)),
            Throttle = dist < 45 ? 0.1f : z > 0.3f ? 0.9f : 0.3f,
            Strafe = Mathf.Sin(s.Clock * 1.3f) * 0.6f,
            Fire = foe != null && Geo.AngleDeg(me.Nose, foe.Pos - me.Pos) < 12 && (foe.Pos - me.Pos).magnitude < 230,
            Hook = save != null && dist < 70, HookDir = save != null ? to : default,
            Bomb = s.Enemies.Count(e => (e.Pos - me.Pos).magnitude < 80) >= 4
        };
        if (s.Aboard > 0 && save == null && s.Enemies.All(e => (e.Pos - me.Pos).magnitude > 120))
        {
            input.Throttle = 0.3f; input.Steer = new Vector2(0, s.Planet.Clearance(me.Pos) > 12 ? -1 : 1);
        }
        return input;
    }

    static void Meshes()
    {
        var closed = new Dictionary<string, MeshData>
        {
            {"lander", Models.Lander()}, {"mutant", Models.Mutant()}, {"lander far away", Models.Lander(true)}, {"mutant far away", Models.Mutant(true)}, {"person far away", Models.Human(false, 1, true)}, {"person walking", Models.Human(false, 1)}, {"person in the air", Models.Human(true, 3)}, {"open hand", Models.Hand(true)}, {"closed hand", Models.Hand(false)},
            {"laser", Models.Laser()}, {"enemy shot", Models.EnemyShot()}, {"ball", Models.Ball(3)}, {"bomb button", Models.BombCap()}, {"throttle", Models.Throttle()}, {"pad", Models.Pad(18, 186)}, {"shelter", Models.Shelter(7.5f)}
        };
        foreach (var kv in closed)
        {
            // With clockwise-front triangles, a closed shape has positive volume when no face is inside out.
            MeshData m = kv.Value; float vol = 0;
            for (int i = 0; i < m.Tris.Count; i += 3) vol += Vector3.Dot(m.Verts[m.Tris[i]], Vector3.Cross(m.Verts[m.Tris[i + 1]], m.Verts[m.Tris[i + 2]])) / 6;
            Check("mesh " + kv.Key, vol > 0 && Finite(m), m.Tris.Count / 3 + " triangles");
        }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        MeshData shaded = Occlusion.Bake(Models.Lander(), 1.3f), plain = Occlusion.Bake(Models.Ball(3), 1f);
        Check("gaps are darker than open hull", shaded.Open.Min() < 0.5f && shaded.Open.Max() > 0.99f && plain.Open.Min() > 0.99f, "darkest " + shaded.Open.Min().ToString("0.00") + ", " + clock.ElapsedMilliseconds + " ms");
        var step = Models.Human(true, 5); Occlusion.Share(step, Occlusion.Bake(Models.Human(false, 0), 0.45f), 0.45f);
        Check("every step of a person has the same corners", step.Open.Length == Models.Human(false, 0).Verts.Count && step.Verts.Count == step.Open.Length, step.Verts.Count + " corners");
        byte[] hull = HullTexture.Build(256, 4); int seams = 0;
        for (int i = 1; i < hull.Length; i += 4) if (hull[i] > 128) seams++;
        Check("hull texture has seams, and not too many", seams > 600 && seams < 256 * 256 / 8, seams + " of " + 256 * 256 + " dots");
        var shape = new PlanetShape(5);
        List<MeshData> planet = Models.Planet(shape, 32);
        int bad = 0; float gap = 0;
        foreach (MeshData m in planet)
            for (int i = 0; i < m.Tris.Count; i += 3)
            {
                Vector3 a = m.Verts[m.Tris[i]], b = m.Verts[m.Tris[i + 1]], c = m.Verts[m.Tris[i + 2]], mid = (a + b + c) / 3;
                // The edge around a hole is folded straight down, so upright is fine there.
                if (Vector3.Dot(Vector3.Cross(b - a, c - a).normalized, mid.normalized) <= (CaveWalls.FromHole(shape, mid) < 20 ? -0.05f : 0)) bad++;
                gap = Math.Max(gap, mid.magnitude - shape.Height(mid.normalized));
            }
        Check("planet faces outwards", bad == 0, planet.Sum(m => m.Tris.Count / 3) + " triangles");
        Check("drawn ground never rises above the ship's floor", gap < Tuning.GroundGap - 0.5f, gap.ToString("0.00") + " m");
        float lo = 999, hi = 0;
        var rng = new System.Random(1);
        for (int i = 0; i < 20000; i++) { float h = shape.Height(Geo.RandomDir(rng)); lo = Math.Min(lo, h); hi = Math.Max(hi, h); }
        Check("hills and pits are in range", lo > 250 && hi < 335, lo.ToString("0") + " to " + hi.ToString("0"));
        Check("cockpit, rocks, stars", Finite(Models.Cockpit()) && Finite(Models.Rocks(shape, 7)) && Finite(Models.Stars(1)), Models.Cockpit().Tris.Count / 3 + " and " + Models.Rocks(shape, 7).Tris.Count / 3 + " triangles");
    }

    static bool Finite(MeshData m) => m.Verts.Count > 0 && m.Verts.All(v => !float.IsNaN(v.sqrMagnitude)) && m.Normals.All(n => n.magnitude > 0.5f);

    static void Font()
    {
        string root = AppContext.BaseDirectory;
        while (root != null && !Directory.Exists(Path.Combine(root, "Assets"))) root = Path.GetDirectoryName(root);
        var missing = new HashSet<char>();
        foreach (string f in new[] { "GameRunner.cs", "CockpitView.cs", "PauseMenu.cs" })
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(root, "Assets/Scripts/Game", f)), "\"([A-Z0-9 +\\-./:!,?'%>]+)\""))
                foreach (char c in m.Groups[1].Value) if (!SegmentFont.Has(c)) missing.Add(c);
        foreach (Palette p in Palette.All) foreach (char c in p.Name) if (!SegmentFont.Has(c)) missing.Add(c);
        Check("every character on screen exists in the font", missing.Count == 0, string.Join(" ", missing));
    }

    // Machado et al. 2009, full-strength simulation, applied to linear light.
    static readonly Dictionary<string, float[]> Vision = new Dictionary<string, float[]>
    {
        {"normal", new[] {1f,0,0, 0,1,0, 0,0,1}},
        {"protanopia", new[] {0.152286f,1.052583f,-0.204868f, 0.114503f,0.786281f,0.099216f, -0.003882f,-0.048116f,1.051998f}},
        {"deuteranopia", new[] {0.367322f,0.860646f,-0.227968f, 0.280085f,0.672501f,0.047413f, -0.011820f,0.042940f,0.968881f}},
        {"tritanopia", new[] {1.255528f,-0.076749f,-0.178779f, -0.078411f,0.930809f,0.147602f, 0.004733f,0.691367f,0.303900f}}
    };

    static float Luminance(Color c, float[] m)
    {
        float L(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        float r = L(c.r), g = L(c.g), b = L(c.b);
        float R = Mathf.Clamp01(m[0] * r + m[1] * g + m[2] * b), G = Mathf.Clamp01(m[3] * r + m[4] * g + m[5] * b), B = Mathf.Clamp01(m[6] * r + m[7] * g + m[8] * b);
        return 0.2126f * R + 0.7152f * G + 0.0722f * B;
    }

    static float Contrast(Color a, Color b, float[] m)
    {
        float x = Luminance(a, m) + 0.05f, y = Luminance(b, m) + 0.05f;
        return Math.Max(x, y) / Math.Min(x, y);
    }

    static void Colours()
    {
        foreach (Palette p in Palette.All)
            foreach (var v in Vision)
            {
                float worst = 99; string which = "";
                foreach (var thing in new Dictionary<string, Color[]> { {"human", new[] { p.Human, p.HumanEdge }}, {"lander", new[] { p.Lander, p.LanderEdge }}, {"mutant", new[] { p.Mutant, p.MutantEdge }}, {"enemy shot", new[] { p.EnemyShot, p.EnemyShotEdge }}, {"laser", new[] { p.Laser }}, {"base", new[] { p.PadLight }}, {"text", new[] { p.Text }} })
                    // Every object has a bright rim, so either the paint or the rim has to stand out.
                    foreach (Color back in new[] { p.Space, p.Ground, p.Rock, p.BandRock })
                    {
                        float c = thing.Value.Max(x => Contrast(x, back, v.Value));
                        if (c < worst) { worst = c; which = thing.Key; }
                    }
                Check(p.Name + ", " + v.Key + ": contrast at least 4.5", worst >= 4.5f, "lowest " + worst.ToString("0.0") + ", " + which);
                float dial = new[] { p.Lander, p.Mutant, p.Text, p.Warning, p.Shield, p.Home }.Min(c => Contrast(c, p.Glass, v.Value));
                Check(p.Name + ", " + v.Key + ": instruments at least 4.5", dial >= 4.5f, dial.ToString("0.0"));
            }
    }

    static void Sounds(string folder)
    {
        bool good = true; string worst = "";
        foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
        {
            float[] x = SoundBank.Create(s);
            float peak = x.Max(v => Math.Abs(v)); double rms = Math.Sqrt(x.Average(v => (double)v * v));
            bool ok = peak <= 1f && peak > 0.3f && rms > 0.02 && x.All(v => !float.IsNaN(v));
            float jump = 0;
            if (SoundBank.IsLoop(s)) jump = Math.Abs(x[0] - x[x.Length - 1]);
            else ok &= Math.Abs(x[x.Length - 1]) < 0.01f;
            if (!ok) { good = false; worst += s + " peak " + peak + " rms " + rms + " jump " + jump + "; "; }
            if (folder != null) WriteWav(Path.Combine(folder, s + ".wav"), x);
        }
        Check("sounds are clean and audible", good, worst);
    }

    static void WriteWav(string path, float[] x)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var w = new BinaryWriter(File.Create(path));
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + x.Length * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SoundBank.Rate); w.Write(SoundBank.Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(x.Length * 2);
        foreach (float v in x) w.Write((short)(v * 32767));
    }
}
