// Valley Matrix Map Placer v3.4 - Unity 6. Original by Grok (2026-10-23); Claude 2026-10-24 changes, all marked "CLAUDE:":
//  - own namespace + assembly (Valley.Map) so EditMode tests can reference it
//  - shader fallback: Shader.Find("Universal Render Pipeline/Lit") is null when URP is not installed (CI project), and
//    `new Material(null)` throws
//  - extra fields (addressables_group, standalone) parsed; LastPlacedCount for tests
// UNVERIFIED: not yet compiled by Unity at the time of writing; see docs/UNITY_CI.md.
using System.Collections.Generic;
using UnityEngine;

namespace Valley.MapTools
{
    [System.Serializable]
    public class MapPlace
    {
        public string id = "";
        public float x, z, y;
        public float w, d;
        public string entrance = "";
        public string inside = "";
        public string notes = "";
        public string home = "";
        public string chunk = "";
        public string status = "";
        public string unlock = "";
        public string owner = "";
        public bool standalone;
        public string addressables_group = ""; // CLAUDE: parsed (was dropped)
    }

    [System.Serializable]
    public class MapTerrain
    {
        public float global_y_offset = 0f; // CLAUDE: Unity terrain cannot store y<0; heightmaps are baked as world_y + this
        public float sea_level_y = 0f;
        public float hidden_lake_water_y = 0f;
    }

    [System.Serializable]
    public class MapData
    {
        public MapTerrain terrain = new MapTerrain();
        public string title = "";
        public string version = "";
        public List<MapPlace> places = new List<MapPlace>();
    }

    public class MapPlacer : MonoBehaviour
    {
        [Header("JSON")]
        public TextAsset mapJson;
        public bool createEmptyMarkers = true;
        public bool createBoxColliders = false;
        public float markerScale = 1f;

        [Header("Shared Material (one only)")]
        public Material sharedMarkerMat;

        [Header("Parents")]
        public Transform placesParent;

        public int LastPlacedCount { get; private set; }

        [ContextMenu("Place All From JSON")]
        public void PlaceAll()
        {
            LastPlacedCount = 0;
            if (mapJson == null) { Debug.LogError("MapPlacer: assign the map JSON TextAsset first."); return; }

            MapData data = JsonUtility.FromJson<MapData>(mapJson.text);
            if (data == null || data.places == null || data.places.Count == 0)
            {
                Debug.LogError("MapPlacer: failed to parse JSON or empty places.");
                return;
            }

            if (placesParent == null)
            {
                var go = new GameObject("Places");
                go.transform.SetParent(transform);
                placesParent = go.transform;
            }

            for (int i = placesParent.childCount - 1; i >= 0; i--)
            {
#if UNITY_EDITOR
                DestroyImmediate(placesParent.GetChild(i).gameObject);
#else
                Destroy(placesParent.GetChild(i).gameObject);
#endif
            }

            if (sharedMarkerMat == null)
            {
                // CLAUDE: fallback chain instead of a null shader
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    sharedMarkerMat = new Material(sh);
                    sharedMarkerMat.color = new Color(0.85f, 0.8f, 0.75f, 0.7f);
                }
                else Debug.LogWarning("MapPlacer: no shader found, markers use the default material.");
            }

            foreach (var p in data.places)
            {
                GameObject marker = new GameObject(p.id);
                marker.transform.SetParent(placesParent);
                marker.transform.position = new Vector3(p.x, p.y + data.terrain.global_y_offset, p.z); // CLAUDE: +offset, same as the baked heightmaps

                if (createEmptyMarkers)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = p.id + "_marker";
                    cube.transform.SetParent(marker.transform);
                    cube.transform.localPosition = Vector3.zero;
                    cube.transform.localScale = new Vector3(
                        Mathf.Max(2f, p.w * 0.15f), 2f, Mathf.Max(2f, p.d * 0.15f)) * markerScale;

                    if (!createBoxColliders)
                    {
                        var col = cube.GetComponent<Collider>();
                        if (col) DestroyImmediate(col);
                    }

                    var rend = cube.GetComponent<Renderer>();
                    if (rend && sharedMarkerMat != null) rend.sharedMaterial = sharedMarkerMat;
                }

                var meta = marker.AddComponent<MapPlaceMeta>();
                meta.id = p.id;
                meta.footprintW = p.w;
                meta.footprintD = p.d;
                meta.entrance = p.entrance ?? "";
                meta.inside = p.inside ?? "";
                meta.notes = p.notes ?? "";
                meta.home = p.home ?? "";
                meta.chunk = p.chunk ?? "";
                meta.status = p.status ?? "";
                meta.unlock = p.unlock ?? "";
                meta.owner = p.owner ?? "";
                meta.addressablesGroup = p.addressables_group ?? "";
                LastPlacedCount++;
            }

            Debug.Log($"MapPlacer: placed {LastPlacedCount} places.");
        }
    }
}
