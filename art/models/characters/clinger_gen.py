"""The Clinger, the generated one (branch feature/ai-models, 2026-11-20): the concept made in the Gemini app
(art/ai/clinger), made 3D by TRELLIS.2 (tools/ai-model.sh mesh clinger), game-ready by genmesh (~12,000 triangles,
Art/Textures/clinger_gen.png), rigged by genrig on the code-built Clinger's skeleton and every clip (clinger.py).

At the code-built one's size (1.05 m to the hood's crown: it clings to the Apprentice's back), not the concept's tall
figure. Kept from the code-built one: the belt lantern's glow (into the new lantern's glass); not its eyes' glow (the
concept's eyes are shut, listening). Rebuilt as one shell at 6 mm before reducing (its rags and long fingers tore).
Its long arms' bones lie along its arms as it stands; the clips bend them onto where each hand is keyed (planted, reaching, gripping your shoulders: kit.reach); its long fingers are the Hand bones (they dangle). Its
fingertips are tagged "Claw" and its palms "SouredGrey" (the names its swipe is found by: MainSceneBuilder's Swoosh);
the scene builder paints them with the body's texture, keeping the names. Its legs go with the robe's skirt (Hem)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "clinger", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "clinger_gen.png")

# Where its parts are (measured off the mesh at 1.05 m: front x, depth y (-y its front), height z).
LANTERN = (0.15, 0.04, 0.47)
BONES = {
    "Spine": ((0, 0, 0.3), (0, 0.0, 0.5), "Pivot"),
    "Chest": ((0, 0.0, 0.5), (0, -0.02, 0.74), "Spine"),
    "Head": ((0, -0.02, 0.74), (0, -0.2, 0.95), "Chest"),
    "Lantern": ((0.15, 0.04, 0.58), (0.15, 0.04, 0.36), "Spine"),
}
for s, side in ((-1, "L"), (1, "R")):
    shoulder, elbow, knuckle, tip = (s * 0.17, 0.04, 0.7), (s * 0.27, 0.03, 0.52), (s * 0.31, -0.08, 0.22), (s * 0.32, -0.1, 0.08)
    BONES["Arm" + side] = (shoulder, elbow, "Chest")
    BONES["Fore" + side] = (elbow, knuckle, "Arm" + side)
    BONES["Hand" + side] = (knuckle, tip, "Fore" + side)


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.05, material="ClingerGen", voxel=0.006)
    body.name = "ClingerGenBody"
    tags = []
    for s in (-1, 1):
        tags += [("Claw_Painted", (s * 0.32, -0.1, 0.1), 0.07), ("SouredGrey_Painted", (s * 0.31, -0.07, 0.24), 0.05)]
    return genrig.build(
        "clinger.py", body, bones=BONES,
        keep_materials=("SouredLantern_Glow",),
        moves={"SouredLantern_Glow": LANTERN},
        tags=tags,
        skin=["Pivot", "Spine", "Chest", "Head", "Hem", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR"],
        pins={"Lantern": (LANTERN, 0.08)})
