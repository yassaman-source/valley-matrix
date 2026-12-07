using System;
using System.Collections.Generic;
using Valley.AI;
using Valley.Prompt;

namespace Valley.Save
{
    // Plain public fields and Lists on purpose: Unity's JsonUtility needs [Serializable]
    // classes with public fields (no properties, no Dictionary, no readonly).
    [Serializable] public sealed class ItemStackDto { public int Slot; public string ItemId; public int Count; }

    [Serializable]
    public sealed class TileDto
    {
        public int X; public int Y;
        public bool Tilled; public bool Watered;
        public string CropId; public int Stage; public int DaysInStage;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int Version;
        public int Year; public int Season; public int Day; public int MinuteOfDay;
        public int Gold;
        public int InventoryCapacity; public int InventoryMaxStack;
        public List<ItemStackDto> Items = new List<ItemStackDto>();
        public int FarmColumns; public int FarmRows;
        public List<TileDto> Tiles = new List<TileDto>();
        public float[] ChildTraits;
        public long LastPositiveDay;
        /// <summary>Villagers' questions and what they learned online (docs/NPC_EVOLUTION.md). Missing in old saves: JsonUtility leaves the default.</summary>
        public CuriosityLog Curiosity = new CuriosityLog();
        /// <summary>Birth year/month (local only) and the online opt-in. Unknown age = strict rules.</summary>
        public PlayerProfile Profile = new PlayerProfile();
        /// <summary>Copy-paste story sync (docs/STORY_SYNC.md): interests, villager hints, planned events, last sync stamps. Missing in old saves: empty.</summary>
        public StorySyncState Story = new StorySyncState();
        /// <summary>The prompt list (docs/PROMPT_SYSTEM.md). Missing in old saves: empty. No version bump needed, JsonUtility keeps the default.</summary>
        public List<PlayerPrompt> Prompts = new List<PlayerPrompt>();
        public bool PromptsPaused;
        /// <summary>The village log and the diary notes (Matrix lane). Missing in old saves: empty.</summary>
        public List<WorldEvent> Events = new List<WorldEvent>();
        public long EventsTotal;
        public List<NpcMemory> Memories = new List<NpcMemory>();
        /// <summary>Prepared dialogue wheels (written by the 1.5B model, kept so a model switch or restart does not lose them). Missing in old saves: empty.</summary>
        public List<DialogueScene> Scenes = new List<DialogueScene>();
    }
}
