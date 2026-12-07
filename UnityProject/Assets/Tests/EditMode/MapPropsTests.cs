using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Valley.WorldMap;

namespace Valley.Tests
{
    /// <summary>Resources/Map/map_props.json is edited by hand (and by other AIs): keep it valid and placeable.</summary>
    public class MapPropsTests
    {
        private static MapPropsFile LoadProps()
        {
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 12 && dir != null; i++, dir = Path.GetDirectoryName(dir))
            {
                string f = Path.Combine(dir, "Assets", "Resources", "Map", "map_props.json");
                if (File.Exists(f))
                    return JsonSerializer.Deserialize<MapPropsFile>(File.ReadAllText(f), new JsonSerializerOptions { IncludeFields = true });
            }
            Assert.Fail("map_props.json not found");
            return null;
        }

        [Test] public void EveryPropEntryIsWellFormed()
        {
            MapPropsFile file = LoadProps();
            Assert.Greater(file.props.Count, 10);
            var ids = new HashSet<string>();
            foreach (PropEntry e in file.props)
            {
                Assert.IsTrue(ids.Add(e.id), "duplicate id " + e.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(e.words), e.id + " has no words");
                Assert.Contains(e.kind, new[] { "scatter", "single" }, e.id);
                Assert.Contains(e.on, new[] { "any", "sand", "grass", "forest" }, e.id);
                Assert.Contains(e.shape, new[] { "box", "cylinder", "sphere" }, e.id);
                Assert.IsTrue(Regex.IsMatch(e.color ?? "", "^#[0-9A-Fa-f]{6}$"), e.id + " colour");
                Assert.Greater(e.size, 0f, e.id);
                Assert.LessOrEqual(e.minScale, e.maxScale, e.id);
                Assert.IsTrue(e.x > -2900f && e.x < 3000f && e.z > -1880f && e.z < 1800f, e.id + " outside the map");
                if (e.kind == "scatter") { Assert.Greater(e.count, 0, e.id); Assert.Greater(e.w, 0f, e.id); Assert.Greater(e.d, 0f, e.id); }
            }
        }

        [Test] public void ScatterRectanglesContainGroundOfTheRightKind()
        {
            var t = new TerrainShape(TerrainShapeTests.Load());
            var rnd = new Random(5);
            foreach (PropEntry e in LoadProps().props)
            {
                if (e.kind != "scatter" || e.on == "any") continue;
                bool ok = false;
                for (int i = 0; i < 600 && !ok; i++)
                {
                    float x = e.x + (float)(rnd.NextDouble() - 0.5) * e.w, z = e.z + (float)(rnd.NextDouble() - 0.5) * e.d;
                    Surface s = t.SurfaceAt(x, z, 0f);
                    if (e.on == "sand") ok = s == Surface.Sand || s == Surface.WetSand;
                    else if (e.on == "grass") ok = s == Surface.Grass;
                    else ok = s == Surface.ForestFloor;
                }
                Assert.IsTrue(ok, e.id + ": no '" + e.on + "' ground inside its rectangle");
            }
        }
    }
}
