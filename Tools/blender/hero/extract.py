"""Makes base.npz from Blender's Human Base Meshes bundle v1.2.0 (CC0, see docs/credits.md). Only needed to rebuild base.npz:
blender -b --factory-startup --disable-autoexec <bundle.blend> -P extract.py
Head, neck, hands and forearms stay as they are; everything clothes will cover is turned into a smooth padded dress form first, so the project never holds a bare body."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
o = bpy.data.objects['GEO-body_female_realistic']; md = o.modifiers[0]; out = {}
def covered(b):
    """1 where clothes will lie, 0 on visible skin (matches neck_v / arm_x / side_x in clothes.py with a margin)."""
    ax = np.abs(b[:, 0]); z = b[:, 2]; front = curve([(0, 1.285), (.045, 1.330), (.066, 1.362), (.09, 1.39)], ax); neck = np.where(b[:, 1] < -.015, front, 1.372); trunk = np.where(z > 1.215, ss(.128, .112, ax), ss(.168, .160, ax)); return ss(neck, neck - .02, z) * np.maximum(trunk, z < .70)
for L in (0, 1, 2):
    md.levels = L; bpy.context.view_layer.update(); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.to_mesh(); v = np.empty(len(me.vertices) * 3, 'f'); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), 'i'); me.loops.foreach_get('vertex_index', f); u = np.empty(len(me.loops) * 2, 'f'); me.uv_layers[0].data.foreach_get('uv', u); e.to_mesh_clear()
    v, f, u = v.reshape(-1, 3).astype(float), f.reshape(-1, 4), u.reshape(-1, 4, 2); w = covered(v); n = normals(v, f)
    if L < 2: x = smooth(v, f, (14, 56)[L], .5, w); v = x + n * (np.maximum(((v - x) * n).sum(1), 0) + .0012)[:, None] * w[:, None]; v = smooth(v, f, (4, 14)[L], .5, w); out[f'uv{L}'] = u.astype('f')
    else: v, f = sub(v, f, w[f].max(1) == 0)                       # fine detail only for the skin that shows
    out[f'v{L}'] = v.astype('f'); out[f'vi{L}'] = f.astype('i')
np.savez_compressed(os.path.join(HERE, 'base.npz'), **out); print('base.npz', os.path.getsize(os.path.join(HERE, 'base.npz')) // 1024, 'KB', {k: a.shape for k, a in out.items()})
