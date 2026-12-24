# Two bones that reach for a point: shoulder stays, the elbow goes towards the pole. Rh: how the hand is turned; without it the wrist stays straight.
def reach(P, s, w, pole, Rh=None, say=''):
    U, Lw, H = 'UpperArm_' + s, 'LowerArm_' + s, 'Hand_' + s; S_ = P[U].translation; a_ = (p0(T0, Lw) - p0(T0, U)).length; b_ = (p0(T0, H) - p0(T0, Lw)).length; d_ = (w - S_).length; m_ = min(d_, (a_ + b_) * .995); e_ = (w - S_).normalized()
    pole = Vector(pole); pole = (pole - e_ * pole.dot(e_)).normalized(); x_ = (a_ * a_ - b_ * b_ + m_ * m_) / (2 * m_); E_ = S_ + e_ * x_ + pole * math.sqrt(max(0, a_ * a_ - x_ * x_)); at = w if Rh else S_ + e_ * m_
    gp = rot(P['Clavicle_' + s]) @ rot(T0['Clavicle_' + s]).inverted(); v = (E_ - S_).normalized(); gu = (gp @ GO(T0, U, Lw)).rotation_difference(v).to_matrix() @ gp; v2 = (at - E_).normalized(); gl = (gu @ GO(T0, Lw, H)).rotation_difference(v2).to_matrix() @ gu; tw = 0
    if Rh:   # the turn of the hand is shared out along the arm, so the sleeve does not wring
        q = (Rh @ gl.inverted()).to_quaternion(); tw = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(v2), q.w); tw = (tw + math.pi) % (2 * math.pi) - math.pi; gl = Matrix.Rotation(tw * .55, 3, v2) @ gl; gu = Matrix.Rotation(tw * .2, 3, v) @ gu
    if say: print(say, s, 'reach %.2f of %.2f twist %.0f' % (d_, a_ + b_, math.degrees(tw)), 'bend %.0f' % math.degrees((Rh @ GO(T0, Lw, H)).angle(v2)) if Rh else '')
    P[U] = Matrix.Translation(S_) @ (gu @ rot(T0[U])).to_4x4(); P[Lw] = Matrix.Translation(E_) @ (gl @ rot(T0[Lw])).to_4x4(); P[H] = Matrix.Translation(at) @ ((Rh or gl) @ rot(T0[H])).to_4x4()
    for n, v_ in EXTRA.items():
        if v_[0] == H: P[n] = P[H] @ T0[H].inverted() @ T0[n]
