# Pictures of every move, run from build.py.
w = D.worlds.new('w'); sc = bpy.context.scene; sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .34, .42, 1)
def lamp(p, e):
    l = D.lights.new('l', 'AREA'); l.energy = e; l.size = 1.5; o = D.objects.new('l', l); sc.collection.objects.link(o); o.location = p; o.rotation_euler = (Vector((0, 0, 1)) - o.location).to_track_quat('-Z', 'Y').to_euler()
lamp((-2, -3, 3), 220); lamp((2.5, 3, 3), 220); lamp((3, -2, 1.5), 90); cam = D.objects.new('c', D.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
sc.render.engine = 'CYCLES'; sc.cycles.samples = 6; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 1; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y = 250, 250; cells = []; os.makedirs(OUT + '/pic', exist_ok=True)
def shot(n, u, yaw, z=.9, s=2.7):
    a = D.actions[n]; arm.animation_data.action = a; f = u * a.frame_range[1]; sc.frame_set(int(f), subframe=f - int(f)); r = math.radians(yaw); cam.location = (6 * math.sin(r), -6 * math.cos(r), z + 1); cam.rotation_euler = (Vector((0, 0, z)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.ortho_scale = s; p = f'{OUT}/pic/{len(cells):03}.png'; cells.append(p); sc.render.filepath = p; bpy.ops.render.render(write_still=True)
for n, y in (('Idle', 20), ('Run', 60), ('Slash1', 30), ('Slash2', 30), ('Slash3', 30), ('Slash4', 30), ('Slash5', 30), ('SlashSpin', 30), ('SlashAir', 30), ('Dash', 60), ('Jump', 60), ('Fall', 60), ('Land', 60), ('Hurt', 30), ('Death', 60), ('Victory', 20)):
    for u in (0, .2, .4, .6, .8, 1): shot(n, u, y)
