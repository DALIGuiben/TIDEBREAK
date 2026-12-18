using System;
using System.IO;
using UnityEngine;
namespace Tidebreak
{
    [Serializable] public class SaveData { public int version = 1; public int firstContactStars; public int kills; public float volume = .5f; public bool reducedMotion; }
    public sealed class SaveService
    {
        readonly string path;
        public SaveService(string directory) { Directory.CreateDirectory(directory); path = Path.Combine(directory, "tidebreak.json"); }
        public SaveData Load()
        {
            foreach (string file in new[] { path, path + ".bak" })
                try { if (File.Exists(file)) { var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(file)); if (s != null && s.version == 1 && s.firstContactStars >= 0 && s.firstContactStars <= 3 && s.kills >= 0) { s.volume = Mathf.Clamp01(s.volume); return s; } } }
                catch (Exception e) when (e is IOException || e is ArgumentException) { Debug.LogWarning("Save recovery: " + e.Message); }
            return new SaveData();
        }
        public void Write(SaveData save)
        {
            string temp = path + ".tmp"; File.WriteAllText(temp, JsonUtility.ToJson(save, true));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak"); else File.Move(temp, path);
        }
    }
}
