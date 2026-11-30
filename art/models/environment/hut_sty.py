"""Look development (2026-11-24): the Ferryman's things (hut_gen.py's) stylised: genmesh.stylise pulls each generated
model into the world's flat-toned, faceted style (a coarse flat-shaded mesh, its texture cut to a few flat tones,
a little darker and duller). Painted with Art/Textures/hut_sty_<name>.png. For the user to compare with the painted
ones (MainSceneBuilder.LookdevHutStylised)."""
import os

import bpy

import genmesh

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TEXTURES = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures")

# Each: its triangles, stylised (a coarse shape: about a tenth of the painted model's).
THINGS = {"door": 1200, "window": 1600, "hearth": 2000, "lantern": 1200, "rope_net": 2000, "obol_jar": 1000,
          "candles": 900, "table": 1200, "cot": 1800, "shelf": 2400, "chest": 1300}
VARIANTS = list(THINGS)


# (G2: the toned texture only, on the painted model's own mesh, smooth: coarsened, the generated meshes crumpled)
TONES_ONLY = os.environ.get("STY_TONES_ONLY") == "1"


def build(variant):
    with bpy.data.libraries.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), f"hut_gen_{variant}.blend")) as (src, dst):
        dst.objects = [n for n in src.objects]
    obs = [o for o in dst.objects if o is not None and o.type == "MESH"]
    for o in obs:
        bpy.context.scene.collection.objects.link(o)
    genmesh.stylise(obs, os.path.join(TEXTURES, f"hut_gen_{variant}.png"), os.path.join(TEXTURES, f"hut_sty_{variant}.png"),
                    triangles=None if TONES_ONLY else THINGS[variant], flat=not TONES_ONLY)
    return obs
