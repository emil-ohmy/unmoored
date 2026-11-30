"""The Laden archer, the generated one (branch feature/ai-models, 2026-11-20): the concept made in the Gemini app
(art/ai/laden_archer), made 3D by TRELLIS.2 (tools/ai-model.sh mesh laden_archer), game-ready by genmesh (~14,000
triangles, Art/Textures/laden_archer_gen.png), rigged by genrig on the code-built archer's skeleton and every clip
(laden_archer.py).

Kept from the code-built one: the bow (its limbs and string: the game draws and looses it, and its swipe follows the
wood), the eyes' glow (moved into the new face), the belt lantern's glow (into the new lantern's glass). The new body
brings its own bundle and quiver (on the Pack bone, which swings) and its own lantern (on the Lantern bone). Its arm
bones lie along its arms as it stands (an A-pose); the clips bend them onto the bow every frame (kit.reach)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "laden_archer", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "laden_archer_gen.png")

# Where its parts are (measured off the mesh at 1.7 m: front x, depth y (-y its front), height z). Remeasured 2026-11-26
# for the new body (the user: "update the laden archers with the new artstyle as well. More basic, round etc.": a FLUX
# concept with the default prompt, concept 2: round, an ochre robe, a pale beaked face, its pack and quiver high on its
# back, its lantern at its right hip). Before: the concept made in the Gemini app (art/ai/laden_archer/concept.jpg).
LANTERN = (0.35, -0.11, 0.62)
EYES = (0.0, -0.45, 1.32)
BONES = {
    "Head": ((0, -0.1, 1.15), (0, -0.3, 1.52), "Chest"),
    "ArmL": ((-0.25, -0.1, 1.2), (-0.45, -0.14, 1.02), "Chest"),
    "ForeL": ((-0.45, -0.14, 1.02), (-0.62, -0.18, 0.86), "ArmL"),
    "ArmR": ((0.25, -0.1, 1.2), (0.45, -0.14, 1.02), "Chest"),
    "ForeR": ((0.45, -0.14, 1.02), (0.62, -0.18, 0.86), "ArmR"),
    "Pack": ((0.0, 0.25, 1.55), (0.0, 0.3, 1.0), "Chest"),
    "Lantern": ((0.35, -0.11, 0.8), (0.35, -0.11, 0.48), "Spine"),
}


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.7, material="LadenArcherGen", voxel=0.01,
                              lift=(1.0, 1.0, 1.05))   # (a FLUX concept: evenly lit, hardly lifted)
    body.name = "LadenArcherGenBody"
    return genrig.build(
        "laden_archer.py", body, bones=BONES,
        keep_bones=("Bow", "LimbL", "LimbR", "StringL", "StringR"),
        keep_materials=("SouredEye_Glow@Head", "SouredLantern_Glow"),
        moves={"SouredEye_Glow": (EYES, 0.6), "SouredLantern_Glow": LANTERN},
        skin=["Hips", "Hem", "Spine", "Chest", "Head", "ArmL", "ForeL", "ArmR", "ForeR", "Pack"],
        pins={"Lantern": (LANTERN, 0.1)})
