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
        /// <summary>Ground is the brightest the moon ever gets. That keeps everything else readable in front of it. Rock is the same for the caves, and
        /// BandRock for rock lit by the yellow bands in the tunnels.</summary>
        public Color Space, Ground, Rock, Band, BandRock, GroundShade, Pad, PadLight, Human, HumanAccent, HumanEdge, Lander, LanderAccent, LanderEdge, Mutant, MutantAccent, MutantEdge;
        public Color Laser, EnemyShot, EnemyShotEdge, Hook, HookAccent, HookEdge, Cockpit, CockpitAccent, Metal, Text, Warning, Bomb;
        /// <summary>Instruments: the glass, thin guide lines, the shield gauge, bases, and lamps that are off.</summary>
        public Color Glass, GlassEdge, Line, Shield, Home, Off;

        static Color C(int hex) { return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f); }

        public static readonly Palette[] All =
        {
            new Palette
            {
                Name = "BLUE AND GOLD", Space = C(0x02030A), Ground = C(0x6B6966), Rock = C(0x5A6A7C), Band = C(0xFFD21F), BandRock = C(0x77683A), GroundShade = C(0x10131F), Pad = C(0x24405F), PadLight = C(0xE4F5FF),
                Human = C(0xF6F9FF), HumanAccent = C(0x3F8FE0), HumanEdge = C(0xA8DBFF), Lander = C(0xE3B512), LanderAccent = C(0xF7DD6A), LanderEdge = C(0xFFF6B0),
                Mutant = C(0xF08A1D), MutantAccent = C(0xFFC98A), MutantEdge = C(0xFFFFFF), Laser = C(0xD8F7FF), EnemyShot = C(0xFFE95C), EnemyShotEdge = C(0xFFFFFF),
                Hook = C(0xFFFFFF), HookAccent = C(0x8FA6C4), HookEdge = C(0xA8DBFF), Cockpit = C(0x2C3646), CockpitAccent = C(0x7FA6D8), Metal = C(0x9AA5B8),
                Text = C(0xEAF6FF), Warning = C(0xFFD84A), Bomb = C(0xFFF2C0),
                Glass = C(0x0A1830), GlassEdge = C(0x04080F), Line = C(0x3A74C4), Shield = C(0x7FE0FF), Home = C(0x8FD0FF), Off = C(0x182A48)
            },
            new Palette
            {
                Name = "HIGH CONTRAST", Space = C(0x000000), Ground = C(0x3C3C40), Rock = C(0x363D48), Band = C(0xFFE000), BandRock = C(0x464023), GroundShade = C(0x050508), Pad = C(0x1C2C40), PadLight = C(0xC8E6FF),
                Human = C(0xFFFFFF), HumanAccent = C(0x8FC8FF), HumanEdge = C(0xFFFFFF), Lander = C(0xFFE000), LanderAccent = C(0xFFF4A0), LanderEdge = C(0xFFFFFF),
                Mutant = C(0xFFA640), MutantAccent = C(0xFFDDB0), MutantEdge = C(0xFFFFFF), Laser = C(0xD0F6FF), EnemyShot = C(0xFFF59A), EnemyShotEdge = C(0xFFFFFF),
                Hook = C(0xFFFFFF), HookAccent = C(0xB0C0D8), HookEdge = C(0xFFFFFF), Cockpit = C(0x16181C), CockpitAccent = C(0xA0B4D0), Metal = C(0xA4ABB8),
                Text = C(0xFFFFFF), Warning = C(0xFFE000), Bomb = C(0xFFFFFF),
                Glass = C(0x000000), GlassEdge = C(0x000000), Line = C(0x7FA8E0), Shield = C(0xA8ECFF), Home = C(0xC8E6FF), Off = C(0x1C2430)
            },
            new Palette
            {
                Name = "SHADES ONLY", Space = C(0x000000), Ground = C(0x4A4A4A), Rock = C(0x4A4A4A), Band = C(0xE8E8E8), BandRock = C(0x4A4A4A), GroundShade = C(0x080808), Pad = C(0x303030), PadLight = C(0xE0E0E0),
                Human = C(0xFFFFFF), HumanAccent = C(0x9A9A9A), HumanEdge = C(0xFFFFFF), Lander = C(0xC4C4C4), LanderAccent = C(0xF0F0F0), LanderEdge = C(0xFFFFFF),
                Mutant = C(0x9C9C9C), MutantAccent = C(0xD8D8D8), MutantEdge = C(0xFFFFFF), Laser = C(0xF0F0F0), EnemyShot = C(0xFFFFFF), EnemyShotEdge = C(0xFFFFFF),
                Hook = C(0xFFFFFF), HookAccent = C(0xA8A8A8), HookEdge = C(0xFFFFFF), Cockpit = C(0x222222), CockpitAccent = C(0xA8A8A8), Metal = C(0xA6A6A6),
                Text = C(0xFFFFFF), Warning = C(0xFFFFFF), Bomb = C(0xFFFFFF),
                Glass = C(0x0A0A0A), GlassEdge = C(0x000000), Line = C(0x7C7C7C), Shield = C(0xE8E8E8), Home = C(0xD0D0D0), Off = C(0x2A2A2A)
            }
        };
    }
}
