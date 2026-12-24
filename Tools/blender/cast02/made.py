"""What the bosses throw on the maps built by Claude: a supermarket trolley (mall), a pair of tram wheels (depot), the head of a snowman (winter). python3 made.py mall | depot | winter
One mesh, 1 m across, painted by vertex colours like the other things the bosses throw (alpha: 1 matte, .5 glossy, 0 glows)."""
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Matrix, Vector
import moves as M

STEEL, INK, RED, GOLD = (.55, .57, .66, .5), (.02, .02, .035, 1), (.72, .06, .05, .5), (1, .55, .12, 0)
IRON, RUST, YELLOW = (.16, .17, .23, .5), (.34, .12, .06, 1), (.85, .50, .05, 1)
verts, faces, tint = [], [], []


def box(at, size, c, turn=Matrix()):
    n = len(verts); at = Vector(at)
    for x in (-.5, .5):
        for y in (-.5, .5):
            for z in (-.5, .5): verts.append(at + turn.to_3x3() @ Vector((x * size[0], y * size[1], z * size[2])))
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): faces.append([n + i for i in f]); tint.append(c)


def bar(a, b, r, c):
    a, b = Vector(a), Vector(b); d = b - a; box((a + b) / 2, (r, r, d.length), c, d.to_track_quat('Z', 'Y').to_matrix().to_4x4())


def ring(x0, r0, x1, r1, c, n=14):
    """A piece of a round thing around the axis x."""
    k = len(verts); a = [2 * math.pi * i / n for i in range(n)]
    for x, r in ((x0, r0), (x1, r1)): verts.extend(Vector((x, r * math.cos(t), r * math.sin(t))) for t in a)
    for i in range(n): faces.append([k + i, k + (i + 1) % n, k + n + (i + 1) % n, k + n + i]); tint.append(c)


def trolley():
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


def wheels():
    for s in (-1, 1):
        x = s * .36  # the tyre with its flange on the inner side, a red disc with six holes, the hub
        ring(x - .06, .40, x + .06, .40, STEEL, 20); ring(x - s * .06, .47, x - s * .09, .47, STEEL, 20); ring(x - s * .06, .40, x - s * .06, .47, STEEL, 20); ring(x - s * .09, .47, x - s * .09, .33, IRON, 20); ring(x - s * .09, .33, x + s * .06, .33, IRON, 20); ring(x + s * .06, .40, x + s * .06, .33, STEEL, 20)
        for t in range(6): box((x, .20 * math.cos(t * math.pi / 3), .20 * math.sin(t * math.pi / 3)), (.05, .30, .10), RED, Matrix.Rotation(t * math.pi / 3, 4, 'X'))
        ring(x - .10, .12, x + .10, .12, YELLOW, 10); ring(x + s * .10, .12, x + s * .13, .0, IRON, 10); ring(x - s * .10, .12, x - s * .10, .06, IRON, 10)
    ring(-.36, .06, .36, .06, IRON, 10); ring(-.02, .24, .08, .24, RUST, 12); ring(-.02, .24, -.02, .06, RUST, 12); ring(.08, .24, .08, .06, RUST, 12)  # the axle and the big gear of the motor
    for t in range(12): box((.03, .26 * math.cos(t * math.pi / 6), .26 * math.sin(t * math.pi / 6)), (.09, .05, .05), RUST, Matrix.Rotation(t * math.pi / 6, 4, 'X'))
    ring(-.20, .075, -.12, .075, GOLD, 10)  # a bearing that runs hot


def ball(at, r, c, dark, n=14, m=9, k=(1, 1, 1)):
    """dark: the colour of the lower half."""
    at = Vector(at); b = len(verts)
    for i in range(m + 1):
        t = math.pi * i / m; verts.extend(at + Vector((r * k[0] * math.sin(t) * math.cos(2 * math.pi * j / n), r * k[1] * math.sin(t) * math.sin(2 * math.pi * j / n), r * k[2] * math.cos(t))) for j in range(n))
    for i in range(m):
        for j in range(n): faces.append([b + i * n + j, b + (i + 1) * n + j, b + (i + 1) * n + (j + 1) % n, b + i * n + (j + 1) % n]); tint.append(c if i < m * .62 else dark)


def snowhead():
    # it still smiles; the coals in its face are alight
    SNOW, SHADE, COAL, CARROT, WINE = (.84, .90, 1, 1), (.50, .60, .86, 1), (.02, .02, .035, .5), (1, .32, .04, 1), (.50, .04, .08, 1)
    ball((0, 0, 0), .5, SNOW, SHADE)
    for at, r in (((.30, .22, -.24), .22), ((-.34, .16, .06), .2), ((.12, .40, .16), .2)): ball(at, r, SNOW, SHADE, 8, 5)  # lumps
    for x in (-.17, .17): ball((x, -.44, .13), .085, COAL, COAL, 8, 5); ball((x, -.50, .13), .045, GOLD, GOLD, 6, 4)
    for i in range(7):
        t = (i - 3) * .3; ball((math.sin(t) * .30, -.44 + .10 * abs(math.sin(t)), -.06 - .15 * math.cos(t)), .042, COAL, COAL, 6, 4)
    b = len(verts); n = 8; verts.extend(Vector((.085 * math.cos(2 * math.pi * j / n), -.44, .02 + .085 * math.sin(2 * math.pi * j / n))) for j in range(n)); verts.append(Vector((.05, -.88, -.02)))
    for j in range(n): faces.append([b + j, b + (j + 1) % n, b + n]); tint.append(CARROT)
    lean = Matrix.Rotation(.28, 4, 'Y')  # the bucket on its head
    for r0, z0, r1, z1, c in ((.33, .34, .27, .78, IRON), (.35, .36, .345, .43, WINE), (.27, .78, 0, .79, IRON)):
        b = len(verts); n = 14
        for r, z in ((r0, z0), (r1, z1)): verts.extend(lean @ Vector((r * math.cos(2 * math.pi * j / n), r * math.sin(2 * math.pi * j / n), z)) for j in range(n))
        for j in range(n): faces.append([b + j, b + (j + 1) % n, b + n + (j + 1) % n, b + n + j]); tint.append(c)


which = sys.argv[1]; {'mall': trolley, 'depot': wheels, 'winter': snowhead}[which]()
M.fresh(); me = bpy.data.meshes.new('Body'); v = np.array(verts); mid = (v.min(0) + v.max(0)) / 2; size = (v.max(0) - v.min(0)).max(); me.from_pydata(((v - mid) / size).tolist(), [], faces); o = bpy.data.objects.new('Body', me); bpy.context.scene.collection.objects.link(o)
a = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
for p in me.polygons:
    for i in p.loop_indices: a.data[i].color = tint[p.index]
me.color_attributes.active_color = a; me.shade_flat(); o.select_set(True); bpy.context.view_layer.objects.active = o
b = bmesh.new(); b.from_mesh(me); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free()
f = os.path.join(M.ART, f'throw_{which}.fbx'); bpy.ops.export_scene.fbx(filepath=f, **{**M.EXPORT, 'object_types': {'MESH'}, 'bake_anim': False, 'colors_type': 'SRGB', 'prioritize_active_color': True}); print('PROP', which, 'triangles', sum(len(p.vertices) - 2 for p in me.polygons))
