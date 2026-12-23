"""Second half of the amusement park: the circus. blender -b -P park2.py -- park_brute park_spitter park_doll park_balloon park_boss [--nopic] [--body --face --anim]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from oldtown import *
BASE = {**BASE, 'red': ('#b8403f', MATTE), 'white': ('#eadfc8', MATTE)}

def star(c, R, zone, out=(0, -1, 0), up=(0, 0, 1), r=.45, h=.25, n=5):
    """Faceted star lying on a surface, its middle raised towards `out`."""
    o, u = norm(out), norm(up); s = np.cross(u, o); c = V(*c); v = [c + o * R * h] + [c + (s * math.sin(a) + u * math.cos(a)) * (R if i % 2 == 0 else R * r) for i, a in enumerate(np.linspace(0, tau, 2 * n, endpoint=False))]
    p = Part(v, [(0, i + 1, (i + 1) % (2 * n) + 1) for i in range(2 * n)], zone, False)
    if vnormals(p.v, p.f).sum(0) @ o < 0: p.f = [f[::-1] for f in p.f]
    return p
def repaint(p, fn):
    old = p.color; p.color = lambda z, q, n, c: fn(z, q, n, old(z, q, n, c) if old else c); return p
def dmap(R): return tuple(math.degrees(a) for a in Matrix(R).to_euler('XYZ'))

def world(rig, pose, **at):
    """Wishes in the world's axes -> channels in the chest's axes. at: hand_X = wrist point, blade_X / knuck_X / pole_X = directions."""
    _, D, pos = rig.solve({**{k: v for k, v in pose.items() if k in ('hips', 'Hips', 'Spine', 'Chest')}, 'hips': V(*pose.get('hips', (0, 0, 0))), 'foot_L': (0,) * 5, 'foot_R': (0,) * 5}); c = D['Chest'].T
    return {**pose, **{k: tuple(rig.b['Chest'][0] + c @ (V(*v) - pos['Chest'])) if k.startswith('hand') else tuple(c @ V(*v)) for k, v in at.items()}}

# ================================================================ brute: the strongman and his high striker mallet
def park_brute():
    PAL = {**BASE, 'under': ('#4f6a62', MATTE), 'under2': ('#3f544f', MATTE), 'hair': ('#2b2230', GLOSS), 'boot': ('#3a2a30', GLOSS), 'leather': ('#7a4a2c', MATTE), 'mal': ('#c23a3c', GLOSS), 'shaft': ('#d9a45c', MATTE)}
    J = joints((.165, 0, .92), (.205, -.04, .51), (.215, .03, .13), (.23, -.22, .04), (.47, .02, 1.84), (.72, .06, 1.46), (.84, -.05, 1.07), (0, 0, 1.00), (0, 0, 1.18), (0, 0, 1.42), (0, -.05, 2.02), (0, -.10, 2.09), (0, -.10, 2.36), hand=.25)
    rig, parts, add = zkit(J, 620); BW = body_w(J, .08, .04)
    T = Torso([(.86, .29, .22, .23, 0, 2.3), (1.02, .275, .21, .21, 0, 2.3), (1.16, .29, .23, .22, 0, 2.3), (1.40, .42, .33, .30, .0, 2.3), (1.62, .54, .42, .36, .01, 2.4), (1.80, .56, .38, .37, .03, 2.5), (1.93, .47, .25, .32, .04, 2.4), (2.01, .28, .18, .22, .02, 2.1), (2.07, .15, .15, .15, -.03, 2), (2.13, .115, .11, .12, -.07, 2)])
    n = 16; th = np.linspace(0, tau, n, endpoint=False) + tau / n / 2; th = th - .08 * np.sin(th)   # rings lean towards the left shoulder: the top edge of the leotard is one of them
    zs = [(.88, 0), (1.02, 0), (1.16, .02), (1.36, .12), (1.54, .26), (1.70, .40), (1.79, .42), (1.88, .16), (1.95, .03), (2.01, 0), (2.07, 0), (2.13, 0)]
    add(grid(np.array([[T(q, z + s * T(q, z)[0]) for q in th] for z, s in zs]), lambda j, i: ('red' if i % 2 or j == 0 else 'white') if j < 5 else 'mal2' if j == 5 else 'skin' if j >= 9 else 'under'), BW).paint(skin_p); PAL['mal2'] = ('#8e2f38', MATTE)
    zlegs(add, J, [(1.06, .265, .205, .20, 0, 2.2), (.82, .30, .20, .22, 0, 2.2)], (.150, .112, .125, .100), .82, lambda z: 'red' if z > .66 else 'white' if z > .60 else 'under', K=5, m=2, prow=3, rows=(.2, .48, .62, .85, 1.0, 1.35, 1.95))
    add(shell((0, 0, .985), (0, 0, 1.125), [(0, .290, .225), (.12, .305, .240), (.88, .305, .240), (1, .290, .225)], 'leather', 12, 2.3), 'Hips'); add(star((0, -.262, 1.055), .150, 'gold'), 'Hips'); add(shell((0, -.235, 1.055), (0, -.262, 1.055), [(0, .13, .10), (.4, .13, .10), (1, .115, .085)], 'iron', 8, 2.0), 'Hips')
    for S_ in 'LR':
        zarm(add, J, S_, (.200, .200, .165, .160, .170, .135, .088), lambda j, i: 'under' if j < 8 else 'skin', n=7, tt=(-.12, .05, .30, .55, .72, .85, 1.0, 1.25, 1.55, 1.97)); a, e = V(*J['Hand_' + S_][0]), V(*J['LowerArm_' + S_][0]); d = norm(e - a)
        add(shell(a + d * .03, a + d * .17, [(0, .100, .100), (.12, .122, .122), (.88, .150, .150), (1, .128, .128)], 'leather', 8, 2, (0, 1, 0)), 'LowerArm_' + S_); zshoe(add, J, S_, 1.70, 'boot', 7, 1.15); zhand(add, J, S_, 2.3, 1.3, 'grip', n=6, fn=4)
        k, a = V(*J['LowerLeg_' + S_][0]), V(*J['Foot_' + S_][0]); add(shell(a + V(0, 0, -.02), mix(a, k, .52), [(0, .115, .125), (.8, .132, .140), (1, .140, .148)], 'boot', 7, 2), 'LowerLeg_' + S_)
    c0 = V(.078, 0, .034); y = .43; ax = V(1, 0, 0); R = .105   # the mallet: painted barrel, brass bands, a star on both faces
    M_ = [limb([(c0[0], t, c0[2], r, r) for t, r in ((-.20, .013), (-.19, .017), (-.10, .015), (y, .016))], 6, 'shaft', (1, 0, 0)), shell(c0 + V(-.16, y, 0), c0 + V(.16, y, 0), [(0, R * .9, R * .9), (.06, R, R), (.17, R, R), (.18, R * .93, R * .93), (.82, R * .93, R * .93), (.83, R, R), (.94, R, R), (1, R * .9, R * .9)], lambda j, i: 'gold' if j in (0, 1, 2, 4, 5, 6) else 'mal' if i % 2 else 'white', 8, 2, (0, 0, 1))] + [star(c0 + V(s * .161, y, 0), R * .78, 'white', (s, 0, 0), (0, 1, 0), h=.12) for s in (1, -1)]
    inhand(add, J, 'R', 2.35, M_)
    FB, at = zhead(add, (0, -.185, 2.085), .275, 1.02, jaw=.22, eyes=(.085, .068), smile=.5, brow=.07, nose=.13); HW = rigid('Head'); b = V(0, -.185, 2.085); H = .275
    for s in (1, -1):   # handlebar moustache, waxed into curls
        m = at(.02 * s, .35); add(limb([(m[0], m[1] - .010, m[2], .028, .022), (m[0] + s * .055, m[1] - .014, m[2] - .024, .034, .025), (m[0] + s * .115, m[1] + .006, m[2] - .018, .026, .020), (m[0] + s * .168, m[1] + .014, m[2] + .022, .018, .015), (m[0] + s * .172, m[1] + .010, m[2] + .066, .014, .012), (m[0] + s * .135, m[1] + .004, m[2] + .076, .009, .008)], 5, 'hair', (0, 1, 0), (.4, .6)), HW)
        a = np.radians(np.linspace(0, 180, 6)); add(sheet3([[(s * math.sin(q) * w * H, b[1] - math.cos(q) * f * H + .02 * H, b[2] + (u + du * max(0, math.cos(q))) * H) for q in a] for u, w, f, du in ((.62, .365, .43, .16), (.82, .355, .43, .06), (.97, .20, .27, .03), (1.035, .008, .05, 0))], 'hair', .012, both=False, cen=(0, b[1])), HW)   # parted in the middle, flat with pomade
    body = finish_mesh(parts, PAL, rig, False, ao=.45, ao_dist=.35, seed=2)
    def move(t):   # chest first, one fist swinging, the mallet over the shoulder
        y = C(t); return dict(hips=V(.07 * S(t + .02), 0, -.035 - .035 * C(2 * t - .16)), Hips=(-3, 6 * S(t), -9 * y), Spine=(-3, -5 * S(t), 5 * y), Chest=(-2, -6 * S(t), 10 * y), Neck=(3, 4 * S(t), -4 * y), Head=(2, 4 * S(t), -5 * y), foot_L=foot(t, 1.2, 1, 1.35, .04, 14), foot_R=foot(t + .5, 1.2, 1, 1.35, -.04, -14),
            hand_L=(.82, -.16 + .26 * y, 1.20), pole_L=(1, .6, 0), blade_L=(-.35, -1, .1), hand_R=(-.62, -.50 + .02 * y, 1.70 + .015 * S(2 * t)), pole_R=(-1, .2, -.8), blade_R=(.02, .82, .62), knuck_R=(0, -.6, .6))
    M = flat(move(0)); rig.clip('Move', 1.3, move, True); UP = dict(hips=(0, .10, .03), Hips=(-6, 0, 0), Spine=(-9, 0, 0), Chest=(-12, 0, 0), Neck=(8, 0, 0), Head=(6, 0, 0), foot_L=(.05, -.22, 0, 0, 12), foot_R=(-.05, .18, 0, 0, -12), hand_R=(-.10, -.40, 2.50), pole_R=(-1, .2, -.2), blade_R=(.02, .30, .95), knuck_R=(0, -1, 0), hand_L=(.10, -.47, 2.24), pole_L=(1, .2, -.2), blade_L=(-.1, .30, .95), knuck_L=(0, -1, 0))
    HIT = world(rig, dict(hips=(0, -.12, -.30), Hips=(18, 0, 0), Spine=(20, 0, 0), Chest=(18, 0, 0), Neck=(-18, 0, 0), Head=(-20, 0, 0)), hand_R=(-.09, -.98, .74), hand_L=(.09, -.70, .78), blade_R=(0, -1, -.12), blade_L=(0, -1, -.12), knuck_R=(0, 0, -2), knuck_L=(0, 0, -2))
    rig.clip('Attack', .7, keyed([(0, M), (.24, UP), (.44, dict(hips=(0, .13, .04), Chest=(-17, 0, 0), hand_R=(-.10, -.34, 2.54), hand_L=(.10, -.50, 2.32), blade_R=(.02, .62, .78))), (.60, HIT), (.76, HIT), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .33, dict(hand_L=(1.00, -.10, 2.10), pole_L=(1, .2, 0), hand_R=(-1.05, -.05, 1.70), pole_R=(-1, .1, .3), blade_R=(-.7, -.05, .7), knuck_R=(0, 0, 0)), dict(hand_R=(-.80, -.35, 1.75), blade_R=(-.7, .1, .7))), False); return rig, [body], 2.43, (0, -.1, 2.22)

# ================================================================ spitter: cotton candy, still warm
def park_spitter():
    PAL = {**BASE, 'shirt': ('#5fa8a0', MATTE), 'pants': ('#4a3a58', MATTE), 'str1': ('#d9698f', MATTE), 'str2': ('#efe2d2', MATTE), 'glow': ('#ff7ac8', GLOW), 'floss': ('#ff9fd0', MATTE), 'floss2': ('#9fd8e8', MATTE), 'syrup': ('#e0568f', GLOSS), 'paper': ('#f2e8d6', MATTE), 'tin': ('#b9c0d4', GLOSS), 'tin2': ('#c23a55', GLOSS), 'tie': ('#c23a55', MATTE)}
    J = joints((.105, .01, .74), (.115, -.02, .42), (.118, .03, .09), (.13, -.14, .03), (.175, .03, 1.215), (.330, .06, 1.03), (.470, .0, .86), (0, .01, .80), (0, .01, .92), (0, .015, 1.06), (0, .010, 1.30), (0, -.015, 1.37), (0, 0, 1.62), hand=.16)
    J['Blob'] = (tuple(to_hand(J, 'R', tilt(Part([(.078, .40, .034)], [], 'x')), 1.12).v[0]), tuple(to_hand(J, 'R', tilt(Part([(.078, .48, .034)], [], 'x')), 1.12).v[0]), 'Hand_R')
    rig, parts, add = zkit(J, 520); BW = body_w(J, .06, .03)
    T = Torso([(.70, .245, .200, .215, .01, 2.1), (.82, .262, .225, .210, .01, 2.05), (.95, .235, .205, .180, .01, 2.1), (1.08, .195, .165, .145, .012, 2.2), (1.18, .178, .125, .125, .018, 2.2), (1.24, .150, .090, .105, .020, 2.2), (1.285, .085, .070, .075, .014, 2), (1.40, .066, .064, .066, 0, 2)])   # sagging like sugar in the rain
    ztorso(add, J, T, [.72, .82, .94, 1.06, 1.16, 1.23, 1.28, 1.32, 1.40], 11, lambda j, i: 'skin' if j >= 7 else 'str2' if j == 6 else 'shirt', .0, 3, warp=.2); sweet = [parts[-1]]
    zlegs(add, J, [(.86, .20, .155, .165, .01, 2.2), (.68, .205, .13, .16, .01, 2.2)], (.092, .070, .072, .070), .68, 'pants', K=4, rows=(.2, .55, .85, 1.0, 1.35, 1.95))
    a = np.radians(np.linspace(-100, 100, 10)); ab = [[(math.sin(q) * w, -math.cos(q) * d + .012 * math.sin(q * 6 + z * 9) * (z < .8), z + (.035 * math.sin(i * 2.6) if z < .45 else 0)) for i, q in enumerate(a)] for z, w, d in ((.40, .285, .260), (.62, .280, .245), (.84, .274, .232), (1.00, .232, .200))]
    bib = [[V(*on(T, math.radians(x) % tau, z, .016)) for x in np.linspace(-w, w, 7)] for z, w in ((1.00, 56), (1.10, 50), (1.20, 42))]; st = lambda j, i: 'str1' if i % 2 else 'str2'
    add(sheet3(ab, st, .012), lap(J, 1.0, .70, BW)); add(sheet3(bib, st, .012, both=False), BW)
    for s in (1, -1): ribbon(add, [on(T, s * .62 % tau, 1.19, .016), (s * .105, -.045, 1.285), (s * .10, .10, 1.265), (s * .05, .165, 1.10), (0, .195, 1.00)], (1, 0, 0), (.016,) * 5, 'str1', BW, .010); add(shell((0, .205, .99), (s * .11, .235, 1.00), [(0, .012, .012), (.6, .040, .014), (1, .034, .012)], 'str2', 5, 2.4, (0, 0, 1)), 'Hips')
    for S_ in 'LR': zarm(add, J, S_, (.060, .062, .052, .052, .046, .040, .034), lambda j, i: 'str2' if j == 4 else 'shirt' if j < 4 else 'skin', tt=(-.05, .15, .5, .85, 1.02, 1.14, 1.5, 1.95)); sweet.append(parts[-1]); zshoe(add, J, S_, 1.05, big=1.15); i0 = len(parts); zhand(add, J, S_, 1.15, 1.0, pose='grip' if S_ == 'R' else 'relax', n=5, fn=3, curl=.5); sweet += parts[i0:]
    # tray on a strap: a tin drum with the whole evening's stock inside
    c = V(0, -.375, .985); add(rev([(.13, -.13), (.205, -.10), (.215, .02), (.240, .035), (.240, .055), (.19, .05)], lambda j, i: 'tin' if j in (0, 2, 3, 4) else 'tin2' if i % 2 else 'paper', 10).move(c), 'Chest')
    for s in (1, -1): ribbon(add, [c + V(s * .215, .03, .03), (s * .215, -.13, 1.17), (s * .140, .01, 1.268), (s * .11, .13, 1.20)], (.3, -.3, 0), (.014,) * 4, 'leather', rigid('Chest'), .010)
    def fluff(z, p, n, col): k = p[:, 2]; g = np.clip(.5 + .42 * n[:, 2] - .16 * n[:, 1] + .18 * np.sin(p[:, 0] * 40) * np.sin(k * 37 + p[:, 1] * 30), 0, 1)[:, None]; return mix(hexc('#c23a98'), hexc('#ffb6e2'), g) if z == 'glow' else mix(col * .82, col * 1.05, g)
    for x, y, z, r in ((0, .0, .115, .165), (.115, .01, .085, .110), (-.120, .02, .080, .105), (.045, -.085, .075, .115), (-.030, .02, .200, .105)): add(ball(c + V(x, y, z), (r, r * .95, r * .88), 'glow', 7, 5, R3(20 * x * 9, 0, 300 * x)), 'Chest').paint(fluff); parts[-1].keep = True
    # two more on a rack behind the shoulders
    [add(rod((s * .02, .185, 1.00), (s * .24, .20, 1.40), .013, 'tin', 4), 'Chest') for s in (1, -1)]; add(box((0, .180, 1.06), (.15, .035, .11), 'leather'), 'Chest')
    for s, zz in ((1, 'floss2'), (-1, 'floss')): add(limb([(s * .235, .20, 1.33, .008, .008), (s * .245, .20, 1.50, .040, .040)], 5, 'paper', (1, 0, 0)), 'Chest'); [add(ball((s * (.245 + dx), .20 + dy, z), (r, r, r * 1.05), zz, 7, 4, R3(0, 0, 25 * s)), 'Chest').paint(fluff) for dx, dy, z, r in ((0, 0, 1.585, .105), (.02, .01, 1.70, .070))]
    # the next portion, on a paper cone
    c0 = V(.078, 0, .034); inhand(add, J, 'R', 1.12, [shell(c0 + V(0, -.09, 0), c0 + V(0, .30, 0), [(0, .006, .006), (1, .050, .050)], 'paper', 6, 2)]); parts[-1].ao = .3; [add(to_hand(J, 'R', tilt(ball(c0 + V(x, y, z), r, 'glow', 7, 5)), 1.12), 'Blob').paint(fluff) for x, y, z, r in ((0, .385, 0, .120), (.050, .470, .02, .075))]
    i0 = len(parts); FB, at = zhead(add, (0, -.040, 1.335), .275, .98, jaw=.10, cols=(0, 14, 30, 52, 88, 135, 180), eyes=(.078, .095), smile=1.6, nose=.12); HW = rigid('Head'); b = V(0, -.040, 1.335); H = .275; sweet.append(parts[i0])
    def sugar(z, p, n, col):   # skin glazed pink where the syrup ran
        if z != 'skin': return col
        k = sstep(.15, .75, np.sin(p[:, 0] * 37 + 2 * np.sin(p[:, 2] * 21)) * .6 + .55 * n[:, 2] + .45); return mix(col, hexc('#ee86ae'), (.80 * k)[:, None])
    for p in sweet: repaint(p, sugar)
    for x, u, l, r in ((-.035, .05, .045, .016), (.07, .06, .070, .018), (-.29, .40, .060, .015)): m = at(x, max(u, .07)); add(limb([(m[0], m[1] + .004, m[2] + .02, r * .5, r * .5), (m[0], m[1] - .008, m[2] - l * .55, r * .75, r * .75), (m[0], m[1] - .010, m[2] - l, r * 1.1, r * 1.1)], 5, 'syrup', (1, 0, 0), (0, .8)), HW)   # drips
    q = np.linspace(0, tau, 10, endpoint=False); hz = lambda w, d, u, k=0: [(math.sin(t) * w * H, b[1] + .01 - math.cos(t) * d * H, b[2] + (u + k * abs(math.cos(t)) ** 2) * H) for t in q]; cap = grid(np.array([hz(.36, .43, .70), hz(.39, .47, .70), hz(.39, .47, .90, .06), hz(.20, .43, 1.02, .14), hz(.03, .40, 1.03, .15)]), lambda j, i: 'str1' if j == 1 else 'paper'); e = b + V(0, 0, .8 * H); cap.v = (cap.v - e) @ R3(-4, 6, 0).T + e; add(cap, HW)   # folded paper cap
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.055 * S(t + .02), 0, -.045 + .020 * C(2 * t - .1)), Hips=(-4, 8 * S(t), -8 * y), Spine=(-3, -5 * S(t), 5 * y), Chest=(2, -5 * S(t), 6 * y), Neck=(8, 0, 0), Head=(4, 10 * S(t - .1), 5), foot_L=foot(t, .72, 1, 1.0, .02, 18), foot_R=foot(t + .5, .72, 1, .8, -.02, -22),
            hand_L=(.300, -.330, .985 + .008 * S(2 * t)), pole_L=(1, .6, -.3), blade_L=(-.3, -.9, .5), hand_R=(-.40, -.24 - .03 * y, 1.20 + .02 * S(2 * t)), pole_R=(-1, .5, -.4), blade_R=(-.28, -.12, 1))
    M = flat(move(0)); rig.clip('Move', 1.1, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.30, dict(hips=(0, .07, -.05), Hips=(-6, 0, -10), Spine=(-9, 0, -8), Chest=(-10, 0, -16), Neck=(4, 0, 10), Head=(2, 0, 16), foot_L=(.03, -.12, 0, 0, 16), foot_R=(-.03, .12, 0, 0, -20), hand_R=(-.38, .10, 1.50), pole_R=(-1, .1, -.4), blade_R=(-.15, .55, .85))), (.50, dict(hips=(0, -.10, -.06), Hips=(8, 0, 8), Spine=(10, 0, 8), Chest=(10, 0, 14), Neck=(-6, 0, -8), Head=(-8, 0, -12), hand_R=(-.26, -.42, 1.46), blade_R=(0, -.75, .75), scale_Blob=1)), (.54, dict(scale_Blob=0)), (.64, dict(hand_R=(-.24, -.42, 1.34), blade_R=(0, -1, .15))), (.76, dict(scale_Blob=0)), (.97, dict(scale_Blob=1)), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .24, dict(hand_L=(.52, -.06, 1.26), pole_L=(1, .1, -.5), blade_L=(.8, 0, .4), hand_R=(-.54, .02, 1.14), pole_R=(-1, .1, .4), blade_R=(-.9, -.1, .4))), False); return rig, [body], 1.80, (0, 0, 1.52)

# ================================================================ runner: a wooden soldier from the shooting gallery
def park_doll():
    PAL = {**BASE, 'oak': ('#dba66a', MATTE), 'oak2': ('#a8713f', MATTE), 'coat': ('#2f5fa8', GLOSS), 'coat2': ('#234680', MATTE), 'white': ('#efe6d2', MATTE), 'red': ('#cf3a38', MATTE), 'boot': ('#2a2432', GLOSS), 'glow': ('#e09a34', GLOW), 'hole': ('#3a2620', MATTE), 'chip': ('#f0cf9a', MATTE), 'hair': ('#3a2620', MATTE), 'plume': ('#e8483f', MATTE)}
    J = joints((.088, 0, .73), (.092, -.015, .41), (.094, .02, .085), (.10, -.13, .03), (.205, .0, 1.105), (.315, .02, .915), (.405, -.02, .730), (0, 0, .78), (0, 0, .86), (0, 0, .94), (0, .0, 1.165), (0, .0, 1.20), (0, 0, 1.45), hand=.13, extra={'Key': ((0, .14, 1.03), (0, .24, 1.03), 'Chest'), 'Jaw': ((0, .0, 1.272), (0, -.10, 1.25), 'Head')})
    rig, parts, add = zkit(J, 460)
    def dent(c, o, r, b_, sd=0):   # a bullet hole: pale splinters round a dark hollow
        o = norm(o); u = norm(np.cross(o, (.3, .2, 1))); w = np.cross(o, u); c = V(*c); rd = np.random.RandomState(sd)
        for z, k, n, e in (('chip', 1.9, 6, .003), ('hole', 1, 5, .0055)):
            p = Part([c + o * e + (u * math.cos(a) + w * math.sin(a)) * r * k * (rd.uniform(.65, 1.25) if z == 'chip' else 1) for a in np.linspace(0, tau, n, endpoint=False)], [tuple(range(n))], z, False)
            if vnormals(p.v, p.f).sum(0) @ o < 0: p.f = [f[::-1] for f in p.f]
            add(p, b_)
    # body: two turned blocks on a ball
    add(rev([(.06, .925), (.115, .94), (.145, 1.00), (.172, 1.08), (.165, 1.135), (.10, 1.172), (.05, 1.18)], lambda j, i: 'white' if j >= 5 else 'coat', 11), 'Chest'); parts[-1].v[:, 1] *= .80
    add(ball((0, 0, .885), .078, 'oak', 9, 5), 'Spine'); add(rev([(.05, .705), (.115, .72), (.140, .78), (.135, .835), (.09, .86)], lambda j, i: 'red' if j == 2 else 'white', 9), 'Hips'); parts[-1].v[:, 1] *= .82
    k = 12; q = np.linspace(0, tau, k, endpoint=False); c = V(0, -.135, 1.045); rr = [(.128, .035), (.128, -.002), (.098, -.008), (.066, -.013), (.034, -.017), (.002, -.019)]   # the target he was made for
    p = grid(np.array([[c + V(math.sin(a) * r, y, -math.cos(a) * r) for a in q] for r, y in rr]), lambda j, i: ('oak2', 'red', 'white', 'red', 'white')[j], caps=(False, False), closed=False)
    if vnormals(p.v, p.f)[-k:, 1].sum() > 0: p.f = [f[::-1] for f in p.f]
    add(p, 'Chest'); [dent(c + V(x, -.014, z), (0, -1, 0), r, 'Chest', i) for i, (x, z, r) in enumerate(((.045, .040, .013), (-.060, -.030, .015), (.012, -.075, .011)))]; dent((.105, .075, 1.06), (.6, .8, .1), .016, 'Chest', 5); dent((-.07, .113, .985), (-.3, .9, 0), .014, 'Chest', 6)
    def side(S_, s):
        P = lambda b_, t=0: pt(J, b_ + S_, t); U, L_, H_ = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_
        add(ball(P('UpperArm_'), .058, 'oak', 7, 4), U); add(rev([(.030, .050), (.078, .040), (.088, .012), (.080, .004)], 'gold', 7, P('UpperArm_')[:2]).move((s * .004, 0, 1.125)), U); add(shell(P('UpperArm_', .15), P('UpperArm_', .84), [(0, .030, .030), (.15, .047, .047), (.8, .040, .040), (1, .028, .028)], 'coat', 7, 2), U)
        add(ball(P('LowerArm_'), .042, 'oak', 7, 4), L_); add(shell(P('LowerArm_', .15), P('LowerArm_', .88), [(0, .028, .028), (.12, .040, .040), (.62, .050, .050), (.63, .060, .060), (1, .062, .062)], lambda j, i: 'red' if j >= 2 else 'coat', 7, 2), L_)
        add(ball(P('Hand_'), .032, 'oak', 6, 4), H_); a, e = P('Hand_'), P('Hand_', 1); d = norm(e - a); add(shell(a + d * .015, a + d * .125, [(0, .022, .020), (.35, .040, .026), (.8, .040, .024), (1, .022, .016)], 'white', 6, 2.6, (0, 1, 0)), H_); add(rod(a + d * .045 + V(0, -.02, 0), a + d * .085 + V(0, -.062, 0), .014, 'white', 4), H_); parts[-1].closed = False
        U, L_, F_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_, 'Foot_' + S_; add(ball(P('UpperLeg_'), .062, 'oak', 7, 4), U); add(shell(P('UpperLeg_', .14), P('UpperLeg_', .87), [(0, .035, .035), (.15, .060, .062), (.8, .048, .050), (1, .032, .032)], 'white', 7, 2), U); add(ball(P('LowerLeg_'), .048, 'oak', 7, 4), L_)
        add(shell(P('LowerLeg_', .10), P('LowerLeg_', .97), [(0, .046, .046), (.10, .062, .062), (.18, .062, .062), (.24, .052, .054), (.8, .042, .046), (1, .040, .042)], lambda j, i: 'gold2' if j == 1 else 'boot', 7, 2), L_); zshoe(add, J, S_, .95, 'boot', 7, 1.2)
    PAL['gold2'] = ('#b98a3a', MATTE); mirror2(side); dent(pt(J, 'UpperLeg_L', .5) + V(.03, -.050, 0), (.5, -.9, 0), .012, 'UpperLeg_L', 7); dent(pt(J, 'UpperArm_R', .5) + V(-.030, .030, 0), (-.7, .7, 0), .011, 'UpperArm_R', 8)
    # head turned on a lathe, painted face, jaw of a nutcracker
    HW = 'Head'; hd = rev([(.05, 1.19), (.105, 1.205), (.138, 1.25), (.152, 1.31), (.150, 1.37), (.138, 1.42), (.05, 1.44)], 'oak', 13, (0, .0)); hd.ao = .3; add(hd, HW); FB = bvh(hd); at = lambda x, z: V(x, float(FB.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0].y), z)
    def cheeks(z, p, n, c): f = (p[:, 1] < 0); e = np.exp(-((np.abs(p[:, 0]) - .098) / .034) ** 2 - ((p[:, 2] - 1.300) / .034) ** 2) * f; return mix(mix(c, hexc('#f0c896'), .5), hexc('#d8323a'), np.clip(1.25 * e, 0, 1)[:, None])
    hd.paint(cheeks)
    for s in (1, -1):
        e = at(s * .060, 1.352); o = norm(V(s * .35, -1, 0)); add(cyl(e - o * .02, e + o * .014, .036, 'glow', 7, .2), HW)   # button eyes, stitched on
        x = norm(np.cross(o, (0, 0, 1)))
        for a, z in ((-.011, -.011), (.011, .011), (.011, -.011), (-.011, .011)): m = e + o * .0155 + x * a + V(0, 0, z); add(poly(m, [(-.0055, -.0055), (.0055, -.0055), (.0055, .0055), (-.0055, .0055)], 'hole'), HW)
        w = at(s * .060, 1.398); add(limb([(w[0] - s * .040, w[1] - .008, w[2] - .008, .010, .008), (w[0] + s * .030, w[1] + .004, w[2] + .012, .009, .008)], 4, 'hair', (0, 0, 1)), HW)
        m = at(s * .010, 1.282); add(limb([(m[0], m[1] - .010, m[2], .016, .012), (m[0] + s * .046, m[1] - .008, m[2] - .008, .018, .012), (m[0] + s * .088, m[1] + .016, m[2] + .020, .004, .004)], 5, 'hair', (0, 0, 1), (.3, 0)), HW); add(shell((s * .148, .01, 1.27), (s * .142, .01, 1.42), [(0, .014, .030), (.5, .018, .036), (1, .012, .034)], 'hair', 5, 2, (1, 0, 0)), HW)
    add(ball(at(0, 1.315) + V(0, -.012, 0), (.022, .026, .026), 'oak', 6, 4), HW); add(box((0, -.128, 1.262), (.095, .036, .020), 'white'), HW); add(box((0, -.125, 1.248), (.100, .030, .014), 'hole'), HW)
    add(box((0, -.118, 1.218), (.104, .070, .052), 'oak', bevel=.010), 'Jaw'); add(box((0, -.140, 1.246), (.090, .022, .014), 'white'), 'Jaw')
    add(rev([(.150, 1.405), (.158, 1.415), (.150, 1.440), (.146, 1.445), (.160, 1.565), (.166, 1.575), (.160, 1.595), (.02, 1.600)], lambda j, i: 'gold' if j in (1, 2, 4, 5) else 'boot', 10), HW); a = np.radians(np.linspace(-62, 62, 6)); add(sheet3([[(math.sin(q_) * r, -math.cos(q_) * r2, z) for q_ in a] for r, r2, z in ((.150, .150, 1.418), (.165, .215, 1.392))], 'boot', .010), HW)
    add(star((0, -.156, 1.510), .056, 'gold'), HW); add(limb([(0, -.140, 1.575, .022, .020), (.004, -.150, 1.615, .036, .030), (.0, -.138, 1.650, .032, .026), (-.004, -.110, 1.670, .006, .006)], 6, 'plume', (1, 0, 0)), HW); dent(V(.108, .108, 1.50), (.7, .7, -.15), .016, HW, 9)
    # the winding key
    h = V(0, .14, 1.03); add(cyl(h - V(0, .04, 0), h + V(0, .13, 0), .016, 'gold', 6), 'Key'); add(cyl(h - V(0, .04, 0), h + V(0, .012, 0), .038, 'gold2', 8), 'Chest')
    for s in (1, -1): add(tube([(s * (.080 + math.cos(q_) * .066), h[1] + .125, h[2] + math.sin(q_) * .076, .012, .018) for q_ in np.linspace(0, tau, 9)], 4, 9, 'gold', side=(0, 0, 1), round_=(0, 0)), 'Key')
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2); RT = [(0, -.30, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 45), (.45, .40, .20, 70), (.62, .06, .30, 40), (.80, -.38, .30, -10), (.92, -.44, .14, -16), (1, -.30, .02, -4)]
    def jerk(t, n=5): u = t * n; return (math.floor(u) + float(sstep(0, .62, u - math.floor(u)))) / n
    def move(t):   # moved by nobody's hand: pose, pose, pose
        r, t = t, jerk(t); y = C(t); return dict(hips=V(0, -.03, -.045 - .045 * C(2 * t - .24)), Hips=(10, 4 * S(t), -12 * y), Spine=(4, 0, 8 * y), Chest=(4, 6 * S(t), 14 * y), Neck=(-6, 0, 0), Head=(-4, 20 * S(t - .15), 10 * S(2 * t)), foot_L=foot(t, .80, tab=RT, x=.0), foot_R=foot(t + .5, .80, tab=RT), hand_L=(.40 + .06 * y, -.16 + .26 * y, 1.16 - .24 * y), pole_L=(1, .5, -.3), Hand_L=(0, 0, 30 * S(t)), hand_R=(-.40 + .06 * y, -.16 - .26 * y, 1.16 + .24 * y), pole_R=(-1, .5, -.3), Hand_R=(0, 0, 30 * S(t)), Key=(0, 360 * r, 0), Jaw=(9 + 9 * C(2 * t), 0, 0))
    M = flat(move(0)); rig.clip('Move', .5, move, True)
    K = keyed([(0, M), (.26, dict(hips=(0, .04, -.03), Hips=(-6, 0, 0), Spine=(-6, 0, 0), Chest=(-10, 0, -8), Neck=(0, 0, 0), Head=(-6, 16, 0), foot_L=(0, -.12, 0, 0, 8), foot_R=(0, .14, 0, 0, -8), hand_L=(.24, -.02, 1.56), hand_R=(-.24, .02, 1.56), Hand_L=(0, 0, 0), Hand_R=(0, 0, 0), Jaw=(6, 0, 0), Key=(0, 90, 0))), (.36, dict(Head=(-8, -14, 0), Jaw=(34, 0, 0))), (.50, dict(hips=(0, -.16, -.08), Hips=(20, 0, 0), Spine=(12, 0, 0), Chest=(14, 0, 6), Neck=(-14, 0, 0), Head=(-22, -10, 0), foot_L=(0, -.32, 0, 0, 8), foot_R=(0, .26, .05, 40, -8), hand_L=(.12, -.42, .98), hand_R=(-.12, -.42, .94), Jaw=(0, 0, 0), Key=(0, 300, 0))), (.66, dict(Head=(-22, 12, 0), Key=(0, 330, 0))), (1, {**M, 'Key': (0, 360, 0)})]); rig.clip('Attack', .7, K, False)
    def freeze(t):   # caught in the light: at attention, one hand to the shako
        a, c = S(9 * t), S(7 * t + .2); return dict(hips=V(.002 * a, 0, -.004), Hips=(-1, 0, 0), Spine=(-1, .5 * c, 0), Chest=(-3, .6 * a, 0), Neck=(0, -6, 0), Head=(4 + .6 * c, -20 + 1.0 * a, -8), foot_L=(-.03, 0, 0, 0, 14), foot_R=(.03, 0, 0, 0, -14), hand_L=(.300 + .003 * a, .0, .725), pole_L=(1, .6, 0), Hand_L=(0, 0, 0), hand_R=(-.262, -.125 + .003 * c, 1.335 + .004 * a), pole_R=(-1, -.1, -.35), Hand_R=(0, 25, 0), Key=(0, 2.5 * a, 0), Jaw=(3 + 2 * c, 0, 0))
    rig.clip('Freeze', 1.0, freeze, True)
    rig.clip('Death', .8, die(M, J, 1, .15, dict(hand_L=(.60, -.04, 1.30), pole_L=(1, .1, -.5), hand_R=(-.58, .0, .92), pole_R=(-1, .1, .4), Jaw=(40, 0, 0), Key=(0, 40, 0), Neck=(-4, 0, 0), Head=(0, 0, 34)), dict(Jaw=(20, 0, 0))), False); return rig, [body], 1.68, (0, 0, 1.36)

# ================================================================ bomber: the clown who is a balloon himself
def upright(rig, fn, **hang):
    """Bones that keep their own angle to the world whatever the hand does. hang: bone = parent; channel sway_<bone> tilts it."""
    def g(t):
        P = fn(t); _, D, _ = rig.solve(P); return {**P, **{b: dmap(D[p].T @ R3(*P['sway_' + b])) for b, p in hang.items()}}
    return g
def park_balloon():
    PAL = {**BASE, 'a': ('#ef8a2c', GLOSS), 'b': ('#1f9a9c', GLOSS), 'a2': ('#c4601f', GLOSS), 'b2': ('#17757c', GLOSS), 'glove': ('#f2ead8', MATTE), 'ruff': ('#f4ecd8', MATTE), 'nose': ('#e0303a', GLOSS), 'curl': ('#c9356b', MATTE), 'hat': ('#4a2f6a', MATTE), 'yel': ('#ffd23f', MATTE), 'shoe2': ('#c2303c', GLOSS), 'string': ('#d8cdb8', MATTE), 'dark': ('#2a1a30', MATTE), 'b_r': ('#e2404a', GLOSS), 'b_y': ('#ffcf3a', GLOSS), 'b_v': ('#8a55c8', GLOSS), 'b_g': ('#58b85c', GLOSS), 'b_p': ('#f27fb0', GLOSS)}
    J = joints((.135, 0, .60), (.150, -.03, .35), (.150, .03, .09), (.16, -.14, .03), (.270, .02, 1.150), (.435, .05, 1.02), (.575, -.02, .90), (0, 0, .68), (0, 0, .82), (0, 0, .98), (0, .0, 1.23), (0, -.01, 1.30), (0, 0, 1.56), hand=.17, extra={'Belly': ((0, -.06, .80), (0, -.40, .80), 'Spine')})
    G = to_hand(J, 'L', Part([(.078, .0, .034)], [], 'x'), 1.15).v[0]
    for b_ in ('BalA', 'BalB'): J[b_] = (tuple(G), (G[0], G[1], G[2] + .3), 'Hand_L')
    rig, parts, add = zkit(J, 560); BW = body_w(J, .06, .03)
    def BE(p): k = float(sstep(1.23, .90, p[2])) * .92; w = {a: x * (1 - k) for a, x in BW(p).items()}; w['Belly'] = k; return w
    T = Torso([(.47, .10, .10, .10, 0, 2), (.52, .24, .24, .22, 0, 2), (.64, .37, .38, .32, 0, 2), (.82, .425, .45, .365, 0, 2), (1.00, .37, .37, .33, 0, 2), (1.12, .27, .24, .24, 0, 2), (1.20, .17, .16, .17, 0, 2), (1.25, .10, .10, .10, 0, 2), (1.32, .085, .085, .085, 0, 2)])
    ztorso(add, J, T, [.47, .52, .60, .72, .84, .96, 1.07, 1.16, 1.22, 1.32], 14, lambda j, i: 'skin' if j >= 8 else ('a2' if i < 7 else 'b2') if j < 2 else 'a' if i < 7 else 'b', w=BE)   # one half orange, one half teal
    for z in (1.04, .74): add(ball(on(T, 0, z, -.002), (.045, .035, .045), 'yel', 7, 4), BE)
    v = on(T, 0, .89, -.02); add(limb([(*v, .020, .020), (*(v + V(0, -.05, 0)), .022, .022), (*(v + V(0, -.055, 0)), .050, .050), (*(v + V(0, -.085, -.005)), .056, .056)], 7, 'a2', (1, 0, 0)), rigid('Belly'))   # the valve
    def sausage(a, b, r, zone, w, n=7): a, b = V(*a), V(*b); add(limb([(*mix(a, b, t), r * k, r * k) for t, k in ((0, .38), (.24, .97), (.76, .95), (1, .38))], n, zone, (0, 1, 0)), w)
    for S_, c, d in (('L', 'b', 'a'), ('R', 'a', 'b')):   # limbs twisted out of long balloons, colours crossed
        P = lambda b_: V(*J[b_ + S_][0]); sausage(P('UpperArm_') - norm(P('LowerArm_') - P('UpperArm_')) * .06, P('LowerArm_'), .092, c, 'UpperArm_' + S_); sausage(P('LowerArm_') - .0, P('Hand_'), .082, d, 'LowerArm_' + S_)
        sausage(P('UpperLeg_') + V(0, 0, .06), P('LowerLeg_'), .115, c, 'UpperLeg_' + S_, 8); sausage(P('LowerLeg_'), P('Foot_') + V(0, 0, -.02), .098, d, 'LowerLeg_' + S_)
        zshoe(add, J, S_, 1.12, 'shoe2', 7, 1.45); f = parts[-1]; f.v[:, 1] = np.where(f.v[:, 1] < -.05, f.v[:, 1] * 1.25, f.v[:, 1]); zhand(add, J, S_, 1.15, 1.45, 'grip' if S_ == 'L' else 'relax', zone='glove', curl=.6, fn=3, n=5)
        w, e = P('Hand_'), P('LowerArm_'); dd = norm(w - e); add(limb([(*(w + dd * o), r, r) for o, r in ((-.045, .035), (-.035, .070), (.0, .078), (.012, .03))], 7, 'ruff', (0, 1, 0)), rigid('LowerArm_' + S_))
    q = np.linspace(0, tau, 14, endpoint=False); add(grid(np.array([[(math.sin(a) * r, .0 - math.cos(a) * r, z + dz * (-1) ** i) for i, a in enumerate(q)] for r, z, dz in ((.09, 1.19, 0), (.235, 1.195, .030), (.250, 1.225, .030), (.10, 1.265, 0))]), lambda j, i: 'curl' if j == 1 else 'ruff', caps=(False, False)), 'Chest'); parts[-1].closed = False
    if (vnormals(parts[-1].v, parts[-1].f)[14:28, 2]).sum() > 0: parts[-1].f = [x[::-1] for x in parts[-1].f]
    b = V(0, -.03, 1.265); H = .30; W = 1.12; i0 = len(parts); FB, at = zhead(add, tuple(b), H, W, jaw=.32, eyes=(.092, .072), smile=2.0, cols=(0, 14, 30, 52, 88, 135, 180), nose=.05, brow=.05); HW = rigid('Head')
    def face(z, p, n, c):   # greasepaint
        k = (p - b) / H; f = k[:, 1] < -.06; ax = np.abs(k[:, 0]) / W; c = mix(c, hexc('#f0e8d8'), (.88 * f * sstep(.90, .74, k[:, 2]))[:, None]); c = mix(c, hexc('#2f7fae'), (f * np.exp(-((ax - .15) / .06) ** 2 - ((k[:, 2] - .60) / .10) ** 2))[:, None])
        return mix(c, hexc('#d4303a'), (f * sstep(1.25, .75, np.hypot(ax / .20, (k[:, 2] - .20) / .10)))[:, None])
    repaint(parts[i0], face); add(ball(at(0, .43) + V(0, -.012, 0), .046, 'nose', 8, 5), HW)
    for s in (1, -1):
        for x, y, z, r in ((.41, .05, .63, .068), (.44, .13, .43, .080)): add(ball(b + V(s * x * H * W, y * H + .02, z * H), r, 'curl', 6, 4, R3(20 * s, 30, 10)), HW)
    RH = R3(-4, 16, 0); ht = rev([(.045, .0), (.095, -.004), (.100, .010), (.062, .014), (.060, .035), (.060, .038), (.062, .085), (.035, .110), (.003, .112)], lambda j, i: 'yel' if j == 4 else 'hat', 7); ht.v = ht.v @ RH.T + b + V(.035, .005, .950 * H); add(ht, HW)
    # the bunch: five grim faces on strings, two groups that sway apart
    for B_, x, y, z, r, zone, tl, dz in (('BalA', .0, .02, 1.17, .185, 'b_r', 0, 0), ('BalA', -.30, .02, .93, .155, 'b_y', -8, .02), ('BalB', .30, .0, .95, .160, 'b_v', 9, .01), ('BalB', .06, .25, .90, .150, 'b_g', 4, .0), ('BalA', -.01, -.22, .80, .145, 'b_p', -3, .0)):
        c = G + V(x, y, z); R_ = R3(0, tl, 0); u = ball((0, 0, 0), (r, r, r * 1.18), zone, 8, 5); u.v[:, :2] *= (1 - .22 * sstep(.2, -1.1, u.v[:, 2] / r))[:, None]; sf = bvh(u); ps = [u, limb([(0, 0, -r * 1.12, r * .10, r * .10), (0, 0, -r * 1.34, r * .24, r * .24)], 5, zone, (1, 0, 0))]
        def sheet_(pts): v = [V(*sf.ray_cast(Vector((a * r, -2, e * r)), Vector((0, 1, 0)))[0]) + V(0, -.007, 0) for a, e in pts]; p = Part(v, [tuple(range(len(v)))], 'dark', False); p.f = [f[::-1] for f in p.f] if vnormals(p.v, p.f).sum(0)[1] > 0 else p.f; return p
        for s in (1, -1): ps.append(sheet_([(s * .14, .16), (s * .52, .44), (s * .50, .10), (s * .30, .02)]))   # angry eyes, a crooked mouth
        ps += [sheet_([(-.46, -.42), (-.24, -.26), (-.22, -.46)]), sheet_([(-.24, -.26), (0, -.22), (.0, -.44), (-.22, -.46)]), sheet_([(0, -.22), (.24, -.26), (.22, -.46), (0, -.44)]), sheet_([(.24, -.26), (.46, -.42), (.22, -.46)])]
        for p in ps: p.v = p.v @ R_.T + c; add(p, B_)
        add(rod(G - V(0, 0, .10), c + R_ @ V(0, 0, -r * 1.2), .0065, 'string', 3), B_)
    body = finish_mesh(parts, PAL, rig, False, ao=.40, seed=2); rig.scaled.update(Belly=1, Head=1); up = lambda f: upright(rig, f, BalA='Hand_L', BalB='Hand_L')
    def move(t):   # bounces on his own belly
        y = C(t); return dict(hips=V(.05 * S(t + .02), 0, -.025 + .040 * C(2 * t - .5)), Hips=(-4, 8 * S(t), -9 * y), Spine=(0, -5 * S(t), 5 * y), Chest=(0, -6 * S(t), 7 * y), Neck=(2, 0, 0), Head=(2, 11 * S(t - .1), 0), foot_L=foot(t, .62, 1, 1.5, .03, 20), foot_R=foot(t + .5, .62, 1, 1.5, -.03, -20), hand_L=(.50, -.26, 1.27 + .035 * S(2 * t)), pole_L=(1, .4, -.6), blade_L=(0, -.1, 1), hand_R=(-.60, -.10 - .10 * y, 1.10 + .05 * S(2 * t)), pole_R=(-1, .5, -.5), Hand_R=(0, 25, 0),
            sway_BalA=(-12 + 5 * S(2 * t - .1), 8 * S(t - .15), 0), sway_BalB=(-9 + 6 * S(2 * t - .25), 9 * S(t - .3), 0), scale_Belly=1 + .035 * C(2 * t - .1), scale_Head=1)
    M = flat(move(0)); rig.clip('Move', 1.0, up(move), True)
    K = keyed([(0, M), (.12, dict(hips=(0, 0, -.07), Hips=(4, 0, 0), Spine=(4, 0, 0), Chest=(4, 0, 0), Head=(6, 0, 0), foot_L=(.06, -.04, 0, 0, 26), foot_R=(-.06, -.02, 0, 0, -26), scale_Belly=.93)), (.26, dict(hips=(0, 0, -.01), Chest=(-6, 0, 0), Head=(-10, 0, 0), hand_L=(.60, -.16, 1.36), hand_R=(-.62, -.16, 1.36), scale_Belly=1.16, sway_BalA=(0, -8, 0), sway_BalB=(0, 8, 0))), (.40, dict(scale_Belly=1.10)), (.54, dict(hips=(0, 0, .02), foot_L=(.09, -.04, .01, 12, 30), foot_R=(-.09, -.02, .01, 12, -30), hand_L=(.66, -.14, 1.40), hand_R=(-.68, -.14, 1.44), scale_Belly=1.34, scale_Head=1.06)), (.66, dict(scale_Belly=1.26, Head=(-14, 0, 0))), (.82, dict(scale_Belly=1.50, scale_Head=1.14, sway_BalA=(0, -16, 0), sway_BalB=(0, 16, 0))), (1, dict(hips=(0, 0, .05), scale_Belly=1.68, scale_Head=1.20, Head=(-18, 0, 0)))])
    def swell(t):
        P = dict(K(t)); j = float(sstep(.3, 1, t)); a, c = math.sin(t * 61), math.sin(t * 47 + 1); P['Hips'] = P['Hips'] + V(0, 5 * j * a, 3 * j * c); P['Chest'] = P['Chest'] + V(0, 4 * j * c, 0); P['Head'] = P['Head'] + V(3 * j * c, 10 * j * a, 0); P['hand_R'] = P['hand_R'] + V(0, 0, .05 * j * a); P['hand_L'] = P['hand_L'] + V(0, 0, .03 * j * c); P['sway_BalA'] = P['sway_BalA'] + V(0, 6 * j * a, 0); return P
    rig.clip('Attack', 2.0, up(swell), False)
    rig.clip('Death', .8, up(die(M, J, 1, .30, dict(hand_L=(.62, -.10, 1.42), pole_L=(1, .1, -.5), hand_R=(-.62, -.05, 1.20), pole_R=(-1, .1, .4), scale_Belly=.62, sway_BalA=(20, -14, 0), sway_BalB=(26, 18, 0)), dict(scale_Belly=1.12))), False); return rig, [body], 2.15, (0, -.02, 1.44)

# ================================================================ boss: the Director
def whipped(rig, fn, L, r=.05, n=6):
    """whip = angle of each link in the world (0 hangs, 90 forward, -90 back), wside = its sideways part; links never sink into the floor."""
    def g(t):
        P = fn(t); _, D, pos = rig.solve(P); Dp = D['Hand_R']; p = pos['Whip1']; e = V(0, -1, 0)
        for i in range(n):
            a = math.radians(P['whip'][i]); d = norm((P['wside'][i], -math.sin(a), -math.cos(a))); lo = (float(np.ravel(P.get('floor', r))[0]) - p[2]) / L
            if d[2] < lo: h = d[:2] + V(0, 1e-3); z = min(.95, lo); d = np.r_[h / np.linalg.norm(h) * math.sqrt(1 - z * z), z]
            K = np.array(Vector(Dp @ e).rotation_difference(Vector(d)).to_matrix()) @ Dp; P[f'Whip{i + 1}'] = dmap(Dp.T @ K); p = p + d * L; Dp = K
        return P
    return g
def park_boss():
    PAL = {**BASE, 'coat': ('#a52a3a', MATTE), 'coat2': ('#7c1f33', MATTE), 'lining': ('#2f2140', MATTE), 'vest': ('#3b2a4e', MATTE), 'vest2': ('#4d3862', MATTE), 'gold': ('#f0bd4a', GLOSS), 'gold2': ('#c08a34', MATTE), 'pants': ('#e2d6be', MATTE), 'boot': ('#2a2030', GLOSS), 'bone': ('#ece2cc', MATTE), 'glove': ('#f4efe4', MATTE), 'glow': ('#ffd44a', GLOW), 'hair': ('#2a2130', GLOSS), 'hat': ('#2d2338', GLOSS), 'whip': ('#4a2432', GLOSS), 'mouth': ('#3a1428', MATTE), 'dark': ('#2a2130', MATTE)}
    J = joints((.19, 0, 1.72), (.22, -.05, .97), (.23, .05, .18), (.25, -.32, .05), (.43, .04, 2.74), (.73, .10, 2.20), (.94, -.06, 1.68), (0, 0, 1.80), (0, 0, 2.02), (0, .01, 2.30), (0, -.03, 2.90), (0, -.09, 3.02), (0, -.09, 3.6), hand=.34, extra={'Tail_L': ((.14, .15, 1.95), (.18, .35, .80), 'Hips'), 'Tail_R': ((-.14, .15, 1.95), (-.18, .35, .80), 'Hips')})
    c0 = V(.078, 0, .034); W0 = to_hand(J, 'R', tilt(Part([c0 + V(0, .165, 0)], [], 'x')), 2.5).v[0]; L = .48; WP = [W0 + V(0, -L * i, 0) for i in range(7)]
    for i in range(6): J[f'Whip{i + 1}'] = (tuple(WP[i]), tuple(WP[i + 1]), f'Whip{i}' if i else 'Hand_R')
    rig, parts, add = zkit(J, 620); rig.bend = 80; BW = body_w(J, .12, .06)
    T = Torso([(1.60, .27, .21, .21, 0, 2.2), (1.80, .27, .20, .20, 0, 2.2), (2.02, .235, .175, .175, 0, 2.2), (2.30, .30, .23, .22, .0, 2.3), (2.58, .37, .24, .26, .02, 2.4), (2.76, .35, .18, .24, .03, 2.4), (2.87, .22, .14, .18, .02, 2.1), (2.94, .135, .125, .13, -.02, 2), (3.12, .12, .115, .12, -.06, 2)])
    n = 16; ztorso(add, J, T, [1.62, 1.86, 2.02, 2.25, 2.48, 2.68, 2.80, 2.88, 2.95, 3.12], n, lambda j, i: 'cream' if j >= 6 else 'pants' if j == 0 else 'vest2' if i % 2 else 'vest', w=BW, warp=.45)
    for z in (2.08, 2.22, 2.36, 2.50): add(ball(on(T, 0, z, .006), (.030, .018, .030), 'gold', 6, 3), BW)
    for s in (1, -1): add(shell((0, -.165, 2.86), (s * .20, -.18, 2.90), [(0, .030, .03), (.6, .075, .035), (1, .10, .02)], 'glow2', 6, 2.6, (0, 0, 1)), 'Chest')   # bow tie
    PAL['glow2'] = ('#f0bd4a', MATTE); add(ball((0, -.185, 2.865), .045, 'gold2', 6, 4), 'Chest')
    # tailcoat: a cutaway bodice and two long tails, each on its own bone
    op = lambda z: float(interp([(1.90, 40), (2.05, 30), (2.35, 33), (2.62, 44), (2.86, 62)], z)[0, 0])
    def cp(q, z, o=.045): return V(*T(math.radians(q % 360), z, o))
    add(sheet3([[cp(mix(op(z), 360 - op(z), i / 16), z) for i in range(17)] for z in (1.90, 2.05, 2.30, 2.55, 2.74, 2.86)], lambda j, i: 'gold' if i in (0, 15) else 'coat', .035, 'lining'), BW)
    def tail(s):
        W = chain('Hips', [(V(0, 0, 1.96), (0, 0, -1), .10, 'Tail_L' if s > 0 else 'Tail_R')]); r = []
        for z, a0, f, b in ((1.99, 42, .055, 180), (1.80, 66, .10, 181), (1.50, 88, .17, 180), (1.15, 100, .25, 177), (.82, 112, .32, 172), (.70, 138, .34, 160)): r.append([V(*T(math.radians(s * a % 360), max(z, 1.62), f + .03 * math.sin(a * .13) * (z < 1.7))) * V(1, 1, 0) + V(0, 0, z) for a in np.linspace(a0, b, 8)])
        add(sheet3(r, lambda j, i: 'gold' if i == 0 or j == 4 else 'coat', .035, 'lining'), W)
    tail(1); tail(-1)
    for s in (1, -1):
        add(sheet3([[cp(s * (op(z) + o * w), z, .06) + V(0, -.02 * o, 0) for o in (0, .5, 1)] for z, w in ((2.28, 4), (2.44, 20), (2.60, 34), (2.64, 18), (2.84, 22))], 'lining', .03, both=False), BW)   # lapels
        for z in (2.10, 2.24): ribbon(add, [cp(s * (op(z) + o), z + .02 * o / 40, .075) for o in (0, 22, 44)], (0, 0, 1), (.018, .024, .018), 'gold', BW, .015); [add(ball(cp(s * (op(z) + o), z + .02 * o / 40, .085), .034, 'gold', 6, 4), BW) for o in (0, 44)]
        add(sheet3([[V(s * x, y, z) for x, y, z in r] for r in (((.14, -.20, 2.80), (.24, -.08, 2.88), (.26, .10, 2.92), (.14, .22, 2.92), (0, .25, 2.92)), ((.24, -.24, 3.12), (.36, -.06, 3.22), (.37, .16, 3.30), (.20, .32, 3.34), (0, .35, 3.35)))], 'coat2', .035, 'gold2', cen=(0, .02)), 'Chest')   # high collar
        c = J['UpperArm_L' if s > 0 else 'UpperArm_R'][0]; U = 'UpperArm_L' if s > 0 else 'UpperArm_R'; add(rev([(.03, .155), (.13, .145), (.20, .09), (.225, .02), (.245, -.09), (.20, -.08)], lambda j, i: 'gold2' if j >= 3 and i % 2 else 'gold', 12), lambda p, U=U: {U: .6, 'Chest': .4}).move(V(*c) + V(s * .01, 0, .02))
    for S_, s in (('L', 1), ('R', -1)):
        zarm(add, J, S_, (.130, .140, .098, .090, .098, .090, .082), 'coat', n=9, tt=(-.08, .08, .25, .5, .8, 1.0, 1.15, 1.5, 1.84)); a, e = V(*J['Hand_' + S_][0]), V(*J['LowerArm_' + S_][0]); d = norm(a - e)
        add(limb([(*(a - d * o), r, r) for o, r in ((.30, .10), (.295, .135), (.27, .145), (.12, .160), (.11, .09))], 9, lambda j, i: 'gold' if j == 2 else 'coat2', (0, 1, 0)), rigid('LowerArm_' + S_)).z[:] = parts[-1].z; add(limb([(*(a - d * o), r, r) for o, r in ((.13, .078), (.04, .088), (.035, .06))], 9, 'glove', (0, 1, 0)), rigid('Hand_' + S_))
        zshoe(add, J, S_, 2.1, 'boot', 9, .95); zhand(add, J, S_, 2.5, .92, 'grip', 8, 5, zone='glove')
        k, f = V(*J['LowerLeg_' + S_][0]), V(*J['Foot_' + S_][0]); add(shell(f + V(0, 0, -.03), k + V(0, -.01, .02), [(0, .110, .125), (.25, .100, .110), (.70, .122, .135), (.90, .125, .135), (.93, .145, .155), (.99, .145, .155), (1, .10, .10)], lambda j, i: 'gold' if j >= 4 else 'boot', 10, 2), 'LowerLeg_' + S_)
    zlegs(add, J, [(1.78, .25, .185, .185, 0, 2.2), (1.52, .27, .18, .20, 0, 2.2)], (.128, .088, .085, .08), 1.52, 'pants', K=6, m=3, prow=4, rows=(.2, .45, .7, .9, 1.05, 1.3))
    # head: a bone mask, long and hollow
    b = V(0, -.15, 2.98); H = .60; Wd = .86; HW = rigid('Head'); k = [(0, .07, .33, .02), (.05, .13, .38, .10), (.16, .20, .37, .22), (.30, .25, .35, .33), (.44, .31, .345, .38), (.60, .325, .355, .40), (.76, .31, .34, .40), (.90, .22, .24, .30), (1, .04, .04, .05)]
    cols = (0, 8, 17, 28, 41, 56, 76, 104, 140, 180); th = np.radians(np.r_[cols, 360 - np.array(cols[1:-1])[::-1]])
    def srf(t, u):
        a, bf, bb = interp(k, u)[0]; x, y = spt(t, a * Wd, bf, bb, 0, 2.1); f = float(sstep(.06, -.12, y)); ax = abs(x) / Wd; e = ax * .12
        d = .15 * gauss(x, .042) * gauss(u - .42, .06) + .05 * gauss(x, .05) * gauss(u - .52, .05) - .085 * gauss(ax - .155, .065) * gauss(u - .54 - e, .05) + .075 * gauss(ax - .15, .11) * gauss(u - .645 - e, .03) + .06 * gauss(ax - .23, .05) * gauss(u - .43, .04) - .065 * gauss(ax - .20, .05) * gauss(u - .28, .07) + .05 * gauss(x, .06) * gauss(u - .05, .04)
        return x, y - float(d) * f, u
    def paint(z, p, n_, c):
        q = (p - b) / H; ax = np.abs(q[:, 0]) / Wd; fr = q[:, 1] < -.1; e = np.exp(-((ax - .155) / .085) ** 2 - ((q[:, 2] - .55 - ax * .12) / .07) ** 2) * fr; c = mix(c, hexc('#3a2444'), (.95 * np.clip(e * 1.3, 0, 1))[:, None]); return mix(c, hexc('#a8809a'), (.7 * np.exp(-((ax - .20) / .06) ** 2 - ((q[:, 2] - .28) / .08) ** 2) * fr)[:, None])
    h = grid(np.array([[srf(t, u) for t in th] for u in (0, .05, .11, .18, .24, .30, .36, .42, .48, .54, .60, .65, .72, .84, .96)]) * H, 'bone').move(b); h.ao = .5; add(h, HW).paint(paint); FB = bvh(h); at = lambda x, u: V(x * H * Wd, float(FB.ray_cast(Vector((x * H * Wd, b[1] - H, b[2] + u * H)), Vector((0, 1, 0)))[0].y), b[2] + u * H)
    for s in (1, -1):
        c = at(.155 * s, .565); add(ball(c + V(0, .004, 0), (.070, .034, .042), 'glow', 8, 4, R3(0, -20 * s, 0)), HW); add(ball(c + V(-.010 * s, -.030, -.004), (.013, .008, .030), 'dark', 4, 3), HW)
        m = at(.02 * s, .335); add(limb([(m[0], m[1] - .016, m[2] + .004, .020, .018), (m[0] + s * .085, m[1] - .016, m[2] - .020, .020, .017), (m[0] + s * .170, m[1] + .030, m[2] - .004, .015, .014), (m[0] + s * .235, m[1] + .040, m[2] + .060, .011, .010), (m[0] + s * .235, m[1] + .034, m[2] + .115, .009, .008), (m[0] + s * .190, m[1] + .024, m[2] + .118, .005, .005)], 6, 'hair', (0, 1, 0), (.4, .5)), HW)
        add(limb([(s * .245 * H * Wd * 1.2, b[1] + .03, b[2] + .78 * H, .05, .07), (s * .30 * H * Wd * 1.2, b[1] + .06, b[2] + .50 * H, .045, .10), (s * .26 * H * Wd * 1.2, b[1] + .10, b[2] + .22 * H, .03, .08), (s * .34 * H * Wd * 1.2, b[1] + .10, b[2] + .08 * H, .005, .01)], 6, 'hair', (1, 0, 0)), HW)
    mz = lambda x: b[2] + H * (.205 + .075 * (x / (.21 * H)) ** 2); mw = .20 * H * Wd   # a grin far too wide
    add(decal(FB, -mw, mw, lambda x: mz(x) + .030 * H * (1 - (abs(x) / mw) ** 4), lambda x: mz(x) - .050 * H * (1 - (abs(x) / mw) ** 3), 11, 2, 'mouth', .006 * H, start=b[1] - H), HW)
    for i in range(-3, 4): x = i * mw * .245; add(decal(FB, x - mw * .10, x + mw * .10, lambda q: mz(q) + .022 * H, lambda q: mz(q) - (.036 - .004 * abs(i)) * H, 2, 2, 'bone', .013 * H, start=b[1] - H), HW)
    a = np.radians(np.linspace(80, 280, 9)); add(sheet3([[(math.sin(q) * w * H, b[1] - math.cos(q) * w * 1.22 * H, b[2] + u * H) for q in a] for u, w in ((.12, .25), (.40, .33), (.80, .31))], 'hair', .02, both=False, cen=(0, b[1])), HW)
    RH = R3(-7, 5, 0); hc = V(0, -.10, 3.42); hat = rev([(.16, .02), (.40, -.01), (.47, .055), (.45, .085), (.38, .035), (.235, .035), (.230, .18), (.236, .19), (.232, .50), (.285, .76), (.265, .785), (.20, .77), (.02, .765)], lambda j, i: 'coat' if j == 5 else 'gold2' if j in (2, 9) else 'hat', 16); hat.v[:, 0] *= 1.0; hat.v = hat.v @ RH.T + hc; add(hat, HW)
    add(star(hc + RH @ V(0, -.236, .115), .125, 'gold', RH @ V(0, -1, .05), RH @ V(0, 0, 1)), HW)
    # whip and cane
    inhand(add, J, 'R', 2.5, [limb([(c0[0], y, c0[2], r, r) for y, r in ((-.11, .012), (-.10, .024), (-.075, .015), (.13, .014), (.15, .020), (.168, .015))], 7, lambda j, i: 'gold' if j in (0, 1, 3, 4) else 'dark', (1, 0, 0))])
    WW = chain('Hand_R', [(WP[i], (0, -1, 0), .11, f'Whip{i + 1}') for i in range(6)]); wn = 25; add(limb([(*(W0 + V(0, -L * 6 * u, 0)), r, r) for u, r in zip(np.linspace(0, 1, wn), np.linspace(.044, .017, wn))], 5, lambda j, i: 'gold2' if j % 4 == 0 else 'whip', (1, 0, 0)), WW); e = W0 + V(0, -L * 6, 0); add(limb([(*(e + V(0, y, 0)), r, r) for y, r in ((.04, .012), (-.02, .050), (-.08, .030), (-.17, .003))], 5, 'glow', (1, 0, 0)), WW)
    CL = .82; inhand(add, J, 'L', 2.5, [limb([(c0[0], y, c0[2], r, r) for y, r in ((-CL, .008), (-CL + .04, .012), (.09, .015), (.10, .026), (.125, .026), (.13, .016))], 7, lambda j, i: 'gold' if j in (0, 3, 4) else 'dark', (1, 0, 0)), ball(c0 + V(0, .175, 0), .047, 'glow', 8, 6)] + [tube([(c0[0] + math.sin(q) * .056 * x, .175 - math.cos(q) * .056, c0[2] + math.sin(q) * .056 * y, .0055, .0055) for q in np.linspace(0, tau, 11)], 4, 11, 'gold', side=(y, 0, x), round_=(0, 0)) for x, y in ((1, 0), (0, 1))], False)
    body = finish_mesh(parts, PAL, rig, False, ao=.5, ao_dist=.45, seed=2); hang = (-6, -10, -18, -35, -70, -88); no = (0,) * 6; CZ = (CL + .01) * 2.5
    cane = dict(blade_L=(.04, .10, 1), knuck_L=(0, -2, 0), pole_L=(1, .5, 0))
    def move(t):   # long unhurried strides; the cane taps once a cycle, the whip drags behind
        y = C(t); P = dict(hips=V(.08 * S(t + .02), 0, -.08 - .04 * C(2 * t - .16)), Hips=(3, 6 * S(t), -7 * y), Spine=(4, -3 * S(t), 4 * y), Chest=(5, -6 * S(t), 7 * y), Neck=(2, 0, -3 * y), Head=(4, 8 * S(t), -4 * y), foot_L=foot(t, 1.75, 1, 1.2, -.05, 8), foot_R=foot(t + .5, 1.75, 1, 1.2, .05, -8), whip=[h + 9 * math.sin(tau * (2 * t - .09 * i)) for i, h in enumerate(hang)], wside=[-.05 + .16 * math.sin(tau * (t - .10 * i)) for i in range(6)], Tail_L=(7 + 8 * C(2 * t - .2), -4 + 4 * S(t), 0), Tail_R=(7 + 8 * C(2 * t - .3), 4 + 4 * S(t), 0))
        return world(rig, P, hand_L=(.66, -.86 + .22 * y, CZ + .05 + .16 * max(0, -S(t + .02))), hand_R=(-.82, -.34 - .10 * y, 2.12 + .03 * S(2 * t)), pole_R=(-1, .6, -.4), blade_R=(-.05, -.75, -.35), **{**cane, 'blade_L': (.05, -.04 + .22 * y, 1)})
    M = flat(move(0)); Wh = lambda f: whipped(rig, f, L); rig.clip('Move', 1.6, Wh(move), True); up = lambda *a: tuple(a)
    B1 = world(rig, dict(hips=(0, .16, -.10), Hips=(-6, 0, -12), Spine=(-6, 0, -10), Chest=(-10, 0, -14), Neck=(4, 0, 12), Head=(6, 0, 14), foot_L=(-.03, -.42, 0, 0, 10), foot_R=(.03, .36, 0, 0, -14)), hand_R=(-.70, .20, 3.50), pole_R=(-1, .3, -.4), blade_R=(-.1, .75, .65), knuck_R=(0, 0, 0), hand_L=(.72, -.85, 2.25), **cane)
    B2 = world(rig, dict(hips=(0, -.22, -.26), Hips=(12, 0, 6), Spine=(12, 0, 8), Chest=(14, 0, 14), Neck=(-14, 0, -8), Head=(-12, 0, -12), foot_L=(-.03, -.62, 0, 0, 10), foot_R=(.03, .50, .06, 18, -14)), hand_R=(-.28, -1.32, 2.55), pole_R=(-1, .3, -.4), blade_R=(.02, -1, .05), hand_L=(1.05, -.25, 2.2), **{**cane, 'blade_L': (.15, -.55, .8)})
    rig.clip('Attack', 1.4, Wh(keyed([(0, {**M, 'whip': hang, 'wside': no}), (.26, dict(B1, whip=(-125, -105, -85, -65, -50, -45), wside=(-.1,) * 6, Tail_L=(0, -4, 0), Tail_R=(0, 4, 0))), (.44, dict(hips=(0, .20, -.12), whip=(-150, -138, -120, -100, -80, -62), wside=no)), (.52, dict(whip=(-215, -190, -165, -145, -128, -110))), (.575, dict(whip=(-258, -240, -215, -190, -168, -145))), (.60, dict(B2, whip=(-266, -262, -250, -228, -200, -175), Tail_L=(26, -6, 0), Tail_R=(26, 6, 0))),
        (.635, dict(whip=(-268, -268, -268, -267, -266, -264))), (.72, dict(whip=(-278, -276, -274, -272, -270, -268), Tail_L=(4, -4, 0), Tail_R=(4, 4, 0))), (.86, dict(whip=(-330, -322, -312, -302, -294, -286))), (1, {**M, 'whip': tuple(h - 360 for h in hang), 'wside': no})])), False)
    CT = [(0, -.34, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 40), (.46, .44, .24, 72), (.64, .10, .30, 60), (.82, -.34, .22, 14), (.93, -.44, .08, -6), (1, -.34, .02, -4)]
    def charge(t):
        y = C(t); return world(rig, dict(hips=V(0, -.15, -.24 - .07 * C(2 * t - .24)), Hips=(24, 3 * S(t), -8 * y), Spine=(12, 0, 5 * y), Chest=(8, 0, 8 * y), Neck=(-12, 0, -3 * y), Head=(-16, 5 * S(2 * t), -4 * y), foot_L=foot(t, 1.6, tab=CT, x=-.04, yaw=6), foot_R=foot(t + .5, 1.6, tab=CT, x=.04, yaw=-6), Tail_L=(42 + 10 * S(2 * t), -10, 0), Tail_R=(42 + 10 * S(2 * t + .2), 10, 0), whip=[-w + 12 * math.sin(tau * (2 * t - .16 * i)) for i, w in enumerate((70, 80, 85, 85, 80, 78))], wside=[.10 * math.sin(tau * (t - .15 * i)) for i in range(6)]),
            hand_L=(.52, -1.25 + .06 * y, 2.35), pole_L=(1, .5, -.3), blade_L=(-.05, -1, .22), hand_R=(-.80, .10 - .10 * y, 2.0), pole_R=(-1, .7, 0), blade_R=(-.1, .3, -1))
    rig.clip('Charge', .6, Wh(charge), True)
    SM = world(rig, dict(hips=(0, .06, .02), Hips=(-4, 0, 0), Spine=(-8, 0, 0), Chest=(-12, 0, 0), Neck=(-4, 0, 0), Head=(-8, 0, 0), foot_L=(.10, -.18, 0, 0, 16), foot_R=(-.10, .14, 0, 0, -16)), hand_L=(1.36, -.30, 3.10), pole_L=(.3, .5, -1), blade_L=(.35, -.12, 1), knuck_L=(1, 0, 0), hand_R=(-1.36, -.30, 3.10), pole_R=(-.3, .5, -1), blade_R=(-.5, -.1, .85), knuck_R=(-1, 0, 0))
    rig.clip('Summon', 1.2, Wh(keyed([(0, {**M, 'whip': hang, 'wside': no}), (.20, dict(hips=(0, -.06, -.26), Spine=(14, 0, 0), Chest=(14, 0, 0), Head=(10, 0, 0), Tail_L=(4, 0, 0), Tail_R=(4, 0, 0), **{q: v for q, v in world(rig, dict(hips=(0, -.06, -.26), Spine=(14, 0, 0), Chest=(14, 0, 0)), hand_L=(.42, -.80, 2.1), blade_L=(-.3, -.1, 1), hand_R=(-.42, -.80, 2.1), blade_R=(.3, -.3, .8)).items() if q[:5] in ('hand_', 'blade')})), (.46, dict(SM, Tail_L=(14, -52, -14), Tail_R=(14, 52, 14), whip=(176, 170, 120, 60, 20, 0), wside=(-1, -1.6, -2, -1.4, -.6, .3))), (.60, dict(Tail_L=(10, -40, -10), Tail_R=(10, 40, 10), whip=(150, 120, 80, 40, 10, -10), wside=(-1.2, -1.8, -1.6, -.8, -.2, .5))), (.76, dict(SM, Tail_L=(12, -46, -12), Tail_R=(12, 46, 12))), (1, {**M, 'whip': hang, 'wside': no})])), False)
    rig.clip('Death', .8, Wh(die({**M, 'whip': hang, 'wside': no, 'floor': .05}, J, 1, .42, dict(floor=.215, hand_L=(1.20, -.10, 2.7), pole_L=(1, .1, -.5), blade_L=(.8, -.1, .5), knuck_L=(0, 0, 0), hand_R=(-1.15, -.12, 2.3), pole_R=(-1, .1, .4), blade_R=(-.8, -.1, .5), knuck_R=(0, 0, 0), whip=(-20, 10, 40, 60, 80, 90), wside=(-1, -1, -1, -.8, -.5, .2), Tail_L=(-27, -24, 0), Tail_R=(-27, 24, 0)), dict(Tail_L=(14, -72, 0), Tail_R=(14, 72, 0)))), False); return rig, [body], 4.2, (0, -.1, 3.45)

PARK = ['park_brute', 'park_spitter', 'park_doll', 'park_balloon', 'park_boss']; EXTRA = {'park_doll': [('Freeze', (0, .2, .4, .6, .8), 30)], 'park_boss': [('Charge', (0, .2, .4, .6, .8), 70), ('Summon', FIVE, 25)]}
if __name__ == '__main__':
    for name in [a for a in sys.argv if a in PARK] or PARK:
        reset(); rig, obs, H, head = globals()[name]()
        rig.ground(obs[0], ('Hand_', 'LowerArm_', 'Twist_', 'Tail', 'Whip')); clips = [('Move', (0, .2, .4, .6, .8), 70), ('Move', (0, .2, .4, .6, .8), 20), ('Attack', (0, .3, .45, .6, .8), 60), ('Death', (.15, .4, .6, .8, 1), 60)] + EXTRA.get(name, [])
        finish(name, rig, obs, H, head, clips)
        if '--nopic' not in sys.argv: game_view(name, rig, H)
