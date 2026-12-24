import sys; sys.argv=sys.argv; from lib import *; import time
n=sys.argv[1]; S=4096; clean(); h=np.load(n+'_high.npz'); l=np.load(n+'_uv.npz'); src=D.images.load('/tmp/trio/tex.png')
H=mesh('high',h['p'],h['f'],h['t'],True); H.data.materials.append(mat('src',src,True)); L=mesh('low',l['p'],l['f'],l['t'])
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=1; sc.cycles.use_denoising=False; t=time.time()
def bake(kind,size,name):
    i=D.images.new(name,size,size,alpha=False,is_data=kind=='NORMAL'); L.data.materials.clear(); m=D.materials.new(name); m.use_nodes=True; x=m.node_tree.nodes.new('ShaderNodeTexImage'); x.image=i; m.node_tree.nodes.active=x; L.data.materials.append(m)
    for o in (H,L): o.select_set(True)
    bpy.context.view_layer.objects.active=L; bpy.ops.object.bake(type=kind,use_selected_to_active=True,cage_extrusion=.004,max_ray_distance=.012,margin=8,margin_type='EXTEND',normal_space='TANGENT'); i.filepath_raw=f'/tmp/trio/{name}.png'; i.file_format='PNG'; i.save(); print(name,time.time()-t,flush=True)
sc.cycles.samples=1 if S>=4096 else 4
bake('EMIT',S,n+'_col'); bake('NORMAL',2048,n+'_col_n')
