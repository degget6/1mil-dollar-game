from PIL import Image
c = stage(260, 260, 5); cells = []; only = [x[5:] for x in sys.argv if x.startswith('only=')]; US = (0, .2, .4, .6, .8, 1); os.makedirs(OUT + '/pic', exist_ok=True)
SET = [(n, y) for n, y in (('Idle', 20), ('Run', 60), ('Run', 200), ('Slash1', 30), ('Slash2', 30), ('Slash3', 30), ('Slash4', 30), ('Slash5', 30), ('SlashSpin', 30), ('SlashAir', 30), ('Dash', 60), ('Jump', 60), ('Fall', 60), ('Land', 60), ('Hurt', 30), ('Death', 60), ('Victory', 20)) if not only or n in only[0].split(',')]
for n, y in SET:
    for u in US:
        a = D.actions[n]; arm.animation_data.action = a; f = u * a.frame_range[1]; bpy.context.scene.frame_set(int(f), subframe=f - int(f)); look(c, y, (0, 0, .95), 2.5, f'{OUT}/pic/x_{who}.png', 10); cells.append(Image.open(f'{OUT}/pic/x_{who}.png').convert('RGB').copy())
S = Image.new('RGB', (260 * 12, 260 * ((len(SET) + 1) // 2))); [S.paste(i, (260 * (k % 12), 260 * (k // 12))) for k, i in enumerate(cells)]; S.save(f'/tmp/trio/moves_{who}.jpg', quality=90)
