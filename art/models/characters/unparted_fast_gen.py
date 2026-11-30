"""The Unparted's wife (Fast, who rides on her husband's back), the generated one (branch feature/ai-models,
2026-11-21): the concept made in the Gemini app (art/ai/unparted_fast, made with the pair's image attached), made 3D by
TRELLIS.2 (tools/ai-model.sh mesh unparted_fast), game-ready by genmesh (Art/Textures/unparted_fast_gen.png), rigged by
genrig on the code-built Clinger's skeleton and every clip (clinger.py): in the game she is a Clinger (MainSceneBuilder's
TheUnparted makes her with Clinger(..., model: "unparted_fast")), at its size (1.05 m to her crown of flowers).

Her long arms' bones lie along her arms as she stands; the clips bend them onto where each hand is keyed (planted,
reaching, gripping: kit.reach). Her fingertips are tagged "Claw" and her palms "SouredGrey" (her swipe: Swoosh); her
lantern takes the code-built one's glow. The red ribbon on her left arm (the other half of the lover's knot on her
husband's wrist) goes with that arm."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "unparted_fast", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "unparted_fast_gen.png")

# Where her parts are (measured off the mesh at 1.05 m: front x, depth y (-y her front), height z; -x her left).
LANTERN = (0.14, -0.05, 0.46)
BONES = {
    "Spine": ((0, 0, 0.3), (0, 0.0, 0.5), "Pivot"),
    "Chest": ((0, 0.0, 0.5), (0, -0.02, 0.72), "Spine"),
    "Head": ((0, -0.02, 0.72), (0, -0.08, 0.98), "Chest"),
    "Lantern": ((0.14, -0.05, 0.57), (0.14, -0.05, 0.36), "Spine"),
}
for s, side in ((-1, "L"), (1, "R")):
    shoulder, elbow, knuckle, tip = (s * 0.17, 0.02, 0.68), (s * 0.23, 0.0, 0.48), (s * 0.33, -0.06, 0.22), (s * 0.34, -0.08, 0.08)
    BONES["Arm" + side] = (shoulder, elbow, "Chest")
    BONES["Fore" + side] = (elbow, knuckle, "Arm" + side)
    BONES["Hand" + side] = (knuckle, tip, "Fore" + side)


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=12000, height=1.05, material="UnpartedFastGen", voxel=0.006)
    body.name = "UnpartedFastGenBody"
    tags = []
    for s in (-1, 1):
        tags += [("Claw_Painted", (s * 0.34, -0.08, 0.1), 0.07), ("SouredGrey_Painted", (s * 0.32, -0.06, 0.25), 0.05)]
    return genrig.build(
        "clinger.py", body, bones=BONES,
        keep_materials=("SouredLantern_Glow",),
        moves={"SouredLantern_Glow": (LANTERN, 0.7)},
        tags=tags,
        skin=["Pivot", "Spine", "Chest", "Head", "Hem", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR"],
        pins={"Lantern": (LANTERN, 0.08)},
        # (her dress hangs beside her long arms: kept off them)
        forbid={("Arm", "Fore", "Hand"): lambda co: (abs(co[:, 0]) < 0.17) & (co[:, 2] < 0.62)})
