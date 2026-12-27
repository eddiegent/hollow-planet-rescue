using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// Draws everything the pilot reads: the dashboard and the marks on the view ahead. There are no words,
    /// only symbols and numbers. A triangle is a lander, a star is a mutant and a figure is a person,
    /// everywhere they appear.
    /// </summary>
    public class Instruments
    {
        public readonly Panel Console = new Panel(), Screens = new Panel(), Hud = new Panel();
        /// <summary>Size of radar symbols, 1 for normal.</summary>
        public float IconScale = 1f;

        // The view ahead is laid out on a sheet this far away, where one unit is about a pixel on a 1440 wide screen.
        const float Far = 40f, Pixel = Far / 557f;
        const float SlowBlink = 2f;

        readonly string[] numbers = new string[1000];
        int shields, lives, bombs, aboard;
        float shieldFlash, lifeFlash, bombFlash, seatFlash;

        public Instruments()
        {
            for (int i = 0; i < numbers.Length; i++) numbers[i] = i.ToString();
        }

        /// <summary>Draws attention to a gauge for a moment.</summary>
        public void FlashBombs() { bombFlash = 1.2f; }
        public void FlashSeats() { seatFlash = 1.6f; }

        // ------------------------------------------------------------------ parts that never move

        public void DrawConsole(Palette p)
        {
            Console.Clear();
            Panel d = Console.OnDashboard(0.0011f);
            Color dark = new Color(0f, 0f, 0f, 0.55f), light = Panel.Fade(p.CockpitAccent, 0.35f);
            // Panel seams that follow the glass, with a few screws.
            d.Begin().Along(Dashboard.Glass(62f)).Line(6f, true, dark);
            d.Begin().Along(Dashboard.Glass(67f)).Line(2.5f, true, light);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Segment(s * 560f, 405f, s * 630f, 600f, 6f, dark);
                d.Begin().To(s * 1445f, -90f).To(s * 1490f, -110f).To(s * 1510f, -560f).Line(6f, false, dark);
                foreach (Vector2 v in new[] { new Vector2(640, 425), new Vector2(1240, 345), new Vector2(1455, -255), new Vector2(700, -445) })
                {
                    d.Disc(s * v.x, v.y, 12f, dark, 10);
                    d.Disc(s * v.x, v.y - 2f, 7f, light, 10);
                }
            }
            d.Begin().Along(Dashboard.Glass(24f)).Fill(0f, 0f, Color.black, Color.black);
            d.OnDashboard(0.0015f).Begin().Along(Dashboard.Glass(0f)).Fill(0f, 0f, p.Glass, p.GlassEdge);
            d.Begin().Along(Dashboard.Glass(-9f)).Line(5f, true, Panel.Fade(p.Line, 0.8f));
        }

        // ------------------------------------------------------------------ dashboard screens

        public void DrawScreens(GameSim sim, Targeting aim, Palette p, float time, float dt)
        {
            Panel d = Screens;
            d.Clear();
            d.OnDashboard(0.0023f);
            // Anything that has just changed blinks for a moment.
            if (sim.Shields != shields) { shieldFlash = 1.2f; shields = sim.Shields; }
            if (sim.Lives != lives) { lifeFlash = 1.6f; lives = sim.Lives; }
            if (sim.Bombs != bombs) { bombFlash = 1.2f; bombs = sim.Bombs; }
            if (sim.Aboard != aboard) { seatFlash = 1.2f; aboard = sim.Aboard; }
            shieldFlash -= dt; lifeFlash -= dt; bombFlash -= dt; seatFlash -= dt;
            bool blink = time * 5f % 1f < 0.5f, slow = time * SlowBlink % 1f < 0.6f;

            DrawScope(d, sim, aim, p, slow);

            // Speed bends around the left of the radar.
            float speed = Mathf.Clamp01(sim.Ship.Velocity.magnitude / Tuning.MaxSpeed);
            d.Begin().Arc(0f, 0f, 545f, 152f, 208f, 14).Line(46f, false, Panel.Fade(p.Line, 0.9f));
            d.Begin().Arc(0f, 0f, 545f, 152.6f, 207.4f, 14).Line(36f, false, p.Glass);
            if (speed > 0.01f) d.Begin().Arc(0f, 0f, 545f, 153.4f, 153.4f + 53.2f * speed, 14).Line(28f, false, p.Text);

            // Bombs follow the same curve on the right.
            int slots = Mathf.Clamp(sim.Bombs, Tuning.Bombs, 5);
            float step = slots == 3 ? 17f : slots == 4 ? 13f : 10.4f, size = slots == 3 ? 44f : slots == 4 ? 38f : 32f;
            for (int i = 0; i < slots; i++)
            {
                float a = (i - (slots - 1) / 2f) * step * Mathf.Deg2Rad, x = Mathf.Cos(a) * 555f, y = Mathf.Sin(a) * 555f;
                bool full = i >= slots - sim.Bombs;
                if (full && !(bombFlash > 0f && blink)) d.Disc(x, y, size, p.Warning, 18); else d.Disc(x, y, size, p.Off, 18);
                d.Ring(x, y, size, 6f, bombFlash > 0f && blink ? p.Text : p.Warning, 18);
            }

            // Left wing: shield and ships.
            bool low = sim.Shields <= 1 && sim.Wave > 0 && slow, hit = shieldFlash > 0f && blink;
            Color shield = hit ? p.Text : p.Shield;
            d.Begin().To(-1215f, -206f).To(-1143f, -176f).To(-1150f, -95f).To(-1175f, -62f).To(-1215f, -32f).To(-1255f, -62f).To(-1280f, -95f).To(-1287f, -176f);
            if (!low) d.Fill(shield);
            d.Line(7f, true, shield);
            for (int i = 0; i < Tuning.Shields; i++)
            {
                float x = -1105f + i * 152f, y = -180f - i * 9f;
                d.Begin().To(x + 14f, y).To(x + 148f, y - 9f).To(x + 134f, y + 116f).To(x, y + 122f);
                d.Fill(i < sim.Shields ? shield : p.Off);
                d.Line(6f, true, shield);
            }
            int ships = Mathf.Min(sim.Lives, 3);
            Color ship = lifeFlash > 0f && blink ? p.Warning : p.Text;
            for (int i = 0; i < ships; i++) d.Ship(-1195f + i * 160f, 95f, 66f, ship);
            if (sim.Lives > 3) d.Text("+" + numbers[Mathf.Min(99, sim.Lives - 3)], -735f, 132f, 80f, ship);

            // Right wing: seats, and the way to the nearest base.
            for (int i = 0; i < Tuning.Seats; i++)
            {
                bool full = i < sim.Aboard, wave = seatFlash > 0f && blink;
                d.Person(720f + i * 98f, -118f + i * 5f, 66f, full ? wave ? p.Warning : p.Text : p.Off, wave && !full ? p.Text : p.Home);
            }
            // Outside this leads to a crater, inside it follows the tunnels.
            Vector3 next; float metres;
            sim.Planet.Cave.NearestBase(sim.Ship.Pos, out next, out metres);
            Vector3 way = Geo.Tangent(next - sim.Ship.Pos, sim.Ship.Up);
            float bearing = Mathf.Atan2(Vector3.Dot(way, sim.Ship.Heading), Vector3.Dot(way, sim.Ship.Right));
            // With people aboard the way home is worth noticing.
            Color hc = sim.Aboard > 0 && slow ? p.Text : p.Home;
            d.Home(745f, 85f, 52f, hc);
            if (sim.PadInReach >= 0) d.Ring(920f, 85f, 58f, 16f, hc); else d.Arrow(920f, 85f, 78f, bearing, hc);
            d.Text(Number(metres), 1255f, 128f, 92f, hc, 1);
        }

        string Number(float v) { return numbers[Mathf.Clamp(Mathf.FloorToInt(v + 0.5f), 0, 999)]; }

        /// <summary>
        /// Arrows for threats you cannot see, on the canopy windows: the ones to your left are on the left window,
        /// the others on the right. They point the way to steer. Bigger is closer.
        /// </summary>
        void DrawThreats(Panel d, Targeting aim, Palette p, float time)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                int count = 0;
                foreach (Threat t in aim.Threats) if (t.OnLeft == s < 0) count++;
                foreach (Threat t in aim.Threats)
                {
                    if (t.OnLeft != s < 0) continue;
                    // The one to steer up for goes above the one to steer down for.
                    int row = 0;
                    foreach (Threat o in aim.Threats) if (o.OnLeft == t.OnLeft && Mathf.Sin(o.Angle) > Mathf.Sin(t.Angle)) row++;
                    float y = (row - (count - 1) / 2f) * 112f - 20f, size = Mathf.Lerp(17f, 30f, Mathf.Clamp01(1f - t.Distance / 320f));
                    if (t.Kind == ThreatKind.Person || t.Carrying) size = Mathf.Max(size, 25f) * (1f + 0.12f * Mathf.Sin(time * 9f));
                    Color c = t.Kind == ThreatKind.Lander ? p.Warning : t.Kind == ThreatKind.Mutant ? p.Mutant : p.Text;
                    Symbol(d, t.Kind, s * 268f, y, 16f, p);
                    if (t.Carrying) d.Person(s * 268f, y + 34f, 14f, p.Text, p.Text);
                    d.Dart(s * 322f, y, size, t.Angle, c, p.MutantEdge, 2.5f);
                    d.Text(Number(t.Distance), s * 322f, y + 52f, 22f, c, 0);
                }
            }
        }

        /// <summary>
        /// The radar: you are in the middle, ahead is up, and the edge is the far side of the planet.
        /// Close things are spread out. Enemies you can see are left out. Underground it turns into a map of the caves.
        /// </summary>
        void DrawScope(Panel d, GameSim sim, Targeting aim, Palette p, bool slow)
        {
            Color line = p.Line;
            d.Begin().Arc(0f, 0f, 450f, -125f, -55f, 8).Fill(0f, 0f, Panel.Fade(line, 0.22f), Panel.Fade(line, 0.22f));
            foreach (float r in new[] { 225f, 450f }) d.Ring(0f, 0f, r, 5f, line, 36);

            bool below = sim.Planet.Underground(sim.Ship.Pos);
            if (below)
            {
                foreach (Vector3[] path in sim.Planet.Cave.Paths)
                {
                    d.Begin();
                    foreach (Vector3 n in path) { Vector2 v = Spot(sim, n); d.To(v.x, v.y); }
                    d.Line(20f, false, Panel.Fade(p.Home, 0.45f));
                }
                foreach (Hall h in sim.Planet.Cave.Halls)
                    if (h.HasBase) { Vector2 v = Spot(sim, h.Dir); d.Disc(v.x, v.y, 36f * IconScale, p.Glass, 16); d.Home(v.x, v.y, 30f * IconScale, p.Home); }
            }
            else foreach (CaveMouth m in sim.Planet.Mouths) { Vector2 v = Spot(sim, m.Dir); d.Home(v.x, v.y, 26f * IconScale, p.Home); }

            foreach (Human h in sim.Humans)
            {
                if (below || h.Home >= 0) continue; // safe, or out of reach for now
                if (h.State != HumanState.Walking && h.State != HumanState.Falling) continue;
                Vector2 v = Spot(sim, h.Pos);
                if (h.State == HumanState.Walking) d.Disc(v.x, v.y, 10f * IconScale, p.Text, 10);
                else if (slow) d.Person(v.x, v.y, 40f * IconScale, p.Text, p.Text);
            }
            foreach (Enemy e in sim.Enemies)
            {
                if (!e.Alive || aim.InSight(e)) continue;
                bool carrying = e.State == EnemyState.Carry;
                // In the caves only what is in there with you matters, and people being taken.
                if (below && !carrying && !sim.Planet.Underground(e.Pos)) continue;
                Vector2 v = Spot(sim, e.Pos);
                float r = (e.Kind == EnemyKind.Lander ? 31f : 36f) * IconScale;
                if (carrying && slow) r *= 1.35f;
                if (e.Kind == EnemyKind.Lander) d.Triangle(v.x, v.y, r, p.Lander, p.MutantEdge); else d.Star(v.x, v.y, r, p.Mutant, p.MutantEdge);
                if (carrying) d.Person(v.x + r + 18f, v.y, 28f * IconScale, p.Text, p.Text);
            }
            d.Begin().To(0f, -36f).To(24f, 26f).To(-24f, 26f).Fill(p.Text);
        }

        /// <summary>Where a position lands on the radar.</summary>
        public static Vector2 Spot(GameSim sim, Vector3 pos)
        {
            float share = Geo.AngleDeg(pos, sim.Ship.Pos) / 180f, r = Mathf.Exp(Mathf.Log(Mathf.Max(share, 1e-5f)) * 0.45f) * 440f;
            Vector3 t = Geo.Tangent(pos, sim.Ship.Up);
            return new Vector2(Vector3.Dot(t, sim.Ship.Right) * r, -Vector3.Dot(t, sim.Ship.Heading) * r);
        }

        // ------------------------------------------------------------------ marks on the view ahead

        /// <summary>Drawn around the pilot's eye in the ship's axes: X right, Y roof, Z nose.</summary>
        public void DrawHud(GameSim sim, Targeting aim, PilotInput input, bool handReady, Vector3 eye, Palette p, float time)
        {
            Panel d = Hud;
            d.Clear();
            Ship ship = sim.Ship;
            Color faint = Panel.Fade(p.Text, 0.35f), line = p.Text;

            Face(d, Vector3.forward);
            DrawThreats(d, aim, p, time);

            // Crosshair: where the gun points. It closes up when a shot would hit.
            Face(d, Local(ship, aim.Gun));
            float gap = aim.OnTarget ? 7f : 12f;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f, cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                d.Segment(cx * gap, cy * gap, cx * (gap + 18f), cy * (gap + 18f), aim.OnTarget ? 4.5f : 3f, line);
            }
            d.Disc(0f, 0f, 2.6f, line, 8);

            if (aim.Lock != null)
            {
                Enemy e = aim.Lock;
                float dist = (e.Pos - eye).magnitude;
                bool carrying = e.State == EnemyState.Carry;
                // Brackets around the ship, and around the person hanging under it.
                Vector3 middle = carrying ? e.Pos - e.Pos.normalized * (Tuning.CarryHang * 0.45f) : e.Pos;
                float h = Mathf.Clamp((carrying ? 7f : 5.2f) / dist * 557f, 22f, 150f), arm = h * 0.36f;
                Face(d, Local(ship, middle - eye));
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f;
                    d.Begin().To(sx * h, sy * (h - arm)).To(sx * h, sy * h).To(sx * (h - arm), sy * h).Line(4f, false, p.Warning);
                }
                ThreatKind kind = e.Kind == EnemyKind.Lander ? ThreatKind.Lander : ThreatKind.Mutant;
                Symbol(d, kind, h + 26f, -h + 12f, 13f, p);
                d.Text(Number(dist), h + 48f, -h + 22f, 20f, p.Warning);
                if (carrying) d.Person(h + 26f, -h + 46f, 15f, p.Text, p.Text);

                // Shoot at this circle to hit a moving ship.
                Face(d, Local(ship, GameSim.LeadPoint(ship.Pos, e) - eye));
                d.Ring(0f, 0f, 13f, 3f, line);
                d.Disc(0f, 0f, 3f, line, 8);
            }

            // Someone the hand can reach gets a turning square.
            Human reach = handReady ? sim.FindHookTarget(input.HookDir) : null;
            if (reach != null)
            {
                Vector3 to = reach.Pos + reach.Pos.normalized * 1.9f - eye;
                Face(d, Local(ship, to));
                Square(d, Mathf.Clamp(3.4f / to.magnitude * 557f, 20f, 110f), time * 1.6f, 4f, line);
            }
            else if (handReady && input.HookDir.sqrMagnitude > 0.01f)
            {
                Face(d, Local(ship, input.HookDir.normalized));
                Square(d, 12f, 0f, 2f, faint);
            }
        }

        static void Square(Panel d, float r, float turn, float width, Color c)
        {
            d.Begin();
            for (int i = 0; i < 4; i++) d.To(Mathf.Cos(turn + i * Mathf.PI / 2f) * r, Mathf.Sin(turn + i * Mathf.PI / 2f) * r);
            d.Line(width, true, c);
        }

        static void Symbol(Panel d, ThreatKind kind, float x, float y, float r, Palette p)
        {
            if (kind == ThreatKind.Lander) d.Triangle(x, y, r, p.Lander, p.MutantEdge);
            else if (kind == ThreatKind.Mutant) d.Star(x, y, r, p.Mutant, p.MutantEdge);
            else d.Person(x, y, r, p.Text, p.Text);
        }

        static Vector3 Local(Ship ship, Vector3 way)
        {
            return new Vector3(Vector3.Dot(way, ship.Right), Vector3.Dot(way, ship.Roof), Vector3.Dot(way, ship.Nose)).normalized;
        }

        /// <summary>Puts the sheet square in front of the eye in this direction.</summary>
        static void Face(Panel d, Vector3 dir)
        {
            Vector3 x = Vector3.Cross(Vector3.up, dir);
            x = x.sqrMagnitude < 1e-4f ? Vector3.right : x.normalized;
            d.OnSheet(dir * Far, x * Pixel, Vector3.Cross(x, dir) * Pixel);
        }
    }
}
