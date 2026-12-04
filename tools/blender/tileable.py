"""Makes a painted texture tile (a generated one: FLUX's are near-seamless at best): its middle square cropped, then
blended with itself shifted by half, the original in the middle fading to the shifted copy at the edges (which meet
seamlessly, being the original's middle). Usage (Blender's Python, numpy):
  "$BLENDER" -b --python tools/blender/tileable.py -- <in.png> <out.png> [size]"""
import sys

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
src, dst = argv[0], argv[1]
size = int(argv[2]) if len(argv) > 2 else 1024
img = bpy.data.images.load(src)
w, h = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
n = min(w, h)
y0, x0 = (h - n) // 2, (w - n) // 2
sq = px[y0:y0 + n, x0:x0 + n]
shifted = np.roll(np.roll(sq, n // 2, axis=0), n // 2, axis=1)
t = np.linspace(0, 1, n)
ramp = np.clip(np.minimum(t, 1 - t) / 0.22, 0, 1)          # (0 at the edges, 1 from 22% in)
ramp = ramp * ramp * (3 - 2 * ramp)
mask = np.minimum(ramp[:, None], ramp[None, :])[..., None]
out = sq * mask + shifted * (1 - mask)
out[..., 3] = 1.0
res = bpy.data.images.new("tiled", n, n, alpha=False)
res.pixels = out.ravel()
if size != n:
    res.scale(size, size)
res.filepath_raw = dst
res.file_format = "PNG"
res.save()
print(f"[tileable] {src} -> {dst} ({size} px)")
