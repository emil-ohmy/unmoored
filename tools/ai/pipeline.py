"""The generated-model pipeline (branch feature/ai-models): concept art from an image model, a 3D mesh from TRELLIS.2,
made game-ready in Blender (tools/blender/genmesh.py), rigged with the code-built model's skeleton and clips where
it's a creature. Run with Blender's Python (tools/ai-model.sh wraps it).

    tools/ai-model.sh status                  # every model and how far it's got: prints, and writes art/ai/STATUS.md
    tools/ai-model.sh prompts                 # every spec's concept prompt, for the Gemini app: art/ai/PROMPTS.md
    tools/ai-model.sh concept laden [4]       # concept candidates from its spec (FLUX.2-dev on Hugging Face;
                                              #   add pro|flash for Gemini's Nano Banana, which needs billing)
    tools/ai-model.sh pick laden 2            # the chosen candidate becomes its concept (what goes to 3D)
    tools/ai-model.sh mesh laden [1024]       # its concept to a textured mesh: TRELLIS.2 on Hugging Face -> trellis.glb
    tools/ai-model.sh mark laden in_game      # mark a stage done by hand (in_game, approved: the user's say)

Each model has a folder art/ai/<name>/: spec.json (what it is, how to prompt it, its progress, its history),
concepts/ (every candidate made, kept), concept.* (the one picked), trellis.glb (the mesh made from it).
Every request carries the style references (art/ai/style/: concepts the user approved), so everything shares a look.
Keys come from the repo's .env (never committed): GEMINI_API_KEY, HUGGING_FACE."""
import base64
import datetime
import glob
import json
import os
import shutil
import sys
import urllib.error
import urllib.request

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
AI = os.path.join(REPO, "art", "ai")
STYLE = os.path.join(AI, "style")
MODELS = os.path.join(REPO, "art", "models")
STAGES = ["spec", "concepts", "picked", "mesh", "game_ready", "rigged", "in_game", "approved"]
LABELS = {"spec": "Spec", "concepts": "Concepts", "picked": "Picked", "mesh": "3D mesh", "game_ready": "Game-ready",
          "rigged": "Rigged", "in_game": "In the game", "approved": "Approved"}
IMAGE_MODELS = {"pro": "gemini-3-pro-image", "flash": "gemini-3.1-flash-image"}

# What every concept for 3D must be (TRELLIS bakes what it sees into the colours; the rig wants arms out).
RULES = ("Requirements for 3D conversion: one single subject, full body, centred, {pose}. Front three-quarter view. "
         "Plain light grey background. Soft, even, neutral lighting with no cast shadows, no strong highlights, no fog, "
         "no vignette, no outlines. No text, no ground, nothing else in the image.")
# (a thing, not a creature: the whole of it, as it stands or lies)
PROP_RULES = ("Requirements for 3D conversion: one single object, the whole of it in view, centred, {pose}. Front "
              "three-quarter view from a little above. Plain light grey background. Soft, even, neutral lighting with no "
              "cast shadows, no strong highlights, no fog, no vignette, no outlines. No text, no ground, no people, "
              "nothing else in the image.")
# (a surface laid on the code-built model's own pieces: the hut's boards, shingles, stones)
TEXTURE = ("In the art style of the attached reference images (concept art for the same game, \"The Ferryman's "
           "Apprentice\": a melancholic, whimsical, flooded underworld of islands at night), paint {title}: a texture "
           "for a 3D game.\n\n{description}\n\nRequirements: seamless and tileable (its left edge continues its right, "
           "its top its bottom), seen perfectly flat and straight on, filling the whole square image edge to edge: no "
           "perspective, no border, no frame. Flat, even light: no cast shadows, no highlights, no light from any side, "
           "no vignette (the game lights it). Painted, in the references' brushwork, not a photograph. No text, nothing "
           "else in the image.")
# (style "world": the Apprentice's own concept's style (the model that fits the game best), described in words, no image
# attached: attached, Gemini drew the Apprentice into every result; look development, 2026-11-25)
# The game's style, for everything generated from 2026-11-25 (the user's look development: things designed this way sit
# in the world as the Apprentice does): softly stylised and painted, deeply sculpted (the Apprentice looks "drawn" in the
# game because his folds and creases catch the game's outline and two-tone light: smooth, soft forms read "blurry"),
# clear colour blocks a little brighter than muted (the first tries came out grey).
WORLD_STYLE = ("The style: softly stylised and painted by hand, with simple, readable shapes and a clean, bold "
               "silhouette, proportions only a little exaggerated. Deeply sculpted forms: cloth in bold, clearly modelled "
               "folds and creases, objects with crisp edges, bevelled corners and clear planes, forms deep enough "
               "to catch light and shadow in strong, readable shapes (the light in this image itself stays soft and even), "
               "never smooth, soft or blobby. Clear blocks of colour, warm and a little "
               "rich, earthy rather than bright, never grey or washed out, never glossy; a little painted wear where it "
               "would be (a scuff, a worn edge, a patch), but no fine realistic detail, no grime, no noisy texture. Not a "
               "toy, not plastic, not realistic: an old thing or a soul from a melancholic, whimsical underworld.")
PROMPT_WORLD = ("Create a concept of {title} for \"The Ferryman's Apprentice\" (a melancholic, whimsical, flooded "
                "underworld of islands at night), for 3D modelling.\n\n" + WORLD_STYLE + "\n\n{description}\n\n{rules}")
PROMPT = ("In the art style of the attached reference images (concept art for the same game, \"The Ferryman's "
          "Apprentice\": a melancholic, whimsical, flooded underworld of islands at night), create a concept of "
          "{title}, for 3D modelling.\n\n{description}\n\n{rules}")


# The default since 2026-11-25 (FLUX.2-dev; the user, after the Merchant as a creature: "keep it simple. Outlines are
# important... This should probably become the default prompt"): short, the subject first (FLUX follows the start of a
# prompt and loses the rest), the house style in words, no image attached (attached, the Apprentice is copied).
# "Outlines": the game draws them (the Toon shader's ink outline round every silhouette and crease), so the concept has
# none drawn (TRELLIS would bake them into the colours) but is built for them: few, chunky parts, deeply separated.
FLUX_STYLE = ("Style: a stylised 3D game {what}, hand-painted, made of a few big, simple, chunky shapes with a clean, bold "
              "silhouette and deep grooves between its parts, so each part reads on its own; clear blocks of warm, earthy, "
              "slightly muted colour; a little painted wear, no fine detail, no small trinkets, no noisy texture. Soft even "
              "lighting, no cast shadows, no drawn outlines, no scenery, no text, nothing else in the image.")
FLUX_CREATURE = ("A full-body character concept of {title}, standing alone on a plain light grey background, front "
                 "three-quarter view, {pose}. {description} " + FLUX_STYLE.format(what="character"))
FLUX_PROP = ("A concept of {title}: one single object alone on a plain light grey background, the whole of it in view, "
             "front three-quarter view from a little above, {pose}. {description} " + FLUX_STYLE.format(what="prop"))


def env():
    path = os.path.join(REPO, ".env")
    if os.path.exists(path):
        for line in open(path, encoding="utf-8"):
            line = line.strip()
            if line and not line.startswith("#") and "=" in line:
                k, v = line.split("=", 1)
                os.environ.setdefault(k.strip(), v.strip().strip('"').strip("'"))


def spec_path(name):
    return os.path.join(AI, name, "spec.json")


def load(name):
    with open(spec_path(name), encoding="utf-8") as f:
        return json.load(f)


def save(name, spec):
    with open(spec_path(name), "w", encoding="utf-8", newline="\n") as f:
        json.dump(spec, f, indent=1, ensure_ascii=False)
        f.write("\n")


def log(spec, what):
    spec.setdefault("history", []).append(f"{datetime.datetime.now():%Y-%m-%d %H:%M} {what}")


def stages_of(name, spec):
    """Each stage done or not: from the files where they show, from the spec where only the user can say."""
    folder = os.path.join(AI, name)
    done = {s: False for s in STAGES}
    done["spec"] = spec is not None
    done["concepts"] = bool(glob.glob(os.path.join(folder, "concepts", "*.*")) or glob.glob(os.path.join(folder, "concept.*")))
    done["picked"] = bool(glob.glob(os.path.join(folder, "concept.*")))
    done["mesh"] = os.path.exists(os.path.join(folder, "trellis.glb"))
    if spec:
        for key in ("game_ready", "rigged"):
            script = spec.get(key + "_script")
            done[key] = bool(script and os.path.exists(os.path.join(MODELS, script)))
        if spec.get("kind") == "prop":
            done["rigged"] = done["game_ready"]  # (a prop has no skeleton: game-ready is as far as it goes)
        if spec.get("kind") == "texture":
            done["mesh"] = done["picked"]        # (a texture has no mesh: laid on the code-built pieces once picked)
            done["rigged"] = done["game_ready"]
        for key in ("in_game", "approved"):
            done[key] = bool(spec.get("done", {}).get(key))
    return done


def every_model():
    """Every model in the project (art/models/<category>/<name>.py), and every generated one with a spec."""
    names = {}
    for path in sorted(glob.glob(os.path.join(MODELS, "*", "*.py"))):
        cat, name = os.path.basename(os.path.dirname(path)), os.path.splitext(os.path.basename(path))[0]
        if name.endswith(("_gen", "_ai")) or name in ("hold_drawn", "hub_drawn", "hold_floor"):
            continue  # (the generated ones themselves; the ground grown from the level files stays code)
        names[name] = cat
    for path in glob.glob(os.path.join(AI, "*", "spec.json")):
        name = os.path.basename(os.path.dirname(path))
        names.setdefault(name, "characters" if load(name).get("kind") == "creature" else "environment")
    return names


def status():
    rows = []
    for name, cat in sorted(every_model().items(), key=lambda kv: (kv[1], kv[0])):
        spec = load(name) if os.path.exists(spec_path(name)) else None
        done = stages_of(name, spec)
        reached = [s for s in STAGES if done[s]]
        rows.append((cat, name, done, spec))
    lines = ["# Generated models: where each stands", "",
             "Written by `tools/ai-model.sh status` from art/ai/<name>/spec.json and the files there. The stages: "
             + ", ".join(LABELS[s] for s in STAGES) + " (In the game and Approved are the user's say).", ""]
    for cat in ("characters", "environment"):
        group = [r for r in rows if r[0] == cat]
        started = [r for r in group if r[3]]
        lines += [f"## {cat.capitalize()} ({len(started)} of {len(group)} started)", "",
                  "| Model | " + " | ".join(LABELS[s] for s in STAGES) + " | Next / notes |",
                  "|---|" + "---|" * len(STAGES) + "---|"]
        for _, name, done, spec in group:
            marks = " | ".join("✔" if done[s] else "·" for s in STAGES)
            note = (spec or {}).get("next", "") if spec else "not started"
            lines.append(f"| {name} | {marks} | {note} |")
        lines.append("")
    text = "\n".join(lines)
    with open(os.path.join(AI, "STATUS.md"), "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    for cat, name, done, spec in rows:
        if spec:
            print(f"{name:16} " + " ".join(f"{LABELS[s]}{'+' if done[s] else '-'}" for s in STAGES))
    print(f"[status] {sum(1 for r in rows if r[3])} of {len(rows)} models started; art/ai/STATUS.md written")


def prompt_of(spec, which="gemini"):
    if spec.get("prompt"):   # (a spec's own prompt, whole: FLUX wants it short, the subject first)
        return spec["prompt"]
    if which == "flux" and spec.get("kind") in ("creature", "prop"):
        template = FLUX_PROP if spec["kind"] == "prop" else FLUX_CREATURE
        return template.format(title=spec["title"], description=spec["description"], pose=spec["pose"])
    if spec.get("kind") == "texture":
        return TEXTURE.format(title=spec["title"], description=spec["description"])
    rules = PROP_RULES if spec.get("kind") == "prop" else RULES
    template = PROMPT_WORLD if spec.get("style") == "world" else PROMPT
    return template.format(title=spec["title"], description=spec["description"], rules=rules.format(pose=spec["pose"]))


def prompts():
    """Every spec still waiting for its concept: its prompt, for the Gemini app (attach art/ai/style/'s images)."""
    lines = ["# Concept prompts", "",
             "For the Gemini app (Nano Banana Pro). Attach every image in `art/ai/style/` as style references. Save each",
             "concept you like into its folder, `art/ai/<name>/concepts/` (any file name); Claude takes it from there.", ""]
    for path in sorted(glob.glob(os.path.join(AI, "*", "spec.json"))):
        name = os.path.basename(os.path.dirname(path))
        spec = load(name)
        if glob.glob(os.path.join(AI, name, "concept.*")) and not spec.get("redo"):
            continue   # (a picked concept: done, unless it's being remade: "redo")
        lines += [f"## {name}: {spec['title']}", ""]
        # (a look set for several models at once: made first, then attached to each one's own prompt as a reference)
        if spec.get("reference_prompt"):
            lines += [spec.get("reference_note", "First, the look (not for 3D):"), "", "```", spec["reference_prompt"], "```", "",
                      "Then this one alone, with that image attached too:", ""]
        if spec.get("attach"):
            lines += [f"Attach: {spec['attach']}" if spec.get("style") == "world" else f"Attach too: {spec['attach']}", ""]
        lines += [f"Save to `art/ai/{name}/concepts/`.", "", "```", prompt_of(spec), "```", ""]
    with open(os.path.join(AI, "PROMPTS.md"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print(f"[prompts] art/ai/PROMPTS.md: {sum(1 for l in lines if l.startswith('## '))} prompts")


def gemini_image(prompt, images, model):
    key = os.environ.get("GEMINI_API_KEY")
    if not key:
        sys.exit("no GEMINI_API_KEY (the repo's .env)")
    parts = [{"text": prompt}]
    for path in images:
        mime = "image/png" if path.lower().endswith(".png") else "image/jpeg"
        parts.append({"inline_data": {"mime_type": mime, "data": base64.b64encode(open(path, "rb").read()).decode()}})
    body = {"contents": [{"role": "user", "parts": parts}],
            "generationConfig": {"responseModalities": ["IMAGE", "TEXT"]}}
    req = urllib.request.Request(f"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent",
                                 data=json.dumps(body).encode(), method="POST",
                                 headers={"Content-Type": "application/json", "x-goog-api-key": key})
    try:
        with urllib.request.urlopen(req, timeout=300) as r:
            out = json.load(r)
    except urllib.error.HTTPError as e:
        sys.exit(f"Gemini refused ({e.code}): {e.read().decode(errors='replace')[:600]}")
    for cand in out.get("candidates", []):
        for part in cand.get("content", {}).get("parts", []):
            data = part.get("inlineData") or part.get("inline_data")
            if data:
                return base64.b64decode(data["data"]), data.get("mimeType", data.get("mime_type", "image/png"))
    sys.exit(f"no image came back: {json.dumps(out)[:600]}")


_flux = None


def flux_image(prompt, images, width=768, height=1024):
    """FLUX.2 [dev] on Black Forest Labs' own Space on Hugging Face (free on the user's Pro account's GPU time, like
    TRELLIS): the prompt and up to a few reference images (2026-11-25: the user wanted concepts without pasting into
    the Gemini app; Gemini's API needs billing)."""
    global _flux
    sys.path.insert(0, os.path.join(REPO, ".ai-deps"))
    from gradio_client import Client, handle_file
    token = os.environ.get("HUGGING_FACE") or os.environ.get("HF_TOKEN")
    if not token:
        sys.exit("no HUGGING_FACE token (the repo's .env)")
    if _flux is None:
        _flux = Client("black-forest-labs/FLUX.2-dev", token=token, verbose=False)
    gallery = [{"image": handle_file(p), "caption": None} for p in images]
    result, seed = _flux.predict(prompt, gallery, 0, True, width, height, 30, 4, False, api_name="/infer")
    path = result["path"] if isinstance(result, dict) else result
    return open(path, "rb").read(), ("image/png" if path.lower().endswith(".png") else "image/webp" if path.lower().endswith(".webp") else "image/jpeg")


def concept(name, count=4, which="flux"):
    spec = load(name)
    prompt = prompt_of(spec, which)
    if which == "flux" and not spec.get("style_refs"):
        spec["style_refs"] = []   # (FLUX: the house style in words, no images: attached, it copies them)
    if "style_refs" in spec:   # (only these style references: the Apprentice alone, say)
        refs = [os.path.join(AI, r) for r in spec["style_refs"]]
    else:
        refs = sorted(glob.glob(os.path.join(STYLE, "*.jpg")) + glob.glob(os.path.join(STYLE, "*.png")))
    refs += [os.path.join(AI, name, r) for r in spec.get("references", [])]
    folder = os.path.join(AI, name, "concepts")
    os.makedirs(folder, exist_ok=True)
    stamp = f"{datetime.datetime.now():%Y%m%d-%H%M%S}"
    made = []
    for i in range(1, count + 1):
        if which == "flux":
            data, mime = flux_image(prompt, refs)
        else:
            data, mime = gemini_image(prompt, refs, IMAGE_MODELS[which])
        path = os.path.join(folder, f"{stamp}-{i}." + ("png" if "png" in mime else "webp" if "webp" in mime else "jpg"))
        with open(path, "wb") as f:
            f.write(data)
        made.append(path)
        print(f"[concept] {os.path.relpath(path, REPO)}")
    log(spec, f"{count} concepts ({'FLUX.2-dev' if which == 'flux' else IMAGE_MODELS[which]}, {len(refs)} references): {stamp}-1..{count}")
    spec["last_prompt"] = prompt
    save(name, spec)


def pick(name, which):
    spec = load(name)
    folder = os.path.join(AI, name, "concepts")
    found = sorted(glob.glob(os.path.join(folder, f"*-{which}.*"))) if which.isdigit() else [os.path.join(folder, which)]
    if not found or not os.path.exists(found[-1]):
        sys.exit(f"no concept {which} in {folder}")
    chosen = found[-1]
    for old in glob.glob(os.path.join(AI, name, "concept.*")):
        os.remove(old)
    shutil.copy(chosen, os.path.join(AI, name, "concept" + os.path.splitext(chosen)[1]))
    log(spec, f"picked {os.path.basename(chosen)}")
    save(name, spec)
    print(f"[pick] {os.path.basename(chosen)} is {name}'s concept")


def mesh(name, resolution=None):
    """Its picked concept through TRELLIS.2 (Microsoft's Space on Hugging Face, driven as its page is: a session, the
    image preprocessed, generated, the GLB extracted at full detail) to art/ai/<name>/trellis.glb (the one before kept
    as trellis-<when>.glb)."""
    sys.path.insert(0, os.path.join(REPO, ".ai-deps"))
    from gradio_client import Client, handle_file
    spec = load(name)
    concept = next(iter(sorted(glob.glob(os.path.join(AI, name, "concept.*")))), None)
    if not concept:
        sys.exit(f"{name} has no picked concept (tools/ai-model.sh pick {name} <n>)")
    resolution = str(resolution or spec.get("resolution", "1024"))
    token = os.environ.get("HUGGING_FACE") or os.environ.get("HF_TOKEN")
    if not token:
        sys.exit("no HUGGING_FACE token (the repo's .env)")
    print(f"[mesh] {name}: {os.path.basename(concept)} through TRELLIS.2 at {resolution} (a few minutes)...")
    client = Client("microsoft/TRELLIS.2", token=token, verbose=False)
    client.predict(api_name="/start_session")
    image = client.predict(handle_file(concept), api_name="/preprocess_image")
    image = handle_file(image) if isinstance(image, str) else image
    try:
        # The Space's page since 2026-12 (its API: start_generation for a seed, generate_glb for the whole run).
        seed, _ = client.predict(True, 0, api_name="/start_generation")
        glb = client.predict(image, seed, resolution, api_name="/generate_glb")
    except ValueError as e:
        if "api_name" not in str(e):
            raise
        # Its page before (2026-11): get_seed, image_to_3d, extract_glb.
        seed = client.predict(True, 0, api_name="/get_seed")
        client.predict(image, seed, resolution, api_name="/image_to_3d")
        glb, _ = client.predict(300000, 2048, api_name="/extract_glb")
    out = os.path.join(AI, name, "trellis.glb")
    if os.path.exists(out):
        os.replace(out, os.path.join(AI, name, f"trellis-{datetime.datetime.now():%Y%m%d-%H%M%S}.glb"))
    shutil.copy(glb, out)
    log(spec, f"mesh: TRELLIS.2 at {resolution}, seed {int(seed)}, from {os.path.basename(concept)}")
    save(name, spec)
    print(f"[mesh] {os.path.relpath(out, REPO)} ({os.path.getsize(out) // 1024} KB)")


def mark(name, stage, value=True):
    spec = load(name)
    spec.setdefault("done", {})[stage] = value
    log(spec, f"marked {stage} {'done' if value else 'not done'}")
    save(name, spec)


if __name__ == "__main__":
    env()
    args = sys.argv[1:]
    if not args or args[0] == "status":
        status()
    elif args[0] == "prompts":
        prompts()
    elif args[0] == "concept":
        concept(args[1], int(args[2]) if len(args) > 2 else 4, args[3] if len(args) > 3 else "flux")
        status()
    elif args[0] == "pick":
        pick(args[1], args[2])
        status()
    elif args[0] == "mesh":
        mesh(args[1], args[2] if len(args) > 2 else None)
        status()
    elif args[0] == "mark":
        mark(args[1], args[2])
        status()
    else:
        sys.exit(__doc__)
