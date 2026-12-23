"""Level 3 robots, one per zombie role. blender -b -P robots.py -- robot_walker robot_runner robot_brute robot_spitter robot_boss [--nopic] [--body --face --anim]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from zombies import *
BASE = {'joint': ('#34384f', GLOSS), 'dark': ('#22212f', MATTE), 'steel': ('#9aa3bd', GLOSS), 'cable': ('#1d1b29', MATTE), 'pup': ('#0d1420', MATTE)}

# ---------------------------------------------------------------- hard-surface pieces
def kit(J):
    parts = []; add = lambda p, w=None: (parts.append(p), w and p.weight(rigid(w) if isinstance(w, str) else w), setattr(p, 'bone', w if isinstance(w, str) else None))[0] or p; return parts, add
def shell(a, b, keys, zone, n=8, exp=4.0, side=(1, 0, 0), cap=(0, 0)):
    """Loft from a to b. keys: (t, half width along side, half depth[, dy]); exp 4 = rounded box, 2 = round."""
    a, b = V(*a), V(*b); k = [(*(a + (b - a) * q[0] + V(0, q[3] if len(q) > 3 else 0, 0)), q[1], q[2]) for q in keys]; k = np.array(k, float)
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(k[:, :3], axis=0), axis=1))]; return tube(k, n, L / L[-1], zone, side=side, round_=cap, exp=exp, phase=math.pi / 8 if n == 8 and exp >= 3 else 0)   # 8 sides: a box with cut corners
def cyl(a, b, r, zone, n=6, ch=.2, r2=None):
    """Chamfered cylinder: 45 degree edges keep the normals (and the game's outline) unbroken."""
    a, b = V(*a), V(*b); l = np.linalg.norm(b - a); r2 = r2 or r; c = min(ch * min(r, r2), l * .45) / l; sd = (0, 1, 0) if abs(norm(b - a)[1]) < .8 else (1, 0, 0)
    return shell(a, b, [(0, r - c * l, r - c * l), (c, r, r), (1 - c, r2, r2), (1, r2 - c * l, r2 - c * l)], zone, n, 2.0, sd)
def rod(a, b, r, zone, n=6):
    """Open tube for a link whose ends sit inside other pieces."""
    a, b = V(*a), V(*b); t = norm(b - a); x = norm(np.cross(t, (1, 0, 0) if abs(t[0]) < .8 else (0, 1, 0))); y = np.cross(t, x); q = np.linspace(0, tau, n, endpoint=False)
    p = grid(np.array([c + np.outer(np.cos(q), x) * r + np.outer(np.sin(q), y) * r for c in (a, b)]), zone, caps=(False, False), closed=False)
    if (vnormals(p.v, p.f) * (p.v - (a + b) / 2)).sum() < 0: p.f = [f[::-1] for f in p.f]
    return p
def cable(pts, r, zone='cable', n=4, m=6): return tube([(*p, r, r) for p in pts], n, m, zone, side=(.3, .2, 1), round_=(0, 0))
def poly(c, pts, zone, back=False, R=None):
    """Flat sign facing -Y (or +Y): pts are (x, z)."""
    v = np.array([(x, 0, z) for x, z in pts]); v = v @ np.array(R).T if R is not None else v; f = tuple(range(len(pts))); return Part(v + V(*c), [f[::-1] if back else f], zone, False)
def rrect(w, h, r, k=2): return [(sx * (w - r) + r * math.cos(q), sz * (h - r) + r * math.sin(q)) for sx, sz, a in ((1, -1, -90), (1, 1, 0), (-1, 1, 90), (-1, -1, 180)) for q in np.radians(np.linspace(a, a + 90, k))]
def ringp(r0, r1, a0, a1, n, c, zone, back=False):
    q = np.radians(np.linspace(a0, a1, n)); v = [(c[0] + r * math.cos(t), c[1], c[2] + r * math.sin(t)) for t in q for r in (r0, r1)]; f = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n - 1)]; p = Part(v, f, zone, False)
    if (vnormals(p.v, p.f).sum(0)[1] < 0) == back: p.f = [t[::-1] for t in p.f]
    return p
def cull(parts):
    """Drop faces that sit completely inside another piece of the same bone: nobody can ever see them."""
    import bmesh
    for p in parts:
        if p.closed:
            bm = bmesh.new(); vs = [bm.verts.new(x) for x in p.v]; bm.verts.index_update(); fl = [bm.faces.new([vs[i] for i in q]) for q in p.f]; bmesh.ops.recalc_face_normals(bm, faces=fl); p.f = [tuple(a.index for a in q.verts) for q in fl]; bm.free()
    solid = [(p, bvh(p)) for p in parts if p.closed and p.bone]
    def inside(x, t): c, n, _, d = t.find_nearest(Vector(x)); return d > .001 and (Vector(x) - c).dot(n) < -.7 * d
    for p in parts:
        if not p.bone: continue
        hid = np.zeros(len(p.f), bool)
        for q, t in solid:
            if q is p or q.bone != p.bone or (p.v.min(0) > q.v.max(0)).any() or (p.v.max(0) < q.v.min(0)).any(): continue
            iv = [inside(x, t) for x in p.v]; hid |= [all(iv[i] for i in f) for f in p.f]
        if hid.any(): p.z = [z for z, h in zip(p.z, hid) if not h]; p.f = [f for f, h in zip(p.f, hid) if not h]; p.closed = False; clean(p)
    return [p for p in parts if p.f]
def lamps(J, **at):
    """One switch bone per limb, its pivot inside the body: at scale 0 the glowing signs of that limb vanish there."""
    for b, p in at.items(): J['Off_' + b] = (p, (p[0], p[1], p[2] + .05), b)
def power_off(rig, fn):   # two flickers, then dark
    return lambda t: {**fn(t), **{'scale_' + k: 1.0 if t < .22 or .30 < t < .40 or .52 < t < .58 else 0.0 for k in rig.scaled if k.startswith('Off_')}, 'scale_Dead': 0.0 if t < .62 else 1.0}
def finish_mesh(parts, PAL, rig, hard=True, **kw):
    """build() plus face-weighted normals: panels stay flat, only their bevels shade round."""
    parts = cull(parts)
    for p in parts:
        if set(p.z) == {'glow'} and 'Off_' + str(p.bone) in rig.b and not getattr(p, 'keep', False): p.weight(rigid('Off_' + p.bone))
    body = build('Body', parts, PAL, rig, **kw)
    rig.scaled.update({k: 1 for k in rig.b if k.startswith('Off_') or k == 'Blob'})
    if not hard: return body
    m = body.modifiers.new('WN', 'WEIGHTED_NORMAL'); m.keep_sharp = True; bpy.context.view_layer.objects.active = body
    bpy.ops.object.modifier_move_to_index(modifier='WN', index=0); bpy.ops.object.modifier_apply(modifier='WN'); return body
def pt(J, b, t): a, c = V(*J[b][0]), V(*J[b][1]); return a + (c - a) * t
def mirror2(fn):
    for S_, g in (('L', 1), ('R', -1)): fn(S_, g)

# ================================================================ walker: office android with a monitor for a head
def robot_walker():
    PAL = {**BASE, 'shell': ('#d9d6e6', MATTE), 'shell2': ('#8f93b8', MATTE), 'tie': ('#19a7cf', MATTE), 'glow': ('#62f0ff', GLOW), 'case': ('#3f63c9', GLOSS), 'shoe': ('#2c2b45', GLOSS), 'dim': ('#4f7f96', MATTE)}
    J = joints((.095, 0, .86), (.106, -.022, .48), (.112, .02, .095), (.12, -.15, .03), (.215, .012, 1.325), (.330, .035, 1.105), (.440, -.005, .91), (0, 0, .90), (0, 0, 1.00), (0, 0, 1.10), (0, .012, 1.40), (0, .0, 1.46), (0, 0, 1.75), extra={'Tie': ((0, -.150, 1.33), (0, -.17, 1.02), 'Chest')})
    lamps(J, Head=(0, .02, 1.60), Chest=(0, 0, 1.25)); J['Dead'] = ((0, .02, 1.605), (0, .02, 1.655), 'Head'); rig = make_rig(J); parts, add = kit(J)
    T = Torso([(1.09, .120, .100, .095, 0, 4), (1.12, .150, .122, .110, 0, 4), (1.30, .182, .136, .125, 0, 4), (1.38, .176, .128, .125, 0, 4), (1.415, .120, .085, .085, 0, 3.5)])
    ztorso(add, J, T, [1.09, 1.12, 1.30, 1.38, 1.415], 12, lambda j, i: 'shell', w=rigid('Chest'))
    add(shell((0, 0, .93), (0, 0, 1.11), [(0, .085, .075), (.2, .100, .088), (.4, .078, .070), (.6, .098, .086), (.8, .076, .068), (1, .09, .08)], 'joint', 6, 2.5), chain('Hips', [((0, 0, 1.00), (0, 0, 1), .05, 'Spine'), ((0, 0, 1.09), (0, 0, 1), .03, 'Chest')]))
    add(shell((0, 0, .80), (0, 0, .95), [(0, .085, .075), (.25, .150, .105), (.8, .150, .108), (1, .120, .085)], 'shell2', 8), 'Hips')
    # back: battery pack with the glowing power sign, seen from the game camera
    add(box((0, .150, 1.255), (.235, .075, .215), 'shell2', bevel=.022), 'Chest'); add(ringp(.046, .070, 122, 418, 10, (0, .1895, 1.245), 'glow', True), 'Chest'); add(poly((0, .190, 1.292), rrect(.012, .036, .004, 1), 'glow', True), 'Chest')
    for s in (1, -1): add(cable([(s * .10, .17, 1.35), (s * .13, .19, 1.42), (s * .09, .14, 1.52), (s * .05, .10, 1.56)], .013, m=4), chain('Chest', [(J['Neck'][0], (0, 0, 1), .05, 'Head')]))
    # collar and tie
    for s in (1, -1): add(thicken(Part([(s * .008, -.142, 1.375), (s * .075, -.125, 1.405), (s * .100, -.142, 1.345), (s * .045, -.152, 1.315)], [(0, 1, 2, 3) if s < 0 else (3, 2, 1, 0)], 'shell'), .014 ), 'Chest')
    add(ball((0, -.148, 1.350), (.024, .018, .022), 'tie', 6, 4), 'Chest'); TW = chain('Chest', [(J['Tie'][0], (0, -.2, -1), .05, 'Tie')])
    ribbon(add, [(0, -.150, 1.335), (.0, -.160, 1.22), (.0, -.166, 1.09), (.0, -.168, 1.03)], (1, 0, 0), (.016, .034, .044, .004), 'tie', TW, .010)
    # neck and monitor
    add(rod((0, 0, 1.40), (0, 0, 1.50), .036, 'joint'), 'Neck'); c = V(0, 0, 1.605)
    add(shell(c + V(0, -.165, 0), c + V(0, .20, 0), [(0, .190, .130), (.05, .208, .148), (.42, .208, .148), (.50, .195, .135), (.86, .135, .100), (1, .115, .080)], lambda j, i: 'shell' if j < 3 else 'shell2', 12, 5.0), 'Head')
    add(poly(c + V(0, -.1665, 0), rrect(.182, .122, .03), 'dark'), 'Head'); add(poly(c + V(0, -.170, 0), rrect(.164, .104, .03), 'glow'), 'Head'); F = c + V(0, -.174, 0)
    add(poly(F + V(.070, 0, .026), rrect(.021, .036, .012), 'pup'), 'Off_Head')                                          # one eye open, the other one a tired ">"
    for a in (1, -1): add(poly(F + V(-.070, 0, .026 + a * .016), [(-.030, a * .022 - .009), (.026, -a * .012 - .009), (.026, -a * .012 + .009), (-.030, a * .022 + .009)], 'pup'), 'Off_Head')
    z = [(-.062, -.044), (-.030, -.062), (0, -.046), (.030, -.062), (.062, -.040)]
    for p, q in zip(z, z[1:]): add(poly(F, [(p[0], p[1] - .008), (q[0], q[1] - .008), (q[0], q[1] + .008), (p[0], p[1] + .008)], 'pup'), 'Off_Head')
    for s in (1, -1):   # the face of a crashed machine: two dim crosses
        for a in (1, -1): add(poly(F + V(s * .070, .0045, .010), [(-.034, -a * .034 - .008), (-.034, -a * .034 + .008), (.034, a * .034 + .008), (.034, a * .034 - .008)][::-1], 'dim'), 'Dead')
    for k in (-1, 0, 1): add(poly(c + V(0, .2015, k * .040), rrect(.075, .011, .004, 1), 'glow', True), 'Head')
    add(cable([(.10, .03, 1.745), (.105, .03, 1.79), (.135, .035, 1.825), (.185, .05, 1.83)], .008, 'joint'), 'Head'); add(ball((.195, .052, 1.832), .024, 'glow', 6, 4), 'Head')
    def side(S_, g):
        U, L_, H = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_; P = lambda b, t: pt(J, b, t)
        add(ball(P(U, 0), .062, 'joint', 8, 5), U); add(shell(P(U, .02), P(U, .55), [(0, .040, .050), (.15, .058, .064), (.8, .050, .056), (1, .036, .042)], 'shell', 6, 3), U); add(rod(P(U, .4), P(U, 1), .026, 'joint'), U)
        e = P(L_, 0); add(cyl(e - V(.034, 0, 0), e + V(.034, 0, 0), .036, 'steel'), L_); add(shell(P(L_, .12), P(L_, .92), [(0, .030, .034), (.15, .046, .050), (.8, .056, .060), (1, .046, .050)], 'shell', 6, 3), L_)
        zhand(add, J, S_, 1.12, 1.15, 'grip' if S_ == 'R' else 'relax', zone='joint')
        U, L_, F_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_, 'Foot_' + S_; add(shell(P(U, .02), P(U, .82), [(0, .046, .050), (.15, .066, .072), (.8, .054, .060), (1, .038, .044)], 'shell', 8), U); add(rod(P(U, .7), P(U, 1), .030, 'joint'), U)
        k = P(L_, 0); add(cyl(k - V(.044, 0, 0), k + V(.044, 0, 0), .042, 'steel'), L_); add(shell(P(L_, .10), P(L_, .90), [(0, .036, .040), (.12, .054, .060), (.75, .062, .066), (1, .048, .052)], 'shell2', 8), L_); add(rod(P(L_, .85), P(L_, 1.02), .026, 'joint'), L_)
        zshoe(add, J, S_, 1.08, 'shoe', big=1.3)
    mirror2(side)
    # a giant stapler
    d, t_, p_ = hand_axes(J, 'R'); q = lambda t, p: V(.078, t, .034 + p)
    st = [shell(q(-.13, .004), q(.27, .004), [(0, .020, .026), (.08, .026, .034), (.9, .026, .030), (1, .018, .020)], 'case', 8), shell(q(-.12, -.052), q(.27, -.062), [(0, .022, .010), (1, .024, .012)], 'steel', 6), cyl(q(-.12, -.055), q(-.12, .030), .026, 'steel', 6)]
    for p in st: add(to_hand(J, 'R', tilt(p), 1.12), 'Hand_R')
    body = finish_mesh(parts, PAL, rig, ao=.45, seed=2); rig.scaled['Dead'] = 0
    def move(t):   # stiff: every step is a small jolt, the heavy head lags behind
        y = C(t); j = max(0, C(2 * t - .16)) ** 3; return dict(hips=V(.040 * S(t + .02), -.01, -.045 - .025 * j), Hips=(3, 6 * S(t), -8 * y), Spine=(5, -5 * S(t), 4 * y), Chest=(7 + 3 * j, -4 * S(t), 9 * y), Neck=(-2, 5 * S(t - .08), 0), Head=(-4 + 8 * max(0, C(2 * t - .36)) ** 3, 9 * S(t - .12), -4 * y), foot_L=foot(t, 1, 1, 1.0, .01, 8), foot_R=foot(t + .5, 1, 1, 1.0, -.01, -8),
            hand_L=(.27 + .02 * S(t), -.34 + .03 * C(2 * t), 1.20 + .03 * S(t - .1)), pole_L=(.9, .6, -.6), Hand_L=(-28 + 6 * S(2 * t), 0, 0), hand_R=(-.36, -.20 - .07 * y, 1.02), pole_R=(-.6, 1, 0), blade_R=(-.10, -.85, .45), Tie=(-12 + 9 * C(2 * t - .2), 10 * S(t - .1), 0))
    M = flat(move(0)); rig.clip('Move', 1.2, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(Spine=(-4, 0, -12), Chest=(-8, 0, -18), Head=(-6, -8, 14), hips=(0, .05, -.04), hand_R=(-.34, -.05, 1.70), pole_R=(-1, .5, -.2), blade_R=(-.10, .25, .95), hand_L=(.26, -.36, 1.32), Tie=(-10, 0, 0))), (.50, dict(Hips=(12, 0, 6), Spine=(20, 0, 12), Chest=(22, 0, 16), Head=(-22, 8, -10), hips=(0, -.14, -.12), foot_L=(.02, -.32, 0, 0, 8), hand_R=(-.08, -.50, 1.14), blade_R=(.10, -.98, -.10), hand_L=(.34, .02, 1.12), Tie=(-50, 0, 0))), (.64, dict(hand_R=(-.06, -.48, 1.08))), (1, M)]), False)
    rig.clip('Death', .8, power_off(rig, die(M, J, 1, .15, dict(hand_L=(.50, -.02, 1.55), pole_L=(1, .1, -.5), hand_R=(-.50, -.10, 1.15), pole_R=(-1, .1, .4), blade_R=(-.9, -.2, .1), Tie=(20, 30, 0)))), False); return rig, [body], 1.83, (0, 0, 1.60)

# ================================================================ runner: courier robot on digitigrade legs
def dfoot(J, t, sc, tab, x=0, yaw=0, lift=1):
    """Foot channel for a long metatarsal: the table moves the toe pad, the ankle follows from the pitch."""
    y, z, p = interp(tab, t, True)[0]; r = V(*J['Foot_L'][0]) - V(*J['Foot_L'][1]); r[0] = 0; o = R3(p) @ r - r; return (x, y * sc + o[1], z * sc * lift + o[2], p, yaw)
def robot_runner():
    PAL = {**BASE, 'shell': ('#3a3f63', MATTE), 'shell2': ('#cfd0e4', MATTE), 'box': ('#ff4f9f', MATTE), 'box2': ('#b92b78', MATTE), 'glow': ('#ff8ad4', GLOW)}
    J = joints((.080, .01, .88), (.100, -.165, .60), (.100, .160, .30), (.100, .03, .015), (.150, .010, 1.275), (.262, .060, 1.07), (.350, -.060, .885), (0, .01, .91), (0, .005, 1.00), (0, -.005, 1.10), (0, -.02, 1.345), (0, -.045, 1.41), (0, -.05, 1.62))
    lamps(J, Head=(0, -.05, 1.515), Chest=(0, 0, 1.24)); rig = make_rig(J); parts, add = kit(J)
    T = Torso([(1.06, .070, .070, .070, .0, 3), (1.10, .098, .105, .085, 0, 3.5), (1.23, .140, .130, .095, -.005, 3.5), (1.31, .128, .095, .090, 0, 3.5), (1.35, .062, .050, .060, -.005, 3)])
    ztorso(add, J, T, [1.06, 1.10, 1.23, 1.31, 1.35], 10, 'shell', w=rigid('Chest')); add(cyl((0, 0, .93), (0, 0, 1.08), .042, 'joint', 6), 'Spine'); add(shell((0, .01, .82), (0, .01, .95), [(0, .040, .055), (.35, .098, .085), (.8, .092, .080), (1, .060, .058)], 'shell2', 8), 'Hips')
    add(poly((0, -.1385, 1.215), [(-.040, .035), (0, -.030), (.040, .035), (.040, .060), (0, -.004), (-.040, .060)], 'glow'), 'Chest')
    # delivery box on the back
    R = R3(-10); c = V(0, .225, 1.255); add(box(c, (.330, .235, .310), 'box', R, bevel=.022), 'Chest'); add(box(c + R @ V(0, 0, .150), (.350, .255, .050), 'box2', R, bevel=.014), 'Chest')
    for k in (0, 1): z = -.075 + k * .085; add(poly(c + R @ V(0, .1195, 0), [(-.105, z - .020), (0, z + .040), (.105, z - .020), (.105, z + .016), (0, z + .076), (-.105, z + .016)][::-1], 'glow', False, R), 'Chest')
    for s in (1, -1): add(poly(c + R @ V(s * .1665, 0, -.01), [(-.075, -.020), (.075, -.020), (.075, .020), (-.075, .020)], 'glow', s > 0, R @ R3(0, 0, 90)), 'Chest'); ribbon(add, [(s * .085, .12, 1.345), (s * .098, .01, 1.362), (s * .098, -.09, 1.315), (s * .100, -.125, 1.22)], (1, 0, 0), (.016,) * 4, 'box2', rigid('Chest'), .012)
    # head: a wedge with a visor and swept-back ears
    add(cyl((0, -.02, 1.33), (0, -.045, 1.45), .030, 'joint', 6), 'Neck'); h = V(0, -.05, 1.515)
    add(shell(h + V(0, -.185, -.030), h + V(0, .135, .030), [(0, .030, .022), (.10, .060, .046), (.45, .094, .082), (.80, .084, .078), (1, .048, .046)], 'shell2', 10, 2.6), 'Head')
    vz = [(-80, .012), (-45, .020), (0, .024), (45, .020), (80, .012)]
    for z_, k_ in (('dark', .985), ('glow', 1)): add(thicken(grid(np.array([[h + V(math.sin(math.radians(a)) * .100 * k_, .015 - math.cos(math.radians(a)) * .195 * k_, .014 + s * w * k_ + .03 * abs(a) / 80) for a, w in vz] for s in (-1, 1)]), z_, wrap=False, caps=(False, False), closed=False), .02), 'Head')
    for s in (1, -1): b = h + V(s * .075, .045, .045); add(shell(b, b + V(s * .055, .215, .150), [(0, .010, .024), (.3, .012, .034), (1, .003, .006)], lambda j, i: 'box', 6, 2), 'Head'); add(cyl(h + V(s * .070, .03, .01), h + V(s * .104, .03, .01), .036, 'joint', 8), 'Head')
    def side(S_, g):
        U, L_, H = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_; P = lambda b, t: pt(J, b, t)
        add(ball(P(U, 0), .043, 'joint', 6, 4), U); add(shell(P(U, .05), P(U, 1), [(0, .026, .034), (.3, .030, .038), (1, .018, .020)], 'shell', 6, 2.6), U); add(ball(P(L_, 0), .030, 'steel', 6, 4), L_)
        add(shell(P(L_, .02), P(L_, .95), [(0, .020, .024), (.25, .028, .044), (1, .020, .024)], lambda j, i: 'box' if j == 0 else 'shell2', 6, 2.6), L_); zhand(add, J, S_, 1.05, .85, curl=.9, zone='joint')
        U, L_, F_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_, 'Foot_' + S_; add(ball(P(U, 0), .050, 'joint', 6, 4), U); add(shell(P(U, .02), P(U, 1), [(0, .038, .062), (.35, .050, .078), (1, .024, .034)], 'shell', 8, 2.6), U)
        k = P(L_, 0); add(cyl(k - V(.032, 0, 0), k + V(.032, 0, 0), .040, 'box', 8), L_); add(shell(P(L_, .02), P(L_, 1), [(0, .022, .030), (.3, .034, .050), (1, .018, .022)], 'shell2', 8, 2.6), L_); add(cable([P(L_, .15) + V(0, .05, 0), P(L_, .5) + V(0, .055, -.035), P(L_, .9) + V(0, .03, -.02)], .010, 'joint', 4, 4), L_)
        a, b = V(*J[F_][0]), V(*J[F_][1]); add(cyl(a - V(.028, 0, 0), a + V(.028, 0, 0), .034, 'box', 8), F_); add(shell(a, b + V(0, .01, .03), [(0, .018, .022), (.4, .025, .034), (1, .020, .024)], 'shell', 6, 2.6), F_)
        for s in (-1, 1): add(shell(b + V(s * .012, .045, .022), b + V(s * .034, -.125, .008), [(0, .014, .018), (.45, .018, .020), (1, .008, .007)], 'joint', 6, 2.6), F_)
    mirror2(side); body = finish_mesh(parts, PAL, rig, ao=.45, seed=2)
    RT = [(0, -.30, .02, -10), (.12, -.08, 0, 0), (.32, .34, .03, 24), (.45, .46, .20, 48), (.62, .14, .34, 46), (.80, -.32, .28, 10), (.92, -.42, .10, -14), (1, -.30, .02, -10)]
    def move(t):
        y = C(t); return dict(hips=V(0, -.05, -.05 - .045 * C(2 * t - .24)), Hips=(20, 3 * S(t), -10 * y), Spine=(12, 0, 6 * y), Chest=(10, 4 * S(t), 11 * y), Neck=(-16, 0, -4 * y), Head=(-24, 5 * S(2 * t), -4 * y), foot_L=dfoot(J, t, .98, RT, -.02), foot_R=dfoot(J, t + .5, .98, RT, .02),
            hand_L=(.27, -.10 + .30 * y, 1.02 + .06 * abs(y)), pole_L=(.6, 1, .1), Hand_L=(0, 0, 0), hand_R=(-.27, -.10 - .30 * y, 1.02 + .06 * abs(y)), pole_R=(-.6, 1, .1), Hand_R=(0, 0, 0))
    M = flat(move(0)); F0 = [(0, 0, 0, 0), (1, 0, 0, 0)]; ft = lambda y, z, p, x, w: dfoot(J, 0, 1, [(0, y, z, p), (1, y, z, p)], x, w); rig.clip('Move', .5, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.26, dict(hips=(0, .04, -.20), Hips=(8, 0, 0), Spine=(2, 0, 0), Chest=(-8, 0, 0), Neck=(-6, 0, 0), Head=(-8, 0, 0), foot_L=ft(-.16, 0, 0, 0, 6), foot_R=ft(.22, .0, 18, 0, -8), hand_L=(.40, -.02, 1.48), pole_L=(1, .4, -.3), hand_R=(-.40, -.02, 1.48), pole_R=(-1, .4, -.3))),
        (.50, dict(hips=(0, -.22, -.12), Hips=(30, 0, 0), Spine=(18, 0, 0), Chest=(16, 0, 0), Neck=(-22, 0, 0), Head=(-28, 0, 0), foot_L=ft(-.34, 0, 0, 0, 6), foot_R=ft(.40, .02, 34, 0, -8), hand_L=(.05, -.42, 1.14), hand_R=(-.05, -.42, 1.08))), (.64, dict(hand_L=(.02, -.40, 1.02), hand_R=(-.02, -.40, .98))), (1, M)]), False)
    D = die(M, J, -1, .15, dict(foot_L=(.06, .34, -.10, 70, 14), foot_R=(-.05, .42, -.10, 74, -10), hand_L=(.36, -.10, 1.56), pole_L=(1, .2, 0), hand_R=(-.42, -.04, 1.30), pole_R=(-1, .2, .5))); rig.clip('Death', .8, power_off(rig, D), False); return rig, [body], 1.72, (0, -.05, 1.52)

# ================================================================ brute: loader with fists like crates
def robot_brute():
    PAL = {**BASE, 'shell': ('#f2a11c', MATTE), 'shell2': ('#575b7c', MATTE), 'haz': ('#ffd23a', MATTE), 'glow': ('#ff7a2e', GLOW), 'joint': ('#33344a', GLOSS), 'fist': ('#f2a11c', MATTE)}
    J = joints((.21, 0, .92), (.235, -.06, .54), (.24, .03, .16), (.25, -.22, .04), (.54, .02, 1.84), (.74, .08, 1.44), (.80, -.04, 1.06), (0, 0, 1.00), (0, 0, 1.18), (0, 0, 1.36), (0, -.16, 1.98), (0, -.20, 2.04), (0, -.20, 2.40), hand=.25)
    lamps(J, Head=(0, -.235, 2.10), Chest=(0, .10, 1.80), Hand_L=(.86, -.10, .86), Hand_R=(-.86, -.10, .86)); rig = make_rig(J); rig.sheet_w = 520; parts, add = kit(J)
    T = Torso([(1.32, .24, .20, .20, 0, 4), (1.40, .32, .27, .27, 0, 4.5), (1.66, .43, .34, .36, 0, 5), (1.94, .45, .33, .38, 0, 5), (2.03, .38, .25, .32, .01, 4.5), (2.05, .30, .18, .25, .01, 4)])
    ztorso(add, J, T, [1.32, 1.40, 1.66, 1.94, 2.03, 2.05], 12, lambda j, i: 'shell2' if j == 0 else 'shell', w=rigid('Chest'))
    add(shell((0, 0, 1.02), (0, 0, 1.36), [(0, .17, .15), (.2, .21, .18), (.4, .16, .14), (.6, .21, .18), (.8, .16, .14), (1, .20, .17)], 'joint', 8, 2.6), chain('Hips', [((0, 0, 1.14), (0, 0, 1), .08, 'Spine'), ((0, 0, 1.30), (0, 0, 1), .06, 'Chest')])); add(shell((0, 0, .78), (0, 0, 1.06), [(0, .17, .16), (.25, .29, .22), (.8, .29, .22), (1, .22, .17)], 'shell2', 8, 5), 'Hips')
    def hazard(c, w, h, d, n=7, wt='Chest'):   # slanted black and yellow bar
        p = shell(V(*c) - V(w, 0, 0), V(*c) + V(w, 0, 0), [(k / n, d, h) for k in range(n + 1)], lambda j, i: 'dark' if j % 2 else 'haz', 4, 2, (0, 1, 0)); o = V(*c); q = p.v - o; a = math.pi / 4
        p.v = np.c_[q[:, 0], (q[:, 1] / d + q[:, 2] / h) * d * .5, 0 * q[:, 0]] + o; s = np.sign(q[:, 1] / d - q[:, 2] / h + 1e-9); t = (q[:, 1] / d - q[:, 2] / h)
        p.v[:, 1] = o[1] + (q[:, 1] / d + q[:, 2] / h) * d; p.v[:, 2] = o[2] + (q[:, 2] / h - q[:, 1] / d) * h; ends = np.abs(np.abs(q[:, 0]) - w) < 1e-6; p.v[:, 0] += np.where(ends, 0, (p.v[:, 2] - o[2]) * .9); add(p, wt)
    hazard((0, -.335, 1.50), .30, .038, .030); hazard((0, .400, 1.50), .30, .045, .035)
    # counterweight, exhausts, beacon: the view from behind
    add(box((0, .42, 1.77), (.56, .16, .34), 'joint', bevel=.045), 'Chest')
    for k in (-1, 0, 1): add(poly((0, .5015, 1.77 + k * .085), rrect(.19, .024, .01, 1), 'glow', True), 'Chest')
    for s in (1, -1): add(cyl((s * .33, .33, 1.95), (s * .35, .36, 2.30), .050, 'steel', 8), 'Chest'); add(cyl((s * .35, .36, 2.27), (s * .355, .367, 2.33), .064, 'dark'), 'Chest')
    add(cyl((0, .16, 2.02), (0, .16, 2.10), .085, 'joint'), 'Chest'); add(cyl((0, .16, 2.09), (0, .16, 2.235), .066, 'glow', 8, .5), 'Chest')
    # small head behind a roll cage
    h = V(0, -.235, 2.10); add(rod((0, -.16, 1.95), (0, -.20, 2.06), .10, 'joint', 8), 'Neck'); add(shell(h + V(0, 0, -.09), h + V(0, .0, .115), [(0, .10, .10), (.15, .140, .130), (.7, .135, .125), (1, .08, .075)], 'shell2', 8, 3.5), 'Head')
    add(box(h + V(0, -.128, .018), (.235, .03, .070), 'dark', bevel=.012), 'Head'); add(poly(h + V(0, -.146, .018), [(-.100, -.016), (.100, -.016), (.100, .008), (.030, .020), (-.030, .020), (-.100, .008)], 'glow'), 'Head')
    for s in (1, -1): add(tube([(s * .19, -.27, 1.97, .020, .020), (s * .19, -.42, 2.06, .020, .020), (s * .175, -.40, 2.27, .020, .020), (s * .165, -.20, 2.335, .020, .020), (s * .17, .02, 2.03, .020, .020)], 4, 6, 'joint', side=(1, 0, 0), round_=(0, 0)), 'Chest')
    for y, z in ((-.40, 2.27), (-.20, 2.335)): add(cyl((-.17, y, z), (.17, y, z), .020, 'joint', 4), 'Chest')
    def side(S_, g):
        U, L_, H = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_; P = lambda b, t: pt(J, b, t); s0 = P(U, 0)
        add(shell(s0 + V(-g * .13, 0, .05), s0 + V(g * .15, 0, .02), [(0, .15, .13), (.15, .20, .17), (.75, .19, .16), (1, .12, .10)], lambda j, i: 'shell', 8, 4, (0, 1, 0)), U); add(rod(P(U, .1), P(U, 1), .085, 'joint', 8), U)
        for y in (-.10, .10): add(rod(P(U, .25) + V(0, y, 0), P(U, .95) + V(0, y, 0), .024, 'steel', 5), U)
        e = P(L_, 0); add(cyl(e - V(.115, 0, 0), e + V(.115, 0, 0), .105, 'shell2'), L_); add(shell(P(L_, .12), P(L_, 1.0), [(0, .10, .11), (.15, .145, .155), (.85, .185, .195), (1, .15, .16)], 'shell', 8, 4.5), L_)
        w = P(H, 0); d, t, p = hand_axes(J, S_); R = np.c_[t, p, d]; k = g   # crate fist: palm looks inwards, knuckles glow
        add(rod(w - d * .05, w + d * .08, .10, 'joint', 8), H); add(box(w + d * .19, (.36, .32, .24), 'fist', R, bevel=.045), H)
        for i in (-1, 0, 1): add(box(w + d * .335 + t * i * .122 + p * .01, (.108, .27, .16), 'joint', R, bevel=.03), H); add(poly(w + d * .4155 + t * i * .122 + p * .01, rrect(.034, .085, .015, 1), 'glow', False, np.c_[t, -d, p * (1 if S_ == 'L' else 1)]), H)
        add(box(w + d * .23 + t * .215 + p * .06, (.09, .13, .22), 'joint', R, bevel=.03), H)
        U, L_, F_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_, 'Foot_' + S_; add(cyl(P(U, 0) - V(.09, 0, 0), P(U, 0) + V(.09, 0, 0), .125, 'joint', 8), U); add(shell(P(U, .1), P(U, 1), [(0, .11, .12), (.2, .125, .14), (1, .085, .095)], 'shell', 8, 4), U)
        q = P(L_, 0); add(cyl(q - V(.105, 0, 0), q + V(.105, 0, 0), .10, 'joint', 8), L_); add(shell(P(L_, .1), P(L_, .95), [(0, .10, .11), (.2, .135, .145), (.85, .165, .175), (1, .13, .14)], 'shell2', 8, 4.5), L_)
        a = P(F_, 0); add(box((a[0] + g * .01, a[1] - .085, .085), (.31, .46, .17), 'joint', bevel=.045, taper=.86), F_); add(box((a[0] + g * .01, a[1] - .30, .06), (.27, .08, .10), 'haz', bevel=.02), F_)
    mirror2(side)
    body = finish_mesh(parts, PAL, rig, ao=.45, ao_dist=.35, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.08 * S(t + .02), 0, -.02 - .035 * C(2 * t - .16)), Hips=(3, 6 * S(t), -9 * y), Spine=(4, -5 * S(t), 5 * y), Chest=(5, -7 * S(t), 11 * y), Neck=(0, 0, -4 * y), Head=(-6, 4 * S(t), -6 * y), foot_L=foot(t, 1.25, 1, 1.35, .03, 12), foot_R=foot(t + .5, 1.25, 1, 1.35, -.03, -12),
            hand_L=(.80, -.20 + .26 * y, 1.14), pole_L=(1, .5, 0), Hand_L=(-14, 0, 0), hand_R=(-.80, -.20 - .26 * y, 1.14), pole_R=(-1, .5, 0), Hand_R=(-14, 0, 0))
    M = flat(move(0)); rig.clip('Move', 1.3, move, True); UP = dict(hips=(0, .12, .02), Hips=(-8, 0, 0), Spine=(-12, 0, 0), Chest=(-15, 0, 0), Neck=(8, 0, 0), Head=(6, 0, 0), foot_L=(.06, -.20, 0, 0, 12), foot_R=(-.06, .16, 0, 0, -12), hand_L=(.50, -.20, 2.60), pole_L=(1, .2, -.2), hand_R=(-.50, -.20, 2.60), pole_R=(-1, .2, -.2), Hand_L=(0, 0, 0), Hand_R=(0, 0, 0))
    # wind-up: both crates go up early and hang there, so it reads from far away
    rig.clip('Attack', .7, keyed([(0, M), (.22, UP), (.36, dict(hips=(0, .14, .03), Chest=(-19, 0, 0), hand_L=(.48, -.10, 2.64), hand_R=(-.48, -.10, 2.64))), (.50, dict(hips=(0, -.12, -.22), Hips=(18, 0, 0), Spine=(20, 0, 0), Chest=(20, 0, 0), Neck=(-16, 0, 0), Head=(-18, 0, 0), hand_L=(.34, -.80, 1.50), hand_R=(-.34, -.80, 1.50))), (.68, dict(hips=(0, -.12, -.24))), (1, M)]), False)
    rig.clip('Death', .8, power_off(rig, die(M, J, -1, .36, dict(hand_L=(.95, -.12, 2.20), pole_L=(1, .2, 0), hand_R=(-1.0, -.10, 1.60), pole_R=(-1, .2, .5)))), False); return rig, [body], 2.33, (0, -.2, 2.10)

# ================================================================ spitter: repair robot, lobs hot sealant from a tank on its back
def robot_spitter():
    PAL = {**BASE, 'shell': ('#23857f', MATTE), 'shell2': ('#d5d3c4', MATTE), 'glow': ('#c6ff5a', GLOW), 'rim': ('#c8cbe0', GLOSS), 'red': ('#d8483a', MATTE)}
    J = joints((.120, .01, .62), (.140, -.03, .36), (.140, .03, .09), (.15, -.14, .03), (.270, .02, 1.095), (.400, .06, .92), (.480, -.05, .74), (0, .01, .68), (0, .01, .78), (0, .01, .88), (0, -.02, 1.23), (0, -.03, 1.30), (0, -.03, 1.60))
    lamps(J, Head=(0, -.03, 1.43)); J['Blob'] = (tuple(pt(J, 'Hand_R', .55)), tuple(pt(J, 'Hand_R', .85)), 'LowerArm_R'); rig = make_rig(J); rig.sheet_w = 520; parts, add = kit(J)
    T = Torso([(.66, .15, .15, .14, 0, 2.4), (.71, .225, .215, .19, 0, 2.4), (.78, .245, .235, .205, 0, 2.4), (.80, .262, .25, .22, 0, 2.4), (.84, .262, .25, .22, 0, 2.4), (.86, .248, .238, .207, 0, 2.4), (1.10, .238, .22, .195, 0, 2.4), (1.18, .19, .17, .155, 0, 2.4), (1.22, .11, .10, .10, 0, 2.4)])
    ztorso(add, J, T, [.66, .71, .78, .80, .84, .86, 1.10, 1.18, 1.22], 12, lambda j, i: 'rim' if j == 3 else 'joint' if j == 0 else 'shell', w=chain('Spine', [((0, 0, .84), (0, 0, 1), .06, 'Chest')])); add(shell((0, .01, .54), (0, .01, .70), [(0, .10, .10), (.4, .17, .14), (1, .15, .13)], 'joint', 8, 3), 'Hips')
    # belly: round gauge and valve wheel; back: the glowing tank
    add(cyl((0, -.215, 1.01), (0, -.262, 1.01), .088, 'rim', 10), 'Chest'); add(poly((0, -.2635, 1.01), [(math.cos(q) * .066, math.sin(q) * .066) for q in np.linspace(0, tau, 10, endpoint=False)], 'shell2'), 'Chest'); add(poly((0, -.267, 1.01), [(-.012, -.010), (.010, -.014), (.046, .040)], 'red'), 'Chest')
    k = V(0, .285, .99); add(shell(k - V(0, 0, .19), k + V(0, 0, .19), [(0, .10, .10), (.12, .150, .130), (.5, .165, .142), (.88, .150, .130), (1, .10, .10)], 'glow', 10, 2, cap=(.0, .0)), 'Chest')
    for z in (-.20, 0, .20): w = .182 if z == 0 else .150; add(shell(k + V(0, 0, z - .026), k + V(0, 0, z + .026), [(0, w - .016, w * .87 - .016), (.5, w, w * .87), (1, w - .016, w * .87 - .016)], 'rim', 10, 2), 'Chest')
    add(cyl(k + V(0, 0, .20), k + V(0, 0, .285), .045, 'red', 6), 'Chest')
    # head: welding mask tipped up over one big eye
    add(cyl((0, -.01, 1.20), (0, -.03, 1.33), .055, 'joint', 8), 'Neck'); h = V(0, -.03, 1.43); add(shell(h + V(0, -.10, 0), h + V(0, .12, 0), [(0, .115, .100), (.12, .135, .118), (.75, .130, .115), (1, .085, .075)], 'shell2', 10, 3), 'Head')
    add(cyl(h + V(0, -.09, .0), h + V(0, -.175, -.005), .092, 'joint', 10), 'Head'); add(ball(h + V(0, -.165, -.005), (.074, .040, .074), 'glow', 10, 5), 'Head'); add(poly(h + V(.012, -.207, .004), [(math.cos(q) * .026, math.sin(q) * .030) for q in np.linspace(0, tau, 8, endpoint=False)], 'pup'), 'Off_Head')
    a = np.radians((-100, -55, -20, 20, 55, 100)); vr = [(.070, .148, .150, .0), (.100, .156, .215, -.01), (.205, .150, .235, -.01), (.245, .105, .165, .0), (.250, .030, .05, .0)]   # visor tipped up, hinged at the ears
    vp = [[h + V(math.sin(q) * w, .03 + y - math.cos(q) * d, z + .012 * math.cos(q)) for q in a] for z, w, d, y in vr]; add(thicken(grid(np.array(vp), 'shell', wrap=False, caps=(False, False), closed=False), .014), 'Head')
    q = [V(*vp[r][c]) + V(0, -.004, 0) for r, c in ((1, 2), (1, 3), (2, 3), (2, 2))]; m = sum(q) / 4; add(Part([m + (x - m) * .82 for x in q], [(0, 1, 2, 3)], 'dark', False), 'Head')
    for s in (1, -1): add(cyl(h + V(s * .115, .02, .06), h + V(s * .172, .02, .06), .038, 'red'), 'Head')
    def side(S_, g):
        U, L_, H = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_; P = lambda b, t: pt(J, b, t); w = P(H, 0); d, t, p = hand_axes(J, S_)
        add(ball(P(U, 0), .072, 'joint', 8, 5), U); add(rod(P(U, .1), P(U, 1), .042, 'joint'), U); add(cyl(P(L_, 0) - V(.045, 0, 0), P(L_, 0) + V(.045, 0, 0), .052, 'rim'), L_)
        if S_ == 'R':   # mortar arm fed by a hose from the tank
            add(shell(P(L_, .08), w + d * .20, [(0, .050, .050), (.2, .072, .072), (.62, .080, .080), (.70, .098, .098), (.95, .108, .108), (1, .095, .095)], lambda j, i: 'rim' if j >= 3 else 'shell', 10, 2), L_); add(ball(w + d * .20, (.082, .082, .082), 'glow', 8, 6), 'Blob'); parts[-2].z[-10:] = ['dark'] * 10
            add(cable([(-.13, .30, 1.10), (-.27, .26, 1.20), P(U, .5) + V(-.07, .08, .06), P(L_, .05) + V(-.03, .12, .02), P(L_, .5) + V(-.02, .06, 0)], .024, 'red', 5, 8), chain('Chest', [((-.24, .1, 1.1), (-1, 0, -.4), .06, U), (P(L_, 0), (0, -.4, -1), .06, L_)]))
        else:   # spanner hand
            add(shell(P(L_, .08), P(L_, 1), [(0, .040, .040), (.2, .058, .062), (.85, .064, .068), (1, .045, .048)], 'shell', 8, 3), L_); R = np.c_[t, p, d]
            o = [(-.035, -.02), (.035, -.02), (.040, .06), (.095, .11), (.100, .20), (.060, .235), (.050, .15), (0, .115), (-.050, .15), (-.060, .235), (-.100, .20), (-.095, .11), (-.040, .06)]; n = len(o)
            v = [w + t * x + d * z + p * (s * .022) for s in (-1, 1) for x, z in o]; q = [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]; tri = [(0, 1, 2, 12), (2, 3, 7, 12), (3, 4, 5, 6), (3, 6, 7), (12, 7, 11), (11, 7, 8), (11, 8, 9, 10)]
            add(Part(v, [c[::-1] for c in tri] + [tuple(i + n for i in c) for c in tri] + q[2:], 'rim'), H); add(cyl(w - d * .03, w + d * .03, .05, 'joint', 8), H)
        U, L_, F_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_, 'Foot_' + S_; add(rod(P(U, 0), P(U, 1), .048, 'joint', 8), U); q = P(L_, 0); add(cyl(q - V(.055, 0, 0), q + V(.055, 0, 0), .058, 'rim'), L_)
        add(shell(P(L_, .12), P(L_, .95), [(0, .058, .062), (.2, .078, .084), (.85, .092, .098), (1, .072, .078)], 'shell', 8, 3.5), L_); a = P(F_, 0); add(box((a[0] + g * .01, a[1] - .05, .050), (.185, .270, .10), 'joint', bevel=.028, taper=.85), F_)
    mirror2(side); body = finish_mesh(parts, PAL, rig, ao=.45, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.055 * S(t + .02), 0, -.02 + .018 * C(2 * t - .1)), Hips=(0, 9 * S(t), -10 * y), Spine=(2, -5 * S(t), 5 * y), Chest=(3, -6 * S(t), 7 * y), Neck=(0, 0, 0), Head=(2, 8 * S(t - .1), 10 * S(t)), foot_L=foot(t, .62, 1, 1.0, .02, 16), foot_R=foot(t + .5, .62, 1, 1.0, -.02, -16),
            hand_L=(.47, -.14 + .12 * y, .84), pole_L=(1, .8, 0), Hand_L=(-20, 0, 0), hand_R=(-.42, -.24 - .05 * y, .90), pole_R=(-1, .6, -.2), Hand_R=(0, 0, 0))
    M = flat(move(0)); rig.clip('Move', 1.1, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.30, dict(hips=(0, .08, -.06), Hips=(-8, 0, -10), Spine=(-10, 0, -10), Chest=(-12, 0, -16), Neck=(4, 0, 10), Head=(4, 0, 18), foot_L=(.03, -.12, 0, 0, 16), foot_R=(-.03, .12, 0, 0, -20), hand_R=(-.42, .22, 1.40), pole_R=(-1, -.3, -.4), hand_L=(.42, -.34, 1.16))), (.50, dict(hips=(0, -.10, -.06), Hips=(10, 0, 8), Spine=(12, 0, 8), Chest=(12, 0, 14), Neck=(-6, 0, -8), Head=(-10, 0, -12), hand_R=(-.27, -.42, 1.38), pole_R=(-1, .1, -.6), hand_L=(.48, .10, .90), scale_Blob=1)), (.54, dict(scale_Blob=0)), (.64, dict(hips=(0, -.04, -.08), hand_R=(-.27, -.36, 1.44))), (.74, dict(scale_Blob=0)), (.96, dict(scale_Blob=1)), (1, M)]), False)
    rig.clip('Death', .8, power_off(rig, die(M, J, 1, .30, dict(hand_L=(.60, -.02, 1.20), pole_L=(1, .1, -.5), hand_R=(-.58, .0, .92), pole_R=(-1, .1, .4)))), False); return rig, [body], 1.70, (0, -.05, 1.44)

# ================================================================ boss: the Chief Executive
def robot_boss():
    PAL = {**BASE, 'coat': ('#1d1a2c', GLOSS), 'coat2': ('#3b355c', MATTE), 'lapel': ('#4a4470', GLOSS), 'shirt': ('#e9e6f2', MATTE), 'mask': ('#efeaf4', GLOSS), 'gold': ('#f0bd4a', GLOSS), 'glow': ('#ff4a3d', GLOW), 'joint': ('#565a78', GLOSS), 'glass': ('#39345c', GLOSS)}
    J = joints((.26, 0, 2.30), (.29, -.05, 1.26), (.30, .05, .22), (.33, -.38, .06), (.60, .02, 3.64), (.92, .10, 2.98), (1.10, -.06, 2.34), (0, 0, 2.42), (0, 0, 2.66), (0, 0, 2.96), (0, -.02, 3.92), (0, -.05, 4.08), (0, -.05, 4.85), hand=.42, extra={'Tail': ((0, .26, 2.62), (0, .44, 1.20), 'Hips')})
    lamps(J, Head=(0, -.05, 4.40), Chest=(0, .10, 3.30)); rig = make_rig(J); rig.sheet_w = 500; parts, add = kit(J); CH = rigid('Chest')
    # jacket: a long V with a bare mechanical waist under it
    T = Torso([(2.90, .27, .22, .20, 0, 2.6), (2.98, .33, .27, .24, 0, 2.6), (3.25, .43, .33, .29, 0, 2.8), (3.55, .53, .34, .32, .01, 3.0), (3.72, .53, .28, .30, .02, 3.0), (3.82, .38, .20, .23, .02, 2.6), (3.88, .20, .15, .17, .01, 2.2)]); n = 28; zs = [2.90, 2.98, 3.11, 3.25, 3.40, 3.55, 3.66, 3.74, 3.82, 3.88]
    def zn(j, i): d = min(i, n - 1 - i); return 'shirt' if d < (j - .5) * .75 or j >= 8 else 'coat'
    ztorso(add, J, T, zs, n, zn, w=CH, warp=.45); BW = chain('Hips', [((0, 0, 2.62), (0, 0, 1), .10, 'Spine'), ((0, 0, 2.90), (0, 0, 1), .06, 'Chest')])
    rb = [(t, .165 + .035 * (k % 2), .145 + .032 * (k % 2)) for k, t in enumerate(np.linspace(0, 1, 11))]; add(shell((0, 0, 2.48), (0, 0, 2.95), rb, lambda j, i: 'gold' if j in (3, 4) else 'joint', 14, 2.2), BW)
    add(shell((0, 0, 2.14), (0, 0, 2.54), [(0, .16, .15), (.2, .32, .24), (.55, .34, .26), (.9, .27, .22), (1, .21, .18)], 'coat', 16, 2.8), 'Hips')
    for s in (1, -1):
        t = lambda d: math.radians(d) if s == 1 else tau - math.radians(d)   # lapels
        add(thicken(grid(np.array([[on(T, t(a - w * o), z, .035 + .02 * (1 - o)) for o in (0, .5, 1)] for z, a, w in ((2.99, 9, 6), (3.20, 24, 18), (3.42, 40, 25), (3.55, 47, 26), (3.60, 40, 12), (3.72, 46, 14), (3.82, 56, 14))]), 'lapel', wrap=False, caps=(False, False), closed=False), .03), CH)
        # pointed shoulder blades with a gold edge
        for z0, o, zz in ((3.70, 0, 'coat'), (3.755, .03, 'gold')): add(shell((s * .34, .03, z0 + .10 - o), (s * (1.06 - o), .06, z0 + .12 - o * 1.4), [(0, .20, .075), (.35, .27, .085), (.75, .17, .055), (1, .02, .012)] if zz == 'coat' else [(0, .21, .03), (.35, .285, .03), (.75, .185, .024), (1, .03, .012)], zz, 8, 2.6, (0, 1, 0)), CH)
        add(thicken(grid(np.array([[V(s * x, y, z) for x, y, z in r] for r in (((.07, -.22, 3.80), (.23, -.10, 3.86), (.25, .12, 3.88)), ((.10, -.24, 3.93), (.29, -.11, 4.05), (.30, .16, 4.14)))]), 'coat', wrap=False, caps=(False, False), closed=False), .035), CH)   # stand-up collar
    ribbon(add, [on(T, 0, z, o) for z, o in ((3.80, .03), (3.70, .045), (3.45, .05), (3.20, .05), (3.05, .055), (2.93, .10))], (1, 0, 0), (.050, .036, .062, .085, .098, .006), 'glow', CH, .03); add(box(on(T, 0, 3.42, .065), (.20, .035, .035), 'gold', bevel=.01), CH)
    # growth chart on the back: five glass towers, each higher than the last
    for k in range(5):
        x = .42 - k * .21; top = 3.62 + .245 * k; z0 = 2.98 + .02 * abs(k - 2); y = .43 - .025 * abs(k - 2); c = V(x, y, (z0 + top) / 2); add(box(c, (.150, .150, top - z0), 'glass', bevel=.025), CH); add(box((x, y, top + .035), (.166, .166, .075), 'glow', bevel=.022), CH)
        for q in range(2 + k): add(poly((x, y + .0765, z0 + .12 + q * .16), rrect(.045, .022, .006, 1), 'glow', True), CH)
    add(box((0, .37, 3.02), (1.06, .17, .10), 'gold', bevel=.03), CH)
    # coat tails: overlapping lacquer blades
    TW = chain('Hips', [(J['Tail'][0], (0, .1, -1), .12, 'Tail')])
    for x, w, l, y in ((-.27, .125, 1.02, .0), (.27, .125, 1.02, .0), (-.10, .125, 1.42, .05), (.10, .125, 1.42, .05)):
        add(shell((x * .75, .22 + y, 2.56), (x * 1.25, .42 + y, 2.56 - l), [(0, w * .8, .030), (.12, w, .034), (.72, w * 1.15, .026), (.88, w * .72, .020), (1, w * .08, .008)], lambda j, i: 'coat2' if j == 0 else 'coat', 8, 3), TW)
        add(shell((x * 1.13, .356 + y, 2.56 - l * .60), (x * 1.18, .378 + y, 2.56 - l * .71), [(0, w * 1.19, .040), (1, w * 1.19, .040)], 'gold', 8, 3), TW)
    # neck, porcelain mask, lacquer hair
    add(shell((0, -.01, 3.84), (0, -.05, 4.14), [(k / 6, .105 + .018 * (k % 2), .105 + .018 * (k % 2)) for k in range(7)], 'joint', 12, 2), chain('Chest', [(J['Neck'][0], (0, 0, 1), .05, 'Neck'), (J['Head'][0], (0, 0, 1), .04, 'Head')])); h = V(0, -.06, 4.06); H = .74
    k = [(0, .055, .18, .02), (.05, .10, .225, .08), (.16, .150, .235, .15), (.32, .192, .232, .20), (.50, .212, .235, .23), (.66, .212, .235, .245), (.80, .190, .205, .230), (.92, .125, .135, .165), (1, .04, .04, .06)]; us = (0, .05, .12, .20, .29, .37, .44, .50, .56, .62, .70, .80, .90, .97, 1); cs = np.r_[0, 9, 20, 33, 48, 66, 90, 120, 150, 180]; th = np.radians(np.r_[cs, 360 - cs[1:-1][::-1]]); G = []
    for u in us:
        r = []; a, bf, bb = interp(k, u)[0]
        for t in th: x, y = spt(t, a, bf, bb, 0, 2.3); f = float(sstep(.03, -.10, y)); r.append(h + V(x, y - f * (.055 * gauss(x, .022) * sstep(.33, .39, u) * sstep(.66, .50, u) - .030 * gauss(abs(x) - .092, .05) * gauss(u - .555, .045) + .022 * gauss(u - .64, .03) * gauss(abs(x) - .08, .07)), u * H))
        G.append(r)
    mk = grid(np.array(G), lambda j, i: 'mask' if min(i, len(th) - 1 - i) < 7 else 'coat2'); add(mk, 'Head'); FB = bvh(mk)
    for s in (1, -1):   # narrow eyes, a seam down each cheek, ear discs
        e = lambda x: h[2] + .553 * H + .050 * (abs(x) - .04); x0, x1 = (.040, .152) if s > 0 else (-.152, -.040); w = lambda x: .026 * math.sin(math.pi * min(1, max(0, (abs(x) - .035) / .122))) ** .6
        add(decal(FB, x0 - .012, x1 + .012, lambda x: e(x) + .034, lambda x: e(x) - .034, 7, 5, 'coat', .004), 'Head'); add(decal(FB, x0, x1, lambda x: e(x) + w(x) + .001, lambda x: e(x) - w(x) * .8 - .001, 9, 3, 'glow', .014), 'Head')
        add(decal(FB, s * .118 - .006, s * .118 + .006, lambda x: h[2] + .47 * H, lambda x: h[2] + .16 * H, 2, 5, 'gold', .004), 'Head'); add(cyl(h + V(s * .185, .02, .50 * H), h + V(s * .245, .02, .50 * H), .075, 'gold', 12), 'Head'); add(cyl(h + V(s * .235, .02, .50 * H), h + V(s * .256, .02, .50 * H), .042, 'glow', 10), 'Head')
    add(decal(FB, -.070, .070, lambda x: h[2] + H * (.232 + .10 * x + .9 * x * x) + .006, lambda x: h[2] + H * (.232 + .10 * x + .9 * x * x) - .006, 9, 2, 'coat', .005), 'Head')   # a polite one-sided smile
    for i, (x, w, up) in enumerate(((-.165, .052, .0), (-.085, .060, .035), (.0, .062, .050), (.085, .060, .035), (.165, .052, .0))):   # slicked-back plates
        add(tube([(x * .82, h[1] - .205 + abs(x) * .35, h[2] + .72 * H, w * .75, .020), (x * .95, h[1] - .150 + abs(x) * .3, h[2] + .90 * H + up * .6, w, .036), (x, h[1] + .05, h[2] + 1.0 * H + up - abs(x) * .28, w, .040), (x * .95, h[1] + .25, h[2] + .86 * H + up * .6, w * .85, .034), (x * .7, h[1] + .36, h[2] + .62 * H, w * .25, .012)], 6, 8, 'coat', side=(1, 0, 0), round_=(0, 0)), 'Head')
    def side(S_, g):
        U, L_, H_ = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_; P = lambda b, t: pt(J, b, t)
        add(ball(P(U, 0), .150, 'joint', 12, 7), U); add(shell(P(U, .06), P(U, .92), [(0, .100, .115), (.12, .135, .150), (.6, .118, .130), (1, .082, .090)], 'coat', 12, 2.5), U); e = P(L_, 0); add(ball(e, .098, 'gold', 10, 6), L_)
        add(shell(P(L_, .06), P(L_, .80), [(0, .080, .088), (.15, .112, .122), (.8, .128, .138), (1, .118, .126)], 'coat', 12, 2.5), L_); add(shell(P(L_, .78), P(L_, .93), [(0, .11, .115), (.15, .130, .140), (.9, .134, .144), (1, .10, .105)], 'shirt', 12, 2.5), L_); add(ball(P(L_, .86) + V(g * .125, 0, .02), .030, 'glow', 6, 4), L_)
        zhand(add, J, S_, 2.9, 1.0, 'grip' if S_ == 'R' else 'relax', 10, 6, 'mask', curl=.8)
        U, L_, F_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_, 'Foot_' + S_; add(ball(P(U, 0), .155, 'joint', 10, 6), U); add(shell(P(U, .02), P(U, .93), [(0, .125, .145), (.12, .160, .185), (.55, .138, .155), (1, .088, .098)], 'coat2', 12, 2.4), U)
        q = P(L_, 0); add(cyl(q - V(.115, 0, 0), q + V(.115, 0, 0), .105, 'gold', 12), L_); add(shell(P(L_, .06), P(L_, .97), [(0, .088, .096), (.15, .118, .132), (.40, .120, .140), (.92, .098, .108), (1, .080, .088)], 'coat2', 12, 2.4), L_)
        add(shell(P(L_, .13) + V(0, -.115, 0), P(L_, .90) + V(0, -.095, 0), [(0, .010, .028), (.5, .026, .036), (1, .010, .028)], 'gold', 4, 2), L_); zshoe(add, J, S_, 2.75, 'coat', 12, .95)
    mirror2(side)
    # a fountain pen as tall as a man: nib up like a spear
    c0 = V(.078, 0, .034); U = 2.9; pen = lambda k, z, n=12: shell(c0 + V(0, k[0][0], 0), c0 + V(0, k[-1][0], 0), [((a - k[0][0]) / (k[-1][0] - k[0][0]), r, r) for a, r in k], z, n, 2, (1, 0, 0))
    PN = [pen([(-.34, .018), (-.325, .026), (-.20, .030), (.30, .031), (.44, .026)], 'coat'), pen([(-.352, .012), (-.345, .024), (-.325, .029), (-.315, .024)], 'gold', 10), pen([(.12, .028), (.125, .036), (.15, .036), (.155, .028)], 'gold'), pen([(.425, .022), (.43, .029), (.455, .029), (.46, .022)], 'gold')]
    PN.append(grid(np.array([[c0 + V(math.cos(q) * w, y, math.sin(q) * w * .38) for q in np.linspace(0, tau, 8, endpoint=False)] for y, w in ((.45, .020), (.48, .034), (.53, .046), (.58, .036), (.66, .010), (.685, .002))]), 'gold'))
    for s in (1, -1): PN.append(Part([c0 + V(x, y, s * z) for x, y, z in ((-.005, .52, .0195), (.005, .52, .0195), (.004, .64, .0095), (-.004, .64, .0095))], [(0, 1, 2, 3)[::s]], 'glow', False)); PN.append(ball(c0 + V(0, .515, s * .0165), (.0125, .0125, .004), 'glow', 8, 4))
    PN.append(box(c0 + V(0, -.12, -.040), (.014, .20, .010), 'gold', bevel=.003))
    for p in PN: add(to_hand(J, 'R', tilt(p), U), 'Hand_R')
    body = finish_mesh(parts, PAL, rig, ao=.5, ao_dist=.55, seed=2); s0, s1, r = V(.56, .03, 2.80), V(*J['UpperArm_L'][0]), 1.22
    def h_(x, y, z): g = 1 if x > 0 else -1; q = s1 + (V(abs(x), y, z) - s0) * r; return (g * q[0], q[1], q[2])   # the Mayor's hand targets, measured from these shoulders
    def move(t):   # unhurried: straight back, almost no sway
        y = C(t); return dict(hips=V(.09 * S(t + .02), 0, -.09 - .045 * C(2 * t - .16)), Hips=(-1, 3 * S(t), -8 * y), Spine=(2, -3 * S(t), 4 * y), Chest=(2, -2 * S(t), 8 * y), Neck=(2, 2 * S(t), -3 * y), Head=(3, 1.5 * S(t), -4 * y), foot_L=foot(t, 1.95, 1, 1.1, -.05, 8), foot_R=foot(t + .5, 1.95, 1, 1.1, .05, -8),
            hand_L=h_(.80, -.10 + .30 * y, 1.74), pole_L=(1, .8, 0), Hand_L=(-8, 0, 0), hand_R=h_(-.84, -.46 - .07 * y, 2.36 + .03 * S(2 * t)), pole_R=(-1, .6, -.4), blade_R=(-.10, .10, .99), Tail=(14 + 8 * C(2 * t - .2), 4 * S(t), 0))
    M = flat(move(0)); rig.clip('Move', 1.6, move, True)
    rig.clip('Attack', 1.4, keyed([(0, M), (.22, dict(hips=(0, .16, -.10), Hips=(-6, 0, -10), Spine=(-8, 0, -6), Chest=(-10, 0, -8), Neck=(4, 0, 6), Head=(2, 0, 8), foot_L=(.05, -.45, 0, 0, 12), foot_R=(-.05, .36, 0, 0, -14))), (.42, dict(Chest=(-14, 0, -8), hand_R=h_(-.36, -.30, 3.88), pole_R=(-1, .2, -.1), blade_R=(-.05, .85, .50), hand_L=h_(.04, -.28, 3.70), pole_L=(1, .2, -.1), Tail=(5, 0, 0))), (.50, dict(hand_R=h_(-.36, -.24, 3.92), blade_R=(-.05, .95, .30))),
        (.60, dict(hips=(0, -.26, -.70), Hips=(18, 0, 4), Spine=(22, 0, 2), Chest=(22, 0, 4), Neck=(-18, 0, 0), Head=(-20, 0, 0), foot_L=(.05, -.80, 0, 0, 12), foot_R=(-.05, .62, .10, 24, -14), hand_R=h_(-.14, -1.10, 2.22), blade_R=(.02, -.80, .60), hand_L=h_(.20, -1.03, 2.12), Tail=(50, 0, 0))), (.66, dict(hips=(0, -.26, -.66), Tail=(0, 0, 0))), (.78, dict(hips=(0, -.26, -.70))), (1, M)]), False)
    CT = [(0, -.34, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 40), (.46, .44, .24, 72), (.64, .10, .30, 60), (.82, -.34, .22, 14), (.93, -.44, .08, -6), (1, -.34, .02, -4)]
    def charge(t):
        y = C(t); return dict(hips=V(0, -.18, -.34 - .08 * C(2 * t - .24)), Hips=(26, 3 * S(t), -9 * y), Spine=(14, 0, 5 * y), Chest=(10, 0, 9 * y), Neck=(-10, 0, -3 * y), Head=(-20, 3 * S(2 * t), -4 * y), foot_L=foot(t, 1.95, tab=CT, x=-.02, yaw=6), foot_R=foot(t + .5, 1.95, tab=CT, x=.02, yaw=-6),
            hand_L=h_(.74, .30 + .16 * y, 2.0), pole_L=(1, .6, .2), Hand_L=(-10, 0, 0), hand_R=h_(-.62, -.62 - .06 * y, 2.42), pole_R=(-1, .5, -.2), blade_R=(.06, -.70, .72), Tail=(58 + 10 * S(2 * t), 6 * S(t), 0))
    rig.clip('Charge', .6, charge, True)
    blows(rig, M, 1.18, tail=lambda k: dict(Tail=(8 + 50 * k, 0, 0)))
    rig.clip('Death', .8, power_off(rig, die(M, J, 1, .62, dict(hand_L=h_(1.40, .02, 3.1), pole_L=(1, .1, -.5), hand_R=h_(-1.30, .02, 2.3), pole_R=(-1, .1, .4), blade_R=(-.75, -.12, .65), Tail=(-12, 0, 0)), dict(blade_R=(-.62, -.35, .70), hand_R=h_(-1.15, -.30, 2.45), Tail=(-42, 0, 0)))), False); return rig, [body], 4.95, (0, -.1, 4.42)

BOTS = ['robot_walker', 'robot_runner', 'robot_brute', 'robot_spitter', 'robot_boss']
def game_view(name, rig, H, D=7):   # the game camera: behind and above, plus 15 m
    rig.show('Move', .1); t = (0, 0, H * .55); k = max(1, H / 2.6)
    sheet(name + '_game', [shot(TMP, t, D * k, 180, 18, 27, (560, 560)), shot(TMP, t, D * k, 150, 30, 27, (560, 560)), shot(TMP, t, 15, 195, 25, 40, (560, 560)), shot(TMP, t, 15, 15, 25, 40, (560, 560))], 4)
if __name__ == '__main__':
    for name in [a for a in sys.argv if a in BOTS] or BOTS:
        reset(); rig, obs, H, head = globals()[name]()
        rig.ground(obs[0]); clips = [('Move', (0, .2, .4, .6, .8), 70), ('Move', (0, .2, .4, .6, .8), 20), ('Attack', FIVE, 60), ('Death', (.15, .4, .6, .8, 1), 60)] + ([('Charge', (0, .2, .4, .6, .8), 70), ('Throw', (.18, .4, .55, .68, .8), 60), ('Sweep', (.15, .3, .5, .65, .85), 25)] if name == 'robot_boss' else [])
        finish(name, rig, obs, H, head, clips)
        if '--nopic' not in sys.argv: game_view(name, rig, H)
