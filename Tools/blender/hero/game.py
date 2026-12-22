"""GAME heroine: the same girl in about 22 thousand triangles, one atlas baked from the rich one, all moves. args: [tex | hair] [fbx] [pic]
fbx lands in HERO_WORK, then CHAR_OUT=$HERO_WORK blender -b -P ../characters/verify.py -- hero checks it and copies it into Assets."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from menu import *
GAME = os.path.join(ROOT, 'Assets/Art/Characters'); SIZE = 2048
#            triangles; everything not listed keeps its mesh
TRIS = {'skin': 5200, 'hands': 2300, 'top': 900, 'vest': 2300, 'collar': 520, 'trousers': 3300, 'glove': 520, 'shoe': 420, 'sole': 110, 'heel': 90, 'belt': 180, 'buckle': 120, 'chain': 130, 'gem': 60, 'frame': 560, 'lens': 170, 'k_blade': 150, 'k_guard': 180, 'k_hilt': 260, 'k_pommel': 70, 'k_ferrule': 50, 'k_collar_': 40, 's_sheath': 260, 's_mouth': 50, 's_tipcap': 70, 's_cordband': 50, 'ribbon': 124, 'eye': 170, 'liner': 60}
def lower(p, n):
    """Fewer triangles; base coordinates, weights and panels come from the nearest place of the rich part."""
    keep = p.pid < 100 if p.name in ('top', 'vest', 'collar', 'trousers') or p.name.startswith('glove') else np.ones(len(p.f), bool); keep |= p.pid >= 200
    if p.name == 'skin':      # nobody sees the crown under the hair, the inside of the mouth and the nostrils
        c = p.b[p.f].mean(1); q = warp_face(c); keep &= ~((q[:, 2] > 1.583) | ((q[:, 1] > -.030) & (q[:, 2] > 1.462)) | ((np.abs(c[:, 0]) < .030) & (c[:, 1] > -.128) & (c[:, 2] > 1.440) & (c[:, 2] < 1.50) & (normals(p.b, p.f)[p.f].mean(1)[:, 1] > .1) & (c[:, 1] < -.06)))
    v, f, vr = sub(p.v, p.f, keep, p.vr); o = make('d', v, f); bpy.context.view_layer.objects.active = o; m = o.modifiers.new('t', 'TRIANGULATE'); d = o.modifiers.new('d', 'DECIMATE'); t = sum(len(q.vertices) - 2 for q in o.data.polygons); d.ratio = min(1, n / t); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.to_mesh(); x = np.array([q.co[:] for q in me.vertices]); g = np.array([list(q.vertices)[:3] + [q.vertices[2]] for q in me.polygons]); e.to_mesh_clear(); bpy.data.objects.remove(o)
    T = tree(p.v, p.f); r = Part(p.name, x, g, kind=p.kind); W = np.zeros((len(x), p.W.shape[1])); b = np.zeros((len(x), p.b.shape[1])); r.vr = np.zeros_like(x)
    for i, q in enumerate(x): h, _, k, _ = T.find_nearest(Vector(q)); j = p.f[k]; w = 1 / (np.linalg.norm(p.v[j] - np.array(h), axis=1) + 1e-5); w /= w.sum(); W[i] = w @ p.W[j]; b[i] = w @ p.b[j]; r.vr[i] = w @ p.vr[j]
    r.v = r.v0 = x; r.W = W; r.b = b; r.pid = clean_tri(g, np.array([p.pid[T.find_nearest(Vector(q))[2]] for q in x[g[:, :3]].mean(1)])); return r
def clean_tri(f, pid, rounds=8):
    e = {}
    for i, q in enumerate(f[:, :3].tolist()):
        for a, b in zip(q, q[1:] + q[:1]): e.setdefault((min(a, b), max(a, b)), []).append(i)
    nb = [[] for _ in f]; [(nb[a].append(b), nb[b].append(a)) for a, b in (L for L in e.values() if len(L) == 2)]; pid = pid.copy()
    for _ in range(rounds):
        for i, N in enumerate(nb):
            if len(N) >= 2: v, c = np.unique(pid[N], return_counts=True); pid[i] = v[c.argmax()] if c.max() >= 2 else pid[i]
    return pid
def low_hair():
    """Solid locks without transparent ends: a clean silhouette for the ink line."""
    v, f, uv, r = locks(seg=7, ac=2, layers=((.0000, 26, .0185), (.0024, 22, .0175), (.0046, 18, .0150)), fly=0, blue=0); q = shell(8, 24); return join((big(v + UP), f, uv, r), (big(q[0] + UP), q[1], np.c_[q[2][:, 0] * 0 + .5, q[2][:, 1]], np.zeros(len(q[0]))))
def split(p, m, name):
    """Takes the faces m out of a rich part as a part of its own (hands are baked apart, fingers lie too close to each other)."""
    r = []
    for n, k in ((p.name, ~m), (name, m)): v, f, v0, vr, b, W = sub(p.v, p.f, k, p.v0, p.vr, p.b, p.W); q = Part(n, v, f, b, W, p.pid[k], kind=p.kind); q.v0, q.vr, q.auv = v0, vr, p.auv[k]; r.append(q)
    return r
DEEP = {'skin': .009, 'vest': .009, 'trousers': .009, 'top': .006, 'collar': .006, 'glove': .004, 'hands': .003, 'shoe': .004}      # how far the bake looks for the rich surface
def hair_tex():
    """Black locks of different lightness with a jagged ring of light: from the far camera this is what makes it hair and not a helmet."""
    L = strands_tex(256, 512, 34, 5)[..., 0]; x, y = np.linspace(0, 1, 256)[None], np.linspace(0, 1, 512)[:, None]; r = np.random.default_rng(4); cut = r.uniform(-.055, .055, 22)[(x * 22).astype(int) % 22]; band = ss(.27, .31, y + cut) * ss(.50, .40, y + cut * 1.6) + .45 * ss(.74, .80, y + cut) * ss(.93, .86, y - cut)
    t = np.clip((L - .30) * .8 + band * (.30 + .9 * L), 0, 1)[..., None]; save(np.dstack([mix(hexc('#121118'), hexc('#474f6c'), t), .20 + .15 * L]), f'{GAME}/hero_locks.png')
class Low:
    def __init__(s):
        H = s.H = Hero(1, True); layout(H); k = H.skin[0]; c = k.b[k.f].mean(1); s.hi = split(k, (np.abs(c[:, 0]) > .28) & (c[:, 2] < .90), 'hands') + H.cloth + H.eyes; P = []
        for p in s.hi:
            n = TRIS.get(p.name.rstrip('LR'), 10 ** 6); 
            if p.name.startswith('liner'): p.pid = np.zeros(len(p.f), int)
            P.append(lower(p, n))
        s.parts = P; print('low', {p.name: len(p.f) for p in P}, sum(len(p.f) for p in P))
        v, f, uv, r = low_hair(); s.hair = sew(H.B, Part('hair', v, f, kind='hair'), 'Head'); s.hair.uv = uv; s.hair.rand = r; print('hair', sum(len(set(q)) - 2 for q in f.tolist()))
    def bake(s):
        """Colour, relief and shadowed corners of the rich model, burnt into one atlas part by part."""
        clear(); P = s.parts; own = np.concatenate([np.full(len(p.f), i) for i, p in enumerate(P)]); names = [p.name for p in P]; face = np.concatenate([(np.where(p.pid % 1000 == 310, 1.9, 1.) if p.name == 'skin' else np.where(p.pid >= 200, .5, 1.)) for p in P])
        k = P[0]; N = s.H.B.N; c = k.v0[k.f].mean(1)      # an arm is a closed tube: without a seam all of it shrinks to a few pixels
        for i, S in enumerate('LR'):
            m = k.W[:, [N.index(n + S) for n in ('UpperArm_', 'LowerArm_', 'Twist_')]].sum(1)[k.f].mean(1) > .6; q = c[m]; t = q[:, 2] - q[:, 2].mean(); y = q[:, 1] - q[:, 1].mean(); r = np.polyfit(t, y, 2); k.pid[m] = 5000 + i * 2 + (y > np.polyval(r, t))
        uv = unwrap(P, {'skin': 1.15, 'hands': 1.15, 'eye': 2.2, 'k_hilt': 1.3, 'k_guard': 1.3, 'trousers': .85, 'chain': .5, 'frame': .8, 'lens': 1.6, 's_sheath': .7, 'sole': .5, 'liner': .5}, 4 / SIZE, face); t = [np.abs(np.cross(u[:, 1] - u[:, 0], u[:, 2] - u[:, 0])).sum() * SIZE ** 2 / 2 for u in (uv[0][k.pid >= 5000],)]; print('arm texels', int(t[0])); assert t[0] > 60000, 'arms got no texture'; np.savez(f'{WORK}/game_uv.npz', uv=np.concatenate(uv)); clear(); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 4; sc.cycles.use_denoising = False
        I = {k: bpy.data.images.new(k, SIZE, SIZE, float_buffer=True, alpha=True) for k in ('col', 'msk', 'nrm')}
        for k in I: I[k].colorspace_settings.name = 'Non-Color'
        def emit(img, srgb):
            m = bpy.data.materials.new('e'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); t = nt.nodes.new('ShaderNodeTexImage'); e = nt.nodes.new('ShaderNodeEmission'); o = nt.nodes.new('ShaderNodeOutputMaterial'); t.image = bpy.data.images.load(f'{ART}/{img}.png', check_existing=True).copy(); t.image.colorspace_settings.name = 'Non-Color'; t.image.alpha_mode = 'CHANNEL_PACKED'; nt.links.new(t.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], o.inputs[0]); return m
        def flat(c): m = bpy.data.materials.new('f'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (*c, 1); o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs[0], o.inputs[0]); return m
        def bump(img): m = pbr('n', rough=.5); nt = m.node_tree; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{ART}/{img}_n.png', check_existing=True); t.image.colorspace_settings.name = 'Non-Color'; k = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(t.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], nt.nodes['Principled BSDF'].inputs['Normal']); return m
        ink = hexc('#1c1217'); M = {k: (emit(f'hero_{k}', True), emit(f'hero_{k}_m', False), bump(f'hero_{k}')) for k in ('skin', 'cloth')}; M['eye'] = (emit('hero_eye', True), flat((.9, .8, 0)), pbr('p')); M['ink'] = (flat(ink), flat((1, .2, 0)), pbr('p')); lowm = bpy.data.materials.new('low'); lowm.use_nodes = True; tn = lowm.node_tree.nodes.new('ShaderNodeTexImage'); lowm.node_tree.nodes.active = tn
        for h, p, u in zip(s.hi, P, uv):
            a = mesh_of('hi', [h]); b = make('lo', p.v, p.f, uv=u); b.data.materials.append(lowm); key = 'skin' if p.kind == 'skin' else 'eye' if p.kind == 'eye' else 'ink' if p.name.startswith('liner') else 'cloth'; bpy.ops.object.select_all(action='DESELECT'); a.select_set(True); b.select_set(True); bpy.context.view_layer.objects.active = b; d = DEEP.get(p.name.rstrip('LR'), .0025)
            for (k, im), m in zip(I.items(), M[key]): a.data.materials.clear(); a.data.materials.append(m); tn.image = im; bpy.ops.object.bake(type='NORMAL' if k == 'nrm' else 'EMIT', use_selected_to_active=True, cage_extrusion=d, max_ray_distance=d * 2.5, margin=6, use_clear=False)
            bpy.data.objects.remove(a); bpy.data.objects.remove(b)
        g = {}
        for k, im in I.items(): x = np.empty(SIZE * SIZE * 4, 'f'); im.pixels.foreach_get(x); g[k] = x.reshape(SIZE, SIZE, 4)
        ao = np.clip(g['msk'][..., :1], 0, 1); c = np.clip(g['col'][..., :3], 0, 1); c = c * mix(hexc('#6a5a80'), np.ones(3), ao ** .8); metal = g['msk'][..., 2:3] * (np.abs(g['col'][..., :1] - g['col'][..., 2:3]) > .12); save(np.dstack([c, np.clip(g['msk'][..., 1], 0, 1)]), f'{GAME}/hero_col.png'); n = g['nrm'][..., :3]; n = np.where(g['nrm'][..., 3:] > .5, n, (.5, .5, 1.)); save(n, f'{GAME}/hero_col_n.png', False)
    def look(s):
        a = np.load(f'{WORK}/game_uv.npz')['uv']; o = 0
        for p in s.parts: p.auv = a[o:o + len(p.f)]; o += len(p.f)
        assert o == len(a), 'the mesh changed, run with tex'
if __name__ == '__main__':
    import time; t0 = time.time(); clear(); G = Low(); print('built', round(time.time() - t0))
    if 'tex' in sys.argv: G.bake(); print('baked', round(time.time() - t0))
    G.look()
    if {'tex', 'hair'} & set(sys.argv): hair_tex()
    for p in G.parts:
        if p.name == 'k_blade': p.v = p.v + normals(p.v, p.f) * .005      # from the far camera the ink line would eat a true blade
    from moves import MOVES, RIBG
    N = G.H.B.N + list(RIBG); full = lambda p: np.c_[p.W, np.zeros((len(p.v), len(RIBG)))]; W = []; sc = N.index('Scabbard')
    for p in G.parts:
        w = full(p)
        if p.name[:2] == 's_': w[:] = 0; w[:, sc] = 1
        if p.name == 'ribbon': t = 1.026 - p.v[:, 2]; w[:] = 0; a, b = ss(.0, .05, t), ss(.09, .16, t); w[:, sc] = 1 - a; w[:, -2] = a * (1 - b); w[:, -1] = a * b
        W.append(w)
    clear(); rig = make_rig(G.H.B.J, G.H.hold, RIBG); body = bind(mesh_of('Body', G.parts), np.concatenate(W), N, rig); hair = bind(mesh_of('Hair', [G.hair]), full(G.hair), N, rig); O = [body, hair]
    for n, d, f, l in MOVES: rig.clip(n, d, f, l)
    rig.ground(body)
    if any(x[:3] == 'pic' for x in sys.argv):
        cam = stage(size=(300, 380), world=(.16, .15, .22)); sc = bpy.context.scene; sc.eevee.taa_render_samples = 8; m = tex_mat('g', '../Characters/hero_col', '../Characters/hero_col_n', rough=.45); body.data.materials.append(m); hair.data.materials.append(tex_mat('h', '../Characters/hero_locks', rough=.5)); fl = make('floor', V((-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)), [[0, 1, 2, 3]]); fl.data.materials.append(pbr('fl', '#4a4660', .9)); lamp((-2, -3, 3.5), (0, 0, 1), 320, (1, .93, .85), 1.); lamp((2.5, 3, 3), (0, 0, 1), 300, (.7, .8, 1), 1.); lamp((-2, 3, 2.5), (0, 0, 1), 160, (1, .8, .6), 1.)
        def cells(tag, L, cols):
            o = []
            for i, (n, fr, y, *z) in enumerate(L): rig.show(n, fr); o.append(f'{WORK}/g{i}.png'); shot(cam, o[-1], (0, 0, z[0] if z else .95), 5.2, y, 8, 80)
            sheet(o, f'{WORK}/{tag}.png', cols)
        sel = [x[4:] for x in sys.argv if x.startswith('pic=')] or ['still', 'run', 'air', 'cut']
        if 'still' in sel: sc.render.resolution_x, sc.render.resolution_y = 520, 900; cells('g_still', [('Idle', 0, 0), ('Idle', 0, 40), ('Idle', 0, -90), ('Idle', 0, 180), ('Idle', 0, 215)], 5); sc.render.resolution_x, sc.render.resolution_y = 300, 380
        if 'run' in sel: cells('g_run', [('Run', i / 8, y) for y in (90, 180, 0) for i in range(8)], 8)
        if 'air' in sel: cells('g_air', [(n, f, y) for y in (90, 200) for n, f in (('Jump', 0), ('Jump', .25), ('Jump', .6), ('Jump', 1), ('Fall', 0), ('Land', 0), ('Land', .3), ('Dash', .5))] + [('Hurt', .25, 40), ('Death', .3, 60), ('Death', .5, 60), ('Death', 1, 60), ('Victory', .2, 20), ('Victory', .36, 20), ('Victory', .8, 20), ('Victory', .8, 200)], 8)
        if 'cut' in sel:      # every frame of a slash one after another, from the game's side and from the front
            for n in ('Slash1', 'Slash2', 'Slash3'): N = rig.clips[n][1]; cells('g_' + n, [(n, i / N, y) for y in (200, 20) for i in range(N + 1)], (N + 2) // 2)
        if 'hands' in sel:    # both fists of every clip, close, from outside and from the palm
            sc.render.resolution_x = sc.render.resolution_y = 260
            for S, g in (('R', -1), ('L', 1)):
                o = []
                for n, (_, N) in rig.clips.items():
                    for i in range(6): rig.show(n, i / 5); o.append(f'{WORK}/h{len(o)}.png'); shot(cam, o[-1], rig.ob.pose.bones['Hand_' + S].tail, .62, g * (60 if i % 2 else 10), 8, 60)
                sheet(o, f'{WORK}/g_hands{S}.png', 12)
    if 'fbx' in sys.argv: cl.OUT = WORK; [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o not in O + [rig.ob]]; cl.export('hero.fbx', rig, O)
