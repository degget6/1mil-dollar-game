"""Shared helpers: lofted meshes, vertex paint, chain weights, IK posing, FBX export, previews.
Blender space: Z up, character faces -Y, her/his left is +X (becomes Unity +Z forward, +Y up)."""
import bpy, math, os, random
import numpy as np
from mathutils import Vector, Matrix, Quaternion, Euler
from mathutils.bvhtree import BVHTree

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
ASSETS = os.environ.get('CHAR_ASSETS') or os.path.join(ROOT, 'Assets/Art/Characters')   # CHAR_* variables: work outside the project
OUT = os.environ.get('CHAR_OUT') or os.path.join(ROOT, 'Logs/shots/characters/staging')   # verify.py copies files that pass into ASSETS
os.makedirs(OUT, exist_ok=True)
SHOTS = os.environ.get('CHAR_SHOTS') or os.path.join(ROOT, 'Logs/shots/characters')
FPS = 30
MATTE, GLOSS, GLOW = 1.0, 0.5, 0.0
V = lambda *a: np.array(a, float)

def hexc(h):
    h = h.lstrip('#'); return np.array([int(h[i:i+2], 16) / 255 for i in (0, 2, 4)])
def mix(a, b, t): return a + (b - a) * t
def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def gauss(x, s): return np.exp(-0.5 * (np.asarray(x) / s) ** 2)
def norm(v):
    v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-9)

def interp(keys, t, periodic=False):
    """Monotone cubic (PCHIP) through rows (t, v1, v2, ...); periodic = Catmull-Rom loop."""
    k = np.array(keys, float); order = np.argsort(k[:, 0]); k = k[order]
    x, y = k[:, 0], k[:, 1:]; t = np.atleast_1d(np.asarray(t, float))
    if periodic:  # the last key must equal the first one, one period later
        P = x[-1] - x[0]; t = x[0] + np.mod(t - x[0], P)
        d = np.zeros_like(y); n = len(x) - 1
        for i in range(n):
            a = (i - 1) % n; h = (x[i] - x[a]) % P or P; h2 = x[i + 1] - x[i]
            d[i] = (y[i + 1] - y[a]) / (h + h2)
        d[n] = d[0]
    else:
        h = np.diff(x)[:, None]; s = np.diff(y, axis=0) / h; d = np.zeros_like(y)
        if len(x) > 2:
            w1 = 2 * h[1:] + h[:-1]; w2 = h[1:] + 2 * h[:-1]; ok = s[:-1] * s[1:] > 0
            with np.errstate(divide='ignore', invalid='ignore'):
                m = (w1 + w2) / (w1 / s[:-1] + w2 / s[1:])
            d[1:-1] = np.where(ok, m, 0)
            d[0], d[-1] = s[0], s[-1]
        else: d[:] = s[0]
    i = np.clip(np.searchsorted(x, t, 'right') - 1, 0, len(x) - 2)
    h = (x[i + 1] - x[i])[:, None]; u = np.clip((t - x[i])[:, None] / h, 0, 1)
    return ((1 + 2 * u) * (1 - u) ** 2 * y[i] + u * (1 - u) ** 2 * h * d[i]
            + u * u * (3 - 2 * u) * y[i + 1] + u * u * (u - 1) * h * d[i + 1])

# ------------------------------------------------------------------ geometry
class Part:
    def __init__(s, v, f, z, closed=True):
        s.v = np.asarray(v, float); s.f = [tuple(q) for q in f]
        s.z = [z] * len(s.f) if isinstance(z, str) else list(z)
        s.closed = closed; s.w = None; s.color = None; s.ao = 1.0
    def weight(s, w): s.w = w; return s
    def paint(s, fn): s.color = fn; return s      # fn(points, normals, rgb) -> rgb
    def move(s, d): s.v = s.v + np.asarray(d, float); return s
    def xf(s, M):
        M = np.array(M); s.v = s.v @ M[:3, :3].T + (M[:3, 3] if M.shape[0] == 4 else 0); return s
    def mirrored(s, w=None):
        p = Part(s.v * V(-1, 1, 1), [q[::-1] for q in s.f], s.z, s.closed)
        p.w = w if w is not None else s.w; p.color = s.color; p.ao = s.ao; return p

def grid(P, zone, wrap=True, caps=(True, True), closed=True):
    P = np.asarray(P, float); m, n = P.shape[:2]; v = [tuple(p) for p in P.reshape(-1, 3)]; f = []; z = []
    zf = zone if callable(zone) else (lambda j, i: zone)
    for j in range(m - 1):
        for i in range(n if wrap else n - 1):
            k = (i + 1) % n; f.append((j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i)); z.append(zf(j, i))
    for end, j in ((0, 0), (1, m - 1)):
        if caps[end]:
            c = len(v); v.append(tuple(P[j].mean(0)))
            for i in range(n if wrap else n - 1):
                k = (i + 1) % n; q = (c, j * n + k, j * n + i)
                f.append(q if end == 0 else q[::-1]); z.append(zf(0 if end == 0 else m - 2, i))
    return Part(v, f, z, closed)

def tube(keys, n, m, zone, side=(1, 0, 0), exp=2.0, round_=(0.6, 0.6), deform=None, phase=0.0):
    """Loft along a path. keys: (x,y,z, r_side, r_other). round_: end-cap bulge as a fraction of radius (0 = flat)."""
    k = np.array(keys, float); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(k[:, :3], axis=0), axis=1))]; L /= L[-1]
    t = np.linspace(0, 1, m) if np.isscalar(m) else np.asarray(m, float)
    q = interp(np.c_[L, k], t); eps = 1e-3
    T = interp(np.c_[L, k], np.clip(t + eps, 0, 1))[:, :3] - interp(np.c_[L, k], np.clip(t - eps, 0, 1))[:, :3]
    rings = []; th = np.linspace(0, 2 * np.pi, n, endpoint=False) + phase
    c, s_ = np.cos(th), np.sin(th)
    c, s_ = np.sign(c) * np.abs(c) ** (2 / exp), np.sign(s_) * np.abs(s_) ** (2 / exp)
    X0 = np.asarray(side, float)
    def ring(ct, tv, rx, ry):
        nonlocal X0
        tv = norm(tv); X = norm(X0 - tv * (X0 @ tv)); Y = np.cross(tv, X); X0 = X
        return ct + np.outer(c, X) * rx + np.outer(s_, Y) * ry
    for j in range(len(t)):
        ct, rx, ry = q[j, :3], q[j, 3], q[j, 4]; r = min(rx, ry)
        if j == 0 and round_[0] > 0:
            for a in (0.92, 0.6): rings.append(ring(ct - norm(T[0]) * r * round_[0] * a, T[0], rx * math.sqrt(1 - a * a) , ry * math.sqrt(1 - a * a)))
        rings.append(ring(ct, T[j], rx, ry))
        if j == len(t) - 1 and round_[1] > 0:
            for a in (0.6, 0.92): rings.append(ring(ct + norm(T[j]) * r * round_[1] * a, T[j], rx * math.sqrt(1 - a * a), ry * math.sqrt(1 - a * a)))
    P = np.array(rings)
    if deform is not None: P = deform(P)
    return grid(P, zone)

def vnormals(v, f):
    n = np.zeros_like(v)
    for q in f:
        p = v[list(q)]; c = np.cross(p[1] - p[0], p[2] - p[0])
        if len(q) == 4: c = c + np.cross(p[2] - p[0], p[3] - p[0])
        for i in q: n[i] += c
    return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]

def thicken(part, t, rim=None, inner=None, keep=None):
    """Closed sheet from an open one: inner copy at distance t plus a rim.
    keep(face index) -> False drops inner faces nobody can see (the rim still turns inwards)."""
    if np.ndim(t) == 0 and t < 0: t = -t; part = Part(part.v, [q[::-1] for q in part.f], part.z)   # negative: the sheet was wound inwards
    v, f = part.v, part.f; n = vnormals(v, f); N = len(v); cnt = {}
    for q, z in zip(f, part.z):
        for a, b in zip(q, q[1:] + q[:1]): cnt[(a, b)] = z
    nf = list(f); nz = list(part.z)
    for k, (q, z) in enumerate(zip(f, part.z)):
        if keep is None or keep(k): nf.append(tuple(i + N for i in q[::-1])); nz.append(inner or z)
    for (a, b), z in cnt.items():
        if (b, a) not in cnt: nf.append((b, a, a + N, b + N)); nz.append(rim or z)
    tt = np.asarray(t)[:, None] if np.ndim(t) else t
    return clean(Part(np.r_[v, v - n * tt], nf, nz, keep is None))

def clean(p):
    used = sorted({i for q in p.f for i in q}); m = {a: b for b, a in enumerate(used)}
    p.v = p.v[used]; p.f = [tuple(m[i] for i in q) for q in p.f]; return p

def merge(parts, zone=None):
    v = []; f = []; z = []; o = 0
    for p in parts:
        v.append(p.v); f += [tuple(i + o for i in q) for q in p.f]; z += p.z; o += len(p.v)
    return Part(np.concatenate(v), f, [zone] * len(f) if zone else z)

def box(c, size, zone, R=None, bevel=0.0, taper=1.0):
    """Bevelled box: 3 stacked rounded-rect rings each side. size = full extents."""
    hx, hy, hz = np.array(size, float) / 2; b = bevel
    def r(z, s, k):
        x, y = (hx - s) * k, (hy - s) * k; c_ = min(b, x * .9, y * .9) if b else 0
        if not b: return [(-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)]
        return [(-x + c_, -y, z), (x - c_, -y, z), (x, -y + c_, z), (x, y - c_, z), (x - c_, y, z), (-x + c_, y, z), (-x, y - c_, z), (-x, -y + c_, z)]
    rows = [r(-hz, b, 1), r(-hz + b, 0, 1), r(hz - b, 0, taper), r(hz, b, taper)] if b else [r(-hz, 0, 1), r(hz, 0, taper)]
    p = grid(np.array(rows), zone)
    if R is not None: p.v = p.v @ np.array(R).T
    return p.move(c)

def ball(c, r, zone, n=10, m=6, R=None):
    r = np.broadcast_to(np.asarray(r, float), 3); rows = []
    for a in np.linspace(0, np.pi, m + 1)[1:-1]:
        th = np.linspace(0, 2 * np.pi, n, endpoint=False)
        rows.append(np.c_[np.sin(a) * np.cos(th) * r[0], np.sin(a) * np.sin(th) * r[1], np.full(n, -np.cos(a) * r[2])])
    p = grid(np.array(rows), zone)
    p.v[-2] = (0, 0, -r[2]); p.v[-1] = (0, 0, r[2])
    if R is not None: p.v = p.v @ np.array(R).T
    return p.move(c)

def bvh(p): return BVHTree.FromPolygons([tuple(x) for x in p.v], p.f)

def decal(surf, x0, x1, top, bot, nx, nz, zone, off=0.001, bulge=0.0, wrap_dir=(0, 1, 0), start=-1.0, frame=None):
    """Sheet between curves bot(x)..top(x), projected on surf (a BVH) along +Y. Faces the viewer in front (-Y)."""
    P = np.zeros((nz, nx, 3)); d = Vector(wrap_dir)
    for i, x in enumerate(np.linspace(x0, x1, nx)):
        a, b = bot(x), top(x)
        for j, u in enumerate(np.linspace(0, 1, nz)):
            z = mix(a, b, u); o = Vector((x, start * d.y, z)); hit, nn, _, _ = surf.ray_cast(o, d)
            if hit is None: hit = Vector((x, 0, z)); nn = Vector((0, -1, 0))
            if nn.dot(d) > 0: nn = -nn
            e = off + bulge * math.sin(math.pi * u) * math.sin(math.pi * min(max((x - x0) / (x1 - x0), 0.04), .96)) ** .5
            P[j, i] = hit + nn * e
    p = grid(P, zone, wrap=False, caps=(False, False), closed=False)
    n = vnormals(p.v, p.f)
    if n.sum(0) @ V(*wrap_dir) > 0: p.f = [q[::-1] for q in p.f]
    return p

def remesh(part, voxel, tris, smooth_it=6, zone=None):
    me = bpy.data.meshes.new('t'); me.from_pydata([tuple(x) for x in part.v], [], part.f)
    ob = bpy.data.objects.new('t', me); bpy.context.collection.objects.link(ob)
    m = ob.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel
    s = ob.modifiers.new('s', 'SMOOTH'); s.iterations = smooth_it; s.factor = 0.5
    me2 = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    me2.calc_loop_triangles(); cnt = len(me2.loop_triangles); ob.modifiers.clear(); ob.data = me2
    d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, tris / cnt)
    me3 = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    p = Part([tuple(v.co) for v in me3.vertices], [tuple(q.vertices) for q in me3.polygons], zone or part.z[0])
    bpy.data.objects.remove(ob); return p

# ------------------------------------------------------------------ weights
def rigid(b): return lambda p: {b: 1.0}
def chain(base, joints):
    """joints: (point, direction, radius, bone): beyond the plane through the joint the vertex belongs to `bone`."""
    def f(p):
        w = {base: 1.0}; last = base
        for j, d, r, b in joints:
            s = float(sstep(-r, r, (p - np.asarray(j)) @ norm(d))); w[b] = w[last] * s; w[last] *= 1 - s; last = b
        return w
    return f

# ------------------------------------------------------------------ mesh object with paint
def build(name, parts, palette, rig, ao=0.55, ao_dist=0.22, sharp=62, post=None, seed=1):
    """Joins parts to one skinned object. palette: zone -> (hex, surface code)."""
    v = []; f = []; z = []; wts = []; own = []; o = 0
    import bmesh
    for k, p in enumerate(parts):
        if p.closed:
            bm = bmesh.new(); vs = [bm.verts.new(x) for x in p.v]; bm.verts.index_update(); keep = []; fl = []
            for q, zz in zip(p.f, p.z):
                try: fl.append(bm.faces.new([vs[i] for i in q])); keep.append(zz)
                except ValueError: pass
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            p.f = [tuple(a.index for a in q.verts) for q in fl]; p.z = keep; bm.free()
        wf = p.w or rigid('Hips')
        v.append(p.v); f += [tuple(i + o for i in q) for q in p.f]; z += p.z; wts += [wf(x) for x in p.v]
        own += [k] * len(p.f); o += len(p.v)
    v = np.concatenate(v); nrm = vnormals(v, f)
    # ambient occlusion baked per vertex
    tree = BVHTree.FromPolygons([tuple(x) for x in v], f); rnd = np.random.RandomState(seed)
    d = rnd.normal(size=(28, 3)); d /= np.linalg.norm(d, axis=1)[:, None]; occ = np.ones(len(v))
    for i in range(len(v)):
        n = nrm[i]; org = Vector(v[i] + n * 0.004); s = 0; tot = 0
        for q in d:
            c = q @ n
            if c < 0: q = -q; c = -c
            tot += c; h = tree.ray_cast(org, Vector(q + n * .15), ao_dist)
            if h[0] is not None: s += c * (1 - h[3] / ao_dist)
        occ[i] = 1 - s / max(tot, 1e-6)
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(x) for x in v], [], f); me.update()
    fz = np.array(z); fo = np.array(own); lv = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', lv)
    lf = np.repeat(np.arange(len(f)), [len(q) for q in f]); col = np.ones((len(lv), 4))
    for zone in set(z):
        sel = fz[lf] == zone; h, a = palette[zone]; rgb = np.tile(hexc(h), (sel.sum(), 1)); col[sel, 3] = a
        col[sel, :3] = rgb
    for k, p in enumerate(parts):
        if p.color is not None:
            for zone in set(p.z):
                sel = (fo[lf] == k) & (fz[lf] == zone); i = lv[sel]
                r = p.color(zone, v[i], nrm[i], col[sel, :3])
                if r is not None: col[sel, :3] = r
    H = v[:, 2].max(); vary = 0.5 + .5 * np.sin(v[lv, 0] * 31 + 1.7 * np.sin(v[lv, 2] * 23)) * np.sin(v[lv, 2] * 17 + v[lv, 1] * 29)
    g = mix(0.80, 1.06, sstep(0, H * .75, v[lv, 2])) * mix(.96, 1.03, vary)
    k = np.clip(1 - (1 - occ[lv]) * ao * 1.6 * np.array([p.ao for p in parts])[fo[lf]], .32, 1); up = nrm[lv, 2] * .06
    lit = col[:, 3] > .01; tint = np.array([.92, .86, 1.12]) # shadows lean violet
    c = col[:, :3] * (g + up)[:, None]; c = c * (k[:, None] ** (2 - tint)) 
    col[lit, :3] = np.clip(c, 0, 1)[lit]
    if post: col = post(v[lv], nrm[lv], fz[lf], col)
    at = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); at.data.foreach_set('color_srgb', np.clip(col, 0, 1).astype('f').ravel())
    me.color_attributes.active_color = at
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(sharp))
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
    gs = {b: ob.vertex_groups.new(name=b) for b in sorted({b for w in wts for b in w})}
    for i, w in enumerate(wts):
        w = sorted(((a, b) for b, a in w.items() if a > .004), reverse=True)[:4]; t = sum(a for a, _ in w)
        for a, b in w: gs[b].add([i], a / t, 'REPLACE')
    ob.parent = rig.ob; m = ob.modifiers.new('Armature', 'ARMATURE'); m.object = rig.ob
    me.materials.append(toon_mat()); me.calc_loop_triangles()
    if os.environ.get('PARTS'): print([(p.z[0], sum(len(q) - 2 for q in p.f)) for p in parts])
    print(f'{name}: {len(me.loop_triangles)} tris')
    return ob

# ------------------------------------------------------------------ rig, posing, IK
R3 = lambda x=0, y=0, z=0: np.array(Euler([math.radians(a) for a in (x, y, z)], 'XYZ').to_matrix())
def frame(a, b):
    a = norm(a); b = norm(b - a * (a @ b)); return np.c_[a, b, np.cross(a, b)]

class Rig:
    def __init__(s, bones):
        """bones: name -> (head, tail, parent)"""
        s.b = {k: (V(*h), V(*t), p) for k, (h, t, p) in bones.items()}
        ad = bpy.data.armatures.new('Rig'); s.ob = bpy.data.objects.new('Rig', ad); bpy.context.collection.objects.link(s.ob)
        bpy.context.view_layer.objects.active = s.ob; bpy.ops.object.mode_set(mode='EDIT')
        for k, (h, t, p) in s.b.items():
            e = ad.edit_bones.new(k); e.head = h; e.tail = t
            if p: e.parent = ad.edit_bones[p]
        bpy.ops.object.mode_set(mode='OBJECT')
        s.rest = {k: np.array(ad.bones[k].matrix_local.to_3x3()) for k in s.b}; s.order = list(s.b)
        for pb in s.ob.pose.bones: pb.rotation_mode = 'QUATERNION'
        s.clips = {}; s.bend = 55; s.wrist = 0; s.arm = None; s.scaled = {}   # bone -> usual scale; channel scale_<bone> shrinks what hangs on it (lights off, thrown blob)
    def solve(s, P):
        """P: dict of channels, see clip(). Returns bone -> (local rot 3x3 in armature axes, D world, head pos)."""
        D = {}; pos = {}; loc = {}
        def put(k, local=None, world=None):
            h, t, p = s.b[k]; Dp = D[p] if p else np.eye(3)
            pos[k] = pos[p] + Dp @ (h - s.b[p][0]) if p else h + P.get('hips', V(0, 0, 0))
            D[k] = world if world is not None else Dp @ (local if local is not None else np.eye(3)); loc[k] = Dp.T @ D[k]
        e = lambda k: R3(*P[k]) if k in P else None
        put('Hips', e('Hips'))
        for k in ('Spine', 'Chest', 'Neck', 'Head'): put(k, e(k))
        def ik(up, lo, end, tgt, pole):
            h, k, a = s.b[up][0], s.b[lo][0], s.b[end][0]; l1, l2 = np.linalg.norm(k - h), np.linalg.norm(a - k)
            put(up); o = pos[up]; d = tgt - o; L = min(max(np.linalg.norm(d), abs(l1 - l2) + 1e-3), (l1 + l2) * .999); d = norm(d)
            pv = norm(pole - d * (d @ pole)); ca = (l1 * l1 + L * L - l2 * l2) / (2 * l1 * L); sa = math.sqrt(max(0, 1 - ca * ca))
            knee = o + d * l1 * ca + pv * l1 * sa; ank = o + d * L
            def fr(a0, b0, c0, rp):  # rest/posed frames share the bend normal
                return frame(b0 - a0, rp)
            r0 = norm(np.cross(a - h, s.pole[lo])); r1 = norm(np.cross(ank - o, pv))
            put(up, world=frame(knee - o, r1) @ frame(k - h, r0).T); put(lo, world=frame(ank - knee, r1) @ frame(a - k, r0).T)
        for S, sg in (('L', 1), ('R', -1)):
            ft = P['foot_' + S]; tgt = V(*ft[:3]) + s.b['Foot_' + S][0]
            ik('UpperLeg_' + S, 'LowerLeg_' + S, 'Foot_' + S, tgt, D['Hips'] @ V(sg * P.get('knee_out', .12) , -1, 0))
            put('Foot_' + S, world=R3(ft[3], 0, ft[4]))
            hd = P.get('hand_' + S)
            if hd is None:
                put('UpperArm_' + S, e('UpperArm_' + S)); put('LowerArm_' + S, e('LowerArm_' + S)); put('Hand_' + S, e('Hand_' + S)); continue
            Dc = D['Chest']; c0 = s.b['Chest'][0]; tgt = pos['Chest'] + Dc @ (V(*hd[:3]) - c0)
            pole = V(*P['pole_' + S]) if 'pole_' + S in P else V(sg * .5, 1, -.35)
            ik('UpperArm_' + S, 'LowerArm_' + S, 'Hand_' + S, tgt, Dc @ pole)
            bl = P.get('blade_' + S)
            if bl is None: put('Hand_' + S, e('Hand_' + S))
            elif s.arm: s.hold(S, P, Dc, D, put)
            else:  # blade axis (thumb side) exact, knuckles follow the forearm
                d0, t0 = s.grip[S]; dr = D['LowerArm_' + S] @ norm(s.b['Hand_' + S][0] - s.b['LowerArm_' + S][0])
                if 'knuck_' + S in P: dr = dr + Dc @ V(*P['knuck_' + S])
                lo, D1 = 'LowerArm_' + S, D['LowerArm_' + S]; ax = norm(s.b['Hand_' + S][0] - s.b[lo][0])  # forearm axis at rest
                q = Matrix(D1.T @ (frame(Dc @ V(*bl), dr) @ frame(t0, d0).T)).to_quaternion(); q = q if q.w >= 0 else -q
                k = float(V(q.x, q.y, q.z) @ ax); tw = Quaternion((q.w, *(ax * k))).normalized(); sw = q @ tw.inverted()
                if sw.w < 0: sw.negate()
                a = 2 * math.acos(min(1, sw.w)); s.wrist = max(s.wrist, math.degrees(a)); lim = math.radians(s.bend)
                if a > lim: sw = Quaternion(sw.axis, lim)      # wrists do not fold further than this
                half = Quaternion(Vector(ax), 2 * math.atan2(k, q.w) * .6); D1 = D1 @ np.array(half.to_matrix()); put(lo, world=D1)
                put('Hand_' + S, world=D1 @ np.array((half.inverted() @ sw @ tw).to_matrix()))
        for k in s.order:
            if k not in D: put(k, e(k))
        return loc, D, pos
    def hold(s, S, P, Dc, D, put):
        """The heroine's hands: forearm twist, wrist flexion and deviation that bring the blade nearest to blade_S (and its edge to edge_S) without leaving what a living arm can do."""
        d, a, p, k0, lim = s.arm[S]; g = 1 if S == 'L' else -1; F = D['LowerArm_' + S]; b = F.T @ Dc @ norm(V(*P['blade_' + S])); t0 = s.grip[S][1]; ed = F.T @ Dc @ norm(V(*P['edge_' + S])) if 'edge_' + S in P else None
        lo, hi = np.radians(np.array([lim[k] for k in ('twist', 'flex', 'dev')], float) + (1, -1)).T; ro = lambda v: np.array(Matrix.Rotation(float(np.linalg.norm(v)), 3, Vector(v))) if np.linalg.norm(v) > 1e-9 else np.eye(3); fd, ad = np.cross(d, p), np.cross(d, a)
        R = lambda q: ro(d * q[0] * g) @ ro(fd * q[1] + ad * q[2]); W = np.array([.10, .16, .22])
        def res(q): M = R(q); r = [M @ t0 - b, W * q]; return np.concatenate(r + ([.45 * (M @ k0 - ed)] if ed is not None else []))
        best = None
        for st in (0, -.8, .8):
            q = np.array([st, 0, 0]); r = res(q)
            for _ in range(24):
                A = np.stack([(res(q + e) - r) / 1e-4 for e in np.eye(3) * 1e-4], 1); n = np.clip(q - np.linalg.solve(A.T @ A + np.eye(3) * .02, A.T @ r), lo, hi); rn = res(n)
                if rn @ rn >= r @ r - 1e-12: n = (q + n) / 2; rn = res(n)
                if rn @ rn >= r @ r - 1e-12: break
                q, r = n, rn
            if best is None or r @ r < best[0] - 1e-3: best = (r @ r, q)
        q = best[1]; s.wrist = max(s.wrist, math.degrees(math.acos(np.clip(R(q) @ t0 @ b, -1, 1)))); tw = lambda x: F @ ro(d * q[0] * g * x)      # wrist: how far the blade is from the wish
        put('LowerArm_' + S, world=tw(.2)); put('Hand_' + S, world=F @ R(q)); put('Twist_' + S, world=tw(.8))
    def clip(s, name, dur, fn, loop):
        """fn(t in 0..1) -> pose channels. Every frame is keyed; a loop repeats frame 0 at the end."""
        act = bpy.data.actions.new(name); act.use_fake_user = True
        ad = s.ob.animation_data_create(); ad.action = act; n = round(dur * FPS); prev = {}; s.wrist = 0
        for i in range(n + 1):
            loc, _, _ = s.solve(P := fn(0.0 if loop and i == n else i / n))
            for k, v in s.scaled.items(): pb = s.ob.pose.bones[k]; pb.scale = [max(.001, float(np.ravel(P.get('scale_' + k, v))[0]))] * 3; pb.keyframe_insert('scale', frame=i)
            for k in s.order:
                pb = s.ob.pose.bones[k]; r = s.rest[k]; q = Matrix(r.T @ loc[k] @ r).to_quaternion()
                if k in prev and prev[k].dot(q) < 0: q.negate()
                prev[k] = q; pb.rotation_quaternion = q; pb.keyframe_insert('rotation_quaternion', frame=i)
                if k == 'Hips': pb.location = r.T @ P.get('hips', V(0, 0, 0)); pb.keyframe_insert('location', frame=i)
        s.clips[name] = (act, n); print(f'  {name}: ' + ('blade misses its wish by' if s.arm else 'wrist asks for') + f' {s.wrist:.0f} deg')
    def ground(s, body, skip=('Hand_', 'LowerArm_', 'Twist_', 'Tail')):
        """Lift every frame that sinks; let the end of Death settle on the ground. Arms and weapons do not count, they are reported."""
        gi = {g.index for g in body.vertex_groups if g.name.startswith(skip)}; arm = np.array([any(g.group in gi and g.weight > .3 for g in v.groups) for v in body.data.vertices])
        for name, (act, n) in s.clips.items():
            off = []; low = []; pb = s.ob.pose.bones['Hips']
            for i in range(n + 1):
                s.show(name, i / n); e = body.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = e.to_mesh(); c = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', c); e.to_mesh_clear(); z = c[2::3]
                lo = z[~arm].min(); settle = float(sstep(.45, .7, i / n)) if name == 'Death' else 0; d = max(0, -lo) if lo < 0 else -lo * settle; off.append(d); low.append(z[arm].min() + d)
            for i, d in enumerate(off):
                s.show(name, i / n); pb.location = Vector(pb.location) + Vector(s.rest['Hips'].T @ V(0, 0, d)); pb.keyframe_insert('location', frame=i)
            print(f'  {name}: lifted {min(off):+.3f}..{max(off):+.3f}, lowest arm/weapon point {min(low):+.3f} at frame {int(np.argmin(low))}/{n}')
    def show(s, name, fr):
        act, n = s.clips[name]; s.ob.animation_data.action = act
        if not s.ob.animation_data.action_slot: s.ob.animation_data.action_slot = act.slots[0]
        bpy.context.scene.frame_set(int(round(fr * n)))
    def rest_pose(s):
        s.ob.animation_data.action = None
        for pb in s.ob.pose.bones: pb.matrix_basis = Matrix()
        bpy.context.view_layer.update()

def keyed(keys, periodic=False):
    """keys: list of (t, dict channel->tuple). Missing channels carry over. Returns fn(t)->pose."""
    full = []; cur = {}
    for t, d in keys: cur = {**cur, **d}; full.append((t, cur))
    names = list(full[-1][1])
    first = {}
    for t, d in reversed(full): first.update(d)
    tab = {c: [(t, *np.ravel(d.get(c, first[c]))) for t, d in full] for c in names}
    return lambda t: {c: interp(tab[c], t, periodic)[0] for c in names}

def world(rig, pose, **at):
    """Wishes in the world's axes -> channels in the chest's axes. at: hand_X = wrist point, blade_X / knuck_X / pole_X = directions."""
    _, D, pos = rig.solve({**{k: v for k, v in pose.items() if k in ('hips', 'Hips', 'Spine', 'Chest')}, 'hips': V(*pose.get('hips', (0, 0, 0))), 'foot_L': (0,) * 5, 'foot_R': (0,) * 5}); c = D['Chest'].T
    return {**pose, **{k: tuple(rig.b['Chest'][0] + c @ (V(*v) - pos['Chest'])) if k.startswith('hand') else tuple(c @ V(*v)) for k, v in at.items()}}

def blows(rig, M, s=1.0, wrap=lambda f: f, hold=(-.6, -.2, .75), tail=lambda k: {}, start={}, end={}, left=None, **more):
    """The two other attacks every boss has. Throw: the free left hand scoops something up, winds back and hurls it at .55 of the clip.
    Sweep: he winds up, throws both arms wide and leans into a full turn; the game itself turns him between .38 and .74, the blow lands at .62.
    s: size against the Mayor; hold: where the weapon points while he throws; tail(k): coat or cape at wind k = 0 .. 1; start, end, more: extra channels."""
    v = lambda x, y, z: (x * s, y * s, z * s); W0 = {**M, **start}
    def P(body, k, **at): return world(rig, {**body, **tail(k)}, **at)
    if left: Q = P; P = lambda body, k, **at: Q(body, k, blade_L=left, **at)   # something in the left hand is kept off the ground
    scoop = P(dict(hips=(0, -.10 * s, -.46 * s), Hips=(12, 0, 6), Spine=(16, 0, 6), Chest=(14, 0, 8), Neck=(-10, 0, 0), Head=(-12, 0, -6), foot_L=(.06, -.34, 0, 0, 12), foot_R=(-.06, .26, 0, 0, -14)), .1, hand_L=v(.62, -.95, 1.35), pole_L=(1, .4, .1), hand_R=v(-.95, .10, 1.95), pole_R=(-1, .6, 0), blade_R=hold)
    back = P(dict(hips=(0, .20 * s, -.12 * s), Hips=(-6, 0, 16), Spine=(-8, 0, 12), Chest=(-12, 0, 18), Neck=(4, 0, -16), Head=(4, 0, -22), foot_L=(.06, -.40, 0, 0, 12), foot_R=(-.06, .30, 0, 0, -16)), .2, hand_L=v(.92, .52, 3.62), pole_L=(1, .5, -.5), hand_R=v(-.90, -.75, 2.45), pole_R=(-1, .5, -.2), blade_R=hold)
    hurl = P(dict(hips=(0, -.24 * s, -.22 * s), Hips=(12, 0, -10), Spine=(14, 0, -10), Chest=(16, 0, -18), Neck=(-14, 0, 12), Head=(-14, 0, 18), foot_L=(.06, -.66, 0, 0, 10), foot_R=(-.06, .44, .07, 20, -14)), .7, hand_L=v(.22, -1.42, 3.05), pole_L=(1, .3, -.2), hand_R=v(-1.10, .30, 2.20), pole_R=(-1, .5, .2), blade_R=hold)
    after = P(dict(hips=(0, -.24 * s, -.36 * s), Hips=(16, 0, -12), Spine=(18, 0, -10), Chest=(18, 0, -20), Neck=(-16, 0, 12), Head=(-16, 0, 18)), .4, hand_L=v(-.22, -1.18, 1.75), pole_L=(1, .2, .2), hand_R=v(-1.10, .30, 2.10), pole_R=(-1, .5, .2), blade_R=hold)
    rig.clip('Throw', 1.2, wrap(keyed([(0, W0), (.18, scoop), (.40, back), (.47, dict(hips=(0, .16 * s, -.10 * s))), (.55, hurl), (.68, after), (.78, dict(hips=(0, -.22 * s, -.34 * s))), (1, {**M, **end})])), False)
    if left: P = Q
    wind = P(dict(hips=(0, .06 * s, -.40 * s), Hips=(8, 0, -14), Spine=(8, 0, -14), Chest=(6, 0, -22), Neck=(-6, 0, 16), Head=(-8, 0, 24), foot_L=(.14, -.22, 0, 0, 16), foot_R=(-.14, .18, 0, 0, -18)), .1, hand_R=v(-.98, .62, 2.25), pole_R=(-1, .5, -.2), blade_R=(-.55, .8, .2), hand_L=v(-.05, -1.05, 2.15), pole_L=(1, .1, -.3))
    wide = P(dict(hips=(0, -.04 * s, -.34 * s), Hips=(8, 0, 10), Spine=(6, 0, 8), Chest=(6, 0, 12), Neck=(-6, 0, -6), Head=(-8, 0, -10), foot_L=(.20, -.24, 0, 0, 22), foot_R=(-.20, .20, 0, 0, -22)), 1, hand_R=v(-1.58, -.28, 2.42), pole_R=(-.2, .9, -.4), blade_R=(-.96, -.25, .08), hand_L=v(1.58, .10, 2.55), pole_L=(.2, .9, -.4))
    rig.clip('Sweep', 1.3, wrap(keyed([(0, W0), (.30, wind), (.38, dict(hips=(0, .08 * s, -.44 * s))), (.48, wide), (.70, {**wide, **more}), (.80, dict(hips=(0, -.04 * s, -.28 * s), **tail(.3))), (1, {**M, **end})])), False)

# ------------------------------------------------------------------ export
def export(fname, rig, objs):
    rig.rest_pose(); sc = bpy.context.scene; sc.render.fps = FPS; sc.frame_set(0)
    R = Matrix.Rotation(math.radians(-90), 4, 'X')   # data becomes Y-up, so the exported roots have no rotation
    rig.ob.data.transform(R)
    for o in objs: o.data.transform(R)
    rig.ob.matrix_world = R.inverted(); bpy.context.view_layer.update()
    for o in bpy.context.view_layer.objects: o.select_set(o in objs or o is rig.ob)
    for o in objs:
        for m in [m for m in o.modifiers if m.type != 'ARMATURE']: o.modifiers.remove(m)
    bpy.context.view_layer.objects.active = rig.ob; rig.ob.animation_data.action = next(iter(rig.clips.values()))[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, fname), use_selection=True, object_types={'ARMATURE', 'MESH'},
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
        mesh_smooth_type='OFF', colors_type='SRGB', prioritize_active_color=True, add_leaf_bones=False, use_armature_deform_only=False,
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0, path_mode='STRIP')
    print('exported', fname)

# ------------------------------------------------------------------ previews
def toon_mat():
    m = bpy.data.materials.get('Toon')
    if m: return m
    m = bpy.data.materials.new('Toon'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
    a = N('ShaderNodeAttribute'); a.attribute_name = 'Col'; df = N('ShaderNodeBsdfDiffuse'); s2 = N('ShaderNodeShaderToRGB'); rp = N('ShaderNodeValToRGB')
    e = rp.color_ramp.elements; e[0].position = .02; e[0].color = (.34, .32, .50, 1); e[1].position = .12; e[1].color = (.75, .72, .82, 1)
    x = e.new(.38); x.color = (.80, .78, .86, 1); x = e.new(.44); x.color = (1.08, 1.05, 1.0, 1)
    gl = N('ShaderNodeBsdfAnisotropic'); gl.inputs['Roughness'].default_value = .28; s3 = N('ShaderNodeShaderToRGB')
    mul = N('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1
    add = N('ShaderNodeMix'); add.data_type = 'RGBA'; add.blend_type = 'ADD'
    is_g = N('ShaderNodeMath'); is_g.operation = 'COMPARE'; is_g.inputs[1].default_value = .5; is_g.inputs[2].default_value = .1
    sc = N('ShaderNodeMath'); sc.operation = 'MULTIPLY'; sc.inputs[1].default_value = .35
    glow = N('ShaderNodeMath'); glow.operation = 'LESS_THAN'; glow.inputs[1].default_value = .25
    fin = N('ShaderNodeMix'); fin.data_type = 'RGBA'; em = N('ShaderNodeEmission'); out = N('ShaderNodeOutputMaterial')
    L(df.outputs[0], s2.inputs[0]); L(s2.outputs[0], rp.inputs[0]); L(rp.outputs[0], mul.inputs[6]); L(a.outputs['Color'], mul.inputs[7])
    L(gl.outputs[0], s3.inputs[0]); L(a.outputs['Alpha'], is_g.inputs[0]); L(is_g.outputs[0], sc.inputs[0]); L(sc.outputs[0], add.inputs[0])
    L(mul.outputs[2], add.inputs[6]); L(s3.outputs[0], add.inputs[7]); L(a.outputs['Alpha'], glow.inputs[0]); L(glow.outputs[0], fin.inputs[0])
    L(add.outputs[2], fin.inputs[6]); L(a.outputs['Color'], fin.inputs[7]); L(fin.outputs[2], em.inputs[0]); L(em.outputs[0], out.inputs[0])
    k = bpy.data.materials.new('Ink'); k.use_nodes = True; k.use_backface_culling = True; k.node_tree.nodes.clear()
    e2 = k.node_tree.nodes.new('ShaderNodeEmission'); e2.inputs[0].default_value = (.008, .006, .016, 1); o2 = k.node_tree.nodes.new('ShaderNodeOutputMaterial'); k.node_tree.links.new(e2.outputs[0], o2.inputs[0])
    return m

def stage(objs, ink=.0045):
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE'; sc.view_settings.view_transform = 'Standard'; sc.eevee.taa_render_samples = 8
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.02, .02, .035, 1); sc.render.film_transparent = True
    for rot, en, c in (((50, 0, -35), 3.0, (1, .95, .88)), ((65, 0, 150), 1.6, (.62, .72, 1))):
        l = bpy.data.lights.new('S', 'SUN'); l.energy = en; l.color = c; l.use_shadow = False; o = bpy.data.objects.new('S', l); o.rotation_euler = [math.radians(a) for a in rot]; sc.collection.objects.link(o)
    c = bpy.data.cameras.new('C'); sc.camera = bpy.data.objects.new('C', c); sc.collection.objects.link(sc.camera)
    for o in objs:
        o.data.materials.append(bpy.data.materials['Ink']); m = o.modifiers.new('Ink', 'SOLIDIFY'); m.thickness = ink; m.offset = 1; m.use_flip_normals = True; m.use_rim = False; m.material_offset = 1

def shot(path, tgt, dist, yaw, pitch=4, fov=30, size=(450, 800)):
    """yaw 0 = front, 180 = back, 90 = the character's left."""
    sc = bpy.context.scene; cam = sc.camera; cam.data.angle = math.radians(fov); a, p = math.radians(yaw), math.radians(pitch); t = Vector(tgt)
    cam.location = t + Vector((math.sin(a) * math.cos(p), -math.cos(a) * math.cos(p), math.sin(p))) * dist
    cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.filepath = path; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(path); px = np.array(im.pixels[:]).reshape(size[1], size[0], 4); bpy.data.images.remove(im); bg = V(.40, .37, .52); px[..., :3] = px[..., :3] * px[..., 3:] + bg * (1 - px[..., 3:]); px[..., 3] = 1; return px

def sheet(name, cells, cols):
    h, w = cells[0].shape[:2]; rows = -(-len(cells) // cols); img = np.zeros((rows * h, cols * w, 4)); img[..., 3] = 1
    for i, c in enumerate(cells):
        r, k = divmod(i, cols); y = (rows - 1 - r) * h; img[y:y + h, k * w:(k + 1) * w] = c
    im = bpy.data.images.new('s', cols * w, rows * h); im.pixels = img.ravel(); im.filepath_raw = os.path.join(SHOTS, name + '.png'); im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
TMP = os.path.join(bpy.app.tempdir, 'cell.png')

def previews(name, rig, H, head, clips, what=('body', 'face', 'anim'), objs=()):
    mid = (0, 0, H * .5); d = H * 2.15
    if 'body' in what:
        rig.show(*clips[0][:1], 0)
        sheet(name + '_body', [shot(TMP, mid, d, y, 5, size=(getattr(rig, 'sheet_w', 400), 760)) for y in (0, 35, 90, 180)], 4)
    if 'face' in what:
        rig.rest_pose(); [setattr(o.modifiers['Ink'], 'thickness', H * .0009) for o in objs]; sheet(name + '_face', [shot(TMP, head, H * .42, y, 2, size=(440, 480)) for y in (0, 40)], 2); [setattr(o.modifiers['Ink'], 'thickness', .0045 * H / 1.75) for o in objs]
    if 'anim' in what:
        cells = [shot(TMP, (0, 0, H * .45), H * 3.1, yw, 8, size=(200, 200)) for nm, fr, yw in
                 [(c[0], f, c[2] if len(c) > 2 else 60) for c in clips for f in c[1]] if rig.show(nm, fr) is None]
        sheet(name + '_anim', cells, 10)

def finish(fname, rig, objs, H, head, clips):
    """Export (unless --noexp), then undo the axis bake and render previews (--body --face --anim, none = all, --nopic = no pictures)."""
    import sys
    if '--noexp' not in sys.argv:
        export(fname + '.fbx', rig, objs); R = Matrix.Rotation(math.radians(90), 4, 'X')
        for o in [rig.ob] + objs: o.data.transform(R)
        rig.ob.matrix_world = Matrix(); bpy.context.view_layer.update()
    if '--nopic' in sys.argv: return
    stage(objs, .0045 * H / 1.75); previews(fname, rig, H, head, clips, [a[2:] for a in sys.argv if a in ('--body', '--face', '--anim')] or ['body', 'face', 'anim'], objs)

def reset(): bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = FPS
