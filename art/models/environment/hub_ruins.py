"""The Hub's respite (a hamlet in ruins, empty: the Firelink of the game) and the other built things of the Hub's
islands. Game directions (masonry.py: e east, n north, u up; a point (e, n, u) is Blender's (-e, -n, u)); origins at the
foot, on the ground (the island's top), unless said. Seen from the game camera (from the south, above), so every
ruin's south wall is the lowest (fallen most), its north wall the highest: you see in.

The stone is the hamlet's own: a weathered pale grey, cooler than the village's, moss on every top and in the
corners; old dark timber. Nothing in them: whoever lived here has gone on.

  "house_a"     a cottage, 6 x 5 m: its north gable still standing (a chimney up it), the side walls falling away
                southwards, the south wall a knee-high line of stones; its door, east, hanging off one hinge; the
                roof's ridge beam fallen in across it; rubble at the walls' feet.
  "house_b"     a longer house, 5 x 7 m, gabled east-west, its doorway in the south wall; a window west; half its
                floor's flagstones lifted.
  "chapel"      a roofless chapel, 6.4 x 10 m: the north gable whole, a tall window in it and a bell-cote on top (no
                bell); tall windows down both sides; the south front fallen to its doorway; an altar block; pews, some
                toppled.
  "boathouse"   a boathouse on a stone base, 5 x 8 m, open to the south: its timber frame standing, half its roof
                caved in.
  "storehouse"  the storehouse, 5 x 6 m, the most whole of them: four walls (the south one lowest, with a wide
                doorway), a lean-to roof still over its north half. Where the merchant sets up shop.
  "stall"       the merchant's things (shown once he's there, at the storehouse's door): a counter of planks on two
                barrels, crates, sacks, a shelf of Pitch Pots, a pole with his two lamps (lit: "StallLamp_Glow").
  "wreck"       his boat, a small barge 6 m long, broken on the rocks: heeled over, its bow up, planks stove in, its
                mast snapped. Origin at the waterline.
  "dais"        the old square's centre: a round stepped plinth 4.4 m across, 0.45 high (the Mooring post on top).
  "great_oar"   the Hub's landmark: an oar the size of a tower standing out of the water, leaning north (away from the
                camera), its blade up in the mist, weed and shells at the waterline. Origin at the waterline.
  "cage"        where the Laden shut the merchant (the rescue, 2026-11-18): an iron cage 1.9 m square and 2.3 high
                on a plank floor, rusted, bars on every side, a domed top to a ring it once hung from. Its door is the
                whole north side, its own object ("CageDoor"), its origin on its hinge (the north-west corner), a
                padlock on it: MerchantRescue swings it open."""
import math

import masonry as m

M, part = kit.M, kit.part  # `kit` is injected by build_model.py

VARIANTS = ["house_a", "house_b", "chapel", "boathouse", "storehouse", "stall", "wreck", "dais", "great_oar", "cage"]

RUIN = ("RuinStone1", "#7a776f"), ("RuinStone2", "#6e6c66"), ("RuinStone3", "#858278")
MORTAR = ("RuinMortar", "#43403c")
MOSS = ("RuinMoss1", "#56634a"), ("RuinMoss2", "#4b5741")
FLAG = ("RuinFlag1", "#7d796f"), ("RuinFlag2", "#716d65"), ("RuinFlag3", "#868275")
OLD_TIMBER = ("OldTimber", "#463a30")
OLD_PLANKS = ("OldPlank1", "#5a4a3d"), ("OldPlank2", "#4e4035"), ("OldPlank3", "#615244")
COURSE = 0.34
T = 0.5          # wall thickness


def G(e, n, u):
    return (-e, -n, u)


def gbox(name, material, centre, size, yaw=0.0, tilt=(0.0, 0.0)):
    """A box centred at a game point, `size` (along e, n, u), turned `yaw` degrees (about up, counter-clockwise from
    above), tipped by `tilt` (degrees about the game's east and north axes)."""
    e, n, u = centre
    return part(name, kit.cube(), material,
                M(G(e, n, u), rot=(-tilt[0], -tilt[1], yaw), scale=size))


def rubble(parts, e, n, count, spread, size=0.35, tone=None):
    """A heap of fallen stones round (e, n), half sunk."""
    rng = kit.rng
    stones = [m.mat(s) for s in RUIN]
    for _ in range(count):
        a, r = rng.uniform(0, 2 * math.pi), spread * math.sqrt(rng.random())
        s = size * rng.uniform(0.55, 1.2)
        parts.append(part("Rubble", kit.ico(1, 1.0), rng.choice(stones),
                          M(G(e + math.cos(a) * r, n + math.sin(a) * r, s * 0.25),
                            rot=(rng.uniform(0, 40), rng.uniform(0, 40), rng.uniform(0, 360)), scale=(s, s * 0.8, s * 0.6)),
                          jitter=0.04 * s))


def ruin_wall(parts, along_e, a0, a1, t0, t1, top, openings=(), u0=-0.25):
    """A broken stone wall: courses of blocks along a (e if `along_e`, else n), each block laid only below the wall's
    broken top `top(a)` (so its top steps and crumbles), clear of `openings` ((a0, a1, b0, b1)); a mortar core behind
    the joints; moss on many of the topmost blocks."""
    rng = kit.rng
    stones = [m.mat(s) for s in RUIN]
    mosses = [m.mat(s) for s in MOSS]
    mortar = m.mat(MORTAR)

    def piece(name, material, lo, hi, b_lo, b_hi, tl=t0, th=t1):
        if along_e:
            parts.append(m.box(name, material, lo, hi, tl, th, b_lo, b_hi))
        else:
            parts.append(m.box(name, material, tl, th, lo, hi, b_lo, b_hi))

    def open_at(a, b):
        return any(o[0] - 1e-3 < a < o[1] + 1e-3 and o[2] - 1e-3 < b < o[3] + 1e-3 for o in openings)

    # The core, in slices under the broken top (and round the openings).
    a = a0
    while a < a1 - 1e-3:
        hi = min(a + 0.3, a1)
        mid = (a + hi) / 2
        crest = min(top(a), top(hi), top(mid)) - 0.12
        spans = sorted({u0, max(u0, crest), *[max(u0, min(crest, x)) for o in openings if o[0] <= mid <= o[1] for x in (o[2], o[3])]})
        for b_lo, b_hi in zip(spans, spans[1:]):
            if b_hi - b_lo > 0.02 and not open_at(mid, (b_lo + b_hi) / 2):
                piece("Core", mortar, a, hi, b_lo, b_hi, t0 + 0.04, t1 - 0.04)
        a = hi
    # The courses.
    row, b = 0, u0
    highest = max(top(a0 + (a1 - a0) * k / 20) for k in range(21))
    while b < highest:
        h = COURSE * rng.uniform(0.85, 1.15)
        a = a0 - (rng.uniform(0.15, 0.4) if row % 2 else 0.0)
        while a < a1 - 0.02:
            length = rng.uniform(0.45, 0.95)
            lo, hi = max(a, a0), min(a + length, a1)
            mid = (lo + hi) / 2
            crest = top(mid)
            if hi - lo > 0.1 and b + h * 0.5 < crest and not open_at(mid, b + h / 2):
                for o in openings:  # (never bridging into a doorway)
                    if o[2] - 1e-3 < b + h / 2 < o[3] + 1e-3:
                        if lo < o[0] < hi and mid < o[0]:
                            hi = o[0]
                        if lo < o[1] < hi and mid > o[1]:
                            lo = o[1]
                last = b + h >= crest - 0.05
                hb = min(h, crest - b) if last else h
                sink = rng.uniform(-0.02, 0.02)
                material = rng.choice(mosses) if last and rng.random() < 0.55 else rng.choice(stones)
                piece("Stone", material, lo + 0.014, hi - 0.014, b + 0.012, b + max(0.12, hb) - 0.012, t0 - sink, t1 + sink)
            a += length
        b += h
        row += 1


def profile(points):
    """A broken top from (a, height) points, linearly between them, with a little crumble."""
    rng = kit.rng
    pts = sorted(points)
    bumps = [(rng.uniform(0, 6), rng.uniform(0.04, 0.12)) for _ in range(3)]

    def top(a):
        if a <= pts[0][0]:
            h = pts[0][1]
        elif a >= pts[-1][0]:
            h = pts[-1][1]
        else:
            for (x0, h0), (x1, h1) in zip(pts, pts[1:]):
                if x0 <= a <= x1:
                    h = h0 + (h1 - h0) * (a - x0) / max(1e-6, x1 - x0)
                    break
        return h + sum(amp * math.sin(a * (2.3 + k) + ph) for k, (ph, amp) in enumerate(bumps))
    return top


def gable(peak_at, half, eaves, ridge, broken=None):
    """A gable wall's top: the eaves' height, rising to the ridge at `peak_at` over `half`; `broken`: (a0, a1, height)
    where it's fallen."""
    def top(a):
        h = eaves + (ridge - eaves) * max(0.0, 1 - abs(a - peak_at) / half)
        if broken and broken[0] <= a <= broken[1]:
            h = min(h, broken[2])
        return h
    return top


LOOSE = ("Beam", "Plank", "Rubble", "Flag", "Shelf")  # (what lies about: walked over or through, never a wall)


def solid_and_loose(parts, name):
    """A ruin in two: what stands (walls, bases, posts: solid, the builder keeps their colliders) and what lies about
    (fallen beams, roof planks, rubble, loose flags: "<name>Loose", the builder takes its colliders off). A caved-in
    roof's planks reaching down to the ground made wedges you could walk into and not out of (the user got stuck in the
    boathouse, 2026-11-18)."""
    loose = [o for o in parts if o.name.split(".")[0] in LOOSE]
    solid = [o for o in parts if o not in loose]
    out = [kit.join(solid, name)]
    if loose:
        out.append(kit.join(loose, name + "Loose"))
    return out


def floor(parts, e0, e1, n0, n1, lifted=0.3):
    """Flagstones, some lifted or gone (the earth showing)."""
    rng = kit.rng
    flags = [m.mat(f) for f in FLAG]
    e = e0
    while e < e1 - 0.05:
        w = min(rng.uniform(0.5, 0.8), e1 - e)
        n = n0
        while n < n1 - 0.05:
            d = min(rng.uniform(0.5, 0.8), n1 - n)
            if rng.random() > lifted * 0.5:
                tip = (rng.uniform(-6, 6), rng.uniform(-6, 6)) if rng.random() < lifted else (0, 0)
                parts.append(gbox("Flag", rng.choice(flags), (e + w / 2, n + d / 2, 0.02), (w - 0.04, d - 0.04, 0.08), rng.uniform(-3, 3), tip))
            n += d
        e += w


def beam(parts, a, b, r=0.11, material=None):
    parts.append(part("Beam", kit.tube([G(*a), G(*b)], [r, r * 0.9], seg=5), material or m.mat(OLD_TIMBER), jitter=0.01))


def plank(parts, centre, length, width, yaw, tilt=(0, 0), thick=0.05):
    rng = kit.rng
    parts.append(gbox("Plank", m.mat(rng.choice(OLD_PLANKS)), centre, (length, width, thick), yaw, tilt))


# ---------------------------------------------------------------- the houses

def house_a():
    parts = []
    E0, E1, N0, N1 = -3.0, 3.0, -2.5, 2.5
    # North gable (along e): eaves 2.6, ridge 4.1, its west shoulder fallen.
    ruin_wall(parts, True, E0, E1, N1 - T, N1, gable(0.0, 3.0, 2.6, 4.1, broken=(-3.0, -1.6, 2.0)),
              openings=[(-0.5, 0.5, 1.4, 2.2)])
    # The chimney up its east side, outside.
    ruin_wall(parts, True, 1.4, 2.3, N1, N1 + 0.6, lambda a: 4.7, u0=-0.25)
    # West wall: high at the north, falling away south; a window.
    ruin_wall(parts, False, N0, N1 - T, E0, E0 + T, profile([(N0, 0.6), (-0.6, 1.4), (1.2, 2.4), (N1, 2.6)]),
              openings=[(-0.3, 0.6, 1.0, 1.8)])
    # East wall: the door (n -1.6..-0.6), the leaf hanging.
    ruin_wall(parts, False, N0, N1 - T, E1 - T, E1, profile([(N0, 0.9), (-1.6, 2.3), (0.4, 2.5), (N1, 2.6)]),
              openings=[(-1.6, -0.6, -0.3, 2.05)])
    beam(parts, (E1 - 0.1, -1.7, 2.12), (E1 - 0.1, -0.5, 2.12), 0.08)
    # The door: a plank leaf hanging off its top hinge, swung out and dropped at one corner.
    for k in range(4):
        plank(parts, (E1 + 0.35 + 0.02 * k, -1.45 + 0.24 * k * 0.95, 1.0 - 0.05 * k), 0.24, 1.9, 90 - 35, (0, 14), thick=0.05)
    # South wall: a knee-high line, a gap in it.
    ruin_wall(parts, True, E0, E1, N0, N0 + T, profile([(E0, 0.7), (-1.0, 0.35), (0.6, 0.9), (E1, 0.5)]),
              openings=[(-0.6, 0.4, -0.3, 3.0)])
    floor(parts, E0 + T, E1 - T, N0 + T, N1 - T, lifted=0.35)
    # The ridge beam, fallen in from the gable to the floor; a rafter or two.
    beam(parts, (0.2, N1 - 0.5, 3.6), (1.1, N0 + 0.6, 0.15), 0.12)
    beam(parts, (-1.6, N1 - 0.6, 2.4), (-2.2, -0.4, 0.12), 0.08)
    rubble(parts, -1.8, N0 - 0.5, 7, 0.9)
    rubble(parts, 0.5, N0 + 1.0, 5, 0.7)
    rubble(parts, E0 - 0.5, 1.6, 6, 0.8)
    return solid_and_loose(parts, "HubHouseA")


def house_b():
    parts = []
    E0, E1, N0, N1 = -2.5, 2.5, -3.5, 3.5
    # Gabled east-west: the side walls (north, south) are the eaves walls; the gables east and west.
    ruin_wall(parts, True, E0, E1, N1 - T, N1, profile([(E0, 2.7), (0.0, 2.5), (E1, 2.6)]), openings=[(-0.4, 0.4, 1.2, 1.9)])
    ruin_wall(parts, False, N0 + T, N1 - T, E0, E0 + T, gable(0.0, 3.0, 2.5, 3.9, broken=(-3.5, -1.5, 1.2)),
              openings=[(0.4, 1.2, 1.0, 1.8)])
    ruin_wall(parts, False, N0 + T, N1 - T, E1 - T, E1, profile([(N0, 1.0), (-1.0, 2.0), (N1, 3.4)]))
    ruin_wall(parts, True, E0, E1, N0, N0 + T, profile([(E0, 1.1), (-0.8, 0.5), (1.2, 0.8), (E1, 1.3)]),
              openings=[(-0.5, 0.5, -0.3, 3.0)])
    floor(parts, E0 + T, E1 - T, N0 + T, N1 - T, lifted=0.6)
    beam(parts, (E0 + 0.3, 1.8, 2.5), (E1 - 0.3, -2.2, 0.15), 0.1)
    rubble(parts, E0 - 0.4, -2.0, 8, 1.0)
    rubble(parts, 1.5, N0 - 0.4, 5, 0.8)
    return solid_and_loose(parts, "HubHouseB")


def chapel():
    parts = []
    E0, E1, N0, N1 = -3.2, 3.2, -5.0, 5.0
    tw = 0.6
    # The north gable: whole, a tall window, the bell-cote on top.
    ruin_wall(parts, True, E0, E1, N1 - tw, N1, gable(0.0, 3.2, 4.0, 6.0), openings=[(-0.6, 0.6, 1.6, 4.3)])
    ruin_wall(parts, True, -0.45, 0.45, N1 - tw, N1, lambda a: 6.4, u0=5.4)  # (the bell-cote's piers' base)
    for e in (-0.42, 0.42):
        ruin_wall(parts, True, e - 0.16, e + 0.16, N1 - tw + 0.1, N1 - 0.1, lambda a: 7.5, u0=6.3)
    parts.append(m.box("BellCoteCap", m.mat(m.CAP), -0.75, 0.75, N1 - tw - 0.05, N1 + 0.05, 7.45, 7.75))
    # The window's pointed head: stones stepping in.
    for k, (w, u) in enumerate([(0.55, 4.3), (0.42, 4.6), (0.25, 4.85)]):
        ruin_wall(parts, True, -0.6, -w, N1 - tw, N1, lambda a, u=u: u + 0.32, u0=u)
        ruin_wall(parts, True, w, 0.6, N1 - tw, N1, lambda a, u=u: u + 0.32, u0=u)
    # The sides: tall windows, the walls falling lower to the south.
    for (e0, e1) in ((E0, E0 + tw), (E1 - tw, E1)):
        west = e0 < 0
        ruin_wall(parts, False, N0 + tw, N1 - tw, e0, e1,
                  profile([(N0, 1.2 if west else 1.8), (-1.5, 2.6), (1.5, 3.6 if west else 3.3), (N1, 4.0)]),
                  openings=[(n - 0.4, n + 0.4, 1.3, 3.1) for n in (-2.5, 0.5, 3.0)])
    # The south front: fallen to the doorway's sides.
    ruin_wall(parts, True, E0, E1, N0, N0 + tw, profile([(E0, 1.4), (-1.2, 1.0), (1.2, 0.6), (E1, 1.6)]),
              openings=[(-0.9, 0.9, -0.3, 3.0)])
    floor(parts, E0 + tw, E1 - tw, N0 + tw, N1 - tw, lifted=0.25)
    # The altar: a plain block, a pale top.
    parts.append(m.box("Altar", m.mat(RUIN[1]), -0.9, 0.9, 3.3, 4.0, 0.0, 0.95))
    parts.append(m.box("AltarTop", m.mat(m.CAP), -1.0, 1.0, 3.25, 4.05, 0.95, 1.05))
    # Pews: rows both sides of the aisle, some toppled.
    rng = kit.rng
    for row in range(5):
        n = -3.2 + row * 1.3
        for side in (-1, 1):
            if rng.random() < 0.18:
                continue
            e = side * 1.55
            toppled = rng.random() < 0.35
            tilt = (rng.choice([-80, 80]), 0) if toppled else (0, 0)
            yaw = rng.uniform(-14, 14) if toppled else rng.uniform(-2, 2)
            u = 0.25 if toppled else 0.45
            parts.append(gbox("Pew", m.mat(rng.choice(OLD_PLANKS)), (e, n, u), (1.9, 0.38, 0.08), yaw, tilt))
            if not toppled:
                parts.append(gbox("PewBack", m.mat(OLD_TIMBER), (e, n + 0.2, 0.75), (1.9, 0.06, 0.55), yaw))
                for x in (-0.8, 0.8):
                    parts.append(gbox("PewLeg", m.mat(OLD_TIMBER), (e + x, n, 0.2), (0.08, 0.34, 0.42), yaw))
    rubble(parts, -2.0, N0 - 0.6, 8, 1.1)
    rubble(parts, 2.3, N0 - 0.3, 6, 0.9)
    rubble(parts, E0 - 0.6, -2.0, 6, 1.0)
    return solid_and_loose(parts, "HubChapel")


def boathouse():
    parts = []
    E0, E1, N0, N1 = -2.5, 2.5, -4.0, 4.0
    # The stone base: north and both sides, waist-high; open south.
    ruin_wall(parts, True, E0, E1, N1 - T, N1, profile([(E0, 1.1), (E1, 1.0)]))
    for e0, e1 in ((E0, E0 + T), (E1 - T, E1)):
        ruin_wall(parts, False, N0, N1 - T, e0, e1, profile([(N0, 0.5), (0.0, 1.0), (N1, 1.1)]))
    timber = m.mat(OLD_TIMBER)
    # The frame: posts on the base, plates along it, the ridge (its south end fallen).
    for e in (E0 + 0.25, E1 - 0.25):
        for n in (N0 + 0.3, 0.0, N1 - 0.3):
            parts.append(m.box("Post", timber, e - 0.09, e + 0.09, n - 0.09, n + 0.09, 1.0, 2.6 if n > N0 + 1 else 2.3))
        beam(parts, (e, N0 + 0.3, 2.3), (e, N1 - 0.3, 2.6), 0.09)
    parts.append(m.box("RidgePost", timber, -0.1, 0.1, N1 - 0.4, N1 - 0.2, 1.1, 3.6))
    beam(parts, (0.0, N1 - 0.3, 3.6), (0.0, -0.8, 3.45), 0.1)
    beam(parts, (0.0, -0.8, 3.45), (0.4, N0 + 0.2, 0.4), 0.1)  # (fallen)
    # The roof: the west slope still planked over the north half, the east slope caved into the hull of the house.
    rng = kit.rng
    for k in range(11):
        n = N1 - 0.35 - k * 0.38
        if n < -0.6:
            break
        plank(parts, (-1.3, n, 3.05), 2.9, 0.36, 0, (0, -25))
    for k in range(7):
        n = N1 - 0.6 - k * 0.6
        plank(parts, (1.0 + rng.uniform(-0.2, 0.2), n, 1.6 - k * 0.12), 2.8, 0.34, rng.uniform(-14, 14), (rng.uniform(-10, 10), 48 + rng.uniform(-8, 8)))
    # A slipway's old boards into the south, a coil of rotten rope on the base.
    for k in range(5):
        plank(parts, (rng.uniform(-0.3, 0.3), N0 - 0.2 - k * 0.5, 0.05 - k * 0.08), 1.8, 0.4, rng.uniform(-6, 6), (rng.uniform(-6, 0), 0))
    rubble(parts, E1 + 0.4, -2.6, 6, 0.8)
    return solid_and_loose(parts, "HubBoathouse")


def storehouse():
    parts = []
    E0, E1, N0, N1 = -2.5, 2.5, -3.0, 3.0
    ruin_wall(parts, True, E0, E1, N1 - T, N1, profile([(E0, 2.9), (E1, 2.8)]))
    ruin_wall(parts, False, N0 + T, N1 - T, E0, E0 + T, profile([(N0, 2.0), (0.0, 2.5), (N1, 2.85)]), openings=[(0.6, 1.4, 1.1, 1.8)])
    ruin_wall(parts, False, N0 + T, N1 - T, E1 - T, E1, profile([(N0, 1.8), (0.0, 2.45), (N1, 2.8)]))
    ruin_wall(parts, True, E0, E1, N0, N0 + T, profile([(E0, 1.7), (-1.2, 1.5), (1.2, 1.3), (E1, 1.6)]),
              openings=[(-1.1, 1.1, -0.3, 2.3)])
    beam(parts, (-1.25, N0 + 0.25, 2.25), (1.25, N0 + 0.25, 2.25), 0.1)  # (the doorway's lintel, sagging)
    floor(parts, E0 + T, E1 - T, N0 + T, N1 - T, lifted=0.15)
    # The lean-to roof over the north half: planks from the north wall down onto a beam on two posts.
    timber = m.mat(OLD_TIMBER)
    for e in (E0 + 1.1, E1 - 1.1):  # (a metre off the walls: never a gap too narrow to get back out of)
        parts.append(m.box("Post", timber, e - 0.08, e + 0.08, -0.1, 0.06, 0.0, 2.3))
    beam(parts, (E0 + 0.2, -0.02, 2.32), (E1 - 0.2, -0.02, 2.32), 0.09)
    rng = kit.rng
    e = E0 + 0.3
    while e < E1 - 0.3:
        if rng.random() > 0.12:
            plank(parts, (e + 0.18, 1.35, 2.62), 0.34, 3.0, rng.uniform(-1, 1), (-11, 0))
        e += 0.38
    # Empty shelves on the north wall.
    for u in (1.3, 1.9):  # (above the Apprentice's head, shallow: nothing to wedge under)
        parts.append(m.box("Shelf", m.mat(OLD_PLANKS[0]), -1.6, 1.6, N1 - T - 0.25, N1 - T, u, u + 0.05))
    rubble(parts, E1 + 0.5, -1.0, 5, 0.7)
    return solid_and_loose(parts, "HubStorehouse")


def stall():
    """The merchant's things, round the origin (the storehouse's doorway, south of it): he stands behind the counter."""
    parts = []
    rng = kit.rng
    timber = m.mat(OLD_TIMBER)
    stave = kit.mat("BarrelStave", "#6a4a32")
    hoop = kit.mat("BarrelHoop_Metal", "#3d3a36")
    for e in (-0.85, 0.85):
        parts.append(part("Barrel", kit.cylinder(10, 0.3, 0.8), stave, M(G(e, 0.0, 0.4)), jitter=0.006))
        for u in (0.15, 0.65):
            parts.append(part("Hoop", kit.cylinder(10, 0.315, 0.05), hoop, M(G(e, 0.0, u))))
    for k in range(3):
        plank(parts, (0.0, -0.2 + k * 0.2, 0.84), 2.4, 0.2, rng.uniform(-1.5, 1.5), thick=0.06)
    # On the counter: a ledger, a few pots, a little scale.
    pot = kit.mat("PitchPot", "#1d1b1a")
    rag = kit.mat("PitchRag", "#8a7558")
    for k in range(4):
        e = -0.7 + k * 0.32
        parts.append(part("Pot", kit.ico(1, 0.11), pot, M(G(e, 0.05, 0.98), scale=(1, 1, 0.9))))
        parts.append(part("Rag", kit.cone(5, 0.035, 0.0, 0.12), rag, M(G(e, 0.05, 1.11), rot=(rng.uniform(-20, 20), rng.uniform(-20, 20), 0))))
    parts.append(m.box("Ledger", kit.mat("LedgerCover", "#3a2a24"), 0.55, 0.85, -0.15, 0.1, 0.87, 0.93))
    # Crates and sacks to either side.
    crate = kit.mat("StallCrate", "#6d5a43")
    for (e, n, s, yaw) in ((-1.8, 0.4, 0.55, 12), (-1.75, 0.35, 0.45, -8), (1.7, 0.6, 0.6, -20)):
        u = 0.0 if s > 0.5 else 0.55
        parts.append(gbox("Crate", crate, (e, n, u + s / 2), (s, s, s), yaw))
    sack = kit.mat("Sack", "#8b7b5c")
    for (e, n) in ((1.6, -0.3), (2.0, 0.0), (-1.4, -0.4)):
        parts.append(part("Sack", kit.ico(1, 0.3), sack, M(G(e, n, 0.25), rot=(0, 0, rng.uniform(0, 360)), scale=(1, 0.9, 0.85)), jitter=0.03))
    # A shelf of Pitch Pots behind him, on a trestle.
    parts.append(m.box("PotShelf", m.mat(OLD_PLANKS[1]), -1.2, 1.2, 1.05, 1.35, 1.0, 1.05))
    for x in (-1.1, 1.1):
        parts.append(m.box("PotShelfLeg", timber, x - 0.04, x + 0.04, 1.15, 1.25, 0.0, 1.0))
    for k in range(7):
        e = -1.0 + k * 0.33
        parts.append(part("Pot", kit.ico(1, 0.12), pot, M(G(e, 1.2, 1.15), scale=(1, 1, 0.9))))
        parts.append(part("Rag", kit.cone(5, 0.04, 0.0, 0.13), rag, M(G(e, 1.2, 1.3), rot=(rng.uniform(-25, 25), rng.uniform(-25, 25), 0))))
    # His pole and two lamps.
    parts.append(m.box("LampPole", timber, 1.35, 1.47, -0.45, -0.33, 0.0, 2.5))
    parts.append(m.box("LampArm", timber, 0.6, 1.5, -0.45, -0.33, 2.38, 2.48))
    glow = kit.mat("StallLamp_Glow", "#ffbf6e")
    frame = kit.mat("StallLampFrame_Metal", "#2e2a26")
    for e in (0.8, 1.3):
        parts.append(part("LampFrame", kit.cylinder(6, 0.11, 0.3), frame, M(G(e, -0.39, 2.0))))
        parts.append(part("LampGlass", kit.cylinder(6, 0.085, 0.24), glow, M(G(e, -0.39, 2.0))))
        parts.append(m.box("LampCord", frame, e - 0.01, e + 0.01, -0.4, -0.38, 2.15, 2.4))
    return [kit.join(parts, "HubStall")]


# ---------------------------------------------------------------- the water's things

def wreck():
    """A small barge, 6 m, stove in: built along its length (n), then heeled over and its bow lifted onto the rocks."""
    parts = []
    rng = kit.rng
    planks = [m.mat(p) for p in OLD_PLANKS]
    timber = m.mat(OLD_TIMBER)
    L = 6.0

    def half_width(t):  # 0 stern .. 1 bow
        return 1.15 * math.sin(math.pi * (0.18 + 0.8 * t)) ** 0.7 if t < 0.98 else 0.05

    def hull_point(t, side, k):
        """A point on the hull's skin: along it (t), side (-1, 1), strake k (0 keel .. 4 rim)."""
        s = k / 4
        w = half_width(t) * math.sin(s * math.pi / 2) ** 0.8
        depth = 0.9 - 0.15 * t
        return (side * w, (t - 0.5) * L, -depth * (1 - s) + 0.5 * s * (0.6 + 0.6 * t ** 3))

    # The keel and ribs.
    keel = [hull_point(i / 10, 1, 0) for i in range(11)]
    parts.append(part("Keel", kit.tube([G(*p) for p in keel], [0.1] * 11, seg=4), timber))
    for i in range(1, 10):
        t = i / 10
        for side in (-1, 1):
            if side > 0 and 0.35 < t < 0.65:
                continue  # (stove in: ribs gone)
            rib = [hull_point(t, side, k) for k in range(5)]
            parts.append(part("Rib", kit.tube([G(*p) for p in rib], [0.06] * 5, seg=4), timber))
    # The strakes (planking), the starboard side broken through amidships.
    for side in (-1, 1):
        for k in range(1, 9):
            pts = [hull_point(i / 16, side, k * 0.5 - 0.25) for i in range(17)]
            if side > 0 and k < 7:
                cut = 6 + k % 2  # (the hole's ragged edge)
                runs = [pts[:cut], pts[cut + 4 - k % 3:]]
            else:
                runs = [pts]
            for run in runs:
                if len(run) > 1:
                    parts.append(part("Strake", kit.tube([G(*p) for p in run], [0.12] * len(run), seg=4), rng.choice(planks), jitter=0.01))
    # Thwarts, the mast snapped, a loose plank or two.
    for t in (0.3, 0.55, 0.78):
        w = half_width(t) * 0.9
        y = (t - 0.5) * L
        parts.append(part("Thwart", kit.cube(), rng.choice(planks), M((0, -y, 0.12), scale=(2 * w, 0.28, 0.06))))
    parts.append(part("Mast", kit.cylinder(7, 0.12, 2.0), timber, M((0, -0.4, 1.05), rot=(14, -9, 0))))
    parts.append(part("MastTop", kit.cylinder(7, 0.1, 2.6), timber, M((1.9, -0.9, 0.0), rot=(84, 0, 63))))
    for k in range(4):
        parts.append(part("Loose", kit.cube(), rng.choice(planks),
                          M((rng.uniform(1.0, 2.6), rng.uniform(-2, 2), -0.05), rot=(rng.uniform(-8, 8), rng.uniform(-8, 8), rng.uniform(0, 180)), scale=(0.22, 1.8, 0.05))))
    ob = kit.join(parts, "HubWreck")
    # Heeled over to port and its bow up on the rocks.
    ob.matrix_world = M((0, 0, 0.15), rot=(10, -24, 0)) @ ob.matrix_world
    import bpy
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return [ob]


def dais():
    parts = []
    stones = [m.mat(s) for s in RUIN]
    for k, (r, u0, u1) in enumerate([(2.2, -0.2, 0.15), (1.75, 0.15, 0.3), (1.3, 0.3, 0.45)]):
        segs = 16
        for i in range(segs):
            a0, a1 = 2 * math.pi * i / segs, 2 * math.pi * (i + 1) / segs
            pts = [(0.0, 0.0), (r * math.cos(a0), r * math.sin(a0)), (r * math.cos(a1), r * math.sin(a1))]
            parts.append(part("DaisStone", kit.prism([(-x, -y) for x, y in pts], u1 - u0 - 0.03), stones[(i + k) % 3], M((0, 0, u0))))
        # A pale worn lip round each step.
        ring = [G(r * math.cos(a), r * math.sin(a), u1 - 0.02) for a in (2 * math.pi * j / 32 for j in range(33))]
        parts.append(part("DaisLip", kit.tube(ring, [0.04] * len(ring), seg=4), m.mat(m.CAP)))
    return [kit.join(parts, "HubDais")]


def great_oar():
    parts = []
    shaft = kit.mat("GreatOarShaft", "#5b4c3e")
    blade = kit.mat("GreatOarBlade", "#4f4236")
    weed = kit.mat("GreatOarWeed", "#3c4a3a")
    shell = kit.mat("GreatOarShells", "#8f8a7c")
    iron = kit.mat("GreatOarBand_Metal", "#3a3631")
    lean = 28.0  # degrees from upright, towards the north (away from the camera)
    up = (0.0, math.sin(math.radians(lean)), math.cos(math.radians(lean)))  # (game: north, up)

    base, top = -3.0, 17.0
    pts = [G(0.0, s * up[1], s * up[2]) for s in (base, 4.0, 10.0, top)]
    parts.append(part("Shaft", kit.tube(pts, [0.75, 0.72, 0.66, 0.6], seg=10), shaft, jitter=0.02))
    # Iron bands; the loom's grip; the blade, broad, a split down it.
    for s in (2.5, 6.0, 13.5):
        parts.append(part("Band", kit.cylinder(12, 0.8, 0.4), iron, kit.along(G(0.0, (s - 0.2) * up[1], (s - 0.2) * up[2]), G(0.0, (s + 0.2) * up[1], (s + 0.2) * up[2]))))
    # The blade: a broad slab (in the plane of the shaft and the east), from the loom up into the mist.
    from mathutils import Matrix, Vector
    sl, cl = math.sin(math.radians(lean)), math.cos(math.radians(lean))
    X, B, Nrm = Vector((1, 0, 0)), Vector((0, -sl, cl)), Vector((0, -cl, -sl))
    frame = Matrix(((X.x, B.x, Nrm.x, 0), (X.y, B.y, Nrm.y, 0), (X.z, B.z, Nrm.z, 0), (0, 0, 0, 1)))
    b0, b1 = top - 0.5, top + 7.0
    outline = [(0.0, b0), (1.7, b0 + 1.6), (2.0, b1 - 1.2), (1.4, b1), (-1.4, b1), (-2.0, b1 - 1.2), (-1.7, b0 + 1.6)]
    parts.append(part("Blade", kit.prism(outline, 0.45), blade, frame @ M((0, 0, -0.22)), jitter=0.02))
    # Weed and shells about the waterline.
    rng = kit.rng
    for k in range(26):
        a = rng.uniform(0, 2 * math.pi)
        s = rng.uniform(-0.6, 1.4)
        e, n, u = 0.78 * math.cos(a), s * up[1] + 0.78 * math.sin(a), s * up[2]
        if rng.random() < 0.6:
            parts.append(part("Weed", kit.cube(), weed, M(G(e, n, u - 0.3), rot=(rng.uniform(-10, 10), rng.uniform(-10, 10), math.degrees(a)), scale=(0.08, 0.3, rng.uniform(0.6, 1.4)))))
        else:
            parts.append(part("Shell", kit.ico(1, rng.uniform(0.08, 0.16)), shell, M(G(e, n, u))))
    return [kit.join(parts, "HubGreatOar")]


def cage():
    """The merchant's cage: a body and a door hinged on its north-west corner (see the module's notes)."""
    parts, door = [], []
    rng = kit.rng
    iron = kit.mat("CageIron_Metal", "#3b3735")
    rust = kit.mat("CageRust", "#5e3e2b")
    brass = kit.mat("CageLock_Metal", "#8a6d3c")
    planks = [m.mat(p) for p in OLD_PLANKS]
    W, H, B = 1.9, 2.3, 0.05  # its width (e and n), height, a bar's half-thickness
    h = W / 2

    def bar(into, a, b, r=B, material=None):
        into.append(part("Bar", kit.tube([G(*a), G(*b)], [r, r], seg=5), material or (rust if rng.random() < 0.3 else iron)))

    # The floor: rough planks, a little wider than the cage.
    for k in range(5):
        n = -h - 0.1 + (W + 0.2) * (k + 0.5) / 5
        parts.append(gbox("Floor", rng.choice(planks), (rng.uniform(-0.03, 0.03), n, 0.06), (W + 0.25, (W + 0.2) / 5 - 0.03, 0.12), yaw=rng.uniform(-2, 2)))
    # Corner posts, the frame round its foot, waist and top.
    corners = [(-h, -h), (h, -h), (h, h), (-h, h)]
    for e, n in corners:
        bar(parts, (e, n, 0.1), (e, n, H), r=0.07, material=iron)
    for u in (0.16, 1.2, H):
        for (e0, n0), (e1, n1) in zip(corners, corners[1:] + corners[:1]):
            if n0 == n1 == h:
                continue  # (the door's own frame, north)
            bar(parts, (e0, n0, u), (e1, n1, u), r=0.055, material=iron)
    # The bars, every 0.19 m, west, south and east, a few of them bent.
    count = int(W / 0.19)
    for side in ("w", "s", "e"):
        for k in range(1, count):
            t = -h + W * k / count
            e, n = {"w": (-h, t), "s": (t, -h), "e": (h, t)}[side]
            bend = 0.08 * rng.uniform(-1, 1) if rng.random() < 0.15 else 0.0
            mid = (e + (bend if side != "s" else 0), n + (bend if side == "s" else 0), H * 0.55)
            parts.append(part("Bar", kit.tube([G(e, n, 0.16), G(*mid), G(e, n, H)], [0.032, 0.032, 0.032], seg=4), rust if rng.random() < 0.35 else iron))
    # The top: four ribs up to a ring it once hung from.
    for e, n in corners:
        parts.append(part("Rib", kit.tube([G(e, n, H), G(e * 0.55, n * 0.55, H + 0.32), G(0, 0, H + 0.42)], [0.045, 0.04, 0.04], seg=4), iron))
    parts.append(part("Ring", kit.tube([G(0.16 * math.cos(a), 0, H + 0.62 + 0.16 * math.sin(a)) for a in [i * math.pi / 5 for i in range(11)]],
                                       [0.03] * 11, seg=4), iron))

    # The door: in its own frame, from its hinge (north-west, at the origin) east along the north side.
    def D(e, n, u):  # (a door point, from the hinge)
        return (e + h, n - h, u)
    for u in (0.16, 1.2, H - 0.05):
        bar(door, D(-h + 0.04, h, u), D(h - 0.04, h, u), r=0.05, material=iron)
    bar(door, D(h - 0.06, h, 0.16), D(h - 0.06, h, H - 0.05), r=0.05, material=iron)
    for k in range(1, count):
        t = -h + W * k / count
        door.append(part("Bar", kit.tube([G(*D(t, h, 0.16)), G(*D(t, h, H - 0.05))], [0.032, 0.032], seg=4), rust if rng.random() < 0.35 else iron))
    door.append(gbox("Lock", brass, D(h - 0.16, h + 0.06, 1.12), (0.16, 0.08, 0.2)))
    door.append(part("Shackle", kit.tube([G(*D(h - 0.21, h + 0.06, 1.2)), G(*D(h - 0.21, h + 0.06, 1.31)), G(*D(h - 0.11, h + 0.06, 1.31)), G(*D(h - 0.11, h + 0.06, 1.2))], [0.018] * 4, seg=4), iron))
    body = kit.join(parts, "HubCage")
    hinged = kit.join(door, "CageDoor")
    hinged.location = G(-h, h, 0)
    return [body, hinged]


def build(variant):
    return {"house_a": house_a, "house_b": house_b, "chapel": chapel, "boathouse": boathouse, "storehouse": storehouse,
            "stall": stall, "wreck": wreck, "dais": dais, "great_oar": great_oar, "cage": cage}[variant]()
