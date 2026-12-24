from PIL import Image
c = stage(700, 700, 5); os.makedirs(OUT + '/pic', exist_ok=True); L = next(x[6:] for x in sys.argv if x.startswith('close=')).split(','); I = []
for x in L:
    n, u, y = x.split(':')[:3]; a = D.actions[n]; arm.animation_data.action = a; f = float(u) * a.frame_range[1]; bpy.context.scene.frame_set(int(f), subframe=f - int(f)); h = arm.pose.bones['Chest'].head; look(c, float(y), (h.x, h.y, max(.5, h.z - .28)), 1.75, f'{OUT}/pic/c_{who}.png', 14); I.append(Image.open(f'{OUT}/pic/c_{who}.png').convert('RGB').copy())
S = Image.new('RGB', (700 * 4, 700 * ((len(I) + 3) // 4))); [S.paste(i, (700 * (k % 4), 700 * (k // 4))) for k, i in enumerate(I)]; S.save(f'/tmp/trio/close_{who}.jpg', quality=88)
