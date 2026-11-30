"""A Thresher, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/thresher), made 3D by TRELLIS.2 (tools/ai-model.sh mesh thresher), game-ready by genmesh (Art/Textures/
thresher_gen.png), rigged by genrig on the code-built Thresher's skeleton and every clip (thresher.py).

The concept was drawn side-on: the mesh is turned a quarter (its reel forward, -Y) and sized 2 m to its stack's top.
What turns is its own, bound to the bones the game turns: its four spoked wheels (each on its Wheel bone: they roll as
it moves) and its flails (on the Reel bone: spun by the game; tagged "ThresherFlail_Metal", what its sweep is found by),
the bones set at the new hubs and the reel's axle (patched in thresher.py before its clips are worked out). The levers
are the code-built ones (the driver's hands keep to them as they move). The machine is one rigid frame (Body); the
driver grown into the seat bends from there (Driver, Head, Hood, the arms). Its right lantern takes the code-built
lantern's glow (on its post: the Lantern bone)."""
import os

import genmesh
import numpy as np
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "thresher", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "thresher_gen.png")

# Where its parts are (measured off the turned mesh at 2 m: x across, y its length (-y its front), z up).
LANTERN = (0.28, 1.34, 1.57)
EYES = (0.0, 0.68, 1.6)
PATCHES = [
    ("REEL_Y, REEL_Z = -1.42, 0.72", "REEL_Y, REEL_Z = -1.2, 0.74"),
    ("SHOULDER, ELBOW, HAND = (0.2, 0.85, 1.52), (0.3, 0.72, 1.34), (0.22, 0.53, 1.43)",
     "SHOULDER, ELBOW, HAND = (0.18, 0.82, 1.47), (0.26, 0.68, 1.3), (0.2, 0.56, 1.36)"),
    ("LEVER_FOOT, LEVER_TOP = (0.22, 0.55, 0.78), (0.22, 0.5, 1.45)",
     "LEVER_FOOT, LEVER_TOP = (0.2, 0.58, 0.82), (0.2, 0.55, 1.38)"),
    ("REAR_HUB, FRONT_HUB = (0.78, 0.72, 0.62), (0.68, -0.68, 0.38)",
     "REAR_HUB, FRONT_HUB = (0.62, 0.74, 0.48), (0.62, -0.91, 0.35)"),
    ("REAR, FRONT = (0, 0.72, 0), (0, -0.68, 0)", "REAR, FRONT = (0, 0.74, 0), (0, -0.91, 0)"),
]
BONES = {
    "WheelBL": ((-0.62, 0.74, 0.48), (-0.8, 0.74, 0.48), "Root"),
    "WheelBR": ((0.62, 0.74, 0.48), (0.8, 0.74, 0.48), "Root"),
    "WheelFL": ((-0.62, -0.91, 0.35), (-0.8, -0.91, 0.35), "Root"),
    "WheelFR": ((0.62, -0.91, 0.35), (0.8, -0.91, 0.35), "Root"),
    "Lantern": ((0.28, 1.34, 1.7), (0.28, 1.34, 1.45), "Body"),
    "Driver": ((0, 0.9, 1.0), (0, 0.82, 1.45), "Body"),
    "Head": ((0, 0.82, 1.45), (0, 0.72, 1.62), "Driver"),
    "Hood": ((0, 0.78, 1.55), (0, 0.86, 1.72), "Head"),
}


REAR_HUB, FRONT_HUB, REEL = (0.74, 0.48, 0.47), (-0.91, 0.35, 0.36), (-1.2, 0.74)  # (y, z, radius) / (y, z)


def wheel(side, hub):
    """The wheel at (y, z, radius), on side -1 or 1: everything of it outside the frame's sides."""
    y, z, r = hub
    return lambda co: (co[:, 0] * side > 0.53) & (np.hypot(co[:, 1] - y, co[:, 2] - z) < r + 0.02)


def flails(co):
    return (co[:, 1] < -1.08) & (co[:, 2] < 0.95) & (np.abs(co[:, 0]) < 0.53)


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=16000, height=2.0, material="ThresherGen", voxel=0.01,
                              rotate=(0, 0, -90))
    body.name = "ThresherGenBody"
    return genrig.build(
        "thresher.py", body, bones=BONES, patches=PATCHES,
        keep_bones=("LeverL", "LeverR"),
        keep_materials=("SouredEye_Glow@Head", "SouredLantern_Glow"),
        moves={"SouredEye_Glow": (EYES, 0.6), "SouredLantern_Glow": LANTERN},
        skin=["Body", "Driver", "Head", "Hood", "ArmL", "ForeL", "ArmR", "ForeR"],
        tags=[("ThresherFlail_Metal_Painted", (0.0, -1.25, 0.74), 0.3)],
        pins={"Lantern": (LANTERN, 0.12), "Reel": flails,
              "WheelBL": wheel(-1, REAR_HUB), "WheelBR": wheel(1, REAR_HUB),
              "WheelFL": wheel(-1, FRONT_HUB), "WheelFR": wheel(1, FRONT_HUB)},
        # (the machine is rigid: only the driver, on his seat at the back, bends)
        forbid={("Driver", "Head", "Hood", "Arm", "Fore"): lambda co: (co[:, 1] < 0.45) | (co[:, 2] < 0.95)})
