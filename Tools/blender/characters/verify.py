"""Re-imports every FBX and checks the contract; files that pass are copied into Assets. blender -b -P verify.py [-- names]"""
import bpy, os, sys, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from charlib import OUT, ASSETS
import shutil
import numpy as np
Z = {'Move', 'Attack', 'Death'}
WANT = {'hero': (25000, 1.76, dict(Idle=2, Run=.567, Dash=.3, Slash1=.4, Slash2=.4, Slash3=.5, Hurt=.3, Death=1.2, Victory=2, Jump=.4, Fall=.6, Land=.3)), 'walker': (2200, 1.77, dict(Move=1.2, Attack=.7, Death=.8)), 'runner': (2200, 1.67, dict(Move=.5, Attack=.7, Death=.8)),
        'brute': (2800, 2.5, dict(Move=1.3, Attack=.7, Death=.8)), 'spitter': (2200, 1.74, dict(Move=1.1, Attack=.7, Death=.8)), 'boss': (9000, 4.2, dict(Move=1.6, Attack=1.4, Death=.8, Charge=.6)),
        'robot_walker': (2200, 1.84, dict(Move=1.2, Attack=.7, Death=.8)), 'robot_runner': (2200, 1.67, dict(Move=.5, Attack=.7, Death=.8)), 'robot_brute': (2800, 2.35, dict(Move=1.3, Attack=.7, Death=.8)), 'robot_spitter': (2200, 1.70, dict(Move=1.1, Attack=.7, Death=.8)),
        'robot_boss': (9000, 5.0, dict(Move=1.6, Attack=1.4, Death=.8, Charge=.6)), 'shop_grim': (8000, 1.85, dict(Idle=2.4, Greet=1.6)), 'shop_zhar': (8000, 1.97, dict(Idle=3, Greet=1.6)), 'shop_misyats': (8000, 2.40, dict(Idle=3, Greet=1.8))}
WANT.update({'old_walker': (2800, 1.92, dict(Move=1.2, Attack=.7, Death=.8)), 'old_runner': (2800, 1.60, dict(Move=.5, Attack=.7, Death=.8)), 'old_brute': (2800, 2.45, dict(Move=1.3, Attack=.7, Death=.8)), 'old_spitter': (2800, 1.80, dict(Move=1.1, Attack=.7, Death=.8)), 'old_boss': (7500, 4.8, dict(Move=1.6, Attack=1.4, Death=.8, Charge=.6))})
WANT.update({'park_walker': (2800, 1.85, dict(Move=1.2, Attack=.7, Death=.8)), 'park_runner': (2800, 1.6, dict(Move=.5, Attack=.7, Death=.8)), 'park_stilt': (2800, 3.2, dict(Move=1.4, Attack=.7, Death=.8)), 'park_mime': (2800, 1.8, dict(Move=1.1, Attack=.7, Death=.8, Hold=.8))})
WANT.update({'park_brute': (2800, 2.45, dict(Move=1.3, Attack=.7, Death=.8)), 'park_spitter': (2800, 1.80, dict(Move=1.1, Attack=.7, Death=.8)), 'park_doll': (2800, 1.60, dict(Move=.5, Attack=.7, Death=.8, Freeze=1.0)), 'park_balloon': (2800, 2.30, dict(Move=1.0, Attack=2.0, Death=.8)), 'park_boss': (9000, 4.2, dict(Move=1.6, Attack=1.4, Death=.8, Charge=.6, Summon=1.2))})
WANT.update({'moon_walker': (2800, 1.9, dict(Move=1.3, Attack=.7, Death=.8)), 'moon_runner': (2800, 1.6, dict(Move=.5, Attack=.7, Death=.8)), 'moon_brute': (2800, 2.45, dict(Move=1.3, Attack=.7, Death=.8)), 'moon_spitter': (2800, 1.85, dict(Move=1.1, Attack=.7, Death=.8)), 'moon_leaper': (2800, 1.8, dict(Move=.9, Attack=.7, Death=.8)), 'moon_boss': (9000, 4.6, dict(Move=1.6, Attack=1.4, Death=.8, Charge=.6, Summon=1.2))})
for k in ('boss', 'old_boss', 'robot_boss', 'park_boss', 'moon_boss'): WANT[k][2].update(Throw=1.2, Sweep=1.3)
if '--' in sys.argv: WANT = {k: WANT[k] for k in sys.argv[sys.argv.index('--') + 1:]}
if 'hero' in WANT: sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'hero')); import assemble as hero; HJ = hero.skeleton()
TURN = 40      # degrees a wrist may turn between two frames at 30 a second: more looks like a snapped hand
LOOPS = {'Hold', 'Freeze', 'Idle', 'Run', 'Fall', 'Move', 'Charge'}; bad = []
def need(ok, msg):
    if not ok: bad.append(msg); print('  FAIL', msg)
for name, (tri, H, clips) in WANT.items():
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = 30
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, name + '.fbx')); arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; ms = [o for o in bpy.data.objects if o.type == 'MESH']
    need({o.name for o in ms} == ({'Body', 'Hair'} if name == 'hero' else {'Body'}), f'{name} meshes {[o.name for o in ms]}'); n = 0
    for o in ms:
        o.data.calc_loop_triangles(); n += len(o.data.loop_triangles); a = o.data.color_attributes.get('Col'); need(name == 'hero' or (a and a.domain == 'CORNER' and a.data_type == 'BYTE_COLOR'), f'{name} Col {a}')      # the heroine wears textures (Tools/blender/hero)
        need(max(len([g for g in v.groups if g.weight > 0]) for v in o.data.vertices) <= 4 and min(sum(g.weight for g in v.groups) for v in o.data.vertices) > .98, f'{name} weights')
        if name == 'hero': need(o.data.uv_layers.active, f'{name} {o.name} has no UV'); continue
        al = np.empty(len(a.data) * 4, 'f'); a.data.foreach_get('color_srgb', al); print(name, o.name, 'alpha codes', sorted(set(np.round(al[3::4], 2).tolist())), 'scale', tuple(round(x, 4) for x in o.matrix_world.to_scale()))
    need(n <= tri, f'{name} tris {n} > {tri}'); split = 0
    for o in ms if name != 'hero' else ():   # vertices after Unity splits them by normal and colour: the crowd texture is that wide
        d = o.data; vi = np.empty(len(d.loops), 'i'); d.loops.foreach_get('vertex_index', vi); no = np.array([c.vector for c in d.corner_normals]); a = np.empty(len(vi) * 4, 'f'); d.color_attributes['Col'].data.foreach_get('color_srgb', a); split += len(np.unique(np.c_[vi, np.round(no, 3), np.round(a.reshape(-1, 4) * 255)], axis=0))
    print(f'{name}: about {split} vertices in Unity'); need(split <= 16384, f'{name} vertices {split}')
    def pts():
        dg = bpy.context.evaluated_depsgraph_get(); out = {}
        for o in ms:
            e = o.evaluated_get(dg); m = e.to_mesh(); c = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', c); M = np.array(e.matrix_world); out[o.name] = c.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]; e.to_mesh_clear()
        return out
    arm.data.pose_position = 'REST'; bpy.context.view_layer.update(); P = pts(); b = P['Body']; h = np.ptp(b[:, 2]); foot = arm.data.bones['Foot_L']; f = arm.matrix_world.to_3x3() @ (foot.tail_local - foot.head_local)
    print(f'{name}: tris {n}, rest z {b[:,2].min():.3f}..{b[:,2].max():.3f}, left foot x {(arm.matrix_world @ foot.head_local).x:+.2f}')
    need(abs(b[:, 2].min()) < .02 and abs(h - H) < H * .06, f'{name} height {h:.3f}'); need(foot and (arm.matrix_world @ foot.head_local).x > 0, f'{name} side'); arm.data.pose_position = 'POSE'
    acts = {a.name.split('|')[-1]: a for a in bpy.data.actions}; need(set(acts) == set(clips), f'{name} clips {sorted(a.name for a in bpy.data.actions)}')
    if name == 'hero': [need(False, f'hero grip {x}') for x in hero.contact_faults(hero.Hero(1, True))]
    for c, d in clips.items():
        a = acts[c]; r = a.frame_range; L = (r[1] - r[0]) / 30; need(abs(L - d) < .02, f'{name}.{c} length {L:.3f}')
        arm.animation_data.action = a; arm.animation_data.action_slot = a.slots[0]; lo = 9; hi = -9; first = None; fw = []; was = {}; turn = {'L': (0, 0), 'R': (0, 0)}
        for k in range(int(r[0]), int(r[1]) + 1):
            sc.frame_set(k)
            if name == 'hero':
                D = {b.name: np.array((arm.matrix_world @ b.matrix).to_3x3().normalized() @ (arm.matrix_world @ b.bone.matrix_local).to_3x3().normalized().inverted()) for b in arm.pose.bones}; fw += [f'{k}: {x}' for S in 'LR' for x in hero.arm_faults(HJ, S, D)]
                for S in 'LR': w = D['LowerArm_' + S].T @ D['Hand_' + S]; q = math.degrees(math.acos(np.clip((np.trace(was.get(S, w).T @ w) - 1) / 2, -1, 1))); was[S] = w; turn[S] = max(turn[S], (round(q), k))
            P = pts(); q = np.concatenate(list(P.values())); lo = min(lo, q[:, 2].min()); hi = max(hi, q[:, 2].min()); first = P['Body'] if first is None else first
        if name == 'hero': print('   wrist turns most between frames (degrees, frame)', turn); need(max(turn.values())[0] <= TURN, f'{name}.{c} wrist jumps {turn}')
        need(not fw, f'{name}.{c} arms in frames {fw}'); gap = np.abs(P['Body'] - first).max(); need(c not in LOOPS or gap < 1e-3, f'{name}.{c} loop gap {gap:.4f}'); need(lo > -.03 * H, f'{name}.{c} goes {lo:.3f} below ground')
        print(f'   {a.name:12} {L:.2f}s  lowest point {lo:+.3f}..{hi:+.3f}  end height {np.ptp(P["Body"][:, 2]):.2f}')
print('RESULT', 'OK' if not bad else bad)
for name in WANT:   # only files that passed reach the game
    if not any(b.startswith((name + ' ', name + '.')) for b in bad): shutil.copyfile(os.path.join(OUT, name + '.fbx'), os.path.join(ASSETS, name + '.fbx')); print('installed', name)
