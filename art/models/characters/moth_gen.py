"""A Moth, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app (art/ai/moth),
made 3D by TRELLIS.2 (tools/ai-model.sh mesh moth), game-ready by genmesh (Art/Textures/moth_gen.png), rigged by
genrig on the code-built Moth's skeleton and every clip (moth.py).

The concept was drawn from above, its wings in the picture's plane: the mesh is turned (rotate) so they lie level, its
head forward, then sized to the code-built one's span (0.66 m) and sunk so its body's centre is the origin. The ragged
cloth the concept hung under it is cut away (it would hang in the way of its dive). Its wing tips are tagged
"MothEdge_Glow" (the name its dive's contrail is found by: Swoosh on WingTipL/R); its eyes' glow is the code-built one's,
moved into the new head."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "moth", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "moth_gen.png")

# Where its parts are (measured off the turned mesh at 0.66 m across, sunk 0.21 m: x across, y its length (-y its
# head), z up). Its forewings sweep forward: their tips are 0.26 m ahead of its middle.
SINK = 0.21
EYES = (0.0, -0.11, 0.02)
BONES = {
    "Body": ((0, 0.03, 0), (0, -0.12, 0), "Root"),
    "WingL": ((-0.03, -0.07, 0.0), (-0.28, -0.22, 0.0), "Body"),
    "WingR": ((0.03, -0.07, 0.0), (0.28, -0.22, 0.0), "Body"),
    "WingTipL": ((-0.16, -0.15, 0.0), (-0.33, -0.26, 0.0), "WingL"),
    "WingTipR": ((0.16, -0.15, 0.0), (0.33, -0.26, 0.0), "WingR"),
    "HindL": ((-0.035, -0.03, -0.01), (-0.24, 0.0, -0.01), "WingL"),
    "HindR": ((0.035, -0.03, -0.01), (0.24, 0.0, -0.01), "WingR"),
    "Abdomen": ((0, 0.0, -0.01), (0, 0.09, -0.03), "Body"),
    "AntennaL": ((-0.01, -0.11, 0.03), (-0.08, -0.21, 0.06), "Body"),
    "AntennaR": ((0.01, -0.11, 0.03), (0.08, -0.21, 0.06), "Body"),
}


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=9000, width=0.66, material="MothGen", voxel=0.004,
                              rotate=(-90, 0, 180), sink=SINK, cut=lambda c: c[2] < 0.11 - SINK)
    body.name = "MothGenBody"
    tags = [("MothEdge_Glow_Painted", (s * 0.31, -0.25, 0.0), 0.05) for s in (-1, 1)]
    return genrig.build(
        "moth.py", body, bones=BONES,
        keep_materials=("SouredEye_Glow",),
        moves={"SouredEye_Glow": (EYES, 0.5)},
        tags=tags,
        skin=["Root", "Body", "WingL", "WingR", "WingTipL", "WingTipR", "HindL", "HindR", "Abdomen", "AntennaL", "AntennaR"])
