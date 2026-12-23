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

PARK = ['park_brute', 'park_spitter', 'park_doll', 'park_balloon', 'park_boss']; EXTRA = {'park_doll': [('Freeze', (0, .2, .4, .6, .8), 30)], 'park_boss': [('Charge', (0, .2, .4, .6, .8), 70), ('Summon', FIVE, 25)]}
if __name__ == '__main__':
    for name in [a for a in sys.argv if a in PARK] or PARK:
        reset(); rig, obs, H, head = globals()[name]()
        rig.ground(obs[0], ('Hand_', 'LowerArm_', 'Twist_', 'Tail', 'Whip')); clips = [('Move', (0, .2, .4, .6, .8), 70), ('Move', (0, .2, .4, .6, .8), 20), ('Attack', (0, .3, .45, .6, .8), 60), ('Death', (.15, .4, .6, .8, 1), 60)] + EXTRA.get(name, [])
        finish(name, rig, obs, H, head, clips)
        if '--nopic' not in sys.argv: game_view(name, rig, H)
