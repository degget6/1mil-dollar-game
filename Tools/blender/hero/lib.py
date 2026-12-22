"""Hero toolbox: numpy meshes, smooth space warps, garment cutting, UV rasteriser, quick clothed previews.
Blender space: Z up, she faces -Y, her left is +X. Metres."""
import bpy, bmesh, math, os, sys
import numpy as np
sys.dont_write_bytecode = True
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
WORK = os.environ.get('HERO_WORK') or os.path.join(ROOT, 'Logs/hero'); os.makedirs(WORK, exist_ok=True)   # caches and previews
V = lambda *a: np.array(a, float)
def hexc(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def lin(c): c = np.asarray(c, float); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def mix(a, b, t): return a + (b - a) * t
def ss(a, b, x): t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def ga(x, s): return np.exp(-.5 * (np.asarray(x, float) / s) ** 2)
def unit(v): v = np.asarray(v, float); return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
def blob(p, c, r): return ga(np.linalg.norm((p - np.asarray(c)) / np.asarray(r), axis=1), 1.)
def curve(keys, x):
    """Monotone cubic through (x, y...) rows; flat outside."""
    k = np.array(sorted(keys), float); X, Y = k[:, 0], k[:, 1:]; x = np.clip(np.asarray(x, float), X[0], X[-1]); h = np.diff(X)[:, None]; s = np.diff(Y, axis=0) / h; d = np.zeros_like(Y)
    if len(X) > 2:
        w1, w2 = 2 * h[1:] + h[:-1], h[1:] + 2 * h[:-1]; ok = s[:-1] * s[1:] > 0
        with np.errstate(all='ignore'): d[1:-1] = np.where(ok, (w1 + w2) / (w1 / s[:-1] + w2 / s[1:]), 0)
    d[0], d[-1] = s[0], s[-1]; i = np.clip(np.searchsorted(X, x, 'right') - 1, 0, len(X) - 2); u = ((x - X[i]) / h[i, 0])[..., None]; hh = h[i]
    r = (1 + 2 * u) * (1 - u) ** 2 * Y[i] + u * (1 - u) ** 2 * hh * d[i] + u * u * (3 - 2 * u) * Y[i + 1] + u * u * (u - 1) * hh * d[i + 1]
    return r[..., 0] if Y.shape[1] == 1 else r
def spline(P, n):
    """n points evenly along a Catmull-Rom curve through P."""
    P = np.asarray(P, float); Q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); out = []
    for i in range(1, len(Q) - 2):
        t = np.linspace(0, 1, 24, endpoint=i == len(Q) - 3)[:, None]; a, b, c, d = Q[i - 1:i + 3]
        out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    C = np.concatenate(out); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; s = np.linspace(0, L[-1], n)
    return np.stack([np.interp(s, L, C[:, k]) for k in range(P.shape[1])], 1)
def noise(p, seed=0):
    """Smooth value noise, about -1..1, p: (N,3) in cells."""
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f); r = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                q = i + (a, b, c); h = (q[:, 0] * 73856093 ^ q[:, 1] * 19349663 ^ q[:, 2] * 83492791 ^ (seed * 2654435)) & 0x7fffffff; h = (h * 1103515245 + 12345) & 0x7fffffff; h = (h ^ (h >> 13)) * 1274126177 & 0x7fffffff
                r = r + (h / 0x3fffffff - 1) * (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
    return r

# ---------------------------------------------------------------- meshes: v (N,3), f list of index tuples or (F,4)
def normals(v, f):
    f = np.asarray(f); n = np.zeros_like(v); c = np.cross(v[f[:, 2]] - v[f[:, 0]], v[f[:, -1]] - v[f[:, 1]]) if f.shape[1] == 4 else np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for k in range(f.shape[1]): np.add.at(n, f[:, k], c)
    return unit(n)
def sub(v, f, keep, *more):
    """Keep faces; returns compact v, f and the same for per-vertex arrays."""
    f = np.asarray(f)[keep]; u, i = np.unique(f, return_inverse=True); return (v[u], i.reshape(f.shape), *[m[u] for m in more])
def smooth(v, f, it, k=.5, w=1.0, pin=None):
    f = np.asarray(f); e = np.unique(np.sort(np.concatenate([f[:, [a, (a + 1) % f.shape[1]]] for a in range(f.shape[1])]), axis=1), axis=0); e = e[e[:, 0] != e[:, 1]]; d = np.zeros(len(v)); np.add.at(d, e[:, 0], 1); np.add.at(d, e[:, 1], 1); v = v.copy(); w = np.broadcast_to(np.asarray(w, float), len(v))[:, None] * k
    for _ in range(it):
        a = np.zeros_like(v); np.add.at(a, e[:, 0], v[e[:, 1]]); np.add.at(a, e[:, 1], v[e[:, 0]]); v += (a / np.maximum(d, 1)[:, None] - v) * w
    return v
def tree(v, f): return BVHTree.FromPolygons(np.asarray(v).tolist(), [tuple(dict.fromkeys(q)) for q in np.asarray(f).tolist()])
def make(name, v, f, uv=None, col=None, mat=None, shade=True, sharp=None):
    """Blender object. uv/col: per face corner (F,4,k) or per vertex."""
    f = np.asarray(f); fl = [tuple(dict.fromkeys(q)) for q in f.tolist()]; me = bpy.data.meshes.new(name); me.from_pydata(np.asarray(v).tolist(), [], fl); vi = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', vi)
    def corner(a):
        a = np.asarray(a); 
        if a.ndim == 2: return a[vi]
        return np.concatenate([a[:, k] for k in range(4)], 1).reshape(-1, a.shape[2]) if all(len(q) == 4 for q in fl) else np.array([a[i, k] for i, q in enumerate(f.tolist()) for k in range(len(q)) if k == q.index(q[k])])
    if uv is not None: me.uv_layers.new(name='UVMap').data.foreach_set('uv', corner(uv).astype('f').ravel())
    if col is not None: c = corner(col); at = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); at.data.foreach_set('color', np.c_[lin(c[:, :3]), np.ones(len(c)) if c.shape[1] < 4 else c[:, 3]].astype('f').ravel())
    if shade: me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    if sharp: me.set_sharp_from_angle(angle=math.radians(sharp))
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    if mat: me.materials.append(mat)
    return o
def grid(P, wrap=False):
    """(m,n,3) points -> v, f, uv per vertex (v along the rows)."""
    m, n = P.shape[:2]; j, i = np.mgrid[0:m - 1, 0:n if wrap else n - 1]; k = (i + 1) % n; f = np.stack([j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i], -1).reshape(-1, 4)
    uv = np.stack(np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, m)), -1).reshape(-1, 2); return P.reshape(-1, 3), f, uv
def frames(C, up=(0, 0, 1)):
    """Rotation-minimising frames along a polyline: tangent, side, normal."""
    T = unit(np.gradient(C, axis=0)); S = np.zeros_like(C); a = np.cross(T[0], up); a = a if np.linalg.norm(a) > 1e-3 else np.cross(T[0], (1, 0, 0)); S[0] = unit(a)
    for i in range(1, len(C)): s = S[i - 1] - T[i] * (S[i - 1] @ T[i]); S[i] = unit(s)
    return T, S, np.cross(S, T)
def tube(C, r, n=8, caps=True, flat=None, ref=(0, 0, 1), side=None):
    """Tube along C; r: number, one per point, a (side, normal) pair or (len,2). flat: superellipse exponent."""
    C = np.asarray(C, float); T, S, N = frames(C, ref)
    if side is not None: S = np.broadcast_to(np.asarray(side, float), C.shape); S = unit(S - T * (S * T).sum(1, keepdims=True)); N = np.cross(S, T)
    r = np.asarray(r, float); r = np.broadcast_to(r if r.ndim == 2 or r.shape == (2,) else r.reshape(-1, 1), (len(C), 2)); a = np.linspace(0, 2 * np.pi, n, endpoint=False) + np.pi / n; c, s = np.cos(a), np.sin(a)
    if flat: c, s = np.sign(c) * np.abs(c) ** (2 / flat), np.sign(s) * np.abs(s) ** (2 / flat)
    P = C[:, None] + S[:, None] * (c[None, :, None] * r[:, 0, None, None]) + N[:, None] * (s[None, :, None] * r[:, 1, None, None]); v, f, uv = grid(P, True)
    if caps:
        k = len(v); v = np.vstack([v, C[0], C[-1]]); m = (len(C) - 1) * n; i = np.arange(n); j = (i + 1) % n; f = np.vstack([f, np.c_[np.full(n, k), j, i, i], np.c_[np.full(n, k + 1), m + i, m + j, m + j]]); uv = np.vstack([uv, (.5, 0), (.5, 1)])
    return v, f, uv
def join(*parts):
    """[(v, f, ...per-vertex)] -> one."""
    o = 0; fs = []; 
    for p in parts: fs.append(np.asarray(p[1]) + o); o += len(p[0])
    return (np.concatenate([p[0] for p in parts]), np.concatenate(fs), *[np.concatenate([p[k] for p in parts]) for k in range(2, len(parts[0]))])
def cut(v, f, s, *more, pid=None):
    """Keep where the per-vertex field s > 0, with a clean edge exactly along s = 0. pid: per-face labels, returned last."""
    s = np.asarray(s, float).copy(); s[np.abs(s) < 1e-7] = 1e-7; v = list(map(np.asarray, v)); more = [list(m) for m in more]; new = {}; out = []; par = []
    def mid(a, b):
        k = (min(a, b), max(a, b))
        if k not in new:
            t = s[a] / (s[a] - s[b]); new[k] = len(v); v.append(v[a] + (v[b] - v[a]) * t)
            for m in more: m.append(m[a] + (m[b] - m[a]) * t)
        return new[k]
    for fi, q in enumerate(np.asarray(f).tolist()):
        q = list(dict.fromkeys(q)); g = [s[i] > 0 for i in q]
        if all(g): out.append(q + [q[-1]] * (4 - len(q))); par.append(fi); continue
        if not any(g): continue
        r = []
        for a, b, ga_, gb in zip(q, q[1:] + q[:1], g, g[1:] + g[:1]):
            if ga_: r.append(a)
            if ga_ != gb: r.append(mid(a, b))
        if len(r) == 5: out += [[r[0], r[1], r[2], r[3]], [r[0], r[3], r[4], r[4]]]; par += [fi, fi]
        elif len(r) >= 3: out.append(r[:4] + [r[-1]] * (4 - len(r))); par.append(fi)
    r = sub(np.array(v), np.array(out), slice(None), *[np.array(m) for m in more]); return r if pid is None else (*r, np.asarray(pid)[par])
def border(f):
    """Open edges as ordered loops of vertex indices."""
    cnt = {}
    for q in np.asarray(f).tolist():
        q = list(dict.fromkeys(q))
        for a, b in zip(q, q[1:] + q[:1]): cnt[(a, b)] = 1
    nx = {a: b for (a, b) in cnt if (b, a) not in cnt}; loops = []
    while nx:
        a = next(iter(nx)); L = [a]; b = nx.pop(a)
        while b != a and b in nx: L.append(b); b = nx.pop(b)
        loops.append(L if b == a else L + [b])
    return sorted(loops, key=len, reverse=True)

# ---------------------------------------------------------------- previews
def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def stage(warm=1., world=(.16, .15, .24), size=(900, 1100)):
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE'; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (*world, 1); sc.render.resolution_x, sc.render.resolution_y = size
    sc.view_settings.view_transform = 'Standard'; sc.eevee.taa_render_samples = 32; sc.render.film_transparent = False
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; return cam
def lamp(at, to, e, c, s=.5):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.color = c; l.size = s; o = bpy.data.objects.new('l', l); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o); return o
def rig3(t, k=1.):
    """Warm key, warm rim, cool fill around the point t."""
    t = np.array(t); lamp(t + (-.7, -1.6, .75), t, 62 * k, (1, .87, .74), .8); lamp(t + (1.2, 1.0, .7), t, 60 * k, (1, .70, .42), .5); lamp(t + (1.5, -.9, .1), t, 13 * k, (.55, .66, 1), 1.); lamp(t + (-1.2, 1.1, .5), t, 32 * k, (.6, .7, 1), .5)
def shot(cam, path, at, dist, yaw=0, pitch=0, lens=85):
    a, b = math.radians(yaw), math.radians(pitch); at = Vector(at); cam.data.lens = lens; cam.location = at + Vector((math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b))) * dist; cam.rotation_euler = (at - cam.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.render.filepath = path; bpy.ops.render.render(write_still=True)
def pbr(name, col=None, rough=.5, metal=0., sss=0., coat=0., vcol=False, img=None, aniso=0., alpha=None, cull=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; b.inputs['Coat Weight'].default_value = coat; b.inputs['Coat Roughness'].default_value = .05; b.inputs['Anisotropic'].default_value = aniso
    if sss: b.inputs['Subsurface Weight'].default_value = sss; b.inputs['Subsurface Radius'].default_value = (1, .35, .2); b.inputs['Subsurface Scale'].default_value = .008
    if col is not None: b.inputs['Base Color'].default_value = (*lin(hexc(col)), 1)
    if vcol: a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; nt.links.new(a.outputs[0], b.inputs['Base Color'])
    if alpha is not None: b.inputs['Alpha'].default_value = alpha; m.surface_render_method = 'BLENDED'
    m.use_backface_culling = cull; return m
def sheet(paths, out, cols=0):
    """Side by side picture of same-height files."""
    a = []
    for p in paths: im = bpy.data.images.load(p); w, h = im.size; x = np.empty(w * h * 4, 'f'); im.pixels.foreach_get(x); a.append(x.reshape(h, w, 4)); bpy.data.images.remove(im)
    cols = cols or len(a); rows = [a[i:i + cols] for i in range(0, len(a), cols)]; H = [min(x.shape[0] for x in r) for r in rows]; R = [np.concatenate([x[:h] for x in r], 1) for r, h in zip(rows, H)]; W = max(r.shape[1] for r in R)
    R = [np.pad(r, ((0, 0), (0, W - r.shape[1]), (0, 0))) for r in R]; x = np.concatenate(R[::-1], 0); im = bpy.data.images.new('s', W, x.shape[0]); im.pixels.foreach_set(x.astype('f').ravel()); im.filepath_raw = out; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
