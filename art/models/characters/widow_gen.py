"""The Widow Hale, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/widow: made her own, half-mourning, a gown shaped like a long-case clock, a stopped dial behind her head),
made 3D by TRELLIS.2 (tools/ai-model.sh mesh widow), game-ready by genmesh (Art/Textures/widow_gen.png), rigged by genrig
on the code-built Widow's skeleton and every clip (widow.py).

2.6 m to the top of her dial (her cap 2.4 m: a head and more over a Keener). Her train trails far behind her, so the
mesh is shifted back 0.56 m to stand her over her origin. Her joints (patched in widow.py before its clips are worked
out) are where the new body's are; the dial behind her head goes with her head. Her veil's bones (Veil .. VeilTip: she
takes its edge in her right hand and casts it low along the floor) run from her face round to the veil's right side, at her flank; its lace there is
tagged "WidowLace" (the cast's swipe: Swoosh on VeilTip). Her train is the Train bones' (towed along the floor), her
lantern takes the code-built one's glow."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "widow", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "widow_gen.png")


class Raw(str):
    """Source text written as it is (a constant that's an expression in the script)."""
    def __repr__(self):
        return str(self)


# Where her parts are (measured off the mesh at 2.6 m, shifted back 0.56: front x, depth y (-y her front), height z).
SHIFT = (0.0, 0.56, 0.0)
LANTERN = (0.22, -0.17, 1.3)
PATCHES = [
    ("HIP, WAIST, MID, NECK = 1.12, 1.3, 1.6, 1.9", "HIP, WAIST, MID, NECK = 1.3, 1.5, 1.72, 2.0"),
    ("SHOULDER_L, SHOULDER_R = (-0.19, 0.01, 1.84), (0.19, 0.01, 1.84)", "SHOULDER_L, SHOULDER_R = (-0.25, 0.02, 1.78), (0.25, 0.02, 1.78)"),
    ("ELBOW_L, ELBOW_R = (-0.22, 0.03, 1.46), (0.22, 0.03, 1.46)", "ELBOW_L, ELBOW_R = (-0.44, 0.03, 1.55), (0.44, 0.03, 1.55)"),
    ("WRIST_L, WRIST_R = (-0.235, 0.0, 1.11), (0.235, 0.0, 1.11)", "WRIST_L, WRIST_R = (-0.5, 0.0, 1.41), (0.5, 0.0, 1.41)"),
    ("PALM_L, PALM_R = (-0.235, 0.0, 1.03), (0.235, 0.0, 1.03)", "PALM_L, PALM_R = (-0.53, -0.01, 1.33), (0.53, -0.01, 1.33)"),
    ("FINGER_L, FINGER_R = (-0.235, 0.0, 0.92), (0.235, 0.0, 0.92)", "FINGER_L, FINGER_R = (-0.56, -0.02, 1.24), (0.56, -0.02, 1.24)"),
]
CONSTANTS = {
    "CLASP": (0.0, -0.16, 1.5),
    "JR": Raw("[V((0.1, -0.15, 2.25)), V((0.25, -0.1, 1.95)), V((0.33, 0.0, 1.65)), V((0.38, 0.08, 1.35)), "
              "V((0.42, 0.12, 1.05)), V((0.45, 0.15, 0.75))]"),
    "TRAIN_R": Raw("[V((0, 0.4, 0.02)), V((0, 0.9, 0.02)), V((0, 1.4, 0.02))]"),
}
BONES = {
    "Head": ((0, 0, 2.0), (0, -0.02, 2.4), "Chest"),
    "BackFall": ((0, 0.12, 2.15), (0, 0.22, 0.9), "Head"),
    "Lantern": ((0.22, -0.17, 1.42), (0.22, -0.17, 1.2), "Hips"),
}
VEIL = ["Veil", "Veil1", "Veil2", "Veil3", "VeilTip"]


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=18000, height=2.6, material="WidowGen", voxel=0.01, shift=SHIFT)
    body.name = "WidowGenBody"
    return genrig.build(
        "widow.py", body, bones=BONES, constants=CONSTANTS, patches=PATCHES,
        keep_materials=("SouredLantern_Glow",),
        moves={"SouredLantern_Glow": LANTERN},
        tags=[("WidowLace_Painted", (0.42, 0.15, 0.75), 0.15)],
        skin=["Hips", "Spine", "Chest", "Head", "Skirt", "Hem", "Train", "Train1", "BackFall",
              "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR"] + VEIL,
        pins={"Lantern": (LANTERN, 0.09),
              "Head": lambda co: (co[:, 1] > 0.1) & (co[:, 2] > 1.95)},      # (the dial behind her head)
        forbid={("Veil",): lambda co: (co[:, 0] < 0.2) | (co[:, 2] < 0.6),  # (the veil's right side: from her face round to her flank)
                # (her gown, and the veil hanging below her hands, kept off her arms)
                ("Arm", "Fore", "Hand"): lambda co: ((abs(co[:, 0]) < 0.36) & (co[:, 2] < 1.7)) | (co[:, 2] < 1.2)})
