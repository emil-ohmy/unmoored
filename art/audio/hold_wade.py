"""Wading through a pool of the Hold's black water (the user, 2026-12-04: "pools of water on the ground that we walk
through"): a step in shallow water, small and close: the foot's slosh (a short soft rush of water, low and dull, not a
splash), the water slapping back round the ankle, a couple of drops. HoldPools plays one each stride in a pool."""
VARIANTS = 5


def render(v, rng):
    duration = 0.55
    out = np.zeros(int(duration * synth.SR))
    # the slosh: water pushed aside, a dull rush that rises then falls
    slosh = synth.bandpass(synth.white(0.32, rng), synth.glide(rng.uniform(900, 1200), rng.uniform(380, 520), 0.32), 1.4)
    slosh *= synth.envelope(0.32, rng.uniform(0.03, 0.05), 0, curve=2.2)
    # the water slapping back: a soft low thud
    slap = synth.lowpass(synth.white(0.08, rng), 900) * synth.decay(0.08, 0.02) * synth.envelope(0.08, 0.006, 0, curve=1.0)  # (eased in: no click)
    for part, gain, at in ((slosh, 0.75, 0.0), (slap, 0.5, rng.uniform(0.09, 0.14))):
        synth.place(out, part / (np.max(np.abs(part)) + 1e-9) * gain, at)
    for _ in range(rng.integers(2, 4)):
        d = rng.uniform(0.02, 0.045)
        f0 = rng.uniform(500, 1100)
        drop = synth.sine(synth.glide(f0, f0 * 1.6, d, 0.6), d) * synth.envelope(d, 0.006, 0)
        synth.place(out, drop * rng.uniform(0.08, 0.16), rng.uniform(0.12, 0.42))
    return synth.lowpass(out, 3200)  # (dull: close water, no hiss)
