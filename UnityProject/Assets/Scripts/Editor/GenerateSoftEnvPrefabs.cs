using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Valley.EditorTools
{
    /// <summary>
    /// Valley > Generate Soft Environment Prefabs
    /// Builds original low-poly primitive compositions under Assets/Art/Environment
    /// with names that ValleyMapBuilder keyword-match (palm, dock, oak, flower, ...).
    /// These are soft placeholders until real GLB packs are imported from Drive.
    /// UNVERIFIED in Unity (written without an Editor run).
    /// </summary>
    public static class GenerateSoftEnvPrefabs
    {
        private const string Root = "Assets/Art/Environment";

        [MenuItem("Valley/Generate Soft Environment Prefabs")]
        public static void Generate()
        {
            EnsureFolders();
            int n = 0;
            // Beach / harbor
            n += Save(BuildPalm("soft_palm_a"), "Beach/soft_palm_a.prefab");
            n += Save(BuildPalm("soft_palm_b", taller: true), "Beach/soft_palm_b.prefab");
            n += Save(BuildLog("soft_driftwood_a"), "Beach/soft_driftwood_a.prefab");
            n += Save(BuildLog("soft_driftwood_b", longLog: true), "Beach/soft_driftwood_b.prefab");
            n += Save(BuildLog("soft_driftwood_c"), "Beach/soft_driftwood_c.prefab");
            n += Save(BuildShell("soft_shell_a"), "Beach/soft_shell_a.prefab");
            n += Save(BuildStarfish("soft_starfish_a"), "Beach/soft_starfish_a.prefab");
            n += Save(BuildShell("soft_shell_b"), "Beach/soft_shell_b.prefab");
            n += Save(BuildRock("soft_seastone_a", 1.2f), "Beach/soft_seastone_a.prefab");
            n += Save(BuildRock("soft_seastone_b", 2.0f), "Beach/soft_seastone_b.prefab");
            n += Save(BuildRock("soft_seastone_c", 0.8f), "Beach/soft_seastone_c.prefab");
            n += Save(BuildUmbrella("soft_umbrella_a"), "Beach/soft_umbrella_a.prefab");
            n += Save(BuildDeckchair("soft_deckchair_a"), "Beach/soft_deckchair_a.prefab");
            n += Save(BuildRowboat("soft_rowboat_a"), "Beach/soft_rowboat_a.prefab");
            n += Save(BuildRowboat("soft_rowboat_b"), "Beach/soft_rowboat_b.prefab");
            n += Save(BuildDock("soft_dock_plank"), "Beach/soft_dock_plank.prefab");
            n += Save(BuildDockPole("soft_dock_pole"), "Beach/soft_dock_pole.prefab");
            n += Save(BuildCrate("soft_crate_a"), "Beach/soft_crate_a.prefab");
            n += Save(BuildBarrel("soft_barrel_a"), "Beach/soft_barrel_a.prefab");
            n += Save(BuildNet("soft_net_a"), "Beach/soft_net_a.prefab");
            n += Save(BuildShed("soft_harbor_shed"), "Beach/soft_harbor_shed.prefab");

            // Plants
            n += Save(BuildBroadTree("soft_oak_a", new Color(0.25f, 0.5f, 0.22f)), "Plants/soft_oak_a.prefab");
            n += Save(BuildBroadTree("soft_oak_b", new Color(0.3f, 0.55f, 0.25f)), "Plants/soft_oak_b.prefab");
            n += Save(BuildBroadTree("soft_birch_a", new Color(0.45f, 0.65f, 0.35f), paleTrunk: true), "Plants/soft_birch_a.prefab");
            n += Save(BuildBroadTree("soft_tree_blossom", new Color(0.9f, 0.55f, 0.7f)), "Plants/soft_tree_blossom.prefab");
            n += Save(BuildWillow("soft_willow_a"), "Plants/soft_willow_a.prefab");
            n += Save(BuildConifer("soft_pine_a"), "Plants/soft_pine_a.prefab");
            n += Save(BuildConifer("soft_fir_a", fat: true), "Plants/soft_fir_a.prefab");
            n += Save(BuildConifer("soft_pine_b"), "Plants/soft_pine_b.prefab");
            n += Save(BuildDeadTree("soft_deadtree_a"), "Plants/soft_deadtree_a.prefab");
            n += Save(BuildBush("soft_bush_a"), "Plants/soft_bush_a.prefab");
            n += Save(BuildBush("soft_bush_b"), "Plants/soft_bush_b.prefab");
            n += Save(BuildBush("soft_bush_c"), "Plants/soft_bush_c.prefab");
            n += Save(BuildBush("soft_bush_d"), "Plants/soft_bush_d.prefab");
            n += Save(BuildFlower("soft_flower_daisy", new Color(0.95f, 0.95f, 0.9f)), "Plants/soft_flower_daisy.prefab");
            n += Save(BuildFlower("soft_flower_tulip", new Color(0.9f, 0.3f, 0.4f)), "Plants/soft_flower_tulip.prefab");
            n += Save(BuildFlower("soft_flower_rose", new Color(0.85f, 0.2f, 0.3f)), "Plants/soft_flower_rose.prefab");
            n += Save(BuildFlower("soft_flower_yellow", new Color(0.95f, 0.85f, 0.2f)), "Plants/soft_flower_yellow.prefab");
            n += Save(BuildFlower("soft_flower_lavender", new Color(0.6f, 0.45f, 0.85f)), "Plants/soft_flower_lavender.prefab");
            n += Save(BuildFlower("soft_flower_blue", new Color(0.4f, 0.55f, 0.95f)), "Plants/soft_flower_blue.prefab");
            n += Save(BuildFlower("soft_flower_orange", new Color(0.95f, 0.55f, 0.2f)), "Plants/soft_flower_orange.prefab");
            n += Save(BuildFlower("soft_flower_white", Color.white), "Plants/soft_flower_white.prefab");
            n += Save(BuildReed("soft_reed_a"), "Plants/soft_reed_a.prefab");
            n += Save(BuildReed("soft_reed_b"), "Plants/soft_reed_b.prefab");
            n += Save(BuildMushroom("soft_mushroom_a", new Color(0.8f, 0.25f, 0.2f)), "Plants/soft_mushroom_a.prefab");
            n += Save(BuildMushroom("soft_mushroom_b", new Color(0.9f, 0.85f, 0.6f)), "Plants/soft_mushroom_b.prefab");
            n += Save(BuildStump("soft_stump_a"), "Plants/soft_stump_a.prefab");
            n += Save(BuildLog("soft_log_a"), "Plants/soft_log_a.prefab");
            n += Save(BuildLog("soft_log_b", longLog: true), "Plants/soft_log_b.prefab");
            n += Save(BuildRock("soft_boulder_a", 2.5f), "Plants/soft_boulder_a.prefab");
            n += Save(BuildRock("soft_boulder_b", 1.5f), "Plants/soft_boulder_b.prefab");
            n += Save(BuildRock("soft_boulder_c", 3.2f), "Plants/soft_boulder_c.prefab");
            n += Save(BuildRock("soft_boulder_d", 1.0f), "Plants/soft_boulder_d.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Valley] Generated " + n + " soft environment prefabs under " + Root +
                      ". Next: Valley > Build Full Map. Then read Assets/Generated/MapBuildReport.md");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/Art", "Environment");
            if (!AssetDatabase.IsValidFolder(Root + "/Beach")) AssetDatabase.CreateFolder(Root, "Beach");
            if (!AssetDatabase.IsValidFolder(Root + "/Plants")) AssetDatabase.CreateFolder(Root, "Plants");
        }

        private static int Save(GameObject go, string relative)
        {
            string path = Root + "/" + relative;
            string dir = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dir))
            {
                // parent already ensured
            }
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return 1;
        }

        private static Material Mat(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.color = c;
            return m;
        }

        private static GameObject Prim(PrimitiveType t, Vector3 pos, Vector3 scale, Color c, Transform parent)
        {
            var go = GameObject.CreatePrimitive(t);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(c);
            return go;
        }

        private static GameObject BuildPalm(string name, bool taller = false)
        {
            var root = new GameObject(name);
            float h = taller ? 7f : 5.5f;
            Prim(PrimitiveType.Cylinder, new Vector3(0, h * 0.5f, 0), new Vector3(0.35f, h * 0.5f, 0.35f), new Color(0.45f, 0.32f, 0.18f), root.transform);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Prim(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 1.2f, h, Mathf.Sin(a) * 1.2f), new Vector3(2.2f, 0.35f, 0.9f), new Color(0.25f, 0.55f, 0.22f), root.transform);
            }
            return root;
        }

        private static GameObject BuildLog(string name, bool longLog = false)
        {
            var root = new GameObject(name);
            float len = longLog ? 2.4f : 1.4f;
            Prim(PrimitiveType.Cylinder, new Vector3(0, 0.2f, 0), new Vector3(0.35f, len * 0.5f, 0.35f), new Color(0.42f, 0.28f, 0.16f), root.transform)
                .transform.localRotation = Quaternion.Euler(0, 0, 90);
            return root;
        }

        private static GameObject BuildShell(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Sphere, new Vector3(0, 0.08f, 0), new Vector3(0.35f, 0.15f, 0.3f), new Color(0.95f, 0.9f, 0.85f), root.transform);
            return root;
        }

        private static GameObject BuildStarfish(string name)
        {
            var root = new GameObject(name);
            Color c = new Color(0.95f, 0.55f, 0.35f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Prim(PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.2f, 0.05f, Mathf.Sin(a) * 0.2f), new Vector3(0.12f, 0.06f, 0.35f), c, root.transform)
                    .transform.localRotation = Quaternion.Euler(0, i * 72f, 0);
            }
            return root;
        }

        private static GameObject BuildRock(string name, float size)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Sphere, new Vector3(0, size * 0.35f, 0), new Vector3(size, size * 0.7f, size * 0.9f), new Color(0.5f, 0.52f, 0.55f), root.transform);
            return root;
        }

        private static GameObject BuildUmbrella(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 1.1f, 0), new Vector3(0.08f, 1.1f, 0.08f), new Color(0.85f, 0.85f, 0.85f), root.transform);
            Prim(PrimitiveType.Sphere, new Vector3(0, 2.2f, 0), new Vector3(2.2f, 0.35f, 2.2f), new Color(0.85f, 0.25f, 0.22f), root.transform);
            return root;
        }

        private static GameObject BuildDeckchair(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cube, new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.12f, 1.2f), new Color(0.9f, 0.75f, 0.25f), root.transform);
            Prim(PrimitiveType.Cube, new Vector3(0, 0.55f, -0.45f), new Vector3(0.7f, 0.7f, 0.12f), new Color(0.9f, 0.75f, 0.25f), root.transform);
            return root;
        }

        private static GameObject BuildRowboat(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cube, new Vector3(0, 0.25f, 0), new Vector3(1.2f, 0.4f, 3.2f), new Color(0.4f, 0.28f, 0.18f), root.transform);
            return root;
        }

        private static GameObject BuildDock(string name)
        {
            var root = new GameObject(name);
            // 6 x 12 m plank deck, pivot at base centre
            Prim(PrimitiveType.Cube, new Vector3(0, 0.15f, 0), new Vector3(6f, 0.3f, 12f), new Color(0.48f, 0.35f, 0.22f), root.transform);
            return root;
        }

        private static GameObject BuildDockPole(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 1.2f, 0), new Vector3(0.25f, 1.2f, 0.25f), new Color(0.4f, 0.3f, 0.2f), root.transform);
            return root;
        }

        private static GameObject BuildCrate(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cube, new Vector3(0, 0.4f, 0), new Vector3(0.8f, 0.8f, 0.8f), new Color(0.55f, 0.4f, 0.25f), root.transform);
            return root;
        }

        private static GameObject BuildBarrel(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 0.5f, 0), new Vector3(0.7f, 0.5f, 0.7f), new Color(0.5f, 0.35f, 0.2f), root.transform);
            return root;
        }

        private static GameObject BuildNet(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cube, new Vector3(0, 0.15f, 0), new Vector3(1.2f, 0.15f, 0.8f), new Color(0.7f, 0.72f, 0.65f), root.transform);
            return root;
        }

        private static GameObject BuildShed(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cube, new Vector3(0, 1.5f, 0), new Vector3(4f, 3f, 5f), new Color(0.7f, 0.62f, 0.5f), root.transform);
            Prim(PrimitiveType.Cube, new Vector3(0, 3.3f, 0), new Vector3(4.4f, 0.4f, 5.4f), new Color(0.45f, 0.25f, 0.18f), root.transform);
            return root;
        }

        private static GameObject BuildBroadTree(string name, Color canopy, bool paleTrunk = false)
        {
            var root = new GameObject(name);
            Color trunk = paleTrunk ? new Color(0.85f, 0.85f, 0.8f) : new Color(0.4f, 0.28f, 0.16f);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 1.5f, 0), new Vector3(0.45f, 1.5f, 0.45f), trunk, root.transform);
            Prim(PrimitiveType.Sphere, new Vector3(0, 4.2f, 0), new Vector3(3.5f, 3.2f, 3.5f), canopy, root.transform);
            return root;
        }

        private static GameObject BuildWillow(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 1.6f, 0), new Vector3(0.4f, 1.6f, 0.4f), new Color(0.4f, 0.28f, 0.16f), root.transform);
            Prim(PrimitiveType.Sphere, new Vector3(0, 4.5f, 0), new Vector3(4.5f, 2.8f, 4.5f), new Color(0.35f, 0.55f, 0.28f), root.transform);
            return root;
        }

        private static GameObject BuildConifer(string name, bool fat = false)
        {
            var root = new GameObject(name);
            float w = fat ? 2.8f : 2.2f;
            Prim(PrimitiveType.Cylinder, new Vector3(0, 1.2f, 0), new Vector3(0.35f, 1.2f, 0.35f), new Color(0.35f, 0.25f, 0.15f), root.transform);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 4.5f, 0), new Vector3(w, 3f, w), new Color(0.15f, 0.38f, 0.22f), root.transform);
            return root;
        }

        private static GameObject BuildDeadTree(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 2.5f, 0), new Vector3(0.4f, 2.5f, 0.4f), new Color(0.35f, 0.28f, 0.22f), root.transform);
            Prim(PrimitiveType.Cylinder, new Vector3(0.8f, 4.5f, 0), new Vector3(0.2f, 1.2f, 0.2f), new Color(0.35f, 0.28f, 0.22f), root.transform)
                .transform.localRotation = Quaternion.Euler(0, 0, 55);
            return root;
        }

        private static GameObject BuildBush(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Sphere, new Vector3(0, 0.6f, 0), new Vector3(1.4f, 1.1f, 1.4f), new Color(0.25f, 0.5f, 0.22f), root.transform);
            return root;
        }

        private static GameObject BuildFlower(string name, Color petal)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 0.25f, 0), new Vector3(0.06f, 0.25f, 0.06f), new Color(0.2f, 0.45f, 0.2f), root.transform);
            Prim(PrimitiveType.Sphere, new Vector3(0, 0.55f, 0), new Vector3(0.35f, 0.25f, 0.35f), petal, root.transform);
            return root;
        }

        private static GameObject BuildReed(string name)
        {
            var root = new GameObject(name);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.15f;
                Prim(PrimitiveType.Cylinder, new Vector3(x, 0.9f, 0), new Vector3(0.06f, 0.9f, 0.06f), new Color(0.4f, 0.55f, 0.25f), root.transform);
            }
            return root;
        }

        private static GameObject BuildMushroom(string name, Color cap)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.15f, 0.12f), new Color(0.9f, 0.88f, 0.8f), root.transform);
            Prim(PrimitiveType.Sphere, new Vector3(0, 0.35f, 0), new Vector3(0.5f, 0.25f, 0.5f), cap, root.transform);
            return root;
        }

        private static GameObject BuildStump(string name)
        {
            var root = new GameObject(name);
            Prim(PrimitiveType.Cylinder, new Vector3(0, 0.35f, 0), new Vector3(0.7f, 0.35f, 0.7f), new Color(0.4f, 0.28f, 0.16f), root.transform);
            return root;
        }
    }
}
