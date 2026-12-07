using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using Valley.Save;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Disk I/O for saves (JsonUtility). Writes a temp file then swaps it in, so a crash or an iOS
    /// kill mid-write cannot destroy the previous save. Never throws on read: a bad file returns false.
    /// </summary>
    public static class JsonSaveStore
    {
        private static string PathFor(string slot)
        {
            if (string.IsNullOrEmpty(slot) || !Regex.IsMatch(slot, "^[A-Za-z0-9_-]{1,32}$"))
                throw new ArgumentException("slot must be 1-32 chars of letters, digits, _ or -");
            return Path.Combine(Application.persistentDataPath, "valley_" + slot + ".json");
        }

        public static void Write(string slot, SaveData data)
        {
            string path = PathFor(slot);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
            else File.Move(tmp, path);
        }

        public static bool TryRead(string slot, out SaveData data)
        {
            data = null;
            try
            {
                string path = PathFor(slot);
                if (!File.Exists(path)) return false;
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null;
            }
            catch (Exception)
            {
                data = null;
                return false;
            }
        }
    }
}
