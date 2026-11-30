"""The oar landing on the Hold, 0.55 s with its tail, every blow: what it's made of, the kept pressed into living
stone. A hard crunch of stone chipping (a sharp dry split, a heavy low knock), a deep thud of the great mass taking
it, grit and chips falling off it; under the stone, a dull wet slap of the bodies in it. Played over the oar's own
hit and with its groan (the_hold_hurt): this is the texture, heavier and drier than the Kept's.
Variants: 1 plain, 2 a smaller chip, brighter, 3 the heaviest, more falling off, 4 wetter.
Uses the_hold_wake's kit. `synth` and `np` are injected by tools/audio/build_sound.py."""
VARIANTS = 4
PEAK = 0.9

SR = synth.SR
# (crack size, thud Hz, grit count, wet)
SHAPES = [(0.45, 58, 14, 0.35), (0.3, 72, 9, 0.25), (0.65, 46, 22, 0.3), (0.45, 60, 12, 0.6)]


def kit():
    import importlib.util, os
    spec = importlib.util.spec_from_file_location("the_hold_wake", os.path.join(os.path.dirname(__file__), "the_hold_wake.py"))
    k = importlib.util.module_from_spec(spec)
    k.synth, k.np = synth, np
    spec.loader.exec_module(k)
    return k


def render(v, rng):
    k = kit()
    size, low, grit, wet = SHAPES[v]
    d = 0.45
    t = synth.seconds(d)
    n = len(t)
    out = np.zeros(n)
    synth.place(out, k.norm(k.crack(rng, size, d)) * 1.0, 0.0)
    synth.place(out, k.norm(k.impact(rng, low, d, 0.35, 0.3)) * 0.8, 0.0)
    synth.place(out, k.norm(k.rubble(0.4, rng, grit, 0.03, 0.3, 0.6)) * 0.35, 0.0)
    # the bodies in it: a dull wet slap
    sd = 0.12
    st = synth.seconds(sd)
    slap = synth.lowpass(synth.white(sd, rng), 700) * np.exp(-st / 0.02)
    slap += synth.sine(synth.glide(180, 90, sd, 0.3), sd) * np.exp(-st / 0.03)
    synth.place(out, k.norm(slap) * wet, 0.004)
    out = k.saturate(synth.highpass(out, 30), 1.3)
    out = k.chamber(out, rng, 0.6, 0.18)
    return k.trim(out, -50, 0.08)
