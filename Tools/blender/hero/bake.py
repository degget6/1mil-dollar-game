"""Atlas, rasteriser and texture baking: every texel knows its place on the cloth, so paint and folds are functions of space."""
from clothes import *
def halves(p, B):
    """Panels for tubes of skin and gloves: back of the arm and hand / palm side; the head: face / nape."""
    f = p.f; b = p.b[f].mean(1); g = np.sign(b[:, 0]); n = normals(p.b, f)[f].mean(1); pid = p.pid.copy(); arm = (b[:, 2] < 1.29) & (np.abs(b[:, 0]) > .135); hand = (b[:, 2] < .90) & arm
    side = np.where(hand, n @ V(0, 0, 0) + n[:, 0] * g * .92 + n[:, 2] * .38, n[:, 0] * g) > 0; pid = np.where(arm, 300 + 2 * (g > 0) + side + 4 * hand, np.where(b[:, 1] < -.045, 310, 312 + (b[:, 0] > 0))); return pid + (p.pid >= 100) * 1000 + (p.pid >= 200) * 1000
def clean_pid(f, pid, rounds=6):
    """Removes ragged single faces between panels (majority of the neighbours)."""
    e = {}
    for i, q in enumerate(f.tolist()):
        q = list(dict.fromkeys(q))
        for a, b in zip(q, q[1:] + q[:1]): e.setdefault((min(a, b), max(a, b)), []).append(i)
    nb = [[] for _ in f]
    for L in e.values():
        if len(L) == 2: nb[L[0]].append(L[1]); nb[L[1]].append(L[0])
    pid = pid.copy()
    for _ in range(rounds):
        new = pid.copy()
        for i, N in enumerate(nb):
            if len(N) >= 3: v, c = np.unique(pid[N], return_counts=True); k = c.argmax(); new[i] = v[k] if c[k] >= 3 or (c[k] == 2 and len(N) == 3) else pid[i]
        pid = new
    return pid
def unwrap(parts, scale, margin=.004, face=None):
    """One 0..1 atlas for all parts. scale: name -> texel density factor. Returns per part (F,4,2)."""
    v, f, pid, own = [], [], [], []; o = 0; top_ = 0
    for i, p in enumerate(parts): v.append(p.v0); f.append(p.f + o); pid.append(p.pid + top_); own += [i] * len(p.f); o += len(p.v0); top_ += int(p.pid.max()) + 1
    v, f, pid, own = np.concatenate(v), np.concatenate(f), np.concatenate(pid), np.array(own); ob = make('u', v, f); me = ob.data; me.uv_layers.new(name='UVMap'); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    smart = np.isin(own, [i for i, p in enumerate(parts) if p.uv is None and p.pid.max() == 0]); bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    for e in bm.edges: e.seam = bool(len(e.link_faces) != 2 or pid[e.link_faces[0].index] != pid[e.link_faces[1].index])
    bm.to_mesh(me); bm.free(); sel = lambda m: (bpy.ops.object.mode_set(mode='OBJECT'), me.polygons.foreach_set('select', m), me.update(), bpy.ops.object.mode_set(mode='EDIT'))
    bpy.context.scene.tool_settings.mesh_select_mode = (False, False, True)
    if (~smart).any(): sel(~smart); bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=.001)
    if smart.any(): sel(smart); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.001)
    bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT'); u = np.empty(len(me.loops) * 2, 'f'); me.uv_layers[0].data.foreach_get('uv', u); u = u.reshape(-1, 2); lp = np.repeat(own, [len(q.vertices) for q in me.polygons]); lface = np.repeat(np.arange(len(f)), [len(q.vertices) for q in me.polygons])
    k = np.array([scale.get(p.name, scale.get(p.name.rstrip('LR'), 1.)) for p in parts])[lp]
    if face is not None: k = k * face[lface]
    u = u * k[:, None]; me.uv_layers[0].data.foreach_set('uv', u.astype('f').ravel()); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=margin, margin_method='FRACTION', rotate=True, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
    me.uv_layers[0].data.foreach_get('uv', (w := np.empty(len(me.loops) * 2, 'f'))); w = w.reshape(-1, 2); out = np.zeros((len(f), 4, 2)); ls = np.array([q.loop_start for q in me.polygons]); lt = np.array([q.loop_total for q in me.polygons]); vi = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', vi)
    for c in range(4): out[:, c] = w[ls + np.minimum(c, lt - 1)]
    bpy.data.objects.remove(ob); r = []; a = 0
    for p in parts: r.append(out[a:a + len(p.f)]); a += len(p.f)
    return r
def raster(uv, size):
    """uv: (T,3,2) triangles -> (H,W) triangle index (-1 empty) and barycentric (H,W,3). Row 0 = v 0."""
    I = np.full((size, size), -1, np.int32); Bc = np.zeros((size, size, 3), 'f'); P = uv * size - .5; lo = np.clip(np.floor(P.min(1)).astype(int), 0, size - 1); hi = np.clip(np.ceil(P.max(1)).astype(int), 0, size - 1)
    a, b, c = P[:, 0], P[:, 1], P[:, 2]; d = (b[:, 1] - c[:, 1]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 1] - c[:, 1])
    for t in np.flatnonzero(np.abs(d) > 1e-9):
        x = np.arange(lo[t, 0], hi[t, 0] + 1); y = np.arange(lo[t, 1], hi[t, 1] + 1)[:, None]; w0 = ((b[t, 1] - c[t, 1]) * (x - c[t, 0]) + (c[t, 0] - b[t, 0]) * (y - c[t, 1])) / d[t]; w1 = ((c[t, 1] - a[t, 1]) * (x - c[t, 0]) + (a[t, 0] - c[t, 0]) * (y - c[t, 1])) / d[t]; w2 = 1 - w0 - w1; m = (w0 >= -.02) & (w1 >= -.02) & (w2 >= -.02)
        if m.any(): sl = np.s_[lo[t, 1]:hi[t, 1] + 1, lo[t, 0]:hi[t, 0] + 1]; I[sl][m] = t; Bc[sl][m] = np.stack([w0, w1, w2], -1)[m]
    return I, Bc
def spread(img, mask, n=12):
    """Bleeds colour outside the islands so mip levels stay clean."""
    img = img.copy(); m = mask.copy()
    for _ in range(n):
        s = np.zeros_like(img); c = np.zeros(m.shape, 'f')
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)): r = np.roll(m, (dy, dx), (0, 1)); s += np.roll(img, (dy, dx), (0, 1)) * r[..., None]; c += r
        k = (c > 0) & ~m; img[k] = s[k] / c[k][:, None]; m |= k
    return img
def tangents(v, f, uv):
    """MikkTSpace per corner, as Unity computes it: tangent (F,4,3), sign, and the corner normals."""
    ob = make('t', v, f, uv=uv); me = ob.data; me.calc_tangents(); L = len(me.loops); t, s = np.empty(L * 3, 'f'), np.empty(L, 'f'); me.loops.foreach_get('tangent', t); me.loops.foreach_get('bitangent_sign', s); ls = np.array([q.loop_start for q in me.polygons]); lt = np.array([q.loop_total for q in me.polygons]); ix = ls[:, None] + np.minimum(np.arange(4), lt[:, None] - 1); bpy.data.objects.remove(ob); return t.reshape(-1, 3)[ix], s[ix]
class Atlas:
    """Texture space of a list of parts."""
    def __init__(s, parts, size, scale, face=None):
        s.parts, s.size = parts, size; s.uv = unwrap(parts, scale, 4 / size, face); Q = np.concatenate(s.uv); s.own = np.repeat(np.arange(len(parts)), [len(p.f) for p in parts]); tri = np.concatenate([Q[:, [0, 1, 2]], Q[:, [0, 2, 3]]]); s.I, s.B = raster(tri, size); F = len(Q); s.mask = s.I >= 0; i = s.I[s.mask]; s.face = i % F; s.cor = np.array([[0, 1, 2], [0, 2, 3]])[i // F]; s.w = s.B[s.mask]; s.part = s.own[s.face]
        off = np.r_[0, np.cumsum([len(p.v0) for p in parts])]; s.F = np.concatenate([p.f + off[k] for k, p in enumerate(parts)]); s.ti = s.F[s.face[:, None], s.cor]; print(f'atlas {size}: {s.mask.mean() * 100:.0f}% used, {F * 2} tris')
    def vert(s, name): a = np.concatenate([getattr(p, name) for p in s.parts]); return (a[s.ti] * s.w[..., None]).sum(1)
    def corner(s, a): return (np.concatenate(a)[s.face[:, None], s.cor] * s.w[..., None]).sum(1)
    def image(s, x, bg=0., pad=12): x = np.asarray(x, 'f'); x = x[:, None] if x.ndim == 1 else x; r = np.full((s.size, s.size, x.shape[1]), bg, 'f'); r[s.mask] = x; return spread(r, s.mask, pad)
def save(img, path, srgb=True):
    h, w = img.shape[:2]; c = img.shape[2]; a = np.ones((h, w, 4), 'f'); a[..., :c] = np.clip(img, 0, 1); im = bpy.data.images.new('x', w, h, alpha=c == 4); im.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(a.ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
def bake_ao(objs, targets, dist=.12, samples=48, kind='AO'):
    """Cycles ambient occlusion for objects with UVs; targets: object -> size. Returns object -> (H,W)."""
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.world = sc.world or bpy.data.worlds.new('w'); sc.world.light_settings.distance = dist; sc.cycles.use_denoising = False; out = {}
    sc.cycles.device = 'CPU'            # the GPU way compiles its kernels for many minutes first
    for o, size in targets.items():
        im = bpy.data.images.new('ao', size, size, float_buffer=True); m = bpy.data.materials.new('b'); m.use_nodes = True; n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n; keep = list(o.data.materials); o.data.materials.clear(); o.data.materials.append(m); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.bake(type=kind, margin=4); a = np.empty(size * size * 4, 'f'); im.pixels.foreach_get(a); out[o.name] = a.reshape(size, size, 4)[..., 0]; o.data.materials.clear(); [o.data.materials.append(k) for k in keep]; bpy.data.images.remove(im)
    return out
