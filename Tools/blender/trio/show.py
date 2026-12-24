from PIL import Image
c = stage(700, 900, 40); bpy.context.scene.cycles.use_denoising = True; bpy.context.scene.world.node_tree.nodes['Background'].inputs[0].default_value = (.32, .33, .42, 1)
for n, u, y in (('Idle', 0, 12), ('Run', {'girl': .4, 'volt': 0, 'raven': .75}[who], 48)):
    a = D.actions[n]; arm.animation_data.action = a; f = u * a.frame_range[1]; bpy.context.scene.frame_set(int(f), subframe=f - int(f)); look(c, y, (0, 0, .93), 2.05, f'/tmp/trio/out/pic/show_{who}_{n}.png', 6)
sys.exit()
