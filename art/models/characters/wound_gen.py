"""The Wound, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/wound), made 3D by TRELLIS.2 (tools/ai-model.sh mesh wound), game-ready by genmesh (Art/Textures/wound_gen.png),
rigged by genrig on the code-built Wound's skeleton and every clip (wound.py).

Sized so its back is where the code-built one's is (0.6 m up: 0.85 m to the top of its key). It's built otherwise than
the code-built hound: taller for its length, its legs nearer together (0.36 m between fore and hind, not 0.6): its legs
(made in a loop in wound.py, not constants) are patched to where the new body's are, and every bone moved, before its
clips are worked out. Kept from the code-built one: the wind-up key (the Key bone: the game turns it as it runs; the
concept's own is cut away and the code-built one moved onto the new back), its eyes' glow, and its collar lantern's
glow (into the new lantern). Its nose is tagged "WoundNose" (its bite's snap: Swoosh on Head)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "wound", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "wound_gen.png")

# Where its parts are (measured off the mesh at 0.85 m: x across, y its length (-y its head), z up).
LANTERN = (0.0, -0.25, 0.52)
EYES = (0.0, -0.34, 0.8)
NOSE = (0.0, -0.42, 0.71)
KEY = (0.0, -0.03, 0.7)    # (the code-built key, made for a longer hound: at 0.6 of its size)
LEG_LOOP = '''LEG = {}
for _leg, _x, _y0, _y1 in (("FL", -0.09, -0.27, -0.3), ("FR", 0.09, -0.27, -0.3), ("BL", -0.09, 0.33, 0.38), ("BR", 0.09, 0.33, 0.38)):
    _top, _foot = (_x, _y0, BACK - 0.09), (_x, _y1, 0.04)
    _knee = (_x, (_y0 + _y1) / 2 + (0.03 if _y0 > 0 else -0.02), 0.3)
    LEG[_leg] = (_top, _knee, _foot, (_x, _y1 - 0.08, 0.03))
'''
NEW_LEGS = '''LEG = {}
for _leg, _x in (("FL", -0.06), ("FR", 0.06), ("BL", -0.06), ("BR", 0.06)):
    if _leg[0] == "F":
        LEG[_leg] = ((_x, -0.16, 0.49), (_x, -0.13, 0.35), (_x, -0.19, 0.035), (_x, -0.23, 0.02))
    else:
        LEG[_leg] = ((_x, 0.19, 0.49), (_x, 0.25, 0.27), (_x, 0.24, 0.035), (_x, 0.18, 0.02))
'''
CONSTANTS = {"WAIST": (0, 0.02, 0.57)}
BONES = {
    "Body": ((0, 0.02, 0.57), (0, -0.17, 0.6), "Root"),
    "Hips": ((0, 0.02, 0.57), (0, 0.27, 0.57), "Body"),
    "Neck": ((0, -0.21, 0.6), (0, -0.25, 0.76), "Body"),
    "Head": ((0, -0.25, 0.76), (0, -0.42, 0.71), "Neck"),
    "Jaw": ((0, -0.32, 0.69), (0, -0.41, 0.66), "Head"),
    "EarL": ((-0.03, -0.25, 0.82), (-0.05, -0.2, 0.84), "Head"),
    "EarR": ((0.03, -0.25, 0.82), (0.05, -0.2, 0.84), "Head"),
    "Lantern": ((0, -0.25, 0.58), (0, -0.25, 0.47), "Neck"),
    "Tail": ((0, 0.27, 0.52), (0, 0.35, 0.41), "Hips"),
    "Tail2": ((0, 0.35, 0.41), (0, 0.42, 0.27), "Tail"),
    "Key": ((0, -0.03, 0.62), (0, -0.03, 0.82), "Body"),
}
LEGS = [p + leg for leg in ("FL", "FR", "BL", "BR") for p in ("Leg", "Shin", "Paw")]


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=12000, height=0.85, material="WoundGen", voxel=0.005,
                              cut=lambda c: c[2] > 0.63 and abs(c[1] - KEY[1]) < 0.11 and abs(c[0]) < 0.12)
    body.name = "WoundGenBody"
    return genrig.build(
        "wound.py", body, bones=BONES, constants=CONSTANTS, patches=[(LEG_LOOP, NEW_LEGS)],
        keep_bones=("Key",),
        keep_materials=("SouredEye_Glow@Head", "SouredLantern_Glow"),
        moves={"@Key": (KEY, 0.6), "SouredEye_Glow": (EYES, 0.5), "SouredLantern_Glow": LANTERN},
        tags=[("WoundNose_Painted", NOSE, 0.04)],
        skin=["Root", "Body", "Hips", "Neck", "Head", "Jaw", "EarL", "EarR", "Tail", "Tail2"] + LEGS,
        pins={"Lantern": (LANTERN, 0.07)})
