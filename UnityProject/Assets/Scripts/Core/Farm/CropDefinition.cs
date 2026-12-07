using System;
using System.Collections.Generic;
using Valley.Calendar;

namespace Valley.Farm
{
    /// <summary>Immutable crop rules. Values are original placeholders, tune freely.</summary>
    public sealed class CropDefinition
    {
        public string Id { get; }
        public string HarvestItemId { get; }
        public int HarvestCount { get; }
        /// <summary>Watered days needed to leave stage i. Length N means stages 0..N, ripe at N.</summary>
        public IReadOnlyList<int> DaysPerStage { get; }
        public IReadOnlyList<Season> Seasons { get; }
        public int RipeStage { get { return DaysPerStage.Count; } }

        public CropDefinition(string id, string harvestItemId, int harvestCount, int[] daysPerStage, Season[] seasons)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id required", nameof(id));
            if (string.IsNullOrEmpty(harvestItemId)) throw new ArgumentException("harvestItemId required", nameof(harvestItemId));
            if (harvestCount < 1) throw new ArgumentOutOfRangeException(nameof(harvestCount));
            if (daysPerStage == null || daysPerStage.Length == 0) throw new ArgumentException("at least one growth stage", nameof(daysPerStage));
            foreach (int d in daysPerStage) if (d < 1) throw new ArgumentOutOfRangeException(nameof(daysPerStage));
            if (seasons == null || seasons.Length == 0) throw new ArgumentException("at least one season", nameof(seasons));
            Id = id;
            HarvestItemId = harvestItemId;
            HarvestCount = harvestCount;
            DaysPerStage = (int[])daysPerStage.Clone();
            Seasons = (Season[])seasons.Clone();
        }

        public bool GrowsIn(Season season)
        {
            foreach (Season s in Seasons) if (s == season) return true;
            return false;
        }
    }

    public sealed class CropCatalog
    {
        private readonly Dictionary<string, CropDefinition> byId = new Dictionary<string, CropDefinition>();
        private readonly List<CropDefinition> ordered = new List<CropDefinition>();

        /// <summary>All crops in registration order (deterministic).</summary>
        public IReadOnlyList<CropDefinition> All { get { return ordered; } }

        /// <summary>First registered crop that grows in the season, or null.</summary>
        public CropDefinition FirstGrowingIn(Season season)
        {
            for (int i = 0; i < ordered.Count; i++) if (ordered[i].GrowsIn(season)) return ordered[i];
            return null;
        }

        public void Register(CropDefinition crop)
        {
            if (crop == null) throw new ArgumentNullException(nameof(crop));
            if (byId.ContainsKey(crop.Id)) throw new ArgumentException("duplicate crop id: " + crop.Id);
            byId.Add(crop.Id, crop);
            ordered.Add(crop);
        }

        public bool TryGet(string id, out CropDefinition crop)
        {
            if (id == null) { crop = null; return false; }
            return byId.TryGetValue(id, out crop);
        }

        /// <summary>Small original starter set for prototypes and tests.</summary>
        public static CropCatalog CreateDefault()
        {
            var c = new CropCatalog();
            c.Register(new CropDefinition("turnip", "turnip", 1, new[] { 2, 2, 2 }, new[] { Season.Spring }));
            c.Register(new CropDefinition("tomato", "tomato", 2, new[] { 3, 3, 3 }, new[] { Season.Summer }));
            c.Register(new CropDefinition("pumpkin", "pumpkin", 1, new[] { 4, 4, 4 }, new[] { Season.Autumn }));
            return c;
        }
    }
}
