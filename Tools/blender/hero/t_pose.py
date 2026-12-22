import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pose import *; from hair import *
clear(); cam = stage(size=(620, 1150), world=(.05, .045, .08)); B = Body(1); J = B.J; hold = {}; FM = {}
for S in 'LR': M, *_ = finger_pose(J, S, GRIP, -1.); FM.update(M); hold[S] = grip_axes(J, S, M)
print('grip', {S: [x.round(3).tolist() for x in hold[S]] for S in hold})
P = [bare(B), top(B), vest(B), collar(B), trousers(B)]; P += [sew(B, belt(P[-1]))] + [gloves(B, s) for s in 'LR'] + [sew(B, p, 'Foot_' + S) for S in 'LR' for p in shoe(S)]
UP = V(0, 0, .105); h = build(); s_ = shell(); P += [sew(B, Part(n, q[0] + UP, q[1], kind=k), 'Head') for n, q, k in (('hair', h, 'hair'), ('shell', s_, 'hair'), ('frame', glasses()[0], 'cloth'))]
for n, (v, f) in katana().items(): P.append(sew(B, Part('k_' + n, seat(v, *hold['R']), f), 'Hand_R'))
for n, (v, f) in scabbard().items(): P.append(sew(B, Part('s_' + n, seat(v, *hold['L']), f), 'Hand_L'))
COL = {'top': ('#7a2a46', .75), 'vest': ('#e0a91c', .6), 'collar': ('#23222e', .55), 'trousers': ('#17161f', .28), 'belt': ('#5a3a2a', .5), 'glove': ('#201e29', .5), 'shoe': ('#15141c', .22), 'sole': ('#0f0e15', .6), 'heel': ('#121119', .3), 'hair': ('#15131d', .35), 'shell': ('#0a0810', .6), 'frame': ('#0b0a10', .3), 'k_blade': ('#cfd6e6', .2), 'k_hilt': ('#d9a520', .6), 's_sheath': ('#16141f', .2), 's_cordband': ('#c02a26', .6)}
rig = make_rig(J, hold); D = {k: v for k, v in deltas(rig, MENU).items() if k in B.N}
for S in 'LR':
    for k in B.N:
        if k in FM and k.endswith(S): D[k] = D['Hand_' + S] @ FM[k]
for p in P:
    p.pv = skin_to(p.v, p.W, B.N, D); c, r = COL.get(p.name.rstrip('LR'), ('#d9a93a', .3)); make(p.name, p.pv, p.f, col=skin(p.b, p.n0) if p.name == 'skin' else None, mat=pbr(p.name, c, r) if p.name != 'skin' else pbr('skin', rough=.45, sss=.1, vcol=True))
for s in (1, -1): e = eyeball(s); make('eye', skin_to(e[0] + UP, np.eye(len(B.N))[[B.N.index('Head')] * len(e[0])], B.N, D), e[1], col=eye_paint(e[3], e[4]), mat=pbr('eye', rough=.2, coat=1., vcol=True))
rig3((0, -.03, 1.2), .8); out = []
for i, y in enumerate((0, 35, -35, 180)): out.append(f'{WORK}/p{i}.png'); shot(cam, out[-1], (0, -.02, .90), 5.0, y, 2)
sheet(out, f'{WORK}/pose.png'); cam_ = cam; bpy.context.scene.render.resolution_y = 620; out = []
for S, y in (('R', 0), ('R', -80), ('R', 70), ('L', 0), ('L', 80), ('L', -70)): c = (D['Hand_' + S] @ np.r_[hold[S][0], 1])[:3]; out.append(f'{WORK}/ph{S}{y}.png'); shot(cam, out[-1], c, 1.0, y, 5)
sheet(out, f'{WORK}/pose_hands.png', 3)
out = []
for y, z, d in ((0, 1.42, 1.5), (40, 1.42, 1.5), (-50, 1.42, 1.5), (180, 1.36, 1.7), (0, 1.60, .75), (30, 1.60, .75)): out.append(f'{WORK}/pt{y}{z}.png'); shot(cam, out[-1], (.02, -.06, z), d * 1.5, y, 4)
sheet(out, f'{WORK}/pose_top.png', 3)
