"""The Ferryman's boat, generated (2026-11-26, the user: "Can we also make the boat in trellis? I want it to look a bit more
epic, almost like a miniature version of a galleon? But remember, not too detailed in art style"): art/ai/ferry_boat
(a FLUX concept with the default prompt: a raised stern deck with a carved rail, a bow curling up, a teal band; TRELLIS.2),
game-ready by genmesh. As boat.py: its bow along +Y, its rim where boat.py's is (its deeper keel sunk below), its open
middle where boat.py's seats are (the builder's Seat and Passenger Seat, the water's lid: MainSceneBuilder.BoatAt,
HullT...). The bow lantern's hook is code (BowHook), on an iron arm out of the bow's curl. Used in the Hub (MainSceneBuilder.HubLayout's BoatModel); the other
scenes keep boat.py's."""
import os

import genmesh

M, part = kit.M, kit.part  # `kit` is injected by build_model.py

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TEXTURES = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures")

LENGTH = 3.1         # stern to bow (boat.py's is 2.7: the raised stern deck takes the extra, behind the Apprentice's seat)
TURN = 90.0          # (degrees about z: TRELLIS's mesh lies with its bow along +X; sized along X, then turned to +Y)
SINK = 0.42          # (its hull is twice boat.py's depth, its rim 0.85 m up: sunk so it rides as boat.py's, the rim ~0.43)
# The bow lantern hangs from a short iron arm out of the bow's curl (boat.py's pole: the curl stands where it stood).
ARM = [(0.0, 1.42, 1.16), (0.0, 1.56, 1.2), (0.0, 1.66, 1.16)]
BOW_HOOK = (0.0, 1.67, 1.13)


def build():
    import math
    source = os.path.join(REPO, "art", "ai", "ferry_boat", "trellis.glb")
    hull = genmesh.game_ready(source, os.path.join(TEXTURES, "boat_gen.png"), width=LENGTH, material="BoatGen",
                              triangles=12000, voxel=0.01, lift=(1.0, 1.0, 1.05), sink=SINK)
    c, s = math.cos(math.radians(TURN)), math.sin(math.radians(TURN))
    for v in hull.data.vertices:
        x, y = v.co.x, v.co.y
        v.co.x, v.co.y = x * c - y * s, x * s + y * c
    hull.data.update()
    hull.name = "BoatGen"
    arm, tip = kit.mat("BowArm", "#2b2a29"), kit.mat("BowHook", "#2c2b31")
    parts = [part("BowArm", kit.tube(ARM, [0.02, 0.018, 0.015], seg=6), arm),
             part("BowHook", kit.ico(1, 0.025), tip, M(BOW_HOOK))]
    return [kit.join([hull] + parts, "Boat")]
