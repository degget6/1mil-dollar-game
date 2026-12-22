# Contact sheet: Blender -b -P Tools/sheet.py -- out.png columns picture...   (tiles are the pictures at half size)
import bpy, sys, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]; cols = int(a[1]); t = []
for f in a[2:]:
    i = bpy.data.images.load(f); w, h = i.size; p = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(p); p = p.reshape(h, w, 4); p = p[:h // 2 * 2, :w // 2 * 2]; t.append((p[::2, ::2] + p[1::2, ::2] + p[::2, 1::2] + p[1::2, 1::2]) / 4)
h, w = t[0].shape[:2]; rows = (len(t) + cols - 1) // cols; o = np.zeros((h * rows, w * cols, 4), np.float32); o[..., 3] = 1
for k, p in enumerate(t):
    y = (rows - 1 - k // cols) * h; x = k % cols * w; o[y:y + min(h, p.shape[0]), x:x + min(w, p.shape[1])] = p[:h, :w]
im = bpy.data.images.new('o', w * cols, h * rows); im.pixels.foreach_set(o.ravel()); im.filepath_raw = a[0]; im.file_format = 'PNG'; im.save()
