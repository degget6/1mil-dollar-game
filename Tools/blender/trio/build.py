"""One figure of NightDelivery_Trio.glb (cut out by load.py, low.py, uv.py, bake.py) -> the game: skeleton, weights, moves, <id>.fbx.
The moves are those of the sword heroine (moves.fbx), taken over bone by bone; Idle keeps the pose of the sculpture and only breathes.
python build.py girl|raven|volt <id> [pics]"""
import sys, os; from lib import *; from mathutils import Quaternion; from joints import *
who, ID = sys.argv[1:3]; OUT = '/tmp/trio/out'; FPS = 30; K = 1.75 / 1.6617; ARMS = [b + '_' + s for b in ('Clavicle', 'UpperArm', 'LowerArm', 'Hand') for s in 'LR']; LOCK = who == 'raven'
rot = lambda m: m.to_3x3().normalized(); Z = lambda a: Matrix.Rotation(a, 3, 'Z')
def sample(arm, act):
    sc = bpy.context.scene; ad = arm.animation_data; ad.action = act; f0, f1 = act.frame_range
    if act.slots: ad.action_slot = act.slots[0]
    out = []
    for i in range(round(f1 - f0) + 1): sc.frame_set(int(f0) + i); out.append({b.name: arm.matrix_world @ b.matrix for b in arm.pose.bones})
    return out
def soles(ob, s, low): g = ob.vertex_groups['Foot_' + s].index; return [ob.matrix_world @ v.co for v in ob.data.vertices if (ob.matrix_world @ v.co).z < low and any(q.group == g and q.weight > .6 for q in v.groups)]
def far(ob, start): g = ob.vertex_groups['Hand_R'].index; return max((ob.matrix_world @ v.co for v in ob.data.vertices if any(q.group == g and q.weight > .9 for q in v.groups)), key=lambda p: (p - start).length)
def yaw(v): return math.atan2(v.y, v.x)
def mean(L): return sum(L, Vector()) / len(L)

# ---------------------------------------------------------------- the moves
clean(); bpy.ops.import_scene.fbx(filepath='/tmp/trio/moves.fbx'); src = next(o for o in D.objects if o.type == 'ARMATURE'); S0 = {b.name: src.matrix_world @ b.matrix_local for b in src.data.bones}; B0 = D.objects['Body']
tipS = far(B0, S0['Hand_R'].translation); footS = {s: mean(soles(B0, s, .03)) - S0['Foot_' + s].translation for s in 'LR'}; SRC = {a.name.split('|')[-1]: sample(src, a) for a in list(D.actions)}; SRC.pop('Idle'); print({k: len(v) for k, v in SRC.items()})
S0 = {k: v.copy() for k, v in S0.items()}; p0 = lambda R, n: R[n].translation; mid = lambda R: (p0(R, 'UpperLeg_L') + p0(R, 'UpperLeg_R')) / 2

# ---------------------------------------------------------------- the figure and its skeleton
clean(); J3 = where(who); sh = (J3['UpperLeg_L'] + J3['UpperLeg_R']) / 2; m0 = mid(S0); T = lambda q: (np.asarray(q) - np.array([sh[0], sh[1], 0])) * K + np.array([m0.x, m0.y, 0])
l = np.load(who + ('_cut.npz' if LOCK else '_uv.npz')); body = mesh('Body', l['p'], l['f'], l['t']); co = T(zup(l['p'])); body.data.vertices.foreach_set('co', co.astype('f4').ravel()); W = np.load(who + '_heat.npy')[l['src']]; W[W < .02] = 0; W /= W.sum(1, keepdims=True); BN = list(TREE); ix = {b: i for i, b in enumerate(BN)}
raw = zup(l['p']); hand = W[:, ix['Hand_R']] > .6; W[hand] = 0; W[hand, ix['Hand_R']] = 1; EXTRA = {}
if LOCK: exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'coat.py')).read()); exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sides.py')).read())
P3 = {k: T(v) for k, v in J3.items()}; P3['Root'] = np.zeros(3)
a = D.armatures.new('Rig'); arm = D.objects.new('Rig', a); bpy.context.scene.collection.objects.link(arm); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
for b, p in {**TREE, **{k: v[0] for k, v in EXTRA.items()}}.items():
    e = a.edit_bones.new(b)
    if b in EXTRA: e.head, e.tail = T(EXTRA[b][1]), T(EXTRA[b][2])
    else: e.head = P3[b]; e.tail = P3[KID[b]] if b in KID else T(END[who][b]) if b in END[who] else (0, .1, 0)
    e.parent = a.edit_bones[p] if p else None
bpy.ops.object.mode_set(mode='OBJECT'); bones = list(arm.data.bones); T0 = {b.name: b.matrix_local.copy() for b in bones}
top4 = np.sort(W, 1)[:, -4][:, None]; W = np.where(W >= np.maximum(top4, .01), W, 0); W /= W.sum(1, keepdims=True)
for i, b in enumerate(BN):
    g = body.vertex_groups.new(name=b); v = np.where(W[:, i] > 0)[0]
    for w in np.unique(np.round(W[v, i], 3)): g.add(v[np.round(W[v, i], 3) == w].tolist(), float(w), 'REPLACE')
body.parent = arm; m = body.modifiers.new('Armature', 'ARMATURE'); m.object = arm; bpy.context.view_layer.update()
col = D.images.load(f'{OUT}/{ID}_col.png'); col.alpha_mode = 'CHANNEL_PACKED'; body.data.materials.append(mat('one', col, nrm=D.images.load(f'/tmp/trio/{who}_col_n.png')))

# ---------------------------------------------------------------- the same moves on another body
def turned(a_, b_, y): t = Z(y) @ a_; return t.rotation_difference(b_).to_matrix() @ Z(y)
def line(R, n): return p0(R, n + '_L') - p0(R, n + '_R')
yh, yc = yaw(line(S0, 'UpperLeg')) - yaw(line(T0, 'UpperLeg')), yaw(line(S0, 'UpperArm')) - yaw(line(T0, 'UpperArm')); print('torso turned by', round(math.degrees(yh)), round(math.degrees(yc)))
ALIGN = {'Hips': Z(yh), 'Spine': Z((yh + yc) / 2), 'Chest': Z(yc), 'Clavicle_L': Z(yc), 'Clavicle_R': Z(yc)}
for s in 'LR':
    toe = mean([Vector(c) for c in co[(co[:, 2] < .03) & (W[:, ix['Foot_' + s]] > .6)]]) - p0(T0, 'Foot_' + s); y = yaw(footS[s]) - yaw(toe); y = (y + math.pi) % (2 * math.pi) - math.pi; print('foot', s, round(math.degrees(y)))
    for u, v, q in (('UpperArm_', 'LowerArm_', yc), ('LowerArm_', 'Hand_', yc), ('UpperLeg_', 'LowerLeg_', y), ('LowerLeg_', 'Foot_', y)): ALIGN[u + s] = turned(p0(T0, v + s) - p0(T0, u + s), p0(S0, v + s) - p0(S0, u + s), q)
    ALIGN['Foot_' + s] = Z(y)
def frame(a_, b_): a_ = a_.normalized(); c = a_.cross(b_).normalized(); return Matrix((a_, c, a_.cross(c))).transposed()
ALIGN['Hand_L'] = ALIGN['LowerArm_L']; ALIGN['Hand_R'] = ALIGN['LowerArm_R']
if who == 'girl': tipT = far(body, p0(T0, 'Hand_R')); print('SWORD old %.2f new %.2f m' % ((tipS - p0(S0, 'Hand_R')).length, (tipT - p0(T0, 'Hand_R')).length)); ALIGN['Hand_R'] = frame(tipS - p0(S0, 'Hand_R'), p0(S0, 'Hand_R') - p0(S0, 'LowerArm_R')) @ frame(tipT - p0(T0, 'Hand_R'), p0(T0, 'Hand_R') - p0(T0, 'LowerArm_R')).inverted()
LEG = (mid(T0).z - p0(T0, 'Foot_L').z) / (mid(S0).z - p0(S0, 'Foot_L').z); print('leg', round(LEG, 3))
GO = lambda R, a_, b_: (p0(R, b_) - p0(R, a_)).normalized()
def calm(m, up, name):   # a bow of the locked body would push the rifle into the legs: keep the turn, take a part of the bow
    k = {'Dash': .75, 'Land': .55, 'Hurt': .8}.get(name, .3 if name.startswith('Slash') else 1); q = m.to_quaternion(); t = Quaternion((q.w, 0, 0, q.z)); t = t.normalized() if t.magnitude > 1e-4 else Quaternion(); w = q @ t.inverted(); w = w if w.w > 0 else -w; a_ = w.angle
    lim = math.radians(34) if name != 'Death' else 9; return (Quaternion(w.axis, min(a_ * k, lim)) @ t).to_matrix()
def retarget(P, name=''):
    d = {n: rot(P[n]) @ rot(S0[n]).inverted() for n in S0 if n in T0}; out = {}; g = {}
    if LOCK: d = {n: calm(m, n, name) if n in ('Spine', 'Chest', 'Neck', 'Head') else m for n, m in d.items()}
    for b in bones:
        n = b.name; p = b.parent.name if b.parent else None
        if n in EXTRA or LOCK and n in ARMS: g[n] = g[p]
        elif n[:8] in ('UpperArm', 'LowerArm'):   # by direction, with as little twist as possible: sleeves and skin stay round
            v = GO(P, n, KID[n]); u = g[p] @ GO(T0, n, KID[n]); g[n] = u.rotation_difference(v).to_matrix() @ g[p]
        elif n[:4] == 'Hand' and who == 'volt': g[n] = g[p]   # fists: straight wrists
        else: g[n] = d.get(n, Matrix.Identity(3)) @ ALIGN.get(n, Matrix.Identity(3))
        if n[:4] == 'Hand' and who == 'girl':   # half of the turn of the wrist goes to the forearm
            ax = out[p].translation; f_ = GO(P, p, n); q = (g[n] @ g[p].inverted()).to_quaternion(); tw = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(f_), q.w); tw = (tw + math.pi) % (2 * math.pi) - math.pi; g[p] = Matrix.Rotation(tw * .5, 3, f_) @ g[p]; out[p] = Matrix.Translation(ax) @ (g[p] @ rot(T0[p])).to_4x4()
        r = g[n] @ rot(T0[n])
        if n == 'Root': at = Vector()
        elif n == 'Hips': at = mid(T0) + (mid(P) - mid(S0)) * LEG + g[n] @ (p0(T0, 'Hips') - mid(T0))
        else: at = out[p] @ (T0[p].inverted() @ p0(T0, n))
        out[n] = Matrix.Translation(at) @ r.to_4x4()
    return out
def pose(turns):   # the pose of the sculpture with small turns (world axes) added on some bones
    out = {}
    for b in bones:
        n = b.name; q = turns.get(n, Matrix.Identity(3))
        if not b.parent: out[n] = T0[n].copy(); continue
        p = b.parent.name; g = rot(out[p]) @ rot(T0[p]).inverted(); out[n] = Matrix.Translation(out[p] @ (T0[p].inverted() @ p0(T0, n))) @ (g @ q @ rot(T0[n])).to_4x4()
    return out
X = lambda deg: Matrix.Rotation(math.radians(deg), 3, 'X'); Yr = lambda deg: Matrix.Rotation(math.radians(deg), 3, 'Y')
CLIPS = {n: [retarget(p, n) for p in L] for n, L in SRC.items()}
CLIPS['Idle'] = [pose({'Spine': X(.9 * s) , 'Chest': X(-1.7 * s), 'Neck': X(.6 * s), 'Head': X(.4 * s) @ Z(math.radians(1.2 * c)), **({} if LOCK else {'Clavicle_L': Yr(-1.6 * s), 'Clavicle_R': Yr(1.6 * s), 'LowerArm_L': X(1.2 * c), 'LowerArm_R': X(-1.2 * c)})}) for s, c in ((math.sin(i / 90 * 2 * math.pi), math.sin(i / 90 * 2 * math.pi - .9)) for i in range(91))]
SOLE = {s: [Vector(c) for c in co[(co[:, 2] < .03 * K) & (W[:, ix['Foot_' + s]] > .6)][::7]] for s in 'LR'}
low = lambda P: min((P['Foot_' + s] @ T0['Foot_' + s].inverted() @ v).z for s in 'LR' for v in SOLE[s])
if LOCK: exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'flutter.py')).read());
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'ik.py')).read())
if LOCK: exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'aim.py')).read())
if who == 'volt': exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'cast.py')).read())
def gait(R, L):   # how fast the street runs under a foot that stands on it
    v = [max(0, (L[i + 1]['Foot_' + s].translation.y - L[i]['Foot_' + s].translation.y) * FPS) for s in 'LR' for i in range(len(L) - 1) if min(L[i]['Foot_' + s].translation.z, L[i + 1]['Foot_' + s].translation.z) < p0(R, 'Foot_' + s).z + .035]; return sorted(v)[len(v) // 2] if v else 0
print('GAIT old %.2f new %.2f m/s' % (gait(S0, SRC['Run']), gait(T0, CLIPS['Run'])))
ACT = []; arm.animation_data_create()
for n, L in CLIPS.items():
    z = [low(P) for P in L]; print(f'{n:10} {(len(L) - 1) / FPS:.2f} s  soles {min(z):+.3f} .. {max(z):+.3f}')
    a = D.actions.new(n); arm.animation_data.action = a; prev = {}
    for i, P in enumerate(L):
        up = max(0, -z[i]) if n != 'Death' else 0; P = {k: Matrix.Translation((0, 0, up)) @ m if k != 'Root' else m for k, m in P.items()}
        for b in bones:
            m = P[b.name]; pb = arm.pose.bones[b.name]; pb.rotation_mode = 'QUATERNION'; local = b.matrix_local.inverted() @ m if not b.parent else (b.parent.matrix_local.inverted() @ b.matrix_local).inverted() @ P[b.parent.name].inverted() @ m; q = local.to_quaternion()
            if b.name in prev and prev[b.name].dot(q) < 0: q.negate()
            prev[b.name] = q; pb.location = local.translation; pb.rotation_quaternion = q; pb.keyframe_insert('location', frame=i); pb.keyframe_insert('rotation_quaternion', frame=i)
    a.use_fake_user = True; ACT.append(a)
if 'pics' in sys.argv: exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'pics.py')).read())
if 'show' in sys.argv: exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'show.py')).read())
if any(x.startswith('close=') for x in sys.argv): exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'close.py')).read())
arm.animation_data.action = None
for b in arm.pose.bones: b.matrix_basis = Matrix()
sc = bpy.context.scene; sc.render.fps = FPS; sc.frame_set(0); R = Matrix.Rotation(math.radians(-90), 4, 'X'); [o.data.transform(R) for o in (body, arm)]; arm.matrix_world = R.inverted(); bpy.context.view_layer.update()
for o in bpy.context.view_layer.objects: o.select_set(o in (body, arm))
bpy.context.view_layer.objects.active = arm; arm.animation_data.action = ACT[0]; f = os.path.join(OUT, ID + '.fbx')
bpy.ops.export_scene.fbx(filepath=f, use_selection=True, object_types={'ARMATURE', 'MESH'}, axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False, mesh_smooth_type='OFF', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0, path_mode='STRIP')
print('triangles', len(body.data.polygons), 'bones', len(bones), 'file', os.path.getsize(f))
