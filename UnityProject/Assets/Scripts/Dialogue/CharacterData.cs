using System;
using System.IO;
using UnityEngine;

namespace Valley.Dialogue
{
    [CreateAssetMenu(menuName = "Valley/Character Data", fileName = "CharacterData")]
    public class CharacterData : ScriptableObject
    {
        public string id;
        public string displayName;
        public int age;
        public string role;
        public bool romanceable;
        public int heightCm;
        public TextAsset characterJson;
        public TextAsset persona;
        public TextAsset memorySchema;

        [ContextMenu("Load From Streaming Assets JSON")]
        public void LoadFromStreaming()
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Characters", id, "character.json");
            if (!File.Exists(path))
            {
                Debug.LogWarning("No character.json for " + id);
                return;
            }
            var raw = File.ReadAllText(path);
            var dto = JsonUtility.FromJson<CharacterDto>(raw);
            if (dto == null) return;
            displayName = dto.name;
            age = dto.age;
            role = dto.role;
            romanceable = dto.romanceable;
            heightCm = dto.heightCm;
        }

        [Serializable]
        class CharacterDto
        {
            public string id;
            public string name;
            public int age;
            public string role;
            public bool romanceable;
            public int heightCm;
        }
    }
}
