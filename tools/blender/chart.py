"""The Hub's chart: the islands as built, drawn as an old ink chart for the minimap you see while rowing (ChartMap).

Baked from the same fields hub_drawn.py grows the islands from, so the chart is the islands' true shape: pale parchment
land with an inked coast, hachures along the shore, ripple rings in the water round it (broken, as if drawn by hand),
the worn ways dotted in brown ink, ruins cross-hatched, the hut, the lantern's dais, the jetties' planks, trees as
little inked crowns, rocks, reeds. Two images:
- <name>.png: the art (RGBA; the water itself is left clear: the chart's shader draws it, so it runs on past the art);
- <name>_ids.png: per pixel, R = which island this is (1, 2, ...: the land and the water within RING of its shore, so its
  ripples are revealed with it), G = how far from that island's shore (0..FAR m, 0 on land): ChartMap reads it to know
  when you've come close enough to have found an island.
Returns the chart's frame and its islands for the_hub.spots.json."""
import math
import struct
import zlib

import numpy as np

PX = 6.0     # pixels per metre
RING = 12.0  # how far out an island's water (its ripple rings) belongs to it
FAR = 25.0   # the ids' distance channel saturates here

INK = np.array([0.11, 0.09, 0.075])
SEPIA = np.array([0.33, 0.23, 0.15])
PARCHMENT = np.array([0.80, 0.74, 0.60])
SHINGLE = np.array([0.68, 0.64, 0.55])
STONE = np.array([0.55, 0.54, 0.51])
PAVING = np.array([0.67, 0.63, 0.55])
WOOD = np.array([0.47, 0.35, 0.23])
LEAF = np.array([0.30, 0.34, 0.25])
RIPPLE = np.array([0.74, 0.72, 0.64])


def write_png(path, pixels):
    """pixels: H x W x C uint8 (C 3 or 4), row 0 at the top."""
    h, w, c = pixels.shape
    raw = b"".join(b"\x00" + pixels[y].tobytes() for y in range(h))

    def chunk(kind, data):
        body = kind + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6 if c == 4 else 2, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(raw, 9)))
        f.write(chunk(b"IEND", b""))


def smooth(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0, 1)
    return t * t * (3 - 2 * t)


class Canvas:
    def __init__(self, e0, n0, e1, n1):
        self.e0, self.n0, self.e1, self.n1 = e0, n0, e1, n1
        self.w = int(round((e1 - e0) * PX))
        self.h = int(round((n1 - n0) * PX))
        xs = e0 + (np.arange(self.w) + 0.5) / PX
        ys = n1 - (np.arange(self.h) + 0.5) / PX
        self.E, self.N = np.meshgrid(xs, ys)
        self.rgb = np.zeros((self.h, self.w, 3))
        self.a = np.zeros((self.h, self.w))

    def over(self, colour, alpha, where=None):
        """Lays colour over what's drawn, by alpha (an array the canvas's size, or a window's: where = (rows, cols))."""
        if where is None:
            rgb, a = self.rgb, self.a
        else:
            rgb, a = self.rgb[where], self.a[where]
        alpha = np.clip(alpha, 0, 1)
        col = np.asarray(colour, float)
        rgb[...] = rgb * (1 - alpha[..., None]) + col * alpha[..., None]
        a[...] = a + alpha * (1 - a)

    def window(self, e, n, r):
        """The pixels within r of (e, n): (where, E, N) or None."""
        x0 = max(0, int((e - r - self.e0) * PX))
        x1 = min(self.w, int((e + r - self.e0) * PX) + 2)
        y0 = max(0, int((self.n1 - (n + r)) * PX))
        y1 = min(self.h, int((self.n1 - (n - r)) * PX) + 2)
        if x0 >= x1 or y0 >= y1:
            return None
        where = (slice(y0, y1), slice(x0, x1))
        return where, self.E[where], self.N[where]


def line_mask(E, N, points, half, soft=0.08):
    """How much of a line of half-width `half` (m) covers each point, and how far along it each point is."""
    best = np.full(np.shape(E), np.inf)
    at = np.zeros(np.shape(E))
    run = 0.0
    for (a0, b0), (a1, b1) in zip(points, points[1:]):
        de, dn = a1 - a0, b1 - b0
        L = math.hypot(de, dn) or 1e-9
        t = np.clip(((E - a0) * de + (N - b0) * dn) / (L * L), 0, 1)
        d = np.hypot(E - a0 - t * de, N - b0 - t * dn)
        closer = d < best
        best = np.where(closer, d, best)
        at = np.where(closer, run + t * L, at)
        run += L
    return smooth(half + soft, half - soft, best), at


def box_mask(E, N, e, n, w, h, yaw=0.0, soft=0.08):
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    u = (E - e) * c - (N - n) * s
    v = (E - e) * s + (N - n) * c
    q = np.maximum(np.abs(u) - w / 2, np.abs(v) - h / 2)
    return q, u, v


def bake(isles, names, places, marks_per_isle, lines_per_isle, runs, growth, out_png, out_ids):
    """isles: hub_drawn Islands; names: what the chart calls each; places: their kinds; runs: (start, end, width) of
    every jetty and landing stage; growth: (model, e, n, scale) of every growing thing and rock."""
    e0 = math.floor(min(i.box[0] for i in isles))
    e1 = math.ceil(max(i.box[1] for i in isles))
    n0 = math.floor(min(i.box[2] for i in isles))
    n1 = math.ceil(max(i.box[3] for i in isles))
    cv = Canvas(e0, n0, e1, n1)
    E, N = cv.E, cv.N
    rng = np.random.default_rng(31)
    grain = rng.random(E.shape)

    # Each island's fields over its own part of the chart (its box and a margin: with twenty islands, every one over the
    # whole chart was too much, 2026-12-03): its shore distance (d), its squares (sq), its stairs. D, ID: the nearest.
    D = np.full(E.shape, 99.0)
    ID = np.zeros(E.shape, int)
    fields = []
    for k, isle in enumerate(isles):
        b = isle.box
        win = cv.window((b[0] + b[1]) / 2, (b[2] + b[3]) / 2, max(b[1] - b[0], b[3] - b[2]) / 2 + 6)
        if win is None:
            continue
        where, We, Wn = win
        d, u, sq, stair = isle.fields(We, Wn)
        closer = d < D[where]
        D[where] = np.where(closer, d, D[where])
        ID[where] = np.where(closer, k, ID[where])
        fields.append((where, We, Wn, sq, stair))

    def wobble(scale, seed):
        r = np.random.default_rng(seed)
        out = np.zeros(E.shape)
        for wl in (scale, scale * 0.47, scale * 0.21):
            p1, p2 = r.uniform(0, 6.28, 2)
            k = 2 * math.pi / wl
            out += np.sin(E * k * 0.83 + N * k * 0.56 + p1) * np.sin(N * k * 0.91 - E * k * 0.42 + p2)
        return out / 3

    stain = wobble(14.0, 5)
    hand = wobble(3.5, 9)  # (lines drawn by hand: they wander a hair, and break here and there)

    # ---- The water round each island: ripple rings out from its shore, fainter as they go, broken by the hand.
    for dist, alpha, width in ((1.5, 0.72, 0.15), (3.2, 0.52, 0.13), (5.6, 0.36, 0.12), (8.8, 0.22, 0.11)):
        dd = D + hand * 0.25
        ring = smooth(width + 0.07, width - 0.07, np.abs(dd - dist))
        broken = smooth(0.55, 0.75, wobble(6.0, int(dist * 10)) * 0.5 + 0.5 + 0.35)
        cv.over(RIPPLE, ring * alpha * broken)
    # A wash of shallow water just off the shore.
    cv.over(RIPPLE, smooth(1.2, 0.0, D) * (D > 0) * 0.10)

    # ---- The land: parchment (bare rock for a rocky isle), stained, grained; shingle at its edge.
    rocky = np.array([isles[k].rocky for k in range(len(isles))])[ID]
    land = smooth(0.12, -0.12, D)
    base = np.where(rocky[..., None], STONE, PARCHMENT) * (0.94 + 0.06 * stain[..., None]) * (0.95 + 0.05 * grain[..., None])
    cv.over(base, land)
    shore_band = smooth(-1.4, -0.6, D) * land
    cv.over(np.where(rocky[..., None], STONE * 0.85, SHINGLE), shore_band * 0.8)
    # Stipple on the shingle and on bare rock.
    dots = (grain > 0.93) * (shore_band + rocky * land * 0.6)
    cv.over(INK, dots * 0.45)
    # Hachures inside the coast: short strokes running down to the water, fading inland.
    hatch = smooth(0.30, 0.12, np.abs(((E * 0.71 + N * 0.71) * 1.6) % 1.0 - 0.5))
    cv.over(INK, hatch * smooth(-3.4, -1.0, D) * land * 0.22)

    # ---- The raised squares: paved, a double ring round them, and their steps hatched across.
    for (where, We, Wn, sq, stair) in fields:
        if not (np.any(sq < 0.5) or np.any(stair)):
            continue
        paved = smooth(0.1, -0.1, sq)
        cv.over(PAVING * (0.95 + 0.05 * grain[where][..., None]), paved, where)
        flags = smooth(0.30, 0.22, np.abs((We * 0.7) % 1.0 - 0.5)) + smooth(0.30, 0.22, np.abs((Wn * 0.7) % 1.0 - 0.5))
        cv.over(INK, np.clip(flags, 0, 1) * paved * 0.12, where)
        cv.over(INK, smooth(0.16, 0.06, np.abs(sq)) * 0.9, where)
        cv.over(INK, smooth(0.10, 0.03, np.abs(sq + 0.55)) * 0.5, where)
        treads = smooth(0.32, 0.18, np.abs(((We + Wn) * 2.2) % 1.0 - 0.5))
        cv.over(PAVING, stair * 1.0, where)
        cv.over(INK, stair * treads * 0.6, where)

    # ---- The coast itself: a firm inked line, and a fainter one just off it.
    coast = D + hand * 0.08
    cv.over(INK, smooth(0.16, 0.05, np.abs(coast)) * 0.95)
    cv.over(INK, smooth(0.08, 0.02, np.abs(coast - 0.55)) * 0.35)

    # ---- The ways: dotted in brown ink.
    for lines in lines_per_isle:
        for line in lines:
            lo = (min(p[0] for p in line) - 1, min(p[1] for p in line) - 1, max(p[0] for p in line) + 1, max(p[1] for p in line) + 1)
            win = cv.window((lo[0] + lo[2]) / 2, (lo[1] + lo[3]) / 2, max(lo[2] - lo[0], lo[3] - lo[1]) / 2 + 1)
            if win is None:
                continue
            where, We, Wn = win
            m, at = line_mask(We, Wn, line, 0.22, 0.07)
            dash = smooth(0.62, 0.48, (at / 1.1) % 1.0)
            cv.over(SEPIA, m * dash * 0.85, where)

    # ---- Jetties and landing stages: planks between two inked edges.
    for (a, b, width) in runs:
        L = math.dist(a, b)
        if L < 0.1:
            continue
        de, dn = (b[0] - a[0]) / L, (b[1] - a[1]) / L
        b2 = (b[0] + de * 3.2, b[1] + dn * 3.2)  # (the stage at its end)
        win = cv.window((a[0] + b2[0]) / 2, (a[1] + b2[1]) / 2, L / 2 + 6)
        if win is None:
            continue
        where, We, Wn = win
        m, at = line_mask(We, Wn, [a, b2], width / 2, 0.06)
        cv.over(WOOD, m, where)
        cv.over(INK, m * smooth(0.30, 0.16, np.abs((at / 0.55) % 1.0 - 0.5)) * 0.55, where)
        edge, _ = line_mask(We, Wn, [a, b2], width / 2 + 0.05, 0.05)
        cv.over(INK, np.clip(edge - m, 0, 1) * 0.9, where)

    # ---- What grows and the rocks.
    for (model, e, n, s) in growth:
        if model in ("grass", "poppies", "asphodel", "fern", "pebbles", "stones"):
            continue
        r = {"willow": 1.9, "cypress": 0.9, "dead": 1.0, "stump": 0.45, "bush": 0.65, "reeds": 0.5, "lilies": 0.45}.get(model, 0.7) * s
        win = cv.window(e, n, r + 0.6)
        if win is None:
            continue
        where, We, Wn = win
        dd = np.hypot(We - e, Wn - n)
        ang = np.arctan2(Wn - n, We - e)
        if model == "willow" or model == "cypress":
            scallop = r * (1 + 0.1 * np.sin(ang * (7 if model == "willow" else 5) + e))
            body = smooth(scallop + 0.06, scallop - 0.06, dd)
            cv.over(LEAF * (1.12 if model == "willow" else 0.85), body * 0.85, where)
            cv.over(INK, smooth(0.12, 0.03, np.abs(dd - scallop)) * 0.8, where)
            cv.over(INK, smooth(0.16, 0.08, dd) * 0.8, where)  # (the trunk)
        elif model == "dead":
            arms = smooth(0.06, 0.02, np.abs(np.sin(ang * 2.5 + e)) * dd) * smooth(r, r * 0.6, dd)
            cv.over(INK, arms * 0.75, where)
        elif model == "reeds":
            ticks = smooth(0.06, 0.02, np.abs(((We - e) * 3.3) % 1.0 - 0.5) * 0.3) * smooth(r, r * 0.5, dd)
            cv.over(np.array([0.55, 0.53, 0.40]), ticks * 0.6, where)
        elif model == "lilies":
            cv.over(np.array([0.42, 0.52, 0.38]), smooth(r, r - 0.08, dd) * 0.55, where)
        elif model.startswith("rock_"):
            blob = r * (1 + 0.25 * np.sin(ang * 3 + n))
            cv.over(STONE * 0.75, smooth(blob + 0.05, blob - 0.05, dd), where)
            cv.over(INK, smooth(0.1, 0.03, np.abs(dd - blob)) * 0.85, where)
        elif model == "stump":
            cv.over(INK, smooth(r * 0.6, r * 0.6 - 0.1, dd) * 0.45, where)
        else:  # a bush: a small inked ring, a touch of green in it
            rr = r * 0.75
            cv.over(LEAF * 1.2, smooth(rr, rr - 0.08, dd) * 0.35, where)
            cv.over(INK, smooth(0.08, 0.02, np.abs(dd - rr)) * 0.55, where)

    # ---- What stands: the hut, the ruins (cross-hatched in their walls), the lantern's dais, lamps, the wreck.
    def building(e, n, w, h, solid):
        win = cv.window(e, n, max(w, h) + 1)
        if win is None:
            return
        where, We, Wn = win
        q, u, v = box_mask(We, Wn, e, n, w, h)
        inside = smooth(0.06, -0.06, q)
        cv.over(PAVING * 0.9, inside, where)
        cross = smooth(0.30, 0.16, np.abs(((u + v) * 2.0) % 1.0 - 0.5)) + smooth(0.30, 0.16, np.abs(((u - v) * 2.0) % 1.0 - 0.5))
        cv.over(INK, inside * np.clip(cross, 0, 1) * (0.6 if solid else 0.28), where)
        wall = smooth(0.16, 0.06, np.abs(q + 0.1))
        broken = 1.0 if solid else smooth(-0.2, 0.3, np.sin(u * 2.1 + v * 1.7 + e))
        cv.over(INK, wall * broken * 0.95, where)

    for marks in marks_per_isle:
        for mk in marks:
            c, e, n, label = mk["code"], mk["e"], mk["n"], mk.get("label", "").lower()
            if c == "HUT":
                building(e, n, 6.0, 5.0, True)
            elif c == "RU":
                w, h = (6.5, 9.0) if "chapel" in label else (7.0, 6.0) if "boathouse" in label else (7.5, 5.5) if "store" in label else (6.0, 5.0)
                building(e, n, w, h, False)
            elif c == "MP":
                win = cv.window(e, n, 3.5)
                if win:
                    where, We, Wn = win
                    dd = np.hypot(We - e, Wn - n)
                    cv.over(INK, smooth(0.12, 0.04, np.abs(dd - 2.4)) * 0.9, where)
                    cv.over(INK, smooth(0.10, 0.03, np.abs(dd - 1.6)) * 0.6, where)
                    cv.over(INK, smooth(0.35, 0.25, dd), where)
            elif c == "LT":
                win = cv.window(e, n, 0.6)
                if win:
                    where, We, Wn = win
                    cv.over(INK, smooth(0.28, 0.18, np.hypot(We - e, Wn - n)), where)
            elif c == "RW":
                win = cv.window(e, n, 3)
                if win:
                    where, We, Wn = win
                    q, u, v = box_mask(We, Wn, e, n, 4.0, 0.5, yaw=25)
                    cv.over(INK, smooth(0.06, -0.06, q) * 0.8, where)
            elif c == "WRK":
                win = cv.window(e, n, 3.5)
                if win:
                    where, We, Wn = win
                    q, u, v = box_mask(We, Wn, e, n, 4.6, 1.6, yaw=-35)
                    hull = np.hypot(u / 2.3, v / 0.8)
                    rib = smooth(0.12, 0.04, np.abs(hull - 1.0) * 0.8) * smooth(-0.6, 0.2, np.sin(u * 3.0))
                    cv.over(WOOD * 0.8, smooth(1.0, 0.9, hull) * 0.5, where)
                    cv.over(INK, rib * 0.9, where)

    # The ids: which island each pixel belongs to (land, and its water within RING), and how far it is from its shore.
    ids = np.zeros((cv.h, cv.w, 3), np.uint8)
    ids[..., 0] = np.where(D < RING, ID + 1, 0)
    ids[..., 1] = (np.clip(D, 0, FAR) / FAR * 255).round().astype(np.uint8)

    # Art outside any island's reach stays clear (the shader's water shows there).
    keep = (D < RING + 1)
    alpha = cv.a * keep
    art = np.concatenate([np.clip(cv.rgb, 0, 1), alpha[..., None]], axis=2)
    write_png(out_png, (art * 255).round().astype(np.uint8))
    write_png(out_ids, ids)

    islands = []
    for k, isle in enumerate(isles):
        mine = (ID == k) & (D < 0)
        if not mine.any():
            continue
        ce, cn = float(E[mine].mean()), float(N[mine].mean())
        r = float(np.sqrt(((E[mine] - ce) ** 2 + (N[mine] - cn) ** 2).max()))
        islands.append(dict(id=k + 1, name=names[k], place=places[k], e=round(ce, 2), n=round(cn, 2), r=round(r, 2)))
    print(f"[chart] {cv.w} x {cv.h} px, {len(islands)} islands")
    return dict(rect=[e0, n0, e1, n1], px=PX, ring=RING, far=FAR, islands=islands)
