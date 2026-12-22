"""MENU heroine: textures, skeleton with eyelids, the calm idle, export. args: [tex] [ao] [fbx] [pic]. A new shape needs tex ao fbx, several minutes."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from assemble import *; from bake import *; import paint
ART = os.path.join(ROOT, 'Assets/Art/Hero'); os.makedirs(ART, exist_ok=True); SK, CL = 2048, 2048
SCALE = {'skin': 1., 'k_blade': .75, 's_sheath': .6, 'chain': .5, 'frame': .8, 'lens': 1.8, 'buckle': 1.6, 'gem': 2., 'k_hilt': 1.4, 'k_guard': 1.5, 'collar': 1.15, 'trousers': .80, 'sole': .5}
def relief(at, h):
    """Texel normals of the smooth cloth plus the height h, in rest space."""
    n = unit(at.vert('n0')); z = lambda k: np.zeros((at.size, at.size, *k)); Q = z((3,)); Q[at.mask] = at.vert('v0'); H = z(()); H[at.mask] = h; own = np.full((at.size, at.size), -1); own[at.mask] = at.part; y, x = np.nonzero(at.mask); m = at.size - 1; D = []; dh = []
    for dy, dx in ((0, 1), (1, 0)):
        a, b = (np.clip(y + dy, 0, m), np.clip(x + dx, 0, m)), (np.clip(y - dy, 0, m), np.clip(x - dx, 0, m)); c = Q[y, x]; ok = lambda q: (own[q] == at.part) & (np.linalg.norm(Q[q] - c, axis=1) < .0035); oa, ob = ok(a), ok(b)
        D.append(np.where(oa[:, None], Q[a], c) - np.where(ob[:, None], Q[b], c)); dh.append((np.where(oa, H[a], h) - np.where(ob, H[b], h))[:, None])
    det = (n * np.cross(D[0], D[1])).sum(1, keepdims=True); g = (dh[0] * np.cross(D[1], n) + dh[1] * np.cross(n, D[0])) / np.where(np.abs(det) < 1e-12, 1e9, det); k = np.linalg.norm(g, axis=1, keepdims=True); return unit(n - g * np.minimum(1, 1.4 / np.maximum(k, 1e-9)))      # surface gradient of the height, steep walls held back
def to_tangent(at, N):
    """Rest-space normals -> tangent space of the exported mesh."""
    T, S, V_ = [], [], []
    for p, uv in zip(at.parts, at.uv): t, s = tangents(p.vr, p.f, uv); T.append(t); S.append(s[..., None]); V_.append(normals(p.vr, p.f)[p.f])
    n = unit(at.corner(V_)); t = at.corner(T); s = np.sign(at.corner(S)); b = np.cross(n, t) * s; r = np.stack([(N * t).sum(1), (N * b).sum(1), (N * n).sum(1)], 1)
    k = np.stack([(t * t).sum(1), (b * b).sum(1), np.ones(len(n))], 1); return unit(r / np.maximum(k, 1e-6)) * .5 + .5
def hires(H, b, lvl=2):
    """Difference between the scan's fine normals and those of our mesh level, at base points b."""
    cache = f'{WORK}/hires.npz'
    if os.path.exists(cache) and (z := np.load(cache))['b'].shape == b.shape and np.allclose(z['b'], b): return z['o']
    D = load(); v = D[f'v{lvl}'].astype(float); f = D[f'vi{lvl}'].reshape(-1, 4); n = normals(v, f); T = tree(v, f); o = np.zeros((len(b), 3))
    for i, p in enumerate(b.tolist()): h, _, k, _ = T.find_nearest(p); q = f[k]; d = 1 / (((v[q] - h) ** 2).sum(1) + 1e-9); o[i] = d @ n[q] / d.sum()
    np.savez(cache, b=b, o=o); return o
def textures(H):
    clear()
    P = H.cloth
    for p in P: p.n0 = normals(p.v0, p.f)
    at = Atlas(P, CL, SCALE, face=np.concatenate([np.where(p.pid >= 100, .4, 1.) for p in P])); b, p, n = at.vert('b'), at.vert('v0'), unit(at.vert('n0')); h = np.zeros(len(b)); C = np.zeros((len(b), 3)); G = np.zeros(len(b)); Mt = np.zeros(len(b))
    for i, q in enumerate(P): m = at.part == i; h[m] = paint.height(q, p[m], b[m]); C[m], G[m], Mt[m] = paint.color(q, p[m], b[m], n[m], h[m], L=b[m] if q.name[:2] in ('k_', 's_') else None)
    save(at.image(C), f'{ART}/hero_cloth.png'); nt = to_tangent(at, relief(at, h)); nt[at.part == len(P) - 1] = (.5, .5, 1); save(at.image(nt, .5), f'{ART}/hero_cloth_n.png', False)      # the last part is the lenses: perfectly smooth glass
    np.savez(f'{WORK}/cloth_tex.npz', uv=np.concatenate(at.uv), G=at.image(G), M=at.image(Mt))
    s = H.skin[0]; s.n0 = normals(s.v0, s.f); s.pid = clean_pid(s.f, halves(s, H.B)); s.nb = normals(s.b, s.f); w = s.b[s.f].mean(1); at = Atlas([s], SK, {'skin': 1.}, face=np.where((s.pid % 1000 == 310), 2.6, np.where(s.pid % 1000 > 310, .8, 1.))); b, p, n = at.vert('b'), at.vert('v0'), unit(at.vert('n0'))
    c, nail = paint.skin_all(b, p, n, H.B.J); br = brow_mask(warp_face(b)); c = mix(c, hexc('#0c0a10'), .97 * br[:, None]); N = hires(H, b); nb = unit(at.vert('nb')); fine = N - nb; pore = np.zeros(len(b)); h = .00003 * noise(b * 2300, 7) + .00004 * noise(b * 900, 8) - .00012 * nail + .0003 * nail; N = unit(relief(at, h) + fine * 1.0)
    m, _ = lips(b); head = ss(1.40, 1.43, b[:, 2]); q = np.c_[np.abs(b[:, 0]), b[:, 1:]]; g = .36 + .14 * m + .30 * nail - .06 * br; th = np.clip(.35 + .5 * blob(q, (.012, -.155, 1.495), (.010, .02, .010)) + .4 * m + .5 * ss(-.10, .0, b[:, 1] + .06) * ss(.06, .075, q[:, 0]) * head, 0, 1)
    save(at.image(c), f'{ART}/hero_skin.png'); save(at.image(to_tangent(at, N), .5), f'{ART}/hero_skin_n.png', False); np.savez(f'{WORK}/skin_tex.npz', uv=np.concatenate(at.uv), G=at.image(g), M=at.image(th), F=at.image(np.maximum(.62 * m + .40 * head * (1 - m), .8 * blob(q, (.0268, -.134, 1.4650), (.005, .012, .004))) * (1 - blob(q, (.0058, -.1548, 1.4975), (.006, .007, .005)))))
    save(strands_tex()[..., :], f'{ART}/hero_hair.png', False); e = (np.arange(512) + .5) / 512 * 2 - 1; X, Y = np.meshgrid(e, e); save(eye_paint(np.hypot(X, Y).ravel() * 1.9, np.arctan2(Y, X).ravel()).reshape(512, 512, 3), f'{ART}/hero_eye.png')
def layout(H):
    """Puts the packed UVs back on the parts."""
    for L, f in ((H.cloth, 'cloth'), (H.skin, 'skin')):
        a = np.load(f'{WORK}/{f}_tex.npz')['uv']; o = 0
        for p in L: p.auv = a[o:o + len(p.f)]; o += len(p.f)
        assert o == len(a), f'{f}: the mesh changed, run with --tex'
def fused(H):
    """(name, parts) of the exported meshes."""
    return (('Skin', H.skin), ('Cloth', H.cloth), ('Hair', H.hair), ('Eyes', H.eyes), ('Ink', H.ink), *([('Lens', H.lens)] if H.lens else []))
def mesh_of(name, parts, attr='v', col=None):
    v = np.concatenate([getattr(p, attr) for p in parts]); o = np.r_[0, np.cumsum([len(p.v) for p in parts])]; f = np.concatenate([p.f + o[i] for i, p in enumerate(parts)]); uv = np.concatenate([p.auv if hasattr(p, 'auv') else (np.asarray(p.uv)[p.f][:, :, :2] if p.uv is not None else np.zeros((len(p.f), 4, 2))) for p in parts]); return make(name, v, f, uv=uv, col=col)
def pose_parts(H, P):
    rig = make_rig(H.B.J, H.hold); D = {k: v for k, v in deltas(rig, P).items() if k in H.B.N}; bpy.data.objects.remove(rig.ob)
    for p in H.all(): p.pv = skin_to(p.v, p.W, H.B.N, D)
    return D
KEY = V(-.78, -.90, .60)                                           # where the warm key stands, seen from her chest
def occlusion(H):
    """Ambient occlusion and the soft shadow of the key light, baked in the menu pose. Skin and cloth: mask textures; hair and eyes: vertex colours."""
    clear(); O = {n: mesh_of(n, L, 'pv') for n, L in fused(H) if n not in ('Lens', 'Ink')}; fl = make('floor', V((-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)), [[0, 1, 2, 3]]); T = {O['Skin']: SK // 2, O['Cloth']: CL // 2}; ao = bake_ao(O, T, .16, 64); l = bpy.data.lights.new('k', 'SUN'); l.angle = math.radians(24); l.energy = 3; lo = bpy.data.objects.new('k', l); lo.rotation_euler = Vector(-KEY).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(lo); sh = bake_ao(O, T, .16, 64, 'SHADOW'); VC = {}
    for n in ('Hair', 'Eyes'):
        o = O[n]; at = o.data.color_attributes.new('bake', 'FLOAT_COLOR', 'POINT'); o.data.color_attributes.active_color = at; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; r = []
        for t in ('AO', 'SHADOW'): bpy.ops.object.bake(type=t, target='VERTEX_COLORS'); a = np.empty(len(o.data.vertices) * 4, 'f'); at.data.foreach_get('color', a); r.append(a[::4].copy())
        VC[n] = np.stack(r, 1)
    big = lambda a: np.repeat(np.repeat(a, 2, 0), 2, 1); soft = lambda a, R=(1,): a if not R else soft((a + np.roll(a, R[0], 0) + np.roll(a, -R[0], 0) + np.roll(a, R[0], 1) + np.roll(a, -R[0], 1)) / 5, R[1:])
    for n, f in (('Skin', 'skin'), ('Cloth', 'cloth')): z = np.load(f'{WORK}/{f}_tex.npz'); r = (4, 3, 2, 1) if n == 'Skin' else (1,); a = soft(big(ao[n]), r); a = np.maximum(a, z['F'][..., 0]) if 'F' in z else a; save(np.dstack([a, z['G'][..., 0], z['M'][..., 0], soft(big(sh[n]), r)]), f'{ART}/hero_{f}_m.png', False)
    np.savez(f'{WORK}/hair_ao.npz', **VC)
# ---------------------------------------------------------------- Blender preview with the finished textures
def tex_mat(name, col, nrm=None, mask=None, sss=0., coat=0., rough=.5, metal=False, alpha=False, ao=.75):
    m = pbr(name, rough=rough, sss=sss, coat=coat); nt = m.node_tree; L = nt.links.new; N = nt.nodes.new; b = nt.nodes['Principled BSDF']
    def img(p, srgb): n = N('ShaderNodeTexImage'); n.image = bpy.data.images.load(f'{ART}/{p}.png', check_existing=True); n.image.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; n.image.alpha_mode = 'CHANNEL_PACKED'; return n
    c = img(col, True); src = c.outputs[0]
    if nrm: n = img(nrm, False); k = N('ShaderNodeNormalMap'); L(n.outputs[0], k.inputs['Color']); L(k.outputs[0], b.inputs['Normal'])
    if mask:
        n = img(mask, False); s = N('ShaderNodeSeparateColor'); L(n.outputs[0], s.inputs[0]); r = N('ShaderNodeMath'); r.operation = 'SUBTRACT'; r.inputs[0].default_value = 1; L(s.outputs[1], r.inputs[1]); L(r.outputs[0], b.inputs['Roughness']); x = N('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = ao; L(src, x.inputs[6]); L(s.outputs[0], x.inputs[7]); src = x.outputs[2]
        if metal: L(s.outputs[2], b.inputs['Metallic'])
    L(src, b.inputs['Base Color']); return m
def show(H, attr='pv'):
    hm = pbr('hair', rough=.36); nt = hm.node_tree; b = nt.nodes['Principled BSDF']; tx = nt.nodes.new('ShaderNodeTexImage'); tx.image = bpy.data.images.load(f'{ART}/hero_hair.png', check_existing=True); tx.image.colorspace_settings.name = 'Non-Color'; r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color = (*lin(hexc('#0d0b14')), 1); r.color_ramp.elements[1].color = (*lin(hexc('#33304a')), 1); nt.links.new(tx.outputs[0], r.inputs[0]); nt.links.new(r.outputs[0], b.inputs['Base Color']); nt.links.new(tx.outputs[1], b.inputs['Alpha'])
    M = {'Skin': tex_mat('skin', 'hero_skin', 'hero_skin_n', 'hero_skin_m', sss=.12), 'Cloth': tex_mat('cloth', 'hero_cloth', 'hero_cloth_n', 'hero_cloth_m', metal=True), 'Hair': hm, 'Eyes': tex_mat('eye', 'hero_eye', rough=.25, coat=1.), 'Ink': pbr('ink', '#120c10', .6), 'Lens': pbr('lens', '#ffffff', .03, alpha=.05)}
    for n, L in fused(H): o = mesh_of(n, L, attr); o.data.materials.append(M[n])
def portrait(H, D, tag):
    clear(); bpy.context.scene.cycles.device = 'CPU'; cam = stage(size=(620, 1150), world=(.05, .045, .08)); show(H); rig3((0, -.03, 1.2), .8); out = []; sc = bpy.context.scene
    for i, y in enumerate((0, 35, -35, 180)): out.append(f'{WORK}/p{i}.png'); shot(cam, out[-1], (0, -.02, .90), 5.0, y, 2)
    sheet(out, f'{WORK}/{tag}.png'); sc.render.resolution_y = 620; out = []
    for x, z, d, y in ((.02, 1.45, 1.75, 0), (.02, 1.45, 1.75, 35), (.02, 1.45, 1.75, -40), (0, 1.35, 2.4, 180), (.02, 1.12, 1.9, 10), (.17, 1.33, .9, 25)): out.append(f'{WORK}/pt.{len(out)}.png'); shot(cam, out[-1], (x, -.04, z), d, y, 3)
    sheet(out, f'{WORK}/{tag}_top.png', 3); out = []
    for S, y in (('R', -10), ('R', 170), ('L', 10), ('L', -170)): c = (D['Hand_' + S] @ np.r_[H.hold[S][0], 1])[:3]; out.append(f'{WORK}/ph{len(out)}.png'); shot(cam, out[-1], c, 1.0, y, 5)
    out.append(f'{WORK}/ph4.png'); shot(cam, out[-1], (.05, 0, .12), 1.3, 30, 15); out.append(f'{WORK}/ph5.png'); shot(cam, out[-1], (.0, 0, .55), 2.2, 15, 5); sheet(out, f'{WORK}/{tag}_det.png', 3)

# ---------------------------------------------------------------- skeleton, idle, export
def idle(t):
    """Eight seconds: two calm breaths, the weight goes a little from one leg to the other, the head answers late."""
    s = lambda k, p=0.: math.sin(2 * math.pi * (k * t + p)); b = .5 - .5 * math.cos(4 * math.pi * t); P = dict(MENU); A = lambda k, *d: P.update({k: tuple(np.add(MENU[k], d))})
    A('hips', .007 * s(1), .002 * s(1, .2), -.0012 + .0012 * s(2, .25)); A('Hips', .3 * s(1), .7 * s(1), .8 * s(1, .1)); A('Spine', -.3 * b, -.5 * s(1), -.4 * s(1, .1)); A('Chest', -1.1 * b, -.6 * s(1, -.05), .5 * s(1, .3)); A('Neck', .5 * b, .4 * s(1, -.1), .3 * s(1, .2)); A('Head', .4 * b, .9 * s(1, -.15), 1.2 * s(1, .35))
    A('hand_R', 0, .002 * b, .004 * b); A('hand_L', 0, .002 * b, .004 * b); return P
def export(H):
    clear(); g = big(eye_at(1)[0][None] + UP)[0]; X = {f'{k}_{S}': (tuple(g * (m, 1, 1)), tuple(g * (m, 1, 1) + V(0, -.03, 0)), 'Head') for k in ('Lid', 'Eye') for S, m in (('L', 1), ('R', -1))}; rig = make_rig(H.B.J, H.hold, X); N = H.B.N + list(X); vc = np.load(f'{WORK}/hair_ao.npz'); O = []
    for n, L in fused(H):
        W = np.concatenate([np.c_[p.W, np.zeros((len(p.v), 4))] for p in L]); w = np.concatenate([lids(H, p) if n in ('Skin', 'Ink') else np.zeros((len(p.v), 2)) for p in L]); W[:, :-4] *= 1 - w.max(1, keepdims=True); i = len(H.B.N); W[:, i:i + 2] = w
        if n == 'Eyes': k = np.concatenate([np.full(len(p.v), j) for j, p in enumerate(L)]); W[:] = 0; W[np.arange(len(k)), i + 2 + k] = 1
        c = None
        if n in vc.files: r = np.concatenate([p.rand if hasattr(p, 'rand') else np.zeros(len(p.v)) for p in L]); c = np.c_[vc[n][:, 0], r, 0 * r, vc[n][:, 1]]
        O.append(bind(mesh_of(n, L, 'v', c), W, N, rig))
    bad = contact_faults(H) + [x for i in range(48) for S in 'LR' for x in arm_faults(H.B.J, S, rig.solve(idle(i / 48))[1])]; assert not bad, bad
    rig.clip('Idle', 8, idle, True); cl.OUT = ART; cl.export('hero_menu.fbx', rig, O); print('exported', {o.name: len(o.data.polygons) for o in O})
if __name__ == '__main__':
    clear(); H = Hero(1); print('built', {n: sum(len(p.f) for p in L) * 2 for n, L in fused(H)})
    if 'tex' in sys.argv: textures(H)
    layout(H)
    if 'alt' in sys.argv: H.lens = [H.cloth.pop()]; H.ink += H.lash; e = f'{ART}/hero_eye.png'; im = bpy.data.images.load(e); a = np.empty(512 * 512 * 4, 'f'); im.pixels.foreach_get(a); a = a.reshape(512, 512, 4)[..., :3]; k = ss(.60, .56, np.hypot(*np.meshgrid(*[(np.arange(512) + .5) / 256 - 1] * 2)) * 1.9)[..., None]; save(mix(a, a * (.10, .11, .14), k), e)      # for one picture only, never commit what it writes: clear glass, almost black irises
    D = pose_parts(H, MENU)
    if 'ao' in sys.argv: occlusion(H)
    if 'pic' in sys.argv: portrait(H, D, 'menu')
    if 'fbx' in sys.argv: export(H)
