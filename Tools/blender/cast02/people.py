"""The eight people of the pack (folder Meshy) for the crowd: python3 people.py <folder of the unpacked Cast02_FBX.zip> [<new id> ...]
Fewer triangles, the size of their neighbours, the picture beside the model. Moves the pack does not give them (falling down, and what a boss does) come from our own model of the same trade:
every bone turns in the world as the donor's bone does, starting from the statue's own posture."""
import bpy, bmesh, math, sys, os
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
    'depot_boss':       ('Titan',     7600, 4.10, 'park_boss',   ['Death', 'Charge', 'Summon', 'Sweep']),
    # and for Хуга, the blizzard of the winter square who blows out the lanterns: the Mime frozen through (a picture of her own), with a crown of icicles
    'winter_boss':      ('Mime',      5600, 3.70, 'park_boss',   ['Death', 'Charge', 'Summon', 'Sweep'])}
# Moves that win over those of the pack: the Harlequin's own run is made for 2 m a second, he needs 6; the Office run is made for 8, the manageress needs 4, the dispatcher too
BETTER = {'circus_harlequin': ('zombie_racer', ['Run']), 'mall_boss': ('robot_boss', ['Attack', 'Run', 'Throw']), 'depot_boss': ('robot_boss', ['Attack', 'Run', 'Throw']), 'winter_boss': ('robot_boss', ['Attack', 'Run', 'Throw'])}
# Meshy painted them four on a picture
SHEET = {id: 'cast_winter' if id == 'winter_boss' else 'cast_city' if id.startswith(('zombie', 'mall', 'depot')) or id == 'circus_titan' else 'cast_circus' for id in PEOPLE}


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


def crown(a, body, white):
    """Icicles in a ring round the head, the longest in the middle of the front, and a gold band under them. Returns the colour of every new corner."""
    g = body.vertex_groups['Head'].index; at = [body.matrix_world @ v.co for v in body.data.vertices if any(x.group == g and x.weight > .6 for x in v.groups)]; top, low = max(p.z for p in at), min(p.z for p in at); tall = top - low; brow = [p for p in at if low + .62 * tall < p.z < low + .8 * tall]
    mid = Vector(((min(p.x for p in brow) + max(p.x for p in brow)) / 2, (min(p.y for p in brow) + max(p.y for p in brow)) / 2, low + .67 * tall)); rx, ry = (max(p.x for p in brow) - min(p.x for p in brow)) / 2, (max(p.y for p in brow) - min(p.y for p in brow)) / 2
    vs, fs, tint = [], [], []; ice, tip, band = (.62, .86, 1, .5), (.55, .85, 1, 0), (.80, .92, 1, .5)
    def spike(base, way, r, long, c):
        b = len(vs); way = way.normalized(); u = way.orthogonal().normalized(); w = way.cross(u); k = 5; mid_ = base + way * long * .35
        for at_, q in ((base, r * .75), (mid_, r)): vs.extend(at_ + (u * math.cos(t * 2 * math.pi / k) + w * math.sin(t * 2 * math.pi / k)) * q for t in range(k))
        vs.append(base + way * long)
        for t in range(k): n = (t + 1) % k; fs.extend(([b + t, b + n, b + k + n, b + k + t], [b + k + t, b + k + n, b + 2 * k])); tint.extend((c, tip if c is ice else c))
        fs.append([b + t for t in reversed(range(k))]); tint.append(c)
    for t in range(13):
        q = (t - 6) / 13 * 2 * math.pi; out = Vector((math.sin(q), -math.cos(q), 0)); front = math.cos(q); long = tall * (.34 + .34 * max(0, front) ** 2 + (.13 if t % 2 else 0)); spike(mid + Vector((out.x * rx, out.y * ry, 0)) * .96, Vector((out.x * .55, out.y * .55, 1)), tall * .085, long, ice)
    for t in range(20):  # the band
        q, q2 = t / 20 * 2 * math.pi, (t + 1) / 20 * 2 * math.pi; b = len(vs)
        for ang in (q, q2):
            for k, z in ((1.0, -.05), (1.14, -.05), (1.14, .07), (1.0, .07)): vs.append(mid + Vector((math.sin(ang) * rx * k, -math.cos(ang) * ry * k, z * tall)))
        for f in ((1, 5, 6, 2), (2, 6, 7, 3), (0, 4, 5, 1)): fs.append([b + i for i in f]); tint.append(band)
    me = bpy.data.meshes.new('Crown'); inv = body.matrix_world.inverted(); me.from_pydata([inv @ v for v in vs], [], fs); me.uv_layers.new(name=body.data.uv_layers[0].name); [setattr(u, 'uv', white) for u in me.uv_layers[0].data]; o = bpy.data.objects.new('Crown', me); bpy.context.scene.collection.objects.link(o); o.matrix_world = body.matrix_world.copy(); me.materials.append(body.data.materials[0])
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); o.vertex_groups.new(name='Head').add(list(range(len(vs))), 1, 'REPLACE'); corners = [c for p, c in zip(me.polygons, tint) for _ in p.loop_indices]
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); body.select_set(True); bpy.context.view_layer.objects.active = body; bpy.ops.object.join(); return corners


def freeze(im):
    """The same picture in the colours of ice: dark cloth deep blue, violet pale blue, everything light becomes snow. Half the size, only one body wears it."""
    im.scale(1024, 1024); px = np.array(im.pixels[:], 'f').reshape(1024, 1024, 4); c = px[..., :3]; l = np.clip(c @ np.array([.35, .45, .2], 'f') * 1.25, 0, 1)[..., None]; lo, me, hi = (np.array(x, 'f') for x in ((.10, .16, .36), (.36, .62, .90), (.95, .98, 1)))
    ice = np.where(l < .42, lo + (me - lo) * (l / .42), me + (hi - me) * ((l - .42) / .58)); violet = np.clip((c[..., 2:] - c[..., 1:2]) * 4, 0, 1); ice = ice + violet * .10; px[..., :3] = np.clip(ice * .86 + c * .14, 0, 1); im.pixels = px.ravel().tolist(); im.update()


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
    im = next(i for i in bpy.data.images if i.size[0] > 0); frost = id == 'winter_boss'
    if frost: freeze(im)
    side = im.size[0]; im.filepath_raw = os.path.join(M.ART, SHEET[id] + '_col.png'); im.file_format = 'PNG'; im.save(); px = np.array(im.pixels[:], 'f').reshape(side, side, 4)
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
    hat = []
    if frost: y, x = np.unravel_index(np.argmax(px[::4, ::4, :3].min(2)), px[::4, ::4, 0].shape); hat = crown(a, body, ((x * 4 + 2) / side, (y * 4 + 2) / side))
    # alpha of the vertex colour: 1 matte, 0 glows. Only the furnace in the Titan's chest is alight
    col = body.data.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); uv = body.data.uv_layers[0].data; lit = 0
    for i, c in enumerate(col.data):
        x, y = uv[i].uv; p = px[min(side - 1, int((y % 1) * side)), min(side - 1, int((x % 1) * side))]; hot = id in ('circus_titan', 'depot_boss') and p[0] > .85 and .25 < p[1] < .85 and p[2] < .35 and p[0] - p[2] > .6
        z = (body.matrix_world @ body.data.vertices[body.data.loops[i].vertex_index].co); hot = hot and z.y < 0 and abs(z.x) < .16 * tall and .5 * tall < z.z < .82 * tall; lit += hot; c.color = (1, 1, 1, 0 if hot else 1)
    for c, t in zip(list(col.data)[len(col.data) - len(hat):], hat): c.color = t
    for n in sorted(clips): act = M.write(a, n, clips[n]); deep = ground(a, body, act) if n in more else 0; print(id, n, len(clips[n]), 'moved to the street by %.2f' % deep if deep else '')
    a.animation_data.action = None
    for b in a.pose.bones: b.matrix_basis = Matrix.Identity(4)
    M.save(a, [body], os.path.join(M.ART, id + '.fbx'), colors_type='SRGB', prioritize_active_color=True)
    print('PERSON', id, 'triangles', now, '->', len(body.data.polygons), 'vertices', len(body.data.vertices), 'lit corners', lit, 'scale %.2f' % k, flush=True)


if __name__ == '__main__':
    for id in sys.argv[2:] or PEOPLE: make(sys.argv[1], id)
