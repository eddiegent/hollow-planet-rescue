using System;
using HollowPlanet.Core;
using UnityEngine;

namespace HollowPlanet.Game
{
    /// <summary>Player options, remembered between sessions.</summary>
    public static class Settings
    {
        public static event Action Changed;

        public static int PaletteIndex = PlayerPrefs.GetInt("palette", 0);
        public static int Outline = PlayerPrefs.GetInt("outline", 2);          // 1 to 5
        public static int RadarIcons = PlayerPrefs.GetInt("radarIcons", 2);    // 1 to 5
        public static int Vignette = PlayerPrefs.GetInt("vignette", 2);        // 0 to 3
        public static int Volume = PlayerPrefs.GetInt("volume", 8);            // 0 to 10
        public static bool InvertPitch = PlayerPrefs.GetInt("invert", 0) == 1;
        public static int HighScore = PlayerPrefs.GetInt("highScore", 0);

        public static Palette Palette { get { return Palette.All[Mathf.Clamp(PaletteIndex, 0, Palette.All.Length - 1)]; } }
        public static float OutlinePixels { get { return 0.4f + 0.7f * Outline; } }
        public static float IconScale { get { return 0.6f + 0.25f * RadarIcons; } }

        public static void Save()
        {
            PlayerPrefs.SetInt("palette", PaletteIndex);
            PlayerPrefs.SetInt("outline", Outline);
            PlayerPrefs.SetInt("radarIcons", RadarIcons);
            PlayerPrefs.SetInt("vignette", Vignette);
            PlayerPrefs.SetInt("volume", Volume);
            PlayerPrefs.SetInt("invert", InvertPitch ? 1 : 0);
            PlayerPrefs.SetInt("highScore", HighScore);
            PlayerPrefs.Save();
            if (Changed != null) Changed();
        }
    }
}
