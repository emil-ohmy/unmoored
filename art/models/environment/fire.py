"""Fires (2026-11-26, the user: "a nicer looking fire inside the fireplace... a big bonfire a bit south of the house"):
layered low-poly flames as the torch's (materials Torch..._Glow: the game gives them the animated MyGame/Flame shader;
MainSceneBuilder.FireAt sets each fire's flame base and height, adds its flickering light, embers and crackle).
Origin at the fire's foot; the flames start at FLAME_BASE (metres up), as the builder's FireAt is told.

    hearth   a small fire of three logs on the hut's hearthstone (ferryman_hut.py's hearth, its embers now here)
    bonfire  a ring of stones, a tipi of logs, a big fire; two logs to sit on beside it
    candle   two candles in a clay dish (the Ferryman's desk)
    basket   flames alone, for the Mooring post's fire basket (hub_gen.py's mooring_piles: lit when you Rest)"""
import math
import random

import bpy

M, part = kit.M, kit.part  # `kit` is injected by build_model.py

VARIANTS = ["hearth", "bonfire", "candle", "bonfire_flames", "basket"]   # (bonfire_flames: the flames, embers and seats alone, for a generated pit: hub_gen.py)
FLAME_BASE = {"hearth": 0.06, "bonfire": 0.18, "candle": 0.13, "bonfire_flames": 0.18, "basket": 0.0}   # (the builder's FireAt: where the flames start...)
FLAME_HEIGHT = {"hearth": 0.5, "bonfire": 1.25, "candle": 0.06, "bonfire_flames": 1.25, "basket": 0.75}  # (...and how tall they stand)


def flames(base, height, width, count, rng, flame, core):
    """A crown of flame tongues round a hot core: each a cone leaning out a little, tallest in the middle."""
    parts = [part("FlameCore", kit.cone(6, width * 0.45, 0.0, height * 0.7), core, M((0, 0, base + height * 0.35)))]
    for k in range(count):
        a = 2 * math.pi * k / count + rng.uniform(-0.3, 0.3)
        r = width * rng.uniform(0.25, 0.55)
        h = height * rng.uniform(0.55, 1.0) * (1.0 - 0.35 * r / width)
        lean = math.degrees(math.atan2(r, h)) * 0.8
        parts.append(part("Flame", kit.cone(5, width * rng.uniform(0.28, 0.42), 0.0, h), flame,
                          M((r * math.cos(a), r * math.sin(a), base + h * 0.5),
                            rot=(-lean * math.sin(a), lean * math.cos(a), rng.uniform(0, 60))), jitter=width * 0.04))
    parts.append(part("Flame", kit.cone(6, width * 0.5, 0.0, height), flame, M((0, 0, base + height * 0.5), rot=(0, 0, 15)),
                      jitter=width * 0.05))
    return parts


def log(name, head, tail, r, wood, end):
    """A log: a rough six-sided round, its cut ends lighter."""
    parts = [part(name, kit.cylinder(6, r, (kit.Vector(tail) - kit.Vector(head)).length), wood, kit.along(head, tail), jitter=r * 0.12)]
    return parts


def build(variant):
    rng = random.Random({"hearth": 3, "bonfire": 5, "candle": 7, "bonfire_flames": 5, "basket": 11}[variant])
    flame, core = kit.mat("TorchFire_Glow", "#ff4a10"), kit.mat("TorchFireCore_Glow", "#ffa236")
    embers = kit.mat("FireEmbers_Glow", "#c2380f")
    wood, charred = kit.mat("FireLog", "#5a4232"), kit.mat("FireCharred", "#2a211c")
    parts = []
    if variant == "hearth":
        # Three logs laid across one another on a bed of embers.
        parts += [part("Embers", kit.cylinder(7, 0.2, 0.03), embers, M((0, 0, 0.015), scale=(1.0, 1.35, 1.0)), jitter=0.01)]
        for (x0, y0, x1, y1, z) in ((-0.05, -0.3, 0.06, 0.28, 0.05), (0.12, -0.22, -0.1, 0.2, 0.09), (-0.16, -0.05, 0.16, 0.1, 0.13)):
            parts += log("Log", (x0, y0, z), (x1, y1, z + 0.02), 0.05, charred if z > 0.1 else wood, wood)
        parts += flames(FLAME_BASE[variant], FLAME_HEIGHT[variant], 0.32, 5, rng, flame, core)
    elif variant in ("bonfire", "bonfire_flames"):
        bare = variant == "bonfire_flames"   # (no stones or logs: the generated pit has its own)
        pit = []   # (the stones and the logs: left out of bonfire_flames, drawn all the same so its flames are the same)
        stone = [kit.mat("WallStone1", "#6d6a66"), kit.mat("WallStone2", "#5e5b58"), kit.mat("WallStone3", "#7a7672")]
        for k in range(11):   # (a ring of stones)
            a = 2 * math.pi * k / 11 + rng.uniform(-0.1, 0.1)
            r = 0.72 + rng.uniform(-0.04, 0.04)
            s = rng.uniform(0.17, 0.24)
            pit.append(part("Stone", kit.ico(1, s), rng.choice(stone),
                              M((r * math.cos(a), r * math.sin(a), s * 0.35), rot=(0, 0, rng.uniform(0, 90)), scale=(1.15, 0.9, 0.62)),
                              jitter=s * 0.12))
        parts.append(part("Embers", kit.cylinder(9, 0.52, 0.04), embers, M((0, 0, 0.02)), jitter=0.02))
        for k in range(7):    # (a tipi of logs, leaning in to a point)
            a = 2 * math.pi * k / 7 + rng.uniform(-0.15, 0.15)
            r = rng.uniform(0.42, 0.5)
            foot = (r * math.cos(a), r * math.sin(a), 0.04)
            top = (0.06 * math.cos(a + 2), 0.06 * math.sin(a + 2), rng.uniform(0.85, 1.0))
            pit += log("Log", foot, top, rng.uniform(0.05, 0.065), charred if k % 2 else wood, wood)
        if bare:
            for ob in pit:
                bpy.data.objects.remove(ob)
        else:
            parts += pit
        parts += flames(FLAME_BASE[variant], FLAME_HEIGHT[variant], 0.62, 7, rng, flame, core)
        for a, yaw in ((200, 15), (305, -25)):   # (two logs to sit on: west and south-east of it)
            c = (1.75 * math.cos(math.radians(a)), 1.75 * math.sin(math.radians(a)))
            d = (0.55 * math.cos(math.radians(a + 90 + yaw)), 0.55 * math.sin(math.radians(a + 90 + yaw)))
            parts += log("Seat", (c[0] - d[0], c[1] - d[1], 0.17), (c[0] + d[0], c[1] + d[1], 0.17), 0.17, wood, wood)
    elif variant == "basket":
        parts += flames(FLAME_BASE[variant], FLAME_HEIGHT[variant], 0.42, 6, rng, flame, core)
    else:
        clay, wax = kit.mat("FireClay", "#7a4e36"), kit.mat("FireWax", "#d8cdb2")
        parts.append(part("Dish", kit.cone(8, 0.07, 0.085, 0.025), clay, M((0, 0, 0.0125))))
        for (x, y, h) in ((-0.02, 0.0, 0.1), (0.035, 0.02, 0.065)):
            parts.append(part("Candle", kit.cylinder(7, 0.018, h), wax, M((x, y, 0.025 + h / 2))))
            tip = 0.025 + h
            parts.append(part("Flame", kit.cone(5, 0.012, 0.0, 0.05), flame, M((x, y, tip + 0.03))))
            parts.append(part("FlameCore", kit.cone(5, 0.007, 0.0, 0.03), core, M((x, y, tip + 0.02))))
    return [kit.join(parts, "Fire" + variant.capitalize())]
