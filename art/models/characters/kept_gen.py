"""The Kept, the generated one (branch feature/ai-models, 2026-11-20): the concept made in the Gemini app
(art/ai/kept), made 3D by TRELLIS.2 (tools/ai-model.sh mesh kept), game-ready by genmesh (~12,000 triangles,
Art/Textures/kept_gen.png), rigged by genrig on the code-built Kept's skeleton and every clip (kept.py).

Its skeleton is built from its joints' places (kept.py's SH, EL, WR, KN, HIP, KNEE, ANK, TOE, EYE, TAR): those are set
to where the new body has them before the clips are worked out, so its arms' and legs' lengths, the forearm's tar
stretch and the feet planted on the floor all follow the new body. Kept from the code-built one: the eyes' glow (set
into the new eyes: the clips shut them and open them) and the tar strands (hidden inside it but in Emerge, when they
stretch back to the wall). Its fingertips are tagged "KeptClaw" and its palms "KeptPalm" (its swipe is found by those
names); the scene builder paints them with the body's texture, keeping the names. The new body brings its own drips,
its smock, its red ribbon and its little lantern (on the hips: not lit)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "kept", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "kept_gen.png")


def sides(x, y, z):
    return {-1: (-x, y, z), 1: (x, y, z)}


# Where its joints are (measured off the mesh at 1.12 m: front x, depth y (-y its front), height z).
CONSTANTS = {
    "SH": sides(0.14, 0.0, 0.78),
    "EL": sides(0.24, 0.03, 0.56),
    "WR": sides(0.33, -0.01, 0.34),
    "KN": sides(0.35, -0.05, 0.16),
    "HIP": sides(0.08, 0.04, 0.42),
    "KNEE": sides(0.11, 0.0, 0.22),
    "ANK": sides(0.12, 0.08, 0.06),
    "TOE": sides(0.12, -0.03, 0.03),
    "EYE": sides(0.063, -0.165, 0.94),
    "TAR": {"TarHead": ((0, -0.04, 0.97), "Head"), "TarBack": ((0, 0.04, 0.72), "Chest"),
            "TarL": ((-0.34, -0.03, 0.2), "HandL"), "TarR": ((0.34, -0.03, 0.2), "HandR")},
}
BONES = {
    "Hips": ((0, 0.04, 0.36), (0, 0.03, 0.48), "Root"),
    "Spine": ((0, 0.04, 0.42), (0, 0.01, 0.62), "Hips"),
    "Chest": ((0, 0.01, 0.62), (0, -0.01, 0.8), "Spine"),
    "Head": ((0, -0.01, 0.8), (0, -0.08, 1.08), "Chest"),
    "Eyes": ((0, -0.15, 0.94), (0, -0.22, 0.94), "Head"),
}


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=12000, height=1.12, material="KeptGen", voxel=0.006)
    body.name = "KeptGenBody"
    tags = []
    for s in (-1, 1):
        tags += [("KeptClaw_Painted", (s * 0.36, -0.07, 0.1), 0.07), ("KeptPalm_Painted", (s * 0.34, -0.03, 0.26), 0.05)]
    skin = ["Hips", "Spine", "Chest", "Head"] + [b + s for s in "LR" for b in ("Arm", "Fore", "Hand", "Leg", "Shin", "Foot")]
    return genrig.build(
        "kept.py", body, bones=BONES, constants=CONSTANTS,
        keep_bones=("TarHead", "TarBack", "TarL", "TarR"),
        keep_materials=("KeptEye_Glow",),
        tags=tags, skin=skin, core=0.16,  # (its smock stays on its body when the arm swings)
        pins={"Hips": ((0.18, 0.05, 0.43), 0.085)})  # (its little lantern at its right hip, beside the forearm)
