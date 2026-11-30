"""The Hold turned inside out (its second phase, the survival: the user's, 2026-11-18, "more intense"): a 40 s seamless
stereo loop in C minor at 96 bpm (16 bars of 4), after the build-up under its scream (music_the_hold_rise lands on
its first beat). The first phase's world (music_the_hold: the Hold's drone, its stone drums, its heart, its voices),
gone frantic: the heart racing on every half beat; the stone drum driving on every beat, the bar's first hardest, a
double hit before each bar; stones knocking on two and four; a groaning bass voice on every beat now, not every bar;
the choir an octave up, wide open on "ah", climbing Cm - Db - Ab/C - G (the G pulling back to C every four bars); above
it, screams (the keening voice gone shrill, sliding up and breaking off); stone grinding up into every downbeat.
Uses music_the_hold's instruments (its tempo set to this one's), the_hold_wake's kit.
`synth` and `np` are injected by tools/audio/build_sound.py."""
LOOP = True
FOLDER = "Music"
PEAK = 0.86

SR = synth.SR


def load(name):
    import importlib.util, os
    spec = importlib.util.spec_from_file_location(name, os.path.join(os.path.dirname(__file__), name + ".py"))
    module = importlib.util.module_from_spec(spec)
    module.synth, module.np = synth, np
    spec.loader.exec_module(module)
    return module


def setup():
    m = load("music_the_hold")
    m.BEAT = 60 / 96
    m.BAR = 4 * m.BEAT
    m.SPAN = 4 * m.BAR
    m.LENGTH = 16 * m.BAR
    m.N = int(round(m.LENGTH * SR))
    m.CHORDS = [
        ("C2", ["C4", "Eb4", "G4"], "ah"),
        ("Db2", ["Db4", "F4", "Ab4"], "ah"),
        ("Ab1", ["C4", "Eb4", "Ab4"], "ah"),
        ("G1", ["B3", "D4", "F4"], "ah"),
    ]
    m.KEEN = [("C5", "G5"), ("Eb5", "Ab5"), ("G5", "C6"), ("F5", "Bb5"),
              ("Ab5", "Db6"), ("G5", "C6"), ("B4", "F5"), ("D5", "G5")]
    return m


def drive(m, rng):
    """The stone drum on every beat (the bar's first hardest), a doubled hit before each bar."""
    out = m.blank()
    for b in range(16):
        for k in range(4):
            m.put(out, m.stone_drum(rng, 1.0 if k == 0 else 0.55), b * m.BAR + k * m.BEAT)
        m.put(out, m.stone_drum(rng, 0.45), b * m.BAR + 3.5 * m.BEAT)
    return out


def bass_beats(m, rng, kit):
    """The groaning bass on every beat: short, rough, falling off before the next."""
    out = m.blank()
    for b in range(16):
        root = synth.note(m.CHORDS[b // 4][0])
        for k in range(4):
            d = m.BEAT + 0.15
            t = synth.seconds(d)
            v = kit.souls(d, rng, root, 3, "ah", rasp=0.5, breath=0.15, spread=0.008, max_freq=1500, dark=1000)
            env = np.clip(t / 0.03, 0, 1) * np.exp(-t / 0.28) * np.clip((d - t) / 0.1, 0, 1)
            m.put(out, v * env * (1.0 if k == 0 else 0.75), b * m.BAR + k * m.BEAT)
    return out


def render(v, rng):
    m = setup()
    kit = load("the_hold_wake")
    base = np.random.default_rng(20261118)

    dry = m.level(m.drone(base), -26)
    pulse = m.level(m.hearts(base), -23) + m.level(m.hearts(base, between=True), -24)
    drum = m.peak(drive(m, base), -7)
    knock = m.peak(m.knocks(base, (1, 3)), -20)
    wet = m.level(m.choir(base), -23) + m.level(bass_beats(m, base, kit), -26)
    wet += m.level(m.keening(base), -22)
    wet += m.level(m.grinding(base, kit), -28)

    dry += pulse + drum * 0.8 + knock
    wet += drum * 0.5 + knock * 0.6 + pulse * 0.3
    out = dry + 0.3 * wet + 0.8 * m.cave(wet, np.random.default_rng(1118))
    out = m.shape(out, lambda f: (f / 18) ** 4 / (1 + (f / 18) ** 4))
    return m.limit(out, -14)
