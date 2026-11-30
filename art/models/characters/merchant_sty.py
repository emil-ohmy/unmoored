"""Look development (2026-11-24): the Merchant (merchant_soul_gen.py's) stylised: genmesh.stylise pulls her into the
world's flat-toned, faceted style (a coarse flat-shaded body, her texture cut to a few flat tones, a little darker and
duller), on the same rig and clips. Painted with Art/Textures/merchant_sty.png (her material renamed so the builder
paints it with that one). For the user to compare (MainSceneBuilder.LookdevHutStylised)."""
import os

import bpy

import genmesh

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TEXTURES = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures")


# (G2: the toned texture only, on the painted model's own mesh, smooth: coarsened, the generated meshes crumpled)
TONES_ONLY = os.environ.get("STY_TONES_ONLY") == "1"


def build():
    here = os.path.dirname(os.path.abspath(__file__))
    with bpy.data.libraries.load(os.path.join(here, "merchant_soul_gen.blend")) as (src, dst):
        dst.objects = [n for n in src.objects]
        dst.actions = [n for n in src.actions]
    obs = [o for o in dst.objects if o is not None]
    for o in obs:
        bpy.context.scene.collection.objects.link(o)
    body = [o for o in obs if o.type == "MESH"]
    for o in body:
        for m in o.data.materials:
            if m is not None and m.name.startswith("MerchantSoulGen"):
                m.name = "MerchantStyGen"   # (painted with merchant_sty.png: no merchant_sty_gen.png of its own)
    genmesh.stylise(body, os.path.join(TEXTURES, "merchant_soul_gen.png"), os.path.join(TEXTURES, "merchant_sty.png"),
                    triangles=None if TONES_ONLY else 3500, colours=8, flat=not TONES_ONLY)
    return obs
