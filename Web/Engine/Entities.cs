using UnityEngine;

namespace HollowPlanet.Core
{
    public enum Phase { Title, Playing, WaveClear, Dying, GameOver }
    public enum HumanState { Walking, Carried, Falling, Hooked, Aboard, Dead }
    public enum EnemyKind { Lander, Mutant }
    public enum EnemyState { Seek, Carry, Hunt }
    public enum HookState { Idle, Out, Reel }

    public enum SimEventType
    {
        GameStart, WaveStart, WaveClear, GameOver, Shoot, ShotHitGround, EnemyShoot, EnemySpawn, EnemyKilled,
        Abduct, HumanFalling, HumanDied, HumanLanded, Mutated, PlanetLost, HookLaunch, HookGrab, HookMiss, HookFull,
        Aboard, DropOff, Bomb, BombEmpty, ShipHit, ShipDestroyed, Respawn, Flip, ExtraBomb, ExtraLife
    }

    public struct SimEvent
    {
        public SimEventType Type;
        public Vector3 Pos;
        public int Value;
        public EnemyKind Kind;
    }

    public class Human
    {
        public int Id;
        public Vector3 Pos, Heading;
        public HumanState State;
        public Enemy Carrier;
        public float FallSpeed, FallHeight, TurnTimer;
        /// <summary>The base this person is at or on the way to, or -1. Landers leave them alone.</summary>
        public int Home = -1;
        /// <summary>How far down the shaft they have run, in steps of the path. Negative before the shaft, Arrived at the base.</summary>
        public float Trail = -1f;
        public const float Arrived = 1e6f;
        public bool CanBeHooked { get { return State == HumanState.Falling || State == HumanState.Carried; } }
        public bool Alive { get { return State != HumanState.Dead; } }
    }

    public class Enemy
    {
        public int Id;
        public EnemyKind Kind;
        public EnemyState State;
        public Vector3 Pos, Velocity;
        public Human Target;
        public float FireTimer, HuntTimer, Seed;
        public bool Alive = true;
        public float Radius { get { return Kind == EnemyKind.Lander ? Tuning.LanderRadius : Tuning.MutantRadius; } }
    }

    public class Shot
    {
        public int Id;
        public Vector3 Pos, Velocity;
        public float Life;
        public bool Friendly;
        public bool Alive = true;
    }

    /// <summary>What the player asks for this frame. Steer.x turns right, Steer.y pitches the nose up.</summary>
    public struct PilotInput
    {
        public float Throttle, Strafe;
        public Vector2 Steer;
        public bool Fire, Hook, Bomb, Flip;
        /// <summary>World-space directions. Zero means "straight ahead".</summary>
        public Vector3 AimDir, HookDir;
    }

    public class Ship
    {
        public Vector3 Pos, Heading, Velocity;
        public float Pitch, FlipTimer;
        Vector2 steer;

        /// <summary>
        /// Browser version only (it stands in for Core/Entities.cs): in level flight the nose dips to the horizon, which is far below level on such a small moon.
        /// Pitch is where the ship goes. The further from level it is, the closer the nose comes to it, so pointing at something takes you there.
        /// </summary>
        public static bool FollowCurve = true;
        float dip;
        float Wide { get { return Mathf.Max(40f, dip * 1.6f); } }
        float Tilt { get { return Mathf.Max(Pitch - dip * Mathf.Max(0f, 1f - Mathf.Abs(Pitch) / Wide), -85f); } }
        Vector3 Course { get { float p = Pitch * Mathf.Deg2Rad; return Heading * Mathf.Cos(p) + Up * Mathf.Sin(p); } }
        void SetDip(float depth)
        {
            float r = Mathf.Max(Pos.magnitude, 301f);
            float horizon = Mathf.Atan2(Mathf.Sqrt(r * r - 300f * 300f), 300f) * Mathf.Rad2Deg;
            dip = FollowCurve ? Mathf.Max(0f, horizon - 4f) * (1f - depth) : 0f;
        }

        public Vector3 Up { get { return Pos.normalized; } }
        public Vector3 Right { get { return Vector3.Cross(Up, Heading); } }
        public Vector3 Nose { get { float p = Tilt * Mathf.Deg2Rad; return Heading * Mathf.Cos(p) + Up * Mathf.Sin(p); } }
        public Vector3 Roof { get { float p = Tilt * Mathf.Deg2Rad; return Up * Mathf.Cos(p) - Heading * Mathf.Sin(p); } }
        /// <summary>Current turning amount, 0 to 1. The comfort vignette uses it.</summary>
        public float Turning { get { return Mathf.Clamp01(steer.magnitude); } }

        public void Place(Vector3 pos, Vector3 heading)
        {
            Pos = pos; Heading = Geo.Tangent(heading, pos.normalized);
            Velocity = Vector3.zero; Pitch = 0f; steer = Vector2.zero;
            SetDip(0f);
        }

        /// <summary>Flies the ship. Returns the speed of an impact with the ground, or 0.</summary>
        public float Step(PilotInput input, PlanetShape planet, float dt)
        {
            FlipTimer -= dt;
            SetDip(planet.Depth(Pos));
            steer = Vector2.Lerp(steer, Vector2.ClampMagnitude(input.Steer, 1f), 1f - Mathf.Exp(-Tuning.SteerSmoothing * dt));

            // The ship never rolls and its "up" always points away from the planet. That keeps the horizon
            // steady, which matters more than anything else for comfort in a headset.
            Heading = Geo.Tangent(Geo.Rotate(Heading, Up, steer.x * Tuning.YawRate * dt), Up);
            // The nose turns at the same speed everywhere.
            float slope = Mathf.Abs(Pitch) >= Wide ? 1f : 1f + (Pitch + steer.y * 0.001f < 0f ? -1f : 1f) * dip / Wide;
            Pitch = Mathf.Clamp(Pitch + steer.y * Tuning.PitchRate * dt / slope, -Tuning.MaxPitch, Tuning.MaxPitch);

            float throttle = Mathf.Clamp(input.Throttle, -1f, 1f);
            // Caves are narrow, so the ship eases off by itself.
            float top = Mathf.Lerp(Tuning.MaxSpeed, Tuning.CaveSpeed, planet.Depth(Pos));
            Vector3 wanted = Course * (throttle * (throttle >= 0f ? top : Tuning.ReverseSpeed))
                           + Right * (Mathf.Clamp(input.Strafe, -1f, 1f) * Tuning.StrafeSpeed);
            Velocity = Vector3.Lerp(Velocity, wanted, 1f - Mathf.Exp(-Tuning.Response * dt));

            // Follow the curve of the planet, so flying level keeps the same altitude.
            Vector3 up = Up;
            float radius = Pos.magnitude, climb = Vector3.Dot(Velocity, up);
            Vector3 newUp = (Pos + (Velocity - up * climb) * dt).normalized;
            radius += climb * dt;
            Heading = Geo.Tangent(Geo.Transport(Heading, up, newUp), newUp);
            Velocity = Geo.Transport(Velocity, up, newUp);

            float impact = 0f;
            if (radius > PlanetShape.Ceiling)
            {
                radius = PlanetShape.Ceiling;
                Velocity -= newUp * Mathf.Max(0f, Vector3.Dot(Velocity, newUp));
            }
            float floor = planet.Height(newUp) + Tuning.GroundGap;
            if (radius < floor && (radius < floor - 12f || planet.NearMouth(newUp, 20f)))
            {
                // In or near a cave, where rock can be on any side.
                Pos = newUp * radius;
                Vector3 n = planet.Push(ref Pos, Tuning.GroundGap);
                if (n.sqrMagnitude > 0.5f)
                {
                    float into = -Vector3.Dot(Velocity, n);
                    if (into > 0f) { impact = into; Velocity += n * into; }
                    Heading = Geo.Tangent(Heading, Up);
                }
                return impact;
            }
            if (radius < floor)
            {
                radius = floor;
                Vector3 n = planet.Normal(newUp);
                float into = -Vector3.Dot(Velocity, n);
                if (into > 0f) { impact = into; Velocity += n * into; }
            }
            Pos = newUp * radius;
            return impact;
        }

        public bool TryFlip()
        {
            if (FlipTimer > 0f) return false;
            FlipTimer = Tuning.FlipCooldown;
            Heading = -Heading;
            Pitch = -Pitch;
            return true;
        }
    }

    public class Hook
    {
        public HookState State;
        public Vector3 Pos, Dir;
        public Human Target, Held;
        public float Cooldown;
    }

    public class Blast
    {
        public bool Active;
        public Vector3 Center;
        public float Radius;
    }
}
