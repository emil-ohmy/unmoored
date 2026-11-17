"""A signpost (the Hold's: the hidden way's, and the illusory walls'; the scene builder stands one at each SIGN marker
and you Read it, as a message on the floor): a weathered post, leaning a little, with a plank nailed across it, its
words scratched into it (dark lines: what they say comes up when it's read). Its face out to -Y (the game's front, as
placed: south, to the camera). Origin at its foot."""
M, part = kit.M, kit.part  # `kit` is injected by build_model.py


def build():
    rng = kit.rng
    post, plank = kit.mat("SignPost", "#3f3329"), kit.mat("SignPlank", "#5e4c3b")
    groove, nail = kit.mat("SignWords", "#1c1714"), kit.mat("SignNail", "#2f2d33")
    parts = [
        part("Post", kit.cube(), post, M((0, 0, 0.75), rot=(3, -2, 0), scale=(0.12, 0.12, 1.5)), jitter=0.006),
        part("Plank", kit.cube(), plank, M((0.04, -0.08, 1.2), rot=(0, 4, 0), scale=(0.95, 0.06, 0.34)), jitter=0.005),
    ]
    # Its words, scratched in: three lines of short strokes (words), a gap now and then.
    for row, z in enumerate((1.31, 1.2, 1.09)):
        x = -0.36 + rng.uniform(0, 0.04)
        end = 0.4 - (0.18 if row == 2 else rng.uniform(0, 0.08))
        while x < end:
            w = rng.uniform(0.05, 0.13)
            parts.append(part("Word", kit.cube(), groove, M((x + w / 2 + 0.04, -0.115, z + rng.uniform(-0.008, 0.008)), rot=(0, 4, 0),
                                                            scale=(w, 0.012, 0.022))))
            x += w + rng.uniform(0.025, 0.05)
    for x in (-0.38, 0.44):
        parts.append(part("Nail", kit.cylinder(6, 0.018, 0.02), nail, M((x, -0.115, 1.2), rot=(90, 0, 0))))
    return [kit.join(parts, "Signpost")]
