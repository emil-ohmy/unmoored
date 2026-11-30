"""The oar landing on one of the Kept (or the Mourner, pitched down), 0.3 s, every blow: what it's made of, wet clay
and tar over a body. A hard knock of the oar's wood into it (the attack: short, bright, punchy), a wet splat as it
gives (a dull "thwup" bending down, a muddy burst, a spatter of tar after) and a low body thump under it. Played
over the oar's own hit, louder than it: this is the texture. Variants: 1 plain, 2 lighter and wetter, 3 heaviest,
4 a sharper knock with more spatter.
Uses kept_emerge's code. `synth` and `np` are injected by tools/audio/build_sound.py."""
VARIANTS = 4
PEAK = 0.9

SR = synth.SR
# (wet size: >1 lighter, thump Hz, knock Hz, spatter)
SHAPES = [(1.0, 90, 1300, 0.35), (1.25, 110, 1500, 0.5), (0.85, 74, 1100, 0.3), (1.05, 95, 1800, 0.65)]


def render(v, rng):
    import importlib.util, os
    spec = importlib.util.spec_from_file_location("kept", os.path.join(os.path.dirname(__file__), "kept_emerge.py"))
    kit = importlib.util.module_from_spec(spec)
    kit.synth, kit.np = synth, np
    spec.loader.exec_module(kit)

    size, low, knock_hz, spatter = SHAPES[v]
    d = 0.32
    t = synth.seconds(d)
    n = len(t)
    out = np.zeros(n)
    # the oar's wood into it: a short bright knock, a crunch on its edge
    kd = 0.05
    kt = synth.seconds(kd)
    knock = synth.bandpass(synth.white(kd, rng), knock_hz, 3.0) * np.exp(-kt / 0.008)
    knock += synth.highpass(synth.white(kd, rng), 2500) * np.exp(-kt / 0.0025) * 0.8
    synth.place(out, kit.norm(knock) * 0.75, 0.0)
    # it gives: the wet splat
    synth.place(out, kit.norm(kit.snap(rng, size)) * 1.0, 0.002)
    synth.place(out, kit.norm(kit.thump(rng, low, 0.22)) * 0.8, 0.0)
    synth.place(out, kit.norm(kit.pops(0.16, 12, rng, 800, 3200, density=lambda u: (1 - u) ** 1.5)) * spatter, 0.02)
    out = synth.highpass(out, 45)
    out = kit.room(out, rng, 0.08)
    return out * np.clip(t / 0.0005, 0, 1) * np.clip((d - t) / 0.06, 0, 1) ** 2
