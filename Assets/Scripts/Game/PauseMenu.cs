using System;
using System.Collections.Generic;
using HollowPlanet.Core;
using UnityEngine;

namespace HollowPlanet.Game
{
    /// <summary>A small options list shown in front of the pilot. Up and down choose, left and right change.</summary>
    public class PauseMenu
    {
        class Item
        {
            public string Name;
            public Func<string> Value;
            public Action<int> Change;
        }

        public bool Open;
        readonly List<Item> items = new List<Item>();
        int index;
        static readonly string[] Views = { "BOTH EYES", "LEFT EYE", "RIGHT EYE" };

        public PauseMenu(Action recentre)
        {
            Add("RESUME", null, d => { if (d == 0) Open = false; });
            Add("COLOURS", () => Settings.Palette.Name, d => Settings.PaletteIndex = Wrap(Settings.PaletteIndex + Dir(d), Palette.All.Length));
            Add("OUTLINES", () => Settings.Outline.ToString(), d => Settings.Outline = Wrap(Settings.Outline - 1 + Dir(d), 5) + 1);
            Add("REFLECTIONS", () => Settings.Reflections ? "ON" : "OFF", d => Settings.Reflections = !Settings.Reflections);
            Add("SHADOWS", () => Settings.Shadows ? "ON" : "OFF", d => Settings.Shadows = !Settings.Shadows);
            Add("RADAR ICONS", () => Settings.RadarIcons.ToString(), d => Settings.RadarIcons = Wrap(Settings.RadarIcons - 1 + Dir(d), 5) + 1);
            Add("COMFORT SHADE", () => Settings.Vignette == 0 ? "OFF" : Settings.Vignette.ToString(), d => Settings.Vignette = Wrap(Settings.Vignette + Dir(d), 4));
            Add("HEADSET VIEW", () => Views[Mathf.Clamp(Settings.Eyes, 0, 2)], d => { Settings.Eyes = Wrap(Settings.Eyes + Dir(d), 3); recentre(); });
            Add("INVERT PITCH", () => Settings.InvertPitch ? "ON" : "OFF", d => Settings.InvertPitch = !Settings.InvertPitch);
            Add("VOLUME", () => Settings.Volume.ToString(), d => Settings.Volume = Wrap(Settings.Volume + Dir(d), 11));
            Add("RECENTRE VIEW", null, d => { if (d == 0) recentre(); });
        }

        void Add(string name, Func<string> value, Action<int> change) { items.Add(new Item { Name = name, Value = value, Change = change }); }
        static int Dir(int d) { return d == 0 ? 1 : d; }
        static int Wrap(int v, int n) { return (v % n + n) % n; }

        /// <summary>Returns true if something changed.</summary>
        public bool Update(Vector2Int move, bool confirm)
        {
            if (move.y != 0) { index = Wrap(index - move.y, items.Count); return true; }
            if (move.x == 0 && !confirm) return false;
            items[index].Change(confirm ? 0 : move.x);
            Settings.Save();
            return true;
        }

        public string Text()
        {
            var lines = new List<string>();
            for (int i = 0; i < items.Count; i++)
                lines.Add((i == index ? "> " : "  ") + items[i].Name.PadRight(15) + (items[i].Value == null ? "" : items[i].Value()).PadRight(14));
            return string.Join("\n", lines.ToArray());
        }
    }
}
