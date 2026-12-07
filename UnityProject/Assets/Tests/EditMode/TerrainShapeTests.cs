using System;
using System.IO;
using System.Text.Json;
using NUnit.Framework;
using Valley.WorldMap;

namespace Valley.Tests
{
    public class TerrainShapeTests
    {
        internal static MapRuntimeFile Load()
        {
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 12 && dir != null; i++, dir = Path.GetDirectoryName(dir))
            {
                string f = Path.Combine(dir, "Assets", "Resources", "Map", "map_runtime.json");
                if (File.Exists(f))
                    return JsonSerializer.Deserialize<MapRuntimeFile>(File.ReadAllText(f), new JsonSerializerOptions { IncludeFields = true });
            }
            Assert.Fail("map_runtime.json not found; run python3 tools/export_map_runtime.py");
            return null;
        }

        [Test] public void RuntimeMapHasEverythingTheBuilderNeeds()
        {
            MapRuntimeFile m = Load();
            Assert.AreEqual(5f, m.offsetY);
            Assert.AreEqual(47, m.places.Count);
            Assert.AreEqual(42, m.paths.Count);
            Assert.AreEqual(15, m.river.Count);
            Assert.AreEqual("building", m.Find("bar").kind);
            Assert.AreEqual("farm", m.Find("farm").kind);
            Assert.AreEqual("bridge", m.Find("bridge_north").kind);
            foreach (MapPathData p in m.paths) { Assert.IsNotNull(m.Find(p.from), p.from); Assert.IsNotNull(m.Find(p.to), p.to); }
        }

        [Test] public void PlacesStandOnFlatPadsAtTheirMapHeight()
        {
            var t = new TerrainShape(Load());
            Assert.AreEqual(11f, t.HeightAt(0f, 0f), 0.05f);                  // plaza y 6 + offset 5
            Assert.AreEqual(11f, t.HeightAt(-180f, 40f), 0.05f);              // store
            Assert.AreEqual(17f, t.HeightAt(200f, 500f), 0.05f);              // farm y 12 + 5, deep inside its big pad
            Assert.AreEqual(14.5f, t.HeightAt(200f, 600f), 0.05f);            // player house pad y 9.5, on top of the farm
        }

        [Test] public void RiverIsCarvedAndMountainsRiseInTheNorth()
        {
            var t = new TerrainShape(Load());
            float z = 300f, rx = t.RiverX(z);
            Assert.Less(t.HeightAt(rx, z), t.HeightAt(rx + 45f, z) - 1.5f);
            Assert.Greater(t.HeightAt(0f, 1650f), t.HeightAt(0f, 0f) + 30f);
        }

        [Test] public void LakeHasABowlBelowItsWaterLine()
        {
            var t = new TerrainShape(Load());
            Assert.Less(t.HeightAt(-170f, 930f), 21f - 1f);                   // lake y 16 + 5, centre is below the water
            Assert.GreaterOrEqual(t.HeightAt(-200f + 1.1f * 65f, 930f), 21f); // the rim is above it
        }

        [Test] public void SeaAndHiddenLakeSitBelowTheirWaterLevel()
        {
            var t = new TerrainShape(Load());
            float sea = 0f + t.OffsetY;                                      // sea level y 0 + offset
            Assert.Greater(t.HeightAt(0f, -1500f), sea + 1f);                // land north of the harbor
            Assert.Less(t.HeightAt(0f, -1900f), sea);                        // sea floor
            Assert.Less(t.HeightAt(-1650f, 180f), -1f + t.OffsetY);          // hidden lake bowl is below its water (map y -1)
            Assert.AreEqual(Surface.Sand, t.SurfaceAt(700f, -1625f, 0f));      // dry beach (away from the roads that end at the beach centre)
            Assert.AreEqual(Surface.WetSand, t.SurfaceAt(700f, -1675f, 0f));   // wet sand at the waterline
            Assert.AreEqual(Surface.Snow, t.SurfaceAt(-360f, 1625f, 0f));      // the highest peak
            bool forestFloor = false;
            for (float x = -2800f; x < -1200f && !forestFloor; x += 53f)
                for (float z = -700f; z < 500f && !forestFloor; z += 47f)
                    if (t.SurfaceAt(x, z, 0f) == Surface.ForestFloor) forestFloor = true;
            Assert.IsTrue(forestFloor, "no forest floor found in the forest zone");
        }

        [Test] public void WholeMapHasNoCliffsOrHoles()
        {
            var t = new TerrainShape(Load());
            var rnd = new Random(3);
            for (int i = 0; i < 3000; i++)
            {
                float x = (float)(rnd.NextDouble() * 5900 - 2900), z = (float)(rnd.NextDouble() * 3680 - 1880);
                float h = t.HeightAt(x, z);
                Assert.IsTrue(h >= 0f && h < 128f, "height " + h + " at " + x + "," + z);
                Assert.Less(Math.Abs(t.HeightAt(x + 1f, z) - h), 8f, "cliff at " + x + "," + z);
                Assert.Less(Math.Abs(t.HeightAt(x, z + 1f) - h), 8f, "cliff at " + x + "," + z);
            }
        }

        [Test] public void SurfacesFollowPlazaRiverSlopeAndDefaultToGrass()
        {
            var t = new TerrainShape(Load());
            Assert.AreEqual(Surface.Paved, t.SurfaceAt(0f, 0f, 0f));
            Assert.AreEqual(Surface.Sand, t.SurfaceAt(t.RiverX(300f), 300f, 0f));
            bool found = false;
            for (float x = -1000f; x <= 1000f && !found; x += 37f)
                for (float z = -600f; z <= 900f && !found; z += 41f)
                {
                    string s;
                    if (t.DistanceToPath(x, z, out s) < 30f || t.DistanceToRiver(x, z) < 80f) continue;
                    var farm = t.Map.Find("farm");
                    if (Math.Abs(x - farm.x) < 300f && Math.Abs(z - farm.z) < 300f) continue;
                    if (t.SurfaceAt(x, z, 0f) != Surface.Grass) continue;
                    Assert.AreEqual(Surface.Rock, t.SurfaceAt(x, z, 40f));
                    found = true;
                }
            Assert.IsTrue(found, "no open grass found in the test window");
        }

        [Test] public void GroundIsDeterministicAndHasNoCliffs()
        {
            var t = new TerrainShape(Load());
            var rnd = new Random(7);
            for (int i = 0; i < 3000; i++)
            {
                float x = (float)(rnd.NextDouble() * 2400 - 1200), z = (float)(rnd.NextDouble() * 2400 - 700);
                float h = t.HeightAt(x, z);
                Assert.AreEqual(h, t.HeightAt(x, z));
                Assert.IsTrue(h > 0f && h < 160f, "height " + h + " at " + x + "," + z);
                Assert.Less(Math.Abs(t.HeightAt(x + 1f, z) - h), 8f, "cliff at " + x + "," + z);
                Assert.Less(Math.Abs(t.HeightAt(x, z + 1f) - h), 8f, "cliff at " + x + "," + z);
            }
        }
    }
}
