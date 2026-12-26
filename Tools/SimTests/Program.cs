using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HollowPlanet.Core;
using UnityEngine;

/// <summary>Checks the game rules without Unity. Run: dotnet run --project Tools/SimTests [folder for sound files]</summary>
static class Program
{
    static int failed;
    const float Dt = 1f / 72f;

    static void Check(string name, bool ok, string detail = "")
    {
        if (!ok) failed++;
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (detail == "" ? "" : "  (" + detail + ")"));
    }

    static int Main(string[] args)
    {
        Flight(); Rescue(); Snatch(); Falls(); Bomb(); DropOffAndCrash(); PlanetLost();
        Bot(); Meshes(); Font(); Colours(); Sounds(args.Length > 0 ? args[0] : null);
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
            Console.WriteLine("      bot game " + seed + ": wave " + s.Wave + ", score " + s.Score + ", " + (frame * Dt / 60).ToString("0.0") + " min, people left " + s.HumansAlive);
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
            {"lander", Models.Lander()}, {"mutant", Models.Mutant()}, {"human", Models.Human()}, {"open hand", Models.Hand(true)}, {"closed hand", Models.Hand(false)},
            {"cockpit", Models.Cockpit()}, {"laser", Models.Laser()}, {"ball", Models.Ball(3)}, {"radar human", Models.RadarHuman()}, {"bomb button", Models.BombCap()}, {"radar lander", Models.RadarLander()}, {"gate", Models.Gate(27)}
        };
        foreach (var kv in closed)
        {
            // With clockwise-front triangles, a closed shape has positive volume when no face is inside out.
            MeshData m = kv.Value; float vol = 0;
            for (int i = 0; i < m.Tris.Count; i += 3) vol += Vector3.Dot(m.Verts[i], Vector3.Cross(m.Verts[i + 1], m.Verts[i + 2])) / 6;
            Check("mesh " + kv.Key, vol > 0 && Finite(m), m.Tris.Count / 3 + " triangles");
        }
        var shape = new PlanetShape(5);
        List<MeshData> planet = Models.Planet(shape, 5);
        int bad = 0; float gap = 0;
        foreach (MeshData m in planet)
            for (int i = 0; i < m.Tris.Count; i += 3)
            {
                Vector3 mid = (m.Verts[i] + m.Verts[i + 1] + m.Verts[i + 2]) / 3;
                if (Vector3.Dot(m.Normals[i], mid) <= 0) bad++;
                gap = Math.Max(gap, mid.magnitude - shape.Height(mid.normalized));
            }
        Check("planet faces outwards", bad == 0, planet.Sum(m => m.Tris.Count / 3) + " triangles");
        Check("drawn ground never rises above the ship's floor", gap < Tuning.GroundGap - 0.5f, gap.ToString("0.00") + " m");
        float lo = 999, hi = 0;
        var rng = new System.Random(1);
        for (int i = 0; i < 20000; i++) { float h = shape.Height(Geo.RandomDir(rng)); lo = Math.Min(lo, h); hi = Math.Max(hi, h); }
        Check("hills and pits are in range", lo > 250 && hi < 335, lo.ToString("0") + " to " + hi.ToString("0"));
        Check("gate, crystals, stars", Finite(Models.Gate(27)) && Finite(Models.Crystals(shape, 7)) && Finite(Models.Stars(1)));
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
                foreach (var thing in new Dictionary<string, Color> { {"human", p.Human}, {"lander", p.Lander}, {"mutant", p.Mutant}, {"enemy shot", p.EnemyShot}, {"laser", p.Laser}, {"text", p.Text}, {"warning", p.Warning} })
                    foreach (Color back in new[] { p.Space, p.Ground })
                    {
                        float c = Contrast(thing.Value, back, v.Value);
                        if (c < worst) { worst = c; which = thing.Key; }
                    }
                Check(p.Name + ", " + v.Key + ": contrast at least 4.5", worst >= 4.5f, "lowest " + worst.ToString("0.0") + ", " + which);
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
