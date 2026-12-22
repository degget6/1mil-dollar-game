import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from figure import *
clear(); cam = stage(size=(700, 700), world=(.05, .045, .08)); B = Body(1); print('weights', B.W.shape, 'unweighted', int((B.W.sum(1) < .5).sum()))
m = region(B, 'handL'); v, f, b, W = sub(B.v, B.f, m, B.b, B.W); n = normals(v, f); out = []
for nm, ang, sp in (('open', None, 0), ('grip', GRIP, 1.), ('loose', LOOSE, .6)):
    q = v
    if ang: M, d, ac, pm = finger_pose(B.J, 'L', ang, sp); q = skin_to(v, W, B.N, M)
    o = make(nm, q, f, col=skin(b, n), mat=pbr('s', rough=.5, sss=.1, vcol=True)); t = q.mean(0)
    if nm == 'open': rig3(t, .2)
    for i, (yw, pt) in enumerate(((90, 0), (-60, 0), (0, 0))): out.append(f'{WORK}/h_{nm}{i}.png'); shot(cam, out[-1], t, .85, yw, pt)
    o.hide_render = True
sheet(out, f'{WORK}/hand.png', 3)
