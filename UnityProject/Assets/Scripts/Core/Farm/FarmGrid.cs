using System;
using Valley.Calendar;

namespace Valley.Farm
{
    public enum FarmResult
    {
        Ok,
        OutOfBounds,
        AlreadyTilled,
        NotTilled,
        Occupied,
        UnknownCrop,
        WrongSeason,
        NoCrop,
        NotRipe
    }

    public sealed class Tile
    {
        public bool Tilled { get; internal set; }
        public bool Watered { get; internal set; }
        public string CropId { get; internal set; }
        public int Stage { get; internal set; }
        public int DaysInStage { get; internal set; }
    }

    /// <summary>Pure C# farm grid. No MonoBehaviour, so it is unit-testable outside Unity.</summary>
    public sealed class FarmGrid
    {
        private readonly Tile[,] tiles;
        private readonly CropCatalog catalog;

        public CropCatalog Catalog { get { return catalog; } }
        public int Columns { get; }
        public int Rows { get; }

        public FarmGrid(int columns, int rows, CropCatalog catalog)
        {
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            Columns = columns;
            Rows = rows;
            this.catalog = catalog;
            tiles = new Tile[columns, rows];
            for (int x = 0; x < columns; x++)
                for (int y = 0; y < rows; y++)
                    tiles[x, y] = new Tile();
        }

        public bool InBounds(int x, int y) { return x >= 0 && y >= 0 && x < Columns && y < Rows; }

        /// <summary>Returns the live tile (read its properties; mutate only through the methods below).</summary>
        public Tile Get(int x, int y)
        {
            if (!InBounds(x, y)) throw new ArgumentOutOfRangeException("tile out of bounds");
            return tiles[x, y];
        }

        public FarmResult Till(int x, int y)
        {
            if (!InBounds(x, y)) return FarmResult.OutOfBounds;
            Tile t = tiles[x, y];
            if (t.Tilled) return FarmResult.AlreadyTilled;
            t.Tilled = true;
            return FarmResult.Ok;
        }

        public FarmResult Plant(int x, int y, string cropId, Season season)
        {
            if (!InBounds(x, y)) return FarmResult.OutOfBounds;
            Tile t = tiles[x, y];
            if (!t.Tilled) return FarmResult.NotTilled;
            if (t.CropId != null) return FarmResult.Occupied;
            CropDefinition def;
            if (!catalog.TryGet(cropId, out def)) return FarmResult.UnknownCrop;
            if (!def.GrowsIn(season)) return FarmResult.WrongSeason;
            t.CropId = def.Id;
            t.Stage = 0;
            t.DaysInStage = 0;
            return FarmResult.Ok;
        }

        public FarmResult Water(int x, int y)
        {
            if (!InBounds(x, y)) return FarmResult.OutOfBounds;
            Tile t = tiles[x, y];
            if (!t.Tilled) return FarmResult.NotTilled;
            t.Watered = true;
            return FarmResult.Ok;
        }

        public FarmResult Harvest(int x, int y, out string itemId, out int count)
        {
            itemId = null;
            count = 0;
            if (!InBounds(x, y)) return FarmResult.OutOfBounds;
            Tile t = tiles[x, y];
            if (t.CropId == null) return FarmResult.NoCrop;
            CropDefinition def;
            if (!catalog.TryGet(t.CropId, out def)) return FarmResult.UnknownCrop;
            if (t.Stage < def.RipeStage) return FarmResult.NotRipe;
            itemId = def.HarvestItemId;
            count = def.HarvestCount;
            ClearCrop(t);
            return FarmResult.Ok;
        }

        /// <summary>
        /// Advance one day: watered crops grow, crops out of season wither, water dries.
        /// Returns how many crops withered.
        /// </summary>
        public int AdvanceDay(Season today)
        {
            int withered = 0;
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    Tile t = tiles[x, y];
                    if (t.CropId != null)
                    {
                        CropDefinition def;
                        if (!catalog.TryGet(t.CropId, out def) || !def.GrowsIn(today))
                        {
                            ClearCrop(t);
                            withered++;
                        }
                        else if (t.Watered && t.Stage < def.RipeStage)
                        {
                            t.DaysInStage++;
                            if (t.DaysInStage >= def.DaysPerStage[t.Stage])
                            {
                                t.Stage++;
                                t.DaysInStage = 0;
                            }
                        }
                    }
                    t.Watered = false;
                }
            }
            return withered;
        }

        /// <summary>Used by the save system. Unknown crops or bad stages are dropped, never trusted.</summary>
        public void RestoreTile(int x, int y, bool tilled, bool watered, string cropId, int stage, int daysInStage)
        {
            if (!InBounds(x, y)) return;
            Tile t = tiles[x, y];
            t.Tilled = tilled;
            t.Watered = watered;
            ClearCrop(t);
            CropDefinition def;
            if (tilled && cropId != null && catalog.TryGet(cropId, out def)
                && stage >= 0 && stage <= def.RipeStage && daysInStage >= 0)
            {
                t.CropId = def.Id;
                t.Stage = stage;
                t.DaysInStage = daysInStage;
            }
        }

        private static void ClearCrop(Tile t)
        {
            t.CropId = null;
            t.Stage = 0;
            t.DaysInStage = 0;
        }
    }
}
