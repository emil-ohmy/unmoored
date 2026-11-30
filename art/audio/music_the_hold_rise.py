"""The build-up under the Hold's scream as it turns (the user's, 2026-11-18: "building up during the screaming"),
4.95 s, stereo, once: the first phase's music cut off by a great stone drum; then the drone and a choir of the kept
climbing together (a fourth and more, a cluster tightening as it rises), a stone drum on each surge of the scream
(the_hold_scream's SURGES: 0, 1.15, 2.3, 3.3 s), the heart quickening between them, then a roll of stone drums
crowding together and a swell of air rushing up into its end, where the turned music's first downbeat lands
(MusicPlayer starts it when this ends). Its length is the turn's in real time (the freeze, then turnFor).
Uses music_the_hold's instruments, the_hold_wake's kit, music_hold's cave.
`synth` and `np` are injected by tools/audio/build_sound.py."""
FOLDER = "Music"
PEAK = 0.86

SR = synth.SR
D = 4.95
SURGES = [0.0, 1.15, 2.3, 3.3]  # (the_hold_scream.py; TheHoldWall.ScreamSurges)


def load(name):
    import importlib.util, os
    spec = importlib.util.spec_from_file_location(name, os.path.join(os.path.dirname(__file__), name + ".py"))
    module = importlib.util.module_from_spec(spec)
    module.synth, module.np = synth, np
    spec.loader.exec_module(module)
    return module


def place(out, x, at, position=0.0, gain=1.0):
    x = synth.pan(x * gain, position) if x.ndim == 1 else x * gain
    s = int(at * SR)
    m = min(x.shape[1], out.shape[1] - s)
    if m > 0:
        out[:, s:s + m] += x[:, :m]


def render(v, rng):
    m = load("music_the_hold")
    kit = load("the_hold_wake")
    n = int(D * SR)
    t = np.arange(n) / SR
    u = t / D
    rise = u ** 1.6
    dry = np.zeros((2, n))
    wet = np.zeros((2, n))

    # the drone, climbing: C1 to F1 and on, its two strings pulling apart as it goes
    f = 32.7 * 2 ** (rise * 6 / 12)
    for ch in range(2):
        a = 2 * np.pi * np.cumsum(f) / SR
        b = 2 * np.pi * np.cumsum(f * (1 + 0.004 * rise + 0.002 * ch)) / SR
        dry[ch] += (np.sin(a) + 0.85 * np.sin(b) + 0.25 * np.sin(2 * a + 1) + 0.12 * np.sin(3 * b)) * (0.5 + 0.5 * rise)
    dry = m.level(dry, -24)

    # the choir climbing, a cluster tightening: C3 G3 C4 Eb4 Db4 sliding up a fourth
    choir = np.zeros((2, n))
    for j, name in enumerate(["C3", "G3", "C4", "Eb4", "Db4"]):
        pitch = synth.note(name) * 2 ** (rise * (5 + j * 0.4) / 12)
        sung = np.zeros(n)
        for _ in range(3):
            sung += synth.voice(pitch * rng.uniform(0.996, 1.004), D, rng, "ah" if j > 1 else "oh", vibrato=0.012, max_freq=3200)
        env = np.clip(t / 0.6, 0, 1) * (0.25 + 0.75 * rise)
        place(choir, sung * env, 0.0, -0.6 + 0.3 * j)
    wet += m.level(choir, -21)

    # a stone drum on each surge; the heart quickening between them; then a roll crowding into the end
    drums = np.zeros((2, n))
    for i, s in enumerate(SURGES):
        place(drums, m.stone_drum(rng, 1.0 if i == 0 else 0.8 + 0.05 * i), s)
    beat, at = 0.55, 0.3
    while at < 3.5:
        place(dry, m.heartbeat(rng, 0.5 + 0.3 * at / D), at)
        at += beat
        beat = max(0.28, beat * 0.94)
    gap, at = 0.3, 3.6
    while at < D - 0.05:
        place(drums, m.stone_drum(rng, 0.45 + 0.4 * (at - 3.6) / (D - 3.6)), at, rng.uniform(-0.3, 0.3))
        at += gap
        gap = max(0.07, gap * 0.8)
    drums = m.peak(drums, -8)
    dry += drums * 0.8
    wet += drums * 0.5

    # air rushing up into the end
    swell = np.clip((t - 2.8) / (D - 2.8), 0, 1) ** 2.2
    air = synth.bandpass(synth.white(D, rng), 300 + 3000 * swell, 0.8) * swell
    dry += m.level(synth.stereo(air, synth.bandpass(synth.white(D, rng), 300 + 3000 * swell, 0.8) * swell), -31)

    pair = load("music_hold").cave_ir(rng)
    reverberant = np.zeros_like(wet)
    for ch in range(2):
        reverberant[ch] = synth.fft_convolve(wet[ch], pair[ch][: int(3 * SR)])[:n]
    reverberant = m.level(reverberant, 20 * np.log10(m.rms(wet)))
    out = dry + 0.3 * wet + 0.8 * reverberant
    out = m.shape(out, lambda f: (f / 18) ** 4 / (1 + (f / 18) ** 4))
    return m.limit(out, -14)
