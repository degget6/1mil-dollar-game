"""The eight people of the pack (folder Meshy) for the crowd: python3 people.py <folder of the unpacked Cast02_FBX.zip> [<new id> ...]
Fewer triangles, the size of their neighbours, the picture beside the model. Moves the pack does not give them (falling down, and what a boss does) come from our own model of the same trade:
every bone turns in the world as the donor's bone does, starting from the statue's own posture."""
import bpy, sys, os
import numpy as np
from mathutils import Matrix, Vector
import moves as M

#  new id           file         triangles tall  donor         moves taken from the donor
PEOPLE = {
    'zombie_office':    ('Office',    2600, 1.70, 'walker',      ['Death']),
    'zombie_racer':     ('Runner',    2600, 1.68, 'runner',      ['Death']),
    'zombie_butcher':   ('Butcher',   3400, 2.42, 'brute',       ['Death']),
    'circus_harlequin': ('Harlequin', 2800, 1.62, 'park_runner', ['Death']),
    'circus_boxer':     ('Boxer',     3400, 2.45, 'park_brute',  ['Death']),
    'circus_mime':      ('Mime',      2800, 1.70, 'park_mime',   ['Death', 'Hold']),
    'circus_director':  ('Director',  7600, 4.00, 'park_boss',   ['Death', 'Charge', 'Summon', 'Sweep']),
    'circus_titan':     ('Titan',     7600, 3.00, 'park_brute',  ['Death']),
    # stands in for the manageress of the shopping centre until she has a body of her own
    'mall_boss':        ('Office',    5200, 3.90, 'robot_boss',  ['Death', 'Charge', 'Sweep', 'Throw', 'Attack']),
    # and this one stands in for the dispatcher of the tram depot: yellow and black like the gates, a furnace in his chest
    'depot_boss':       ('Titan',     7600, 4.10, 'park_boss',   ['Death', 'Charge', 'Summon', 'Sweep'])}
# Moves that win over those of the pack: the Harlequin's own run is made for 2 m a second, he needs 6; the Office run is made for 8, the manageress needs 4, the dispatcher too
BETTER = {'circus_harlequin': ('zombie_racer', ['Run']), 'mall_boss': ('robot_boss', ['Attack', 'Run', 'Throw']), 'depot_boss': ('robot_boss', ['Attack', 'Run', 'Throw'])}
# Meshy painted them four on a picture
SHEET = {id: 'cast_city' if id.startswith(('zombie', 'mall', 'depot')) or id == 'circus_titan' else 'cast_circus' for id in PEOPLE}


def world_turns(a, act):
    """Every frame: how far each bone of the donor is turned from its rest, in the world, and where the hips went (in heights of the hips)."""
    s = bpy.context.scene; M.play(a, act); w = a.matrix_world.to_quaternion(); st, en = map(int, act.frame_range); rest = {b.name: b.matrix_local.to_quaternion() for b in a.data.bones}; home = a.matrix_world @ a.data.bones['Hips'].head_local; out = []
    for f in range(st, en + 1):
        s.frame_set(f); out.append(({b.name: w @ b.matrix.to_quaternion() @ rest[b.name].inverted() @ w.inverted() for b in a.pose.bones}, (a.matrix_world @ a.pose.bones['Hips'].head - home) / home.z))
    return out


def dress(a, turns):
    """The same turns on another skeleton, as "bone against its parent"."""
    w = a.matrix_world.to_quaternion(); rows = []; tall = (a.matrix_world @ a.data.bones['Hips'].head_local).z; order = M.order(a)
    for q, hips in turns:
        pose = {}; row = {}
        for n in order:
            b = a.data.bones[n]; p = b.parent; turn = q.get(n); base = b.matrix_local.to_quaternion()
            up = pose[p.name] @ p.matrix_local.inverted() @ b.matrix_local if p else b.matrix_local.copy()
            r = (w.inverted() @ turn @ w @ base) if turn else up.to_quaternion()
            at = b.matrix_local.translation + w.inverted() @ hips * tall if n == 'Hips' else up.translation
            pose[n] = Matrix.LocRotScale(at, r, None); row[n] = (pose[p.name].inverted() if p else Matrix()) @ pose[n]
        rows.append(row)
    return rows


def ground(a, body, act):
    """Nobody sinks into the street or floats over it."""
    s = bpy.context.scene; M.play(a, act); st, en = map(int, act.frame_range); hips = a.pose.bones['Hips']; rest = a.matrix_world.to_quaternion() @ a.data.bones['Hips'].matrix_local.to_quaternion(); moved = []
    for f in range(st, en + 1):
        s.frame_set(f); e = body.evaluated_get(bpy.context.evaluated_depsgraph_get()); v = np.empty(len(e.data.vertices) * 3, 'f'); e.data.vertices.foreach_get('co', v); m = np.array(body.matrix_world); low = float((v.reshape(-1, 3) @ m[2, :3]).min() + m[2, 3]); moved.append(low)
    for i, low in enumerate(moved):
        s.frame_set(st + i); hips.location = hips.location + rest.inverted() @ Vector((0, 0, -low)); hips.keyframe_insert('location', frame=st + i, group='Hips')
    return max(map(abs, moved))


def make(pack, id):
    src, tris, tall, donor, more = PEOPLE[id]; M.fresh(); a, (body,), acts = M.bring(os.path.join(pack, 'Meshy', src + '.fbx')); a.data.pose_position = 'POSE'
    clips = {x.name.split('|')[-1].replace('ND_', ''): M.read(a, x) for x in acts}; d, _, dacts = M.bring(os.path.join(M.ART, 'Moves', donor + '.fbx'))
    for x in dacts:
        n = x.name.split('|')[-1]
        if n in more and n not in clips: clips[n] = dress(a, world_turns(d, x))
    if id in BETTER:
        other, names = BETTER[id]; f = os.path.join(M.ART, 'Moves', other + '.fbx'); d, _, dacts = M.bring(f if os.path.exists(f) else os.path.join(M.ART, other + '.fbx')); more = more + names
        for x in dacts:
            n = x.name.split('|')[-1].split('.')[0]
            if n in names: clips[n] = dress(a, world_turns(d, x))
    for x in list(bpy.data.actions): bpy.data.actions.remove(x)
    for o in list(bpy.data.objects):
        if o not in (a, body): bpy.data.objects.remove(o)
    a.animation_data_clear(); a.name = a.data.name = 'Rig'; body.name = body.data.name = 'Body'
    # the picture
    im = next(i for i in bpy.data.images if i.size[0] > 0); side = im.size[0]; im.filepath_raw = os.path.join(M.ART, SHEET[id] + '_col.png'); im.file_format = 'PNG'; im.save(); px = np.array(im.pixels[:], 'f').reshape(side, side, 4)
    # fewer triangles, same picture and same bones
    bpy.context.view_layer.objects.active = body; now = sum(len(p.vertices) - 2 for p in body.data.polygons)
    if now > tris:
        k = body.modifiers.new('Few', 'DECIMATE'); k.ratio = tris / now; k.use_collapse_triangulate = True; body.modifiers.move(len(body.modifiers) - 1, 0); bpy.ops.object.modifier_apply(modifier='Few')
    bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.ops.object.shade_smooth()
    # the size of the neighbours
    z = [(body.matrix_world @ v.co).z for v in body.data.vertices]; k = tall / (max(z) - min(z)); a.data.transform(Matrix.Scale(k, 4)); body.data.transform(Matrix.Scale(k, 4))
    for rows in clips.values():
        for row in rows:
            for m in row.values(): m.translation = m.translation * k
    # alpha of the vertex colour: 1 matte, 0 glows. Only the furnace in the Titan's chest is alight
    col = body.data.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); uv = body.data.uv_layers[0].data; lit = 0
    for i, c in enumerate(col.data):
        x, y = uv[i].uv; p = px[min(side - 1, int((y % 1) * side)), min(side - 1, int((x % 1) * side))]; hot = id in ('circus_titan', 'depot_boss') and p[0] > .85 and .25 < p[1] < .85 and p[2] < .35 and p[0] - p[2] > .6
        z = (body.matrix_world @ body.data.vertices[body.data.loops[i].vertex_index].co); hot = hot and z.y < 0 and abs(z.x) < .16 * tall and .5 * tall < z.z < .82 * tall; lit += hot; c.color = (1, 1, 1, 0 if hot else 1)
    for n in sorted(clips): act = M.write(a, n, clips[n]); deep = ground(a, body, act) if n in more else 0; print(id, n, len(clips[n]), 'moved to the street by %.2f' % deep if deep else '')
    a.animation_data.action = None
    for b in a.pose.bones: b.matrix_basis = Matrix.Identity(4)
    M.save(a, [body], os.path.join(M.ART, id + '.fbx'), colors_type='SRGB', prioritize_active_color=True)
    print('PERSON', id, 'triangles', now, '->', len(body.data.polygons), 'vertices', len(body.data.vertices), 'lit corners', lit, 'scale %.2f' % k, flush=True)


if __name__ == '__main__':
    for id in sys.argv[2:] or PEOPLE: make(sys.argv[1], id)
