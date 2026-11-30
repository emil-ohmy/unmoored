"""The Gleaner, the generated one (branch feature/ai-models, 2026-11-20): the concept made in the Gemini app
(art/ai/gleaner), made 3D by TRELLIS.2 (tools/ai-model.sh mesh gleaner), game-ready by genmesh (~14,000 triangles,
Art/Textures/gleaner_gen.png), rigged by genrig on the code-built Gleaner's skeleton and every clip (gleaner.py).

Kept from the code-built one: the pole, its crook and its lantern (the game hangs the lantern's light on the "Pole" bone
and flings its fire from there), the eyes' glow (moved into the new face), the belt lantern's glow (into the new
lantern's glass). The new body has legs where the code-built one had a smock to the floor: they go with the skirt (Hem),
which swings after the body. Its sack hangs at its left hip (the Sack bone moved there). Its arm bones lie along its
arms as it stands; the clips bend them onto the pole every frame (kit.reach)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "gleaner", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "gleaner_gen.png")

# Where its parts are (measured off the mesh at 1.75 m: front x, depth y (-y its front), height z).
LANTERN = (0.27, -0.03, 0.83)
EYES = (0.0, -0.35, 1.57)
BONES = {
    "Spine": ((0, 0, 0.6), (0, 0.0, 1.1), "Hips"),
    "Chest": ((0, 0.0, 1.1), (0, -0.02, 1.4), "Spine"),
    "Head": ((0, -0.02, 1.4), (0, -0.28, 1.72), "Chest"),
    "ArmL": ((-0.18, 0.03, 1.36), (-0.43, 0.0, 1.06), "Chest"),
    "ForeL": ((-0.43, 0.0, 1.06), (-0.51, -0.12, 0.76), "ArmL"),
    "ArmR": ((0.18, 0.03, 1.36), (0.43, 0.0, 1.06), "Chest"),
    "ForeR": ((0.43, 0.0, 1.06), (0.51, -0.12, 0.76), "ArmR"),
    "Sack": ((-0.2, -0.1, 1.1), (-0.3, -0.15, 0.75), "Chest"),
    "BeltLantern": ((0.27, -0.03, 0.95), (0.27, -0.03, 0.72), "Spine"),
}


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.75, material="GleanerGen", voxel=0.008)
    body.name = "GleanerGenBody"
    return genrig.build(
        "gleaner.py", body, bones=BONES,
        keep_bones=("PoleShaft", "Pole"),
        keep_materials=("SouredEye_Glow", "SouredLantern_Glow"),
        moves={"SouredEye_Glow": (EYES, 0.7), "SouredLantern_Glow": LANTERN},
        skin=["Hips", "Hem", "Spine", "Chest", "Head", "ArmL", "ForeL", "ArmR", "ForeR", "Sack"],
        pins={"BeltLantern": (LANTERN, 0.09)})
