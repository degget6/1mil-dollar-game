# preview: head only (never below the collar bones)
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from body import *
clear(); cam = stage(size=(760, 860), world=(.05, .045, .08)); D = load(); v = D['v2'].astype(float); f = D['vi2'].reshape(-1, 4); n0 = normals(v, f)
cen = v[f].mean(1); inside = (np.abs(cen[:, 0]) < .045) & (cen[:, 1] > -.128) & (cen[:, 1] < -.06) & (cen[:, 2] > 1.44) & (cen[:, 2] < 1.51) & False
hv, hf, hn = sub(v, f, (cen[:, 2] > 1.385) & ~inside & (np.abs(cen[:, 0]) < .1), n0); w = calm(warp_face(hv), hf, hv)
sc_ = skin(hv, hn); sc_ = mix(sc_, hexc('#2c1c1c'), .8 * brow_mask(w)[:, None])
make('head', w, hf, col=sc_, mat=pbr('skin', rough=.42, sss=.12, vcol=True))
T = tree(w, hf); rnd = np.random.RandomState(4); ink = pbr('ink', '#120c10', .5)
for s in (1, -1):
    ev, ef, uv, t, a = eyeball(s, 90, 96); make('eye', ev, ef, col=eye_paint(t, a), mat=pbr('eye', rough=.25, coat=1., vcol=True))
    for q in (*lashes(T, s, rnd), brow(T, s, rnd)): make('ink', q[0], q[1], mat=ink)
if 'bald' not in sys.argv:
    from hair import *
    tex = strands_tex(); im = bpy.data.images.new('h', tex.shape[1], tex.shape[0], alpha=True); im.pixels.foreach_set(tex.astype('f').ravel())
    m = pbr('hair', rough=.38, aniso=.8); nt = m.node_tree; b_ = nt.nodes['Principled BSDF']; tx = nt.nodes.new('ShaderNodeTexImage'); tx.image = im; r_ = nt.nodes.new('ShaderNodeValToRGB'); r_.color_ramp.elements[0].color = (*lin(hexc('#0d0b14')), 1); r_.color_ramp.elements[1].color = (*lin(hexc('#33304a')), 1); nt.links.new(tx.outputs[0], r_.inputs[0]); nt.links.new(r_.outputs[0], b_.inputs['Base Color']); nt.links.new(tx.outputs[1], b_.inputs['Alpha'])
    v_, f_, uv_, _ = build(); make('hair', v_, f_, uv=uv_, mat=m); v_, f_, uv_ = shell(); make('shell', v_, f_, mat=pbr('sh', '#0a0810', .6))
from props import glasses
fr, lens = glasses(); make('frame', fr[0], fr[1], mat=pbr('fr', '#0b0a10', .22)); make('lens', lens[0], lens[1], mat=pbr('lens', '#ffffff', .03, alpha=.05))
t = (0, -.06, 1.515); rig3(t, .42); out = []
for i, (yw, pt) in enumerate(((0, 0), (35, 0), (90, 0))): out.append(f'{WORK}/face_{i}.png'); shot(cam, out[-1], t, 1.02, yw, pt, 110)
out.append(f'{WORK}/face_eye.png'); shot(cam, out[-1], (0, -.12, 1.53), .42, 0, 0, 130)
sheet(out, f'{WORK}/face.png')
