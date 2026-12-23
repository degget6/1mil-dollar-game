"""Bogdan's model Vesper_Katana.glb -> the game: vesper.fbx, vesper_col.png, vesper_locks.png.
Shape, colours, skeleton, Idle, Run and Slash are his. Added: the names the game looks for, one small texture instead of 24 materials,
fewer triangles where nobody sees them, and the moves his file lacks, taken over from heroine.fbx bone by bone.
python build.py <glb> <heroine.fbx> <out folder> [pics]"""
import bpy, sys, os, math, numpy as np
from mathutils import Matrix, Vector, Quaternion
GLB, HERO, OUT = sys.argv[1:4]; FPS = 30; TALL = 1.75; D = bpy.data
NAMES = {'Root': 'Root', 'Hips': 'Hips', 'Spine': 'Spine', 'Chest': 'Chest', 'Neck': 'Neck', 'Head': 'Head'}
for s in 'LR': NAMES.update({f'Clavicle.{s}': f'Clavicle_{s}', f'UpperArm.{s}': f'UpperArm_{s}', f'Forearm.{s}': f'LowerArm_{s}', f'Hand.{s}': f'Hand_{s}', f'Thigh.{s}': f'UpperLeg_{s}', f'Shin.{s}': f'LowerLeg_{s}', f'Foot.{s}': f'Foot_{s}'})
rot = lambda m: m.to_3x3().normalized(); clean = lambda: bpy.ops.wm.read_factory_settings(use_empty=True)
def sample(arm, act, f0, f1, n):
    """World matrices of every bone at n + 1 moments."""
    sc = bpy.context.scene; ad = arm.animation_data; ad.action = act
    if act.slots: ad.action_slot = act.slots[0]
    for t in ad.nla_tracks: t.mute = True
    out = []
    for i in range(n + 1): f = f0 + (f1 - f0) * i / n; sc.frame_set(int(f), subframe=f - int(f)); out.append({b.name: arm.matrix_world @ b.matrix for b in arm.pose.bones})
    return out
def far(ob, group, start):  # the tip of the blade: the point of the hand that lies farthest from it
    g = ob.vertex_groups[group].index; P = [ob.matrix_world @ v.co for v in ob.data.vertices if any(q.group == g and q.weight > .9 for q in v.groups)]; return max(P, key=lambda p: (p - start).length)

# ---------------------------------------------------------------- the moves of the coat heroine
clean(); bpy.ops.import_scene.fbx(filepath=HERO); src = next(o for o in D.objects if o.type == 'ARMATURE'); S0 = {b.name: src.matrix_world @ b.matrix_local for b in src.data.bones}
tipS = far(D.objects['Body'], 'Hand_R', S0['Hand_R'].translation); SRC = {}
for a in list(D.actions):
    n = a.name.split('|')[-1]
    if n in ('Idle', 'Slash1'): continue
    f0, f1 = a.frame_range; SRC[n] = sample(src, a, f0, f1, round(f1 - f0))
S0 = {k: v.copy() for k, v in S0.items()}

# ---------------------------------------------------------------- his model
clean(); bpy.ops.import_scene.gltf(filepath=GLB); arm = D.objects['Vesper']; D.objects.remove(D.objects['Icosphere']); meshes = [o for o in D.objects if o.type == 'MESH']; fps0 = bpy.context.scene.render.fps
A = {n: sample(arm, D.actions[n], *D.actions[n].frame_range, round((D.actions[n].frame_range[1] - D.actions[n].frame_range[0]) / fps0 * 60)) for n in ('Idle', 'Run', 'Slash')}   # 60 a second, thinned out below
for a in list(D.actions): D.actions.remove(a)
arm.animation_data_clear()
for b in arm.pose.bones: b.matrix_basis = Matrix()
KEEP = {'01': 1, '02': .45, '03': .75, '04': .38, '05': .5, '06': .38, '07': .7, '08': 1, '09': .75, '10': .25, '11': .22}   # share of triangles that stays
def lin(c): return tuple(1.055 * x ** (1 / 2.4) - .055 if x > .0031308 else 12.92 * x for x in c[:3])
def seams(o, d):
    """Where two colours meet the points stay put, or the neckline of the top turns ragged."""
    if o.name[:2] not in ('04',): return
    P = o.data.polygons; near = {}
    for p in P:
        for v in p.vertices: near.setdefault(tuple(round(x, 4) for x in o.data.vertices[v].co), set()).add(p.material_index)
    g = o.vertex_groups.new(name='seam'); g.add([v.index for v in o.data.vertices if len(near.get(tuple(round(x, 4) for x in v.co), ())) > 1], 1, 'REPLACE'); d.vertex_group = 'seam'; d.invert_vertex_group = True; d.vertex_group_factor = 1000
SW = {}; ATLAS = 2048; FACE = 1472   # the painted face takes the big square, every flat colour a small one
for o in meshes:
    me = o.data; bpy.context.view_layer.objects.active = o
    if 'Blade' in o.vertex_groups and o.name[:2] == '10': b = o.vertex_groups['Blade'].index; h = o.vertex_groups['Hand.R'].index; [o.vertex_groups[h].add([v.index], 1, 'REPLACE') for v in me.vertices if any(g.group == b and g.weight > .5 for g in v.groups)]
    for m in list(o.modifiers): o.modifiers.remove(m)
    if me.has_custom_normals: 
        for x in bpy.context.view_layer.objects: x.select_set(x is o)
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    w = o.modifiers.new('w', 'WELD'); w.merge_threshold = .00002
    if KEEP[o.name[:2]] < 1: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = KEEP[o.name[:2]]; seams(o, d)
    for x in bpy.context.view_layer.objects: x.select_set(x is o)
    for m in [m.name for m in o.modifiers]: bpy.ops.object.modifier_apply(modifier=m)
    if 'seam' in o.vertex_groups: o.vertex_groups.remove(o.vertex_groups['seam'])
    me = o.data; me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(48)); me.calc_loop_triangles(); print(o.name, 'triangles', len(me.loop_triangles))
    for p in me.polygons:
        m = me.materials[p.material_index]; pic = '02' == m.name[:2]
        if not pic and m.name not in SW: SW[m.name] = len(SW)
        for l in p.loop_indices:
            uv = me.uv_layers[0].data[l].uv
            if pic: uv[:] = (uv[0] * FACE / ATLAS, 1 - FACE / ATLAS + uv[1] * FACE / ATLAS)
            else: k = SW[m.name]; uv[:] = ((32 + 64 * (k % 31)) / ATLAS, 1 - (FACE + 64 + 32 + 64 * (k // 31)) / ATLAS)
img = np.zeros((ATLAS, ATLAS, 4), 'f'); img[..., 3] = .3; bsdf = lambda m: next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); gloss = lambda r: float(np.clip(1.18 - r * 1.1, 0, 1))
for n, k in SW.items(): b = bsdf(D.materials[n]); y = FACE + 64 + 64 * (k // 31); x = 64 * (k % 31); img[y:y + 64, x:x + 64] = (*lin(b.inputs['Base Color'].default_value), gloss(b.inputs['Roughness'].default_value))
pic = next(i for i in D.images if i.size[0] > 1000); pic.scale(FACE, FACE); q = np.empty(FACE * FACE * 4, 'f'); pic.pixels.foreach_get(q); img[:FACE, :FACE, :3] = q.reshape(FACE, FACE, 4)[::-1, :, :3]
i = D.images.new('atlas', ATLAS, ATLAS, alpha=True); i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(img[::-1].ravel()); i.file_format = 'PNG'; i.filepath_raw = os.path.join(OUT, 'vesper_col.png'); i.save()
j = i.copy(); j.scale(512, 512); j.filepath_raw = os.path.join(OUT, 'vesper_locks.png'); j.file_format = 'PNG'; j.save()   # the hair has only flat colours, a small copy will do
mat = D.materials.new('one'); mat.use_nodes = True; b = bsdf(mat); t = mat.node_tree.nodes.new('ShaderNodeTexImage'); t.image = i; mat.node_tree.links.new(t.outputs[0], b.inputs[0]); b.inputs['Roughness'].default_value = .5
def join(L, name):
    for x in bpy.context.view_layer.objects: x.select_set(x in L)
    bpy.context.view_layer.objects.active = L[0]
    if len(L) > 1: bpy.ops.object.join()
    o = L[0]; o.name = o.data.name = name; o.data.materials.clear(); o.data.materials.append(mat); o.data.polygons.foreach_set('material_index', np.zeros(len(o.data.polygons), 'i'))
    for u in list(o.data.uv_layers)[1:]: o.data.uv_layers.remove(u)
    return o
hair = join([o for o in meshes if o.name[:2] == '02'], 'Hair'); body = join([o for o in meshes if o is not hair], 'Body'); objs = [body, hair]
for o in objs:   # one hand holds the sword: no bone of its own
    if 'Blade' in o.vertex_groups: o.vertex_groups.remove(o.vertex_groups['Blade'])
    for g in o.vertex_groups: g.name = NAMES[g.name]
top = max((o.matrix_world @ v.co).z for o in objs for v in o.data.vertices); K = TALL / top; print('height', round(top, 3), 'scale', round(K, 3)); G = Matrix.Scale(K, 4)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT'); arm.data.edit_bones.remove(arm.data.edit_bones['Blade']); bpy.ops.object.mode_set(mode='OBJECT')
for b in arm.data.bones: b.name = NAMES[b.name]
for o in objs + [arm]: W = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix(); o.data.transform(G @ W)
arm.name = arm.data.name = 'Rig'
for o in objs: o.parent = arm; m = o.modifiers.new('Armature', 'ARMATURE'); m.object = arm
bpy.context.view_layer.update(); bones = list(arm.data.bones); T0 = {b.name: b.matrix_local.copy() for b in bones}; back = {v: k for k, v in NAMES.items()}
tipT = far(body, 'Hand_R', T0['Hand_R'].translation)

# ---------------------------------------------------------------- moves
def frame(a, b): a = a.normalized(); c = a.cross(b).normalized(); return Matrix((a, c, a.cross(c))).transposed()
p0 = lambda R, n: R[n].translation; ALIGN = {}
for s in 'LR':
    for a, b in (('UpperArm_', 'LowerArm_'), ('LowerArm_', 'Hand_'), ('UpperLeg_', 'LowerLeg_'), ('LowerLeg_', 'Foot_')): ALIGN[a + s] = (p0(T0, b + s) - p0(T0, a + s)).rotation_difference(p0(S0, b + s) - p0(S0, a + s)).to_matrix()
ALIGN['Hand_L'] = ALIGN['LowerArm_L']; ALIGN['Hand_R'] = frame(tipS - p0(S0, 'Hand_R'), p0(S0, 'Hand_R') - p0(S0, 'LowerArm_R')) @ frame(tipT - p0(T0, 'Hand_R'), p0(T0, 'Hand_R') - p0(T0, 'LowerArm_R')).inverted()
mid = lambda R: (p0(R, 'UpperLeg_L') + p0(R, 'UpperLeg_R')) / 2; LEG = (mid(T0).z - p0(T0, 'Foot_L').z) / (mid(S0).z - p0(S0, 'Foot_L').z)
def retarget(P):
    d = {n: rot(P[n]) @ rot(S0[n]).inverted() for n in S0 if n in T0}; out = {}
    for b in bones:
        n = b.name; r = d.get(n, d['Chest'] if n[:4] == 'Clav' else Matrix.Identity(3)) @ ALIGN.get(n, Matrix.Identity(3)) @ rot(T0[n])
        if n == 'Root': at = Vector()
        elif n == 'Hips': at = mid(T0) + (mid(P) - mid(S0)) * LEG + d['Hips'] @ (p0(T0, 'Hips') - mid(T0))
        else: at = out[b.parent.name] @ (T0[b.parent.name].inverted() @ p0(T0, n))
        out[n] = Matrix.Translation(at) @ r.to_4x4()
    return out
def own(P):   # his own pose, only bigger
    return {n: Matrix.Translation(P[back[n]].translation * K) @ rot(P[back[n]]).to_4x4() for n in T0}
def warp(L, keys, dur):   # keys: moment of the new clip, moment of the old one
    n = round(dur * FPS); t, u = zip(*keys); out = []
    for i in range(n + 1):
        x = float(np.interp(i / n * dur, t, u)) * 60; a = min(int(x), len(L) - 2); k = x - a; A_, B_ = L[a], L[a + 1]
        out.append(own({m: Matrix.LocRotScale(A_[m].translation.lerp(B_[m].translation, k), rot(A_[m]).to_quaternion().slerp(rot(B_[m]).to_quaternion(), k), None) for m in A_}))
    return out
CLIPS = {n: [retarget(p) for p in L] for n, L in SRC.items()}
CLIPS['Idle'] = warp(A['Idle'], [(0, 0), (3, 3)], 3); CLIPS['Run'] = warp(A['Run'], [(0, 0), (.6, .8)], .6)
CLIPS['Slash1'] = warp(A['Slash'], [(0, .10), (.10, .33), (.20, .53), (.32, .70), (.60, 1.066)], .6)   # his cut, quicker: in the game the blow lands a tenth of a second after the click
def low(P):
    z = 9
    for s in 'LR':
        n = 'Foot_' + s; M = P[n] @ T0[n].inverted(); z = min(z, min((M @ v).z for v in SOLE[s]))
    return z
gi = {s: body.vertex_groups['Foot_' + s].index for s in 'LR'}; SOLE = {s: [v.co.copy() for v in body.data.vertices if v.co.z < .03 and any(g.group == gi[s] and g.weight > .6 for g in v.groups)] for s in 'LR'}; FLOOR = low(T0); print('sole', len(SOLE['L']), round(FLOOR, 4), 'legs', round(LEG, 3))
def sweep(P):   # how fast the standing foot goes back under her, metres a second: this must be the speed of the run
    v = []
    for a, b in zip(P, P[1:]):
        for s in 'LR':
            q = [[(M['Foot_' + s] @ T0['Foot_' + s].inverted() @ x) for x in SOLE[s]] for M in (a, b)]; k = min(range(len(q[0])), key=lambda i: q[0][i].z)
            if q[0][k].z < .02 and q[1][k].z < .03: v.append((q[1][k].y - q[0][k].y) * FPS)
    return np.round(v, 1)
# Her own run steps about 3 metres a second and the game moves her at 6.2: body, arms and sword stay hers, the legs take the longer stride of the coat heroine, in step with her own.
legs = [retarget(p) for p in SRC['Run']]; n = len(legs) - 1; mine = warp(A['Run'], [(0, 0), (n / FPS, .8)], n / FPS); LOW = ['Hips'] + [b + s for b in ('UpperLeg_', 'LowerLeg_', 'Foot_') for s in 'LR']
print('RUN own foot', sweep(mine).mean().round(1), 'm/s, longer stride', sweep(legs).mean().round(1))
off = lambda k: sum(((legs[(i + k) % n][f].translation - legs[(i + k) % n]['Hips'].translation) - (mine[i][f].translation - mine[i]['Hips'].translation)).length for i in range(n) for f in ('Foot_L', 'Foot_R')); k = min(range(n), key=off); print('shift', k, 'of', n)
def both(L, U):
    out = {}
    for b in bones:
        m = b.name; out[m] = L[m] if m in LOW or m == 'Root' else Matrix.Translation(out[b.parent.name] @ (T0[b.parent.name].inverted() @ p0(T0, m))) @ rot(U[m]).to_4x4()
    return out
CLIPS['Run'] = [both(legs[(i + k) % n], mine[i]) for i in range(n + 1)]
ACT = []; arm.animation_data_create()
for n, L in CLIPS.items():
    z = [low(P) for P in L]; print(f'{n:10} {(len(L) - 1) / FPS:.2f} s  soles {min(z):+.3f} .. {max(z):+.3f}')
    a = D.actions.new(n); arm.animation_data.action = a; prev = {}
    for i, P in enumerate(L):
        up = max(0, FLOOR - z[i]) if n not in ('Death',) else 0   # never into the street
        P = {k: Matrix.Translation((0, 0, up)) @ m if k != 'Root' else m for k, m in P.items()}
        for b in bones:
            m = P[b.name]; pb = arm.pose.bones[b.name]; pb.rotation_mode = 'QUATERNION'
            local = b.matrix_local.inverted() @ m if not b.parent else (b.parent.matrix_local.inverted() @ b.matrix_local).inverted() @ P[b.parent.name].inverted() @ m
            q = local.to_quaternion()
            if b.name in prev and prev[b.name].dot(q) < 0: q.negate()
            prev[b.name] = q; pb.location = local.translation; pb.rotation_quaternion = q; pb.keyframe_insert('location', frame=i); pb.keyframe_insert('rotation_quaternion', frame=i)
    a.use_fake_user = True; ACT.append(a)
if 'pics' in sys.argv: exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'pics.py')).read())

# ---------------------------------------------------------------- out, with Y up in the data itself like all our models
arm.animation_data.action = None
for b in arm.pose.bones: b.matrix_basis = Matrix()
sc = bpy.context.scene; sc.render.fps = FPS; sc.frame_set(0); R = Matrix.Rotation(math.radians(-90), 4, 'X'); [o.data.transform(R) for o in objs + [arm]]; arm.matrix_world = R.inverted(); bpy.context.view_layer.update()
for o in bpy.context.view_layer.objects: o.select_set(o in objs + [arm])
bpy.context.view_layer.objects.active = arm; arm.animation_data.action = ACT[0]
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'vesper.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False, mesh_smooth_type='OFF', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0, path_mode='STRIP')
print('triangles', sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons), 'bones', len(bones), 'file', os.path.getsize(os.path.join(OUT, 'vesper.fbx')))
