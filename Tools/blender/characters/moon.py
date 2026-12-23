"""The last map: a lunar base nobody answers from. blender -b -P moon.py -- moon_walker moon_runner moon_brute moon_spitter moon_leaper moon_boss [--nopic] [--body --face --anim]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from park2 import *
BASE = {**BASE, 'white': ('#e4e0e4', MATTE), 'white2': ('#b3adc4', MATTE), 'ink': ('#3d3260', MATTE), 'ink2': ('#2a2246', MATTE), 'org': ('#f08a35', MATTE), 'org2': ('#b85a26', MATTE), 'cy': ('#6cf2ff', GLOW), 'steel': ('#a9aec8', GLOSS), 'iron': ('#565a7a', GLOSS), 'inner': ('#1d1834', MATTE), 'glass': ('#bdeaf5', GLOSS)}

def dust(z, p, n, c):
    """Moon dust climbing up from the boots and lying on whatever looks up."""
    k = .5 + .5 * np.sin(p[:, 0] * 29 + 2 * np.sin(p[:, 2] * 17)) * np.sin(p[:, 2] * 23 + p[:, 1] * 19); return mix(c, hexc('#8b83a4'), np.clip((.95 * sstep(.8, .05, p[:, 2]) + .30) * (.25 + k), 0, .75)[:, None])
def dome(c, r, a0, zone, inner, n=12, rows=4, t=.014, pitch=0.0, sc=(1, 1, 1)):
    """Round helmet open to the front: a0 = half angle of the opening."""
    q = np.linspace(0, tau, n, endpoint=False); R = R3(pitch); P = np.array([[V(*c) + R @ (V(math.sin(a) * math.sin(f), -math.cos(a), math.sin(a) * math.cos(f)) * r * V(*sc)) for f in q] for a in np.radians(np.linspace(a0, 180, rows + 1)[:-1])])
    p = grid(P, zone, caps=(False, True), closed=False)
    if (vnormals(p.v, p.f) * (p.v - V(*c))).sum() < 0: p.f = [f[::-1] for f in p.f]
    return thicken(p, t, inner=inner)
def on_dome(c, r, a, f, pitch=0.0, sc=(1, 1, 1)): a, f = math.radians(a), math.radians(f); return V(*c) + R3(pitch) @ (V(math.sin(a) * math.sin(f), -math.cos(a), math.sin(a) * math.cos(f)) * r * V(*sc))
def flat_part(v, f, zone, out):
    p = Part(v, f, zone, False)
    if vnormals(p.v, p.f).sum(0) @ V(*out) < 0: p.f = [q[::-1] for q in p.f]
    return p
def crack(surf, path, w, zone='cy', off=.006):
    """Glowing fissure: a tapering zigzag lying on surf (a BVH)."""
    path = [p for a, b in zip(path, path[1:]) for p in (V(*a), (V(*a) + V(*b)) / 2)] + [V(*path[-1])]; H = [surf.find_nearest(Vector(p)) for p in path]; P = [np.array(h[0]) for h in H]; N = [np.array(h[1]) for h in H]; v = []; m = len(P)
    for i in range(m):
        t = norm(P[min(i + 1, m - 1)] - P[max(i - 1, 0)]); s = norm(np.cross(N[i], t)); k = w * (.12 if i in (0, m - 1) else 1 if i % 4 < 2 else .72); v += [P[i] + N[i] * off - s * k, P[i] + N[i] * off + s * k]
    return flat_part(v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(m - 1)], zone, sum(N))
def rock(a, b, keys, zone, n=5, seed=0, j=.16, side=(1, 0, 0)):
    """Chunk of moon rock from a to b, chipped at random; keys (t, r_side, r_other)."""
    p = shell(a, b, keys, zone, n, 2.0, side); rd = np.random.RandomState(seed); a, b = V(*a), V(*b); d = norm(b - a); q = p.v - a; r = q - np.outer(q @ d, d); p.v = p.v + r * rd.uniform(-j, j, len(p.v))[:, None] + d * rd.uniform(-j, j, len(p.v))[:, None] * np.mean([k[1] for k in keys]) * .5; return p

# ================================================================ walker: the shift that never flew home
def moon_walker():
    PAL = {**BASE, 'skin': ('#8fb58c', MATTE), 'eye': ('#a6ff5e', GLOW), 'glove': ('#e07c30', MATTE), 'boot': ('#4a3d70', MATTE), 'patch': ('#4f9fb0', MATTE)}
    J = joints((.105, 0, .92), (.118, -.022, .51), (.122, .02, .11), (.13, -.15, .03), (.215, .012, 1.40), (.385, .035, 1.19), (.530, -.005, 1.02), (0, 0, .97), (0, 0, 1.08), (0, 0, 1.23), (0, .012, 1.50), (0, -.012, 1.565), (0, 0, 1.80), extra={'Hose': ((.235, .16, 1.10), (.27, .10, .62), 'Chest')})
    rig, parts, add = zkit(J, 520); BW = body_w(J, .06, .03)
    T = Torso([(.84, .215, .17, .17, 0, 2.3), (.98, .215, .17, .165, 0, 2.3), (1.06, .195, .155, .15, 0, 2.3), (1.20, .235, .180, .16, 0, 2.4), (1.36, .245, .165, .16, .005, 2.5), (1.44, .210, .130, .14, .01, 2.4), (1.50, .150, .120, .12, 0, 2.1)])
    ztorso(add, J, T, [.88, .98, 1.03, 1.08, 1.20, 1.33, 1.43, 1.50], 12, lambda j, i: 'ink' if j == 2 else 'org' if j == 4 and i in (2, 3, 9, 10) else 'white', w=BW).paint(dust)
    add(shell((0, 0, 1.47), (0, -.005, 1.545), [(0, .165, .135), (.2, .185, .165), (.8, .185, .165), (1, .15, .13)], 'iron', 10, 2), 'Chest')   # neck ring
    zlegs(add, J, [(1.00, .205, .165, .160, 0, 2.2), (.86, .215, .15, .16, 0, 2.2)], (.108, .090, .092, .088), .86, lambda z: 'ink' if .44 < z < .555 else 'white', K=4, rows=(.2, .55, .88, 1.0, 1.12, 1.5, 1.95)).paint(dust)
    for S_ in 'LR':
        s = 1 if S_ == 'L' else -1; zarm(add, J, S_, (.092, .098, .080, .076, .082, .074, .062), lambda j, i: 'ink' if j in (4, 5) else 'org' if j == 2 else 'white', tt=(-.05, .15, .42, .62, .84, 1.0, 1.16, 1.5, 1.88)).paint(dust)
        a, e = V(*J['Hand_' + S_][0]), V(*J['LowerArm_' + S_][0]); d = norm(a - e); add(shell(a - d * .05, a + d * .015, [(0, .055, .055), (.1, .076, .076), (.9, .076, .076), (1, .05, .05)], 'iron', 6, 2, (0, 1, 0)), 'LowerArm_' + S_)
        zhand(add, J, S_, 1.25, 1.45, zone='glove', n=6, fn=3, curl=.8, splay=1.5); zshoe(add, J, S_, 1.36, 'boot', 7, 1.55); f = V(*J['Foot_' + S_][0]); k = V(*J['LowerLeg_' + S_][0]); add(shell(f, mix(f, k, .32), [(0, .09, .09), (.15, .112, .115), (.85, .118, .122), (1, .09, .09)], 'org', 7, 2), 'LowerLeg_' + S_)
    add(decal(bvh(parts[2]), .070, .165, lambda x: .775 - .2 * (x - .1), lambda x: .675 + .15 * (x - .1), 4, 3, 'patch', .010), 'UpperLeg_L')   # a patch on the thigh
    # chest box, one good hose, one torn
    c = V(0, -.205, 1.25); add(box(c, (.23, .09, .16), 'white2', bevel=.02), 'Chest'); add(poly(c + V(-.045, -.0465, .03), rrect(.045, .028, .01, 1), 'cy'), 'Chest'); add(poly(c + V(.055, -.0465, .035), rrect(.018, .018, .008, 1), 'org_g'), 'Chest'); PAL['org_g'] = ('#ff9a3c', GLOW); add(poly(c + V(0, -.0465, -.035), rrect(.08, .012, .005, 1), 'inner'), 'Chest')
    add(cable([(-.09, -.20, 1.32), (-.16, -.26, 1.40), (-.19, -.18, 1.50), (-.165, -.08, 1.525)], .020, 'ink2', 4, 6), 'Chest')
    add(cable([(.09, -.21, 1.20), (.15, -.29, 1.14), (.19, -.27, .98), (.16, -.25, .90)], .020, 'ink2', 4, 6), 'Chest'); add(shell((.165, -.253, .915), (.145, -.245, .865), [(0, .016, .016), (1, .034, .034)], 'org', 5, 2), 'Chest')
    HW2 = chain('Chest', [((.235, .16, 1.12), (0, 0, -1), .05, 'Hose')]); add(limb([(.17, .22, 1.20, .024, .024), (.235, .19, 1.14, .024, .024), (.262, .15, .98, .024, .024), (.255, .13, .82, .024, .024), (.285, .10, .70, .026, .026), (.295, .09, .665, .040, .040)], 6, 'ink2', (0, 1, 0)), HW2); add(ball((.298, .087, .655), (.026, .026, .030), 'cy', 5, 3), 'Hose')
    # life support pack: what the camera sees most
    b = V(0, .245, 1.25); add(box(b, (.38, .17, .46), 'white', bevel=.035), 'Chest').paint(dust); add(box(b + V(0, .015, .13), (.392, .165, .05), 'org'), 'Chest'); add(poly(b + V(-.07, .0865, .02), rrect(.075, .05, .012, 1), 'inner', True), 'Chest'); add(poly(b + V(-.07, .0885, .02), rrect(.055, .012, .005, 1), 'cy', True), 'Chest'); [add(poly(b + V(-.07, .0865, -.10 - .035 * i), rrect(.075, .010, .004, 1), 'ink', True), 'Chest') for i in (0, 1, 2)]
    add(cyl(b + V(.105, .10, -.21), b + V(.105, .10, .19), .072, 'org', 8, .45), 'Chest'); add(cyl(b + V(.105, .10, .18), b + V(.105, .10, .235), .028, 'iron', 6), 'Chest'); add(shell(b + V(.105, .10, -.06), b + V(.105, .10, .02), [(0, .076, .076), (1, .076, .076)], 'white', 8, 2), 'Chest')
    add(rod(b + V(-.14, 0, .22), b + V(-.17, .03, .52), .010, 'iron', 4), 'Chest'); add(rod(b + V(-.17, .03, .515), b + V(-.09, .05, .60), .008, 'iron', 4), 'Chest'); add(ball(b + V(-.085, .05, .605), .022, 'org_g', 5, 3), 'Chest')
    # the head and the broken bowl round it
    FB, at = zhead(add, (0, -.055, 1.560), .262, 1.0, jaw=.12, cols=(0, 15, 32, 58, 100, 180), us=(0, .08, .18, .27, .35, .43, .50, .57, .65, .80, .96), eyes=(.105, .085), smile=-.4, ball_n=7); H_ = rigid('Head')
    c, r = V(0, .0, 1.685), .215; add(dome(c, r, 58, 'white', 'inner', 12, 4), H_).paint(dust)
    add(tube([(*on_dome(c, r * .985, 57, f), .020, .020) for f in np.linspace(0, 360, 11)], 4, 11, 'org', side=(0, 1, 0), round_=(0, 0)), H_)
    for f0, f1, a, fm in ((-62, -28, 26, -38), (-28, 8, 33, -14), (30, 62, 40, 42), (120, 158, 36, 134), (196, 226, 42, 214), (252, 298, 34, 268)): add(flat_part([on_dome(c, r * .97, 55, f0), on_dome(c, r * .97, 55, f1), on_dome(c, r * .985, a, fm)], [(0, 1, 2)], 'glass', (0, -1, 0)), H_)   # what is left of the glass
    HB = bvh(parts[-7 - 1]); add(crack(HB, [on_dome(c, r, a, f) for a, f in ((60, -30), (78, -44), (96, -34), (116, -50), (136, -36))], .011, 'inner', .004), H_); add(crack(HB, [on_dome(c, r, a, f) for a, f in ((96, -34), (106, -14), (124, -8))], .009, 'inner', .004), H_)
    for s in (1, -1): add(cyl(c + V(s * .195, .02, 0), c + V(s * .245, .02, 0), .062, 'iron', 6), H_)
    add(box(c + V(.13, -.02, .205), (.075, .10, .055), 'iron', R3(0, 32, 0)), H_); q = c + V(.13, -.075, .205); add(poly(q, rrect(.026, .017, .006, 1), 'org_g', False, R3(0, 32, 0)), H_)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2)
    LP = [(0, -.36, .0, -12), (.26, .06, 0, 0), (.46, .36, .06, 30), (.62, .28, .24, 42), (.82, -.16, .26, 8), (.94, -.36, .09, -14), (1, -.36, 0, -12)]
    def move(t):   # one sixth of the weight: every step hangs in the air a moment too long
        y = C(t); return dict(hips=V(.05 * S(t + .02), 0, -.010 - .060 * C(2 * t - .10)), Hips=(4, 6 * S(t), -10 * y), Spine=(-2, -4 * S(t), 5 * y), Chest=(4, -5 * S(t), 8 * y), Neck=(2, 0, 0), Head=(-2, 9 * S(t - .12), 4 * S(t)), foot_L=foot(t, 1, 1, 1, .02, 10, LP), foot_R=foot(t + .5, 1, .9, 1, -.02, -14, LP),
            hand_L=(.42 + .02 * S(t), -.36 + .06 * y, 1.40 + .06 * C(2 * t - .25)), pole_L=(1, .5, -.6), Hand_L=(0, 0, 0), hand_R=(-.46, -.30 + .06 * y, 1.24 + .06 * C(2 * t - .35)), pole_R=(-1, .5, -.5), Hand_R=(0, 0, 0), Hose=(-10 + 22 * C(2 * t - .3), 10 * S(t - .1), 0))
    M = flat(move(0)); rig.clip('Move', 1.3, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(hips=(0, .06, -.04), Spine=(-10, 0, 0), Chest=(-14, 0, 0), Head=(8, 0, 0), foot_L=(.02, -.22, 0, 0, 10), foot_R=(-.02, .14, 0, 0, -14), hand_L=(.36, -.16, 1.80), hand_R=(-.36, -.14, 1.78), Hose=(10, 0, 0))), (.48, dict(hips=(0, -.16, -.12), Hips=(14, 0, 0), Spine=(16, 0, 0), Chest=(18, 0, 0), Neck=(-10, 0, 0), Head=(-20, 0, 0), foot_L=(.02, -.36, 0, 0, 8), hand_L=(.16, -.56, 1.26), hand_R=(-.16, -.56, 1.24), Hose=(-40, 0, 0))), (.64, dict(hand_L=(.10, -.50, 1.16), hand_R=(-.10, -.50, 1.14), Hose=(6, 0, 0))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .38, dict(hand_L=(.62, -.10, 1.62), pole_L=(1, .1, -.5), hand_R=(-.60, -.06, 1.26), pole_R=(-1, .1, .4), Hose=(-14, -30, 0))), False); return rig, [body], 1.90, (0, 0, 1.68)

# ================================================================ runner: a splinter of the moon that learnt to run
def moon_runner():
    PAL = {**BASE, 'rock': ('#594f82', MATTE), 'rock2': ('#7e76a6', MATTE), 'dustr': ('#a8a2bd', MATTE), 'core': ('#38c8e6', GLOW)}
    J = joints((.095, .04, .80), (.115, -.04, .45), (.115, .06, .13), (.12, -.13, .03), (.185, -.06, 1.20), (.340, .02, .84), (.420, -.06, .46), (0, .04, .84), (0, .06, .95), (0, .03, 1.08), (0, -.10, 1.27), (0, -.16, 1.32), (0, -.20, 1.56), hand=.17)
    rig, parts, add = zkit(J, 560); sd = [10]
    def R_(a, b, keys, zone, w, n=5, j=.16, side=(1, 0, 0)): sd[0] += 1; p = add(rock(a, b, keys, zone, n, sd[0], j, side), w); return p
    def vein(p, path, w, b, off=.007): add(crack(bvh(p), path, w, 'cy', off), b)
    # the light inside: seen wherever two stones do not quite meet
    add(limb([(0, .04, .78, .045, .045), (0, .06, .95, .040, .040), (0, .03, 1.08, .060, .055), (0, -.09, 1.26, .045, .045), (0, -.15, 1.36, .040, .040)], 5, 'core', (1, 0, 0)), body_w(J, .05, .03))
    ch = R_((0, .045, 1.02), (0, -.075, 1.285), [(0, .08, .075), (.25, .165, .125), (.70, .215, .150), (1, .10, .085)], 'rock', 'Chest', 8, .10); vein(ch, [(.02, -.3, 1.24), (-.03, -.3, 1.19), (.04, -.3, 1.14), (.0, -.3, 1.07)], .016, 'Chest'); vein(ch, [(.04, -.3, 1.14), (.10, -.25, 1.17), (.16, -.2, 1.15)], .012, 'Chest'); vein(ch, [(.03, .4, 1.28), (-.05, .4, 1.22), (.04, .4, 1.15), (-.02, .4, 1.08)], .020, 'Chest'); vein(ch, [(-.05, .4, 1.22), (-.13, .3, 1.24), (-.2, .2, 1.20)], .014, 'Chest')
    R_((0, .065, .895), (0, .05, 1.00), [(0, .07, .06), (.5, .115, .095), (1, .07, .06)], 'rock2', 'Spine', 6); R_((0, .03, .745), (0, .05, .875), [(0, .06, .06), (.45, .150, .115), (1, .09, .08)], 'rock', 'Hips', 7, .12)
    for x, y, z, dx, dy, dz, r in ((0, .13, 1.17, .0, .12, .25, .070), (.115, .08, 1.18, .10, .11, .19, .052), (-.105, .09, 1.19, -.07, .12, .15, .050), (.02, .13, 1.03, .02, .17, .06, .045)): R_((x, y, z), (x + dx, y + dy, z + dz), [(0, r, r), (.45, r * .85, r * .8), (1, r * .12, r * .12)], 'dustr' if x == 0 else 'rock2', 'Chest', 5, .14)   # a crest of splinters
    for S_, g in (('L', 1), ('R', -1)):
        P = lambda b, t=0: pt(J, b + S_, t); U, L_, H = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_; ax = (0, 1, 0)
        R_(P('UpperArm_', -.16), P('UpperArm_', .30), [(0, .04, .04), (.35, .105, .095), (1, .05, .05)], 'rock2', U, 6, .14, ax); q = R_(P('UpperArm_', .34), P('UpperArm_', .96), [(0, .035, .035), (.4, .055, .050), (1, .036, .036)], 'rock', U, 5, .14, ax)
        add(rod(P('UpperArm_', 0), P('UpperArm_', 1), .028, 'core', 4), U); add(ball(P('LowerArm_'), .038, 'core', 5, 3), L_); add(rod(P('LowerArm_', 0), P('LowerArm_', 1), .024, 'core', 4), L_)
        q = R_(P('LowerArm_', .08), P('LowerArm_', .92), [(0, .035, .035), (.45, .070, .062), (.8, .080, .068), (1, .045, .045)], 'rock' if g > 0 else 'rock2', L_, 6, .14, ax); vein(q, [P('LowerArm_', t) + V(g * x, y, 0) for t, x, y in ((.2, .2, .03), (.4, .2, -.03), (.6, .2, .03), (.82, .2, -.01))], .013, L_); a, e = P('LowerArm_', .55), P('LowerArm_', .3); R_(a + V(0, .05, 0), e + V(g * .05, .17, .03), [(0, .035, .035), (1, .005, .005)], 'dustr', L_, 4, .1)
        w = P('Hand_'); d, t, p = hand_axes(J, S_); R_(w + d * .0, w + d * .11, [(0, .028, .026), (.6, .062, .042), (1, .040, .030)], 'rock2', H, 5, .12, ax)
        for k, o, l in ((0, .046, .15), (1, .0, .18), (2, -.046, .14)): b = w + d * .09 + t * o; add(limb([(*b, .024, .020), (*(b + d * l * .55 + t * o * .45 - p * .010), .022, .018), (*(b + d * l + t * o * .3 + p * .035), .004, .004)], 4, 'dustr', ax), H)
        b = w + d * .03 + t * .05; add(limb([(*b, .020, .018), (*(b + d * .06 + t * .04 + p * .02), .018, .016), (*(b + d * .115 + t * .035 + p * .05), .003, .003)], 4, 'dustr', ax), H)
        U, L_, F_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_, 'Foot_' + S_; q = R_(P('UpperLeg_', -.05), P('UpperLeg_', .92), [(0, .05, .05), (.30, .100, .100), (.7, .070, .072), (1, .040, .040)], 'rock' if g < 0 else 'rock2', U, 6, .13); vein(q, [P('UpperLeg_', t) + V(g * x, y, 0) for t, x, y in ((.15, .15, .10), (.35, .15, .03), (.52, .15, .10), (.75, .15, .04))], .014, U)
        add(ball(P('LowerLeg_'), .044, 'core', 5, 3), L_); R_(P('LowerLeg_', -.10) + V(0, -.045, 0), P('LowerLeg_', .16) + V(0, -.05, 0), [(0, .025, .02), (.5, .052, .040), (1, .02, .02)], 'dustr', L_, 5, .12); q = R_(P('LowerLeg_', .12), P('LowerLeg_', .95), [(0, .040, .040), (.3, .066, .070), (.75, .046, .048), (1, .034, .034)], 'rock', L_, 5, .14); vein(q, [P('LowerLeg_', t) + V(0, .2, 0) + V(x, 0, 0) for t, x in ((.2, .02), (.4, -.02), (.6, .02), (.8, 0))], .013, L_)
        f = P('Foot_'); add(ball(f, .036, 'core', 5, 3), F_); q = R_(f + V(0, .075, -.055), f + V(g * .012, -.17, -.088), [(0, .035, .035), (.35, .058, .055), (.75, .062, .036), (1, .030, .015)], 'rock2', F_, 6, .10); q.v[:, 2] = np.maximum(q.v[:, 2], 0)
        for o in (-.035, .030): add(limb([(f[0] + o, -.09 + f[1], .030, .024, .024), (f[0] + o * 1.6, f[1] - .235, .010, .004, .008)], 4, 'dustr', (1, 0, 0)), F_)
    # a head like a chisel: two burning slits and a crooked cut for a mouth
    b = V(0, -.17, 1.31); W = [(0, .055, .16, .02), (.10, .085, .185, .07), (.28, .110, .175, .11), (.46, .122, .150, .125), (.58, .132, .185, .13), (.70, .115, .150, .135), (.90, .075, .085, .13), (1, .025, .03, .08)]; q = np.linspace(0, tau, 8, endpoint=False); q = q - .18 * np.sin(q)
    rd = np.random.RandomState(4); h = grid(np.array([[(math.sin(a) * w * (1 + .10 * rd.uniform(-1, 1)), b[1] - math.cos(a) * (f if math.cos(a) > 0 else k), b[2] + u * .27 + .014 * rd.uniform(-1, 1)) for a in q] for u, w, f, k in W]), 'rock2'); h.ao = .5; add(h, 'Head'); FB = bvh(h); at = lambda x, z: V(x, float(FB.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0].y), z)
    for g in (1, -1):
        z0 = b[2] + .128; v = [at(g * x, z0 + z) + V(0, -.010, 0) for x, z in ((.018, -.012), (.050, -.024), (.098, .004), (.094, .034), (.050, .014))]; add(flat_part(v, [(0, 1, 2, 3, 4)], 'cy', (0, -1, 0)), 'Head')
        R_((.075, -.16, 1.49), (.10, .10, 1.69), [(0, .062, .055), (.4, .046, .042), (1, .005, .005)], 'dustr', 'Head', 5, .12) if g > 0 else R_((-.10, -.10, 1.40), (-.20, .10, 1.47), [(0, .050, .045), (.4, .036, .034), (1, .005, .005)], 'rock', 'Head', 5, .12)
    add(crack(FB, [at(x, b[2] + z) for x, z in ((-.075, .066), (-.045, .040), (-.018, .060), (.012, .036), (.040, .058), (.078, .042))], .013, 'cy', .008), 'Head'); add(crack(FB, [at(x, b[2] + z) for x, z in ((.0, .235), (.020, .205), (-.004, .185), (.012, .165))], .010, 'cy', .007), 'Head'); vein(h, [(.03, .3, 1.55), (-.02, .3, 1.49), (.03, .3, 1.43), (0, .3, 1.36)], .015, 'Head')
    body = finish_mesh(parts, PAL, rig, False, ao=.40, seed=2, sharp=22); RT = [(0, -.36, .02, -8), (.12, -.08, 0, 0), (.32, .40, .08, 48), (.45, .46, .24, 74), (.62, .06, .32, 40), (.80, -.44, .30, -10), (.92, -.52, .14, -16), (1, -.36, .02, -8)]
    def move(t):   # four long strikes a second, the claws all but touch the ground
        y = C(t); P = dict(hips=V(0, -.04, -.085 - .055 * C(2 * t - .24)), Hips=(16, 5 * S(t), -14 * y), Spine=(8, 0, 8 * y), Chest=(8 + 5 * C(2 * t), 5 * S(t), 16 * y), Neck=(-10, 0, -4 * y), Head=(-16, 8 * S(t), -6 * y), foot_L=foot(t, .95, tab=RT, x=.02), foot_R=foot(t + .5, .95, tab=RT, x=-.02))
        a = lambda u: (-.42 - .42 * C(u), .50 + .26 * max(0, S(u)) ** 1.5 + .16 * max(0, -C(u))); (l, lz), (r, rz) = a(t + .5), a(t); return world(rig, P, hand_L=(.36, l, lz), pole_L=(1, .9, .1), hand_R=(-.36, r, rz), pole_R=(-1, .9, .1), **{}) | dict(Hand_L=(-22 - 22 * C(t + .5), 0, 0), Hand_R=(-22 - 22 * C(t), 0, 0))
    M = flat(move(0)); rig.clip('Move', .5, move, True)
    U1 = world(rig, dict(hips=(0, .06, -.06), Hips=(0, 0, -8), Spine=(-6, 0, -8), Chest=(-14, 0, -14), Neck=(4, 0, 8), Head=(4, 0, 14), foot_L=(.03, -.22, 0, 0, 12), foot_R=(-.03, .22, 0, 0, -14)), hand_R=(-.42, -.06, 1.80), pole_R=(-1, .5, .1), hand_L=(.42, -.46, 1.05), pole_L=(1, .6, .2))
    U2 = world(rig, dict(hips=(0, -.22, -.16), Hips=(18, 0, 10), Spine=(14, 0, 10), Chest=(12, 0, 18), Neck=(-12, 0, -10), Head=(-20, 0, -16), foot_L=(.03, -.40, 0, 0, 8), foot_R=(-.03, .30, .06, 34, -12)), hand_R=(.06, -.98, .84), pole_R=(-1, .5, .2), hand_L=(.52, .20, .95), pole_L=(1, .8, .2))
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(U1, Hand_R=(0, 0, 0), Hand_L=(0, 0, 0))), (.38, dict(hips=(0, .09, -.07))), (.52, dict(U2, Hand_R=(-20, 0, 0))), (.68, dict(hips=(0, -.22, -.18))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .19, dict(hand_L=(.72, -.10, 1.30), pole_L=(1, .1, -.5), hand_R=(-.70, .02, 1.0), pole_R=(-1, .1, .4), Hand_L=(0, 0, 0), Hand_R=(0, 0, 0))), False); return rig, [body], 1.62, (0, -.1, 1.44)

MOON = ['moon_walker', 'moon_runner', 'moon_brute', 'moon_spitter', 'moon_leaper', 'moon_boss']; EXTRA = {'moon_boss': [('Charge', (0, .2, .4, .6, .8), 70), ('Summon', FIVE, 25)]}
if __name__ == '__main__':
    for name in [a for a in sys.argv if a in MOON] or MOON:
        reset(); rig, obs, H, head = globals()[name]()
        rig.ground(obs[0], ('Hand_', 'LowerArm_', 'Twist_', 'Cape', 'Hose', 'Flame')); clips = [('Move', (0, .2, .4, .6, .8), 70), ('Move', (0, .2, .4, .6, .8), 20), ('Attack', (0, .3, .45, .6, .8), 60), ('Death', (.15, .4, .6, .8, 1), 60)] + EXTRA.get(name, [])
        finish(name, rig, obs, H, head, clips)
        if '--nopic' not in sys.argv: game_view(name, rig, H)
