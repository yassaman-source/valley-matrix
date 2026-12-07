using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Valley.UnityLayer;
using Valley.WorldMap;

namespace Valley.EditorTools
{
    /// <summary>
    /// Menu: Valley > Build Full Map (or Build Test Slice). Builds Assets/Scenes/ValleyTest.unity from Resources/Map/map_runtime.json:
    /// terrain in 512 m tiles (heights from TerrainShape), 5 ground textures, sea, river, lakes, buildings, bridges, farm plots,
    /// trees and flowers, player spawn, follow camera and the game objects (GameBootstrap, AiController, PromptController, prompt UI).
    /// It uses prefabs found under Assets/Art when their names match, otherwise simple coloured placeholders, so it works with no art imported,
    /// and writes Assets/Generated/MapBuildReport.md listing what was real and what is still a placeholder.
    /// UNVERIFIED: never run in Unity. Generated files go to Assets/Generated (safe to delete and rebuild).
    /// </summary>
    public static class ValleyMapBuilder
    {
        private const float TileSize = 512f, MaxHeight = 128f;
        private const int HeightRes = 257, AlphaRes = 256, LayerCount = 8;
        private const string Gen = "Assets/Generated";
        private const float LabelSize = 0.5f;
        private const int MaxTrees = 40000, MaxFlowers = 14000;

        private static float minX, minZ;
        private static int tilesX, tilesZ;
        private static TerrainShape shape;
        private static MapRuntimeFile map;
        private static bool usePacks;
        private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        private static List<GameObject> artPrefabs;
        private static readonly List<string> report = new List<string>();
        private static GameObject[] treeProtos;     // broadleaf..., conifer..., palm, flowers...
        private static int broadN, coniferN, flowerN;

        private static float MaxX { get { return minX + tilesX * TileSize; } }
        private static float MaxZ { get { return minZ + tilesZ * TileSize; } }

        [MenuItem("Valley/Build Full Map")]
        public static void BuildFull() { Build(true, true); }

        [MenuItem("Valley/Build Full Map (placeholders only)")]
        public static void BuildFullPlain() { Build(false, true); }

        [MenuItem("Valley/Build Test Slice (center only)")]
        public static void BuildSlice() { Build(true, false); }

        /// <summary>Headless entry for cloud builds (Unity Build Automation pre-export / -executeMethod). Same as the menu, no dialogs.</summary>
        public static void BuildForCloud() { Build(true, true); }

        private static void Build(bool packs, bool full)
        {
            usePacks = packs;
            if (full) { minX = -3072f; minZ = -2048f; tilesX = 12; tilesZ = 8; }
            else { minX = -1024f; minZ = -1024f; tilesX = 4; tilesZ = 6; }
            try
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var ta = Resources.Load<TextAsset>("Map/map_runtime");
                if (ta == null) { Debug.LogError("Resources/Map/map_runtime.json missing. Run: python3 tools/export_map_runtime.py"); return; }
                map = JsonUtility.FromJson<MapRuntimeFile>(ta.text);
                shape = new TerrainShape(map);
                mats.Clear(); report.Clear();
                artPrefabs = null;
                if (Directory.Exists(Gen)) AssetDatabase.DeleteAsset(Gen);
                AssetDatabase.CreateFolder("Assets", "Generated");
                AssetDatabase.CreateFolder(Gen, "Materials"); AssetDatabase.CreateFolder(Gen, "Textures"); AssetDatabase.CreateFolder(Gen, "Tiles");
                Directory.CreateDirectory("Assets/Scenes");

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                report.Add("# Map build report\n\nMode: " + (full ? "full map" : "test slice") + ", art packs " + (packs ? "ON" : "OFF") +
                           (Directory.Exists("Assets/Art") ? "" : " (Assets/Art does not exist: everything is a placeholder)") + "\n");
                TerrainLayer[] layers = MakeLayers();
                BuildTerrain(layers);
                ShowProgress("Water", 0.7f);
                BuildWater();
                ShowProgress("Buildings", 0.75f);
                BuildPlaces();
                BuildFarm();
                ShowProgress("Props", 0.8f);
                BuildProps();
                ShowProgress("Trees and flowers", 0.85f);
                PlantAll();
                ShowProgress("Game", 0.95f);
                Transform player = BuildPlayerAndGame();
                BuildCameraAndLight(player);
                SetInputHandlingBoth();

                string path = "Assets/Scenes/ValleyTest.unity";
                EditorSceneManager.SaveScene(scene, path);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
                File.WriteAllText(Gen + "/MapBuildReport.md", string.Join("\n", report.ToArray()));
                AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
                Debug.Log("Valley map built: " + path + ". Report: " + Gen + "/MapBuildReport.md. Press Play. (If the toast shows errors: Window > TextMeshPro > Import TMP Essential Resources.)");
            }
            catch (Exception e) { Debug.LogError("Map build failed: " + e); }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static void ShowProgress(string what, float f) { EditorUtility.DisplayProgressBar("Valley map", what, f); }

        // ---- terrain -------------------------------------------------------------------------------------------------------

        private static void BuildTerrain(TerrainLayer[] layers)
        {
            var root = new GameObject("Terrain").transform;
            float step = TileSize / (HeightRes - 1), cell = TileSize / AlphaRes;
            int total = tilesX * tilesZ, n = 0;
            for (int tz = 0; tz < tilesZ; tz++)
                for (int tx = 0; tx < tilesX; tx++, n++)
                {
                    ShowProgress("Terrain tile " + (n + 1) + "/" + total, 0.05f + 0.6f * n / total);
                    float ox = minX + tx * TileSize, oz = minZ + tz * TileSize;
                    var td = new TerrainData { heightmapResolution = HeightRes };
                    td.size = new Vector3(TileSize, MaxHeight, TileSize);
                    var heights = new float[HeightRes, HeightRes];
                    for (int zi = 0; zi < HeightRes; zi++)
                        for (int xi = 0; xi < HeightRes; xi++)
                            heights[zi, xi] = Mathf.Clamp01(shape.HeightAt(ox + xi * step, oz + zi * step) / MaxHeight);
                    td.SetHeights(0, 0, heights);

                    td.terrainLayers = layers;
                    td.alphamapResolution = AlphaRes;
                    var a = new float[AlphaRes, AlphaRes, LayerCount];
                    for (int zi = 0; zi < AlphaRes; zi++)
                        for (int xi = 0; xi < AlphaRes; xi++)
                        {
                            float x = ox + (xi + 0.5f) * cell, z = oz + (zi + 0.5f) * cell;
                            float steep = td.GetSteepness((xi + 0.5f) / AlphaRes, (zi + 0.5f) / AlphaRes);
                            a[zi, xi, (int)shape.SurfaceAt(x, z, steep)] = 1f;
                        }
                    Blur(a);
                    td.SetAlphamaps(0, 0, a);

                    AssetDatabase.CreateAsset(td, Gen + "/Tiles/Tile_" + tx + "_" + tz + ".asset");
                    GameObject go = Terrain.CreateTerrainGameObject(td);
                    go.name = "Tile_" + tx + "_" + tz;
                    go.transform.SetParent(root, false);
                    go.transform.position = new Vector3(ox, 0f, oz);
                    Terrain t = go.GetComponent<Terrain>();
                    t.drawInstanced = true; t.allowAutoConnect = true; t.groupingID = 1;
                    t.treeDistance = 700f; t.treeBillboardDistance = 160f;
                }
        }

        // order = Surface enum: Grass, Dirt, Rock, Sand, Paved, WetSand, ForestFloor, Snow
        private static readonly Color[] layerColors =
        {
            new Color(0.36f, 0.56f, 0.26f), new Color(0.50f, 0.38f, 0.25f), new Color(0.50f, 0.50f, 0.52f), new Color(0.80f, 0.74f, 0.52f),
            new Color(0.64f, 0.62f, 0.60f), new Color(0.58f, 0.51f, 0.37f), new Color(0.33f, 0.27f, 0.17f), new Color(0.93f, 0.95f, 0.98f)
        };
        private static readonly string[][] layerWords =
        {
            new[] { "grass" }, new[] { "dirt", "soil", "mud" }, new[] { "rock", "stone", "cliff" }, new[] { "sand" },
            new[] { "cobble", "paving", "brick" }, new[] { "shoreline", "wetsand" }, new[] { "leaflitter", "forestfloor", "needle" }, new[] { "snow" }
        };
        private static readonly string[] layerNames = { "Grass", "Dirt", "Rock", "Sand", "Paved", "WetSand", "ForestFloor", "Snow" };

        private static TerrainLayer[] MakeLayers()
        {
            var layers = new TerrainLayer[LayerCount];
            for (int i = 0; i < LayerCount; i++)
            {
                Texture2D tex = usePacks ? FindTexture(layerWords[i]) : null;
                report.Add("- Ground texture **" + layerNames[i] + "**: " + (tex != null ? "from pack (" + tex.name + ")" : "generated placeholder"));
                if (tex == null) tex = MakeNoiseTexture(layerNames[i], layerColors[i]);
                var l = new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(10f, 10f) };
                AssetDatabase.CreateAsset(l, Gen + "/Layer_" + layerNames[i] + ".terrainlayer");
                layers[i] = l;
            }
            return layers;
        }

        private static void Blur(float[,,] a)
        {
            int n = a.GetLength(0), c = a.GetLength(2);
            var o = new float[n, n, c];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    float sum = 0f;
                    for (int k = 0; k < c; k++)
                    {
                        float v = 0f; int cnt = 0;
                        for (int dz = -1; dz <= 1; dz++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int zz = z + dz, xx = x + dx;
                                if (zz < 0 || xx < 0 || zz >= n || xx >= n) continue;
                                v += a[zz, xx, k]; cnt++;
                            }
                        o[z, x, k] = v / cnt; sum += o[z, x, k];
                    }
                    for (int k = 0; k < c; k++) o[z, x, k] /= Mathf.Max(0.0001f, sum);
                }
            Array.Copy(o, a, o.Length);
        }

        private static Texture2D MakeNoiseTexture(string name, Color baseColor)
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGB24, true);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float v = (TerrainShape.Noise(x * 0.12f, y * 0.12f) - 0.5f) * 0.22f + (TerrainShape.Noise(x * 0.5f, y * 0.5f) - 0.5f) * 0.08f;
                    t.SetPixel(x, y, new Color(Mathf.Clamp01(baseColor.r + v), Mathf.Clamp01(baseColor.g + v), Mathf.Clamp01(baseColor.b + v)));
                }
            t.Apply();
            string path = Gen + "/Textures/" + name + ".png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D FindTexture(string[] words)
        {
            if (!Directory.Exists("Assets/Art")) return null;
            string[] bad = { "normal", "_n.", "_nrm", "mask", "height", "spec", "_ao", "metal", "rough", "emiss" };
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string lower = Path.GetFileName(p).ToLowerInvariant();
                bool skip = false;
                for (int i = 0; i < bad.Length; i++) if (lower.Contains(bad[i])) skip = true;
                if (skip) continue;
                for (int i = 0; i < words.Length; i++) if (lower.Contains(words[i])) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            return null;
        }

        // ---- water ---------------------------------------------------------------------------------------------------------

        private static void BuildWater()
        {
            var root = new GameObject("Water").transform;
            Material water = Mat("Water", new Color(0.18f, 0.45f, 0.75f), 0.85f);
            float seaY = map.seaY + map.offsetY;

            // sea: one big slab south of the land (everything under seaY is under water anyway)
            GameObject sea = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sea.name = "Sea"; sea.transform.SetParent(root, false);
            float seaZ0 = minZ - 1500f, seaZ1 = Mathf.Min(MaxZ, -1500f);
            if (seaZ1 > seaZ0 + 10f)
            {
                sea.transform.position = new Vector3((minX + MaxX) * 0.5f, seaY - 0.5f, (seaZ0 + seaZ1) * 0.5f);
                sea.transform.localScale = new Vector3(MaxX - minX + 3000f, 1f, seaZ1 - seaZ0);
                sea.GetComponent<MeshRenderer>().sharedMaterial = water;
                UnityEngine.Object.DestroyImmediate(sea.GetComponent<Collider>());
            }
            else UnityEngine.Object.DestroyImmediate(sea);

            // river ribbon, north to south; the surface may only fall downstream
            var verts = new List<Vector3>(); var tris = new List<int>();
            float prevY = float.MaxValue, rw = map.riverWidth * 0.5f + 4f;
            float zTop = Mathf.Min(MaxZ - 1f, map.river[0].z), zBottom = Mathf.Max(minZ + 1f, map.river[map.river.Count - 1].z);
            for (float z = zTop; z >= zBottom; z -= 25f)
            {
                float cx = shape.RiverX(z);
                float y = Mathf.Min(prevY, Mathf.Max(seaY, shape.HeightAt(cx, z) + 1.3f));
                prevY = y;
                verts.Add(new Vector3(cx - rw, y, z)); verts.Add(new Vector3(cx + rw, y, z));
            }
            for (int i = 0; i + 3 < verts.Count; i += 2)
            {
                tris.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
                tris.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });     // visible from below too
            }
            var mesh = new Mesh { name = "RiverRibbon" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Gen + "/RiverRibbon.asset");
            var river = new GameObject("River", typeof(MeshFilter), typeof(MeshRenderer));
            river.transform.SetParent(root, false);
            river.GetComponent<MeshFilter>().sharedMesh = mesh;
            river.GetComponent<MeshRenderer>().sharedMaterial = water;

            for (int i = 0; i < map.places.Count; i++)
            {
                MapPlaceData l = map.places[i];
                if (l.kind != "water" || (l.id != "lake" && l.id != "hidden_lake")) continue;
                GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = l.id; disc.transform.SetParent(root, false);
                disc.transform.position = new Vector3(l.x, l.wy + map.offsetY, l.z);
                disc.transform.localScale = new Vector3(l.w * 1.1f, 0.05f, l.d * 1.1f);
                disc.GetComponent<MeshRenderer>().sharedMaterial = water;
                UnityEngine.Object.DestroyImmediate(disc.GetComponent<Collider>());
            }
        }

        // ---- places --------------------------------------------------------------------------------------------------------

        private static bool Inside(float x, float z) { return x >= minX && x <= MaxX && z >= minZ && z <= MaxZ; }

        private static float StoryHeight(string id)
        {
            switch (id)
            {
                case "cinema": return 10f;
                case "town_hall": case "school": case "library": return 8f;
                case "clinic": return 7f;
                case "store": case "bar": case "cafe": case "fast_food": return 6f;
                case "player_house": case "farm_hut": case "forest_cabin": return 4.5f;
                default: return 5f;
            }
        }

        private static void Colors(string id, out Color wall, out Color roof)
        {
            wall = new Color(0.86f, 0.78f, 0.64f); roof = new Color(0.58f, 0.27f, 0.22f);
            switch (id)
            {
                case "bar": wall = new Color(0.45f, 0.30f, 0.20f); roof = new Color(0.25f, 0.17f, 0.12f); break;
                case "clinic": wall = new Color(0.94f, 0.94f, 0.94f); roof = new Color(0.25f, 0.55f, 0.6f); break;
                case "store": roof = new Color(0.25f, 0.5f, 0.3f); break;
                case "school": wall = new Color(0.9f, 0.82f, 0.45f); break;
                case "town_hall": wall = new Color(0.72f, 0.72f, 0.74f); roof = new Color(0.3f, 0.35f, 0.5f); break;
                case "library": wall = new Color(0.62f, 0.45f, 0.32f); break;
                case "player_house": wall = new Color(0.95f, 0.85f, 0.7f); roof = new Color(0.2f, 0.4f, 0.7f); break;
            }
        }

        private static string[] PrefabWords(string id)
        {
            switch (id)
            {
                case "player_house": case "farm_hut": case "forest_cabin": case "home_1story": case "home_2story":
                case "lot_01": case "lot_02": case "lot_03": case "lot_04":
                    return new[] { "cabin", "hut", "cottage", "house", "home" };
                default: return new[] { "house", "shop", "tavern", "inn", "building", "cottage" };
            }
        }

        private static void BuildPlaces()
        {
            var root = new GameObject("Places").transform;
            for (int i = 0; i < map.places.Count; i++)
            {
                MapPlaceData p = map.places[i];
                if (!Inside(p.x, p.z) || p.id == "glowing_spring") continue;
                if (p.kind == "building" || p.kind == "poi") { }
                float ground = shape.HeightAt(p.x, p.z);
                var g = new GameObject(p.id).transform;
                g.SetParent(root, false);
                g.position = new Vector3(p.x, ground, p.z);
                float top = 0f;

                switch (p.kind)
                {
                    case "building": top = MakeBuilding(g, p); break;
                    case "bridge": MakeBridge(g, p); break;
                    case "poi":
                        if (p.id != "hills") top = Marker(g, p, PrimitiveType.Cylinder, new Color(0.7f, 0.55f, 0.35f), Mathf.Min(8f, Mathf.Max(p.w, p.d)), 4f);
                        break;
                    case "plaza": top = Marker(g, p, PrimitiveType.Cylinder, new Color(0.55f, 0.75f, 0.85f), 7f, 1.2f); break;
                    case "water": if (p.id == "waterfall") top = Marker(g, p, PrimitiveType.Cube, new Color(0.85f, 0.93f, 1f), 6f, 18f); break;
                }
                if (p.kind != "bridge") Label(g, p.id, Mathf.Max(top, 3f) + 5f, p.kind == "zone" ? 3f : 1f);
            }
        }

        private static float MakeBuilding(Transform parent, MapPlaceData p)
        {
            GameObject prefab = usePacks ? PickPrefab(PrefabWords(p.id), p.id) : null;
            if (prefab != null)
            {
                report.Add("- " + p.id + ": prefab **" + prefab.name + "**");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(0f, EntranceYaw(p.entrance), 0f);
                Bounds b = RendererBounds(inst);
                if (b.size.x > 0.01f && b.size.z > 0.01f)
                {
                    float s = Mathf.Min(p.w / b.size.x, p.d / b.size.z);        // fit inside the footprint
                    inst.transform.localScale = Vector3.one * s;
                    b = RendererBounds(inst);
                    inst.transform.position += new Vector3(0f, parent.position.y - b.min.y, 0f);
                }
                return Mathf.Max(3f, RendererBounds(inst).size.y);
            }

            report.Add("- " + p.id + ": PLACEHOLDER block (" + p.w + " x " + p.d + " m, entrance " + p.entrance + ")");
            float h = StoryHeight(p.id);
            Color wallC, roofC; Colors(p.id, out wallC, out roofC);
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Walls"; body.transform.SetParent(parent, false);
            body.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            body.transform.localScale = new Vector3(p.w, h, p.d);
            Paint(body, "Wall_" + p.id, wallC);

            // gable roof: a cube turned 45 degrees under a squashed parent = a triangle ridge along the depth
            var roofRoot = new GameObject("Roof").transform;
            roofRoot.SetParent(parent, false);
            float peak = Mathf.Min(p.w * 0.22f, 5f);
            roofRoot.localPosition = new Vector3(0f, h, 0f);
            roofRoot.localScale = new Vector3(1f, 2f * peak / (p.w * 1.05f), 1f);
            GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.transform.SetParent(roofRoot, false);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            float side = p.w * 1.05f / Mathf.Sqrt(2f);
            roof.transform.localScale = new Vector3(side, side, p.d * 1.08f);
            Paint(roof, "Roof_" + p.id, roofC);

            Vector3 dir = EntranceDir(p.entrance);                                 // dark door on the entrance side
            if (dir != Vector3.zero)
            {
                GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
                door.name = "Door"; door.transform.SetParent(parent, false);
                float off = (Mathf.Abs(dir.x) > 0 ? p.w : p.d) * 0.5f;
                door.transform.localPosition = dir * off + new Vector3(0f, 1.2f, 0f);
                door.transform.localScale = Mathf.Abs(dir.x) > 0 ? new Vector3(0.4f, 2.4f, 2f) : new Vector3(2f, 2.4f, 0.4f);
                Paint(door, "Door", new Color(0.2f, 0.12f, 0.08f));
            }
            return h + peak;
        }

        private static float Marker(Transform parent, MapPlaceData p, PrimitiveType type, Color c, float width, float height)
        {
            GameObject m = GameObject.CreatePrimitive(type);
            m.name = "Marker"; m.transform.SetParent(parent, false);
            m.transform.localPosition = new Vector3(0f, height * (type == PrimitiveType.Cylinder ? 0.5f : 0.5f), 0f);
            m.transform.localScale = new Vector3(width, height * (type == PrimitiveType.Cylinder ? 0.5f : 1f), width);
            Paint(m, "Marker_" + p.id, c);
            return height;
        }

        private static void MakeBridge(Transform parent, MapPlaceData p)
        {
            float left = shape.HeightAt(p.x - p.w * 0.5f, p.z), right = shape.HeightAt(p.x + p.w * 0.5f, p.z);
            float y = Mathf.Max(left, right) + 0.3f;
            parent.position = new Vector3(p.x, y, p.z);
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "Deck"; deck.transform.SetParent(parent, false);
            deck.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            deck.transform.localScale = new Vector3(p.w, 0.5f, p.d);
            Paint(deck, "Bridge", new Color(0.55f, 0.4f, 0.25f));
        }

        private static void Label(Transform parent, string text, float y, float scale)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text.Replace('_', ' ');
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.fontSize = 48; tm.characterSize = LabelSize * scale; tm.color = Color.white;
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f != null) { tm.font = f; go.GetComponent<MeshRenderer>().sharedMaterial = f.material; }
            go.AddComponent<FaceCamera>();
        }

        private static float EntranceYaw(string e)
        {
            switch (e) { case "East": return 90f; case "South": return 180f; case "West": return 270f; default: return 0f; }
        }

        private static Vector3 EntranceDir(string e)
        {
            switch (e) { case "East": return Vector3.right; case "West": return Vector3.left; case "North": return Vector3.forward; case "South": return Vector3.back; default: return Vector3.zero; }
        }

        // ---- farm, trees ---------------------------------------------------------------------------------------------------

        private static void BuildFarm()
        {
            MapPlaceData farm = map.Find("farm"), house = map.Find("player_house");
            if (farm == null || house == null) return;
            var root = new GameObject("FarmPlots").transform;
            Material soil = Mat("Soil", new Color(0.35f, 0.22f, 0.12f), 0.05f);
            for (int row = 0; row < 2; row++)
                for (int col = 0; col < 6; col++)
                {
                    float x = house.x - 60f + col * 24f, z = house.z + (row == 0 ? -60f : 60f);
                    GameObject plot = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    plot.name = "Plot_" + row + "_" + col; plot.transform.SetParent(root, false);
                    plot.transform.position = new Vector3(x, shape.HeightAt(x, z) + 0.05f, z);
                    plot.transform.localScale = new Vector3(18f, 0.15f, 14f);
                    plot.GetComponent<MeshRenderer>().sharedMaterial = soil;
                    UnityEngine.Object.DestroyImmediate(plot.GetComponent<Collider>());
                }
        }

        // ---- props from Resources/Map/map_props.json -------------------------------------------------------------------

        private static int StableHash(string t) { int h = 17; for (int i = 0; i < t.Length; i++) h = h * 31 + t[i]; return h; }

        private static void BuildProps()
        {
            var ta = Resources.Load<TextAsset>("Map/map_props");
            if (ta == null) { report.Add("\n## Props\n- Resources/Map/map_props.json not found: no props placed"); return; }
            MapPropsFile file = JsonUtility.FromJson<MapPropsFile>(ta.text);
            var root = new GameObject("Props").transform;
            report.Add("\n## Props (Resources/Map/map_props.json)");
            for (int k = 0; k < file.props.Count; k++)
            {
                PropEntry e = file.props[k];
                if (!Inside(e.x, e.z)) continue;
                var words = new List<string>();
                foreach (string w in (e.words ?? "").Split(',')) { string t = w.Trim().ToLowerInvariant(); if (t.Length > 0) words.Add(t); }
                List<GameObject> prefabs = FindAll(words.ToArray(), 8);
                var rnd = new System.Random(StableHash(e.id));
                bool single = e.kind == "single";
                int want = single ? 1 : Mathf.Max(0, e.count), placed = 0;
                Color col; if (!ColorUtility.TryParseHtmlString(e.color, out col)) col = Color.magenta;
                for (int attempt = 0; attempt < want * 40 && placed < want; attempt++)
                {
                    float px = e.x, pz = e.z;
                    if (!single)
                    {
                        px += ((float)rnd.NextDouble() - 0.5f) * e.w; pz += ((float)rnd.NextDouble() - 0.5f) * e.d;
                        if (!PropAllowed(px, pz, e.on)) continue;
                    }
                    float py = shape.HeightAt(px, pz);
                    float scale = e.minScale + (float)rnd.NextDouble() * (e.maxScale - e.minScale);
                    float yaw = single ? e.yaw : (float)rnd.NextDouble() * 360f;
                    GameObject go;
                    if (prefabs.Count > 0)
                    {
                        go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[rnd.Next(prefabs.Count)], root);
                        go.transform.localScale = Vector3.one * scale;
                    }
                    else go = PlaceholderProp(e, col, scale, single, root);
                    go.name = e.id;
                    go.transform.position = new Vector3(px, py, pz);
                    go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    placed++;
                }
                report.Add("- " + e.id + ": " + placed + " placed, " + (prefabs.Count > 0 ? prefabs.Count + " model(s), e.g. " + prefabs[0].name : "**NEED model** (" + e.words + "), placeholder " + e.shape));
            }
        }

        private static GameObject PlaceholderProp(PropEntry e, Color col, float scale, bool single, Transform root)
        {
            PrimitiveType type = e.shape == "sphere" ? PrimitiveType.Sphere : e.shape == "cylinder" ? PrimitiveType.Cylinder : PrimitiveType.Cube;
            var holder = new GameObject(e.id).transform;
            holder.SetParent(root, false);
            GameObject body = GameObject.CreatePrimitive(type);
            body.transform.SetParent(holder, false);
            float s = e.size * scale;
            Vector3 size;
            if (single && e.w > 0f && e.d > 0f) size = new Vector3(e.w, s, e.d);
            else if (type == PrimitiveType.Cube) size = new Vector3(s * 1.5f, s * 0.6f, s * 0.8f);
            else if (type == PrimitiveType.Cylinder) size = new Vector3(s * 0.15f, s * 0.5f, s * 0.15f);
            else size = new Vector3(s, s * 0.8f, s);
            body.transform.localScale = type == PrimitiveType.Cylinder ? size : size;
            float lift = type == PrimitiveType.Cylinder ? size.y : size.y * 0.5f;
            body.transform.localPosition = new Vector3(0f, lift, 0f);
            Paint(body, "Prop_" + e.id, col);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            return holder.gameObject;
        }

        private static bool PropAllowed(float x, float z, string on)
        {
            Surface sf = shape.SurfaceAt(x, z, 0f);
            if (on == "sand" && sf != Surface.Sand && sf != Surface.WetSand) return false;
            if (on == "grass" && sf != Surface.Grass) return false;
            if (on == "forest" && sf != Surface.ForestFloor) return false;
            if (sf == Surface.Snow) return false;
            if (shape.HeightAt(x, z) < map.seaY + map.offsetY + 0.2f) return false;          // not under water
            string s;
            if (shape.DistanceToPath(x, z, out s) < 3f) return false;
            if (on != "sand" && shape.DistanceToRiver(x, z) < map.riverWidth * 0.5f + 5f) return false;
            for (int i = 0; i < map.places.Count; i++)
            {
                MapPlaceData p = map.places[i];
                if ((p.kind != "building" && p.kind != "plaza" && p.kind != "farm" && p.kind != "water") || p.id == "harbor") continue;
                float m = p.kind == "water" ? p.w * 0.55f : p.w * 0.5f + 3f, mz = p.kind == "water" ? p.d * 0.55f : p.d * 0.5f + 3f;
                if (on == "sand" && p.kind == "water") continue;
                if (Mathf.Abs(x - p.x) < m && Mathf.Abs(z - p.z) < mz) return false;
            }
            return true;
        }

        private static List<GameObject> FindAll(string[] words, int max)
        {
            var list = new List<GameObject>();
            if (!usePacks) return list;
            if (artPrefabs == null) PickPrefab(new string[0], "");
            for (int i = 0; i < artPrefabs.Count && list.Count < max; i++)
            {
                string n = artPrefabs[i].name.ToLowerInvariant();
                for (int w = 0; w < words.Length; w++) if (n.Contains(words[w])) { list.Add(artPrefabs[i]); break; }
            }
            return list;
        }

        private static void BuildPrototypes()
        {
            var protos = new List<GameObject>();
            var conifers = FindAll(new[] { "pine", "fir", "spruce", "conifer" }, 3);
            var broad = FindAll(new[] { "tree", "oak", "birch", "maple" }, 5);
            broad.RemoveAll(g => conifers.Contains(g) || g.name.ToLowerInvariant().Contains("stump") || g.name.ToLowerInvariant().Contains("trunk"));
            var flowers = FindAll(new[] { "flower", "tulip", "daisy", "rose" }, 4);
            report.Add("\n## Plants\n- Broadleaf trees from packs: " + broad.Count + " (" + string.Join(", ", broad.ConvertAll(g => g.name).ToArray()) + ")");
            report.Add("- Conifers from packs: " + conifers.Count + "\n- Flower prefabs from packs: " + flowers.Count);
            if (broad.Count == 0) { broad.Add(MakePlaceholder("PH_Tree", PrimitiveType.Sphere, new Color(0.22f, 0.45f, 0.2f), 4.5f, 5f, 5f)); report.Add("- NEED: broadleaf tree models (using a green ball)"); }
            if (conifers.Count == 0) { conifers.Add(MakePlaceholder("PH_Conifer", PrimitiveType.Cylinder, new Color(0.12f, 0.33f, 0.2f), 3f, 7f, 5f)); report.Add("- NEED: pine/fir models (using a green cylinder)"); }
            if (flowers.Count == 0)
            {
                flowers.Add(MakePlaceholder("PH_FlowerPink", PrimitiveType.Sphere, new Color(0.95f, 0.45f, 0.65f), 0.6f, 0.6f, 0.5f));
                flowers.Add(MakePlaceholder("PH_FlowerYellow", PrimitiveType.Sphere, new Color(0.98f, 0.85f, 0.25f), 0.6f, 0.6f, 0.5f));
                flowers.Add(MakePlaceholder("PH_FlowerWhite", PrimitiveType.Sphere, new Color(0.96f, 0.96f, 0.96f), 0.6f, 0.6f, 0.5f));
                report.Add("- NEED: flower models (using coloured dots)");
            }
            broadN = broad.Count; coniferN = conifers.Count; flowerN = flowers.Count;
            protos.AddRange(broad); protos.AddRange(conifers); protos.AddRange(flowers);
            treeProtos = protos.ToArray();
        }

        private static GameObject MakePlaceholder(string name, PrimitiveType type, Color c, float width, float height, float lift)
        {
            var root = new GameObject(name);
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(root.transform, false);
            trunk.transform.localPosition = new Vector3(0f, lift * 0.3f, 0f); trunk.transform.localScale = new Vector3(0.4f, lift * 0.3f, 0.4f);
            Paint(trunk, "Trunk", new Color(0.4f, 0.27f, 0.15f));
            GameObject crown = GameObject.CreatePrimitive(type);
            crown.transform.SetParent(root.transform, false);
            crown.transform.localPosition = new Vector3(0f, lift + height * 0.4f, 0f); crown.transform.localScale = new Vector3(width, height, width);
            Paint(crown, "PH_" + name, c);
            UnityEngine.Object.DestroyImmediate(trunk.GetComponent<Collider>());
            UnityEngine.Object.DestroyImmediate(crown.GetComponent<Collider>());
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, Gen + "/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void PlantAll()
        {
            BuildPrototypes();
            var protos = new TreePrototype[treeProtos.Length];
            for (int i = 0; i < protos.Length; i++) protos[i] = new TreePrototype { prefab = treeProtos[i] };
            int coniferStart = broadN, flowerStart = broadN + coniferN;
            var rnd = new System.Random(12345);
            int trees = 0, flowers = 0;
            var all = FindObjectsOfTerrain();
            for (int k = 0; k < all.Length; k++)
            {
                Terrain terrain = all[k];
                TerrainData td = terrain.terrainData;
                float ox = terrain.transform.position.x, oz = terrain.transform.position.z;
                td.treePrototypes = protos;
                var list = new List<TreeInstance>();
                for (float z = oz + 4f; z < oz + TileSize; z += 8f)
                    for (float x = ox + 4f; x < ox + TileSize; x += 8f)
                    {
                        float px = x + (float)rnd.NextDouble() * 8f - 4f, pz = z + (float)rnd.NextDouble() * 8f - 4f;
                        int proto = -1;
                        bool alt = ((int)(x / 8f) + (int)(z / 8f)) % 2 == 0;           // trees on a 16 m grid: every other 8 m cell
                        if (alt && trees < MaxTrees) proto = TreeFor(px, pz, rnd, coniferStart);
                        if (proto >= 0) trees++;
                        else if (flowers < MaxFlowers && FlowerChance(px, pz) > rnd.NextDouble())
                        {
                            proto = flowerStart + rnd.Next(flowerN); flowers++;
                        }
                        if (proto < 0) continue;
                        list.Add(NewInstance(proto, px, pz, ox, oz, rnd, proto >= flowerStart));
                    }
                MapPlaceData bed = map.Find("flowers");           // the flower garden: dense, 1.6 m grid
                if (bed != null && Mathf.Abs(ox + TileSize * 0.5f - bed.x) < TileSize * 0.5f + bed.w * 0.5f + 8f && Mathf.Abs(oz + TileSize * 0.5f - bed.z) < TileSize * 0.5f + bed.d * 0.5f + 8f)
                    for (float z = bed.z - bed.d * 0.5f - 4f; z <= bed.z + bed.d * 0.5f + 4f; z += 1.6f)
                        for (float x = bed.x - bed.w * 0.5f - 4f; x <= bed.x + bed.w * 0.5f + 4f; x += 1.6f)
                        {
                            float px = x + (float)rnd.NextDouble() * 1.4f - 0.7f, pz = z + (float)rnd.NextDouble() * 1.4f - 0.7f;
                            if (px < ox || px >= ox + TileSize || pz < oz || pz >= oz + TileSize) continue;
                            float dd = Mathf.Max(Mathf.Abs(px - bed.x) - bed.w * 0.5f, Mathf.Abs(pz - bed.z) - bed.d * 0.5f);
                            double ch = dd < 0f ? 0.85 : dd < 4f ? 0.3 : 0.0;
                            if (rnd.NextDouble() > ch) continue;
                            list.Add(NewInstance(flowerStart + rnd.Next(flowerN), px, pz, ox, oz, rnd, true)); flowers++;
                        }
                td.SetTreeInstances(list.ToArray(), true);
                EditorUtility.SetDirty(td);
            }
            report.Add("- Planted: " + trees + " trees, " + flowers + " flowers (caps " + MaxTrees + " / " + MaxFlowers + ")");
        }

        private static TreeInstance NewInstance(int proto, float px, float pz, float ox, float oz, System.Random rnd, bool flower)
        {
            float h = shape.HeightAt(px, pz);
            return new TreeInstance
            {
                prototypeIndex = proto,
                widthScale = 0.8f + (float)rnd.NextDouble() * (flower ? 0.6f : 0.5f),
                heightScale = 0.8f + (float)rnd.NextDouble() * 0.6f,
                rotation = (float)rnd.NextDouble() * 6.28f, color = Color.white, lightmapColor = Color.white,
                position = new Vector3((px - ox) / TileSize, h / MaxHeight, (pz - oz) / TileSize)
            };
        }

        private static Terrain[] FindObjectsOfTerrain() { return UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None); }

        // which tree (prototype index) grows here, or -1
        private static int TreeFor(float x, float z, System.Random rnd, int coniferStart)
        {
            if (!TreeAllowed(x, z)) return -1;
            float h = shape.HeightAt(x, z);
            float chance;
            MapPlaceData forest = map.Find("forest"), flats = map.Find("east_flats");
            if (forest != null && Mathf.Abs(x - forest.x) < forest.w * 0.5f && Mathf.Abs(z - forest.z) < forest.d * 0.5f) chance = 0.85f;      // dense forest
            else if (flats != null && Mathf.Abs(x - flats.x) < flats.w * 0.5f && Mathf.Abs(z - flats.z) < flats.d * 0.5f) chance = 0.08f;       // town lots: few
            else
            {
                float cluster = TerrainShape.Noise(x * 0.008f + 3f, z * 0.008f);
                chance = Mathf.Clamp01((cluster - 0.45f) * 1.8f) * 0.8f;
            }
            if (rnd.NextDouble() > chance) return -1;
            bool conifer = h > 40f || TerrainShape.Noise(x * 0.01f + 40f, z * 0.01f) > 0.7f;
            return conifer ? coniferStart + rnd.Next(coniferN) : rnd.Next(broadN);
        }

        private static float FlowerChance(float x, float z)
        {
            if (!TreeAllowed(x, z)) return 0f;
            MapPlaceData fl = map.Find("flowers");
            if (fl != null)
            {
                float d = Mathf.Max(Mathf.Abs(x - fl.x) - fl.w * 0.5f, Mathf.Abs(z - fl.z) - fl.d * 0.5f);
                if (d < 6f) return 0.9f;                                    // the flower garden
            }
            string s;
            float dp = shape.DistanceToPath(x, z, out s);
            float meadow = Mathf.Clamp01((TerrainShape.Noise(x * 0.02f + 70f, z * 0.02f) - 0.62f) * 4f);
            float roadside = dp > 3f && dp < 9f ? 0.06f : 0f;
            return Mathf.Max(meadow * 0.35f, roadside);
        }

        private static bool TreeAllowed(float x, float z)
        {
            string s;
            if (shape.DistanceToPath(x, z, out s) < 5f) return false;
            if (shape.DistanceToRiver(x, z) < map.riverWidth * 0.5f + 8f) return false;
            Surface sf = shape.SurfaceAt(x, z, 0f);
            if (sf != Surface.Grass && sf != Surface.ForestFloor) return false;
            if (shape.HeightAt(x, z) > 72f) return false;
            for (int i = 0; i < map.places.Count; i++)
            {
                MapPlaceData p = map.places[i];
                if (p.kind == "zone") continue;
                if (p.kind == "farm") { if (Mathf.Abs(x - p.x) < p.w * 0.5f && Mathf.Abs(z - p.z) < p.d * 0.5f) return false; continue; }
                if (p.kind == "water") { if (Mathf.Abs(x - p.x) < p.w * 0.75f && Mathf.Abs(z - p.z) < p.d * 0.75f) return false; continue; }
                if (Mathf.Abs(x - p.x) < p.w * 0.5f + 8f && Mathf.Abs(z - p.z) < p.d * 0.5f + 8f) return false;
            }
            return true;
        }

        // ---- player, game, camera ------------------------------------------------------------------------------------------

        private static Transform BuildPlayerAndGame()
        {
            MapPlaceData house = map.Find("player_house");
            Vector3 dir = EntranceDir(house.entrance);
            if (dir == Vector3.zero) dir = Vector3.back;
            float x = house.x + dir.x * (house.w * 0.5f + 6f), z = house.z + dir.z * (house.d * 0.5f + 6f);

            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = new Vector3(x, shape.HeightAt(x, z) + 1f, z);
            Paint(player, "Player", new Color(0.2f, 0.45f, 0.95f));
            UnityEngine.Object.DestroyImmediate(player.GetComponent<Collider>());
            Label(player.transform, "You", 2.6f, 0.6f);

            // order matters: GameBootstrap creates the game state in Awake, the others read it
            var game = new GameObject("Game");
            game.AddComponent<GameBootstrap>();
            game.AddComponent<AiController>();
            game.AddComponent<PromptController>();
            game.AddComponent<PromptDebugUI>();
            game.AddComponent<ResultToast>();
            return player.transform;
        }

        private static void BuildCameraAndLight(Transform player)
        {
            Camera cam = Camera.main;
            if (cam == null) { var c = new GameObject("Main Camera", typeof(Camera)); c.tag = "MainCamera"; cam = c.GetComponent<Camera>(); }
            cam.farClipPlane = 9000f; cam.clearFlags = CameraClearFlags.Skybox;
            var fc = cam.gameObject.AddComponent<FollowCamera>();
            fc.target = player;
            fc.maxDistance = 3000f;
            cam.transform.position = player.position + new Vector3(0f, 60f, -50f);
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.9f); RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 900f; RenderSettings.fogEndDistance = 5000f;
        }

        // keeps FollowCamera working: it reads the old input manager. Needs a Unity restart to take effect.
        private static void SetInputHandlingBoth()
        {
            try
            {
                var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
                SerializedProperty p = so.FindProperty("activeInputHandler");
                if (p != null && p.intValue != 2) { p.intValue = 2; so.ApplyModifiedProperties(); Debug.LogWarning("Active Input Handling set to Both. Restart Unity once for camera controls."); }
            }
            catch (Exception e) { Debug.LogWarning("Could not set Active Input Handling (set it to Both by hand): " + e.Message); }
        }

        // ---- helpers -------------------------------------------------------------------------------------------------------

        private static Material Mat(string name, Color c, float smoothness)
        {
            Material m;
            if (mats.TryGetValue(name, out m) && m != null) return m;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh) { name = name };
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            AssetDatabase.CreateAsset(m, Gen + "/Materials/" + name + ".mat");
            mats[name] = m;
            return m;
        }

        private static void Paint(GameObject go, string matName, Color c)
        {
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(matName, c, 0.1f);
        }

        private static Bounds RendererBounds(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static GameObject PickPrefab(string[] words, string seed)
        {
            if (artPrefabs == null)
            {
                artPrefabs = new List<GameObject>();
                if (Directory.Exists("Assets/Art"))
                    foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Art" }))
                    {
                        var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                        if (go != null) artPrefabs.Add(go);
                    }
                artPrefabs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            }
            for (int w = 0; w < words.Length; w++)
            {
                var hits = new List<GameObject>();
                for (int i = 0; i < artPrefabs.Count; i++) if (artPrefabs[i].name.ToLowerInvariant().Contains(words[w])) hits.Add(artPrefabs[i]);
                if (hits.Count > 0)
                {
                    int h = 0; for (int i = 0; i < seed.Length; i++) h = h * 31 + seed[i];
                    return hits[Mathf.Abs(h) % hits.Count];
                }
            }
            return null;
        }
    }
}
