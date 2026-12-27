using System.Collections.Generic;
using UnityEngine;

namespace HollowPlanet.Core
{
    public enum ThreatKind { Lander, Mutant, Person }

    /// <summary>Something outside your view that you should turn towards.</summary>
    public struct Threat
    {
        public ThreatKind Kind;
        public bool Carrying;
        /// <summary>Which way to turn, in radians: 0 is right, a quarter turn is up.</summary>
        public float Angle;
        public float Distance, Urgency;
        public bool OnLeft { get { return Mathf.Cos(Angle) < 0f; } }
    }

    /// <summary>What the pilot can see: where their eye is, which way it looks and how wide the view is.</summary>
    public struct View
    {
        public Vector3 Eye, Forward, Right, Up;
        /// <summary>Half the width and height of the view, one unit in front of the eye.</summary>
        public float Width, Height;

        /// <summary>The view on a wide screen, looking slightly down past the nose.</summary>
        public static View Screen(Ship ship)
        {
            return new View { Eye = ship.Pos, Forward = Geo.Rotate(ship.Nose, ship.Right, 6.5f), Right = ship.Right, Up = Geo.Rotate(ship.Roof, ship.Right, 6.5f), Width = 1.29f, Height = 0.727f };
        }
    }

    /// <summary>Picks the enemy to lock on to and works out the arrows for trouble you cannot see.</summary>
    public class Targeting
    {
        public Enemy Lock { get; private set; }
        public Vector3 Gun { get; private set; }
        /// <summary>True when firing now would hit the locked enemy.</summary>
        public bool OnTarget { get; private set; }
        public readonly List<Threat> Threats = new List<Threat>();
        readonly List<Threat> all = new List<Threat>();
        HashSet<int> seen = new HashSet<int>(), before = new HashSet<int>();

        /// <summary>True for an enemy the pilot can see. It needs no arrow and no place on the radar.</summary>
        public bool InSight(Enemy e) { return seen.Contains(e.Id); }

        public void Update(GameSim sim, Vector3 aim, View view)
        {
            Ship ship = sim.Ship;
            Gun = sim.GunDirection(aim);
            PickLock(sim);
            OnTarget = Lock != null && (Lock.Pos - ship.Pos).magnitude < Tuning.AssistRange
                && Geo.AngleDeg(Gun, GameSim.LeadPoint(ship.Pos, Lock) - ship.Pos) < Tuning.AimAssist;

            HashSet<int> last = before;
            before = seen; seen = last;
            seen.Clear();
            all.Clear(); Threats.Clear();
            foreach (Enemy e in sim.Enemies)
            {
                if (!e.Alive) continue;
                // Needs to be a little further in to appear than to stay, so nothing flickers at the edge.
                if (Sees(sim, view, e.Pos, before.Contains(e.Id) ? 0f : 0.05f)) { seen.Add(e.Id); continue; }
                bool carrying = e.State == EnemyState.Carry, chasing = e.Kind == EnemyKind.Mutant || e.State == EnemyState.Hunt;
                Consider(sim, e.Pos, e.Kind == EnemyKind.Lander ? ThreatKind.Lander : ThreatKind.Mutant, carrying, carrying ? 450f : chasing ? 120f : 0f);
            }
            foreach (Human h in sim.Humans)
                if (h.State == HumanState.Falling && !Sees(sim, view, h.Pos, 0f)) Consider(sim, h.Pos, ThreatKind.Person, false, 600f);

            // Most urgent first, a few on each side, and never two arrows that say the same thing.
            all.Sort((a, b) => a.Urgency.CompareTo(b.Urgency));
            foreach (Threat t in all)
            {
                int side = 0;
                bool same = false;
                foreach (Threat o in Threats)
                {
                    if (o.OnLeft == t.OnLeft) side++;
                    if (Mathf.Cos(t.Angle - o.Angle) > 0.9f) same = true;
                }
                if (!same && side < Tuning.ThreatArrows) Threats.Add(t);
            }
        }

        void PickLock(GameSim sim)
        {
            Enemy best = null;
            float bestScore = Tuning.LockCone;
            foreach (Enemy e in sim.Enemies)
            {
                if (!e.Alive) continue;
                float dist; bool clear;
                Vector3 way = sim.WayTo(e.Pos, out dist, out clear);
                if (!clear || dist > Tuning.LockRange) continue;
                float angle = Geo.AngleDeg(Gun, way);
                if (angle > Tuning.LockCone) continue;
                // Prefer whoever is carrying someone, and do not flicker between two that are close together.
                float score = angle + dist * 0.02f - (e.State == EnemyState.Carry ? 7f : 0f) - (e == Lock ? 4f : 0f);
                if (best == null || score < bestScore) { best = e; bestScore = score; }
            }
            Lock = best;
        }

        void Consider(GameSim sim, Vector3 pos, ThreatKind kind, bool carrying, float bonus)
        {
            float dist; bool clear;
            Vector3 way = sim.WayTo(pos, out dist, out clear);
            all.Add(new Threat { Kind = kind, Carrying = carrying, Distance = dist, Urgency = dist - bonus, Angle = TurnAngle(sim.Ship, way) });
        }

        /// <summary>
        /// True when something is inside the view, close enough to make out, and not behind the ground or the
        /// dashboard. The margin asks for it to be that much further inside.
        /// </summary>
        public static bool Sees(GameSim sim, View view, Vector3 pos, float margin)
        {
            Vector3 to = pos - view.Eye;
            float dist = to.magnitude, ahead = Vector3.Dot(to, view.Forward), keep = 1f - margin;
            if (dist > Tuning.LockRange * keep || ahead <= 0f) return false;
            if (Mathf.Abs(Vector3.Dot(to, view.Right)) > ahead * view.Width * keep) return false;
            if (Mathf.Abs(Vector3.Dot(to, view.Up)) > ahead * view.Height * keep) return false;

            Ship ship = sim.Ship;
            Vector3 eye = Local(ship, view.Eye - ship.Pos);
            if (Dashboard.Hides(eye, Local(ship, to), margin * 0.3f)) return false;

            int steps = 1 + (int)(dist / 12f);
            for (int i = 1; i < steps; i++)
                if (sim.Planet.Clearance(view.Eye + to * ((float)i / steps)) < 0f) return false;
            return true;
        }

        static Vector3 Local(Ship ship, Vector3 v) { return new Vector3(Vector3.Dot(v, ship.Right), Vector3.Dot(v, ship.Roof), Vector3.Dot(v, ship.Nose)); }

        /// <summary>The way to steer to bring a direction in front of the nose.</summary>
        public static float TurnAngle(Ship ship, Vector3 way)
        {
            float x = Vector3.Dot(way, ship.Right), y = Vector3.Dot(way, ship.Roof), z = Vector3.Dot(way, ship.Nose);
            if (z < 0f)
            {
                // The ship cannot loop, so anything behind you means turning left or right.
                y *= 0.25f;
                x = x < 0f ? Mathf.Min(x, -0.3f) : Mathf.Max(x, 0.3f);
            }
            return Mathf.Atan2(y, x);
        }
    }
}
