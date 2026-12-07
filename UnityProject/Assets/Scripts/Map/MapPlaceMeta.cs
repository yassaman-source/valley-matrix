// Valley Matrix - MapPlaceMeta.cs (Grok, 2026-10-23). Must live in its own file: Unity loses the script if class name != file name.
using UnityEngine;

namespace Valley.MapTools
{
    public class MapPlaceMeta : MonoBehaviour
    {
        public string id = "";
        public float footprintW;
        public float footprintD;
        public string entrance = "";
        public string inside = "";
        public string notes = "";
        public string home = "";
        public string chunk = "";
        public string status = "";
        public string unlock = "";
        public string owner = "";
        public string addressablesGroup = "";
    }
}
