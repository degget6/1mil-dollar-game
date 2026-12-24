# Raven aims: the torso turns side on, the gun comes up level, both hands stay on it. The clip Shoot is that pose with one kick of a shot.
SC = lambda q: Vector(T(np.asarray(q))); CANT = Vector((math.sin(math.radians(6)), 0, math.cos(math.radians(6))))
AIM = dict(yaw=(-14, -24), lean=(5, 3), at=(-.115, -.30, 1.27), el_R=(-.75, .35, -.75), el_L=(.45, .05, -.95), head=(38, 4)); AIM.update(eval(os.environ.get('AIM', '{}')))
def aim(k=0, say=''):   # k: how much of the kick
    y1, y2 = AIM['yaw']; l1, l2 = AIM['lean']; hy, hx = AIM['head']
    P = pose({'Spine': Z(math.radians(y1)) @ X(l1 - 1.0 * k), 'Chest': Z(math.radians(y2 - 1.5 * k)) @ X(l2 - 1.8 * k), 'Neck': Z(math.radians(hy * .4)) @ X(-l1 * .5), 'Head': Z(math.radians(hy * .6)) @ X(hx) @ Yr(5), 'Clavicle_L': Z(math.radians(-10)), 'Clavicle_R': Z(math.radians(-4))})
    f = Vector((0, -math.cos(math.radians(2.4 * k)), math.sin(math.radians(2.4 * k)))); u = (CANT - f * f.dot(CANT)).normalized(); d_, u_ = Vector(GD), Vector(GU)
    Rg = Matrix((f, u.cross(f), u)).transposed() @ Matrix((d_, u_.cross(d_), u_)); G = Matrix.Translation(Vector(AIM['at']) + Vector((0, .028 * k, .004 * k))) @ Rg.to_4x4() @ Matrix.Translation(-p0(T0, 'Hand_R'))
    for s in 'RL': reach(P, s, G @ p0(T0, 'Hand_' + s), AIM['el_' + s], Rg, say)
    return P
CLIPS['Shoot'] = [aim(k, 'aim' if i == 0 else '') for i, k in enumerate((0, 1, .62, .3, .1, 0, 0))]; print('muzzle at', [round(x, 3) for x in CLIPS['Shoot'][0]['Muzzle'].translation])
