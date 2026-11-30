"""The Ferryman's hut: where the game begins, the Apprentice climbing up into it through the trapdoor in its floor.

2026-11-23 it was rebuilt bigger (the user: "it should feel like a strange home"): a main room 7.6 x 6 m, a lean-to on
the east (his bed's corner) with a round window and an iron stovepipe, the frame leaning a little east, the roof
lopsided (its ridge north of the middle, sagging, rising to the east), a chimney out of the west end, the Ferryman's mark
for a weather vane. Then it was painted with generated textures and filled with generated things.

2026-11-25 (the user: the textured hut was distracting; "make the house in the old version, with dark wooden planks
that were simple. Just like how the bridge/jetty to the boat looks", the planks not upright) it's built in the
jetty's style: flat-toned planks (the jetty's own three browns, masonry.PLANKS, and its beams' brown), no textures.
The walls are clad in lapped weatherboards, each board's foot over the top of the one below, as a clinker-built boat's
strakes are (the Ferryman built his house as he builds boats; and the laps' shadow lines read from the game camera).
Its roof long boards in the old hut's greys, stone in the quay's. Then (the user: "more rickety and not as
symmetrical... a bit too perfect") it was racked and lopsided: leaning east and its east end north, the north eave
lower, the gables' overhangs unlike, the ridge sagging, boards not level, ends ragged, a few missing or patched,
the roof's boards warped and ragged at the edges, the chimney leaning. The generated things are
gone (the user: their style is to be found step by step later): what's left is code: the door, the windows, a stone
hearth, the trapdoor's lid, two stools.

Variants (game directions: e east, n north, u up; origin at the centre of the main room's floor, on the ground):
  "ground"  the footing, the floor (the trapdoor's opening and its shaft), the walls up to the eaves, but the south walls
            only to the rail at 1.05 m (the rest is the roof's), the corner posts, the west window, the hearth.
  "roof"    what fades while you're inside (Storeys): the roof and gables, the chimney, the stovepipe, the weather vane,
            the south walls above the rail (so the camera sees the whole room from the south), the door, the south window.
  "hatch"   the trapdoor's lid, hinged along its north edge at the origin, lying south of it (the builder throws it open).
  "stool"   a three-legged stool.

Where the stools go (THINGS), the light the game gives the hut (LAMPS) and the floor's outline (for Storeys) are written
to Art/Models/Environment/ferryman_hut.places.json for the scene builder (MainSceneBuilder.HubHutWithin)."""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

VARIANTS = ["ground", "roof", "hatch", "stool"]

FLOOR = 0.32                     # the floor above the ground
E0, E1, N0, N1 = -3.8, 3.8, -3.0, 3.0      # the main room's outer walls
X1, XN0, XN1 = 6.2, -1.6, 2.2               # the lean-to: out to e X1, from n XN0 to XN1
T = 0.2                          # wall thickness (weatherboards, a dark core, the lining)
EAVES = 2.6                      # the main walls' top above the floor
RIDGE_N, RIDGE = 0.4, 5.0        # the main roof's ridge: off the middle (north of it), its height above the floor
SAG, RISE = 0.17, 0.15           # the ridge sags in its middle, and rises to the east end
N_DROP = 0.4                     # the north eave this much lower than the south's (the roof lopsided)
X_HIGH, X_LOW = 3.0, 2.05        # the lean-to's roof: high against the main wall, low at its east wall
OVER = 0.6                       # the eaves' overhang
GABLE_W, GABLE_E = 0.28, 0.62    # the gables' overhangs, west and east (not alike)
LEAN = 0.032                     # the frame leans east this much per metre up...
RACK = 0.022                     # ...and its east end north this much (the frame racked: nothing square)
RAIL = 1.05                      # the south walls' cut (above the floor): above it, the roof's (fades inside)
HATCH = (0.7, 1.7, 0.1, 1.1)     # the trapdoor's opening in the floor (e0, e1, n0, n1)
DOOR = (-0.6, 0.6, 2.1)          # the south door: its span and height
WINDOWS = {                      # each window's opening (along the wall a0, a1; up it b0, b1, above the floor)
    "south": (2.0, 2.8, 1.12, 2.0),    # (above the rail: the roof's, it fades)
    "west": (1.25, 2.05, 0.95, 1.83),
}
ARCH = (-0.9, 1.7, 2.1)          # the opening from the main room into the lean-to (n span, height)
PORTHOLE = (0.3, 1.45, 0.34)     # the lean-to's round window on its east wall (n, height, radius)
CHIMNEY = (-3.25, -0.4)          # the chimney stack (e, n): over the hearth, against the west wall
WALL_FOOT = FLOOR - 0.04         # the walls' boards start here (a hair over the footing's top)
COURSE = (FLOOR + RAIL - WALL_FOOT) / 5    # a weatherboard's face showing (five courses to the rail; twelve to the eaves)
LAP = 0.045                      # ...and how far it runs up behind the next
SHINGLE, SHINGLE_LAP = 0.32, 0.1   # a roof board's course showing, and its lap under the next

# Flat tones: the jetty's planks and beams (jetty.py, masonry.PLANKS), the old hut's shingles' greys for the roof's
# boards (hub.py), the quay's stone; dull iron for the stovepipe and vane (a _Metal glint lit them orange).
PLANKS = ["Plank1", "Plank2", "Plank3"]
SHINGLES = ["HutShingle1", "HutShingle2", "HutShingle3"]
STONES = ["WallStone1", "WallStone2", "WallStone3"]
COLOURS = {
    "Plank1": "#6e5746", "Plank2": "#5f4b3d", "Plank3": "#7a6250", "PlankDark": "#4e4035", "Beam": "#46382e",
    "HutDoor": "#5c4a3b",
    "HutShingle1": "#8c8277", "HutShingle2": "#9a8f82", "HutShingle3": "#7e756b", "HutMoss": "#646b52",
    "WallStone1": "#6f6b66", "WallStone2": "#7b766f", "WallStone3": "#65615d", "CapStone": "#8e887d",
    "HutCore": "#0b0a0a", "HutShaft": "#050506", "HutIron_Metal": "#2b2a29", "HutIron": "#2b2a29",
    "HutPorthole_Glow": "#ffbe73", "HutWindow_Glow": "#ffbe73", "HutEmbers_Glow": "#ff7a32", "HutNightGlass": "#1b2330",
    # (the window box: the island's own flowers' tones, hub_foliage's poppies and asphodel)
    "HutSoil": "#2a221c", "BoxLeaf1": "#5e6a4c", "BoxLeaf2": "#4f5a40", "BoxStalk": "#6a7552",
    "BoxPoppy1": "#a8443a", "BoxPoppy2": "#8f3a33", "BoxPoppyHeart": "#1f1a1a", "BoxAsphodel": "#e9e1cd",
    # (his things, 2026-11-26: a rug, clay jars and bottles, a cot's straw, blanket and pillow, a lantern's glass, rope)
    "HutRug1": "#6b3a32", "HutRug2": "#4a2a26", "HutClay1": "#8a5a3e", "HutClay2": "#6e4a36", "HutBottle": "#3f5a4e",
    "HutStraw": "#8a7a58", "HutBlanket": "#4c5266", "HutBlanket2": "#3c4152", "HutPillow": "#b3a88f",
    "HutLantern_Glow": "#ffbe73", "HutRope": "#9a8259", "HutPaper": "#d9cfb4", "HutInk": "#1a1820",
    # (moss and ivy, 2026-11-26: the moss in three greens round the roof's old HutMoss; the ivy darker, its stems brown)
    # (first tries read as dark stones on the roof: lighter, yellower, flat)
    "HutMoss2": "#6f7d45", "HutMoss3": "#8a9655", "HutMoss4": "#5f6c3c", "Ivy1": "#4c5b3a", "Ivy2": "#5b6c44", "Ivy3": "#6c7c4f",
    "IvyStem": "#4a3e32",
}

rng = random.Random(1125)


def plank():
    return "PlankDark" if rng.random() < 0.1 else rng.choice(PLANKS)


# ---------------------------------------------------------------- one mesh, built face by face

class Build:
    """Faces in game directions, each its own corners (flat-shaded), with their materials."""

    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.mats = []

    def mat(self, name):
        if name not in self.mats:
            self.mats.append(name)
        return self.mats.index(name)

    def face(self, pts, mat):
        pts = [Vector(p) for p in pts]
        vs = [self.bm.verts.new(p) for p in pts]
        try:
            f = self.bm.faces.new(vs)
        except ValueError:
            return
        f.material_index = self.mat(mat)
        n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
        ax = max(range(3), key=lambda k: abs(n[k]))   # (a flat projection: the tones are flat, the UVs only for the import)
        for loop, p in zip(f.loops, pts):
            loop[self.uv].uv = (p.y, p.z) if ax == 0 else (p.x, p.z) if ax == 1 else (p.x, p.y)

    def solid(self, P, mat):
        """A six-sided solid: P its bottom four corners (in order round) and the four above them; every face out."""
        c = sum(P, Vector()) / 8
        for idx in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            pts = [P[i] for i in idx]
            n = (pts[1] - pts[0]).cross(pts[2] - pts[0]) + (pts[2] - pts[0]).cross(pts[3] - pts[0])
            if n.dot(sum(pts, Vector()) / 4 - c) < 0:
                pts.reverse()
            self.face(pts, mat)

    def object(self, name):
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        for m in self.mats:
            ob.data.materials.append(kit.mat(m, COLOURS[m]))
        # (game directions to Blender's: east is -x, north -y, as the kit's environment models)
        me.transform(Matrix.Rotation(math.pi, 4, "Z"))
        me.update()
        return ob


def lean(p):
    """The frame leans east: everything above the footing shifted by how high it is."""
    e, n, u = p
    h = max(0.0, u - FLOOR)
    return Vector((e + LEAN * h, n + RACK * h * (e - E0) / (X1 - E0), u))


def V3(*a):
    return Vector(a)


# ---------------------------------------------------------------- pieces

def board(b, start, along, across, out, length, width, thick, mat=None, leaned=True):
    """A straight board: from `start` (the middle of its end) along `along` for `length`, `width` across, `thick` out."""
    along, across, out = along.normalized(), across.normalized(), out.normalized()
    start = Vector(start)
    ring = [start - across * width / 2 - out * thick / 2, start + across * width / 2 - out * thick / 2,
            start + across * width / 2 + out * thick / 2, start - across * width / 2 + out * thick / 2]
    end = [p + along * length for p in ring]
    P = ring + end
    b.solid([lean(p) for p in P] if leaned else P, mat or plank())


def beam(b, p0, p1, w, h, mat="Beam", sag=0.0, up=V3(0, 0, 1), segs=3, leaned=True):
    """A squared timber from p0 to p1, w wide, h deep (up), sagging `sag` in its middle."""
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    along = d.normalized()
    side = up.cross(along)
    side = side.normalized() if side.length > 1e-6 else V3(1, 0, 0)
    upv = along.cross(side).normalized()
    rings = []
    for i in range(segs + 1):
        t = i / segs
        c = p0 + d * t - upv * sag * math.sin(math.pi * t)
        ring = [c - side * w / 2 - upv * h / 2, c + side * w / 2 - upv * h / 2, c + side * w / 2 + upv * h / 2, c - side * w / 2 + upv * h / 2]
        rings.append([lean(p) for p in ring] if leaned else ring)
    for r0, r1 in zip(rings, rings[1:]):
        b.solid(r0 + r1, mat)


def block(b, e0, e1, n0, n1, u0, u1, mat, leaned=False, jitter=0.0):
    """A box (its top corners jittered a little: stone)."""
    def corner(e, n, u, top):
        j = (lambda: rng.uniform(-jitter, jitter)) if jitter else (lambda: 0.0)
        p = V3(e + j(), n + j(), u + (j() if top else 0.0))
        return lean(p) if leaned else p
    P = [corner(e0, n0, u0, False), corner(e1, n0, u0, False), corner(e1, n1, u0, False), corner(e0, n1, u0, False),
         corner(e0, n0, u1, True), corner(e1, n0, u1, True), corner(e1, n1, u1, True), corner(e0, n1, u1, True)]
    b.solid(P, mat)


def stones(b, e0, e1, n0, n1, u0, u1, size=(0.45, 0.9), mat=None):
    """A run of stones along the run's longer side, each its own length and tone."""
    along_e = (e1 - e0) >= (n1 - n0)
    a0, a1 = (e0, e1) if along_e else (n0, n1)
    a = a0
    while a < a1 - 1e-3:
        w = min(rng.uniform(*size), a1 - a)
        if a1 - (a + w) < 0.2:
            w = a1 - a
        top = u1 + rng.uniform(-0.025, 0.03)
        m = mat or rng.choice(STONES)
        if along_e:
            block(b, a + 0.004, a + w - 0.004, n0, n1, u0, top, m, jitter=0.012)
        else:
            block(b, e0, e1, a + 0.004, a + w - 0.004, u0, top, m, jitter=0.012)
        a += w


# ---------------------------------------------------------------- walls

def span_above(top, a0, a1, u):
    """Where along a wall (a0..a1) its top is at or above u: one run (the tops are flat, sloping or a gable's tent)."""
    n = max(2, int((a1 - a0) / 0.01))
    inside = [a0 + (a1 - a0) * k / n for k in range(n + 1) if top(a0 + (a1 - a0) * k / n) >= u]
    return (inside[0], inside[-1]) if inside else None


def wall(b, axis, fixed, a0, a1, u0, top, outward, openings=(), lining=True):
    """A wall along `axis` ("e": n fixed, running east; "n": e fixed, running north) from a0 to a1, from u0 to top(a)
    (its top: the eaves, the lean-to's roof, or the roof's line on a gable). Outside, weatherboards laid across, lapped
    (courses counted from WALL_FOOT on every wall, so a wall cut in two (the south walls at the rail) runs on); their
    ends follow a gable's slope. Inside, a lining of boards laid across; between them a dark core. `outward`: +1 or -1
    along the other axis. `openings`: (a0, a1, b0, b1) along the wall and up it."""
    def P(a, u, off):
        return V3(a, fixed + outward * off, u) if axis == "e" else V3(fixed + outward * off, a, u)
    top_max = max(top(a0 + (a1 - a0) * k / 40) for k in range(41))
    # The core: a dark slab inside the boards (whole: the colliders' wall), cut round the openings.
    steps = max(2, int((a1 - a0) / 0.25))
    for i in range(steps):
        s0, s1 = a0 + (a1 - a0) * i / steps, a0 + (a1 - a0) * (i + 1) / steps
        hi = min(top(s0), top(s1))
        pieces = [(u0, hi)]
        for o in openings:
            if o[0] - 0.02 < (s0 + s1) / 2 < o[1] + 0.02:
                pieces = [(p0, min(p1, o[2])) for p0, p1 in pieces if min(p1, o[2]) - p0 > 0.04] + \
                         [(max(p0, o[3]), p1) for p0, p1 in pieces if p1 - max(p0, o[3]) > 0.04]
        for lo, hi in pieces:
            if hi - lo < 0.01:   # (a gable's foot where the roof's below it: nothing)
                continue
            c0, c1 = fixed + outward * (-T / 2 + 0.05), fixed + outward * (T / 2 - 0.05)
            if axis == "e":
                block(b, s0, s1, min(c0, c1), max(c0, c1), lo, hi, "HutCore", leaned=True)
            else:
                block(b, min(c0, c1), max(c0, c1), s0, s1, lo, hi, "HutCore", leaned=True)
    # Holes (the user: "there should be planks missing here and there"): a patch or two of a wall where a few courses
    # are broken out, each course's ends ragged round it; the dark core behind.
    holes = []
    length = a1 - a0
    for _ in range(rng.choice((0, 1, 1, 2)) if length > 2.0 else (1 if rng.random() < 0.35 else 0)):
        hw = rng.uniform(0.25, 0.7)
        ha = rng.uniform(a0 + hw + 0.25, a1 - hw - 0.25) if length > 2 * hw + 0.6 else (a0 + a1) / 2
        base = max(u0, FLOOR)
        hu0 = rng.uniform(base + 0.15, max(base + 0.2, min(top(ha - hw), top(ha + hw)) - 0.6))
        hu1 = hu0 + COURSE * rng.choice((1, 1, 2, 2, 3))
        if hu1 > min(top(ha - hw), top(ha + hw)) - 0.1:
            continue
        if any(o[0] - 0.3 < ha + hw and ha - hw < o[1] + 0.3 and o[2] - 0.3 < hu1 and hu0 < o[3] + 0.3 for o in openings):
            continue
        holes.append((ha - hw, ha + hw, hu0, hu1))
    # Outside: weatherboards, course on course.
    k = 0
    while True:
        lo = WALL_FOOT + k * COURSE + (rng.uniform(-0.012, 0.012) if k else 0.0)   # (the courses not quite level)
        k += 1
        if lo >= top_max - 0.03:
            break
        hi = lo + COURSE + LAP
        if hi <= u0:
            continue
        lo = max(lo, u0)
        hi = min(hi, top_max)
        bottom = span_above(top, a0, a1, lo + 0.01)
        upper = span_above(top, a0, a1, hi - 1e-4)
        if bottom is None:
            break
        if upper is None:
            mid = (bottom[0] + bottom[1]) / 2
            upper = (mid, mid)
        runs = [(bottom, upper)]
        cuts = list(openings) + [(h0 - rng.uniform(-0.15, 0.25), h1 + rng.uniform(-0.15, 0.25), h2, h3)
                                 for h0, h1, h2, h3 in holes if h2 < (lo + hi) / 2 < h3]
        for o in cuts:
            if o[2] < hi and o[3] > lo:
                cut = []
                for (bl, br), (tl, tr) in runs:
                    if o[1] <= min(bl, tl) or o[0] >= max(br, tr):   # (not across this run)
                        cut.append(((bl, br), (tl, tr)))
                        continue
                    if min(br, o[0]) - bl > 0.06 and min(tr, o[0]) - tl > 0.06:
                        cut.append(((bl, min(br, o[0])), (tl, min(tr, o[0]))))
                    if br - max(bl, o[1]) > 0.06 and tr - max(tl, o[1]) > 0.06:
                        cut.append(((max(bl, o[1]), br), (max(tl, o[1]), tr)))
                runs = cut
        for (bl, br), (tl, tr) in runs:
            # Its boards: each 1.8 to 3.4 m, butted end to end, each its own tone, a hair proud or shy.
            joints = [min(bl, tl) - 1.0]
            a = min(bl, tl) + rng.uniform(0.6, 2.6)
            while a < max(br, tr) - 0.5:
                joints.append(a)
                a += rng.uniform(1.8, 3.4)
            joints.append(max(br, tr) + 1.0)
            for j0, j1 in zip(joints, joints[1:]):
                b0, b1 = max(bl, j0 + 0.003), min(br, j1 - 0.003)
                t0, t1 = max(tl, j0 + 0.003), min(tr, j1 - 0.003)
                if b1 - b0 < 0.04 and t1 - t0 < 0.04:
                    continue
                t1 = max(t1, t0)
                b1 = max(b1, b0)
                if rng.random() < 0.06 and lo > u0 + 0.1:   # (one gone: the dark core shows)
                    continue
                # (rickety: a board's ends past the wall's corner, cut long or short; each end a little up or down;
                #  one end standing off the wall more than the other)
                if b0 <= a0 + 1e-3 and t0 <= a0 + 0.05:
                    d = rng.uniform(-0.02, 0.09)
                    b0, t0 = b0 - d, t0 - d
                if b1 >= a1 - 1e-3 and t1 >= a1 - 0.05:
                    d = rng.uniform(-0.02, 0.09)
                    b1, t1 = b1 + d, t1 + d
                dl, dr = rng.uniform(-0.018, 0.018), rng.uniform(-0.018, 0.018)
                ol, orr = rng.uniform(-0.005, 0.012), rng.uniform(-0.005, 0.012)
                back = T / 2 - 0.02
                pts = [P(b0, lo + dl, back), P(b1, lo + dr, back), P(t1, hi + dr, back), P(t0, hi + dl, back),
                       P(b0, lo + dl, T / 2 + 0.042 + ol), P(b1, lo + dr, T / 2 + 0.042 + orr),
                       P(t1, hi + dr, T / 2 + 0.008 + orr), P(t0, hi + dl, T / 2 + 0.008 + ol)]
                b.solid([lean(p) for p in pts], plank())
    # Patches: a board or two nailed on at a slant over a split, clear of the openings.
    along_v = V3(1, 0, 0) if axis == "e" else V3(0, 1, 0)
    out_v = V3(0, outward, 0) if axis == "e" else V3(outward, 0, 0)
    for _ in range(rng.randint(0, 2) if a1 - a0 > 2.5 else 0):
        pa = rng.uniform(a0 + 0.4, a1 - 1.3)
        pu = rng.uniform(max(u0, FLOOR) + 0.3, max(max(u0, FLOOR) + 0.35, min(top(pa), top(pa + 1.0)) - 0.5))
        if any(o[0] - 0.4 < pa + 0.5 and pa < o[1] + 0.4 and o[2] - 0.5 < pu < o[3] + 0.3 for o in openings):
            continue
        ang = math.radians(rng.uniform(10, 28)) * rng.choice((-1, 1))
        d = along_v * math.cos(ang) + V3(0, 0, 1) * math.sin(ang)
        board(b, P(pa, pu, T / 2 + 0.065), d, d.cross(out_v), out_v, rng.uniform(0.7, 1.1), rng.uniform(0.15, 0.2), 0.03,
              mat="PlankDark")
    # Inside: boards laid across, in long runs.
    if lining:
        u = max(u0, FLOOR) + 0.005
        while u < max(top(a0), top(a1)) - 0.05:
            h = rng.uniform(0.3, 0.36)
            a = a0 + T / 2 - rng.uniform(0.0, 1.2)
            while a < a1 - T / 2 - 0.05:
                length = rng.uniform(2.6, 4.0)
                lo, hi = max(a, a0 + T / 2 + 0.01), min(a + length, a1 - T / 2 - 0.01)
                if hi - lo > 0.25 and u + h < min(top(lo), top(hi)) - 0.02:
                    pieces = [(lo, hi)]
                    for o in openings:
                        if o[2] - 0.02 < u + h / 2 < o[3] + 0.02:
                            pieces = [(p0, min(p1, o[0])) for p0, p1 in pieces if min(p1, o[0]) - p0 > 0.12] + \
                                     [(max(p0, o[1]), p1) for p0, p1 in pieces if p1 - max(p0, o[1]) > 0.12]
                    along_v = V3(1, 0, 0) if axis == "e" else V3(0, 1, 0)
                    out_v = V3(0, outward, 0) if axis == "e" else V3(outward, 0, 0)
                    for p0, p1 in pieces:
                        board(b, P(p0, u + h / 2, -T / 2 + 0.022), along_v, V3(0, 0, 1), -out_v, p1 - p0, h - 0.012, 0.035)
                a += length + 0.008
            u += h


def frame_opening(b, axis, fixed, a0, a1, b0, b1, sill=True):
    """An opening's frame: two jambs, a lintel, a sill."""
    def P(a, u):
        return V3(a, fixed, u) if axis == "e" else V3(fixed, a, u)
    across = V3(0, 1, 0) if axis == "e" else V3(1, 0, 0)
    for a in (a0 - 0.06, a1 + 0.06):
        beam(b, P(a, b0), P(a + rng.uniform(-0.015, 0.015), b1 + 0.06), 0.12, T + 0.1, up=across, segs=1)
    tilt = rng.uniform(0.02, 0.045) * rng.choice((-1, 1))   # (the lintel crooked, the sill too)
    beam(b, P(a0 - 0.16 - rng.uniform(0, 0.1), b1 + 0.07 + tilt), P(a1 + 0.16 + rng.uniform(0, 0.1), b1 + 0.07 - tilt), T + 0.12, 0.14, segs=1)
    if sill:
        beam(b, P(a0 - 0.12, b0 - 0.035 - tilt * 0.6), P(a1 + 0.12, b0 - 0.035 + tilt * 0.6), T + 0.16, 0.07, segs=1)


def window(b, side):
    """A window: its frame, warm glass in the middle of the wall, a cross of bars, the shutters open flat outside."""
    a0, a1, w0, w1 = WINDOWS[side]
    lo, hi = FLOOR + w0, FLOOR + w1
    if side == "south":
        fixed, outward, axis = N0 + T / 2, -1, "e"
    else:
        fixed, outward, axis = E0 + T / 2, -1, "n"

    def P(a, u, off=0.0):
        return V3(a, fixed + outward * off, u) if axis == "e" else V3(fixed + outward * off, a, u)
    frame_opening(b, axis, fixed, a0, a1, lo, hi)
    # The glass: warm seen from outside (lit within), the night's dark seen from inside; the two faces apart (one plane
    # held both, and they flickered: the user, 2026-11-25).
    warm = [lean(P(a0, lo, 0.015)), lean(P(a1, lo, 0.015)), lean(P(a1, hi, 0.015)), lean(P(a0, hi, 0.015))]
    night = [lean(P(a0, lo, -0.015)), lean(P(a1, lo, -0.015)), lean(P(a1, hi, -0.015)), lean(P(a0, hi, -0.015))]
    outside = (V3(0, outward, 0) if axis == "e" else V3(outward, 0, 0))
    if (warm[1] - warm[0]).cross(warm[3] - warm[0]).dot(outside) < 0:
        warm.reverse()
    else:
        night.reverse()
    b.face(warm, "HutWindow_Glow")
    b.face(night, "HutNightGlass")
    across = V3(0, 1, 0) if axis == "e" else V3(1, 0, 0)
    beam(b, P((a0 + a1) / 2, lo), P((a0 + a1) / 2, hi), 0.05, 0.06, up=across, segs=1)
    beam(b, P(a0, (lo + hi) / 2 + 0.05), P(a1, (lo + hi) / 2 + 0.05), 0.06, 0.05, segs=1)
    # The shutters, swung open against the boards either side: three boards each and a batten.
    half = (a1 - a0) / 2 + 0.04
    for s0 in (a0 - 0.14 - half, a1 + 0.14):
        for k in range(3):
            c0 = s0 + k * half / 3
            off0, off1 = T / 2 + 0.05, T / 2 + 0.085
            pts = [P(c0 + 0.005, lo - 0.03, off0), P(c0 + half / 3 - 0.005, lo - 0.03, off0),
                   P(c0 + half / 3 - 0.005, hi + 0.03, off0), P(c0 + 0.005, hi + 0.03, off0)]
            pts += [P(c0 + 0.005, lo - 0.03, off1), P(c0 + half / 3 - 0.005, lo - 0.03, off1),
                    P(c0 + half / 3 - 0.005, hi + 0.03, off1), P(c0 + 0.005, hi + 0.03, off1)]
            b.solid([lean(p) for p in pts], "HutDoor")


# ---------------------------------------------------------------- the floor, the footing, the shaft, the hearth

def floor(b):
    """Boards running north, butted at random lengths; the trapdoor's opening left."""
    h0, h1, k0, k1 = HATCH
    regions = [(E0 + T / 2, E1 - T / 2, N0 + T / 2, N1 - T / 2), (E1 - T / 2, X1 - T / 2, XN0 + T / 2, XN1 - T / 2)]
    for r0, r1, s0, s1 in regions:
        e = r0
        while e < r1 - 0.03:
            w = min(rng.uniform(0.3, 0.38), r1 - e)
            n = s0 - rng.uniform(0.0, 1.4)
            while n < s1 - 0.03:
                length = rng.uniform(2.8, 4.2)
                lo, hi = max(n, s0), min(n + length, s1)
                pieces = [(lo, hi)]
                if e + w > h0 and e < h1:
                    pieces = [(p0, min(p1, k0)) for p0, p1 in pieces if min(p1, k0) - p0 > 0.08] + \
                             [(max(p0, k1), p1) for p0, p1 in pieces if p1 - max(p0, k1) > 0.08]
                for p0, p1 in pieces:
                    board(b, V3(e + w / 2, p0 + 0.004, FLOOR - 0.022 + rng.uniform(-0.004, 0.003)), V3(0, 1, 0), V3(1, 0, 0),
                          V3(0, 0, 1), p1 - p0 - 0.008, w - 0.01, 0.044, leaned=False)
                n += length
            e += w
    # Under the boards: the dark (the gaps show it).
    for r0, r1, s0, s1 in regions:
        block(b, r0, r1, s0, s1, FLOOR - 0.2, FLOOR - 0.05, "HutCore")


def footing(b):
    """The stone footing under every wall (a course of stones, each its own length and tone); steps up to the door."""
    runs = [(E0 - 0.08, E1 + 0.08, N0 - 0.08, N0 + T), (E0 - 0.08, E1 + 0.08, N1 - T, N1 + 0.08),
            (E0 - 0.08, E0 + T, N0 + T, N1 - T), (E1 - T, E1 + 0.08, N0 + T, XN0), (E1 - T, E1 + 0.08, XN1, N1 - T),
            (E1, X1 + 0.08, XN0 - 0.08, XN0 + T), (E1, X1 + 0.08, XN1 - T, XN1 + 0.08), (X1 - T, X1 + 0.08, XN0 + T, XN1 - T)]
    for e0, e1, n0, n1 in runs:
        stones(b, e0, e1, n0, n1, -0.4, FLOOR)
    d0, d1, _ = DOOR
    block(b, d0 - 0.45, d1 + 0.45, N0 - 0.95, N0 - 0.45, -0.2, FLOOR * 0.4, "CapStone", jitter=0.015)
    block(b, d0 - 0.25, d1 + 0.25, N0 - 0.5, N0 + 0.02, -0.2, FLOOR * 0.85, "CapStone", jitter=0.01)


def shaft(b):
    """The way up from the Hold: a black shaft under the trapdoor, boarded at its top, a ladder against its north side."""
    h0, h1, k0, k1 = HATCH
    block(b, h0, h1, k0, k1, -3.0, -2.9, "HutShaft")
    for e0, e1, n0, n1 in ((h0, h0 + 0.05, k0, k1), (h1 - 0.05, h1, k0, k1), (h0, h1, k0, k0 + 0.05), (h0, h1, k1 - 0.05, k1)):
        block(b, e0, e1, n0, n1, -2.9, FLOOR - 0.2, "HutShaft")
    for e0, e1, n0, n1 in ((h0 - 0.06, h0, k0 - 0.06, k1 + 0.06), (h1, h1 + 0.06, k0 - 0.06, k1 + 0.06),
                           (h0, h1, k0 - 0.06, k0), (h0, h1, k1, k1 + 0.06)):
        block(b, e0, e1, n0, n1, FLOOR - 0.2, FLOOR - 0.01, "Beam")
    for s in (h0 + 0.22, h1 - 0.22):
        beam(b, (s, k1 - 0.09, -2.88), (s, k1 - 0.09, FLOOR + 0.45), 0.06, 0.05, leaned=False, segs=1)
    for k in range(9):
        u = -2.6 + k * 0.33
        beam(b, (h0 + 0.19, k1 - 0.08, u), (h1 - 0.19, k1 - 0.08, u), 0.045, 0.04, leaned=False, segs=1)


def hearth(b):
    """A stone fireplace against the west wall, under the chimney: a hearthstone, its back and cheeks, a timber mantel,
    the chimney breast up to the eaves; embers and a log."""
    w0 = E0 + T                  # (the wall's inside face; the blocks lean with it)
    _, cn = CHIMNEY
    block(b, w0, w0 + 0.62, cn - 0.85, cn + 0.85, FLOOR - 0.02, FLOOR + 0.2, "CapStone", leaned=True, jitter=0.01)
    block(b, w0, w0 + 0.2, cn - 0.7, cn + 0.7, FLOOR + 0.2, FLOOR + 1.25, "WallStone3", leaned=True)
    for s in (-1, 1):
        stones_up = [(FLOOR + 0.2, FLOOR + 0.62), (FLOOR + 0.62, FLOOR + 1.0), (FLOOR + 1.0, FLOOR + 1.25)]
        for u0, u1 in stones_up:
            block(b, w0, w0 + 0.55, cn + s * 0.55, cn + s * 0.78, u0, u1 - 0.006, rng.choice(STONES), leaned=True, jitter=0.01)
    block(b, w0, w0 + 0.66, cn - 0.9, cn + 0.9, FLOOR + 1.25, FLOOR + 1.37, "Beam", leaned=True)
    u = FLOOR + 1.37
    while u < FLOOR + EAVES - 0.05:
        u1 = min(u + rng.uniform(0.32, 0.42), FLOOR + EAVES - 0.02)
        block(b, w0, w0 + 0.48, cn - 0.6, cn + 0.6, u, u1 - 0.006, rng.choice(STONES), leaned=True, jitter=0.008)
        u = u1


# ---------------------------------------------------------------- the roof

def ridge_u(e):
    """The main ridge's height at e: sagging in the middle, rising to the east."""
    t = (e - (E0 - GABLE_W)) / ((E1 + GABLE_E) - (E0 - GABLE_W))
    return FLOOR + RIDGE - SAG * math.sin(math.pi * t) + RISE * t


def eave_u(e, north=False):
    """An eave's height at e: drooping between the gables; the north one lower, and drooping more."""
    t = (e - (E0 - GABLE_W)) / ((E1 + GABLE_E) - (E0 - GABLE_W))
    if north:
        return FLOOR + EAVES - N_DROP - 0.1 * math.sin(math.pi * t) - 0.05 * t
    return FLOOR + EAVES - 0.07 * math.sin(math.pi * t) + 0.04 * t


def roof_u(e, n):
    """The main roof's top at (e, n): from the eaves (at the walls) up to the ridge, straight between."""
    r = ridge_u(e)
    if n >= RIDGE_N:
        return r + (eave_u(e, True) - r) * (n - RIDGE_N) / (N1 - RIDGE_N)
    return r + (eave_u(e) - r) * (RIDGE_N - n) / (RIDGE_N - N0)


def lean_to_u(e):
    t = (e - E1) / (X1 - E1)
    return FLOOR + X_HIGH + (X_LOW - X_HIGH) * t


def slope(b, fn, ne, nn, along, up, thick=0.09):
    """A roof's slope: its deck (fn(i, j): a point of it, i along it, j from its eaves (0) up to its top (1)), dark
    timber under and at its edges; on it, courses of shingles from the eaves up, each lapping the one below, their
    joints broken, each its own tone, some mossed. `along`, `up`: its size in metres."""
    grid = [[lean(fn(i / ne, j / nn)) for j in range(nn + 1)] for i in range(ne + 1)]
    for i in range(ne):
        for j in range(nn):
            pts = [grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]]
            if (pts[1] - pts[0]).cross(pts[3] - pts[0]).z < 0:
                pts.reverse()
            b.face(pts, "HutCore")   # (the deck's top: dark, so a missing board reads as a hole)
            b.face([p - V3(0, 0, thick) for p in reversed(pts)], "Beam")
    for rim in ([grid[i][0] for i in range(ne + 1)], [grid[i][nn] for i in range(ne + 1)],
                [grid[0][j] for j in range(nn + 1)], [grid[ne][j] for j in range(nn + 1)]):
        for p0, p1 in zip(rim, rim[1:]):
            pts = [p0, p1, p1 - V3(0, 0, thick + 0.04), p0 - V3(0, 0, thick + 0.04)]
            b.face(pts, "Beam")
            b.face(list(reversed(pts)), "Beam")
    # The roof boards: long, lapped like the walls' (small shingles read as a busy grid from the game camera, 2026-11-25).
    # (rickety: the ends ragged at the gables, cut long or short; the eaves' boards hanging unevenly; boards warped,
    #  one corner lifting; one now and then gone, and a hole broken in each slope, the deck black beneath)
    # A hole: a few courses' boards broken back round one place, ragged (the user: "planks missing here and there").
    courses = int((up - 0.05) / SHINGLE) + 1
    hole_w = rng.uniform(0.5, 1.1)
    hole_i = rng.uniform(hole_w + 0.4, max(hole_w + 0.5, along - hole_w - 0.4))
    hole_k0 = rng.randint(1, max(1, courses - 4))
    hole_k1 = hole_k0 + rng.randint(1, 2)
    k = 0
    while k * SHINGLE < up - 0.05:
        j0, j1 = k * SHINGLE / up, min(1.0, (k * SHINGLE + SHINGLE + SHINGLE_LAP) / up)
        lo_lim, hi_lim = -rng.uniform(-0.04, 0.16), along + rng.uniform(-0.04, 0.16)
        i = lo_lim - rng.uniform(0.0, 1.6)
        pieces = []
        while i < hi_lim - 0.03:
            w = rng.uniform(1.6, 3.4)
            i0, i1 = max(i, lo_lim), min(i + w - 0.008, hi_lim)
            i += w
            if hole_k0 <= k <= hole_k1:
                h0 = hole_i - hole_w * rng.uniform(0.6, 1.3)
                h1 = hole_i + hole_w * rng.uniform(0.6, 1.3)
                pieces += [(p0, p1) for p0, p1 in ((i0, min(i1, h0)), (max(i0, h1), i1)) if p1 - p0 > 0.3]
            else:
                pieces.append((i0, i1))
        for i0, i1 in pieces:
            a0, a1 = i0 / along, i1 / along
            if a1 - a0 < 0.3 / along or (k and rng.random() < 0.07):
                continue
            jl = j0 - (rng.uniform(0.0, 0.08) / up if k == 0 else rng.uniform(-0.012, 0.012) / up)
            jr = j0 - (rng.uniform(0.0, 0.08) / up if k == 0 else rng.uniform(-0.012, 0.012) / up)
            q = [lean(fn(a0, jl)), lean(fn(a1, jr)), lean(fn(a1, j1)), lean(fn(a0, j1))]
            nrm = (q[1] - q[0]).cross(q[3] - q[0]).normalized()
            if nrm.z < 0:
                nrm = -nrm
            bl, br = 0.05 + rng.uniform(-0.01, 0.012), 0.05 + rng.uniform(-0.01, 0.012)
            if rng.random() < 0.2:    # (warped: a corner lifting)
                if rng.random() < 0.5:
                    bl += rng.uniform(0.02, 0.05)
                else:
                    br += rng.uniform(0.02, 0.05)
            tip = 0.012
            P = q + [q[0] + nrm * bl, q[1] + nrm * br, q[2] + nrm * tip, q[3] + nrm * tip]
            b.solid(P, "HutMoss" if rng.random() < 0.04 else rng.choice(SHINGLES))
        k += 1


def roof(b):
    # The main roof: two slopes from the eaves to the ridge (off the middle), the gables overhanging.
    e_lo, e_hi = E0 - GABLE_W, E1 + GABLE_E

    def south(i, j):
        e = e_lo + (e_hi - e_lo) * i
        n = (N0 - OVER) + (RIDGE_N - (N0 - OVER)) * j
        u = roof_u(e, max(n, N0)) - (0.0 if n >= N0 else (N0 - n) * (ridge_u(e) - eave_u(e)) / (RIDGE_N - N0))
        return V3(e, n, u)

    def north(i, j):
        e = e_lo + (e_hi - e_lo) * i
        n = (N1 + OVER) + (RIDGE_N - (N1 + OVER)) * j
        u = roof_u(e, min(n, N1)) - (0.0 if n <= N1 else (n - N1) * (ridge_u(e) - eave_u(e, True)) / (N1 - RIDGE_N))
        return V3(e, n, u)
    for fn in (south, north):
        slope(b, fn, 16, 8, e_hi - e_lo, (fn(0.5, 1.0) - fn(0.5, 0.0)).length)
    # The ridge: a beam along it, its pieces not quite in line.
    ridge_pts = [V3(e, RIDGE_N + rng.uniform(-0.03, 0.03), ridge_u(e) + 0.06 + rng.uniform(-0.02, 0.025))
                 for e in (e_lo - 0.05 + (e_hi - e_lo + 0.1) * k / 8 for k in range(9))]
    for p0, p1 in zip(ridge_pts, ridge_pts[1:]):
        beam(b, p0, p1, 0.26, 0.16, segs=1)
    # The gables: weatherboards up to the roof's line (east and west), over the walls' tops.
    for e_wall, outward in ((E0 + T / 2, -1), (E1 - T / 2, 1)):
        wall(b, "n", e_wall, N0 + 0.02, N1 - 0.02, FLOOR + EAVES - 0.02, lambda n, ew=e_wall: roof_u(ew, n) - 0.1,
             outward, lining=False)

    # The lean-to's roof: one slope, from its east eaves (low) up to the main wall (high).
    def lean_slope(i, j):
        e = (X1 + OVER * 0.7) + ((E1 - 0.05) - (X1 + OVER * 0.7)) * j
        n = (XN0 - 0.4) + ((XN1 + 0.4) - (XN0 - 0.4)) * i
        u = lean_to_u(min(e, X1)) - (0.0 if e <= X1 else (e - X1) * (X_HIGH - X_LOW) / (X1 - E1))
        return V3(e, n, u)
    slope(b, lean_slope, 6, 5, XN1 - XN0 + 0.8, (lean_slope(0.5, 1.0) - lean_slope(0.5, 0.0)).length)
    # The chimney: up from the hearth's breast through the roof's west end, leaning out a little; a slab on two stones.
    ce, cn = CHIMNEY
    base_u, top_u = FLOOR + EAVES - 0.3, ridge_u(ce) + 1.05
    tilt_e, tilt_n = -0.13, 0.07
    steps = 6
    for k in range(steps):
        u0 = base_u + (top_u - base_u) * k / steps
        u1 = base_u + (top_u - base_u) * (k + 1) / steps
        t = k / steps
        oe, on = tilt_e * t * (top_u - base_u), tilt_n * t * (top_u - base_u)
        s = 0.36 - 0.02 * t
        block(b, ce - s + oe, ce + s + oe, cn - s * 0.9 + on, cn + s * 0.9 + on, u0, u1 - 0.006, rng.choice(STONES), jitter=0.015)
    oe, on = tilt_e * (top_u - base_u), tilt_n * (top_u - base_u)
    for dn in (-0.2, 0.2):
        block(b, ce + oe - 0.08, ce + oe + 0.08, cn + on + dn - 0.07, cn + on + dn + 0.07, top_u, top_u + 0.2, "WallStone1")
    block(b, ce + oe - 0.42, ce + oe + 0.38, cn + on - 0.4, cn + on + 0.42, top_u + 0.2, top_u + 0.28, "CapStone", jitter=0.01)
    # The stovepipe: iron, up from the lean-to's roof, crooked, a little hat on it.
    sp = V3(5.3, 1.5, lean_to_u(5.3))
    pts = [sp, sp + V3(0.05, 0.0, 0.7), sp + V3(0.3, 0.05, 1.05), sp + V3(0.32, 0.06, 1.45)]
    for p0, p1 in zip(pts, pts[1:]):
        beam(b, p0, p1, 0.16, 0.16, mat="HutIron", segs=1)
    hat = pts[-1]
    block(b, hat.x - 0.2, hat.x + 0.2, hat.y - 0.2, hat.y + 0.2, hat.z + 0.08, hat.z + 0.12, "HutIron", leaned=True)
    beam(b, hat + V3(0, 0, -0.02), hat + V3(0, 0, 0.09), 0.05, 0.05, mat="HutIron", segs=1)
    # The weather vane on the ridge's east end: an oar through a ring (the Ferryman's mark), on an iron rod.
    ve = E1 - 0.4
    vp = V3(ve, RIDGE_N, ridge_u(ve) + 0.14)
    beam(b, vp, vp + V3(0, 0, 0.9), 0.035, 0.035, mat="HutIron", segs=1)
    ring_c = vp + V3(0, 0, 0.75)
    for k in range(12):
        a0, a1 = 2 * math.pi * k / 12, 2 * math.pi * (k + 1) / 12
        p0 = ring_c + V3(0.17 * math.cos(a0), 0, 0.17 * math.sin(a0))
        p1 = ring_c + V3(0.17 * math.cos(a1), 0, 0.17 * math.sin(a1))
        beam(b, p0, p1, 0.03, 0.03, mat="HutIron", segs=1, up=V3(0, 1, 0))
    oar0, oar1 = ring_c + V3(-0.42, 0, -0.18), ring_c + V3(0.34, 0, 0.15)
    beam(b, oar0, oar1, 0.03, 0.03, mat="HutIron", segs=1, up=V3(0, 1, 0))
    blade = oar1 + (oar1 - oar0).normalized() * 0.16
    beam(b, oar1, blade, 0.1, 0.02, mat="HutIron", segs=1, up=V3(0, 1, 0))


# ---------------------------------------------------------------- the hut

def south_walls(b, lo, hi):
    """The south walls (the main room's, the lean-to's) between lo and hi (heights above the ground)."""
    d0, d1, dh = DOOR
    w0, w1, wl, wh = WINDOWS["south"]
    openings = [(d0, d1, FLOOR - 0.1, FLOOR + dh), (w0, w1, FLOOR + wl, FLOOR + wh)]
    wall(b, "e", N0 + T / 2, E0, E1, lo, lambda a: min(hi, eave_u(a) - 0.04), -1, openings=openings)
    wall(b, "e", XN0 + T / 2, E1 - 0.02, X1, lo, lambda a: min(hi, lean_to_u(a) - 0.04), -1)


def door(b):
    """The door, open: swung right in, flat against the south wall east of the doorway; upright boards (a door's are),
    its battens against the wall, an iron ring."""
    d0, d1, dh = DOOR
    n0 = N0 + T + 0.006
    e0, e1 = d1 + 0.1, d1 + 0.1 + (d1 - d0) - 0.04
    e = e0
    while e < e1 - 0.02:
        w = min(rng.uniform(0.22, 0.3), e1 - e)
        block(b, e + 0.004, e + w - 0.004, n0 + 0.035, n0 + 0.08, FLOOR + 0.02, FLOOR + dh - 0.04, "HutDoor", leaned=True)
        e += w
    for u in (FLOOR + 0.35, FLOOR + dh - 0.45):
        block(b, e0 + 0.06, e1 - 0.06, n0, n0 + 0.035, u, u + 0.12, "Beam", leaned=True)
    block(b, e0 + 0.12, e0 + 0.2, n0 + 0.08, n0 + 0.11, FLOOR + 1.0, FLOOR + 1.12, "HutIron_Metal", leaned=True)


def ground():
    b = Build()
    footing(b)
    floor(b)
    shaft(b)
    hearth(b)
    # The walls: north and west whole (the west window); east with the opening into the lean-to; the lean-to's east (its
    # round window) and its north; the south walls only to the rail (the rest is the roof's: it fades while you're inside).
    side_top = lambda ew: (lambda n: min(FLOOR + EAVES - 0.02, roof_u(ew, n) - 0.1))   # (the side walls up to the lopsided roof)
    w0, w1, wl, wh = WINDOWS["west"]
    wall(b, "e", N1 - T / 2, E0, E1, WALL_FOOT, lambda a: eave_u(a, True) - 0.04, 1)   # (the north wall lower: its eave is)
    wall(b, "n", E0 + T / 2, N0 + T, N1 - T, WALL_FOOT, side_top(E0), -1, openings=[(w0, w1, FLOOR + wl, FLOOR + wh)])
    a0, a1, ah = ARCH
    wall(b, "n", E1 - T / 2, N0 + T, N1 - T, WALL_FOOT, side_top(E1), 1, openings=[(a0, a1, FLOOR - 0.1, FLOOR + ah)])
    pn, ph, pr = PORTHOLE
    wall(b, "n", X1 - T / 2, XN0 + T, XN1 - T, WALL_FOOT, lambda a: lean_to_u(X1) - 0.06, 1,
         openings=[(pn - pr, pn + pr, FLOOR + ph - pr, FLOOR + ph + pr)])
    wall(b, "e", XN1 - T / 2, E1 + T / 2, X1, WALL_FOOT, lambda a: lean_to_u(a) - 0.06, 1)
    south_walls(b, WALL_FOOT, FLOOR + RAIL)
    window(b, "west")
    window_box(b)
    furnish(b)
    ivy(b, -1.0, FLOOR + RAIL)
    # The rail along the south walls' cut (where the roof's part of them begins: never a raw edge, seen from inside).
    d0, d1, _ = DOOR
    for p0, p1 in (((E0, N0 + T / 2, FLOOR + RAIL), (d0 - 0.06, N0 + T / 2, FLOOR + RAIL)),
                   ((d1 + 0.06, N0 + T / 2, FLOOR + RAIL), (E1, N0 + T / 2, FLOOR + RAIL)),
                   ((E1, XN0 + T / 2, FLOOR + RAIL), (X1, XN0 + T / 2, FLOOR + RAIL))):
        beam(b, p0, p1, T + 0.1, 0.09, segs=1)
    # The lean-to's opening's frame; the door's jambs to the rail.
    frame_opening(b, "n", E1 - T / 2, a0, a1, FLOOR, FLOOR + ah, sill=False)
    for a in (d0 - 0.06, d1 + 0.06):
        beam(b, (a, N0 + T / 2, FLOOR), (a, N0 + T / 2, FLOOR + RAIL), 0.12, T + 0.1, up=V3(0, 1, 0), segs=1)
    # The porthole: a ring of timber round it, its glass warm, a cross of bars.
    ring_c = V3(X1 - T / 2, pn, FLOOR + ph)
    for k in range(14):
        t0, t1 = 2 * math.pi * k / 14, 2 * math.pi * (k + 1) / 14
        p0 = ring_c + V3(0, (pr + 0.04) * math.cos(t0), (pr + 0.04) * math.sin(t0))
        p1 = ring_c + V3(0, (pr + 0.04) * math.cos(t1), (pr + 0.04) * math.sin(t1))
        beam(b, p0, p1, T + 0.12, 0.09, up=V3(1, 0, 0), segs=1)
    for de, mat in ((0.015, "HutPorthole_Glow"), (-0.015, "HutNightGlass")):   # (warm outside, dark inside; apart)
        glass = [lean(V3(X1 - T / 2 + de, pn + pr * math.cos(2 * math.pi * k / 12), FLOOR + ph + pr * math.sin(2 * math.pi * k / 12))) for k in range(12)]
        if (glass[1] - glass[0]).cross(glass[2] - glass[0]).x * de < 0:
            glass.reverse()
        b.face(glass, mat)
    beam(b, ring_c + V3(0, -pr, 0), ring_c + V3(0, pr, 0), 0.05, 0.04, up=V3(1, 0, 0), segs=1)
    beam(b, ring_c + V3(0, 0, -pr), ring_c + V3(0, 0, pr), 0.05, 0.04, up=V3(1, 0, 0), segs=1)
    # The corner posts: tall timbers over the boards' ends.
    for e, n, u1 in ((E0, N1, EAVES - N_DROP), (E1, N1, EAVES - N_DROP), (X1, XN1, X_LOW), (X1, XN0, RAIL), (E0, N0, RAIL), (E1, N0, RAIL)):
        beam(b, (e, n, WALL_FOOT), (e + (rng.uniform(-0.05, 0.05) if u1 > RAIL else 0.0), n, FLOOR + u1 - (0.12 if u1 > RAIL else 0.0)), 0.22, 0.22, up=V3(0, 1, 0), segs=1)
    # The wall plate along the north wall's top, inside.
    beam(b, (E0, N1 - T / 2, FLOOR + EAVES - N_DROP - 0.3), (E1, N1 - T / 2, FLOOR + EAVES - N_DROP - 0.3), T + 0.06, 0.14, sag=0.015)
    return b.object("FerrymanHut")


# ---------------------------------------------------------------- his things (2026-11-26)
# The user: "decorate the insides a bit more... a desk, where we will add a book... small incremental steps to make it
# all come alive". Code where it's boxy (in the hut's own planks: the desk, the shelf, the oars, the
# lanterns); generated where it's a thing you'd look at closely (his journal, open on the desk; his chest; his rug and bed: hut_gen.py).

# (2026-11-26, later, the user: "place the book + desk to the north wall instead. Its hard to see now": under the south
# window the wall below the rail hid it from the camera. Now the north wall, east of the trapdoor, the shelf over it.)
DESK = (1.85, 3.35, N1 - T - 0.62, N1 - T - 0.06, FLOOR + 0.78)   # (e0, e1, n0, n1, top): n0 the room's side, n1 the wall's
SHELF = (1.85, 3.35, N1 - T - 0.3, N1 - T - 0.03)                 # (e0, e1, n0, n1): on the north wall, over the desk
COT = (5.12, 5.92, XN0 + T + 0.12, XN0 + T + 2.12)                # (e0, e1, n0, n1): in the lean-to, under its round window
LANTERN = (4.55, 0.95, FLOOR + 1.85)                              # the lean-to's hanging lantern (e, n, its glass's middle)
DOOR_LANTERN = (1.0, N0 - T / 2 - 0.2, FLOOR + 1.95)              # outside, on the wall east of the door


def prism(b, cx, cy, u0, u1, r0, r1, sides, mat, top=True):
    """An upright n-sided round (a jar, a bottle, a candle): r0 at its foot, r1 at its top."""
    lo = [V3(cx + r0 * math.cos(2 * math.pi * i / sides), cy + r0 * math.sin(2 * math.pi * i / sides), u0) for i in range(sides)]
    hi = [V3(cx + r1 * math.cos(2 * math.pi * i / sides), cy + r1 * math.sin(2 * math.pi * i / sides), u1) for i in range(sides)]
    if top:
        b.face(hi, mat)
    b.face(list(reversed(lo)), mat)
    for i in range(sides):
        j = (i + 1) % sides
        b.face([lo[i], lo[j], hi[j], hi[i]], mat)


def jar(b, cx, cy, u, h, r, mat, lid=True):
    """A clay jar: a body swelling out and in to a neck; a wooden lid or a cloth tied over."""
    prism(b, cx, cy, u, u + h * 0.6, r * 0.8, r, 8, mat)
    prism(b, cx, cy, u + h * 0.6, u + h * 0.88, r, r * 0.62, 8, mat)
    prism(b, cx, cy, u + h * 0.88, u + h, r * 0.62, r * 0.66, 8, "PlankDark" if lid else mat)


def bottle(b, cx, cy, u, h, r, mat):
    prism(b, cx, cy, u, u + h * 0.62, r, r, 7, mat)
    prism(b, cx, cy, u + h * 0.62, u + h * 0.75, r, r * 0.35, 7, mat)
    prism(b, cx, cy, u + h * 0.75, u + h, r * 0.35, r * 0.35, 6, mat)
    prism(b, cx, cy, u + h, u + h + 0.02, r * 0.4, r * 0.4, 6, "HutPaper")   # (its cork)


def lantern(b, cx, cy, u, size=1.0, chain_to=None):
    """A small iron lantern: a cap, four corner bars round warm glass, a foot; hung on a chain."""
    w, h = 0.13 * size, 0.22 * size
    block(b, cx - w * 0.42, cx + w * 0.42, cy - w * 0.42, cy + w * 0.42, u - h * 0.4, u + h * 0.4, "HutLantern_Glow")
    block(b, cx - w * 0.6, cx + w * 0.6, cy - w * 0.6, cy + w * 0.6, u - h * 0.55, u - h * 0.42, "HutIron")
    block(b, cx - w * 0.6, cx + w * 0.6, cy - w * 0.6, cy + w * 0.6, u + h * 0.42, u + h * 0.52, "HutIron")
    prism(b, cx, cy, u + h * 0.52, u + h * 0.7, w * 0.55, w * 0.12, 4, "HutIron")
    for sx in (-1, 1):
        for sy in (-1, 1):
            block(b, cx + sx * w * 0.5 - 0.009, cx + sx * w * 0.5 + 0.009, cy + sy * w * 0.5 - 0.009, cy + sy * w * 0.5 + 0.009,
                  u - h * 0.42, u + h * 0.42, "HutIron")
    if chain_to is not None:
        beam(b, V3(cx, cy, u + h * 0.7), V3(cx, cy, chain_to), 0.012, 0.012, mat="HutIron", leaned=False, segs=1)


def furnish(b):
    # The desk against the north wall: three boards for a top on four legs, a back rail, a stretcher, a drawer's front
    # to the room; papers and an ink pot (his journal lies open on it: hut_gen.py's, THINGS).
    e0, e1, n0, n1, top = DESK
    for k in range(3):
        a0, a1 = n0 + (n1 - n0) * k / 3 + 0.004, n0 + (n1 - n0) * (k + 1) / 3 - 0.004
        block(b, e0 + rng.uniform(-0.015, 0.0), e1 + rng.uniform(0.0, 0.02), a0, a1, top - 0.045, top, PLANKS[k % 3])
    for e in (e0 + 0.06, e1 - 0.06):
        for n in (n0 + 0.06, n1 - 0.06):
            block(b, e - 0.035, e + 0.035, n - 0.035, n + 0.035, FLOOR, top - 0.045, "Beam")
    block(b, e0 + 0.04, e1 - 0.04, n1 - 0.08, n1 - 0.05, top - 0.2, top - 0.045, "Beam")            # (the back rail)
    block(b, e0 + 0.06, e1 - 0.06, n1 - 0.14, n1 - 0.1, FLOOR + 0.16, FLOOR + 0.22, "Beam")         # (the stretcher)
    block(b, e0 + 0.95, e0 + 1.4, n0 + 0.005, n0 + 0.03, top - 0.17, top - 0.055, "PlankDark")        # (a drawer's front)
    block(b, e0 + 1.15, e0 + 1.2, n0 - 0.015, n0 + 0.005, top - 0.12, top - 0.1, "HutIron")          # (its pull)
    for k, (de, dn, ang) in enumerate(((0.92, 0.3, 8), (0.99, 0.34, -11))):                       # (loose papers)
        c, s = math.cos(math.radians(ang)), math.sin(math.radians(ang))
        pe, pn = e0 + de, n0 + dn
        pts = [V3(pe + x * c - y * s, pn + x * s + y * c, top + 0.002 + 0.002 * k) for x, y in ((-0.1, -0.14), (0.1, -0.14), (0.1, 0.14), (-0.1, 0.14))]
        b.face(pts, "HutPaper")
    prism(b, e0 + 1.2, n1 - 0.16, top, top + 0.05, 0.035, 0.03, 7, "HutInk")                      # (an ink pot, a quill in it)
    beam(b, V3(e0 + 1.2, n1 - 0.16, top + 0.04), V3(e0 + 1.24, n1 - 0.22, top + 0.2), 0.006, 0.02, mat="HutPaper", leaned=False, segs=1)

    # The shelf on the north wall over the desk: two boards on iron brackets; jars, bottles, a coil of rope.
    s0, s1, sn0, sn1 = SHELF
    lower, upper = FLOOR + 1.3, FLOOR + 1.64
    for u in (lower, upper):
        block(b, s0, s1, sn0, sn1, u - 0.035, u, rng.choice(PLANKS), leaned=True)
        for e in (s0 + 0.15, s1 - 0.15):
            beam(b, lean(V3(e, sn1, u - 0.3)), lean(V3(e, sn0 + 0.04, u - 0.04)), 0.02, 0.02, mat="HutIron", leaned=False, segs=1)
    for e, h, r, mat in ((s0 + 0.2, 0.24, 0.08, "HutClay1"), (s0 + 0.42, 0.17, 0.06, "HutClay2"), (s0 + 0.95, 0.2, 0.07, "HutClay1")):
        p = lean(V3(e, (sn0 + sn1) / 2, lower))
        jar(b, p.x, p.y, p.z, h, r, mat, lid=mat == "HutClay1")
    for e, h in ((s0 + 0.66, 0.24), (s0 + 0.75, 0.2)):
        p = lean(V3(e, (sn0 + sn1) / 2 + 0.03, lower))
        bottle(b, p.x, p.y, p.z, h, 0.035, "HutBottle")
    for e, h, r, mat in ((s0 + 0.25, 0.15, 0.055, "HutClay2"), (s1 - 0.3, 0.22, 0.075, "HutClay1")):
        p = lean(V3(e, (sn0 + sn1) / 2, upper))
        jar(b, p.x, p.y, p.z, h, r, mat, lid=False)
    p = lean(V3(s0 + 0.75, (sn0 + sn1) / 2, upper))                                                    # (a coil of rope)
    for k in range(3):
        prism(b, p.x, p.y, p.z + k * 0.028, p.z + (k + 1) * 0.028 - 0.003, 0.12 - k * 0.012, 0.12 - k * 0.012, 10, "HutRope")

    # The oars: two of his, leaning in the north-west corner, blades up.
    for e, back, tip in ((-3.05, 0.0, 2.15), (-2.7, 0.06, 2.0)):
        foot = V3(e, N1 - T - 0.42, FLOOR)
        head = V3(e + 0.05, N1 - T - 0.07 - back, FLOOR + tip)
        d = (head - foot).normalized()
        beam(b, foot, head - d * 0.55, 0.05, 0.05, mat="Plank3", leaned=False, segs=1)
        beam(b, head - d * 0.6, head, 0.17, 0.03, mat="Plank1", up=V3(0, 1, 0), leaned=False, segs=1)

    # (the rug before the hearth and his bed in the lean-to: generated since 2026-11-26, later: hut_gen.py, THINGS)

    # The lean-to's lantern, hung from its roof on a chain.
    le, ln, lu = LANTERN
    lantern(b, le, ln, lu, chain_to=lean_to_u(le) - 0.08)


# ---------------------------------------------------------------- moss and ivy (2026-11-26)
# The user: "add some moss and vines growing on the house / roof". Ivy climbs from the ground at the south-west corner
# (up the south wall and round onto the west wall) and up the lean-to's south wall, side shoots spreading, leaves flat
# to the boards; strands of it hang from the south eave. Moss in soft pads on the roof's boards: along the eaves, in
# the sag, more on the shaded north side and the lean-to's low edge. What's on the south walls above the rail (and on
# the roof) is the roof's part, so it fades with it while you're inside: ivy() is told which heights to build.

def ivy_vine(seed, root, along, out, top, spread=0.9):
    """One vine's pieces, as (height, kind, data): a main stem climbing from `root` up the wall to `top` (a height),
    wandering; side shoots every so often; leaves along both. `along`: the wall's direction; `out`: its outward normal."""
    r = random.Random(seed)
    up = V3(0, 0, 1)
    pieces = []

    def leaves(p, count):
        for _ in range(count):
            d = (along * r.uniform(-1, 1) + up * r.uniform(-0.3, 1.0)).normalized()
            q = p + along * r.uniform(-0.05, 0.05) + up * r.uniform(-0.04, 0.04) + out * 0.012
            pieces.append((q.z, "leaf", (q, (d + out * 0.35).normalized(), r.uniform(0.1, 0.16), r.uniform(0.08, 0.11),
                                          r.choice(("Ivy1", "Ivy2", "Ivy2", "Ivy3")))))

    def stem(p, d, length, width, shoots):
        n = max(2, int(length / 0.14))
        for k in range(n):
            d = (d + along * r.uniform(-0.25, 0.25) + up * r.uniform(-0.05, 0.12)).normalized()
            q = p + d * (length / n)
            if q.z > top:
                break
            pieces.append((p.z, "stem", (p, q, width)))
            leaves(q, r.randint(2, 4))   # (fewer read as bare twigs)
            if shoots and r.random() < 0.3:
                side = 1 if r.random() < 0.5 else -1
                stem(q, (along * side + up * r.uniform(0.0, 0.5)).normalized(), r.uniform(0.25, spread), width * 0.6, False)
            p = q
    stem(root, up, top - root.z, 0.03, True)
    return pieces


def leaf(b, q, d, length, width, mat):
    """An ivy leaf: a pointed kite from its stalk at q along d, both its faces (lean applied here)."""
    across = d.cross(V3(0, 0, 1)).normalized() if abs(d.z) < 0.99 else V3(1, 0, 0)
    pts = [q, q + d * length * 0.4 + across * width / 2, q + d * length, q + d * length * 0.4 - across * width / 2]
    pts = [lean(v) for v in pts]
    nrm = (pts[1] - pts[0]).cross(pts[3] - pts[0]).normalized() * 0.002
    b.face(pts, mat)
    b.face([v - nrm for v in reversed(pts)], mat)


def ivy(b, lo, hi):
    """The ivy's pieces whose height is in [lo, hi): the climbing vines, and (above the rail) the eave's strands."""
    out_s, out_w = V3(0, -1, 0), V3(-1, 0, 0)
    vines = [
        ivy_vine(61, V3(E0 + 0.32, N0 - T / 2 - 0.1, FLOOR - 0.1), V3(1, 0, 0), out_s, FLOOR + EAVES - 0.15, 1.0),
        ivy_vine(62, V3(E0 + 1.1, N0 - T / 2 - 0.1, FLOOR - 0.1), V3(1, 0, 0), out_s, FLOOR + 1.6, 0.7),
        ivy_vine(63, V3(E0 - T / 2 - 0.1, N0 + 0.45, FLOOR - 0.1), V3(0, 1, 0), out_w, FLOOR + EAVES - 0.25, 0.9),
        ivy_vine(64, V3(X1 - 0.45, XN0 - T / 2 - 0.1, FLOOR - 0.1), V3(-1, 0, 0), out_s, lean_to_u(X1 - 0.45) - 0.12, 0.8),
    ]
    for pieces in vines:
        for h, kind, data in pieces:
            if not lo <= h < hi:
                continue
            if kind == "stem":
                p, q, w = data
                beam(b, lean(p), lean(q), w, w, mat="IvyStem", leaned=False, segs=1)
            else:
                q, d, length, width, mat = data
                leaf(b, q, d, length, width, mat)
    # Strands hanging from the south eave, over the ivy's corner and the window's east side.
    if lo <= FLOOR + EAVES < hi:
        r = random.Random(65)
        for e in [r.uniform(E0 - 0.1, E0 + 1.6) for _ in range(6)] + [r.uniform(2.9, 3.7) for _ in range(3)]:
            n = N0 - OVER + 0.08
            top = V3(e, n, roof_u(e, n) - 0.02)   # (board leans it)
            length = r.uniform(0.25, 0.85)
            d = V3(r.uniform(-0.12, 0.12), r.uniform(-0.05, 0.08), -1.0).normalized()
            board(b, top, d, V3(1, 0, 0), V3(0, -1, 0), length, 0.022, 0.012, mat="IvyStem")
            for k in range(int(length / 0.09)):
                q = top + d * (0.06 + k * 0.09) + V3(0, -0.012, 0)
                ld = V3(r.uniform(-1, 1), -0.5, r.uniform(-0.6, 0.2)).normalized()
                leaf(b, q, ld, r.uniform(0.07, 0.11), r.uniform(0.06, 0.08), r.choice(("Ivy1", "Ivy2", "Ivy3")))


def moss_pad(b, e, n, radius, height, r):
    """A soft pad of moss on a roof: a low dome following the roof under it (`height(e, n)`: its boards' top there)."""
    k = 9
    radii = [radius * r.uniform(0.7, 1.15) for _ in range(k)]
    mat = r.choice(("HutMoss2", "HutMoss2", "HutMoss3", "HutMoss4"))
    def at(a, rr, lift):
        pe, pn = e + rr * math.cos(a), n + rr * math.sin(a)
        return lean(V3(pe, pn, height(pe, pn) + lift))
    outer = [at(2 * math.pi * i / k, radii[i], 0.0) for i in range(k)]
    inner = [at(2 * math.pi * i / k, radii[i] * 0.55, r.uniform(0.008, 0.014)) for i in range(k)]
    centre = at(0.0, 0.0, r.uniform(0.014, 0.022))   # (flat: domed, it read as stones)
    for i in range(k):
        j = (i + 1) % k
        b.face([outer[i], outer[j], inner[j], inner[i]], mat)
        b.face([inner[i], inner[j], centre], mat)


def moss_cluster(b, e, n, size, height, r):
    """Moss spreading in a patch: a few flat pads overlapping, smaller ones round a bigger, along the boards (east-west)."""
    moss_pad(b, e, n, size, height, r)
    for _ in range(r.randint(2, 4)):
        moss_pad(b, e + r.uniform(-1.6, 1.6) * size, n + r.uniform(-0.6, 0.6) * size, size * r.uniform(0.35, 0.7), height, r)


def moss(b):
    r = random.Random(66)
    moss_pad = moss_cluster   # (each "pad" below is a cluster)
    main = lambda e, n: roof_u(e, n) + 0.06      # (the boards' top, a little over the deck)
    lean_to = lambda e, n: lean_to_u(e) + 0.06
    e_lo, e_hi = E0 - GABLE_W + 0.3, E1 + GABLE_E - 0.3
    for _ in range(10):   # (the south slope: along its eave, more in the sag's middle)
        e = r.triangular(e_lo, e_hi, (E0 + E1) / 2)
        moss_pad(b, e, r.uniform(N0 - OVER + 0.15, N0 + 0.9), r.uniform(0.18, 0.42), main, r)
    for _ in range(4):    # (higher up it, a few small)
        moss_pad(b, r.uniform(e_lo, e_hi), r.uniform(N0 + 0.9, RIDGE_N - 0.4), r.uniform(0.12, 0.25), main, r)
    for _ in range(9):    # (the north slope, in shade: more)
        moss_pad(b, r.uniform(e_lo, e_hi), r.uniform(RIDGE_N + 0.6, N1 + OVER - 0.15), r.uniform(0.2, 0.5), main, r)
    for _ in range(5):    # (the lean-to's low edge)
        moss_pad(b, r.uniform(X1 - 0.9, X1 + OVER - 0.2), r.uniform(XN0 - OVER + 0.2, XN1 + OVER - 0.2), r.uniform(0.18, 0.38), lean_to, r)


def roof_part():
    b = Build()
    roof(b)
    # The south walls above the rail (fade with the roof), the door's jambs and lintel, the door, the south window.
    south_walls(b, FLOOR + RAIL, FLOOR + EAVES)
    d0, d1, dh = DOOR
    for a in (d0 - 0.06, d1 + 0.06):
        beam(b, (a, N0 + T / 2, FLOOR + RAIL), (a, N0 + T / 2, FLOOR + dh + 0.06), 0.12, T + 0.1, up=V3(0, 1, 0), segs=1)
    beam(b, (d0 - 0.2, N0 + T / 2, FLOOR + dh + 0.08), (d1 + 0.2, N0 + T / 2, FLOOR + dh + 0.08), T + 0.12, 0.16, segs=1)
    door(b)
    de, dn, du = DOOR_LANTERN
    beam(b, V3(de, N0 - T / 2, du + 0.32), V3(de, dn, du + 0.32), 0.03, 0.03, mat="HutIron", up=V3(1, 0, 0), segs=1)  # (its bracket)
    lantern(b, de, dn, du, size=1.15, chain_to=du + 0.32)
    window(b, "south")
    ivy(b, FLOOR + RAIL, 99.0)
    moss(b)
    for e, n, u1 in ((E0, N0, EAVES), (E1, N0, EAVES), (X1, XN0, X_LOW)):
        beam(b, (e, n, FLOOR + RAIL), (e, n, FLOOR + u1 - (0.12 if u1 > RAIL else 0.0)), 0.22, 0.22, up=V3(0, 1, 0), segs=1)
    beam(b, (E0, N0 + T / 2, FLOOR + EAVES - 0.3), (E1, N0 + T / 2, FLOOR + EAVES - 0.3), T + 0.06, 0.14, sag=0.015)
    return b.object("FerrymanHutRoof")


def hatch():
    """The trapdoor's lid: boards running north-south, two battens across, an iron ring, hinged at its north edge."""
    b = Build()
    h0, h1, k0, k1 = HATCH
    w, d = h1 - h0 - 0.04, k1 - k0 - 0.04
    e = -w / 2
    while e < w / 2 - 0.02:
        bw = min(rng.uniform(0.2, 0.26), w / 2 - e)
        block(b, e + 0.005, e + bw - 0.005, -d, 0.0, 0.0, 0.055, plank())
        e += bw
    for n in (-d * 0.2, -d * 0.8):
        block(b, -w / 2 + 0.05, w / 2 - 0.05, n - 0.05, n + 0.05, -0.04, 0.0, "Beam")
    ring_c = V3(0.0, -d + 0.2, 0.07)
    for k in range(10):
        a0, a1 = 2 * math.pi * k / 10, 2 * math.pi * (k + 1) / 10
        beam(b, ring_c + V3(0.07 * math.cos(a0), 0.07 * math.sin(a0), 0), ring_c + V3(0.07 * math.cos(a1), 0.07 * math.sin(a1), 0),
             0.02, 0.02, mat="HutIron_Metal", leaned=False, segs=1)
    for e in (-w * 0.3, w * 0.3):    # (its hinges, along the north edge)
        block(b, e - 0.07, e + 0.07, -0.06, 0.02, 0.0, 0.07, "HutIron_Metal")
    return b.object("FerrymanHutHatch")


def stool():
    """A low three-legged stool: a thick round seat, its legs splayed."""
    b = Build()
    seat, r, top, k = 0.05, 0.21, 0.46, 12
    ring_top = [V3(r * math.cos(2 * math.pi * i / k), r * math.sin(2 * math.pi * i / k), top) for i in range(k)]
    ring_bot = [p - V3(0, 0, seat) for p in ring_top]
    b.face(ring_top, "Plank3")
    b.face(list(reversed(ring_bot)), "Plank3")
    for i in range(k):
        j = (i + 1) % k
        b.face([ring_bot[i], ring_bot[j], ring_top[j], ring_top[i]], "Plank3")
    for i in range(3):
        a = 2 * math.pi * i / 3 + 0.3
        foot = V3(0.24 * math.cos(a), 0.24 * math.sin(a), 0.0)
        head = V3(0.12 * math.cos(a), 0.12 * math.sin(a), top - seat + 0.01)
        beam(b, foot, head, 0.05, 0.05, leaned=False, segs=1)
    return b.object("FerrymanHutStool")


def window_box(b):
    """A window box under the south window (the user: "flowers in a pot... hanging below windows"): a plank box on two
    brackets, dark soil, leaves, red poppies and pale asphodel (the island's own flowers, hub_foliage's tones) standing
    up before the glass, a trailing plant hanging over its front."""
    a0, a1, w0, _ = WINDOWS["south"]
    e0, e1 = a0 - 0.1, a1 + 0.1
    n_in, n_out = N0 - 0.075, N0 - 0.31          # (its back against the boards, its front out)
    u_top = FLOOR + w0 - 0.1                       # (just under the sill)
    u_bot = u_top - 0.22
    # The box: its bottom, front, back and ends, planks a little uneven.
    block(b, e0, e1, n_out, n_in, u_bot, u_bot + 0.035, "PlankDark", leaned=True)
    block(b, e0 - 0.01, e1 + 0.01, n_out - 0.03, n_out, u_bot - 0.01, u_top + 0.01, "Plank3", leaned=True)
    block(b, e0 + 0.03, e0 + 0.06, n_out, n_in, u_bot, u_top, "Plank1", leaned=True)
    block(b, e1 - 0.06, e1 - 0.03, n_out, n_in, u_bot, u_top - 0.015, "Plank1", leaned=True)
    block(b, e0, e1, n_in - 0.025, n_in, u_bot, u_top - 0.02, "Plank2", leaned=True)
    block(b, e0 + 0.06, e1 - 0.06, n_out, n_in - 0.025, u_bot + 0.035, u_top - 0.04, "HutSoil", leaned=True)
    # Its brackets: from the wall below up and out under the box.
    for e in (e0 + 0.15, e1 - 0.15):
        beam(b, (e, N0 - 0.05, u_bot - 0.3), (e, n_out + 0.06, u_bot - 0.02), 0.05, 0.05, up=V3(1, 0, 0), segs=1)
        block(b, e - 0.025, e + 0.025, n_out + 0.02, N0 - 0.03, u_bot - 0.06, u_bot - 0.01, "Beam", leaned=True)
    soil = u_top - 0.04
    fr = random.Random(41)
    # Leaves: a low mound of them along the box, some leaning out over its front.
    for _ in range(26):
        e = fr.uniform(e0 + 0.1, e1 - 0.1)
        n = fr.uniform(n_out + 0.04, n_in - 0.05)
        d = V3(fr.uniform(-0.5, 0.5), fr.uniform(-0.9, 0.2), 1.0).normalized()
        across = d.cross(V3(0, 0, 1)).normalized() if abs(d.z) < 0.99 else V3(1, 0, 0)
        board(b, V3(e, n, soil), d, across, d.cross(across), fr.uniform(0.1, 0.2), fr.uniform(0.045, 0.07), 0.01,
              mat=fr.choice(("BoxLeaf1", "BoxLeaf2")))
    # The trailing plant: strands hanging over the front, a leaf or two on each.
    for _ in range(7):
        e = fr.uniform(e0 + 0.1, e1 - 0.1)
        top = V3(e, n_out - 0.035, u_top + 0.02)
        length = fr.uniform(0.18, 0.42)
        d = V3(fr.uniform(-0.15, 0.15), -0.12, -1.0).normalized()
        board(b, top, d, V3(1, 0, 0), V3(0, -1, 0), length, 0.025, 0.012, mat="BoxLeaf2")
        for t in (0.45, 0.85):
            p = top + d * length * t
            board(b, p, V3(fr.uniform(-1, 1), -0.4, -0.3).normalized(), V3(0, 0, 1), V3(0, -1, 0), 0.07, 0.045, 0.01, mat="BoxLeaf1")
    # The flowers: a stalk each, a head of petals (a cup of four), poppies with a dark heart.
    for k in range(13):
        e = e0 + 0.12 + (e1 - e0 - 0.24) * (k + fr.uniform(-0.3, 0.3)) / 12
        n = fr.uniform(n_out + 0.05, n_in - 0.06)
        h = fr.uniform(0.16, 0.36)
        foot = V3(e, n, soil)
        head = foot + V3(fr.uniform(-0.05, 0.05), fr.uniform(-0.07, 0.01), h)
        beam(b, foot, head, 0.014, 0.014, mat="BoxStalk", segs=1)
        poppy = fr.random() < 0.55
        s = 0.05 if poppy else 0.04
        petal = fr.choice(("BoxPoppy1", "BoxPoppy2")) if poppy else "BoxAsphodel"
        for ang in range(4):
            a = math.pi / 2 * ang + fr.uniform(-0.2, 0.2)
            out = V3(math.cos(a), math.sin(a), 0.55).normalized()
            across = out.cross(V3(0, 0, 1)).normalized()
            board(b, head, out, across, out.cross(across), s, s * 0.9, 0.01, mat=petal)
        if poppy:
            block(b, head.x - 0.014, head.x + 0.014, head.y - 0.014, head.y + 0.014, head.z, head.z + 0.022, "BoxPoppyHeart", leaned=True)


# The grass growing at the hut's foot (the user: "tufts of grass sticking out, around the house here and there"):
# clumps along the walls' feet, thicker at the corners, none on the door's steps; a few on its roofs. The builder puts
# hub_foliage's grass at each (swaying, as the island's own), `s` its size.
def tufts():
    rng_t = random.Random(73)
    outline = [(E0, N0), (E1, N0), (E1, XN0), (X1, XN0), (X1, XN1), (E1, XN1), (E1, N1), (E0, N1)]   # (round it, east first)
    out = []

    def clump(e, n, ne, nn, count, near=0.04, far=0.3, spread=0.25, small=0.55, big=1.0):
        for _ in range(count):
            off = rng_t.uniform(near, far)
            along = rng_t.uniform(-spread, spread)
            pe, pn = e + ne * off - nn * along, n + nn * off + ne * along
            if -1.15 < pe < 1.15 and pn < N0 + 0.1:   # (the door's steps)
                continue
            out.append(dict(e=pe, n=pn, u=-0.02, yaw=rng_t.uniform(0, 360), s=rng_t.uniform(small, big), storey="ground"))
    # (2026-11-25, the user: "more tufts", then "mostly around the house... stick close to the house": every corner,
    # clumps along the walls, all of them hugging the wall's foot, within 0.3 m of it)
    for (ae, an), (be, bn) in zip(outline, outline[1:] + outline[:1]):
        length = math.hypot(be - ae, bn - an)
        de, dn = (be - ae) / length, (bn - an) / length
        ne, nn = dn, -de                              # (outward: the outline runs round anticlockwise)
        clump(ae, an, ne - de * 0.5, nn - dn * 0.5, rng_t.randint(3, 6), far=0.25)   # (at its corner)
        for _ in range(max(1, int(length / 0.9))):    # (along it)
            if rng_t.random() < 0.8:
                t = rng_t.uniform(0.06, 0.94)
                clump(ae + de * length * t, an + dn * length * t, ne, nn, rng_t.randint(1, 4))
    for e, n, s in ((5.6, -0.9, 0.5), (4.3, 1.6, 0.42), (5.9, 1.2, 0.38)):   # (on the lean-to's roof, in its low corner and by the wall)
        p = lean(V3(e, n, lean_to_u(e) + 0.03))
        out.append(dict(e=p.x, n=p.y, u=p.z, yaw=rng_t.uniform(0, 360), s=s, storey="roof"))
    p = lean(V3(-2.3, N0 - 0.25, roof_u(-2.3, N0) - 0.04))   # (one on the main roof, low by its eave)
    out.append(dict(e=p.x, n=p.y, u=p.z, yaw=rng_t.uniform(0, 360), s=0.45, storey="roof"))
    return out


# ---------------------------------------------------------------- his things, the light

JOURNAL_YAW = 184.0  # (the open journal turned to be read from the room: its pages' top to the wall)
RUG_YAW = 180.0     # (its oar along the room, east to west)
BED_YAW = 180.0     # (its head to the north)
CHEST_YAW = 184.0   # (2026-11-26, later, the user: "the chest is turned the wrong way": its lock faced the wall; now the room)

THINGS = [   # (the two stools by the hearth: solid since 2026-11-26, the user walked through them: "that seemed buggy")
    dict(model="ferryman_hut_stool", e=-2.35, n=-1.45, u=FLOOR, yaw=30.0, storey="ground", collider="box"),
    dict(model="ferryman_hut_stool", e=-2.4, n=0.65, u=FLOOR, yaw=200.0, storey="ground", collider="box"),
    # (his sea chest, 2026-11-25: the default FLUX prompt's first prop, art/ai/style_test_chest4; against the north wall
    # west of the trapdoor, its front to the room, a little askew)
    dict(model="style_test_chest4", e=-0.9, n=N1 - T - 0.38, u=FLOOR, yaw=CHEST_YAW, storey="ground", collider="box"),
    # (his journal on the desk, 2026-11-26: generated, hut_gen.py's journal; read it: the builder's Journal)
    dict(model="hut_gen_journal", e=DESK[0] + 0.45, n=DESK[2] + 0.27, u=DESK[4], yaw=JOURNAL_YAW, storey="ground", collider="none"),
    # (2026-11-26, later: the rug before the hearth, an oar woven in; his bed in the lean-to, along its east wall, its head
    # to the north: generated, hut_gen.py's rug and bed, where the code-built rug and cot were)
    dict(model="hut_gen_rug", e=E0 + T + 1.5, n=CHIMNEY[1], u=FLOOR, yaw=RUG_YAW, storey="ground", collider="none"),
    dict(model="hut_gen_bed", e=X1 - T - 0.62, n=(COT[2] + COT[3]) / 2, u=FLOOR, yaw=BED_YAW, storey="ground", collider="box"),
]

# The fires (fire.py: the builder's FireAt gives each its flames' shader, its light, embers and crackle).
FIRES = [
    dict(model="fire_hearth", e=E0 + T + 0.34, n=CHIMNEY[1], u=FLOOR + 0.2, yaw=0.0, base=0.06, height=0.5,
         range=6.5, intensity=2.2, colour="#ff8a45", flicker=0.3, embers=True, sound=True, storey="ground"),
    dict(model="fire_candle", e=DESK[1] - 0.2, n=DESK[3] - 0.2, u=DESK[4], yaw=20.0, base=0.13, height=0.06,
         range=2.8, intensity=0.9, colour="#ffb45a", flicker=0.15, embers=False, sound=False, storey="ground"),
]

LAMPS = [
    # (the hearth's and the desk's candles' light: FIRES; the lean-to's hanging lantern)
    dict(e=LANTERN[0], n=LANTERN[1], u=LANTERN[2], range=4.0, intensity=0.9, colour="#ffb866", flicker=0.06, storey="ground"),
    # (the lantern by the door, outside: with the roof's part, so off while you're inside)
    dict(e=DOOR_LANTERN[0], n=DOOR_LANTERN[1] - 0.15, u=DOOR_LANTERN[2], range=5.5, intensity=1.4, colour="#ffb866", flicker=0.06, storey="outside"),
    # (the windows' warmth, out onto the grass)
    dict(e=E0 - 0.8, n=sum(WINDOWS["west"][:2]) / 2, u=FLOOR + 1.4, range=4.5, intensity=1.0, colour="#ffb866", flicker=0.0, storey="outside"),
    dict(e=sum(WINDOWS["south"][:2]) / 2, n=N0 - 0.9, u=FLOOR + 1.5, range=4.5, intensity=1.0, colour="#ffb866", flicker=0.0, storey="outside"),
    dict(e=X1 + 0.8, n=PORTHOLE[0], u=FLOOR + PORTHOLE[1], range=3.5, intensity=0.8, colour="#ffb866", flicker=0.0, storey="outside"),
]


def write_places():
    import json
    import os
    here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.getcwd()
    repo = os.path.normpath(os.path.join(here, "..", "..", ".."))
    path = os.path.join(repo, "game", "Assets", "_Project", "Art", "Models", "Environment", "ferryman_hut.places.json")
    r3 = lambda v: round(float(v), 3)
    out = dict(floor=FLOOR, footprint=[r3(E1), r3(N1)],
               more=[r3((E1 + X1) / 2), r3((XN0 + XN1) / 2), r3((X1 - E1) / 2), r3((XN1 - XN0) / 2)],
               hatch=[r3((HATCH[0] + HATCH[1]) / 2), r3(HATCH[3])],
               things=[{k: (r3(v) if isinstance(v, float) else v) for k, v in t.items()} for t in THINGS],
               lights=[{k: (r3(v) if isinstance(v, float) else v) for k, v in l.items()} for l in LAMPS],
               fires=[{k: (r3(v) if isinstance(v, float) else v) for k, v in f.items()} for f in FIRES],
               tufts=[{k: (r3(v) if isinstance(v, float) else v) for k, v in t.items()} for t in tufts()])
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(out, f, indent=1)
    print(f"[ferryman_hut] {len(THINGS)} things, {len(FIRES)} fires, {len(LAMPS)} lights -> {path}")


def build(variant):
    if variant == "ground":
        write_places()
    return [{"ground": ground, "roof": roof_part, "hatch": hatch, "stool": stool}[variant]()]
