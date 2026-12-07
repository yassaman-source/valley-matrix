using System;
using System.Collections.Generic;

namespace Valley.WorldMap
{
    // Plain public fields + Lists on purpose: Unity's JsonUtility reads these straight from Resources/Map/map_runtime.json
    // (written by tools/export_map_runtime.py from Assets/Map/map_v3_4.json).

    [Serializable]
    public class MapPlaceData
    {
        public string id;
        public string kind;      // plaza, building, farm, poi, zone, water, bridge
        public string entrance;
        public string home;
        public float x, z, y, w, d;
        public float wy;         // lakes only: water surface height in map space
    }

    [Serializable]
    public class MapPathData
    {
        public string from;
        public string to;
        public string surface;   // dirt, paved, forest
    }

    [Serializable]
    public class RiverPoint
    {
        public float x, z, y;
    }

    [Serializable]
    public class MapRuntimeFile
    {
        public float offsetY = 5f;        // Unity Y = map Y + offsetY (Unity terrain cannot store y < 0)
        public float riverWidth = 16f;
        public float seaY = 0f;           // sea level in map space
        public List<RiverPoint> river = new List<RiverPoint>();
        public List<MapPlaceData> places = new List<MapPlaceData>();
        public List<MapPathData> paths = new List<MapPathData>();

        public MapPlaceData Find(string id)
        {
            for (int i = 0; i < places.Count; i++) if (places[i].id == id) return places[i];
            return null;
        }
    }
}
