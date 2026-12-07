using System;
using System.Collections.Generic;

namespace Valley.WorldMap
{
    /// <summary>
    /// One kind of prop placed on the map: scattered inside a rectangle ("scatter") or put at one spot ("single").
    /// Data-driven on purpose: whoever has the models edits Resources/Map/map_props.json, not code.
    /// words = comma separated lowercase name fragments; the builder uses the first prefab under Assets/Art whose name contains one of them,
    /// otherwise a coloured placeholder of the given shape and size, and lists the prop as NEED in MapBuildReport.md.
    /// </summary>
    [Serializable]
    public class PropEntry
    {
        public string id;          // unique, e.g. "beach_palm"
        public string words;       // "palm,coconut"
        public string kind;        // scatter | single
        public string on;          // any | sand | grass | forest   (ground the prop may stand on)
        public float x, z;         // centre
        public float w, d;         // scatter rectangle (ignored for single)
        public int count;          // scatter: how many (single: ignored, 1)
        public float yaw;          // single: heading in degrees
        public float minScale = 1f, maxScale = 1f;
        public string shape;       // placeholder: box | cylinder | sphere
        public float size;         // placeholder size in metres (height; width = size * 0.6 for box/cylinder)
        public string color;       // placeholder colour "#RRGGBB"
    }

    [Serializable]
    public class MapPropsFile
    {
        public List<PropEntry> props = new List<PropEntry>();
    }
}
