using System;
using System.IO;
using UnityEngine;

namespace Tidebreak
{
    [Serializable]
    public class SaveData
    {
        public int version = 2;
        public int[] stars = new int[8];
        public int[] tech = new int[6];
        public int endlessBest, endlessMedals, kills;
        public float musicVolume = .6f, sfxVolume = .8f;
        public bool haptics = true, damageNumbers = true, screenShake = true;
        public int introsSeen;   // bit per mission
        // v1 legacy field, migrated on load
        public int firstContactStars;

        public int TotalStars { get { int s = 0; foreach (var v in stars) s += v; return s + endlessMedals; } }
        public int SpentStars
        {
            get
            {
                int s = 0;
                for (int i = 0; i < tech.Length && i < Campaign.Techs.Length; i++)
                    for (int r = 0; r < tech[i]; r++) s += Campaign.Techs[i].costs[r];
                return s;
            }
        }
        public int AvailableStars => TotalStars - SpentStars;
        public bool Unlocked(int mission) => mission == 0 || (mission < stars.Length && stars[mission - 1] > 0);
        public int HighestUnlocked { get { int h = 0; for (int i = 0; i < stars.Length; i++) if (Unlocked(i)) h = i; return h; } }

        public void Sanitize()
        {
            if (stars == null || stars.Length != 8) { var s = new int[8]; if (stars != null) Array.Copy(stars, s, Math.Min(8, stars.Length)); stars = s; }
            if (tech == null || tech.Length != 6) { var t = new int[6]; if (tech != null) Array.Copy(tech, t, Math.Min(6, tech.Length)); tech = t; }
            if (version < 2) { stars[0] = Math.Max(stars[0], firstContactStars); version = 2; }
            for (int i = 0; i < 8; i++) stars[i] = Math.Max(0, Math.Min(3, stars[i]));
            for (int i = 0; i < 6; i++) tech[i] = Math.Max(0, Math.Min(3, tech[i]));
            endlessBest = Math.Max(0, endlessBest); endlessMedals = Math.Max(0, Math.Min(5, endlessMedals)); kills = Math.Max(0, kills);
            introsSeen = Math.Max(0, Math.Min(255, introsSeen));
            musicVolume = Mathf.Clamp01(musicVolume); sfxVolume = Mathf.Clamp01(sfxVolume);
            while (SpentStars > TotalStars) { int i = Array.FindLastIndex(tech, r => r > 0); if (i < 0) break; tech[i]--; }
        }
    }

    public sealed class SaveService
    {
        readonly string path;
        public SaveService(string directory) { Directory.CreateDirectory(directory); path = Path.Combine(directory, "tidebreak.json"); }

        public SaveData Load()
        {
            foreach (string file in new[] { path, path + ".bak" })
            {
                try
                {
                    if (!File.Exists(file)) continue;
                    var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(file));
                    if (s != null && (s.version == 1 || s.version == 2)) { s.Sanitize(); return s; }
                }
                catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
                { Debug.LogWarning("Save recovery: " + e.Message); }
            }
            var fresh = new SaveData(); fresh.Sanitize(); return fresh;
        }

        public void Write(SaveData save)
        {
            string temp = path + ".tmp"; File.WriteAllText(temp, JsonUtility.ToJson(save, true));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak"); else File.Move(temp, path);
        }
    }
}
