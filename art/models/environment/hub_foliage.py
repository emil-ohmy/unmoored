"""The Hub's growing things: the underworld's own (the asphodel of the meadows of the dead, poppies for sleep, dark
cypresses, weeping willows by the still water), dusk-coloured, faceted like the rest of the world. hub_drawn.py
scatters them over its islands (spots.json), the builder places them; the low ones are walked through (the builder
takes their colliders away), the trees keep only their trunks. Seen from the game camera (~15 m off): a little larger
than life, plain in shape. Origins at the foot, on the ground (lilies and reeds: at the water's surface).

  "willow"      a weeping willow, ~6 m: a leaning trunk, a dome of pale sage clumps, long strands hanging to the ground.
  "cypress"     a cypress, ~8 m: a narrow dark column tapering to a point (the camera sees its top: a dark star).
  "dead"        a dead tree, ~5 m, bone-pale, its few limbs twisted bare.
  "stump"       a broken stump, its roots out over the ground.
  "bush"        a low dark shrub, ~1.2 m.
  "asphodel"    a clump of the pale flower: grey-green blades, tall stalks of cream star-flowers (they read in the dark).
  "poppies"     a few dusky red poppies on their stalks.
  "grass"       a tuft of long grass, its tips dry.
  "fern"        a low fern, its fronds arched out.
  "reeds"       reeds in the shallows, a few bulrush heads.
  "lilies"      water lilies on the still water, a pale flower or two.
  "pebbles"     a scatter of small shore stones, a hand across or less, faceted, in the shore's greys (one or two darker,
                wet): strewn thick along every shore, a few on the ways (the user: the shingle drawn on the ground looked
                like tiles, "human made rather than natural").
  "stones"      two or three bigger stones, knee-high at most, half sunk: on the rock, along the shores."""
import math

M, part = kit.M, kit.part  # `kit` is injected by build_model.py

VARIANTS = ["willow", "cypress", "dead", "stump", "bush", "asphodel", "poppies", "grass", "fern", "reeds", "lilies", "pebbles", "stones",
            "ivy"]

BARK = ("HubBark", "#3a322d")
BARK_DARK = ("HubBarkDark", "#2b2522")
BONE = ("DeadWood", "#8d887e"), ("DeadWoodDark", "#6c675f")


def mat(spec):
    return kit.mat(*spec)


def G(e, n, u):
    return (-e, -n, u)


def blade(name, material, foot, length, width, lean, yaw, curl=0.0):
    """A long leaf or blade of grass: a thin tapering wedge from `foot`, leaning `lean` degrees out along `yaw`."""
    a, l = math.radians(yaw), math.radians(lean)
    mid_l = l * 0.6
    tip = (foot[0] + math.cos(a) * math.sin(l) * length, foot[1] + math.sin(a) * math.sin(l) * length,
           foot[2] + math.cos(l) * length * (1 - curl * 0.3))
    mid = (foot[0] + math.cos(a) * math.sin(mid_l) * length * 0.5, foot[1] + math.sin(a) * math.sin(mid_l) * length * 0.5,
           foot[2] + math.cos(mid_l) * length * 0.55)
    return part(name, kit.tube([G(*foot), G(*mid), G(*tip)], [width, width * 0.7, 0.004], seg=3), material)


def clump(name, material, at, size, squash=(1.15, 1.0, 0.75), rot=None):
    rng = kit.rng
    rot = rot or (rng.uniform(0, 40), rng.uniform(0, 40), rng.uniform(0, 360))
    return part(name, kit.ico(1, size), material, M(G(*at), rot=rot, scale=squash), jitter=0.04 * size)


def willow():
    rng = kit.rng
    parts = []
    bark = mat(BARK)
    leaves = [kit.mat("WillowLeaf1", "#7f8c6b"), kit.mat("WillowLeaf2", "#6d7a5d"), kit.mat("WillowLeaf3", "#8e9a7c"),
              kit.mat("WillowDeep", "#4f5a45")]
    strand = [kit.mat("WillowStrand1", "#7a876a"), kit.mat("WillowStrand2", "#8a9579")]
    # The trunk: thick, leaning, twisting up to a fork at ~2.2 m.
    pts, rs = [], []
    for k in range(7):
        t = k / 6
        pts.append((0.35 * t + 0.12 * math.sin(t * 3), 0.1 * math.sin(t * 2.4), -0.1 + 2.3 * t))
        rs.append(0.32 - 0.14 * t)
    parts.append(part("Trunk", kit.tube([G(*p) for p in pts], rs, seg=7), bark, jitter=0.02))
    for k in range(5):
        a = math.radians(k * 72 + rng.uniform(-20, 20))
        parts.append(part("Root", kit.tube([G(0, 0, 0.25), G(math.cos(a) * 0.55, math.sin(a) * 0.55, 0.02)], [0.16, 0.06], seg=5), mat(BARK_DARK)))
    top = pts[-1]
    tips = []
    for k in range(5):
        a = math.radians(k * 72 + rng.uniform(-25, 25))
        tip = (top[0] + math.cos(a) * 1.6, top[1] + math.sin(a) * 1.6, top[2] + rng.uniform(1.3, 2.0))
        mid = (top[0] + math.cos(a) * 0.7, top[1] + math.sin(a) * 0.7, top[2] + 0.9)
        parts.append(part("Limb", kit.tube([G(*top), G(*mid), G(*tip)], [0.16, 0.1, 0.05], seg=5), bark))
        tips.append(tip)
    # The crown: a broad low dome of clumps.
    centre = (top[0], top[1], top[2] + 1.6)
    edge = []
    for k in range(30):
        t = (k + 0.5) / 30
        polar = math.acos(1 - t * 1.1)
        az = k * 2.39996
        r = rng.uniform(0.75, 1.0)
        c = (centre[0] + math.sin(polar) * math.cos(az) * 2.3 * r, centre[1] + math.sin(polar) * math.sin(az) * 2.3 * r,
             centre[2] + math.cos(polar) * 0.9 * r)
        upper = math.cos(polar) > 0.3
        parts.append(clump("Leaves", rng.choice(leaves[:3]) if upper else leaves[3], c, rng.uniform(0.45, 0.65)))
        if math.sin(polar) > 0.6:
            edge.append(c)
    # The strands: hanging from the crown's rim nearly to the ground, a little swept one way.
    for k in range(46):
        c = rng.choice(edge)
        az = math.atan2(c[1] - centre[1], c[0] - centre[0]) + rng.uniform(-0.4, 0.4)
        start = (c[0] + math.cos(az) * 0.3, c[1] + math.sin(az) * 0.3, c[2] - 0.2)
        length = rng.uniform(2.2, start[2] - 0.5)
        end = (start[0] + math.cos(az) * 0.35 + 0.25, start[1] + math.sin(az) * 0.35, start[2] - length)
        midp = ((start[0] + end[0]) / 2 + math.cos(az) * 0.15, (start[1] + end[1]) / 2 + math.sin(az) * 0.15, (start[2] + end[2]) / 2)
        parts.append(part("Strand", kit.tube([G(*start), G(*midp), G(*end)], [0.09, 0.07, 0.03], seg=3), rng.choice(strand)))
    return [kit.join(parts, "HubWillow")]


def cypress():
    rng = kit.rng
    parts = []
    tones = [kit.mat("Cypress1", "#2f3c33"), kit.mat("Cypress2", "#38473b"), kit.mat("Cypress3", "#27322b"),
             kit.mat("CypressLight", "#455646")]
    parts.append(part("Trunk", kit.tube([G(0, 0, -0.1), G(0.05, 0, 1.2)], [0.2, 0.14], seg=6), mat(BARK)))
    height = rng.uniform(7.2, 8.4)
    for k in range(34):
        t = k / 33
        u = 0.7 + t * (height - 1.2)
        width = 0.85 * math.sin(math.pi * min(1.0, 0.25 + t * 0.85)) ** 0.8 * (1 - t * 0.55)
        a = k * 2.39996
        c = (math.cos(a) * width * 0.45, math.sin(a) * width * 0.45, u)
        light = t > 0.5 and rng.random() < 0.3
        parts.append(clump("Needles", tones[3] if light else rng.choice(tones[:3]), c, 0.35 + width * 0.45, squash=(1.0, 1.0, 1.35)))
    parts.append(part("Tip", kit.cone(5, 0.25, 0.0, 0.9), tones[1], M(G(0, 0, height + 0.2))))
    return [kit.join(parts, "HubCypress")]


def dead():
    rng = kit.rng
    parts = []
    wood = [mat(b) for b in BONE]

    def branch(start, direction, length, radius, depth):
        d = direction
        pts, rs = [start], [radius]
        p = start
        for k in range(3):
            d = (d[0] + rng.uniform(-0.35, 0.35), d[1] + rng.uniform(-0.35, 0.35), d[2] + rng.uniform(-0.1, 0.25))
            n = math.sqrt(sum(x * x for x in d))
            d = tuple(x / n for x in d)
            p = tuple(p[i] + d[i] * length / 3 for i in range(3))
            pts.append(p)
            rs.append(radius * (1 - (k + 1) / 3.6))
        parts.append(part("Limb", kit.tube([G(*q) for q in pts], rs, seg=5), wood[depth % 2], jitter=0.01))
        if depth < 2:
            for k in range(2 if depth else 3):
                at = pts[rng.randint(1, 3)]
                a = rng.uniform(0, 2 * math.pi)
                branch(at, (math.cos(a) * 0.8, math.sin(a) * 0.8, 0.6), length * 0.6, rs[-2] * 0.9, depth + 1)

    trunk = [(0, 0, -0.1), (0.2, 0.05, 1.2), (0.05, 0.25, 2.4), (0.3, 0.2, 3.2)]
    parts.append(part("Trunk", kit.tube([G(*p) for p in trunk], [0.3, 0.22, 0.17, 0.12], seg=6), wood[0], jitter=0.015))
    for k in range(4):
        a = math.radians(k * 90 + rng.uniform(-30, 30))
        parts.append(part("Root", kit.tube([G(0, 0, 0.2), G(math.cos(a) * 0.6, math.sin(a) * 0.6, 0.0)], [0.15, 0.05], seg=5), wood[1]))
    for k in range(3):
        a = math.radians(k * 120 + rng.uniform(-30, 30))
        start = trunk[2] if k else trunk[3]
        branch(start, (math.cos(a), math.sin(a), 0.9), 2.0, 0.12, 0)
    return [kit.join(parts, "HubDeadTree")]


def stump():
    rng = kit.rng
    parts = []
    parts.append(part("Stump", kit.cylinder(7, 0.34, 0.7), mat(BONE[1]), M(G(0, 0, 0.3)), jitter=0.04))
    parts.append(part("Splinters", kit.cone(5, 0.26, 0.05, 0.4), mat(BONE[0]), M(G(0.05, 0, 0.8), rot=(8, 4, 0)), jitter=0.05))
    for k in range(5):
        a = math.radians(k * 72 + rng.uniform(-20, 20))
        parts.append(part("Root", kit.tube([G(0, 0, 0.3), G(math.cos(a) * 0.75, math.sin(a) * 0.75, 0.0)], [0.15, 0.05], seg=5), mat(BONE[1])))
    return [kit.join(parts, "HubStump")]


def bush():
    rng = kit.rng
    tones = [kit.mat("Bush1", "#46533e"), kit.mat("Bush2", "#3d4937"), kit.mat("Bush3", "#52604a")]
    parts = []
    for k in range(9):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.0, 0.6)
        c = (math.cos(a) * r, math.sin(a) * r, 0.35 + rng.uniform(0, 0.5) * (1 - r))
        parts.append(clump("Leaves", rng.choice(tones), c, rng.uniform(0.35, 0.55)))
    return [kit.join(parts, "HubBush")]


def asphodel():
    rng = kit.rng
    parts = []
    leaf = [kit.mat("AsphodelLeaf1", "#6b7657"), kit.mat("AsphodelLeaf2", "#7a8464")]
    stalk = kit.mat("AsphodelStalk", "#7d8466")
    bloom = [kit.mat("AsphodelBloom", "#e9e1cd"), kit.mat("AsphodelBloomPink", "#e2cfc6")]
    for k in range(12):
        parts.append(blade("Leaf", rng.choice(leaf), (rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), 0.0),
                           rng.uniform(0.45, 0.7), 0.035, rng.uniform(25, 55), k * 30 + rng.uniform(-10, 10), curl=0.5))
    for k in range(rng.randint(3, 5)):
        a = rng.uniform(0, 2 * math.pi)
        foot = (math.cos(a) * 0.08, math.sin(a) * 0.08, 0.0)
        h = rng.uniform(0.75, 1.1)
        tip = (foot[0] + math.cos(a) * 0.12, foot[1] + math.sin(a) * 0.12, h)
        parts.append(part("Stalk", kit.tube([G(*foot), G(*tip)], [0.015, 0.01], seg=4), stalk))
        # The flowers: small pale stars up the top third of the stalk.
        for j in range(7):
            t = 0.62 + j * 0.055
            at = (foot[0] + (tip[0] - foot[0]) * t + rng.uniform(-0.05, 0.05), foot[1] + (tip[1] - foot[1]) * t + rng.uniform(-0.05, 0.05), h * t)
            parts.append(part("Bloom", kit.ico(1, rng.uniform(0.04, 0.06)), rng.choice(bloom), M(G(*at), scale=(1.2, 1.2, 0.6))))
    return [kit.join(parts, "HubAsphodel")]


def poppies():
    rng = kit.rng
    parts = []
    leaf = kit.mat("PoppyLeaf", "#5e6a4c")
    stalk = kit.mat("PoppyStalk", "#6a7552")
    petals = [kit.mat("Poppy1", "#8f3a33"), kit.mat("Poppy2", "#7a2f2c")]
    heart = kit.mat("PoppyHeart", "#1f1a1a")
    for k in range(6):
        parts.append(blade("Leaf", leaf, (0, 0, 0), rng.uniform(0.2, 0.3), 0.04, rng.uniform(40, 70), k * 60 + rng.uniform(-15, 15)))
    for k in range(rng.randint(4, 6)):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.05, 0.3)
        foot = (math.cos(a) * r, math.sin(a) * r, 0.0)
        h = rng.uniform(0.4, 0.65)
        tip = (foot[0] + rng.uniform(-0.08, 0.08), foot[1] + rng.uniform(-0.08, 0.08), h)
        parts.append(part("Stalk", kit.tube([G(*foot), G(*tip)], [0.012, 0.008], seg=4), stalk))
        parts.append(part("Cup", kit.cone(6, 0.03, 0.09, 0.08), rng.choice(petals), M(G(tip[0], tip[1], h + 0.03))))
        parts.append(part("Heart", kit.ico(1, 0.025), heart, M(G(tip[0], tip[1], h + 0.07))))
    return [kit.join(parts, "HubPoppies")]


def grass():
    rng = kit.rng
    parts = []
    tones = [kit.mat("HubGrass1", "#5f6a4b"), kit.mat("HubGrass2", "#69734f"), kit.mat("HubGrass3", "#56603f"),
             kit.mat("HubGrassDry", "#8a8a62")]
    for k in range(16):
        material = tones[3] if rng.random() < 0.2 else rng.choice(tones[:3])
        parts.append(blade("Blade", material, (rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12), 0.0),
                           rng.uniform(0.35, 0.7), 0.03, rng.uniform(10, 45), rng.uniform(0, 360), curl=0.4))
    return [kit.join(parts, "HubGrass")]


def fern():
    rng = kit.rng
    parts = []
    tones = [kit.mat("Fern1", "#4f6045"), kit.mat("Fern2", "#5a6b4b")]
    for k in range(8):
        a = math.radians(k * 45 + rng.uniform(-12, 12))
        length = rng.uniform(0.6, 0.85)
        pts = [(0, 0, 0.05), (math.cos(a) * length * 0.45, math.sin(a) * length * 0.45, 0.42),
               (math.cos(a) * length, math.sin(a) * length, 0.15)]
        material = rng.choice(tones)
        parts.append(part("Rib", kit.tube([G(*p) for p in pts], [0.015, 0.012, 0.005], seg=3), material))
        # Leaflets along it, flattened.
        for j in range(5):
            t = 0.25 + j * 0.15
            p = (pts[0][0] + (pts[2][0] - pts[0][0]) * t, pts[0][1] + (pts[2][1] - pts[0][1]) * t,
                 0.05 + 0.37 * math.sin(math.pi * t) * 1.05)
            s = 0.17 * (1 - t * 0.6)
            parts.append(part("Leaflet", kit.ico(1, 1.0), material, M(G(*p), rot=(0, 0, -math.degrees(a)), scale=(s * 0.45, s, 0.02))))
    return [kit.join(parts, "HubFern")]


def reeds():
    rng = kit.rng
    parts = []
    stalk = [kit.mat("Reed1", "#7d7752"), kit.mat("Reed2", "#6b6746"), kit.mat("Reed3", "#8a8560")]
    head = kit.mat("Bulrush", "#4b3a2b")
    for k in range(18):
        foot = (rng.uniform(-0.45, 0.45), rng.uniform(-0.45, 0.45), -0.4)
        h = rng.uniform(1.1, 1.8)
        lean = rng.uniform(-0.15, 0.15)
        tip = (foot[0] + lean, foot[1] + rng.uniform(-0.15, 0.15), h)
        parts.append(part("Stalk", kit.tube([G(*foot), G(*tip)], [0.02, 0.008], seg=4), rng.choice(stalk)))
        if rng.random() < 0.3:
            t = 0.82
            at = (foot[0] + (tip[0] - foot[0]) * t, foot[1] + (tip[1] - foot[1]) * t, foot[2] + (h - foot[2]) * t)
            parts.append(part("Head", kit.cylinder(6, 0.045, 0.24), head, M(G(*at), rot=(math.degrees(lean) * 0.6, 0, 0))))
    for k in range(7):
        parts.append(blade("Leaf", rng.choice(stalk), (rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), -0.3),
                           rng.uniform(0.9, 1.4), 0.03, rng.uniform(10, 35), rng.uniform(0, 360), curl=0.7))
    return [kit.join(parts, "HubReeds")]


def lilies():
    rng = kit.rng
    parts = []
    pads = [kit.mat("LilyPad1", "#4c5d43"), kit.mat("LilyPad2", "#56684a")]
    flower = kit.mat("LilyFlower", "#e8dfd2")
    flower_heart = kit.mat("LilyHeart", "#d6b56a")
    for k in range(7):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.0, 1.0)
        size = rng.uniform(0.22, 0.42)
        c = (math.cos(a) * r, math.sin(a) * r, 0.03)
        # A pad: a flat disc with its notch (a wedge left out).
        notch = rng.uniform(0, 360)
        outline = []
        for j in range(13):
            ang = math.radians(notch + 25 + j * (310 / 12))
            outline.append((math.cos(ang) * size, math.sin(ang) * size))
        outline.append((0.0, 0.0))
        parts.append(part("Pad", kit.prism([(-x, -y) for x, y in outline], 0.015), rng.choice(pads), M(G(*c))))
        if rng.random() < 0.35:
            for j in range(6):
                ang = math.radians(j * 60)
                parts.append(part("Petal", kit.ico(1, 1.0), flower,
                                  M(G(c[0] + math.cos(ang) * 0.05, c[1] + math.sin(ang) * 0.05, 0.08), rot=(0, 30, -math.degrees(ang)), scale=(0.07, 0.035, 0.035))))
            parts.append(part("Heart", kit.ico(1, 0.035), flower_heart, M(G(c[0], c[1], 0.1))))
    return [kit.join(parts, "HubLilies")]


SHORE_STONE = ("ShoreStone1", "#a9a59d"), ("ShoreStone2", "#958f86"), ("ShoreStone3", "#b8b2a6"), ("ShoreStoneWet", "#77746e")  # (pale: small facets mostly face away from the moon)


def pebbles():
    """Small stones, scattered within ~0.6 m: flattened, faceted (a plain icosahedron each), their tones by chance."""
    rng = kit.rng
    tones = [mat(t) for t in SHORE_STONE]
    parts = []
    for _ in range(rng.randint(5, 9)):
        a, r = rng.uniform(0, 2 * math.pi), 0.6 * math.sqrt(rng.random())
        size = rng.uniform(0.05, 0.16)
        tone = tones[3] if rng.random() < 0.15 else rng.choice(tones[:3])
        parts.append(part("Pebble", kit.ico(0, size), tone,
                          M(G(math.cos(a) * r, math.sin(a) * r, size * 0.15), rot=(rng.uniform(0, 30), rng.uniform(0, 30), rng.uniform(0, 360)),
                            scale=(rng.uniform(1.0, 1.5), rng.uniform(0.8, 1.2), rng.uniform(0.45, 0.65))), jitter=0.15 * size))
    return [kit.join(parts, "HubPebbles")]


def stones():
    """Two or three bigger stones, half sunk."""
    rng = kit.rng
    tones = [mat(t) for t in SHORE_STONE]
    parts = []
    for _ in range(rng.randint(2, 3)):
        a, r = rng.uniform(0, 2 * math.pi), rng.uniform(0.0, 0.5)
        size = rng.uniform(0.16, 0.34)
        parts.append(part("Stone", kit.ico(1, size), rng.choice(tones[:3]),
                          M(G(math.cos(a) * r, math.sin(a) * r, size * 0.1), rot=(rng.uniform(0, 30), rng.uniform(0, 30), rng.uniform(0, 360)),
                            scale=(rng.uniform(1.0, 1.4), rng.uniform(0.8, 1.1), rng.uniform(0.55, 0.75))), jitter=0.12 * size))
    return [kit.join(parts, "HubStones")]


def ivy():
    """A patch of ivy to set against a wall (2026-11-30, the respite's houses dressed as the Ferryman's hut is: the user,
    "Grass tufts around, vines, etc."): three vines climbing from the ground up a wall in the plane y = 0, wandering, side
    shoots, flat pointed leaves lying on the wall, just off it (-y: its face, out from the wall). The builder sets it
    at a wall's foot facing out. The hut's ivy tones (ferryman_hut.py)."""
    rng = kit.rng
    leaves = [kit.mat("HubIvy1", "#4c5b3a"), kit.mat("HubIvy2", "#5b6c44"), kit.mat("HubIvy3", "#6c7c4f")]
    stem_mat = kit.mat("HubIvyStem", "#4a3d30")
    parts = []

    def leaf(x, z, size):
        a = rng.uniform(-50, 50)
        parts.append(part("Leaf", kit.ico(1, 1.0), rng.choice(leaves), M((x, -0.03 - rng.uniform(0, 0.02), z), rot=(0, a, 0),
                                                                        scale=(size * 0.55, 0.012, size)), jitter=0.0))

    def vine(x, height, width):
        pts = [(x, -0.02, 0.0)]
        while pts[-1][2] < height:
            px, _, pz = pts[-1]
            pts.append((px + rng.uniform(-0.12, 0.12), -0.02, pz + rng.uniform(0.16, 0.26)))
        parts.append(part("Stem", kit.tube(pts, [width] + [width * 0.8] * (len(pts) - 2) + [0.004], seg=4), stem_mat))
        for i, (px, _, pz) in enumerate(pts[1:]):
            for _ in range(rng.randint(2, 4)):
                leaf(px + rng.uniform(-0.09, 0.09), pz + rng.uniform(-0.06, 0.06), rng.uniform(0.07, 0.11))
            if i % 3 == 1:   # (a side shoot)
                d = rng.choice((-1, 1))
                shoot = [(px, -0.02, pz), (px + d * 0.18, -0.02, pz + 0.08), (px + d * 0.34, -0.02, pz + 0.05)]
                parts.append(part("Shoot", kit.tube(shoot, [width * 0.6, width * 0.45, 0.003], seg=3), stem_mat))
                for sx, _, sz in shoot[1:]:
                    leaf(sx, sz, rng.uniform(0.06, 0.09))

    vine(0.0, rng.uniform(1.7, 2.2), 0.016)
    vine(-0.32, rng.uniform(0.9, 1.4), 0.012)
    vine(0.3, rng.uniform(1.1, 1.6), 0.012)
    return [kit.join(parts, "HubIvy")]


def build(variant):
    return {"willow": willow, "cypress": cypress, "dead": dead, "stump": stump, "bush": bush, "asphodel": asphodel,
            "poppies": poppies, "grass": grass, "fern": fern, "reeds": reeds, "lilies": lilies, "pebbles": pebbles,
            "stones": stones, "ivy": ivy}[variant]()
