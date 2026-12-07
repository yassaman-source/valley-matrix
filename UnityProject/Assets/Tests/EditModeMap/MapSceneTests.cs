// Builds the blockout scene from Assets/Map/map_v3_4.json inside Unity and saves it to Assets/Scenes/Blockout.unity.
// Lives in Assets/Tests/EditModeMap (NOT EditMode/) so the Unity-free `core-tests` dotnet project does not try to compile it.
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Valley.MapTools;

namespace Valley.Tests.Map
{
    public class MapSceneTests
    {
        const string JsonPath = "Assets/Map/map_v3_4.json";
        const string ScenePath = "Assets/Scenes/Blockout.unity";

        // ids the persona cards use (kept in sync with tools/check_map.py, which reads the cards directly)
        static readonly string[] CardIds = {
            "plaza", "store", "ranch", "library", "clinic", "smithy", "harbor", "town_hall", "art_house", "forest_cabin",
            "workshop", "beach", "lake", "forest", "waterfall", "school", "iris_nook", "cafe", "trader_camp" };

        [Test]
        public void Blockout_scene_is_built_from_json_and_saved()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            Assert.IsNotNull(json, "map json was not imported at " + JsonPath);
            var data = JsonUtility.FromJson<MapData>(json.text);
            Assert.Greater(data.places.Count, 40, "JsonUtility parsed too few places");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("MapRoot");
            var placer = root.AddComponent<MapPlacer>();
            placer.mapJson = json;
            placer.PlaceAll();

            Assert.AreEqual(data.places.Count, placer.LastPlacedCount);
            Assert.AreEqual(data.places.Count, root.GetComponentsInChildren<MapPlaceMeta>().Length);
            foreach (var id in CardIds)
                Assert.IsNotNull(root.transform.Find("Places/" + id), "missing place in scene: " + id);

            var plaza = root.transform.Find("Places/plaza");
            Assert.AreEqual(Vector3.zero.x, plaza.position.x, 0.001f);
            Assert.AreEqual(5f, data.terrain.global_y_offset, 0.001f, "terrain.global_y_offset must be parsed");
            var store = root.transform.Find("Places/store");
            var storeData = data.places.Find(x => x.id == "store");
            Assert.AreEqual(storeData.y + data.terrain.global_y_offset, store.position.y, 0.001f, "marker y must include the terrain offset");
            var farm = root.transform.Find("Places/farm").GetComponent<MapPlaceMeta>();
            Assert.AreEqual("farm_standalone", farm.addressablesGroup);

            Directory.CreateDirectory("Assets/Scenes");
            Assert.IsTrue(EditorSceneManager.SaveScene(scene, ScenePath), "SaveScene failed");
            Assert.IsTrue(File.Exists(ScenePath));
        }
    }
}
