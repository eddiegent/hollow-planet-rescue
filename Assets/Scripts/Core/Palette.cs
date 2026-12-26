using UnityEngine;

namespace HollowPlanet.Core
{
    /// <summary>
    /// Colour sets made for colour-blind players. Colour is never the only clue: shape, movement and sound
    /// always say the same thing. The tests in Tools/SimTests check contrast under simulated colour blindness.
    /// </summary>
    public class Palette
    {
        public string Name;
        public Color Space, Ground, GroundEdge, Crystal, Gate, Human, HumanEdge, Lander, LanderEdge, Mutant, MutantEdge;
        public Color Laser, EnemyShot, Hook, Cockpit, CockpitEdge, Text, Warning, Bomb;

        static Color C(int hex) { return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f); }

        public static readonly Palette[] All =
        {
            new Palette
            {
                Name = "BLUE AND GOLD", Space = C(0x02040E), Ground = C(0x0A1B3D), GroundEdge = C(0x2A62B8), Crystal = C(0x3E7FD0), Gate = C(0x5B9BE6),
                Human = C(0xFFFFFF), HumanEdge = C(0x8FD0FF), Lander = C(0xE8C400), LanderEdge = C(0xFFF6B0), Mutant = C(0xF08A1D), MutantEdge = C(0xFFFFFF),
                Laser = C(0x7FE0FF), EnemyShot = C(0xFFE95C), Hook = C(0xFFFFFF), Cockpit = C(0x101C33), CockpitEdge = C(0x4F83C9),
                Text = C(0xEAF6FF), Warning = C(0xFFD84A), Bomb = C(0xFFF2C0)
            },
            new Palette
            {
                Name = "HIGH CONTRAST", Space = C(0x000000), Ground = C(0x0B0B12), GroundEdge = C(0x4A5F80), Crystal = C(0x6F88AD), Gate = C(0x8FB4E8),
                Human = C(0xFFFFFF), HumanEdge = C(0xFFFFFF), Lander = C(0xFFE000), LanderEdge = C(0xFFFFFF), Mutant = C(0xFFA640), MutantEdge = C(0xFFFFFF),
                Laser = C(0xA8ECFF), EnemyShot = C(0xFFF59A), Hook = C(0xFFFFFF), Cockpit = C(0x0A0A0A), CockpitEdge = C(0xA0B4D0),
                Text = C(0xFFFFFF), Warning = C(0xFFE000), Bomb = C(0xFFFFFF)
            },
            new Palette
            {
                Name = "SHADES ONLY", Space = C(0x000000), Ground = C(0x121212), GroundEdge = C(0x565656), Crystal = C(0x7A7A7A), Gate = C(0x9A9A9A),
                Human = C(0xFFFFFF), HumanEdge = C(0xFFFFFF), Lander = C(0xB8B8B8), LanderEdge = C(0xFFFFFF), Mutant = C(0x8C8C8C), MutantEdge = C(0xFFFFFF),
                Laser = C(0xE6E6E6), EnemyShot = C(0xFFFFFF), Hook = C(0xFFFFFF), Cockpit = C(0x0E0E0E), CockpitEdge = C(0xA8A8A8),
                Text = C(0xFFFFFF), Warning = C(0xFFFFFF), Bomb = C(0xFFFFFF)
            }
        };
    }
}
