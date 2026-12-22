"""Preview of the textured menu heroine in Blender (posed). args: tex ao"""
import sys, os, time; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from menu import *
t0 = time.time(); clear(); H = Hero(1); print('built', round(time.time() - t0), 's', {n: sum(len(p.f) for p in L) * 2 for n, L in fused(H)})
if 'tex' in sys.argv: textures(H); print('textures', round(time.time() - t0))
layout(H); D = pose_parts(H, MENU)
if 'ao' in sys.argv: occlusion(H); print('occlusion', round(time.time() - t0))
if 'nopic' not in sys.argv: portrait(H, D, 'menu')
if 'fbx' in sys.argv: export(H)
