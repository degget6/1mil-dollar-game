"""What the manageress of the shopping centre throws: a supermarket trolley with a few things in it. python3 trolley.py
One mesh, 1 m across, painted by vertex colours like the other things the bosses throw (alpha: 1 matte, .5 glossy, 0 glows)."""
import bpy, os
import numpy as np
from mathutils import Matrix, Vector
import moves as M

STEEL, INK, RED, GOLD = (.55, .57, .66, .5), (.02, .02, .035, 1), (.72, .06, .05, .5), (1, .55, .12, 0)
verts, faces, tint = [], [], []


def box(at, size, c, turn=Matrix()):
    n = len(verts); at = Vector(at)
    for x in (-.5, .5):
        for y in (-.5, .5):
            for z in (-.5, .5): verts.append(at + turn.to_3x3() @ Vector((x * size[0], y * size[1], z * size[2])))
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): faces.append([n + i for i in f]); tint.append(c)


def bar(a, b, r, c):
    a, b = Vector(a), Vector(b); d = b - a; box((a + b) / 2, (r, r, d.length), c, d.to_track_quat('Z', 'Y').to_matrix().to_4x4())


# the basket: narrow in front (-y), wide at the handle, walls of bars
top = [(-.30, -.52, .98), (.30, -.52, .98), (.36, .50, 1.06), (-.36, .50, 1.06)]; low = [(-.22, -.40, .52), (.22, -.40, .52), (.27, .40, .52), (-.27, .40, .52)]
for i in range(4):
    j = (i + 1) % 4; a, b, c, d = Vector(top[i]), Vector(top[j]), Vector(low[j]), Vector(low[i]); bar(a, b, .05, STEEL); bar(d, c, .04, STEEL); n = 5 if i % 2 == 0 else 8
    for k in range(n + 1): bar(a.lerp(b, k / n), d.lerp(c, k / n), .022, STEEL)
    for t in (.35, .68): bar(a.lerp(d, t), b.lerp(c, t), .022, STEEL)
for k in range(1, 6): bar(Vector(low[0]).lerp(Vector(low[3]), k / 6), Vector(low[1]).lerp(Vector(low[2]), k / 6), .022, STEEL)
bar((-.40, .62, 1.12), (.40, .62, 1.12), .075, RED)
for x in (-.34, .34):
    bar((x, .50, 1.05), (x, .62, 1.12), .04, STEEL); s = 1 if x > 0 else -1; bar((x, .50, 1.05), (s * .27, .44, .16), .05, STEEL); bar((s * .27, .44, .16), (s * .22, -.42, .16), .05, STEEL); bar((s * .22, -.42, .16), (s * .22, -.40, .52), .04, STEEL)
    for y in (.42, -.40): box((s * .25, y, .07), (.05, .14, .14), INK); box((s * .25, y, .07), (.052, .10, .10), INK, Matrix.Rotation(.785, 4, 'X'))
for at, size, c, turn in (((-.08, .12, .72), (.26, .22, .36), (.85, .32, .05, 1), .3), ((.13, -.12, .70), (.18, .24, .32), (.10, .30, .60, 1), -.4), ((-.10, -.24, .64), (.20, .18, .22), (.80, .62, .10, 1), .7), ((.10, .26, .82), (.10, .10, .44), GOLD, .2), ((.02, .0, .92), (.24, .16, .14), (.75, .10, .30, 1), 1.0)): box(at, size, c, Matrix.Rotation(turn, 4, 'Z'))

M.fresh(); me = bpy.data.meshes.new('Body'); v = np.array(verts); mid = (v.min(0) + v.max(0)) / 2; size = (v.max(0) - v.min(0)).max(); me.from_pydata(((v - mid) / size).tolist(), [], faces); o = bpy.data.objects.new('Body', me); bpy.context.scene.collection.objects.link(o)
a = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
for p in me.polygons:
    for i in p.loop_indices: a.data[i].color = tint[p.index]
me.color_attributes.active_color = a; me.shade_flat(); o.select_set(True); bpy.context.view_layer.objects.active = o
import bmesh; b = bmesh.new(); b.from_mesh(me); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free()
f = os.path.join(M.ART, 'throw_mall.fbx'); bpy.ops.export_scene.fbx(filepath=f, **{**M.EXPORT, 'object_types': {'MESH'}, 'bake_anim': False, 'colors_type': 'SRGB', 'prioritize_active_color': True}); print('PROP throw_mall triangles', len(me.polygons) * 2)
