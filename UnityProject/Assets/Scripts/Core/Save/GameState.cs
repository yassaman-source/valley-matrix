using System;
using Valley.AI;
using Valley.Calendar;
using Valley.Farm;
using Valley.Items;
using Valley.Prompt;
using Valley.Psychology;

namespace Valley.Save
{
    /// <summary>Everything that is saved. Pure C#; the Unity layer only displays it.</summary>
    public sealed class GameState
    {
        public GameClock Clock { get; }
        public Items.Inventory Inventory { get; }
        public FarmGrid Farm { get; }
        public ParentingSystem Parenting { get; }
        public int Gold { get; set; }
        /// <summary>The player's prompt list (docs/PROMPT_SYSTEM.md). Saved with the game.</summary>
        public PromptQueue Prompts { get; }
        /// <summary>What happened in the village. The Matrix lane reads it; rules write it. Saved.</summary>
        public WorldLog Log { get; }
        /// <summary>Diary notes and growth lines per villager. Saved.</summary>
        public NpcMemoryBook Memories { get; }
        /// <summary>Prepared dialogue wheels per villager. Saved.</summary>
        public SceneBook Scenes { get; }
        /// <summary>Birth year/month (age rules) and the in-game birthday. Saved.</summary>
        public PlayerProfile Profile { get; }
        /// <summary>Story sync by copy-paste (interests, hints, last sync). Saved.</summary>
        public StorySyncState Story { get; }

        public GameState(GameClock clock, Items.Inventory inventory, FarmGrid farm, ParentingSystem parenting, int gold, PromptQueue prompts = null, WorldLog log = null, NpcMemoryBook memories = null, SceneBook scenes = null, PlayerProfile profile = null, StorySyncState story = null)
        {
            if (clock == null) throw new ArgumentNullException(nameof(clock));
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            if (farm == null) throw new ArgumentNullException(nameof(farm));
            if (parenting == null) throw new ArgumentNullException(nameof(parenting));
            Clock = clock; Inventory = inventory; Farm = farm; Parenting = parenting; Gold = gold;
            Prompts = prompts ?? new PromptQueue();
            Log = log ?? new WorldLog();
            Memories = memories ?? new NpcMemoryBook();
            Scenes = scenes ?? new SceneBook();
            Profile = profile ?? new PlayerProfile();
            Story = story ?? new StorySyncState();
            Clock.DayStarted += OnDayStarted;
        }

        public static GameState NewGame(CropCatalog catalog)
        {
            var clock = new GameClock();
            return new GameState(clock, new Items.Inventory(24, 99), new FarmGrid(16, 16, catalog), new ParentingSystem(clock.TotalDays), 100);
        }

        private void OnDayStarted(GameClock c)
        {
            Farm.AdvanceDay(c.Season);
            Parenting.EndOfDay(c.TotalDays);
            BirthdayRules.OnDayStarted(Profile, c, Log);
        }
    }

    public static class SaveService
    {
        public const int CurrentVersion = 1;

        public static SaveData Capture(GameState s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var d = new SaveData
            {
                Version = CurrentVersion,
                Year = s.Clock.Year, Season = (int)s.Clock.Season, Day = s.Clock.Day, MinuteOfDay = s.Clock.MinuteOfDay,
                Gold = s.Gold,
                InventoryCapacity = s.Inventory.Capacity, InventoryMaxStack = s.Inventory.MaxStack,
                FarmColumns = s.Farm.Columns, FarmRows = s.Farm.Rows,
                ChildTraits = s.Parenting.Child.ToArray(),
                LastPositiveDay = s.Parenting.LastPositiveDay,
                Prompts = s.Prompts.Export(),
                PromptsPaused = s.Prompts.IsPaused,
                Events = s.Log.Export(),
                EventsTotal = s.Log.TotalAdded,
                Memories = s.Memories.Export(),
                Scenes = s.Scenes.Export(),
                Profile = s.Profile,
                Story = s.Story
            };
            for (int i = 0; i < s.Inventory.Capacity; i++)
            {
                ItemStack st = s.Inventory.Slot(i);
                if (!st.IsEmpty) d.Items.Add(new ItemStackDto { Slot = i, ItemId = st.ItemId, Count = st.Count });
            }
            for (int x = 0; x < s.Farm.Columns; x++)
            {
                for (int y = 0; y < s.Farm.Rows; y++)
                {
                    Tile t = s.Farm.Get(x, y);
                    if (t.Tilled || t.CropId != null)
                        d.Tiles.Add(new TileDto { X = x, Y = y, Tilled = t.Tilled, Watered = t.Watered, CropId = t.CropId, Stage = t.Stage, DaysInStage = t.DaysInStage });
                }
            }
            return d;
        }

        /// <summary>Upgrade older saves step by step. Refuses saves from a newer game version.</summary>
        public static SaveData Migrate(SaveData d)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            if (d.Version > CurrentVersion) throw new NotSupportedException("Save is from a newer game version: " + d.Version);
            if (d.Version < 1) throw new NotSupportedException("Unknown save version: " + d.Version);
            // Future: while (d.Version < CurrentVersion) d = Steps[d.Version](d);
            return d;
        }

        public static GameState Restore(SaveData data, CropCatalog catalog)
        {
            SaveData d = Migrate(data);
            var clock = new GameClock(d.Year, (Season)d.Season, d.Day, d.MinuteOfDay);
            var inv = new Items.Inventory(d.InventoryCapacity, d.InventoryMaxStack);
            if (d.Items != null) foreach (ItemStackDto it in d.Items) inv.SetSlot(it.Slot, it.ItemId, it.Count);
            var farm = new FarmGrid(d.FarmColumns, d.FarmRows, catalog);
            if (d.Tiles != null)
                foreach (TileDto t in d.Tiles) farm.RestoreTile(t.X, t.Y, t.Tilled, t.Watered, t.CropId, t.Stage, t.DaysInStage);
            var parenting = new ParentingSystem(d.LastPositiveDay);
            if (d.ChildTraits != null) parenting.Child.LoadFrom(d.ChildTraits);
            var prompts = new PromptQueue();
            prompts.Restore(d.Prompts, d.PromptsPaused);   // missing in older saves: empty list, nothing breaks
            var log = new WorldLog();
            log.Restore(d.Events, d.EventsTotal);
            var memories = new NpcMemoryBook();
            memories.Restore(d.Memories);
            var scenes = new SceneBook();
            scenes.Restore(d.Scenes);
            return new GameState(clock, inv, farm, parenting, d.Gold, prompts, log, memories, scenes, d.Profile, d.Story);
        }
    }
}
