"""Art/hero_showcase.blend: the menu heroine as separate named objects to look at in Blender. Run after menu.py (it uses its textures). blender -b -P showcase.py"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from menu import *
NAME = {'skin': 'Шкіра', 'top': 'Майка', 'vest': 'Жилет', 'collar': 'Комір', 'trousers': 'Штани', 'gloveL': 'Рукавичка ліва', 'gloveR': 'Рукавичка права', 'belt': 'Пояс', 'buckle': 'Пряжка', 'chain': 'Ланцюжок', 'gem': 'Кулон', 'frame': 'Окуляри, оправа', 'lens': 'Окуляри, лінзи', 'ribbon': 'Стрічка', 'hair': 'Волосся, пасма', 'shell': 'Волосся, основа', 'eyeL': 'Око ліве', 'eyeR': 'Око праве', 'browL': 'Брова ліва', 'browR': 'Брова права', 'plate': 'Язичок пряжки', 'shoeL': 'Черевик лівий', 'shoeR': 'Черевик правий', 'soleL': 'Підошва ліва', 'soleR': 'Підошва права', 'heelL': 'Підбор лівий', 'heelR': 'Підбор правий',
        'k_blade': 'Меч, лезо', 'k_guard': 'Меч, гарда', 'k_collar_': 'Меч, комірець', 'k_hilt': "Меч, руків'я", 'k_pommel': 'Меч, навершя', 'k_ferrule': 'Меч, кільце', 's_sheath': 'Піхви', 's_mouth': 'Піхви, устя', 's_tipcap': 'Піхви, наконечник', 's_cordband': 'Піхви, шнур'}
clear(); H = Hero(1); layout(H); pose_parts(H, MENU); sc = bpy.context.scene; sc.name = 'Героїня'
show(H); mats = {o.name: o.data.materials[0] for o in list(bpy.data.objects) if o.type == 'MESH'}
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
col = {}
def put(o, c):
    if c not in col: col[c] = bpy.data.collections.new(c); sc.collection.children.link(col[c])
    for k in list(o.users_collection): k.objects.unlink(o)
    col[c].objects.link(o)
for n, L in fused(H):
    for p in L:
        c = 'Меч' if p.name[:2] == 'k_' else 'Піхви' if p.name[:2] == 's_' or p.name == 'ribbon' else 'Окуляри' if p.name in ('frame', 'lens') else {'Skin': 'Тіло', 'Cloth': 'Одяг', 'Hair': 'Волосся'}.get(n, 'Обличчя')
        o = mesh_of(NAME[p.name], [p], 'pv'); o.data.materials.append(mats[n]); put(o, c)
fl = make('Підлога', V((-4, -4, 0), (4, -4, 0), (4, 4, 0), (-4, 4, 0)), [[0, 1, 2, 3]]); fl.data.materials.append(pbr('floor', '#2a2440', .7)); put(fl, 'Сцена')
for n, loc, e, c, s in (('Світло тепле', (-2, -2.6, 2.6), 160, '#ffd9a8', 1.2), ('Світло холодне', (2.4, -1.6, 1.8), 70, '#9fb4ff', 1.6), ('Світло ззаду', (.6, 2.4, 2.6), 160, '#c79bff', 1.)):
    l = bpy.data.lights.new(n, 'AREA'); l.energy, l.size, l.color = e, s, lin(hexc(c)); o = bpy.data.objects.new(n, l); o.location = loc; o.rotation_euler = (Vector((0, 0, 1)) - o.location).to_track_quat('-Z', 'Y').to_euler(); put(o, 'Сцена')
cd = bpy.data.cameras.new('Камера'); cd.lens = 70; cam = bpy.data.objects.new('Камера', cd); cam.location = (0, -4.6, 1.05); cam.rotation_euler = (Vector((0, 0, .90)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); put(cam, 'Сцена'); sc.camera = cam
w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.05, .045, .08, 1)
for m in bpy.data.screens:
    for a in m.areas:
        if a.type == 'VIEW_3D': s = a.spaces[0]; s.shading.type = 'MATERIAL'; s.region_3d.view_perspective = 'CAMERA'; s.overlay.show_floor = False
sc.render.resolution_x, sc.render.resolution_y = 900, 1300
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.file.pack_all(); out = os.path.join(ROOT, 'Art/hero_showcase.blend'); os.makedirs(os.path.dirname(out), exist_ok=True); bpy.ops.wm.save_as_mainfile(filepath=out, compress=True)
print('OBJECTS', [(c.name, [o.name for o in c.objects]) for c in col.values()]); print('UNPACKED', [i.name for i in bpy.data.images if i.filepath and not i.packed_file])
if 'pic' in sys.argv: sc.render.engine = 'CYCLES'; sc.cycles.samples = 32; sc.cycles.device = 'CPU'; sc.render.filepath = os.path.join(ROOT, 'Logs/showcase.png'); bpy.ops.render.render(write_still=True)
