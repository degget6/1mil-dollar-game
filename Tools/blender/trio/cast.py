# Volt throws lightning with his fists: the right one, the left one, both. The bolt leaves at .1 s, when the arm is straight; then he takes it back.
KEYS = {   # seconds: torso turn, lean, right fist, left fist
 'Cast1': [(0, -14, 0, (-.30, .02, 1.30), (.24, -.22, 1.12)), (.045, -26, -3, (-.33, .10, 1.34), (.20, -.30, 1.18)), (.10, 34, 7, (-.03, -.66, 1.36), (.34, .10, 1.02)), (.17, 37, 8, (-.02, -.67, 1.35), (.35, .12, 1.0)), (.40, 4, 2, (-.24, -.24, 1.28), (.29, -.12, 1.02))],
 'Cast2': [(0, 12, 0, (-.24, -.24, 1.28), (.33, .04, 1.16)), (.045, 24, -3, (-.20, -.30, 1.32), (.36, .12, 1.26)), (.10, -36, 7, (-.32, .06, 1.22), (.09, -.64, 1.36)), (.17, -39, 8, (-.33, .08, 1.20), (.08, -.65, 1.35)), (.40, -4, 2, (-.25, -.22, 1.28), (.29, -.12, 1.02))],
 'Cast3': [(0, 0, -5, (-.27, .0, 1.62), (.31, .02, 1.60)), (.045, 0, -9, (-.26, .10, 1.72), (.31, .12, 1.70)), (.10, 0, 12, (-.09, -.53, 1.30), (.15, -.53, 1.30)), (.20, 0, 14, (-.10, -.55, 1.27), (.16, -.55, 1.27)), (.48, 0, 2, (-.26, -.22, 1.26), (.30, -.12, 1.02))]}
def cast(n, t, say=''):
    K_ = KEYS[n]; i = max(0, min(len(K_) - 2, sum(t >= k[0] for k in K_) - 1)); a_, b_ = K_[i], K_[i + 1]; u = min(1, max(0, (t - a_[0]) / (b_[0] - a_[0]))); u = u * u * (3 - 2 * u); mix = lambda j: a_[j] + (b_[j] - a_[j]) * u; y, x = mix(1), mix(2)
    P = pose({'Spine': Z(math.radians(y * .4)) @ X(x * .5), 'Chest': Z(math.radians(y * .6)) @ X(x * .5), 'Neck': Z(math.radians(-y * .4)) @ X(-x * .3), 'Head': Z(math.radians(-y * .6)) @ X(-x * .4), 'Clavicle_R': Z(math.radians(max(0, y) * .35)), 'Clavicle_L': Z(math.radians(min(0, y) * .35))})
    for s, j, pole in (('R', 3, (-.7, .25, -.7)), ('L', 4, (.7, .25, -.7))): reach(P, s, Vector(a_[j]).lerp(Vector(b_[j]), u), pole, None, say)
    return P
for n in KEYS: CLIPS[n] = [cast(n, i / FPS, n if i == 3 else '') for i in range(round(KEYS[n][-1][0] * FPS) + 1)]
