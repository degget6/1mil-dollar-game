import sys,time; from lib import *; from joints import *
n=sys.argv[1]; clean(); d=np.load(n+'_low.npz'); o=mesh('b',d['p'],d['f'],None); P=where(n)
a=D.armatures.new('Rig'); r=D.objects.new('Rig',a); bpy.context.scene.collection.objects.link(r); bpy.context.view_layer.objects.active=r; bpy.ops.object.mode_set(mode='EDIT')
for b,p in TREE.items():
    e=a.edit_bones.new(b); e.head=P[b]; e.tail=P[KID[b]] if b in KID else END[n].get(b,(0,.1,0)); e.parent=a.edit_bones[p] if p else None; e.use_deform=b!='Root'
bpy.ops.object.mode_set(mode='OBJECT'); o.select_set(True); r.select_set(True); bpy.context.view_layer.objects.active=r; t=time.time(); bpy.ops.object.parent_set(type='ARMATURE_AUTO')
names=[g.name for g in o.vertex_groups]; W=np.zeros((len(o.data.vertices),len(TREE)),'f4'); ids=[list(TREE).index(x) for x in names]
for v in o.data.vertices:
    for g in v.groups: W[v.index,ids[g.group]]=g.weight
print(n,'heat',time.time()-t,'empty',(W.sum(1)<.01).sum(),len(W)); np.save(n+'_heat.npy',W)
