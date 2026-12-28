using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.JavaScript;
using HollowPlanet.Core;
using UnityEngine;

/// <summary>
/// Runs the game's own rules in a web page. The page sends the controls once per frame and gets back plain
/// numbers: where everything is, what happened, and the shapes on the instruments.
/// Three.js looks down -Z and Unity down +Z, so Z changes sign on the way out.
/// </summary>
public static partial class Bridge
{
    // Must match KINDS in game.js.
    const int Walk = 0, Flail = Walk + Models.StepFrames, Lander = Flail + Models.StepFrames, Mutant = Lander + 1, Laser = Lander + 2, EnemyShot = Lander + 3,
        Shadow = Lander + 4, HandOpen = Lander + 5, HandClosed = Lander + 6, Rope = Lander + 7, Shockwave = Lander + 8, Cap = Lander + 9, Lever = Lander + 10;
    public const int ThingSize = 14, MaxThings = 400, EventSize = 6;

    static readonly float[] state = GC.AllocateArray<float>(64, true), things = GC.AllocateArray<float>(ThingSize * MaxThings, true), events = GC.AllocateArray<float>(EventSize * 128, true);
    static readonly float[] verts = GC.AllocateArray<float>(7 * 40000, true);
    static readonly int[] tris = GC.AllocateArray<int>(3 * 40000, true);

    // Written by the page while a headset is on. Everything is measured from the ship, with Z turned round:
    // 0 on, 1 eye, 4 looking, 7 up, 10 half width, 11 half height, then for the right and the left hand: tracked, place (3), pointing (3).
    static readonly float[] worn = GC.AllocateArray<float>(32, true);
    const int RightHand = 12, LeftHand = 19;
    static float capDown;
    static bool capReady = true;

    static GameSim sim;
    static Targeting aim = new Targeting();
    static readonly Instruments instruments = new Instruments();
    static Palette palette = Palette.All[0];
    static readonly Dictionary<int, Vector3[]> poses = new Dictionary<int, Vector3[]>();
    static readonly List<int> gone = new List<int>();
    static int count, eventCount;
    static float clock;
    static Frame button, lever;

    public static void Main() { }

    [JSExport] internal static void Init(int seed)
    {
        sim = new GameSim(seed);
        button = Dashboard.Mount(Dashboard.ButtonSpot);
        lever = Dashboard.Mount(Dashboard.ThrottleSpot);
    }

    [JSExport] internal static unsafe int Address(int which)
    {
        fixed (float* s = state, t = things, e = events, v = verts, w = worn) fixed (int* i = tris)
            return which switch { 0 => (int)s, 1 => (int)t, 2 => (int)e, 3 => (int)v, 4 => (int)i, _ => (int)w };
    }

    [JSExport] internal static void SetCurve(bool on) { Ship.FollowCurve = on; }

    [JSExport] internal static void SetPalette(int index) { palette = Palette.All[index]; }

    /// <summary>Radar icon size, 1 to 5.</summary>
    [JSExport] internal static void SetIcons(int size) { instruments.IconScale = 0.7f + 0.15f * size; }

    static Vector3 Worn(int i) { return new Vector3(worn[i], worn[i + 1], -worn[i + 2]); }
    static Vector3 FromShip(Vector3 v) { Ship me = sim.Ship; return me.Right * v.x + me.Roof * v.y + me.Nose * v.z; }

    /// <summary>True on the frame a hand pushes the big button down. It must lift off before it works again. The same as in CockpitView.cs.</summary>
    static bool Slapped(float dt)
    {
        bool touching = worn[0] > 0f && (Touching(RightHand) || Touching(LeftHand));
        capDown = Mathf.MoveTowards(capDown, touching ? 1f : 0f, dt * 9f);
        if (!touching) { if (capDown <= 0f) capReady = true; return false; }
        if (!capReady) return false;
        capReady = false;
        return true;
    }

    static bool Touching(int hand)
    {
        if (worn[hand] <= 0f) return false;
        Vector3 d = Worn(hand + 1) - button.O;
        float height = Vector3.Dot(d, button.Y);
        return (d - button.Y * height).magnitude < 0.085f && height < 0.08f && height > -0.08f;
    }

    /// <summary>A palette colour as 0xRRGGBB.</summary>
    [JSExport] internal static string Colours(int index)
    {
        Palette p = Palette.All[index];
        string Hex(string name, Color c) => name + ":" + (Byte(c.r) << 16 | Byte(c.g) << 8 | Byte(c.b)) + ";";
        return Hex("Space", p.Space) + Hex("Ground", p.Ground) + Hex("GroundShade", p.GroundShade) + Hex("Rock", p.Rock) + Hex("Band", p.Band) + Hex("BandRock", p.BandRock)
            + Hex("Pad", p.Pad) + Hex("PadLight", p.PadLight) + Hex("Human", p.Human) + Hex("HumanAccent", p.HumanAccent) + Hex("HumanEdge", p.HumanEdge)
            + Hex("Lander", p.Lander) + Hex("LanderAccent", p.LanderAccent) + Hex("LanderEdge", p.LanderEdge) + Hex("Mutant", p.Mutant) + Hex("MutantAccent", p.MutantAccent)
            + Hex("MutantEdge", p.MutantEdge) + Hex("Laser", p.Laser) + Hex("EnemyShot", p.EnemyShot) + Hex("EnemyShotEdge", p.EnemyShotEdge) + Hex("Hook", p.Hook)
            + Hex("HookAccent", p.HookAccent) + Hex("HookEdge", p.HookEdge) + Hex("Cockpit", p.Cockpit) + Hex("CockpitAccent", p.CockpitAccent) + Hex("Metal", p.Metal)
            + Hex("Text", p.Text) + Hex("Warning", p.Warning) + Hex("Bomb", p.Bomb);
    }

    static int Byte(float f) { return (int)(Mathf.Clamp01(f) * 255f + 0.5f); }

    [JSExport] internal static void Start()
    {
        eventCount = 0;
        sim.StartGame();
        Collect();
    }

    /// <summary>One frame. Buttons: 1 fire, 2 hand, 4 bomb, 8 turn around.</summary>
    [JSExport] internal static void Step(float dt, float throttle, float strafe, float steerX, float steerY, int buttons, float halfWidth, float halfHeight, float tilt, bool paused)
    {
        clock += dt;
        var input = new PilotInput
        {
            Throttle = throttle, Strafe = strafe, Steer = new Vector2(steerX, steerY),
            Fire = (buttons & 1) != 0, Hook = (buttons & 2) != 0, Bomb = (buttons & 4) != 0, Flip = (buttons & 8) != 0
        };
        bool headset = worn[0] > 0f;
        if (headset)
        {
            if (worn[RightHand] > 0f) input.AimDir = FromShip(Worn(RightHand + 4));
            if (worn[LeftHand] > 0f) input.HookDir = FromShip(Worn(LeftHand + 4));
        }
        input.Bomb |= Slapped(dt);
        if (!paused) { sim.Step(input, dt); Collect(); }

        count = 0;
        Draw(dt);
        Ship me = sim.Ship;
        var view = new View { Eye = me.Pos, Forward = Geo.Rotate(me.Nose, me.Right, tilt), Right = me.Right, Up = Geo.Rotate(me.Roof, me.Right, tilt), Width = halfWidth, Height = halfHeight };
        if (headset)
        {
            Vector3 ahead = FromShip(Worn(4)).normalized, up = FromShip(Worn(7)).normalized;
            view = new View { Eye = me.Pos + FromShip(Worn(1)), Forward = ahead, Right = Vector3.Cross(up, ahead), Up = up, Width = worn[10], Height = worn[11] };
        }
        aim.Update(sim, input.AimDir, view);
        instruments.DrawScreens(sim, aim, palette, clock, dt);
        instruments.DrawHud(sim, aim, input, sim.Hook.State == HookState.Idle && sim.Aboard < Tuning.Seats, view.Eye, palette, clock);
        Report();
    }

    static void Collect()
    {
        foreach (SimEvent e in sim.Events)
        {
            if (e.Type == SimEventType.BombEmpty) instruments.FlashBombs();
            if (e.Type == SimEventType.HookFull) instruments.FlashSeats();
            if (eventCount >= 128) return;
            int i = eventCount++ * EventSize;
            events[i] = (float)e.Type; events[i + 1] = e.Pos.x; events[i + 2] = e.Pos.y; events[i + 3] = -e.Pos.z; events[i + 4] = e.Value; events[i + 5] = (float)e.Kind;
        }
    }

    [JSExport] internal static void ClearEvents() { eventCount = 0; }

    static void Report()
    {
        Ship me = sim.Ship;
        int n = 0;
        void Put(float v) { state[n++] = v; }
        void PutV(Vector3 v) { Put(v.x); Put(v.y); Put(-v.z); }
        PutV(me.Pos); PutV(me.Right); PutV(me.Roof); PutV(me.Nose);                                  // 0 to 11
        Put(count); Put(eventCount); Put((float)sim.Phase); Put(sim.PhaseTime);                         // 12 to 15
        Put(sim.Score); Put(sim.Wave); Put(sim.HumansAlive); Put(sim.WaveBonus);                        // 16 to 19
        Put(sim.EnemiesLeft); Put(sim.Invulnerable); Put(me.Velocity.magnitude / Tuning.MaxSpeed);      // 20 to 22
        Put(sim.Planet.Depth(me.Pos)); Put(sim.Shields);                                                // 23, 24
        Put(sim.Planet.Underground(me.Pos) || CaveWalls.FromMouth(sim.Planet, me.Pos) < 150f ? 1 : 0);  // 25
        Put(sim.Blast.Active ? 1f - sim.Blast.Radius / Tuning.BombRange : 0f);                          // 26
        // The nearest enemies, for their engine sounds.
        near.Clear(); near.AddRange(sim.Enemies);
        Vector3 at = me.Pos;
        near.Sort((a, b) => (a.Pos - at).sqrMagnitude.CompareTo((b.Pos - at).sqrMagnitude));
        for (int i = 0; i < 4; i++)                                                                     // 27 to 42
        {
            bool on = i < near.Count;
            Put(on ? (near[i].Kind == EnemyKind.Lander ? 1 : 2) : 0); PutV(on ? near[i].Pos : at);
        }
        Put(me.Turning);                                                                                // 43
    }

    static readonly List<Enemy> near = new List<Enemy>();

    // ------------------------------------------------------------------ the world

    static void Thing(int kind, Vector3 pos, Vector3 forward, Vector3 up, Vector3 size, int id = 0)
    {
        if (count >= MaxThings) return;
        Vector3 f = forward.normalized, r = Vector3.Cross(up, f).normalized, u = Vector3.Cross(f, r);
        int i = count++ * ThingSize;
        things[i] = kind; things[i + 1] = id;
        r = r * size.x; u = u * size.y; f = f * size.z;
        // The models had their own Z turned round too, so only the parts that mix Z with X or Y change sign.
        things[i + 2] = r.x; things[i + 3] = r.y; things[i + 4] = -r.z;
        things[i + 5] = u.x; things[i + 6] = u.y; things[i + 7] = -u.z;
        things[i + 8] = -f.x; things[i + 9] = -f.y; things[i + 10] = f.z;
        things[i + 11] = pos.x; things[i + 12] = pos.y; things[i + 13] = -pos.z;
    }

    static readonly Vector3 One = new Vector3(1f, 1f, 1f);

    static void Draw(float dt)
    {
        float t = clock;
        foreach (Human h in sim.Humans)
        {
            if (h.State == HumanState.Aboard || !h.Alive) continue;
            bool air = h.State != HumanState.Walking;
            int frame = (int)((t * (air || (h.Home >= 0 && h.Trail < Human.Arrived) ? 1.6f : 0.95f) + h.Id * 0.37f) * Models.StepFrames) % Models.StepFrames;
            Vector3 up = h.Pos.normalized, ahead = Geo.Tangent(h.Heading, up);
            if (h.State == HumanState.Falling)
            {
                Vector3 side = Vector3.Cross(up, ahead);
                float pitch = Mathf.Sin(t * 2.1f + h.Id) * 35f, roll = Mathf.Sin(t * 2.7f + h.Id) * 30f;
                ahead = Geo.Rotate(ahead, side, pitch); up = Geo.Rotate(Geo.Rotate(up, side, pitch), ahead, roll);
            }
            Thing((air ? Flail : Walk) + frame, h.Pos, ahead, up, One);
            Shade(h.Pos, 1.7f);
        }

        float follow = 1f - Mathf.Exp(-5f * dt);
        foreach (Enemy e in sim.Enemies)
        {
            Vector3 up = e.Pos.normalized, ahead = Geo.Tangent(e.Velocity, up), nose, roof;
            float wave = t + e.Seed;
            if (e.Kind == EnemyKind.Lander)
            {
                float level = Vector3.Dot(e.Velocity, ahead);
                if (level < 3f) ahead = Geo.Rotate(Geo.AnyTangent(up), up, wave * 25f % 360f);
                Vector3 side = Vector3.Cross(up, ahead);
                float lean = Mathf.Min(level, 30f) * 0.7f + Mathf.Sin(wave * 1.3f) * 3f;
                nose = Geo.Rotate(ahead, side, lean);
                roof = Geo.Rotate(Geo.Rotate(up, side, lean), nose, Mathf.Sin(wave * 1.9f) * 5f);
            }
            else
            {
                nose = e.Velocity.sqrMagnitude > 1f ? e.Velocity.normalized : ahead;
                if (Mathf.Abs(Vector3.Dot(nose, up)) > 0.95f) nose = ahead;
                roof = Geo.Rotate(Geo.Tangent(up, nose), nose, Mathf.Sin(wave * 2.3f) * 50f);
            }
            Vector3[] pose;
            if (!poses.TryGetValue(e.Id, out pose)) poses[e.Id] = pose = new[] { nose, roof };
            pose[0] = Vector3.Lerp(pose[0], nose, follow); pose[1] = Vector3.Lerp(pose[1], roof, follow);
            // Half-way through a turn on the spot there is no direction left.
            if (Vector3.Cross(pose[1], pose[0]).sqrMagnitude < 0.05f) { pose[0] = nose; pose[1] = roof; }
            Thing(e.Kind == EnemyKind.Lander ? Lander : Mutant, e.Pos, pose[0], pose[1], One);
            Shade(e.Pos, 4f);
        }
        if (poses.Count > sim.Enemies.Count)
        {
            gone.Clear();
            foreach (int id in poses.Keys) if (!sim.Enemies.Exists(e => e.Id == id)) gone.Add(id);
            foreach (int id in gone) poses.Remove(id);
        }

        foreach (Shot s in sim.Shots)
        {
            if (s.Friendly) { Thing(Laser, s.Pos, s.Velocity, sim.Ship.Roof, One); continue; }
            Vector3 up = s.Pos.normalized, side = Geo.AnyTangent(up);
            Thing(EnemyShot, s.Pos, Geo.Rotate(side, up, (t * 300f + s.Id * 50f) % 360f), Geo.Rotate(up, side, t * 220f % 360f), One);
        }

        Ship me = sim.Ship;
        Hook k = sim.Hook;
        if (k.State != HookState.Idle)
        {
            Vector3 from = me.Pos - me.Roof * 1.4f, along = k.Pos - from;
            if (along.sqrMagnitude < 0.01f) along = me.Nose;
            Vector3 up = Mathf.Abs(Vector3.Dot(along.normalized, me.Roof)) > 0.98f ? me.Nose : me.Roof;
            Thing(k.Held == null ? HandOpen : HandClosed, k.Pos, along, up, One);
            Thing(Rope, from, along, up, new Vector3(0.07f, 0.07f, along.magnitude));
        }
        if (sim.Blast.Active) Thing(Shockwave, sim.Blast.Center, me.Nose, me.Roof, One * sim.Blast.Radius);

        // Moving parts of the cockpit.
        Vector3 World(Vector3 v) { return me.Right * v.x + me.Roof * v.y + me.Nose * v.z; }
        Thing(Cap, me.Pos + World(button.O + button.Y * (0.015f - 0.018f * capDown)), World(button.Z), World(button.Y), One);
        float speed = Mathf.Clamp(Vector3.Dot(me.Velocity, me.Nose) / Tuning.MaxSpeed, -0.3f, 1f), tip = -28f + 56f * speed;
        Vector3 x = Vector3.Cross(lever.Y, lever.Z);
        Thing(Lever, me.Pos + World(lever.O), World(Geo.Rotate(lever.Z, x, tip)), World(Geo.Rotate(lever.Y, x, tip)), One);
    }

    static void Shade(Vector3 pos, float size)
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
        Thing(Shadow, floor + normal * 0.25f, Geo.AnyTangent(normal), normal, One * (size * (1f - height / 110f)));
    }

    // ------------------------------------------------------------------ shapes that change

    /// <summary>Copies a flat shape out. The answer is the number of corners times 100000 plus the number of triangles.</summary>
    static double Copy(MeshData m)
    {
        int v = Math.Min(m.Verts.Count, 40000), t = m.Tris.Count;
        if (v < m.Verts.Count || t > tris.Length) return 0;
        for (int i = 0, o = 0; i < v; i++)
        {
            Vector3 p = m.Verts[i]; Color c = m.Colors[i];
            verts[o++] = p.x; verts[o++] = p.y; verts[o++] = -p.z; verts[o++] = c.r; verts[o++] = c.g; verts[o++] = c.b; verts[o++] = c.a;
        }
        for (int i = 0; i < t; i++) tris[i] = m.Tris[i];
        return v * 100000.0 + t / 3;
    }

    /// <summary>0 is the fixed part of the console, 1 the instruments, 2 the marks on the canopy.</summary>
    [JSExport] internal static double Shape(int which)
    {
        if (which == 0) instruments.DrawConsole(palette);
        return Copy(which == 0 ? instruments.Console.Mesh : which == 1 ? instruments.Screens.Mesh : instruments.Hud.Mesh);
    }

    [JSExport] internal static double Text(string text) { return Copy(SegmentFont.Build(text, true)); }

    /// <summary>Puts the ship somewhere, for test pictures: 0 the ramp, 1 a base, 2 a tunnel.</summary>
    [JSExport] internal static void Place(int where)
    {
        Cave c = sim.Planet.Cave;
        if (where == 0) { Vector3 m = sim.Planet.Mouths[0].Dir, a = Geo.Tangent(c.Halls[0].Dir, m); sim.Ship.Place((m * 300f - a * 105f).normalized * 345f, a); }
        else if (where == 1) sim.Ship.Place(c.Halls[0].Spot(38f, -6f, 15f), -c.Halls[0].Along);
        else sim.Ship.Place(c.Paths[2][10], c.Paths[2][11] - c.Paths[2][10]);
    }
}
