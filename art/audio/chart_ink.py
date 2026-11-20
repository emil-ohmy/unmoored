"""An island found, inked onto the chart (ChartMap), ~2.2 s: a quill's quick scratches across paper (dry, bright,
uneven strokes), and under them a soft low chime, two notes rising, a little wonder, never loud: you're rowing.
`synth` and `np` are injected by tools/audio/build_sound.py."""
PEAK = 0.6


def render(v, rng):
    d = 2.3
    out = np.zeros(int(d * synth.SR))
    # The quill: a run of short scratches, each a burst of band-passed noise with a gritty flutter.
    at = 0.02
    for k in range(9):
        L = rng.uniform(0.05, 0.16)
        t = synth.seconds(L)
        grit = synth.bandpass(synth.white(L, rng), rng.uniform(3200, 5200), 1.6)
        flutter = 0.6 + 0.4 * np.sign(np.sin(2 * np.pi * rng.uniform(60, 110) * t))
        stroke = grit * flutter * synth.envelope(L, L * 0.25, 0, curve=1.8)
        synth.place(out, stroke / (np.max(np.abs(stroke)) + 1e-9) * rng.uniform(0.25, 0.45) * (1 - k / 14), at)
        at += L + rng.uniform(0.02, 0.07)
    # The chime: two soft bell tones (a fifth apart), slow to fade.
    for start, hz, gain in ((0.08, 392.0, 0.32), (0.42, 587.3, 0.26)):
        L = d - start
        t = synth.seconds(L)
        tone = sum(a * np.sin(2 * np.pi * hz * m * t) for m, a in ((1, 1.0), (2.01, 0.28), (3.02, 0.08)))
        bell = tone * np.exp(-t / 0.65) * np.clip(t / 0.01, 0, 1)
        synth.place(out, bell / (np.max(np.abs(bell)) + 1e-9) * gain, start)
    return out
