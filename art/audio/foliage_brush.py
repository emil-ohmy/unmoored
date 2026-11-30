"""Pushing through low growth on the hub's islands (grass, ferns, bushes, asphodel, reeds), 0.4-0.6 s: a soft leafy
swish that swells as you go in and dies away, a few dry leaf ticks in it. Quiet: it's a detail under your steps.
Variants: 1 grass (light, airy), 2 a bush (fuller, lower), 3 ferns (soft, short), 4 reeds (dry, rattling).
`synth` and `np` are injected by tools/audio/build_sound.py."""
VARIANTS = 4
PEAK = 0.5

# (duration, swish Hz, q, swell at, ticks, tick Hz)
SHAPES = [(0.45, 4200, 0.9, 0.16, 4, 6000), (0.6, 2400, 0.8, 0.22, 7, 3800), (0.38, 3200, 1.0, 0.12, 2, 5000),
          (0.55, 3600, 1.4, 0.18, 12, 2600)]


def render(v, rng):
    d, hz, q, swell, ticks, tick_hz = SHAPES[v]
    out = np.zeros(int(d * synth.SR))
    # the swish: leaves dragging past, its colour wandering a little as you push through
    a = synth.bandpass(synth.white(d, rng), hz, q)
    b = synth.bandpass(synth.white(d, rng), hz * 0.6, q)
    t = synth.seconds(d)
    mix = 0.5 + 0.5 * np.sin(2 * np.pi * rng.uniform(2.5, 4.5) * t + rng.uniform(0, 6.28))
    swish = (a * mix + b * (1 - mix)) * synth.envelope(d, swell, 0, curve=2.2)
    synth.place(out, swish / (np.max(np.abs(swish)) + 1e-9) * 0.8, 0.0)
    # dry leaf ticks scattered through it
    for _ in range(ticks):
        td = 0.012
        tick = synth.bandpass(synth.white(td, rng), tick_hz * rng.uniform(0.8, 1.25), 2.5) * np.exp(-synth.seconds(td) / 0.003)
        synth.place(out, tick / (np.max(np.abs(tick)) + 1e-9) * rng.uniform(0.2, 0.45), rng.uniform(0.03, d * 0.8))
    return out
