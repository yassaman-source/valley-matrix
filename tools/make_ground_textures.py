#!/usr/bin/env python3
"""Generates 8 seamless ground textures (512x512 PNG) for the terrain. Original, procedural, no third-party art.
Output: UnityProject/Assets/Art/Environment/GroundTextures/Tex_*.png  (ValleyMapBuilder picks them up by file name)
Run from the repo root:  python3 tools/make_ground_textures.py"""
import os
import numpy as np
from PIL import Image

N = 512
OUT = "UnityProject/Assets/Art/Environment/GroundTextures"
rng = np.random.default_rng(2026)


def fnoise(beta, seed_shift=0):
    """Seamless 1/f^beta noise in 0..1 (filtered white noise in the Fourier domain is periodic by construction)."""
    white = rng.standard_normal((N, N))
    fx = np.fft.fftfreq(N)[:, None]; fy = np.fft.fftfreq(N)[None, :]
    f = np.sqrt(fx * fx + fy * fy); f[0, 0] = 1.0
    out = np.real(np.fft.ifft2(np.fft.fft2(white) / (f ** beta)))
    out -= out.min(); out /= out.max()
    return out


def mix(*layers):
    return sum(w * l for w, l in layers)


def color(base, var, noise):
    base = np.array(base, dtype=np.float64)
    return np.clip(base[None, None, :] + var * (noise[..., None] - 0.5), 0, 255)


def save(name, rgb):
    img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")
    img.save(os.path.join(OUT, name), optimize=True)
    print("wrote", name)


def speckle(density, size=1):
    m = (rng.random((N, N)) < density).astype(np.float64)
    if size > 1:
        for s in range(size):
            m = np.maximum(m, np.roll(m, s, 0)); m = np.maximum(m, np.roll(m, s, 1))
    return m


def blades(count, length, angle_jitter=0.5):
    """Short vertical strokes wrapped around the edges, for grass."""
    m = np.zeros((N, N))
    ys = rng.integers(0, N, count); xs = rng.integers(0, N, count)
    for y, x in zip(ys, xs):
        a = rng.normal(0, angle_jitter)
        for t in range(length):
            yy = (y - t) % N; xx = int(x + a * t) % N
            m[yy, xx] = max(m[yy, xx], 0.6 + 0.4 * t / length)
    return m


def voronoi(cells):
    """Seamless cell id distance map for cobblestones: returns (edge distance 0..1, cell random value)."""
    pts = rng.random((cells * cells, 2)) * N
    gy, gx = np.mgrid[0:N, 0:N]
    best = np.full((N, N), 1e9); second = np.full((N, N), 1e9); idx = np.zeros((N, N), int)
    for i, (py, px) in enumerate(pts):
        for oy in (-N, 0, N):
            for ox in (-N, 0, N):
                d = np.sqrt((gy - (py + oy)) ** 2 + (gx - (px + ox)) ** 2)
                upd = d < best
                second = np.where(upd, best, np.minimum(second, d))
                idx = np.where(upd, i, idx); best = np.where(upd, d, best)
    edge = np.clip((second - best) / 14.0, 0, 1)
    val = rng.random(cells * cells)[idx]
    return edge, val


def main():
    os.makedirs(OUT, exist_ok=True)
    low, mid, hi = fnoise(2.2), fnoise(1.4), fnoise(0.6)

    grass = color((92, 140, 64), 60, mix((0.5, low), (0.3, mid), (0.2, hi)))
    b = blades(5200, 9)
    grass = np.clip(grass + (b[..., None] * np.array([18, 30, 8])), 0, 255)
    save("Tex_grass.png", grass)

    dirt = color((128, 96, 64), 70, mix((0.45, low), (0.35, mid), (0.2, hi)))
    pebbles = speckle(0.004, 2)
    dirt = np.clip(dirt + pebbles[..., None] * np.array([40, 36, 30]) - speckle(0.01)[..., None] * 18, 0, 255)
    save("Tex_dirt.png", dirt)

    ridge = 1 - np.abs(2 * fnoise(1.8) - 1)
    crack = np.clip(ridge ** 6 * 1.6, 0, 1)
    rock = color((126, 124, 124), 80, mix((0.5, mid), (0.5, hi)))
    rock = np.clip(rock - crack[..., None] * 70, 0, 255)
    save("Tex_rock.png", rock)

    gy, gx = np.mgrid[0:N, 0:N]
    ripple = 0.5 + 0.5 * np.sin((gx + 90 * low) * 2 * np.pi / 64.0 + 4 * mid)
    sand = color((206, 188, 134), 38, mix((0.55, ripple), (0.25, mid), (0.2, hi)))
    sand = np.clip(sand + speckle(0.02)[..., None] * 20 - speckle(0.02)[..., None] * 16, 0, 255)
    save("Tex_sand.png", sand)

    edge, val = voronoi(10)
    stone = color((150, 146, 140), 55, val * 0.6 + 0.4 * hi)
    paved = stone * (0.35 + 0.65 * edge[..., None]) + (1 - edge[..., None]) * np.array([60, 56, 50]) * 0.0
    save("Tex_cobble.png", paved)

    shore = color((150, 132, 96), 30, mix((0.6, mid), (0.4, hi)))
    shore = np.clip(shore * 0.92 + 14 * ripple[..., None] * 0.5, 0, 255)
    save("Tex_shoreline.png", shore)

    litter = color((84, 70, 44), 70, mix((0.4, low), (0.3, mid), (0.3, hi)))
    leaves = speckle(0.006, 3)
    litter = np.clip(litter + leaves[..., None] * np.array([40, 8, -20]) * rng.random((N, N, 1)) + speckle(0.01)[..., None] * 14, 0, 255)
    litter = np.clip(litter + blades(1800, 6, 1.5)[..., None] * np.array([6, 14, 0]), 0, 255)
    save("Tex_leaflitter.png", litter)

    snow = color((238, 243, 250), 22, mix((0.6, mid), (0.4, hi)))
    save("Tex_snow.png", snow)


if __name__ == "__main__":
    main()
