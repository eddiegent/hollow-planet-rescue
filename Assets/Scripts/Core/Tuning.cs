namespace HollowPlanet.Core
{
    /// <summary>Every number that decides how the game feels, in one place. Units are metres and seconds.</summary>
    public static class Tuning
    {
        // Ship
        public const float MaxSpeed = 70f, ReverseSpeed = 20f, StrafeSpeed = 30f, Response = 2.2f;
        public const float YawRate = 75f, PitchRate = 60f, MaxPitch = 70f, SteerSmoothing = 9f;
        public const float FlipCooldown = 0.6f, GroundGap = 3.5f, CrashSpeed = 28f;
        public const float CaveSpeed = 46f;
        public const int Shields = 3, Lives = 3, Bombs = 3;
        public const float HitInvulnerable = 1.2f, SpawnInvulnerable = 3f, DyingTime = 2.8f;

        // Gun
        public const float FireInterval = 0.14f, ShotSpeed = 300f, ShotLife = 0.9f;
        public const float AimCone = 50f, AimAssist = 5f, AssistRange = 220f;

        // Targeting: how far off the crosshair an enemy can be and still get locked, and what counts as "in view"
        public const float LockCone = 20f, LockRange = 260f;
        /// <summary>The most arrows on each side of the radar.</summary>
        public const int ThreatArrows = 2;

        // Grappling hand
        public const float HookRange = 75f, HookSpeed = 170f, ReelSpeed = 130f, HookAssist = 14f;
        public const float HookGrabRadius = 3.5f, HookMissCooldown = 0.8f, HookHitCooldown = 0.2f;
        public const int Seats = 6;

        // Smart bomb
        public const float BombRange = 170f, BombSpeed = 240f;

        // Humans
        public const int Humans = 10;
        public const float WalkSpeed = 1.6f, FallGravity = 5f, FallMaxSpeed = 30f, SafeFall = 25f;
        public const float DropClearance = 16f, DropSpeed = 24f, DropInterval = 0.35f;
        /// <summary>How fast people run home down the shaft.</summary>
        public const float RunSpeed = 7f, SlideSpeed = 14f;

        // Enemies
        public const float MutateAltitude = 130f, CruiseAltitude = 60f;
        public const float LanderSpeed = 22f, LanderClimb = 7f, HuntSpeed = 30f, HuntTime = 12f;
        public const float CaveChase = 33f;
        public const float MutantSpeed = 38f, EnemyShotSpeed = 48f, EnemyShotLife = 5f, EnemyRange = 170f, CarryHang = 7f;
        public const float LanderRadius = 4.5f, MutantRadius = 4f, ShipRadius = 2.6f;

        // Score
        public const int LanderPoints = 150, MutantPoints = 200, CatchPoints = 500, SnatchPoints = 750;
        public const int BasePoints = 1000, DropPoints = 500, SoftLandingPoints = 250, BombEvery = 10000, LifeEvery = 20000;
    }
}
