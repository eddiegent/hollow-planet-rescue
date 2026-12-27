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
    }

    /// <summary>Picks the enemy to lock on to and works out the arrows for trouble outside your view.</summary>
    public class Targeting
    {
        public Enemy Lock { get; private set; }
        public Vector3 Gun { get; private set; }
        /// <summary>True when firing now would hit the locked enemy.</summary>
        public bool OnTarget { get; private set; }
        public readonly List<Threat> Threats = new List<Threat>();
        readonly List<Threat> all = new List<Threat>();

        public void Update(GameSim sim, Vector3 aim)
        {
            Ship ship = sim.Ship;
            Gun = sim.GunDirection(aim);
            PickLock(sim);
            OnTarget = Lock != null && (Lock.Pos - ship.Pos).magnitude < Tuning.AssistRange
                && Geo.AngleDeg(Gun, GameSim.LeadPoint(ship.Pos, Lock) - ship.Pos) < Tuning.AimAssist;

            all.Clear(); Threats.Clear();
            foreach (Enemy e in sim.Enemies)
            {
                if (e == Lock || !e.Alive) continue;
                bool carrying = e.State == EnemyState.Carry, chasing = e.Kind == EnemyKind.Mutant || e.State == EnemyState.Hunt;
                Consider(sim, e.Pos, e.Kind == EnemyKind.Lander ? ThreatKind.Lander : ThreatKind.Mutant, carrying, carrying ? 450f : chasing ? 120f : 0f);
            }
            foreach (Human h in sim.Humans)
                if (h.State == HumanState.Falling) Consider(sim, h.Pos, ThreatKind.Person, false, 600f);

            // Most urgent first, and never two arrows on top of each other.
            all.Sort((a, b) => a.Urgency.CompareTo(b.Urgency));
            foreach (Threat t in all)
            {
                bool room = true;
                foreach (Threat o in Threats) if (Mathf.Cos(t.Angle - o.Angle) > 0.9f) room = false;
                if (room) Threats.Add(t);
                if (Threats.Count == Tuning.ThreatArrows) break;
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
            if (clear && dist < Tuning.LockRange && Geo.AngleDeg(sim.Ship.Nose, way) < Tuning.InView) return;
            all.Add(new Threat { Kind = kind, Carrying = carrying, Distance = dist, Urgency = dist - bonus, Angle = TurnAngle(sim.Ship, way) });
        }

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
