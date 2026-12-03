"""The Hub, the level: its islands grown from the floors of the level drawn in the level editor
(game/Assets/_Project/Levels/the_hub.json, format "level/2": floors as paths, rounds and rectangles, in metres; everything
that isn't floor is deep water, rowed freely), not taken literally: each shore wanders, shingle slopes into the water,
turf on top in patches, worn ways between the places on it (its landing, its buildings, its lantern).

Built in increments (the user's, 2026-11-18): at first only the Ferryman's isle, the respite and Small Rock. Since
2026-12-03 (the user: "create some islands here, as a blueprint, which I can edit later") every island in the file is
grown. A floor can say what its island is called on the chart (`name`) and what it's like (`look`: turf, the default;
rock; marsh, low and wet, reeds and willows; sand, a bar of shingle; graves, asphodel and cypresses; lush, greener
turf); its `top` is its own height (a cliff's 4.8 stands sheer from the water).

How floors read:
- top 0.5: ground (the quay's level); a narrow path (3.5 m or less) at 0.5 is a jetty of planks over the water (the
  builder lays it: spots' "jetties"), not land; a landing (DK) anywhere else gets a landing stage from the shore out to
  it (a beach is no place to moor: the boat runs aground);
- top 2.4: raised ground: a round or rect is an old paved square, walled round (a retaining wall of the hamlet's
  stone, its foot on the ground below); a path at 2.4 is the steps up to it, cheeked either side;
- an island holding the merchant's wreck (WRK), or with a floor of look "rock" or 3 m or more high, is bare rock: no
  turf, its top rough.
Everything else is generated round the markers (kept clear of what stands on them; the ground levelled under each
building): the ways (worn earth between the places: a spanning tree of them), and the growing things (hub_foliage:
grass, asphodel, poppies, ferns, bushes, willows by the shore, cypresses, dead trees; reeds and lilies in the
shallows; rocks along the shores). Nothing tall stands just south of a way or a building (the camera looks north).
Where everything went, and each marker's ground height, it writes to Levels/the_hub.spots.json for the scene builder."""
import json
import math
import os
import random
import zlib

import bmesh
import bpy
import numpy as np

import chart
import masonry as m

HERE = os.path.dirname(os.path.abspath(__file__))
LEVEL = os.path.normpath(os.path.join(HERE, "..", "..", "..", "game", "Assets", "_Project", "Levels", "the_hub.json"))
SPOTS = LEVEL.replace(".json", ".spots.json")
TEXTURES = os.path.normpath(os.path.join(HERE, "..", "..", "..", "game", "Assets", "_Project", "Art", "Textures"))
CHART_NAMES = {"ferryman": "The Ferryman's Isle", "respite": "The Waiting Hamlet", "rock": "Small Rock"}   # (the merchant's: "Small Rock" since 2026-11-26, the user's name; was "The Merchant's Rock")

LOOKS = ("turf", "rock", "marsh", "sand", "graves", "lush")   # (a floor's `look`: what its island is like)
# Small Rock's generated rock formations (hub_gen.py's rock_<kind>): only those made 3D so far (TRELLIS.2's quota ran
# out after the stack, 2026-11-26: the cluster, shelf and spire come in as they're meshed)
FORMATION_KINDS = [kind for kind in ("stack", "cluster", "shelf", "spire")
                   if os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "ai", "hub_rock_" + kind, "trellis.glb"))] or ["boulder"]
GREENER = 0.85                # (the respite's turf: bare earth through it this much less; the Ground shader's B)
SATELLITE = 8.0               # (metres of water: an islet this close to a built island, with a marker on it, is built too)
STEP = 0.5                    # the ground's grid (m)
GROUND = 0.5                  # the ground's top (the quay's level)
SHORE = 2.2                   # the shingle: from this far inland of the shore line down to the waterline
TILE = 16.0                   # the ground in tiles this size (each lit by the lights near it)
CLEAR = {"HUT": 7.0, "RU": 5.0, "MP": 3.0, "BN": 1.6, "ME": 3.0, "LT": 1.2, "DK": 3.5, "BOAT": 3.0, "WRK": 4.5,
         "LG": 3.0, "START": 2.0, "SEAL": 1.0, "RW": 3.5, "CG": 2.2, "LA": 1.5, "AR": 1.5,
         "FIRE": 2.6, "HP": 2.4, "WS": 1.2, "SM": 4.2,
         "AE": 4.5, "FAR": 3.0, "KP": 1.5, "CH": 1.0, "EM": 1.0, "OB": 1.2, "FN": 1.0, "HB": 1.0, "KS": 1.0, "CV": 2.0,
         "IW": 2.0, "PP": 1.0, "RT": 1.0}   # (2026-12-03: the Areas' gates, the Far shore, the finds)  # (kept clear of growing things; the bonfire and the logs round it, 2026-11-26; a hook post's pull and landing, a Warm Stone)
SEGMENT, LANDING = 4.76, 3.2  # (a jetty's walk piece, with its gap; its landing's length: the builder's jetty.py pieces)
LEVELLED = {"PIER": (2.2, 2.2), "HUT": (6.7, 3.7), "RU": (6.0, 6.0), "MP": (2.6, 2.6), "BN": (1.2, 1.2), "ME": (1.8, 1.8), "LT": (0.8, 0.8),
            "LG": (2.0, 2.0), "RW": (3.0, 3.0), "CG": (1.6, 1.6), "LA": (1.2, 1.2), "AR": (1.2, 1.2), "SM": (3.0, 2.6),
            "AE": (3.2, 3.2)}   # (the ground made flat under them: half-sizes, e and n)
HUT_AT = (0.0, 0.0)  # (where the Ferryman's hut stands: set as the level is read)
RESPITE_AT = (0.0, 0.0)  # (the respite's lantern: his jetty's boat moors facing it)
PLACES = ("HUT", "RU", "MP", "ME", "LG", "BN", "AE")     # (the ways join these, the landings and the steps)


# ---------------------------------------------------------------- the level

def terrain():
    """The level's terrain stamps (the map editor's, 2026-11-30: docs/notes/map-editor.md): brushed on in the Unity level
    editor, each a round of ground changed: `kind` raise / lower (by `amount` metres at its middle, easing to nothing at
    `r`), flatten (to `u`, metres above the water), smooth (its lumps eased out), paint (`paint`: way, shingle, rock,
    turf, green: what the ground is)."""
    with open(LEVEL, encoding="utf-8") as f:
        return [s for s in json.load(f).get("terrain", []) if "e" in s and "n" in s and s.get("r", 0) > 0]


def stamp_falloff(s, E, N):
    """How much a stamp counts at each point: 1 in its middle, easing (smoothstep) to 0 at its radius."""
    x = np.clip(1.0 - np.hypot(E - s["e"], N - s["n"]) / s["r"], 0, 1)
    return x * x * (3 - 2 * x)


def level():
    with open(LEVEL, encoding="utf-8") as f:
        d = json.load(f)
    s = d.get("scale", 1.0) or 1.0
    floors = []
    for f in d["floors"]:
        g = dict(f)
        g["top"] = f.get("top", 0.5)
        if f["type"] == "path":
            g["points"] = [(p[0] * s, p[1] * s) for p in f["points"]]
            g["width"] = f["width"] * s
        elif f["type"] == "circle":
            g["e"], g["n"], g["r"] = f["e"] * s, f["n"] * s, f["r"] * s
        else:
            g["e"], g["n"], g["w"], g["h"] = f["e"] * s, f["n"] * s, f["w"] * s, f["h"] * s
        floors.append(g)
    marks = [dict(code=mk["code"], e=mk["e"] * s, n=mk["n"] * s, label=mk.get("label", "") or "", note=mk.get("note", "") or "",
                  **{k: mk[k] for k in ("id", "yaw", "scale") if k in mk})   # (the map editor's, 2026-11-30)
             for mk in d["markers"]]
    return floors, marks


def slug(text):
    """A name as a place's key ("The Bell Tower" -> "bell_tower"): what a save remembers it charted by."""
    words = [w for w in "".join(c.lower() if c.isalnum() else " " for c in text).split() if w not in ("the", "a", "an", "of")]
    return "_".join(words)


def jetty(f):
    return f["type"] == "path" and f["width"] <= 3.5 and abs(f["top"] - GROUND) < 0.05


def steps(f):
    return f["type"] == "path" and f["top"] > 1.5 and f["top"] < 3.0


def raised(f):
    return f["type"] != "path" and 1.5 < f["top"] < 3.0


def land(f):
    return 0.0 < f["top"] and not jetty(f)


def cliff(f):
    return f["type"] != "path" and f["top"] >= 3.0


def sd(f, E, N, rounded=False):
    """Signed distance to a floor (negative inside); `rounded`: a rect's corners rounded off (land: no island is a
    box)."""
    if f["type"] == "circle":
        return np.hypot(E - f["e"], N - f["n"]) - f["r"]
    if f["type"] == "rect":
        a = math.radians(f.get("rot", 0) or 0)
        de, dn = E - f["e"], N - f["n"]
        u = de * math.cos(a) + dn * math.sin(a)
        v = -de * math.sin(a) + dn * math.cos(a)
        R = 0.3 * min(f["w"], f["h"]) if rounded else 0.0
        qx, qy = np.abs(u) - f["w"] / 2 + R, np.abs(v) - f["h"] / 2 + R
        return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - R
    return along(f["points"], E, N)[0] - f["width"] / 2


def along(points, E, N):
    """Distance to a polyline and the distance along it of the nearest point."""
    best = np.full(np.shape(E), np.inf)
    at = np.zeros(np.shape(E))
    run = 0.0
    for (e0, n0), (e1, n1) in zip(points, points[1:]):
        de, dn = e1 - e0, n1 - n0
        L = math.hypot(de, dn) or 1e-9
        t = np.clip(((E - e0) * de + (N - n0) * dn) / (L * L), 0, 1)
        d = np.hypot(E - e0 - t * de, N - n0 - t * dn)
        closer = d < best
        best = np.where(closer, d, best)
        at = np.where(closer, run + t * L, at)
        run += L
    return best, at


def extent(f):
    if f["type"] == "circle":
        return f["e"] - f["r"], f["e"] + f["r"], f["n"] - f["r"], f["n"] + f["r"]
    if f["type"] == "rect":
        r = math.hypot(f["w"], f["h"]) / 2
        return f["e"] - r, f["e"] + r, f["n"] - r, f["n"] + r
    es = [p[0] for p in f["points"]]
    ns = [p[1] for p in f["points"]]
    w = f["width"] / 2
    return min(es) - w, max(es) + w, min(ns) - w, max(ns) + w


def islands(floors, marks):
    """The floors in islands (those that touch), each with its markers: every island with land in it."""
    n = len(floors)
    parent = list(range(n))

    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    for i in range(n):
        for j in range(i + 1, n):
            a, b = extent(floors[i]), extent(floors[j])
            lo_e, hi_e, lo_n, hi_n = max(a[0], b[0]), min(a[1], b[1]), max(a[2], b[2]), min(a[3], b[3])
            if lo_e > hi_e + 1 or lo_n > hi_n + 1:
                continue
            E, N = np.meshgrid(np.arange(lo_e - 1, hi_e + 1.01, 1.0), np.arange(lo_n - 1, hi_n + 1.01, 1.0))
            if np.any((sd(floors[i], E, N) < 0.5) & (sd(floors[j], E, N) < 0.5)):
                parent[root(i)] = root(j)
    groups = {}
    for i in range(n):
        groups.setdefault(root(i), []).append(floors[i])
    # Each marker belongs to the one island it's nearest (within 12 m of its floors), never to two: with the islands
    # drawn close, one island would take in another's landing, or a ruin meant for the next island over.
    nearest, satellite_of = {}, {}
    for idx, mk in enumerate(marks):
        best = None
        for key, fl in groups.items():
            dist = min(float(sd(f, np.array(mk["e"]), np.array(mk["n"]))) for f in fl)
            if dist < 12 and (best is None or dist < best[0]):
                best = (dist, key)
        if best:
            nearest[idx] = best[1]
    out = []
    built = {key for key, fl in groups.items() if any(land(f) for f in fl)}

    # (an islet off an island, small, with no landing of its own, is part of it, as rocky as it: 2026-11-26, the Hook's
    # islet off Small Rock and its Warm Stone)
    def small(fl):
        ext = [extent(f) for f in fl]
        return max(max(x[1] for x in ext) - min(x[0] for x in ext), max(x[3] for x in ext) - min(x[2] for x in ext)) <= 8.0
    for key, fl in groups.items():
        if key not in built or not small(fl) or any(marks[idx]["code"] == "DK" for idx in nearest if nearest[idx] == key):
            continue
        for other in [o for o in built if o != key and o not in satellite_of and not small(groups[o])]:
            gap = min(float(np.min(sd(f, *np.meshgrid(*[np.linspace(lo, hi, 24) for lo, hi in ((extent(g)[0], extent(g)[1]), (extent(g)[2], extent(g)[3]))]))))
                      for f in groups[other] for g in fl)
            if gap < SATELLITE:
                built.add(key)
                satellite_of[key] = other
                break
    for key, fl in groups.items():
        ext = [extent(f) for f in fl]
        box = (min(x[0] for x in ext) - 10, max(x[1] for x in ext) + 10, min(x[2] for x in ext) - 10, max(x[3] for x in ext) + 10)
        mine = [mk for idx, mk in enumerate(marks) if nearest.get(idx) == key]
        if key in built:
            kin = [mk for idx, mk in enumerate(marks) if nearest.get(idx) in (key, satellite_of.get(key))]
            kin_floors = fl + (groups[satellite_of[key]] if key in satellite_of else [])
            look = next((f["look"] for f in kin_floors if f.get("look") in LOOKS), "turf")
            rocky = any(mk["code"] == "WRK" for mk in kin) or look == "rock" or any(cliff(f) for f in kin_floors)
            name = next((f["name"] for f in fl if f.get("name")), "")
            out.append(dict(floors=fl, marks=mine, box=box, rocky=rocky, satellite=key in satellite_of,
                            look="rock" if rocky else look, name=name))
    return out


# ---------------------------------------------------------------- the ground

class Island:
    def __init__(self, data, seed):
        self.floors = data["floors"]
        self.marks = data["marks"]
        self.box = data["box"]
        self.rocky = data["rocky"]
        self.look = data.get("look", "turf")
        self.title = data.get("name", "")   # (its name on the chart, from its floors)
        rng = np.random.default_rng(seed)
        size = min(min(x[1] - x[0], x[3] - x[2]) for x in (extent(f) for f in self.floors if land(f)))
        self.waves = [(rng.uniform(0, 2 * math.pi), rng.uniform(0, 2 * math.pi), wl, amp)
                      for wl, amp in ((size * 0.75, size * 0.11), (23.0, 1.9), (11.0, 1.1), (5.5, 0.45), (2.8, 0.18))]
        self.lumps = [(rng.uniform(0, 2 * math.pi), rng.uniform(0, 2 * math.pi), wl, amp)
                      for wl, amp in (((8.0, 0.36), (3.6, 0.16), (1.8, 0.04)) if self.rocky else ((9.0, 0.07), (4.0, 0.035)))]
        self.lands = [f for f in self.floors if land(f)]
        # (the floors whose own height the ground takes: not the raised squares or their steps)
        self.plain = [f for f in self.lands if not raised(f) and not steps(f)] or self.lands
        self.high = [f for f in self.floors if raised(f)]
        self.stairs = [f for f in self.floors if steps(f)]
        self.jetties = [f for f in self.floors if jetty(f)]
        # Each stair runs from its low end (outside the raised floor) up to where it meets the raised floor's edge.
        self.flights = []
        for f in self.stairs:
            pts = list(f["points"])
            hi_sd = lambda e, n: min(float(sd(h, np.array(e), np.array(n))) for h in self.high) if self.high else 99
            if hi_sd(*pts[0]) < hi_sd(*pts[-1]):
                pts.reverse()
            # Where along it the raised floor's edge is (walk it in small steps).
            total = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts, pts[1:]))
            edge = total
            for k in range(int(total / 0.05) + 1):
                s = k * 0.05
                p = point_along(pts, s)
                if hi_sd(*p) < 0.25:
                    edge = s
                    break
            self.flights.append(dict(points=pts, width=f["width"], edge=edge, top=f["top"]))

    def noise(self, waves, E, N):
        out = np.zeros(np.shape(E))
        for p1, p2, wl, amp in waves:
            k = 2 * math.pi / wl
            out += amp * np.sin(E * k * 0.83 + N * k * 0.56 + p1) * np.sin(N * k * 0.91 - E * k * 0.42 + p2)
        return out

    def fields(self, E, N):
        """d (from the shore line, negative inland), u (the ground's height), and what the ground is."""
        E = np.asarray(E, float)
        N = np.asarray(N, float)
        d0 = np.min([sd(f, E, N, rounded=not raised(f)) for f in self.lands], axis=0)
        # The shore wanders, less so near what stands on it (and not at all under the raised squares).
        damp = np.ones(np.shape(E))
        for mk in self.marks:
            if mk["code"] in ("DK", "BOAT", "DR", "RK", "CU", "LA", "AR"):
                continue
            dist = np.hypot(E - mk["e"], N - mk["n"])
            damp = np.minimum(damp, np.clip((dist - 5.0) / 7.0, 0.15, 1.0))
        d = d0 + self.noise(self.waves, E, N) * damp
        # Each floor's own height (2026-12-03: a cliff stands at its top, a marsh lies low): the nearest floor's.
        if len(self.plain) == 1:
            base = np.full(np.shape(E), float(self.plain[0]["top"]))
        else:
            nearest_floor = np.argmin(np.stack([sd(f, E, N, rounded=True) for f in self.plain]), axis=0)
            base = np.array([float(f["top"]) for f in self.plain])[nearest_floor]
        sq = np.min([sd(f, E, N) for f in self.high], axis=0) if self.high else np.full(np.shape(E), 99.0)
        d = np.minimum(d, sq - 1.6)  # (the squares stand on land, a step of ground round their walls)
        lump = self.noise(self.lumps, E, N)
        top = base + ((lump * 1.1 + 0.45) if self.rocky else lump) * np.clip(-d / 3.0, 0, 1)  # (rock: rounded swells)
        # Levelled under what stands (its own height: the ground's, or the raised square's).
        level = np.zeros(np.shape(E))
        for mk in self.marks:
            if mk["code"] in LEVELLED:
                he, hn = LEVELLED[mk["code"]]
                q = np.maximum(np.abs(E - mk["e"]) - he, np.abs(N - mk["n"]) - hn)
                level = np.maximum(level, np.clip(1.0 - q / 1.5, 0, 1))
        top = top * (1 - level) + base * level
        # The terrain stamps' heights (the map editor's), in the order they were brushed.
        for s in getattr(self, "stamps", []):
            k = s.get("kind")
            if k not in ("raise", "lower", "flatten", "smooth"):
                continue
            w = stamp_falloff(s, E, N)
            if k == "raise":
                top = top + w * s.get("amount", 0.5)
            elif k == "lower":
                top = top - w * s.get("amount", 0.5)
            elif k == "flatten":
                top = top + (s["u"] - top) * w if "u" in s else top + (base - top) * w
            else:
                top = top + (base - top) * w * min(1.0, s.get("amount", 1.0))
        # The shore: shingle down to the waterline, on under the water to wading depth, then a drop.
        s = np.clip((d + SHORE) / SHORE, 0, 1)
        shingle = top + (0.02 - top) * (1 - (1 - s) ** 1.6)
        under = 0.02 + (-0.3 - 0.02) * np.clip(d / 1.1, 0, 1)
        drop = -0.3 + (-1.6 + 0.3) * np.clip((d - 1.1) / 0.6, 0, 1)
        u = np.where(d < -SHORE, top, np.where(d < 0, shingle, np.where(d < 1.1, under, drop)))
        # The raised squares, and their steps.
        u = np.where(sq < 0.25, self.high[0]["top"] if self.high else u, u)
        stair = np.zeros(np.shape(E), bool)
        for fl in self.flights:
            dist, at = along(fl["points"], E, N)
            inside = (dist < fl["width"] / 2 + 0.4) & (at <= fl["edge"] + 0.3) & (sq >= 0.25)
            ramp = GROUND + (fl["top"] - GROUND) * np.clip(at / max(fl["edge"], 0.1), 0, 1) - 0.05
            u = np.where(inside, np.minimum(np.maximum(u, ramp), fl["top"]), u)
            stair |= inside
        return d, u, sq, stair

    def height(self, e, n):
        return float(self.fields(np.array([e]), np.array([n]))[1][0])


def point_along(pts, s):
    for a, b in zip(pts, pts[1:]):
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        if s <= L or b is pts[-1]:
            t = min(1.0, s / L) if L else 0.0
            return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
        s -= L
    return pts[-1]


# ---------------------------------------------------------------- the ways

JETTY_RUN = 4.0   # (metres: a jetty's way runs straight in along its line for this long)


def ways(isle):
    """Worn ways between the places on an island: a spanning tree of them (shortest first), each a wandering line."""
    nodes = []
    for mk in isle.marks:
        if mk["code"] == "HUT":
            nodes.append((mk["e"], mk["n"] - 4.3))  # (its door's steps, south: ferryman_hut.py's hut, 2026-11-23)
        elif mk["code"] == "RU":
            nodes.append((mk["e"], mk["n"] - 5.0))  # (in front of it, south)
        elif mk["code"] in ("ME", "LG"):
            nodes.append((mk["e"], mk["n"] - 1.5))
        elif mk["code"] == "SM":
            nodes.append((mk["e"], mk["n"] - 3.2))  # (before its open front, south: the smithy, 2026-11-30)
        elif mk["code"] == "AE":
            nodes.append((mk["e"], mk["n"]))  # (an Area's way in: the way leads to its gate, 2026-12-03)
        elif mk["code"] == "DK":
            nodes.append(ashore(isle, mk["e"], mk["n"]))
    for fl in isle.flights:
        p0 = fl["points"][0]
        nodes.append((p0[0], p0[1]))
    # A jetty's way comes straight in along it for its last few metres (2026-11-26, the user: "the little road doesnt
    # align very nicely with the dock/jetty": it met the jetty's root slantwise): its node is that run's inland end,
    # the run itself added after.
    runs = []
    for f in isle.jetties:
        root, end = jetty_root(isle, f)
        L = math.dist(root, end) or 1.0
        d = ((end[0] - root[0]) / L, (end[1] - root[1]) / L)
        inland = (root[0] - d[0] * JETTY_RUN, root[1] - d[1] * JETTY_RUN)
        nodes.append(inland)
        runs.append([(inland[0] + (root[0] - inland[0]) * i / 8, inland[1] + (root[1] - inland[1]) * i / 8) for i in range(9)])
    # (a landing whose spot ashore is by a jetty's root is that jetty's: its way is the jetty's run, not a spur to it)
    roots = [r[-1] for r in runs]
    nodes = [p for p in nodes if p in [r[0] for r in runs] or not any(math.dist(p, q) < 3.0 for q in roots)]
    # (the respite, the island with its lantern: one way only, up from its landing to the lantern's green; the rest kept
    # green, as the Ferryman's isle is: 2026-11-30, the user: "The roads are a bit messy on respite, lets keep stuff
    # green with some brown")
    lantern = next((mk for mk in isle.marks if mk["code"] == "MP"), None)
    if lantern is not None:
        landing = [ashore(isle, mk["e"], mk["n"]) for mk in isle.marks if mk["code"] == "DK"]
        nodes = landing[:1] + [(lantern["e"], lantern["n"] - 2.2)]
    # (on a raised square, no ways: it's paved)
    nodes = [p for p in nodes if not any(float(sd(h, np.array(p[0]), np.array(p[1]))) < 0 for h in isle.high)]
    if len(nodes) < 2:
        return []
    joined, edges = {0}, []
    while len(joined) < len(nodes):
        best = None
        for i in joined:
            for j in range(len(nodes)):
                if j in joined:
                    continue
                dd = math.dist(nodes[i], nodes[j])
                if best is None or dd < best[0]:
                    best = (dd, i, j)
        joined.add(best[2])
        edges.append((nodes[best[1]], nodes[best[2]]))
    lines = []
    for k, (a, b) in enumerate(edges):
        L = math.dist(a, b)
        count = max(2, int(L / 0.5))
        pe, pn = -(b[1] - a[1]) / (L or 1), (b[0] - a[0]) / (L or 1)
        line = []
        for i in range(count + 1):
            t = i / count
            w = math.sin(math.pi * t) * (0.6 * math.sin(t * L * 0.21 + k) + 0.35 * math.sin(t * L * 0.53 + 2 * k))
            line.append((a[0] + (b[0] - a[0]) * t + pe * w, a[1] + (b[1] - a[1]) * t + pn * w))
        lines.append(line)
    return lines + runs


def ashore(isle, e, n):
    """The nearest point to (e, n) on the ground's top (a landing's 'ashore': up the shingle)."""
    best = None
    for r in np.arange(0.5, 25, 0.5):
        for a in np.arange(0, 2 * math.pi, math.pi / 24):
            pe, pn = e + math.cos(a) * r, n + math.sin(a) * r
            d, u, _, _ = isle.fields(np.array([pe]), np.array([pn]))
            if d[0] < -SHORE - 0.3:
                best = (pe, pn)
                break
        if best:
            break
    return best or (e, n)


def jetty_root(isle, f):
    """Where a jetty leaves the land (its first point out past the shingle's top) and where it ends."""
    pts = list(f["points"])
    d_end = [float(isle.fields(np.array([p[0]]), np.array([p[1]]))[0][0]) for p in (pts[0], pts[-1])]
    if d_end[0] > d_end[1]:
        pts.reverse()
    total = sum(math.dist(a, b) for a, b in zip(pts, pts[1:]))
    s = 0.0
    while s < total:
        p = point_along(pts, s)
        if float(isle.fields(np.array([p[0]]), np.array([p[1]]))[0][0]) > -SHORE - 0.2:
            break
        s += 0.25
    return point_along(pts, s), pts[-1]


def near_way(lines, E, N):
    best = np.full(np.shape(E), np.inf)
    for line in lines:
        best = np.minimum(best, along(line, E, N)[0])
    return best


# ---------------------------------------------------------------- the mesh

# The ground's colours (sRGB), blended per vertex (the user, 2026-11-18: the ground looked "low resolution and boxy"):
# one material, its colour painted on the vertices and smoothly shaded, the kinds of ground running softly into each
# other. (It was a material per 0.5 m square, each shaded flat: staircased edges, a mosaic of facets.)
COLOURS = {
    "turf_dark": "#38542c", "turf_light": "#55783a", "turf_dry": "#6c7140",  # (greener: the user found it "very milky")
    "path": "#71665a", "path_dark": "#5f5549",
    "shingle_light": "#8a8781", "shingle_dark": "#6a6864",
    "wet": "#47494b", "mud": "#2c2e2d", "rock": "#4a4846",
    "bare_dark": "#2c2b29", "bare_light": "#4b4945", "lichen": "#4a5240",
    "grout": "#4a4640", "stone": "#7d796f",
}


def rgb(hexa):
    return np.array([int(hexa[i:i + 2], 16) / 255 for i in (1, 3, 5)])


def to_linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


class Together:
    """Two islands as one (for the chart: an islet with the island it's off): each field from whichever is nearer."""

    def __init__(self, a, b):
        self.a, self.b = a, b
        self.box = (min(a.box[0], b.box[0]), max(a.box[1], b.box[1]), min(a.box[2], b.box[2]), max(a.box[3], b.box[3]))
        self.rocky, self.marks = a.rocky, a.marks + b.marks

    def fields(self, E, N):
        fa, fb = self.a.fields(E, N), self.b.fields(E, N)
        nearer = fb[0] < fa[0]
        return tuple(np.where(nearer, y, x) for x, y in zip(fa, fb))


def rockness(E, N, D, U, seed):
    """A rocky island's ground (Small Rock, 2026-11-26, the user: "very grey and basic... hasn't received the new
    artstyle"): above 0 bare rock (its swells' tops, along its shore), below it turf and moss (its hollows)."""
    return (soft_noise(E, N, (4.2, 2.1), seed + 7) * 0.3 + (U - GROUND - 0.55) * 0.5
            + np.clip((D + 3.0) * 0.45, 0, 0.9))


def soft_noise(E, N, waves, seed):
    """Smooth noise in about [-1, 1]: a few products of sines at these wavelengths (m), phases by seed."""
    r = np.random.default_rng(seed)
    out = np.zeros(np.shape(E))
    for wl in waves:
        p1, p2 = r.uniform(0, 2 * math.pi, 2)
        k = 2 * math.pi / wl
        out += np.sin(E * k * 0.83 + N * k * 0.56 + p1) * np.sin(N * k * 0.91 - E * k * 0.42 + p2)
    return out / max(1, len(waves)) * 1.6


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def blend(a, b, t):
    t = np.asarray(t, float)
    return a * (1 - t[..., None]) + b * t[..., None]


def ground(isle, lines, name):
    e0, e1, n0, n1 = isle.box
    es = np.arange(e0, e1 + 1e-6, STEP)
    ns = np.arange(n0, n1 + 1e-6, STEP)
    E, N = np.meshgrid(es, ns, indexing="xy")
    rng = np.random.default_rng(zlib.crc32(name.encode()))
    E2 = E + rng.uniform(-0.12, 0.12, E.shape)
    N2 = N + rng.uniform(-0.12, 0.12, N.shape)
    D, U, SQ, ST = isle.fields(E2, N2)
    W = near_way(lines, E2, N2) if lines else np.full(E.shape, np.inf)
    seed = zlib.crc32(name.encode()) % 1000

    # ---- What the ground is, per vertex, softly (MyGame/Ground cuts it crisp and draws its detail, per pixel: the
    # user found the colours blended per vertex "slimy... no distinctness"): R a worn way, G shingle, A what the island's
    # made of (0 turf, 0.5 stone: the steps and under a square's flags, 1 bare rock). Height and slope (wet, mud, rock
    # showing) the shader reads for itself.
    jag = soft_noise(E2, N2, (2.3, 1.4), seed + 1) * 0.12
    way = smoothstep(1.15, 0.45, W + jag) * (0.75 if isle.rocky else 1.0)   # (a rocky island's too since 2026-11-26: fainter)
    if isle.rocky:
        shingle = smoothstep(-0.9, 0.3, D + jag)
    elif isle.look == "sand":
        shingle = np.ones(E.shape)   # (a bar of shingle, all of it)
    else:
        shingle = smoothstep(-SHORE - 0.5, -SHORE + 0.7, D + jag * 2)
    if isle.look == "marsh":
        # (low and wet: bare mud breaking through the turf in pools of it)
        mud = smoothstep(0.25, 0.65, soft_noise(E2, N2, (7.0, 3.3), seed + 3) * 0.5 + 0.5) * 0.9
        way = np.maximum(way, mud)
    base = (np.ones(E.shape) if isle.rocky   # (all rock: the turf in its hollows read as poison green, the user, 2026-11-26)
            else np.where((SQ < 0.25) | ST, 0.5, 0.0))
    gy, gx = np.gradient(U, STEP)
    # (B: how much greener its turf, less bare earth: the respite's, the island with the lantern, 2026-11-30)
    green = np.full(E.shape, GREENER if any(mk["code"] == "MP" for mk in isle.marks) or isle.look == "lush" else 0.0)
    # The terrain stamps' paint (the map editor's): what the ground is, brushed on.
    way, shingle, base = np.array(way, float), np.array(shingle, float), np.array(base, float)
    for s in getattr(isle, "stamps", []):
        if s.get("kind") != "paint":
            continue
        w = stamp_falloff(s, E2, N2) * min(1.0, s.get("amount", 1.0))
        what = s.get("paint", "turf")
        if what == "way":
            way = np.maximum(way, w)
        elif what == "shingle":
            shingle = np.maximum(shingle, w)
        elif what == "rock":
            base = np.maximum(base, w)
        elif what == "green":
            green = np.maximum(green, w)
        else:   # (turf: back to grass)
            way, shingle, base = way * (1 - w), shingle * (1 - w), base * (1 - w)
    weights = np.stack([to_linear(np.clip(way, 0, 1)), to_linear(np.clip(shingle, 0, 1)), to_linear(green)], axis=-1)

    # ---- The normals, from the height field itself (so the tiles meet without a seam).
    nx, ny = -gx, -gy
    nz = np.ones_like(U)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    normal = np.stack([nx / length, ny / length, nz / length], axis=-1)

    rows, cols = E.shape
    keep = D < 2.6
    index = -np.ones(E.shape, int)
    verts, vcol, vnorm = [], [], []
    for i in range(rows):
        for j in range(cols):
            if keep[i, j]:
                index[i, j] = len(verts)
                verts.append((-E2[i, j], -N2[i, j], U[i, j]))
                vcol.append((float(weights[i, j, 0]), float(weights[i, j, 1]), float(weights[i, j, 2]), float(base[i, j])))
                gn = normal[i, j]
                vnorm.append((-float(gn[0]), -float(gn[1]), float(gn[2])))  # (game to Blender: e, n flipped)
    faces = []
    for i in range(rows - 1):
        for j in range(cols - 1):
            q = [index[i, j], index[i, j + 1], index[i + 1, j + 1], index[i + 1, j]]
            if min(q) < 0:
                continue
            faces.append((q[0], q[3], q[2], q[1]))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.materials.append(m.kit.mat("HubGround_Ground", "#5a6b45"))
    me.validate()
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    for f in bm.faces:
        f.normal_update()
        if f.normal.z < 0:
            f.normal_flip()
    bm.to_mesh(me)
    bm.free()
    attr = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    attr.data.foreach_set("color", [c for v in vcol for c in v])
    me.shade_smooth()
    me.normals_split_custom_set_from_vertices(vnorm)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def flagstones(isle, name):
    """The raised squares' paving: real flags, ~1.1 m, each row set half a stone over (a running bond), their tones
    by chance, a few tipped a hair, the dark joints between them (the ground's grout under them)."""
    if not isle.high:
        return []
    rng = random.Random(zlib.crc32(name.encode()) + 7)
    tones = [m.mat(f) for f in (("RuinFlag1", "#7d796f"), ("RuinFlag2", "#716d65"), ("RuinFlag3", "#868275"), ("RuinFlagMoss", "#6b7060"))]
    parts = []
    size, gap = 1.1, 0.07
    for h in isle.high:
        x0, x1, y0, y1 = extent(h)
        top = h["top"]
        row = 0
        n = y0
        while n < y1:
            e = x0 - (size / 2 if row % 2 else 0)
            while e < x1:
                w = size * rng.uniform(0.85, 1.15)
                ce, cn = e + w / 2, n + size / 2
                corners = np.array([[ce - w / 2, cn - size / 2], [ce + w / 2, cn - size / 2], [ce - w / 2, cn + size / 2], [ce + w / 2, cn + size / 2]])
                if float(np.max(sd(h, corners[:, 0], corners[:, 1]))) < -0.12:
                    tone = tones[3] if rng.random() < 0.08 else rng.choice(tones[:3])
                    parts.append(m.kit.part("Flag", m.kit.cube(), tone,
                                            m.kit.M((-ce, -cn, top - 0.03 + rng.uniform(-0.006, 0.01)),
                                                    rot=(rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), rng.uniform(-1.5, 1.5)),
                                                    scale=(w - gap, size - gap, 0.1))))
                e += w
            n += size
            row += 1
    if not parts:
        return []
    return [m.kit.join(parts, name + "_Flags")]


def retaining_walls(isle):
    """Round each raised square: a wall of the hamlet's stone from the ground below up to a curb a hand over the
    paving, in short straight lengths round it (left open where the steps come up)."""
    out = []
    for f in isle.high:
        if f["type"] != "circle":
            continue
        r, top = f["r"] + 0.3, f["top"]
        count = int(2 * math.pi * r / 1.6)
        for k in range(count):
            a0, a1 = 2 * math.pi * k / count, 2 * math.pi * (k + 1) / count
            mid = (a0 + a1) / 2
            pe, pn = f["e"] + math.cos(mid) * r, f["n"] + math.sin(mid) * r
            if any(along(fl["points"], np.array(pe), np.array(pn))[0] < fl["width"] / 2 + 0.2 for fl in isle.flights):
                continue
            chord = 2 * r * math.sin((a1 - a0) / 2) + 0.06
            base = min(isle.height(f["e"] + math.cos(mid) * (r + 1.2), f["n"] + math.sin(mid) * (r + 1.2)), GROUND) - 0.4
            parts = []
            m.wall(parts, -chord / 2, chord / 2, -0.35, 0.35, base, top + 0.16, course=0.36)
            seg = m.kit.join(parts, f"SquareWall_{k}")
            # (laid out along e at the origin: turned to face out and moved onto the circle; Blender: -e, -n)
            seg.data.transform(m.kit.M((-pe, -pn, 0), rot=(0, 0, math.degrees(mid) + 90)))
            out.append(seg)
    return out


def flights(isle):
    """The steps up to each raised square: stone steps (masonry's) the stair's width, a cheek wall either side."""
    out = []
    for k, fl in enumerate(isle.flights):
        pts = fl["points"]
        a, b = pts[0], point_along(pts, fl["edge"])
        L = math.dist(a, b)
        rise = fl["top"] - GROUND
        count = max(2, int(round(rise / 0.19)))
        tread = L / count
        w = fl["width"] / 2
        parts = []
        for i in range(count):
            # (laid out along n from 0 to L, then turned to the stair's heading)
            n0, n1 = i * tread, L + 0.25
            m.step(parts, -w, w, n0, n1, GROUND - 0.3, GROUND + rise * (i + 1) / count, tone=i)
        for side in (-1, 1):
            e0, e1 = (side * w, side * (w + 0.4)) if side > 0 else (side * (w + 0.4), side * w)
            for i in range(count):
                m.wall(parts, e0, e1, i * tread, min((i + 1) * tread, L), GROUND - 0.3, GROUND + rise * (i + 1) / count + 0.3, course=0.3)
        ob = m.kit.join(parts, f"Steps_{k}")
        heading = math.degrees(math.atan2(b[0] - a[0], b[1] - a[1]))  # (from north, clockwise)
        ob.data.transform(m.kit.M((-a[0], -a[1], 0), rot=(0, 0, -heading)))
        out.append(ob)
    return out


def split_tiles(ob, size):
    """The ground in tiles `size` m square, each its own object (each lit by the lights near it)."""
    me = ob.data
    keys = [(math.floor(p.center.x / size), math.floor(p.center.y / size)) for p in me.polygons]
    out = []
    for key in sorted(set(keys)):
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[f for f, k in zip(bm.faces, keys) if k != key], context="FACES")
        part = bpy.data.meshes.new(f"{ob.name}_{key[0]}_{key[1]}")
        bm.to_mesh(part)
        bm.free()
        for mat in me.materials:
            part.materials.append(mat)
        tile = bpy.data.objects.new(part.name, part)
        bpy.context.scene.collection.objects.link(tile)
        out.append(tile)
    bpy.data.objects.remove(ob)
    return out


# ---------------------------------------------------------------- what grows

def growth(isle, lines, rng):
    """The growing things and the rocks: (model, e, n, u, yaw, scale)."""
    out = []
    e0, e1, n0, n1 = isle.box
    blocked = [(mk["e"], mk["n"], CLEAR[mk["code"]] + (3.0 if mk["code"] == "RU" and any(w in mk["label"].lower() for w in ("tower", "lighthouse")) else 0.0))
               for mk in isle.marks if mk["code"] in CLEAR]   # (a tower's walls stand 3.5 m out: a wider clearing, 2026-12-03)
    tall_free = [(mk["e"], mk["n"]) for mk in isle.marks if mk["code"] in PLACES or mk["code"] in ("DK", "LT")]
    for line in lines:
        tall_free += line[::4]

    def clear(e, n, extra=0.0):
        return all(math.hypot(e - be, n - bn) > r + extra for be, bn, r in blocked)

    def shades_a_way(e, n):
        # Something tall here hides whatever is just north of it from the camera.
        return any(0 < pn - n < 9.0 and abs(pe - e) < 4.0 for pe, pn in tall_free)

    def fields(e, n):
        d, u, sq, st = isle.fields(np.array([e]), np.array([n]))
        return float(d[0]), float(u[0]), float(sq[0]), bool(st[0])

    def way(e, n):
        return float(near_way(lines, np.array([e]), np.array([n]))[0]) if lines else 99.0

    meadow = lambda e, n: 0.5 + 0.5 * math.sin(e * 0.13 + 1.3) * math.sin(n * 0.11 + 0.4) + 0.25 * math.sin(e * 0.31 + n * 0.27)
    trees = []

    def far_from_trees(e, n, r):
        return all(math.hypot(e - te, n - tn) > r for te, tn in trees)

    # (the Ferryman's isle keeps about a third of its flowers: the user, 2026-11-25, "a bit much now"; thinned by where
    # each stands, not by rng, so nothing else anywhere moves)
    home = any(mk["code"] == "HUT" for mk in isle.marks)

    def flower_kept(e, n):
        return not home or (math.sin(e * 12.9898 + n * 78.233) * 43758.5453) % 1.0 < 0.35

    # A jittered grid over the island: each cell tries for one thing (the ground read for all of them at once).
    cells = [(ge + rng.uniform(-0.75, 0.75), gn + rng.uniform(-0.75, 0.75))
             for gn in np.arange(n0, n1, 1.6) for ge in np.arange(e0, e1, 1.6)]
    CE, CN = np.array([c[0] for c in cells]), np.array([c[1] for c in cells])
    CD, CU, CSQ, CST = isle.fields(CE, CN)
    CW = near_way(lines, CE, CN) if lines else np.full(CE.shape, 99.0)
    CR = rockness(CE, CN, CD, CU, zlib.crc32(isle.name.encode()) % 1000) if isle.rocky else np.zeros(CE.shape)
    for i, (e, n) in enumerate(cells):
            d, u, sq, st = float(CD[i]), float(CU[i]), float(CSQ[i]), bool(CST[i])
            if d > 7 or sq < 1.0 or st:
                continue
            yaw, k = rng.uniform(0, 360), rng.random()
            if d > 0.3:
                # In the water: reeds in the shallows, lilies further out, rocks at the shore.
                if not clear(e, n, 2.5):
                    continue
                marsh = isle.look == "marsh"
                if d < (3.2 if marsh else 1.6) and k < (0.05 if isle.rocky else 0.45 if marsh else 0.16):
                    out.append(("reeds", e, n, 0.0, yaw, rng.uniform(0.8, 1.2)))
                elif 1.8 < d < 6 and k < (0.0 if isle.rocky else 0.12 if marsh else 0.025):
                    out.append(("lilies", e, n, 0.0, yaw, rng.uniform(0.8, 1.3)))
                elif d < 2.5 and k < (0.09 if isle.rocky else 0.012):
                    # (a rocky island's: sea stacks, spires and boulders standing in its shallows)
                    out.append((rng.choice(["boulder", "boulder"] + [k for k in FORMATION_KINDS if k in ("stack", "spire")]) if isle.rocky else "rock_" + rng.choice("abc"), e, n,
                                -0.15 - (0.25 if isle.rocky else 0.0), yaw, rng.uniform(0.8, 1.2)))
                continue
            if not clear(e, n):
                continue
            w = float(CW[i])
            if w < 1.1:
                continue
            if d > -SHORE + 0.3:
                # The shingle: a rock now and then.
                if k < (0.1 if isle.rocky else 0.03):   # (a rocky island's: generated boulders, 2026-11-26)
                    out.append(("boulder" if isle.rocky else "rock_" + rng.choice("abc"), e, n, u - 0.12, yaw,
                                rng.uniform(0.6, 1.0) if isle.rocky else rng.uniform(0.5, 1.1)))
                continue
            if isle.rocky:
                # (2026-11-26, the user: "a real rock... some trellis-rocks that are bigger and look more distinct... various
                # types of rocks and formations": generated formations (hub_gen.py's stack, cluster, shelf, spire) round
                # its edge, boulders, a dead tree or two, grass only in its cracks now and then; its middle, where his
                # guards are fought, kept open)
                inner = d < -5.5
                if k < 0.07 and d > -2.6 and far_from_trees(e, n, 8):
                    # (dead trees only along its edge)
                    trees.append((e, n))
                    out.append(("dead", e, n, u, yaw, rng.uniform(0.8, 1.0)))
                elif k < 0.2 and not inner and far_from_trees(e, n, 3.2):
                    trees.append((e, n))
                    out.append((rng.choice(FORMATION_KINDS), e, n, u - 0.1, yaw, rng.uniform(0.75, 1.15)))
                elif k < 0.27:
                    out.append(("boulder", e, n, u - 0.12, yaw, rng.uniform(0.55, 0.9)))
                elif k < 0.38:
                    out.append(("grass", e, n, u, yaw, rng.uniform(0.5, 0.8)))
                continue
            if isle.look == "sand":
                # (a bar of shingle: a dead tree now and then, a tuft of grass)
                if k < 0.012 and far_from_trees(e, n, 10):
                    trees.append((e, n))
                    out.append(("dead", e, n, u, yaw, rng.uniform(0.7, 0.95)))
                elif k < 0.08:
                    out.append(("grass", e, n, u, yaw, rng.uniform(0.6, 0.9)))
                continue
            if isle.look == "marsh":
                # (low and wet: reeds up out of the water onto it, willows, a dead tree, ferns and long grass; no flowers)
                if k < 0.05 and not shades_a_way(e, n) and w > 3.0 and far_from_trees(e, n, 7):
                    trees.append((e, n))
                    out.append(("willow" if rng.random() < 0.7 else "dead", e, n, u, yaw, rng.uniform(0.85, 1.15)))
                elif d > -3.5 and k < 0.30:
                    out.append(("reeds", e, n, u - 0.05, yaw, rng.uniform(0.8, 1.2)))
                elif k < 0.40:
                    out.append(("fern", e, n, u, yaw, rng.uniform(0.8, 1.2)))
                elif k < 0.75:
                    out.append(("grass", e, n, u, yaw, rng.uniform(0.9, 1.4)))
                continue
            graves = isle.look == "graves"
            mead = meadow(e, n)
            # Trees: willows near the water, cypresses and dead trees inland; never just south of a way or a house.
            if k < 0.05 and not shades_a_way(e, n) and w > 3.0 and clear(e, n, 2.0):
                if d > -9 and far_from_trees(e, n, 7) and not graves:
                    trees.append((e, n))
                    out.append(("willow", e, n, u, yaw, rng.uniform(0.9, 1.15)))
                    continue
                if (d < -9 or graves) and far_from_trees(e, n, 6 if graves else 9):
                    trees.append((e, n))
                    out.append(("cypress" if rng.random() < 0.65 else "dead", e, n, u, yaw, rng.uniform(0.85, 1.1)))
                    continue
            if k < 0.06 and far_from_trees(e, n, 3):
                out.append(("bush", e, n, u, yaw, rng.uniform(0.8, 1.2)))
            elif k < 0.07:
                out.append(("stump", e, n, u, yaw, rng.uniform(0.8, 1.1)))
            elif k < 0.07 + 0.30 * mead:
                s = rng.uniform(0.85, 1.2)
                if flower_kept(e, n):
                    out.append(("asphodel", e, n, u, yaw, s))
            elif k < 0.40 + 0.05 * (1 - mead):
                s = rng.uniform(0.8, 1.1)
                if flower_kept(e, n):
                    # (the isle of graves: asphodel, the flower of the dead, not poppies)
                    out.append(("asphodel" if graves else "poppies", e, n, u, yaw, s))
            elif k < 0.70:
                out.append(("grass", e, n, u, yaw, rng.uniform(0.8, 1.3)))
            elif k < 0.76:
                out.append(("fern", e, n, u, yaw, rng.uniform(0.8, 1.2)))
    # Stones, as objects (never drawn on the ground: that read as tiles): strewn thick along every shore and into the
    # shallows, a few on the ways, scattered over a bare rock.
    for gn in np.arange(n0, n1, 0.9):
        for ge in np.arange(e0, e1, 0.9):
            e, n = ge + rng.uniform(-0.4, 0.4), gn + rng.uniform(-0.4, 0.4)
            d, u, sq, st = fields(e, n)
            if d > 0.8 or sq < 1.0 or st or not clear(e, n, -0.6):
                continue
            k, yaw = rng.random(), rng.uniform(0, 360)
            shore = -SHORE - 0.2 < d < -0.25  # (dry shingle: at the waterline the dark water swallowed them)
            if shore and k < (0.5 if not isle.rocky else 0.35):
                out.append(("pebbles", e, n, u, yaw, rng.uniform(0.8, 1.3)))
            elif (shore and k < 0.56) or (-0.25 <= d < 0.6 and k < 0.06):
                out.append(("stones", e, n, max(u, -0.1), yaw, rng.uniform(0.8, 1.2)))
            elif isle.rocky and k < 0.1:
                out.append(("pebbles" if k < 0.07 else "stones", e, n, u, yaw, rng.uniform(0.8, 1.2)))
            elif not isle.rocky and way(e, n) < 0.8 and k < 0.08:
                out.append(("pebbles", e, n, u, yaw, rng.uniform(0.6, 0.9)))
    # Ferns and grass hugging the ruins' feet.
    for mk in isle.marks:
        if mk["code"] != "RU":
            continue
        for _ in range(10):
            a = rng.uniform(0, 2 * math.pi)
            r = CLEAR["RU"] + rng.uniform(-2.0, 0.3)
            e, n = mk["e"] + math.cos(a) * r, mk["n"] + math.sin(a) * r
            d, u, sq, st = fields(e, n)
            if d < -SHORE and sq > 1.0 and not st and way(e, n) > 1.0:
                out.append((rng.choice(["fern", "grass", "grass", "asphodel"]), e, n, u, rng.uniform(0, 360), rng.uniform(0.8, 1.2)))
    return out


# ---------------------------------------------------------------- build

def build():
    floors, marks = level()
    stamps = terrain()   # (the map editor's terrain stamps, given to each island they touch)
    built = islands(floors, marks)
    objects = []
    spots = dict(islands=[], markers=[], jetties=[], docks=[], growth=[], ways=[])
    charted = dict(isles=[], places=[], marks=[], lines=[], runs=[], growth=[])
    satellites = []
    global HUT_AT
    HUT_AT = next(((mk["e"], mk["n"]) for mk in marks if mk["code"] == "HUT"), (0.0, 0.0))
    global RESPITE_AT
    RESPITE_AT = next(((mk["e"], mk["n"]) for mk in marks if mk["code"] == "MP"), (0.0, 0.0))
    for k, data in enumerate(built):
        isle = Island(data, 100 + k)
        b = isle.box
        isle.stamps = [s for s in stamps if b[0] - s["r"] <= s["e"] <= b[1] + s["r"] and b[2] - s["r"] <= s["n"] <= b[3] + s["r"]]
        name = ("Rock" if isle.rocky else "Isle") + str(k)
        isle.name = name   # (growth reads the ground's rock and turf by it: rockness)
        codes = {mk["code"] for mk in isle.marks}
        place = ("ferryman" if "HUT" in codes else "respite" if "MP" in codes else "rock" if "WRK" in codes
                 else slug(isle.title) or f"isle{k}")
        isle.place = place
        title = CHART_NAMES.get(place) or isle.title or "An island"
        # The jetties drawn, and a landing stage out to every other landing (its root levelled).
        runs = [(jetty_root(isle, f), f["width"]) for f in isle.jetties]
        for mk in [mk for mk in isle.marks if mk["code"] == "DK"]:
            if any(math.dist((mk["e"], mk["n"]), end) < 6 for (_, end), _ in runs):
                continue
            root = ashore(isle, mk["e"], mk["n"])
            isle.marks.append(dict(code="PIER", e=root[0], n=root[1], label="", note=""))
            runs.append(((root, (mk["e"], mk["n"])), 3.0))
        lines = ways(isle)
        objects += split_tiles(ground(isle, lines, name), TILE)
        objects += flagstones(isle, name)
        objects += retaining_walls(isle)
        objects += flights(isle)
        spots["islands"].append(dict(name=name, box=[round(x, 1) for x in isle.box], rocky=isle.rocky, title=title, place=place, look=isle.look))
        for mk in isle.marks:
            d, u, sq, st = isle.fields(np.array([mk["e"]]), np.array([mk["n"]]))
            spot = dict(code=mk["code"], label=mk["label"], e=mk["e"], n=mk["n"], u=round(float(max(u[0], 0.0)), 3), water=bool(d[0] > -0.2))
            # (the map editor's, 2026-11-30: the entry's id, and a yaw or scale of its own when the user gave one)
            spot["id"] = mk.get("id", "")
            if "yaw" in mk:
                spot["hasYaw"], spot["yaw"] = True, mk["yaw"]
            if "scale" in mk:
                spot["scale"] = mk["scale"]
            if mk["code"] == "DR" and d[0] > 0:
                # A Drowned waits in its stretch of water just off the shore (it feels you only within ~9 m): brought in
                # along its line to the island till it's this far off the shore as grown.
                ce = sum(m2["e"] for m2 in isle.marks if m2["code"] in PLACES) / max(1, sum(1 for m2 in isle.marks if m2["code"] in PLACES))
                cn = sum(m2["n"] for m2 in isle.marks if m2["code"] in PLACES) / max(1, sum(1 for m2 in isle.marks if m2["code"] in PLACES))
                for k in range(200):
                    t = k / 200
                    pe, pn = mk["e"] + (ce - mk["e"]) * t, mk["n"] + (cn - mk["n"]) * t
                    if float(isle.fields(np.array([pe]), np.array([pn]))[0][0]) < 3.5:
                        spot["e"], spot["n"] = round(pe, 2), round(pn, 2)
                        break
            spots["markers"].append(spot)
            if mk["code"] == "DK":
                a = ashore(isle, mk["e"], mk["n"])
                spots["docks"].append(dict(e=mk["e"], n=mk["n"], ashore=[round(a[0], 2), round(a[1], 2), round(isle.height(*a), 3)]))
        for (root, end), width in runs:
            L = math.dist(root, end)
            pieces = max(0, int((L - LANDING) / SEGMENT))
            de, dn = (end[0] - root[0]) / (L or 1), (end[1] - root[1]) / (L or 1)
            mid = (root[0] + de * (SEGMENT * pieces + 1.6), root[1] + dn * (SEGMENT * pieces + 1.6))
            left = (-dn, de)  # (+1: counter-clockwise of the way out; the builder's +x on the landing)
            deep = lambda sgn: float(isle.fields(np.array([mid[0] + sgn * left[0] * 2.55]), np.array([mid[1] + sgn * left[1] * 2.55]))[0][0])
            # The boat moors on the side you row in from (facing his hut, where every row starts), unless that side's
            # too shallow (the user: at his rock's landing "I need the boat to be a strange angle to dock").
            moor = lambda sgn: (mid[0] + sgn * left[0] * 2.55, mid[1] + sgn * left[1] * 2.55)
            facing_hut = min((1, -1), key=lambda sgn: math.dist(moor(sgn), HUT_AT))
            facing_respite = min((1, -1), key=lambda sgn: math.dist(moor(sgn), RESPITE_AT))
            # (his own: on the side towards the respite, where the first row goes)
            want = facing_respite if place == "ferryman" else facing_hut
            side = want if deep(want) > 1.0 else -want
            spots["jetties"].append(dict(start=[round(root[0], 2), round(root[1], 2)], end=[round(end[0], 2), round(end[1], 2)],
                                         width=width, pieces=pieces, side=side, place=place, title=title))
        rng = random.Random(500 + k)
        for (model, e, n, u, yaw, s) in growth(isle, lines, rng):
            spots["growth"].append(dict(m=model, e=round(e, 2), n=round(n, 2), u=round(u, 3), yaw=round(yaw, 1), s=round(s, 2)))
        spots["ways"] += [[[round(p[0], 2), round(p[1], 2)] for p in line] for line in lines]
        charted["runs"] += [(root, end, width) for (root, end), width in runs]
        if data.get("satellite"):
            satellites.append((isle, lines))   # (charted as part of the island it's off: below)
            continue
        charted["isles"].append(isle)
        charted["places"].append(place)
        charted.setdefault("titles", []).append(title)
        charted["marks"].append(isle.marks)
        charted["lines"].append(lines)
    # An islet off a built island is that island on the chart (the Hook's islet off Small Rock: no "?" of its own).
    for sat, sat_lines in satellites:
        mid = ((sat.box[0] + sat.box[1]) / 2, (sat.box[2] + sat.box[3]) / 2)
        k = min(range(len(charted["isles"])), key=lambda i: float(charted["isles"][i].fields(np.array([mid[0]]), np.array([mid[1]]))[0][0]))
        charted["isles"][k] = Together(charted["isles"][k], sat)
        charted["marks"][k] = charted["marks"][k] + sat.marks
        charted["lines"][k] = charted["lines"][k] + sat_lines
    # The chart you see while rowing (ChartMap): the islands as built, drawn in ink.
    spots["chart"] = chart.bake(charted["isles"], charted["titles"], charted["places"],
                                charted["marks"], charted["lines"], charted["runs"], [(g["m"], g["e"], g["n"], g["s"]) for g in spots["growth"]],
                                os.path.join(TEXTURES, "hub_chart.png"), os.path.join(TEXTURES, "hub_chart_ids.png"))
    with open(SPOTS, "w", encoding="utf-8", newline="\n") as f:
        json.dump(spots, f, indent=1)
    print(f"[hub_drawn] {len(built)} islands, {len(objects)} pieces, {len(spots['growth'])} growing things, "
          f"{len(spots['ways'])} ways, {len(spots['jetties'])} jetties, {len(spots['docks'])} landings")
    return objects
