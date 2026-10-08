#!/usr/bin/env python3
"""The wide lands: CozyQuest's 1000 x 1000 m map round the vale (Manas, 2026-10-05: "make the map bigger, about 1000,
with small villages, abandoned houses, waterfalls, mountains, different kinds of land; natural").

Designed here and baked for the game, so every chunk grows the same land on every visit and nothing is generated at
game start. Run from the project root:

    python3 Documentation/Tools/make_wide_lands.py

Writes
  Assets/CozyQuest/World/Wide lands.bytes   heights (1 m), biomes, water levels and flags (2 m) — read by WideLands.cs
  Assets/CozyQuest/World/Wide lands.json    places: hamlets, ruins, waterfalls, rivers, lakes, paths, bridges
  Library/CozyQuestWideLands.png            a shaded map to look at (1 pixel a metre, north up)

World x runs east, z north; the vale's well is near (0, 0) and the vale's own ground (x -44..65, z -42..66) is left to
the vale (the land round it eases down to it at height 0). Numpy and Pillow only.
"""
import json
import math
import os
import struct

import numpy as np
from PIL import Image

LOW, SPAN = -500.0, 1000.0
H_RES, C_RES = 1001, 501          # heights every metre; biomes, water and flags every 2 m
VALE = (-44.0, -42.0, 65.0, 66.0)  # the vale's own ground (VillageBuilder.Vale.cs, ValeGround)
SEED = 20261005
OUT_BYTES = "Assets/CozyQuest/World/Wide lands.bytes"
OUT_JSON = "Assets/CozyQuest/World/Wide lands.json"
OUT_PNG = "Library/CozyQuestWideLands.png"
VERSION = 1

# Biomes (WideLands.Biome in the game; keep in step).
MEADOW, FOREST, PINE, AUTUMN, LAKESHORE, MARSH, STEPPE, ROCK, SNOW, HILLS, VALE_B = range(11)
BIOME_NAMES = ["meadow", "forest", "pine", "autumn", "lakeshore", "marsh", "steppe", "rock", "snow", "hills", "vale"]
# Flags (WideLands.Flag).
F_PATH, F_CLEAR, F_WATER, F_CLIFF, F_SHORE, F_SETTLE, F_RUIN, F_BRIDGE = 1, 2, 4, 8, 16, 32, 64, 128


# ---------------------------------------------------------------- noise
def _hash(ix, iz, seed):
    h = (ix.astype(np.uint64) * np.uint64(0x9E3779B97F4A7C15)) ^ (iz.astype(np.uint64) * np.uint64(0xC2B2AE3D27D4EB4F)) ^ np.uint64((seed * 0x165667B1) % (1 << 64))
    h ^= h >> np.uint64(29)
    h *= np.uint64(0xBF58476D1CE4E5B9)
    h ^= h >> np.uint64(32)
    return h


def perlin(x, z, seed=0):
    """Gradient noise, about -0.7..0.7."""
    xi = np.floor(x).astype(np.int64)
    zi = np.floor(z).astype(np.int64)
    xf, zf = x - xi, z - zi

    def g(ox, oz):
        h = _hash(xi + ox, zi + oz, seed)
        a = (h & np.uint64(0xFFFF)).astype(np.float64) / 65536.0 * 2 * np.pi
        return np.cos(a) * (xf - ox) + np.sin(a) * (zf - oz)

    u = xf * xf * xf * (xf * (xf * 6 - 15) + 10)
    v = zf * zf * zf * (zf * (zf * 6 - 15) + 10)
    n00, n10, n01, n11 = g(0, 0), g(1, 0), g(0, 1), g(1, 1)
    return (n00 * (1 - u) + n10 * u) * (1 - v) + (n01 * (1 - u) + n11 * u) * v


def fbm(x, z, octaves=4, seed=0, gain=0.5):
    total, amp, freq, norm = 0.0, 1.0, 1.0, 0.0
    for o in range(octaves):
        total = total + perlin(x * freq, z * freq, seed + o * 101) * amp
        norm += amp
        amp *= gain
        freq *= 2.03
    return total / norm


def ridged(x, z, octaves=5, seed=0):
    total, amp, freq, norm, weight = 0.0, 1.0, 1.0, 0.0, 1.0
    for o in range(octaves):
        n = 1.0 - np.abs(perlin(x * freq, z * freq, seed + o * 57) * 1.45)
        n = n * n * weight
        weight = np.clip(n * 1.6, 0, 1)
        total = total + n * amp
        norm += amp
        amp *= 0.5
        freq *= 2.1
    return total / norm


def sstep(a, b, t):
    t = np.clip((t - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- geometry helpers
def seg_distance(px, pz, ax, az, bx, bz):
    """Distance from points to a segment, and how far along it (0..1)."""
    dx, dz = bx - ax, bz - az
    L2 = dx * dx + dz * dz
    t = np.clip(((px - ax) * dx + (pz - az) * dz) / max(L2, 1e-9), 0, 1)
    qx, qz = ax + t * dx, az + t * dz
    return np.hypot(px - qx, pz - qz), t


def polyline_field(px, pz, pts, reach):
    """For a polyline: the distance to it and the distance along it (metres) at every point within reach (inf beyond)."""
    dist = np.full(px.shape, np.inf)
    along = np.zeros(px.shape)
    run = 0.0
    for (ax, az), (bx, bz) in zip(pts[:-1], pts[1:]):
        L = math.hypot(bx - ax, bz - az)
        x0, x1 = min(ax, bx) - reach, max(ax, bx) + reach
        z0, z1 = min(az, bz) - reach, max(az, bz) + reach
        m = (px >= x0) & (px <= x1) & (pz >= z0) & (pz <= z1)
        if m.any():
            d, t = seg_distance(px[m], pz[m], ax, az, bx, bz)
            better = d < dist[m]
            dm, am = dist[m], along[m]
            dm[better] = d[better]
            am[better] = run + t[better] * L
            dist[m], along[m] = dm, am
        run += L
    return dist, along


def smooth_line(pts, step=4.0, passes=3):
    """A hand-drawn line made into an even, gently curving one: resampled every step metres, corners rounded."""
    pts = [tuple(p) for p in pts]
    for _ in range(passes):  # Chaikin
        out = [pts[0]]
        for (ax, az), (bx, bz) in zip(pts[:-1], pts[1:]):
            out.append((ax * .75 + bx * .25, az * .75 + bz * .25))
            out.append((ax * .25 + bx * .75, az * .25 + bz * .75))
        out.append(pts[-1])
        pts = out
    res, carry = [pts[0]], 0.0
    for (ax, az), (bx, bz) in zip(pts[:-1], pts[1:]):
        L = math.hypot(bx - ax, bz - az)
        s = step - carry
        while s <= L:
            res.append((ax + (bx - ax) * s / L, az + (bz - az) * s / L))
            s += step
        carry = L - (s - step)
    if math.hypot(res[-1][0] - pts[-1][0], res[-1][1] - pts[-1][1]) > step * .3:
        res.append(pts[-1])
    return res


def blob(px, pz, cx, cz, r_in, r_out, warp=0.0, seed=0):
    """1 inside r_in, easing to 0 at r_out, its edge wandering by warp (fraction of the radius)."""
    d = np.hypot(px - cx, pz - cz)
    if warp:
        d = d * (1 + warp * fbm(px / 70.0, pz / 70.0, 3, seed))
    return 1 - sstep(r_in, r_out, d)


class Grid:
    def __init__(self, res, step):
        self.res, self.step = res, step
        ax = LOW + np.arange(res) * step
        self.X, self.Z = np.meshgrid(ax, ax)  # [iz, ix]

    def sample(self, field, x, z):
        """Bilinear sample of a field on this grid at world points."""
        fx = (np.asarray(x) - LOW) / self.step
        fz = (np.asarray(z) - LOW) / self.step
        i0 = np.clip(np.floor(fx).astype(int), 0, self.res - 2)
        k0 = np.clip(np.floor(fz).astype(int), 0, self.res - 2)
        u, v = np.clip(fx - i0, 0, 1), np.clip(fz - k0, 0, 1)
        return (field[k0, i0] * (1 - u) * (1 - v) + field[k0, i0 + 1] * u * (1 - v)
                + field[k0 + 1, i0] * (1 - u) * v + field[k0 + 1, i0 + 1] * u * v)


def box_blur(a, r):
    """A box blur of radius r cells (edges clamped)."""
    if r <= 0:
        return a
    p = np.pad(a, r, mode="edge")
    c = np.cumsum(np.cumsum(p, 0), 1)
    c = np.pad(c, ((1, 0), (1, 0)))
    n = 2 * r + 1
    s = c[n:, n:] - c[:-n, n:] - c[n:, :-n] + c[:-n, :-n]
    return s / (n * n)


def outside_vale(px, pz):
    """How far outside the vale's own ground a point is (0 inside)."""
    x0, z0, x1, z1 = VALE
    dx = np.maximum(np.maximum(x0 - px, 0), px - x1)
    dz = np.maximum(np.maximum(z0 - pz, 0), pz - z1)
    return np.hypot(dx, dz)


# ---------------------------------------------------------------- the plan
# Hamlets: a name, where, and how far round they are levelled.
HAMLETS = [
    dict(id="reedwater", x=-150.0, z=-180.0, r=30.0, kind="lake"),       # fishers on the big lake's east shore
    dict(id="thistledown", x=205.0, z=105.0, r=32.0, kind="farm"),      # farmers between the forests, by the brook
    dict(id="stonecrop", x=-150.0, z=190.0, r=28.0, kind="mountain"),   # miners at the mountains' foot, under the falls
    dict(id="ashgrove", x=250.0, z=335.0, r=28.0, kind="wood"),         # woodcutters in the maple woods
    dict(id="dunmere", x=330.0, z=-150.0, r=28.0, kind="steppe"),       # a crossing on the dry plain
]
# Ruins: abandoned houses about the land.
RUINS = [
    dict(id="ruin_lakeside", x=-370.0, z=-390.0), dict(id="ruin_westwood", x=-415.0, z=-60.0),
    dict(id="ruin_pass", x=-345.0, z=110.0), dict(id="ruin_pinehill", x=-60.0, z=335.0),
    dict(id="ruin_north", x=110.0, z=440.0), dict(id="ruin_eastwood", x=425.0, z=195.0),
    dict(id="ruin_maple", x=395.0, z=445.0), dict(id="ruin_bog", x=165.0, z=-395.0),
    dict(id="ruin_fen", x=35.0, z=-255.0), dict(id="ruin_mesa", x=445.0, z=-405.0),
    dict(id="ruin_meadow", x=-115.0, z=-105.0), dict(id="ruin_hills", x=95.0, z=235.0),
]
# The tarn in a cirque high in the north-west massif, and the big lake ("the mere") in the south-west.
MOUNTAIN_LAKE = dict(id="tarn", x=-300.0, z=285.0, r=24.0, level=27.0, shelf=36.0)
BIG_LAKE = dict(id="mere", x=-290.0, z=-275.0, level=1.4)
MARSH_C = (110.0, -340.0)
# Rock steps across the land (a fault's scarp): the ground on the up side raised by so much, in a short steep face.
# Rivers that cross one fall over it.
SCARPS = [
    dict(pts=[(150, 300), (190, 282), (235, 272), (280, 268), (320, 255)], rise=6.0, up=(0, 1)),     # the maple woods' edge
    dict(pts=[(-250, 140), (-215, 128), (-180, 118), (-150, 112)], rise=4.5, up=(-.4, 1)),            # the mountains' foot
    dict(pts=[(-40, -200), (0, -186), (40, -178)], rise=3.0, up=(0, 1)),                             # a low step by the fens
]
# Tors: knolls of rock standing out of the meadow.
TORS = [(-60, 120, 7.0), (120, -30, 6.0), (-200, -40, 8.0), (140, 200, 6.5), (-30, -140, 5.5), (300, 40, 7.0)]
# Rivers, source to mouth: waypoints (x, z, level), or (x, z, top, bottom) where the water falls there. The levels are
# designed against the land (its rock steps, the tarn's shelf); between waypoints the surface eases from one to the next.
RIVERS = [
    dict(id="fallwater", width=7.0, mouth="mere", pts=[
        (-300, 285, 27.0), (-284, 270, 27.0), (-271, 258, 27.0, 19.2), (-257, 244, 17.6), (-246, 232, 15.4, 9.8),
        (-234, 216, 8.6), (-218, 196, 5.4), (-202, 168, 5.0), (-192, 138, 4.8), (-187, 120, 4.7, 1.95), (-182, 100, 1.9),
        (-180, 80, 1.85), (-184, 30, 1.75), (-196, -30, 1.65), (-206, -100, 1.55), (-212, -160, 1.47), (-225, -205, 1.4)]),
    dict(id="brightbrook", width=5.0, mouth="fen", pts=[
        (220, 342, 14.0), (226, 318, 13.6), (232, 292, 12.9), (236, 274, 12.4), (237.5, 262, 12.2, 6.1), (242, 245, 5.7),
        (252, 215, 4.0), (258, 190, 2.4), (250, 125, 1.25), (240, 60, 1.05), (232, 0, .95), (215, -70, .9), (185, -150, .8),
        (150, -230, .68), (130, -290, .6)]),
]
# Paths: from the vale's edges out to each hamlet, and between them (x, z waypoints; they are levelled and kept clear).
PATHS = [
    dict(id="west_road", pts=[(-44, 8), (-85, 10), (-120, 45), (-138, 100), (-145, 150), (-150, 165)]),
    dict(id="lake_road", pts=[(-20, -42), (-40, -80), (-80, -120), (-120, -165), (-138, -175)]),
    dict(id="east_road", pts=[(65, 20), (100, 40), (140, 70), (183, 98)]),
    dict(id="north_road", pts=[(30, 66), (40, 110), (80, 170), (150, 228), (205, 262), (226, 300), (242, 322)]),
    dict(id="south_road", pts=[(40, -42), (90, -60), (160, -90), (230, -120), (308, -148)]),
    dict(id="farm_lane", pts=[(226, 105), (262, 70), (300, 0), (320, -80), (328, -128)]),
    dict(id="shore_lane", pts=[(-158, -205), (-158, -262), (-168, -330), (-205, -385), (-260, -418), (-320, -415), (-362, -396)]),
    dict(id="pass_track", pts=[(-170, 175), (-210, 158), (-260, 145), (-305, 125), (-338, 112)]),
    dict(id="tarn_track", pts=[(-172, 200), (-200, 205), (-222, 214), (-226, 236), (-244, 252), (-262, 270), (-276, 280)]),
]


def build():
    H = Grid(H_RES, 1.0)
    X, Z = H.X, H.Z
    rng = np.random.default_rng(SEED)
    out_vale = outside_vale(X, Z)
    # Regions are laid out in warped space, so their edges wander like real ones.
    WX = X + 110 * fbm(X / 190.0, Z / 190.0, 3, 901) + 25 * fbm(X / 45.0, Z / 45.0, 2, 903)
    WZ = Z + 110 * fbm(X / 190.0 + 5.2, Z / 190.0 + 1.3, 3, 902) + 25 * fbm(X / 45.0 + 3.1, Z / 45.0 + 7.7, 2, 904)

    # ---- The lie of the land, region by region.
    lowland = 1.8 + 1.7 * fbm(X / 210.0, Z / 210.0, 4, 1) + .7 * fbm(X / 60.0, Z / 60.0, 3, 2)
    # The north-west massif along its spine, with a spur, ridged.
    spine = smooth_line([(-500, 110), (-430, 200), (-340, 290), (-250, 360), (-170, 430), (-110, 500)], 6, 2)
    spur = smooth_line([(-340, 290), (-370, 200), (-425, 95), (-480, 20)], 6, 2)
    d_spine, _ = polyline_field(WX, WZ, spine, 300)
    d_spur, _ = polyline_field(WX, WZ, spur, 220)
    mtn = np.maximum(1 - sstep(25, 165, d_spine), .8 * (1 - sstep(15, 120, d_spur)))
    rid = ridged(X / 120.0, Z / 120.0, 5, 7)
    mountains = mtn * (8 + 36 * rid * (.5 + .5 * mtn))
    # Hills: pine hills in the north, maple hills in the north-east, low rolling hills about the middle and the west.
    def hills(cx, cz, r_in, r_out, base, amp, scale, seed):
        return blob(WX, WZ, cx, cz, r_in, r_out) * (base + amp * (fbm(X / scale, Z / scale, 4, seed) * .5 + .5) ** 1.3)
    land_hills = (hills(10, 395, 70, 230, 6, 11, 80, 12) + hills(320, 380, 60, 210, 4, 8, 70, 14)
                  + hills(60, 230, 30, 130, 2, 6, 55, 16) + hills(-380, -170, 40, 150, 2, 7, 60, 18) + hills(420, 60, 40, 140, 2, 6, 60, 20))
    # The steppe's mesas: flat tops at 7 and 13 m over the dry plain, in short steep cliffs.
    steppe = blob(WX, WZ, 385, -275, 95, 215)
    t = fbm(X / 115.0, Z / 115.0, 4, 18) * .5 + .5
    mesas = steppe * (7 * sstep(.53, .555, t) + 6 * sstep(.645, .67, t))
    # The marsh: low and flat with hummocks.
    marsh = blob(WX, WZ, MARSH_C[0], MARSH_C[1], 70, 200)
    h = lowland + mountains + land_hills + mesas
    h = h * (1 - marsh * .85) + marsh * (.75 + .45 * fbm(X / 22.0, Z / 22.0, 3, 21))
    # Tors: knolls of rock.
    for k, (tx, tz, th) in enumerate(TORS):
        d = np.hypot(X - tx, Z - tz) * (1 + .3 * fbm(X / 12.0, Z / 12.0, 2, 300 + k))
        h = h + th * (1 - sstep(4, 22, d)) ** 1.6
    # Scarps: the up side raised in a short face.
    for k, sc in enumerate(SCARPS):
        line = smooth_line(sc["pts"], 2.0, 2)
        d, along = polyline_field(X, Z, line, 120)
        # Which side: the up side is the one the scarp's normal points to.
        ux, uz = sc["up"]
        nearest = np.full(X.shape, 0.0)
        ax = np.array([q[0] for q in line]); az = np.array([q[1] for q in line])
        side = np.zeros(X.shape)
        for (x0, z0), (x1, z1) in zip(line[:-1], line[1:]):
            dx, dz = x1 - x0, z1 - z0
            m = d < 120
            cross = (dx * (Z - z0) - dz * (X - x0))
            side = np.where(m & (side == 0), np.sign(cross), side)
        # Fade out past the scarp's ends, so it dies into the land.
        L = float(np.sum(np.hypot(np.diff(ax), np.diff(az))))
        ends = sstep(0, 25, along) * sstep(0, 25, L - along)
        face = sstep(-1.5, 1.5, side * np.minimum(d, 60) * np.sign(ux * 0 + 1))
        up = (1 - sstep(60, 110, d)) * ends
        h = h + sc["rise"] * face * up
    # The world's rim rises into wooded hills (the wildwood stands beyond it).
    edge = np.minimum(np.minimum(X - LOW, LOW + SPAN - X), np.minimum(Z - LOW, LOW + SPAN - Z))
    h = h + (1 - sstep(0, 45, edge)) * (5 + 8 * (fbm(X / 40.0, Z / 40.0, 3, 22) * .5 + .5))
    h = box_blur(h, 1)
    # The land eases down to the vale's own ground, level at its edge.
    h = h * sstep(0, 55, out_vale)
    h = np.where(out_vale <= 0, 0.0, h)

    # ---- Levelled ground: the tarn's cirque, the hamlets' sites, the ruins'.
    def level_site(cx, cz, r, blend, target=None):
        nonlocal h
        d = np.hypot(X - cx, Z - cz) * (1 + .18 * fbm(X / 25.0, Z / 25.0, 2, int(cx * 7 + cz)))
        y = float(np.median(h[d < r])) if target is None else target
        w = 1 - sstep(r, r + blend, d)
        h = h * (1 - w) + y * w
        return y

    t_lake = MOUNTAIN_LAKE
    level_site(t_lake["x"], t_lake["z"], t_lake["shelf"], 12.0, t_lake["level"] + 1.3)
    for site in HAMLETS:
        site["y"] = round(level_site(site["x"], site["z"], site["r"], 26.0), 2)
    for ruin in RUINS:
        ruin["y"] = round(level_site(ruin["x"], ruin["z"], 7.0, 9.0), 2)
        ruin["yaw"] = float(rng.integers(0, 4) * 90 + rng.uniform(-12, 12))

    # ---- Paths: levelled along gently graded profiles, kept clear on either side.
    path_flag = np.zeros(h.shape, bool)
    path_clear = np.zeros(h.shape, bool)
    paths_out = []
    for p in PATHS:
        line = smooth_line(p["pts"], 2.0, 3)
        lx = np.array([q[0] for q in line]); lz = np.array([q[1] for q in line])
        prof = H.sample(h, lx, lz)
        for _ in range(5):
            prof = np.convolve(np.pad(prof, 6, mode="edge"), np.ones(13) / 13, mode="valid")
        # No steeper than 1 in 4 (so it is walked up), easing both ways along it.
        for _ in range(3):
            for i in range(1, len(prof)):
                prof[i] = np.clip(prof[i], prof[i - 1] - .5, prof[i - 1] + .5)
            for i in range(len(prof) - 2, -1, -1):
                prof[i] = np.clip(prof[i], prof[i + 1] - .5, prof[i + 1] + .5)
        d, along = polyline_field(X, Z, line, 10.0)
        near = d < 10.0
        idx = np.clip(np.round(along[near] / 2.0).astype(int), 0, len(prof) - 1)
        target = prof[idx]
        w = 1 - sstep(1.7, 7.5, d[near])
        h[near] = h[near] * (1 - w) + target * w
        path_flag |= d < 1.5
        path_clear |= d < 3.4
        paths_out.append(dict(id=p["id"], points=[round(float(v), 2) for a, b, c in zip(lx[::2], lz[::2], prof[::2]) for v in (a, b, c)]))

    # ---- Water.
    water = np.full(h.shape, np.nan)  # the surface's height where there is water
    lakes_out, rivers_out, falls_out = [], [], []

    def lake(cx, cz, r_in, r_out, level, depth, wseed, warp=.35, id=None):
        nonlocal h
        d = np.hypot(X - cx, Z - cz) * (1 + warp * fbm(X / max(12.0, r_out * .8), Z / max(12.0, r_out * .8), 3, wseed))
        inside = d < r_out + 1
        # A shelving beach (one in eight) from a hand over the water at the rim down into the bowl, so the water meets the
        # land along a smooth line rather than a step.
        bed = level + .15 - .12 * np.clip(r_out + 1 - d, 0, 6) - depth * sstep(r_out - 2, r_in * .4, d)
        h = np.where(inside, np.where(d > r_out - 3, bed, np.minimum(h, bed)), h)
        # A shore round it never lower than the water, rising gently onto the land.
        lip = (d >= r_out + 1) & (d < r_out + 9)
        h = np.where(lip, np.maximum(h, level + .15 + (d - r_out - 1) * .06), h)
        wet = inside & (h < level + .35)
        water[wet] = level
        if id:
            lakes_out.append(dict(id=id, x=cx, z=cz, level=level, r=r_out))

    lake(BIG_LAKE["x"], BIG_LAKE["z"], 70, 120, BIG_LAKE["level"], 3.2, 31, .4, "mere")
    for ix, iz, ir in [(-312, -250, 12), (-262, -312, 7)]:
        isle = np.hypot(X - ix, Z - iz) * (1 + .3 * fbm(X / 8.0, Z / 8.0, 2, 33))
        bump = (1 - sstep(ir * .35, ir, isle)) * (BIG_LAKE["level"] + 1.7 + .8 * fbm(X / 9.0, Z / 9.0, 2, 34))
        h = np.maximum(h, np.where(isle < ir, bump, -99))
        water[(isle < ir) & (h > BIG_LAKE["level"] + .35)] = np.nan
    lake(t_lake["x"], t_lake["z"], t_lake["r"] * .6, t_lake["r"], t_lake["level"], 2.4, 35, .25, "tarn")
    pool_rng = np.random.default_rng(SEED + 7)
    for k in range(10):
        a = pool_rng.uniform(0, 2 * math.pi); rr = pool_rng.uniform(25, 140)
        cx, cz = MARSH_C[0] + math.cos(a) * rr, MARSH_C[1] + math.sin(a) * rr * .75
        r = pool_rng.uniform(7, 18)
        lake(cx, cz, r * .55, r, .6, 1.0, 40 + k, .55, None)
    lake(130.0, -300.0, 14, 26, .6, 1.4, 49, .45, "fen")
    # Dew ponds in the meadows, to drink from out there.
    for k, (px, pz, pr) in enumerate([(-95, 40, 6), (120, 15, 7), (30, 160, 6), (-70, -170, 7), (330, 230, 6), (-420, 330, 6)]):
        ground = float(H.sample(h, np.array([px]), np.array([pz]))[0])
        lake(px, pz, pr * .5, pr, ground - .25, .8, 70 + k, .4, None)

    def river(spec):
        nonlocal h
        way = spec["pts"]
        line = smooth_line([(q[0], q[1]) for q in way], 2.0, 3)
        lx = np.array([q[0] for q in line]); lz = np.array([q[1] for q in line])
        n = len(line)
        cum = np.concatenate([[0], np.cumsum(np.hypot(np.diff(lx), np.diff(lz)))])
        # Each waypoint's place along the smoothed line, and the level there (above and below a fall).
        at = [float(cum[int(np.argmin(np.hypot(lx - q[0], lz - q[1])))]) for q in way]
        at[0], at[-1] = 0.0, float(cum[-1])
        top = [q[2] for q in way]
        bottom = [q[3] if len(q) > 3 else q[2] for q in way]
        level = np.zeros(n)
        for i in range(n):
            s_ = cum[i]
            k = max(0, min(len(way) - 2, int(np.searchsorted(at, s_, side="right")) - 1))
            if s_ >= at[k + 1]:
                level[i] = bottom[k + 1]
            else:
                f = (s_ - at[k]) / max(1e-6, at[k + 1] - at[k])
                level[i] = bottom[k] + (top[k + 1] - bottom[k]) * f
        hw = spec["width"] * .5
        d, along = polyline_field(X, Z, line, hw + 40)
        reach = d < hw + 40
        idx = np.clip(np.searchsorted(cum, along[reach]) , 0, n - 1)
        lev = level[idx]
        dd = d[reach]
        hr = h[reach]
        bed = lev - .3 - 1.0 * (1 - (dd / hw).clip(0, 1) ** 2)
        # The banks: from the bed at the channel's side up a sloping bank to a hand over the water a metre and a bit out,
        # then the valley's sides climbing at about 30°, so the river runs in its own little valley through any land; where
        # the land is lower than the water, a bank tapering into it.
        rim = hw + 1.2
        bank = lev - .3 + (dd - hw).clip(0, 1.2) / 1.2 * .55
        valley = lev + .25 + (dd - rim).clip(0) * .58
        hr = np.where(dd < hw, np.minimum(hr, bed), np.where(dd < rim, bank, np.minimum(hr, valley)))
        levee = lev + .22 - (dd - rim - 3.0).clip(0) * .45
        hr = np.where(dd >= rim, np.maximum(hr, levee), hr)
        h[reach] = hr
        wet_local = dd < hw + .8
        wet = np.zeros(h.shape, bool); wet[reach] = wet_local
        cur = water[wet]
        water[wet] = np.where(np.isnan(cur), lev[wet_local], np.maximum(cur, lev[wet_local]))
        rivers_out.append(dict(id=spec["id"], width=spec["width"], points=[round(float(v), 2) for a, b, c in zip(lx[::2], lz[::2], level[::2]) for v in (a, b, c)]))
        for i in range(1, n):
            if level[i - 1] - level[i] > 1.5:
                dx, dzv = lx[min(i + 1, n - 1)] - lx[max(i - 2, 0)], lz[min(i + 1, n - 1)] - lz[max(i - 2, 0)]
                L = math.hypot(dx, dzv) or 1
                falls_out.append(dict(river=spec["id"], x=round(float((lx[i - 1] + lx[i]) * .5), 2), z=round(float((lz[i - 1] + lz[i]) * .5), 2),
                                      top=round(float(level[i - 1]), 2), bottom=round(float(level[i]), 2), dirx=round(dx / L, 3), dirz=round(dzv / L, 3), width=spec["width"]))
        return line, level

    river_lines = [river(r) for r in RIVERS]

    # The mesa spring: on a high mesa's top near its edge, a pool, a short run to the edge, a fall into a pool on the plain.
    best = None
    for gx in np.arange(300, 480, 6.0):
        for gz in np.arange(-430, -150, 6.0):
            top = float(H.sample(h, np.array([gx]), np.array([gz]))[0])
            if top < 8.0 or top > 19.0:
                continue
            for a in range(0, 360, 20):
                dx, dz = math.cos(math.radians(a)), math.sin(math.radians(a))
                ks = np.arange(1, 22)
                hs = H.sample(h, gx + dx * ks, gz + dz * ks)
                drop = np.nonzero(hs < top - 5.0)[0]
                if not len(drop):
                    continue
                k = int(ks[drop[0]])
                foot = float(hs[min(drop[0] + 3, len(hs) - 1)])
                flat_before = np.all(np.abs(hs[:max(1, k - 3)] - top) < .6)
                score = (top - foot) - abs(k - 9) * .3
                if flat_before and 7 <= k <= 14 and (best is None or score > best[0]):
                    best = (score, gx, gz, dx, dz, k, top, foot)
    if best:
        _, sx, sz, dx, dz, k, top, foot = best
        lake(sx, sz, 2.5, 4.5, top - .25, .8, 61, .2, None)
        lip = (sx + dx * (k - 1.5), sz + dz * (k - 1.5))
        run = smooth_line([(sx, sz), lip], 1.0, 0)
        d, _ = polyline_field(X, Z, run, 6)
        m = d < 1.4
        h[m] = np.minimum(h[m], top - .6)
        water[m] = top - .25
        fx, fz = sx + dx * (k + 5), sz + dz * (k + 5)
        below = float(H.sample(h, np.array([fx]), np.array([fz]))[0])
        lake(fx, fz, 3, 6.5, below - .2, 1.1, 62, .25, "oasis")
        falls_out.append(dict(river="mesa", x=round(lip[0] + dx * 1.2, 2), z=round(lip[1] + dz * 1.2, 2), top=round(top - .25, 2),
                              bottom=round(below - .2, 2), dirx=round(dx, 3), dirz=round(dz, 3), width=2.6))

    # Bridges where a path crosses a river.
    bridges = []
    for p in paths_out:
        pts = [(p["points"][i], p["points"][i + 1]) for i in range(0, len(p["points"]), 3)]
        for (line, level), spec in zip(river_lines, RIVERS):
            lx = np.array([q[0] for q in line]); lz = np.array([q[1] for q in line])
            for (ax, az), (bx, bz) in zip(pts[:-1], pts[1:]):
                mid = ((ax + bx) * .5, (az + bz) * .5)
                k = int(np.argmin(np.hypot(lx - mid[0], lz - mid[1])))
                if math.hypot(lx[k] - mid[0], lz[k] - mid[1]) < 2.5 and not any(math.hypot(b["x"] - lx[k], b["z"] - lz[k]) < 12 for b in bridges):
                    yaw = math.degrees(math.atan2(bx - ax, bz - az))
                    bridges.append(dict(x=round(float(lx[k]), 2), z=round(float(lz[k]), 2), y=round(float(level[k]) + .9, 2), yaw=round(yaw, 1),
                                        length=round(spec["width"] + 4.0, 1), path=p["id"], river=spec["id"]))

    # ---- Biomes (2 m): each region's fit at every point, the best fit wins; then height and steepness.
    C = Grid(C_RES, 2.0)
    cx, cz = C.X, C.Z
    cwx, cwz = WX[::2, ::2], WZ[::2, ::2]
    hc = h[::2, ::2]
    gz_, gx_ = np.gradient(h, 1.0)
    sc = np.hypot(gx_, gz_)[::2, ::2]
    jit = .18 * fbm(cx / 45.0, cz / 45.0, 3, 77)
    fit = np.zeros((11,) + cx.shape)
    fit[MEADOW] = .45 + jit * .5
    woods = fbm(cx / 130.0, cz / 130.0, 4, 78) * .5 + .5
    fit[FOREST] = np.maximum.reduce([blob(cwx, cwz, 340, 120, 70, 210), blob(cwx, cwz, -400, -110, 40, 150), blob(cwx, cwz, -70, -335, 50, 160),
                                     sstep(.5, .62, woods) * .95]) + jit
    fit[AUTUMN] = blob(cwx, cwz, 300, 365, 70, 200) * 1.05 + jit
    fit[PINE] = np.maximum(blob(cwx, cwz, 0, 405, 60, 200), mtn[::2, ::2] * .95) + jit
    fit[HILLS] = blob(cwx, cwz, 60, 230, 30, 130) * .8 + blob(cwx, cwz, 420, 60, 40, 140) * .8 + jit
    fit[STEPPE] = steppe[::2, ::2] * 1.2 + jit
    fit[MARSH] = marsh[::2, ::2] * 1.15 + jit
    biome = np.argmax(fit, axis=0).astype(np.uint8)
    water_c = water[::2, ::2]
    has_water = ~np.isnan(water_c) & (hc < np.nan_to_num(water_c, nan=-99) + .35)
    mere_water = has_water & (np.hypot(cx - BIG_LAKE["x"], cz - BIG_LAKE["z"]) < 160)
    near_mere = box_blur(mere_water.astype(float), 7) > .01
    biome[near_mere & ~has_water & (hc < BIG_LAKE["level"] + 2.2)] = LAKESHORE
    biome[(hc > 22) & (sc > .5)] = ROCK
    biome[sc > .95] = ROCK
    tor_rock = np.zeros(cx.shape, bool)
    for tx, tz, th in TORS:
        tor_rock |= (np.hypot(cx - tx, cz - tz) < 9) & (sc > .35)
    biome[tor_rock] = ROCK
    biome[hc > 38] = SNOW
    biome[outside_vale(cx, cz) <= 0] = VALE_B

    # ---- Flags (2 m).
    flags = np.zeros(cx.shape, np.uint8)
    flags[path_flag[::2, ::2]] |= F_PATH
    flags[path_clear[::2, ::2]] |= F_CLEAR
    flags[has_water] |= F_WATER | F_CLEAR
    flags[sc > .95] |= F_CLIFF
    shore = (box_blur(has_water.astype(float), 2) > 0) & ~has_water
    flags[shore] |= F_SHORE
    for site in HAMLETS:
        d = np.hypot(cx - site["x"], cz - site["z"])
        flags[d < site["r"] + 10] |= F_SETTLE
        flags[d < site["r"] * .8] |= F_CLEAR
    for ruin in RUINS:
        flags[np.hypot(cx - ruin["x"], cz - ruin["z"]) < 9] |= F_RUIN | F_CLEAR
    for f in falls_out:
        flags[np.hypot(cx - f["x"], cz - f["z"]) < 8] |= F_CLEAR
    for b in bridges:
        flags[np.hypot(cx - b["x"], cz - b["z"]) < b["length"] * .5 + 2.5] |= F_BRIDGE | F_CLEAR

    water_c = np.where(has_water, water_c, np.nan)
    return h, biome, water_c, flags, dict(version=VERSION, hamlets=HAMLETS, ruins=RUINS, falls=falls_out, rivers=rivers_out, lakes=lakes_out,
                                          paths=paths_out, bridges=bridges, biomes=BIOME_NAMES, tors=[dict(x=a, z=b, h=c) for a, b, c in TORS])


def write(h, biome, water, flags, places):
    os.makedirs(os.path.dirname(OUT_BYTES), exist_ok=True)
    hq = np.clip(np.round((h + 20.0) * 100.0), 0, 65535).astype("<u2")
    wq = np.where(np.isnan(water), 0, np.clip(np.round((water + 20.0) * 100.0), 1, 65535)).astype("<u2")
    with open(OUT_BYTES, "wb") as f:
        f.write(b"CQWL")
        f.write(struct.pack("<iffiifif", VERSION, LOW, LOW, H_RES, 0, 1.0, C_RES, 2.0))
        f.write(hq.tobytes())
        f.write(biome.astype(np.uint8).tobytes())
        f.write(wq.tobytes())
        f.write(flags.astype(np.uint8).tobytes())
    with open(OUT_JSON, "w") as f:
        json.dump(places, f, indent=1)


BIOME_COLOURS = {MEADOW: (122, 168, 84), FOREST: (64, 120, 58), PINE: (52, 98, 70), AUTUMN: (196, 128, 52), LAKESHORE: (150, 170, 100),
                 MARSH: (92, 112, 70), STEPPE: (196, 172, 104), ROCK: (128, 122, 114), SNOW: (236, 238, 242), HILLS: (140, 172, 88), VALE_B: (110, 170, 90)}


def preview(h, biome, water, flags, places):
    os.makedirs(os.path.dirname(OUT_PNG), exist_ok=True)
    gz, gx = np.gradient(h, 1.0)
    # Light from the north-west, high.
    lx, ly, lz = -.5, .75, .45
    n = np.dstack([-gx, np.ones_like(h), -gz])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    shade = np.clip(n[..., 0] * lx + n[..., 1] * ly + n[..., 2] * lz, 0, 1) * .75 + .35
    big = lambda a: np.repeat(np.repeat(a, 2, 0), 2, 1)[:H_RES, :H_RES]
    b = big(biome)
    col = np.zeros(h.shape + (3,))
    for k, c in BIOME_COLOURS.items():
        col[b == k] = c
    col *= shade[..., None]
    w = big(np.nan_to_num(water, nan=-99))
    wet = w > -90
    depth = np.clip(w - h, 0, 3)
    col[wet] = (np.array([70, 150, 190]) * (1 - depth[wet, None] / 4) + np.array([30, 80, 130]) * (depth[wet, None] / 4))
    fl = big(flags)
    col[(fl & F_PATH) > 0] = (180, 150, 105)
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)[::-1])  # north up
    from PIL import ImageDraw
    d = ImageDraw.Draw(img)
    P = lambda x, z: (x - LOW, SPAN - (z - LOW))
    for s in places["hamlets"]:
        x, y = P(s["x"], s["z"]); d.ellipse([x - 9, y - 9, x + 9, y + 9], outline=(255, 240, 200), width=3); d.text((x + 11, y - 6), s["id"], fill=(255, 255, 255))
    for s in places["ruins"]:
        x, y = P(s["x"], s["z"]); d.rectangle([x - 4, y - 4, x + 4, y + 4], outline=(90, 40, 40), width=2)
    for s in places["falls"]:
        x, y = P(s["x"], s["z"]); d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=(255, 255, 255))
    for s in places["bridges"]:
        x, y = P(s["x"], s["z"]); d.rectangle([x - 3, y - 3, x + 3, y + 3], fill=(120, 70, 30))
    x0, y0 = P(VALE[0], VALE[3]); x1, y1 = P(VALE[2], VALE[1])
    d.rectangle([x0, y0, x1, y1], outline=(255, 255, 255), width=2)
    img.save(OUT_PNG)


OUT_MAP = "Assets/CozyQuest/Textures/UI/Wide lands map.png"
MAP_COLOURS = {MEADOW: (168, 190, 120), FOREST: (112, 150, 92), PINE: (98, 132, 104), AUTUMN: (206, 160, 98), LAKESHORE: (178, 194, 136),
               MARSH: (138, 150, 108), STEPPE: (214, 196, 146), ROCK: (166, 158, 146), SNOW: (238, 236, 232), HILLS: (176, 186, 120), VALE_B: (160, 196, 118)}


def map_image(h, biome, water, flags, places, size=1024):
    """The map the wanderer reads (M, then a click: the whole lands): a painted map in soft colours on paper, the hills
    shaded from the north-west, water in blue with a darker rim, the paths in brown, woods dotted. North up."""
    step = (H_RES - 1) / size
    idx = (np.arange(size) * step + step * .5).astype(int)
    hh = h[np.ix_(idx, idx)]
    gz, gx = np.gradient(hh, step)
    shade = np.clip(.62 + (-gx * -.6 + -gz * .55) * .9 / np.sqrt(1 + gx * gx + gz * gz), .45, 1.12)
    cidx = np.clip(idx // 2, 0, C_RES - 1)
    b = biome[np.ix_(cidx, cidx)]
    col = np.zeros((size, size, 3))
    for k, c in MAP_COLOURS.items():
        col[b == k] = c
    # Woods as a soft dotted texture of darker green.
    rng = np.random.default_rng(7)
    dots = rng.random((size, size)) < .09
    woods = np.isin(b, [FOREST, PINE, AUTUMN])
    col[dots & woods] *= .82
    col *= shade[..., None]
    w = water[np.ix_(cidx, cidx)]
    wet = ~np.isnan(w)
    depth = np.clip(np.nan_to_num(w, nan=0) - hh, 0, 3)
    col[wet] = (np.array([120, 172, 196]) * (1 - depth[wet, None] / 5) + np.array([78, 128, 168]) * (depth[wet, None] / 5))
    rim = (box_blur(wet.astype(float), 1) > .05) & ~wet
    col[rim] = col[rim] * .7 + np.array([70, 110, 140]) * .3
    fl = flags[np.ix_(cidx, cidx)]
    path = (fl & F_PATH) > 0
    col[path] = np.array([150, 116, 78])
    # The vale, warm and bright; the edge of the paper.
    vx0, vz0, vx1, vz1 = [int((v - LOW) / SPAN * size) for v in VALE]
    paper = np.array([238, 226, 196])
    col = col * .86 + paper * .14
    ys, xs = np.mgrid[0:size, 0:size]
    edge = np.minimum(np.minimum(xs, size - 1 - xs), np.minimum(ys, size - 1 - ys))
    fade = np.clip(edge / 28.0, 0, 1)[..., None]
    col = col * fade + paper * (1 - fade)
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)[::-1])
    os.makedirs(os.path.dirname(OUT_MAP), exist_ok=True)
    img.save(OUT_MAP)


if __name__ == "__main__":
    h, biome, water, flags, places = build()
    write(h, biome, water, flags, places)
    preview(h, biome, water, flags, places)
    map_image(h, biome, water, flags, places)
    print("heights %.1f..%.1f m; water cells %d; hamlets %d; ruins %d; falls %d; bridges %d" % (
        h.min(), h.max(), int((~np.isnan(water)).sum()), len(places["hamlets"]), len(places["ruins"]), len(places["falls"]), len(places["bridges"])))
    for f in places["falls"]:
        print("fall", f["river"], f["x"], f["z"], f["top"], "->", f["bottom"])
    for hm in places["hamlets"]:
        print("hamlet", hm["id"], hm["y"])
    # Paths must keep out of the water (but where a bridge takes them over).
    for p in places["paths"]:
        pts = p["points"]
        wet = []
        for i in range(0, len(pts), 3):
            x, z = pts[i], pts[i + 1]
            ci, ck = int(round((x - LOW) / 2)), int(round((z - LOW) / 2))
            if not np.isnan(water[ck, ci]) and not any(math.hypot(b["x"] - x, b["z"] - z) < b["length"] * .5 + 2 for b in places["bridges"]):
                wet.append((round(x), round(z)))
        if wet:
            print("PATH IN WATER", p["id"], len(wet), wet[:6])
