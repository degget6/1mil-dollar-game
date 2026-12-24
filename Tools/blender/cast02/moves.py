"""Takes the moves (ND_*) of the pack Cast02 over to our own skeletons: python3 moves.py <folder of the unpacked Cast02_FBX.zip> <id> [<id> ...]
The pack's skeletons have the same bones, but a file without a body forgets the resting pose, so every pose is read as "bone against its parent" and set on our skeleton.
Writes Assets/Art/Characters/Moves/<id>.fbx: our skeleton, the moves and one tiny triangle instead of the body (Unity then builds the same tree of bones as for the model)."""
import bpy, sys, os
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.normpath(os.path.join(HERE, '../../../Assets/Art/Characters'))
EXPORT = dict(use_selection=True, object_types={'ARMATURE', 'MESH'}, axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
              mesh_smooth_type='OFF', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0, path_mode='STRIP')


def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 30


def bring(f):
    was = set(bpy.data.objects); acts = set(bpy.data.actions); bpy.ops.import_scene.fbx(filepath=f, use_image_search=False)
    new = [o for o in bpy.data.objects if o not in was]; a = next(o for o in new if o.type == 'ARMATURE')
    # Blender joins a bone to the end of its parent when they meet there, and a joined bone cannot move away: hips that jump or fall would stay up
    bpy.context.view_layer.objects.active = a; bpy.ops.object.mode_set(mode='EDIT'); n = 0
    for b in a.data.edit_bones: n += b.use_connect; b.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT'); print('joined bones set free', n, os.path.basename(f)) if n else None
    return a, [o for o in new if o.type == 'MESH'], [a for a in bpy.data.actions if a not in acts]


def play(a, act): a.animation_data_create(); a.animation_data.action = act; a.animation_data.action_slot = act.slots[0]


def order(a):
    out = []
    def go(b):
        out.append(b.name)
        for c in b.children: go(c)
    for b in a.data.bones:
        if not b.parent: go(b)
    return out


def read(a, act):
    """Every frame: bone -> its matrix against its parent."""
    s = bpy.context.scene; play(a, act); st, en = map(int, act.frame_range); rows = []
    for f in range(st, en + 1):
        s.frame_set(f); rows.append({b.name: (b.parent.matrix.inverted() @ b.matrix if b.parent else b.matrix.copy()) for b in a.pose.bones})
    return rows


def write(a, name, rows):
    act = bpy.data.actions.new(name); act.use_fake_user = True; a.animation_data_create(); a.animation_data.action = act; prev = {}
    rest = {b.name: (b.parent.matrix_local.inverted() @ b.matrix_local if b.parent else b.matrix_local.copy()).inverted() for b in a.data.bones}
    for i, row in enumerate(rows):
        for n, m in row.items():
            b = a.pose.bones[n]; b.rotation_mode = 'QUATERNION'; l, q, sc = (rest[n] @ m).decompose()
            if n in prev and q.dot(prev[n]) < 0: q.negate()
            prev[n] = q.copy(); b.location, b.rotation_quaternion, b.scale = l, q, sc
            for p in ('location', 'rotation_quaternion', 'scale'): b.keyframe_insert(p, frame=1 + i, group=n)
    return act


def stub(a):
    m = bpy.data.meshes.new('Body'); m.from_pydata([(0, 0, 0), (.001, 0, 0), (0, .001, 0)], [], [(0, 1, 2)]); o = bpy.data.objects.new('Body', m); bpy.context.scene.collection.objects.link(o)
    o.parent = a; g = o.vertex_groups.new(name='Hips'); g.add([0, 1, 2], 1, 'REPLACE'); o.modifiers.new('Armature', 'ARMATURE').object = a; return o


def save(a, bodies, f, **more):
    for o in bpy.data.objects: o.select_set(o in bodies or o is a)
    bpy.context.view_layer.objects.active = a; os.makedirs(os.path.dirname(f), exist_ok=True); a.data.pose_position = 'POSE'; bpy.ops.export_scene.fbx(filepath=f, **{**EXPORT, **more})


if __name__ == '__main__':
    pack = sys.argv[1]
    for id in sys.argv[2:]:
        fresh(); ours, bodies, old = bring(os.path.join(ART, id + '.fbx')); src = next(p for p in (os.path.join(pack, d, id + '.fbx') for d in ('Game', 'Heroes')) if os.path.exists(p))
        theirs, _, new = bring(src); assert {b.name for b in ours.data.bones} == {b.name for b in theirs.data.bones}, id
        moves = {a.name.split('|')[-1].replace('ND_', ''): read(theirs, a) for a in new}; was = {a.name.split('|')[-1]: read(ours, a) for a in old}
        # the same clip must stand in the same place: feet of the untouched moves against ours
        for k in sorted(set(moves) & set(was)):
            if len(moves[k]) == len(was[k]):
                far = {}
                for x, y in zip(moves[k], was[k]):
                    for b in y: far[b] = max(far.get(b, 0), (x[b].translation - y[b].translation).length)
                print(id, k, 'joints away from ours by', {b: round(v, 3) for b, v in far.items() if v > .004})
        for a in old + new: bpy.data.actions.remove(a)
        for o in bodies + [theirs]: bpy.data.objects.remove(o)
        ours.animation_data_clear(); ours.name = 'Rig'
        for b in ours.pose.bones: b.matrix_basis = Matrix.Identity(4)
        for k in sorted(moves): write(ours, k, moves[k])
        ours.animation_data.action = None
        for b in ours.pose.bones: b.matrix_basis = Matrix.Identity(4)
        save(ours, [stub(ours)], os.path.join(ART, 'Moves', id + '.fbx')); print('MOVES', id, {k: len(v) for k, v in sorted(moves.items())}, flush=True)
