"""The Drowned, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/drowned), made 3D by TRELLIS.2 (tools/ai-model.sh mesh drowned), game-ready by genmesh (Art/Textures/
drowned_gen.png), rigged by genrig on the code-built Drowned's skeleton and every clip (drowned.py).

As the code-built one, its origin is the waterline: the mesh (1.9 m from its rags' hem to its crown) is sunk 0.85 m, so
its hips are at the water, its rags hang below (the Rags bones) and its shoulders stand 0.6 m above. Its arms are
spread forward in the concept: their bones lie along them as it stands; the clips bend them where they're keyed
(the edge it clutches, the ground it crawls on: kit.reach). Kept from the code-built one: its eyes' glow (moved into
the new face) and its belt lantern's glow (into the new lantern's cage, which hangs on the Lantern bone)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "drowned", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "drowned_gen.png")

# Where its parts are (measured off the mesh at 1.9 m, sunk 0.85: front x, depth y (-y its front), height z).
SINK = 0.85
LANTERN = (0.32, -0.14, 0.0)
EYES = (0.0, -0.13, 0.87)
BONES = {
    "Spine": ((0, 0, 0.05), (0, -0.03, 0.6), "Pivot"),
    "Chest": ((0, -0.02, 0.32), (0, -0.03, 0.6), "Spine"),
    "Head": ((0, -0.03, 0.6), (0, -0.07, 1.05), "Chest"),
    "HairL": ((-0.08, -0.05, 0.95), (-0.15, -0.03, 0.45), "Head"),
    "HairR": ((0.08, -0.05, 0.95), (0.15, -0.03, 0.45), "Head"),
    "Fringe": ((0, -0.14, 0.94), (0, -0.19, 0.6), "Head"),
    "Lantern": ((0.32, -0.14, 0.12), (0.32, -0.14, -0.1), "Spine"),
}
for s, side in ((-1, "L"), (1, "R")):
    shoulder, elbow, wrist, tip = (s * 0.22, -0.01, 0.6), (s * 0.51, -0.18, 0.34), (s * 0.6, -0.28, 0.15), (s * 0.66, -0.32, -0.1)
    BONES["Arm" + side] = (shoulder, elbow, "Chest")
    BONES["Fore" + side] = (elbow, wrist, "Arm" + side)
    BONES["Hand" + side] = (wrist, tip, "Fore" + side)


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.9, material="DrownedGen", voxel=0.008, sink=SINK)
    body.name = "DrownedGenBody"
    return genrig.build(
        "drowned.py", body, bones=BONES,
        keep_materials=("SouredEye_Glow@Head", "SouredLantern_Glow"),
        moves={"SouredEye_Glow": (EYES, 0.7), "SouredLantern_Glow": LANTERN},
        skin=["Root", "Pivot", "Rags", "RagsTip", "Spine", "Chest", "Head", "HairL", "HairR", "Fringe",
              "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR"],
        pins={"Lantern": (LANTERN, 0.1)},
        # (its coat hangs beside its hands: kept off the arms, or it stretches up with them as it rises)
        forbid={("Arm", "Fore", "Hand"): lambda co: (abs(co[:, 0]) < 0.48) & (co[:, 2] < 0.3)})
