using System;
using System.Collections.Generic;

namespace Valley.WorldMap
{
    public enum Surface { Grass, Dirt, Rock, Sand, Paved, WetSand, ForestFloor, Snow }

    /// <summary>
    /// Pure, deterministic ground height and surface type for any world (x, z), built from the map data.
    /// Heights are WORLD Y (map y + offset). Places set the height under themselves, the river and the lake are carved,
    /// mountains rise in the north. Not a sculpted terrain: a believable first version to walk on and judge the layout.
    /// </summary>
    public sealed class TerrainShape
    {
        public const float MountainStartZ = 1150f, MountainFullZ = 1500f, MountainRise = 20f, RidgeHeight = 22f;
        public const float RiverBedDepth = 3f;

        private readonly MapRuntimeFile map;
        private readonly List<MapPlaceData> anchors = new List<MapPlaceData>();   // pads that fix the ground height
        private readonly List<MapPlaceData> lakes = new List<MapPlaceData>();
        private readonly List<MapPlaceData> pathFrom = new List<MapPlaceData>();
        private readonly List<MapPlaceData> pathTo = new List<MapPlaceData>();
        private readonly List<string> pathSurface = new List<string>();
        private readonly float half;
        private MapPlaceData plaza, farm, forest;

        public TerrainShape(MapRuntimeFile map)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            this.map = map;
            half = map.riverWidth * 0.5f;
            for (int i = 0; i < map.places.Count; i++)
            {
                MapPlaceData p = map.places[i];
                if (p.kind == "water" && (p.id == "lake" || p.id == "hidden_lake")) lakes.Add(p);
                if (p.id == "plaza") plaza = p;
                if (p.id == "farm") farm = p;
                if (p.id == "forest") forest = p;
                if (p.kind == "building" || p.kind == "farm" || p.kind == "plaza" || p.kind == "poi") anchors.Add(p);
            }
            for (int i = 0; i < map.paths.Count; i++)
            {
                MapPlaceData a = map.Find(map.paths[i].from), b = map.Find(map.paths[i].to);
                if (a == null || b == null) continue;
                pathFrom.Add(a); pathTo.Add(b); pathSurface.Add(map.paths[i].surface);
            }
        }

        public MapRuntimeFile Map { get { return map; } }
        public float OffsetY { get { return map.offsetY; } }

        // ---- river ---------------------------------------------------------------------------------------------------------

        /// <summary>River centre x at a given z (river points are listed north to south).</summary>
        public float RiverX(float z)
        {
            List<RiverPoint> r = map.river;
            if (r.Count == 0) return 0f;
            if (z >= r[0].z) return r[0].x;
            for (int i = 0; i + 1 < r.Count; i++)
            {
                if (z <= r[i].z && z >= r[i + 1].z)
                {
                    float t = (r[i].z - z) / Math.Max(0.0001f, r[i].z - r[i + 1].z);
                    return r[i].x + (r[i + 1].x - r[i].x) * t;
                }
            }
            return r[r.Count - 1].x;
        }

        public float DistanceToRiver(float x, float z)
        {
            List<RiverPoint> r = map.river;
            float best = float.MaxValue;
            for (int i = 0; i + 1 < r.Count; i++)
                best = Math.Min(best, SegDist(x, z, r[i].x, r[i].z, r[i + 1].x, r[i + 1].z));
            return best;
        }

        private static float SegDist(float px, float pz, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az;
            float len2 = dx * dx + dz * dz;
            float t = len2 < 1e-6f ? 0f : Clamp01(((px - ax) * dx + (pz - az) * dz) / len2);
            float cx = ax + dx * t - px, cz = az + dz * t - pz;
            return (float)Math.Sqrt(cx * cx + cz * cz);
        }

        // ---- height --------------------------------------------------------------------------------------------------------

        public float HeightAt(float x, float z)
        {
            float off = map.offsetY;
            float h = Base(x, z, off);

            for (int i = 0; i < anchors.Count; i++)                      // pads under places
            {
                MapPlaceData p = anchors[i];
                float hx = p.w * 0.5f + 2f, hz = p.d * 0.5f + 2f;
                float margin = Math.Max(6f, Math.Min(Math.Max(p.w, p.d) * 0.1f, 45f));
                float ox = Math.Max(0f, Math.Abs(x - p.x) - hx), oz = Math.Max(0f, Math.Abs(z - p.z) - hz);
                float dist = (float)Math.Sqrt(ox * ox + oz * oz);
                margin = Math.Max(margin, Math.Min(60f, Math.Abs(h - (p.y + off)) * 1.8f));   // steep pads (mountain cabin) get a longer slope
                if (dist >= margin) continue;
                h = Lerp(h, p.y + off, 1f - Smooth(0f, margin, dist));
            }

            for (int i = 0; i < lakes.Count; i++)                        // lake: raised rim + bowl
            {
                MapPlaceData l = lakes[i];
                float rx = (x - l.x) / (l.w * 0.5f), rz = (z - l.z) / (l.d * 0.5f);
                float r = (float)Math.Sqrt(rx * rx + rz * rz);
                if (r >= 1.9f) continue;
                float water = l.wy + off, rim = water + 1f;
                h = Lerp(h, rim, 1f - Smooth(1f, 1.9f, r));
                h -= 5f * (1f - Smooth(0.55f, 1f, r));
            }

            float d = DistanceToRiver(x, z);                             // river bed
            if (d < half + 12f) h -= RiverBedDepth * (1f - Smooth(half * 0.5f, half + 12f, d));
            return Math.Max(0f, h);
        }

        private float Base(float x, float z, float off)
        {
            // inverse-distance blend of place and river heights, then mountains and small bumps
            double wsum = 0, hsum = 0;
            for (int i = 0; i < anchors.Count; i++)
            {
                MapPlaceData p = anchors[i];
                double dx = x - p.x, dz = z - p.z;
                double w = 1.0 / Math.Max(900.0, dx * dx + dz * dz);
                wsum += w; hsum += w * (p.y + off);
            }
            for (int i = 0; i < map.river.Count; i++)
            {
                RiverPoint p = map.river[i];
                double dx = x - p.x, dz = z - p.z;
                double w = 1.0 / Math.Max(900.0, dx * dx + dz * dz);
                wsum += w; hsum += w * (p.y + off + 1.5);
            }
            float h = wsum > 0 ? (float)(hsum / wsum) : 10f + off;
            float ramp = Smooth(MountainStartZ, MountainFullZ, z) * (1f - Smooth(1600f, 2000f, Math.Abs(x)));
            if (ramp > 0f)
            {
                float ridge = 1f - Math.Abs(2f * Noise(x * 0.004f + 11f, z * 0.004f) - 1f);
                h += ramp * (MountainRise + RidgeHeight * ridge * ridge);
            }
            float coast = (1f - Smooth(1000f, 1400f, Math.Abs(x))) * Smooth(-1350f, -1550f, z);     // a gentle beach in front of the sea
            if (coast > 0f) h = Lerp(h, Math.Max(4f, map.seaY + off + 0.03f * (z + 1700f)), coast);
            h -= 18f * Smooth(-1700f, -2000f, z);                       // the land falls into the sea south of the harbor
            h += (Noise(x * 0.015f, z * 0.015f) - 0.5f) * 3f + (Noise(x * 0.06f + 5f, z * 0.06f) - 0.5f) * 0.8f;
            return Math.Max(0.5f, h);
        }

        // ---- surface -------------------------------------------------------------------------------------------------------

        public float DistanceToPath(float x, float z, out string surface)
        {
            float best = float.MaxValue; surface = null;
            for (int i = 0; i < pathFrom.Count; i++)
            {
                float d = SegDist(x, z, pathFrom[i].x, pathFrom[i].z, pathTo[i].x, pathTo[i].z);
                if (d < best) { best = d; surface = pathSurface[i]; }
            }
            return best;
        }

        public Surface SurfaceAt(float x, float z, float slopeDegrees)
        {
            if (plaza != null && Math.Abs(x - plaza.x) < plaza.w * 0.5f && Math.Abs(z - plaza.z) < plaza.d * 0.5f) return Surface.Paved;

            string s;
            float dp = DistanceToPath(x, z, out s);
            if (s == "paved" && dp < 3f) return Surface.Paved;
            if (s == "dirt" && dp < 2.2f) return Surface.Dirt;
            if (s == "forest" && dp < 1.6f) return Surface.Dirt;

            if (z < -1610f) return HeightAt(x, z) < map.seaY + map.offsetY + 1.2f ? Surface.WetSand : Surface.Sand;   // beach
            if (DistanceToRiver(x, z) < half + 3f) return Surface.Sand;
            for (int i = 0; i < lakes.Count; i++)
            {
                float rx = (x - lakes[i].x) / (lakes[i].w * 0.5f), rz = (z - lakes[i].z) / (lakes[i].d * 0.5f);
                if (rx * rx + rz * rz < 1.35f * 1.35f) return Surface.Sand;
            }
            if (z > 1400f && slopeDegrees < 45f && HeightAt(x, z) > 85f) return Surface.Snow;
            if (slopeDegrees > 32f || (z > MountainFullZ + 40f && Math.Abs(x) < 1800f)) return Surface.Rock;
            if (farm != null && Math.Abs(x - farm.x) < farm.w * 0.5f && Math.Abs(z - farm.z) < farm.d * 0.5f && Noise(x * 0.05f, z * 0.05f) > 0.62f) return Surface.Dirt;
            if (forest != null && Math.Abs(x - forest.x) < forest.w * 0.5f && Math.Abs(z - forest.z) < forest.d * 0.5f) return Surface.ForestFloor;
            return Surface.Grass;
        }

        // ---- helpers -------------------------------------------------------------------------------------------------------

        private static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
        private static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Smooth(float a, float b, float v)
        {
            float t = Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static float Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        /// <summary>Smooth value noise in 0..1, deterministic.</summary>
        public static float Noise(float x, float z)
        {
            int xi = (int)Math.Floor(x), zi = (int)Math.Floor(z);
            float fx = x - xi, fz = z - zi;
            float u = fx * fx * (3f - 2f * fx), v = fz * fz * (3f - 2f * fz);
            float a = Hash(xi, zi), b = Hash(xi + 1, zi), c = Hash(xi, zi + 1), d = Hash(xi + 1, zi + 1);
            return Lerp(Lerp(a, b, u), Lerp(c, d, u), v);
        }
    }
}
