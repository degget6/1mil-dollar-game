"""Colour baked by bake.py -> <id>_col.png of the game: alpha = gloss (.3 cloth and skin, .85 the blade); stray specks of a neighbour's colour that the model came with are painted over on the legs."""
import sys; from lib import *; from joints import *; from PIL import Image, ImageDraw; from scipy import ndimage as nd
who, ID = sys.argv[1:3]; N = 4096; l = np.load(who + '_uv.npz'); W = np.load(who + '_heat.npy')[l['src']]; ix = {b: i for i, b in enumerate(TREE)}; W = W / np.maximum(W.sum(1, keepdims=True), 1e-6); z = zup(l['p'])[:, 2]; f = l['f']; px = np.stack([l['t'][:, 0] * N, (1 - l['t'][:, 1]) * N], 1)
def mask(ok, grow):
    m = Image.new('L', (N, N), 0); d = ImageDraw.Draw(m)
    for t in f[ok[f].all(1)]: d.polygon([tuple(px[v]) for v in t], fill=255)
    return nd.binary_dilation(np.asarray(m) > 0, iterations=grow)
c = np.asarray(Image.open(who + '_col.png').convert('RGB')).copy(); q = c.astype('f4') / 255; hi, lo = q.max(2), q.min(2); sat = (hi - lo) / np.maximum(hi, 1e-4); warm = (q[..., 0] > q[..., 2] * 1.25) & (q[..., 0] >= q[..., 1]); a = np.full((N, N), 77, 'u1')
if who != 'volt':
    legs = mask(sum(W[:, ix[b + s]] for b in ('UpperLeg_', 'LowerLeg_', 'Foot_') for s in 'LR') > .7, 3); bad = legs & warm & (sat > .3) & (hi > .3); bad |= mask(sum(W[:, ix['UpperLeg_' + s]] for s in 'LR') > .8, 1) & (hi > .42) & (who == 'girl'); bad = nd.binary_dilation(nd.binary_opening(bad), iterations=7) & nd.binary_dilation(legs, iterations=4); good = legs & ~bad
    i = nd.distance_transform_edt(~good, return_distances=False, return_indices=True); r = c[i[0], i[1]]; s = np.stack([nd.uniform_filter(r[..., k], 9) for k in range(3)], 2); c[bad] = s[bad]; print(ID, 'specks painted over, pixels:', int(bad.sum()))
if who == 'girl': a[mask(W[:, ix['Hand_R']] > .6, 2) & (hi > .5) & (sat < .22)] = 217
Image.fromarray(np.dstack([c, a])).save(f'/tmp/trio/out/{ID}_col.png'); Image.open(who + '_col_n.png').convert('RGB').save(f'/tmp/trio/out/{ID}_col_n.png')
