"""The Ferryman's things, generated (2026-11-23): the hut's door, windows, hearth and lantern, and what he
left in it (his bed, table, stool, shelf, chest, a jar of Obols, candles, rope and a net), each from its concept made in
the Gemini app (art/ai/hut_<name>), made 3D by TRELLIS.2 (tools/ai-model.sh mesh), game-ready by genmesh (painted:
Art/Textures/hut_gen_<name>.png), at its size in the hut. The hut itself is code (ferryman_hut.py); the scene builder
places these in it (MainSceneBuilder.HubHutWithin), with the light the game gives them (the windows' warmth, the
lantern's, the candles', the embers': none of it in the concepts). The trapdoor's lid, the stool, the boathook and the pole are code
(ferryman_hut.py: the lid came out a slab on a stand; the boathook's concept drew someone holding it)."""
import os

import genmesh

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TEXTURES = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures")

# Each: its size (metres: `height`, or `width` across), its triangles; `voxel` (metres) for one TRELLIS made in loose
# pieces (it reduced to torn shards, the texture ripped across them: rebuilt as one closed shell first).
THINGS = {
    "door": dict(height=2.02, triangles=8000),
    "window": dict(height=1.3, triangles=8000),
    "hearth": dict(height=1.7, triangles=12000),
    "lantern": dict(height=0.72, triangles=6000),
    "rope_net": dict(width=1.5, triangles=12000, voxel=0.008, sink=0.07,
                     # (the concept's floor stones under it, a slab 6 cm thick the net lies on: sunk below the floor and
                     # cut; and the crate behind the coil, to its right: not his)
                     cut=lambda c: c[2] < 0.005 or (c[1] > 0.33 and c[0] > 0.08) or c[1] > 0.48 or c[1] < -0.6),
    "obol_jar": dict(height=0.5, triangles=8000, voxel=0.005),
    "candles": dict(height=0.28, triangles=6000, voxel=0.003),
    "table": dict(height=0.8, triangles=8000),
    "cot": dict(height=0.95, triangles=10000, voxel=0.008),
    "shelf": dict(width=1.3, triangles=10000, voxel=0.005),
    "chest": dict(width=0.95, triangles=8000, voxel=0.006),   # (reduced as it was, a spike 10 m long came out of it)
    # (his journal, 2026-11-26, from the default FLUX prompt: on the desk, read as Journal; FLUX's concept is evenly lit)
    "journal": dict(width=0.44, triangles=5000, voxel=0.003, lift=(1.0, 1.0, 1.05)),   # (open since 2026-11-26, later: the spread 0.44 m across)
    # (2026-11-26, later, the user: "Lets make the carpet a trellis object with some sort of motif (An Oar perhaps)";
    # "make the bed more detailed in trellis": both from the default FLUX prompt, in place of the code-built rug and cot)
    "rug": dict(width=1.5, triangles=3000, voxel=0.006, lift=(1.0, 1.0, 1.05)),   # (flattened: FLAT)
    "bed": dict(height=1.15, triangles=10000, voxel=0.008, lift=(1.0, 1.0, 1.05)),   # (its headboard tall: 1.75 m long, 1.1 wide)
}
# Pressed flat to this thickness (metres) once game-ready: the rug's concept drew its oar raised, an oar lying on it;
# pressed into the weave, it reads as the rug's motif.
FLAT = {"rug": 0.018}
# (those made 3D so far)
VARIANTS = [v for v in THINGS if os.path.exists(os.path.join(REPO, "art", "ai", "hut_" + v, "trellis.glb"))]
if os.environ.get("HUT_ONLY"):   # (HUT_ONLY=shelf,chest tools/build-models.sh hut_gen: just those)
    VARIANTS = [v for v in VARIANTS if v in os.environ["HUT_ONLY"].split(",")]


def build(variant):
    spec = dict(THINGS[variant])
    source = os.path.join(REPO, "art", "ai", "hut_" + variant, "trellis.glb")
    ob = genmesh.game_ready(source, os.path.join(TEXTURES, f"hut_gen_{variant}.png"), material="HutPropGen", **spec)
    ob.name = "Hut" + "".join(w.capitalize() for w in variant.split("_"))
    if variant in FLAT:
        top = max(v.co.z for v in ob.data.vertices)
        for v in ob.data.vertices:
            v.co.z *= FLAT[variant] / top
    return [ob]
