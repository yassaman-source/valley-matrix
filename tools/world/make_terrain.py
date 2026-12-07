#!/usr/bin/env python3
"""Valley Matrix procedural terrain v3.4d (Claude 2026-10-25 patch of Grok v3.4c, md5 a89d56b5...)
Changes vs v3.4c: hidden lake is a closed sunken pit BELOW sea level (cenote/cave-like, no river link);
mountain-front limit 4 m/75 m and the check now exits non-zero; places must sit on the ground (|y-ground|<=2.5 m).

(original header) Valley Matrix procedural terrain v3.4c — soft fantasy (numpy + PIL only).

Reads map JSON with terrain.global_y_offset (required). Writes every 512 m cell:
  UnityProject/Assets/Terrain/chunk_<cx>_<cz>.r16   16-bit LE RAW 257×257
  UnityProject/Assets/Terrain/chunk_<cx>_<cz>_splat.png
  docs/map/terrain_preview.png

Usage: python3 tools/world/make_terrain.py [map.json]
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
DEFAULT_MAP = ROOT / "UnityProject" / "Assets" / "Map" / "map_v3_4.json"
OUT_T = ROOT / "UnityProject" / "Assets" / "Terrain"
OUT_P = ROOT / "docs" / "map" / "terrain_preview.png"

CELL, RES = 512, 257
MAX_WORLD_H = 80.0
HALF_RIVER = 8.0
PAD = 4.0
BANK_WIDTH = 14.0
CHANNEL_DEPTH = 2.5
SEA_FLOOR = -2.0
MOUNTAIN_RAMP_M = 300.0
SKIRT_M = 40.0          # v3.4d: smooth skirt around every pad (no cliff edges)
RAISED_OK = {"hills", "farm_viewpoint"}   # places that are meant to stand above the ground
# Closed basins only — mid-river "lake" is a river widening, not carved as a lake
BASIN_IDS = ("hidden_lake",)
NO_PAD = {
    "mountains", "forest", "east_flats", "beach", "farm", "ranch",
    "lake", "hidden_lake", "waterfall", "bridge_north", "bridge_south",
    "bridge_farm", "mine", "old_stone", "glowing_spring", "carpenter",
}
SPLAT = [
    (110, 160, 90), (160, 120, 80), (150, 150, 155), (60, 100, 55), (210, 195, 150),
]


def load(path):
    return json.loads(Path(path).read_text(encoding="utf-8"))


def require_offset(data):
    t = data.get("terrain") or {}
    if "global_y_offset" not in t:
        print("FAIL: map JSON missing terrain.global_y_offset")
        sys.exit(1)
    return float(t["global_y_offset"])


def river_line(data):
    return np.array(
        [[float(x), float(z), float(y)] for x, z, y in data["main_river"]["centerline_xz_y"]],
        dtype=np.float64,
    )


def river_dist_y(X, Z, line):
    best_d = np.full(X.shape, 1e18)
    best_y = np.zeros(X.shape)
    for i in range(len(line) - 1):
        ax, az, ay = line[i]
        bx, bz, by = line[i + 1]
        dx, dz = bx - ax, bz - az
        den = dx * dx + dz * dz + 1e-12
        t = np.clip(((X - ax) * dx + (Z - az) * dz) / den, 0.0, 1.0)
        d = np.hypot(X - (ax + t * dx), Z - (az + t * dz))
        m = d < best_d
        best_d = np.where(m, d, best_d)
        best_y = np.where(m, ay + t * (by - ay), best_y)
    return best_d, best_y


def gen_chunk(cx, cz, places, paths, by_id, line, mountains, basins, gyo, lake_floor_y):
    x0, z0 = cx * CELL, cz * CELL
    xs = np.linspace(x0, x0 + CELL, RES)
    zs = np.linspace(z0, z0 + CELL, RES)
    X, Z = np.meshgrid(xs, zs)

    d_r, water_y = river_dist_y(X, Z, line)
    follow = np.clip(1.0 - d_r / 200.0, 0.0, 1.0)
    undul = 6.0 + 1.5 * np.sin(X * 0.004) * np.cos(Z * 0.003)
    undul += 0.8 * np.sin(X * 0.01 + Z * 0.007)
    land_from_river = water_y + 1.5
    H = undul * (1.0 - follow) + land_from_river * follow

    if mountains:
        mx, mz, mw, md = mountains["x"], mountains["z"], mountains["w"], mountains["d"]
        south = mz - md / 2
        into = Z - south
        nx = np.abs(X - mx) / (mw / 2 + 1e-6)
        ramp = np.clip((into + MOUNTAIN_RAMP_M) / MOUNTAIN_RAMP_M, 0.0, 1.0)
        depth_f = np.clip(into / (md * 0.4), 0.0, 1.0)
        peak = 56.0 * depth_f  # v3.4d: was 70 -> 18+70 > 80 clipped the tops flat; max now ~74 * (1.0 - 0.3 * np.clip(nx, 0, 1) ** 2)
        in_zone = (np.abs(X - mx) < mw / 2) & (into > -MOUNTAIN_RAMP_M) & (into < md)
        # smooth blend: no cliff at ramp start (walkable south front)
        target = H * (1.0 - ramp) + (18.0 + peak) * ramp
        H = np.where(in_zone, target, H)

    sea_mask = Z < -1600
    shore = np.clip((-1600 - Z) / 200.0, 0.0, 1.0)
    sea_h = SEA_FLOOR * shore + 1.5 * (1.0 - shore)
    H = np.where(sea_mask, np.minimum(H, sea_h), H)
    H = np.where(Z < -1750, np.minimum(H, SEA_FLOOR + 0.5), H)

    for p in places:
        if p["id"] in NO_PAD or p["id"] in ("mountains", "forest", "east_flats", "beach", "farm", "ranch"):
            continue
        rad = max(p["w"], p["d"]) * 0.8 + 30
        r = np.hypot(X - p["x"], Z - p["z"])
        w = np.clip(1.0 - r / rad, 0, 1)
        H = H * (1 - w * 0.45) + p["y"] * (w * 0.45)

    bed = water_y - CHANNEL_DEPTH
    in_channel = d_r < HALF_RIVER
    H = np.where(in_channel, bed, H)
    on_bank = (d_r >= HALF_RIVER) & (d_r < HALF_RIVER + BANK_WIDTH)
    t = (d_r - HALF_RIVER) / BANK_WIDTH
    bank_h = bed + t * (water_y + 1.5 - bed)
    H = np.where(on_bank, np.minimum(H, bank_h), H)

    S = np.zeros(X.shape, dtype=np.uint8)
    for p in places:
        if p["id"] == "forest":
            m = (np.abs(X - p["x"]) <= p["w"] / 2) & (np.abs(Z - p["z"]) <= p["d"] / 2)
            S[m] = 3
        elif p["id"] == "beach":
            m = (np.abs(X - p["x"]) <= p["w"] / 2) & (np.abs(Z - p["z"]) <= p["d"] / 2)
            S[m] = 4
        elif p["id"] == "farm":
            m = (np.abs(X - p["x"]) <= p["w"] / 2) & (np.abs(Z - p["z"]) <= p["d"] / 2)
            S[m] = 1
    S[in_channel] = 4
    S[sea_mask & (H < 0.5)] = 4

    road_w = {"dirt": 4.0, "paved": 5.0, "forest": 3.0}
    road_s = {"dirt": 1, "paved": 2, "forest": 3}
    for pa in paths:
        a, b = by_id.get(pa["from"]), by_id.get(pa["to"])
        if not a or not b:
            continue
        w = road_w.get(pa.get("surface", "dirt"), 4.0)
        si = road_s.get(pa.get("surface", "dirt"), 1)
        steps = max(6, int(math.hypot(a["x"] - b["x"], a["z"] - b["z"]) / 3))
        for i in range(steps + 1):
            tt = i / steps
            rx = a["x"] + tt * (b["x"] - a["x"])
            rz = a["z"] + tt * (b["z"] - a["z"])
            ry = a["y"] + tt * (b["y"] - a["y"])
            m = (X - rx) ** 2 + (Z - rz) ** 2 <= w * w
            H[m] = 0.8 * H[m] + 0.2 * ry
            S[m] = si

    # closed basins AFTER roads: sunken pit, floor below the rim, steep walls, NO smooth hill (v3.4d)
    for lake in basins:
        lx, lz, lw, ld, ly = lake["x"], lake["z"], lake["w"], lake["d"], lake["y"]
        floor_y = float(lake_floor_y)
        dx = (X - lx) / (lw / 2 + 1e-6)
        dz = (Z - lz) / (ld / 2 + 1e-6)
        r = np.sqrt(dx * dx + dz * dz)
        wall = np.clip((r - 0.45) / 0.55, 0.0, 1.0)
        bowl = floor_y + (ly - floor_y) * wall ** 1.5          # flat floor to r=.45, rim = place y at r=1
        t = np.clip((r - 1.0) / 0.25, 0.0, 1.0)                 # blend rim into the surrounding ground
        H = np.where(r < 1.25, bowl * (1.0 - t) + H * t, H)

    GROUND0 = H.copy()                  # ground before skirts and pads
    pad_masks = {}
    pad_pre = {}
    pads = [p for p in places if p["id"] not in NO_PAD]
    for p in pads:                      # skirts FIRST so no skirt can touch another place's flat pad
        hw, hd = p["w"] / 2 + PAD, p["d"] / 2 + PAD
        ddx = np.maximum(np.abs(X - p["x"]) - hw, 0.0)
        ddz = np.maximum(np.abs(Z - p["z"]) - hd, 0.0)
        dd = np.hypot(ddx, ddz)
        t_ = np.clip(dd / SKIRT_M, 0.0, 1.0)
        sm = t_ * t_ * (3.0 - 2.0 * t_)
        near = (dd < SKIRT_M) & (d_r >= HALF_RIVER + BANK_WIDTH)   # never reshape the river channel or its banks
        wr = np.clip((d_r - (HALF_RIVER + BANK_WIDTH)) / 60.0, 0.0, 1.0)   # fade the skirt in away from the river
        wr = wr * wr * (3.0 - 2.0 * wr)
        if np.any(near):
            tgt = p["y"] * (1.0 - sm) + H * sm
            H = np.where(near, H * (1.0 - wr) + tgt * wr, H)
    for p in pads:
        hw, hd = p["w"] / 2 + PAD, p["d"] / 2 + PAD
        m = (X >= p["x"] - hw) & (X <= p["x"] + hw) & (Z >= p["z"] - hd) & (Z <= p["z"] + hd)
        if not np.any(m):
            continue
        pad_pre[p["id"]] = (float(GROUND0[m].sum()), int(m.sum()))
        H[m] = p["y"]
        pad_masks[p["id"]] = m

    H = np.clip(H, -gyo, MAX_WORLD_H)
    return H, S, pad_masks, pad_pre


def write_r16(path, H_world, gyo):
    encode_max = MAX_WORLD_H + gyo
    stored = np.clip(H_world + gyo, 0.0, encode_max)
    u16 = (stored / encode_max * 65535.0).astype("<u2")
    path.write_bytes(u16.tobytes())


def write_splat(path, S):
    img = np.zeros((*S.shape, 3), dtype=np.uint8)
    for i, c in enumerate(SPLAT):
        img[S == i] = c
    Image.fromarray(img, "RGB").save(path)


def sample_world(H, cx, cz, x, z):
    """Sample world_y from chunk height array at world (x,z)."""
    ix = int(np.clip((x - cx * CELL) / CELL * (RES - 1), 0, RES - 1))
    iz = int(np.clip((z - cz * CELL) / CELL * (RES - 1), 0, RES - 1))
    return float(H[iz, ix])


def preview(data, places, line, path):
    env = data["envelope"]
    W, Ht = 2000, 1400
    img = Image.new("RGB", (W, Ht), (230, 240, 220))
    dr = ImageDraw.Draw(img)

    def px(x, z):
        return (
            int((x - env["x_min"]) / (env["x_max"] - env["x_min"]) * (W - 1)),
            int((env["z_max"] - z) / (env["z_max"] - env["z_min"]) * (Ht - 1)),
        )

    cx0 = math.floor(env["x_min"] / CELL)
    cx1 = math.floor(env["x_max"] / CELL)
    cz0 = math.floor(env["z_min"] / CELL)
    cz1 = math.floor(env["z_max"] / CELL)
    for cx in range(cx0, cx1 + 1):
        dr.line([px(cx * CELL, env["z_min"]), px(cx * CELL, env["z_max"])], fill=(200, 210, 190))
    for cz in range(cz0, cz1 + 1):
        dr.line([px(env["x_min"], cz * CELL), px(env["x_max"], cz * CELL)], fill=(200, 210, 190))
    pts = [px(x, z) for x, z, _ in line]
    if len(pts) > 1:
        dr.line(pts, fill=(90, 150, 200), width=4)
    for p in places:
        a = px(p["x"] - p["w"] / 2, p["z"] + p["d"] / 2)
        b = px(p["x"] + p["w"] / 2, p["z"] - p["d"] / 2)
        col = (180, 200, 160)
        if p["id"] == "mountains":
            col = (160, 150, 140)
        elif p["id"] == "forest":
            col = (80, 120, 70)
        elif p["id"] == "beach":
            col = (220, 210, 170)
        elif p["id"] == "farm":
            col = (190, 210, 140)
        dr.rectangle([a, b], outline=(70, 80, 60), fill=col)
        if max(p["w"], p["d"]) < 120:
            c = px(p["x"], p["z"])
            dr.text((c[0] + 2, c[1] + 2), p["id"], fill=(30, 40, 20))
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)
    print(f"preview {path} size={path.stat().st_size}")


def main():
    mp = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_MAP
    if not mp.exists():
        sys.exit(f"map JSON not found: {mp} (pass a path as the first argument)")
    print("map:", mp)
    data = load(mp)
    gyo = require_offset(data)
    encode_max = MAX_WORLD_H + gyo
    tr = data.get('terrain', {})
    lake_floor_y = float(tr.get('hidden_lake_floor_y', -4.0))
    lake_water_y = float(tr.get('hidden_lake_water_y', -1.0))
    if lake_floor_y < -gyo + 0.2:
        print('FAIL: hidden_lake_floor_y', lake_floor_y, 'is below what the heightmap can store (-global_y_offset =', -gyo, ')')
        sys.exit(1)
    print(f"terrain.global_y_offset={gyo}  ENCODE_MAX={encode_max}")
    print(f"sea_level_y={data.get('terrain',{}).get('sea_level_y')}  "
          f"hidden_lake_water_y={data.get('terrain',{}).get('hidden_lake_water_y')}")

    places = data["places"]
    by_id = {p["id"]: p for p in places}
    paths = data.get("paths", [])
    line = river_line(data)
    mountains = by_id.get("mountains")
    basins = [p for p in places if p["id"] in BASIN_IDS]

    # FIX 1: lake is river widening — not in basins
    if "lake" in by_id:
        print(f"lake note: treated as river widening (not basin); desc={by_id['lake'].get('notes') or by_id['lake'].get('desc')}")

    ys = line[:, 2]
    if np.any(np.diff(ys) > 0.01):
        print("FAIL: river not monotonic downhill")
        sys.exit(1)
    print("river downhill: OK")

    # river profile z=900..1100 (FIX 3 note)
    print("\n== RIVER PROFILE z=900..1100 (waterfall approach) ==")
    for x, z, y in line:
        if 850 <= z <= 1150:
            print(f"  centerline x={x:.0f} z={z:.0f} water_y={y:.1f}")
    print("  INTENDED: yes — main_river drops from ~28 m at z=1100 toward ~18 m at z=950")
    print("  (waterfall place is further north at z≈1550; this is the upper valley step)")

    env = data["envelope"]
    cx0 = math.floor(env["x_min"] / CELL)
    cx1 = math.floor(env["x_max"] / CELL)
    cz0 = math.floor(env["z_min"] / CELL)
    cz1 = math.floor(env["z_max"] / CELL)
    all_cells = [(cx, cz) for cx in range(cx0, cx1 + 1) for cz in range(cz0, cz1 + 1)]
    print(f"\nenvelope cells: {len(all_cells)}")

    OUT_T.mkdir(parents=True, exist_ok=True)
    for old in OUT_T.glob("chunk_*"):
        old.unlink(missing_ok=True)

    # store all H by chunk for post-measure
    chunk_H = {}
    pre_sum = {}
    all_pad_stats = {}
    n = 0
    for cx, cz in all_cells:
        H, S, pad_masks, pre_ = gen_chunk(cx, cz, places, paths, by_id, line, mountains, basins, gyo, lake_floor_y)
        chunk_H[(cx, cz)] = H
        for k_, (sm_, n_) in pre_.items():
            a_ = pre_sum.get(k_, (0.0, 0)); pre_sum[k_] = (a_[0] + sm_, a_[1] + n_)
        for pid, m in pad_masks.items():
            vals = H[m]
            all_pad_stats[pid] = (float(vals.min()), float(vals.max()), float(vals.max() - vals.min()))
        write_r16(OUT_T / f"chunk_{cx}_{cz}.r16", H, gyo)
        write_splat(OUT_T / f"chunk_{cx}_{cz}_splat.png", S)
        n += 1
        if n % 20 == 0:
            print(f"  {n}/{len(all_cells)} chunks")
    print(f"wrote {n} chunks → {OUT_T}")

    def h_at(x, z):
        cx, cz = math.floor(x / CELL), math.floor(z / CELL)
        H = chunk_H.get((cx, cz))
        if H is None:
            return float("nan")
        return sample_world(H, cx, cz, x, z)

    # FIX pads
    print("\n== PAD FLATNESS (FINAL heightmap) ==")
    bad = []
    for pid, (mn, mx, rng) in sorted(all_pad_stats.items()):
        if rng > 0.5:
            bad.append(pid)
            print(f"  {pid}: range={rng:.2f} FAIL")
    print(f"  pads checked: {len(all_pad_stats)}  exceeding 0.5 m: {len(bad)}")
    if bad:
        print("PAD FLATNESS FAILED")
        sys.exit(1)

    # hidden_lake: sunken pit below sea level, closed, far from river and sea
    print("\n== HIDDEN_LAKE PIT (floor, water, rim, ground around) ==")
    hl = by_id.get("hidden_lake")
    if hl:
        hx, hz = hl["x"], hl["z"]
        floor_h = h_at(hx, hz)
        rimv = [h_at(hx + math.cos(a_) * hl["w"] / 2, hz + math.sin(a_) * hl["d"] / 2) for a_ in np.linspace(0, 2 * math.pi, 8, endpoint=False)]
        rim_min, rim_max = min(rimv), max(rimv)
        print(f"  floor H={floor_h:.2f}  water_y={lake_water_y:.2f}  rim min/max={rim_min:.2f}/{rim_max:.2f}  (heightmap can store down to {-gyo:.1f})")
        print(f"  water depth = {lake_water_y - floor_h:.2f} m   bank height above water = {rim_min - lake_water_y:.2f} m")
        ring = []
        for rr in (hl["w"] / 2 + 15, hl["w"] / 2 + 40, hl["w"] / 2 + 80):
            vals = [h_at(hx + math.cos(a_) * rr, hz + math.sin(a_) * rr) for a_ in np.linspace(0, 2 * math.pi, 8, endpoint=False)]
            ring.append(sum(vals) / 8)
            print(f"  ground ring r={rr:.0f}: mean {sum(vals)/8:.2f}  min {min(vals):.2f}  max {max(vals):.2f}")
        ok = True
        if not (floor_h < lake_water_y < min(rim_min, 0.0) + 5.0 and lake_water_y < 0.0):
            print("  FAIL: water must be below sea level (0) and above the floor"); ok = False
        if lake_water_y - floor_h < 2.0:
            print("  FAIL: water shallower than 2 m"); ok = False
        if rim_min - lake_water_y < 3.0:
            print("  FAIL: bank less than 3 m above the water (not a pit)"); ok = False
        if abs(rim_min - ring[2]) > 3.0 or rim_max - ring[2] > 3.0:
            print("  FAIL: rim does not sit on the surrounding ground (raised mound or cliff)"); ok = False
        dmin = min(math.hypot(hx - x_, hz - z_) for x_, z_, _ in line.tolist()) - hl["w"] / 2
        print(f"  nearest river centreline to the pit edge: {dmin:.0f} m   nearest sea (z=-1600): {hz + 1600 - hl['d']/2:.0f} m")
        if dmin < 150 or hz + 1600 - hl["d"] / 2 < 150:
            print("  FAIL: pit too close to the river or the sea (must stay closed)"); ok = False
        if not ok:
            sys.exit(1)
        print("  closed pit below sea level: OK")

    # lake as river widening — measure only
    lk = by_id.get("lake")
    if lk:
        print("\n== LAKE (river widening, not basin) ==")
        print(f"  centre H={h_at(lk['x'], lk['z']):.2f}  (channel bed expected)")

    # FIX 3 perched samples with x,z
    print("\n== RIVER vs LAND (with x,z of perched) ==")
    perched = []
    river_samples = []
    for rx, rz, wy in line:
        land = h_at(rx + 40, rz)
        bed = h_at(rx, rz)
        river_samples.append((rx, rz, wy, land, bed))
        if land < wy - 0.5:
            perched.append((rx, rz, wy, land, bed))
        print(f"  x={rx:7.0f} z={rz:7.0f} water={wy:5.1f} land+40={land:5.1f} bed={bed:5.1f} "
              f"land-water={land-wy:+.1f} water-bed={wy-bed:.1f}")
    print(f"  perched (land < water-0.5): {len(perched)}")
    for rx, rz, wy, land, bed in perched:
        print(f"  PERCHED x={rx:.1f} z={rz:.1f} water={wy:.1f} land={land:.1f} bed={bed:.1f}")
        # extra fix applied: if near sea mouth, land may be sea floor — acceptable note
        if rz < -1500:
            print("    note: near sea mouth; sea floor / shore transition")

    # FIX 4 mountain ramp one column x=mountains.x
    print("\n== MOUNTAIN RAMP (single column x=mountains.x) ==")
    if mountains:
        mx = mountains["x"]
        south = mountains["z"] - mountains["d"] / 2
        ramp_pts = []
        ramp_fail = []
        for delta in range(-150, 151, 25):
            z_t = south + delta
            h = h_at(mx, z_t)
            ramp_pts.append((delta, h))
            print(f"  delta={delta:+4d} m  z={z_t:.0f}  H={h:5.1f}")
        # steps per 75 m
        print("  steps over 75 m on south front:")
        for i in range(len(ramp_pts) - 1):
            d0, h0 = ramp_pts[i]
            d1, h1 = ramp_pts[i + 1]
            if d0 < 0 <= d1 or (d0 >= -150 and d1 <= 0):
                span = d1 - d0
                if span > 0:
                    step75 = abs(h1 - h0) * (75.0 / span)
                    flag = "FAIL" if step75 > 4.0 and d1 <= 0 else "ok"
                    # only flag walkable south front (delta<=0)
                    if d1 <= 0 and step75 > 4.0:
                        ramp_fail.append((d0, d1, step75))
                        print(f"    {d0}→{d1}: ΔH={h1-h0:+.1f} over {span}m → {step75:.1f} m/75m {flag}")
                    else:
                        print(f"    {d0}→{d1}: ΔH={h1-h0:+.1f} over {span}m → {step75:.1f} m/75m (scaled)")

    if mountains and ramp_fail:
        print("RAMP TOO STEEP (>4 m per 75 m on the south front)", ramp_fail)
        sys.exit(1)

    # every padded place must match the ground it was built on (pad centre y vs ground BEFORE the pad)
    print("\n== PLACES vs GROUND BEFORE THE PAD (|y - ground| <= 2.5 m unless RAISED_OK) ==")
    off = []
    for pid_, (sm_, n_) in sorted(pre_sum.items()):
        g_ = sm_ / n_
        y_ = by_id[pid_]["y"]
        if abs(g_ - y_) > 2.5 and pid_ not in RAISED_OK:
            off.append((pid_, y_, round(g_, 1)))
    print("  mismatches:", off or "none", f"  ({len(pre_sum)} pads)")
    if off:
        print("FAIL: set these place y values to the ground height shown (or add to RAISED_OK on purpose)")
        sys.exit(1)

    print("\n== SEA FLOOR ==")
    sea_hs = []
    for (cx, cz), H in chunk_H.items():
        if cz > -4:
            continue
        zs = np.linspace(cz * CELL, cz * CELL + CELL, RES)
        for zi in (0, RES // 2, RES - 1):
            if zs[zi] < -1600:
                for xi in (0, RES // 2, RES - 1):
                    sea_hs.append(float(H[zi, xi]))
    if sea_hs:
        print(f"  n={len(sea_hs)} world_y min={min(sea_hs):.2f} max={max(sea_hs):.2f} mean={sum(sea_hs)/len(sea_hs):.2f}")

    print(f"\n== COVERAGE ==\n  chunks written: {n} / {len(all_cells)}")
    preview(data, places, line.tolist(), OUT_P)
    print("\nDONE")
    return 0


if __name__ == "__main__":
    sys.exit(main() or 0)
