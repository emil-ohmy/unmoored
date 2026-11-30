"""The Hold's scream as it turns itself inside out (at half its health), 4.5 s and its tail: not the roar's deep
"we": a long howl of agony, every soul in the wall screaming at once. It starts as the roar does (low, many voices)
and climbs fast into a scream (many raw voices, an octave and more up, the vowel wide open), in surges, as if it
draws breath and screams again (four of them, at 0, 1.15, 2.3 and 3.3 s: the scream waves pulse with them, and
the camera with them); thin voiceless shrieks through the cracks above it; the stone grinding as it turns; and at
2.0 s the tear (the face going in, the great hand coming out: stone splitting, rubble falling). The cave shakes
under it all. Loud on purpose. One variant: it is heard once. Mono.
Uses the_hold_wake's kit. `synth` and `np` are injected by tools/audio/build_sound.py."""
VARIANTS = 1
PEAK = 0.89

SR = synth.SR
SURGES = [0.0, 1.15, 2.3, 3.3]  # (TheHoldWall.ScreamSurges: keep in step)
TEAR = 2.0


def kit():
    import importlib.util, os
    spec = importlib.util.spec_from_file_location("the_hold_wake", os.path.join(os.path.dirname(__file__), "the_hold_wake.py"))
    k = importlib.util.module_from_spec(spec)
    k.synth, k.np = synth, np
    spec.loader.exec_module(k)
    return k


def render(v, rng):
    k = kit()
    d = 4.5
    n = int(d * SR)
    t = synth.seconds(d)
    # each surge: a fast swell, held, sagging as the breath runs out; a gasp of quiet before the next
    env = np.zeros(n)
    for i, s in enumerate(SURGES):
        e = SURGES[i + 1] if i + 1 < len(SURGES) else d
        u = np.clip((t - s) / (e - s), 0, 1)
        on = (t >= s) & (t < e)
        swell = np.clip((t - s) / 0.1, 0, 1) * (1 - 0.35 * u) * np.clip((e - t) / 0.14, 0, 1) ** 0.7
        env = np.where(on, np.maximum(env, swell * (0.85 + 0.15 * i / 3)), env)
    env = synth.lowpass(env, 30)
    env = np.clip(env, 0, 1) * np.clip((d - t) / 0.35, 0, 1)
    # the pitch climbs from the roar into a scream, each surge starting higher and cracking up
    f0 = k.curve(d, [(0, 70), (0.4, 150), (1.15, 175), (1.3, 210), (2.3, 230), (2.45, 270), (3.3, 280), (3.45, 320), (d, 290)], 0.05)
    crack = np.zeros(n)
    for s in SURGES:
        crack += 0.12 * np.exp(-np.maximum(t - s, 0) / 0.15) * (t >= s)
    f0 = f0 * (1 + crack)
    low = k.souls(d, rng, f0 * 0.5, 7, "oh", rasp=0.7, breath=0.3, spread=0.04, dark=1800)
    high = k.souls(d, rng, f0, 10, "ah", rasp=0.75, breath=0.4, spread=0.06, max_freq=5000, dark=4200)
    higher = k.souls(d, rng, f0 * 1.5, 6, "ah", rasp=0.8, breath=0.5, spread=0.08, max_freq=6000, dark=5200)
    lift = np.clip(t / 0.6, 0, 1)
    out = k.norm(low) * (1 - 0.6 * lift) + k.norm(high) * lift + k.norm(higher) * 0.55 * lift
    out = k.norm(out) * env

    def shriek(times, freqs):
        e = np.interp(times * SR, np.arange(n), env)[:, None]
        f = np.maximum(freqs[None, :], 1)
        ff = np.interp(times * SR, np.arange(n), f0)[:, None] * 9
        return e ** 2 * (np.exp(-0.5 * (np.log(f / ff) / 0.22) ** 2) + 0.6 * np.exp(-0.5 * (np.log(f / (ff * 1.5)) / 0.18) ** 2))
    out += k.norm(synth.spectral_noise(d, rng, shriek, n_fft=2048, hop=256)) * 0.28
    turning = np.clip((t - 0.4) / 3.6, 0, 1) * np.clip((d - t) / 0.4, 0, 1)
    out += k.norm(k.grind(d, turning, rng, 160)) * 0.3 * turning
    # the tear
    tear = np.zeros(n)
    synth.place(tear, k.norm(k.crack(rng, 1.4, 1.0)), TEAR)
    synth.place(tear, k.norm(k.impact(rng, 36, 1.4, 1.0, 0.3)) * 0.8, TEAR)
    out += tear * 0.7
    out += k.norm(k.rubble(d, rng, 110, TEAR, 1.8, 1.2, pour=0.5)) * 0.3
    # the cave shaking
    shaking = np.maximum(env, 0.4 * turning)
    tremble = 0.6 + 0.4 * np.sin(2 * np.pi * np.cumsum(8 + 5 * shaking) / SR)
    rumble = k.fshape(rng.normal(0, 1, n), lambda f: k.lows(f, 90, 2) * k.highs(f, 22, 1))
    out += k.norm(rumble) * shaking * tremble * 0.55
    out = k.saturate(synth.highpass(out, 20), 1.8)
    out = k.chamber(out, rng, 2.2, 0.45)
    return k.trim(out, -50, 0.5)
