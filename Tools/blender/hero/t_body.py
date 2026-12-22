import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clothes import *; from hair import *; import time
clear(); cam = stage(size=(620, 1150), world=(.05, .045, .08)); t0 = time.time(); B = Body(1); P = [top(B), vest(B), collar(B), trousers(B)]; P += [belt(P[3])] + [gloves(B, s) for s in 'LR'] + shoe('L') + shoe('R'); sk = bare(B); print('parts', round(time.time() - t0, 1))
COL = {'top': ('#7a2a46', .75), 'vest': ('#e0a91c', .6), 'collar': ('#23222e', .55), 'trousers': ('#17161f', .28), 'belt': ('#5a3a2a', .5), 'glove': ('#201e29', .5), 'shoe': ('#15141c', .22), 'sole': ('#0f0e15', .6), 'heel': ('#121119', .3)}
make('skin', sk.v, sk.f, col=skin(sk.b, normals(sk.v, sk.f)), mat=pbr('skin', rough=.45, sss=.1, vcol=True)); tri = 2 * len(sk.f)
for p in P: c, r = COL[p.name.rstrip('LR')]; make(p.name, p.v, p.f, mat=pbr(p.name, c, r)); print(p.name, 2 * len(p.f)); tri += 2 * len(p.f)
up_ = V(0, 0, .095 + .010); h = build(); s_ = shell(); make('hair', h[0] + up_, h[1], mat=pbr('hair', '#15131d', .35)); make('shell', s_[0] + up_, s_[1], mat=pbr('sh', '#0a0810', .6)); fr, le = glasses(); make('fr', fr[0] + up_, fr[1], mat=pbr('fr', '#0b0a10', .3))
for s in (1, -1): e = eyeball(s); make('eye', e[0] + up_, e[1], col=eye_paint(e[3], e[4]), mat=pbr('eye', rough=.2, coat=1., vcol=True))
print('tris', tri + 2 * len(h[1])); rig3((0, -.03, 1.2), 1.1); out = []
for i, y in enumerate((0, 35, 90, 180)): out.append(f'{WORK}/b{i}.png'); shot(cam, out[-1], (0, -.02, .90), 5.6, y, 2)
sheet(out, f'{WORK}/body.png')
