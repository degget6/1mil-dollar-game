"""What the bosses throw, from the pack's ThrowScenes: python3 props.py <folder ThrowScenes>
One mesh for each city, 1 m across, painted by vertex colours like the crowd (alpha: 1 matte, .5 glossy, 0 glows)."""
import bpy, sys, os
import numpy as np
import moves as M

#         scene              triangles  what glows (linear colour of the material), the rest is glossy or matte
SCENES = {'throw_night': ('boss_throw', 2600, []), 'throw_old': ('old_boss_throw', 3000, []), 'throw_cyber': ('robot_boss_throw', 2600, 'all'),
          'throw_park': ('park_boss_throw', 2600, []), 'throw_moon': ('moon_boss_throw', 3600, [(1, .24, .015)])}


def colour(mat):
    for n in mat.node_tree.nodes:
        if n.type == 'EMISSION': return tuple(n.inputs[0].default_value)[:3]
    return tuple(mat.diffuse_color)[:3]


for id, (scene, tris, glow) in SCENES.items():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(sys.argv[1], scene + '.blend')); s = bpy.context.scene; s.frame_set(21); root = bpy.data.objects['Projectile']; parts = [o for o in s.objects if o.parent == root]
    root.animation_data_clear(); root.matrix_world.identity(); root.location = (0, 0, 0); root.rotation_euler = (0, 0, 0); root.scale = (1, 1, 1); bpy.context.view_layer.update(); all = sum(len(p.vertices) - 2 for o in parts for p in o.data.polygons)
    for o in parts:
        o.data = o.data.copy(); m = o.matrix_world.copy(); n = sum(len(p.vertices) - 2 for p in o.data.polygons); c = colour(o.data.materials[0]); lit = glow == 'all' or any(np.allclose(c, g, atol=.02) for g in glow); round_ = not o.name.startswith('Cube')
        bpy.context.view_layer.objects.active = o
        if n > 200 and all > tris: k = o.modifiers.new('Few', 'DECIMATE'); k.ratio = max(.06, tris / all); bpy.ops.object.modifier_apply(modifier='Few')
        o.parent = None; o.data.transform(m); o.matrix_world.identity(); a = o.data.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
        for x in a.data: x.color = (*c, 0 if lit else .5 if round_ else 1)
        o.data.color_attributes.active_color = a; o.data.shade_smooth() if round_ else o.data.shade_flat()
    for o in s.objects: o.select_set(o in parts)
    bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = o.data.name = 'Body'; bpy.ops.object.shade_smooth_by_angle(angle=.7) if False else None
    v = np.array([x.co for x in o.data.vertices]); mid = (v.min(0) + v.max(0)) / 2; size = (v.max(0) - v.min(0)).max()
    for x in o.data.vertices: x.co = [(x.co[i] - mid[i]) / size for i in range(3)]
    for u in list(o.data.uv_layers): o.data.uv_layers.remove(u)
    o.data.materials.clear()
    for x in s.objects: x.select_set(x is o)
    f = os.path.join(M.ART, id + '.fbx'); bpy.ops.export_scene.fbx(filepath=f, **{**M.EXPORT, 'object_types': {'MESH'}, 'bake_anim': False, 'colors_type': 'SRGB', 'prioritize_active_color': True})
    print('PROP', id, 'triangles', all, '->', sum(len(p.vertices) - 2 for p in o.data.polygons), 'size was', size.round(2), 'box', ((v.max(0) - v.min(0)) / size).round(2), flush=True)
