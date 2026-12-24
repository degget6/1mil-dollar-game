# python3 look.py <dir> <out.jpg> <columns> name:x,z,yaw,pitch[,y0] ... | air:cx,cy,cz,tx,ty,tz | top
import bpy, sys, numpy as np, math, struct, os
from mathutils import Vector
D,OUT,COLS=sys.argv[1],sys.argv[2],int(sys.argv[3]); SP=sys.argv[4:]; W,H=int(os.environ.get('W',800)),int(os.environ.get('H',450)); SPP=int(os.environ.get('SPP',6))
mood={l.split()[0]:[float(x) for x in l.split()[1:]] for l in open(D+'/mood.txt')}
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=SPP; sc.cycles.use_denoising=False; sc.cycles.max_bounces=0; sc.cycles.transparent_max_bounces=24; sc.view_settings.view_transform='Standard'; sc.render.resolution_x=W; sc.render.resolution_y=H; sc.render.image_settings.file_format='PNG'
f=open(D+'/lamp.bin','rb'); N=struct.unpack('i',f.read(4))[0]; L=np.frombuffer(f.read(),'<f4').reshape(N,N,3); im=bpy.data.images.new('lamp',N,N,float_buffer=True,is_data=True); px=np.ones((N,N,4),'f4'); px[...,:3]=L; im.pixels.foreach_set(px.ravel())
gl=bpy.data.images.load(os.environ.get('PV','/tmp/pv')+'/out/glyphs.png'); gl.colorspace_settings.name='Non-Color'
def lin(c): return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
parts={}; b=open(D+'/geo.bin','rb').read(); o=0
while True:
    m,=struct.unpack_from('i',b,o); o+=4
    if m<0: break
    nv,nt=struct.unpack_from('ii',b,o); o+=8; g=lambda n,t,s: np.frombuffer(b,t,n,o).reshape(-1,s)
    v=g(nv*3,'<f4',3); o+=nv*12; n=g(nv*3,'<f4',3); o+=nv*12; c=g(nv*4,'u1',4); o+=nv*4; a=g(nv*4,'<f4',4); o+=nv*16; bb=g(nv*4,'<f4',4); o+=nv*16; t=g(nt,'<i4',3); o+=nt*4
    if m!=3: parts.setdefault(m,[]).append((v,n,c,a,bb,t))
def mesh(name,v,t,attrs):
    me=bpy.data.meshes.new(name); me.vertices.add(len(v)); me.vertices.foreach_set('co',v[:,[0,2,1]].ravel()); me.loops.add(len(t)*3); me.loops.foreach_set('vertex_index',t[:,[0,2,1]].ravel()); me.polygons.add(len(t)); me.polygons.foreach_set('loop_start',np.arange(0,len(t)*3,3)); me.polygons.foreach_set('loop_total',np.full(len(t),3)); me.update()
    for k,(ty,d) in attrs.items(): me.attributes.new(k,ty,'POINT').data.foreach_set({'FLOAT_COLOR':'color','FLOAT_VECTOR':'vector','FLOAT':'value'}[ty],d.astype('f4').ravel())
    ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob); return ob
def node(nt,t,**k):
    n=nt.nodes.new(t); [setattr(n,a,x) for a,x in k.items()]; return n
fogs=[]
def material(kind):
    m=bpy.data.materials.new(kind); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); L=nt.links.new; out=node(nt,'ShaderNodeOutputMaterial'); em=node(nt,'ShaderNodeEmission')
    col=node(nt,'ShaderNodeAttribute',attribute_name='lit'); cam=node(nt,'ShaderNodeCameraData'); fog=node(nt,'ShaderNodeMapRange'); fog.inputs[1].default_value=mood['fog'][3]; fog.inputs[2].default_value=mood['fog'][4]; L(cam.outputs['View Distance'],fog.inputs[0]); fogs.append(fog)
    if kind=='glow':
        uv=node(nt,'ShaderNodeAttribute',attribute_name='guv'); tx=node(nt,'ShaderNodeTexImage',image=gl); L(uv.outputs['Vector'],tx.inputs[0]); add=node(nt,'ShaderNodeAddShader'); tr=node(nt,'ShaderNodeBsdfTransparent'); k=node(nt,'ShaderNodeAttribute',attribute_name='k'); mu=node(nt,'ShaderNodeMath',operation='MULTIPLY'); isl=node(nt,'ShaderNodeAttribute',attribute_name='letter'); mx=node(nt,'ShaderNodeMix'); L(isl.outputs['Fac'],mx.inputs[0]); L(tx.outputs[0],mx.inputs[3]); sp=node(nt,'ShaderNodeSeparateXYZ'); L(uv.outputs['Vector'],sp.inputs[0])
        def soft(o): a=node(nt,'ShaderNodeMath',operation='SUBTRACT'); L(o,a.inputs[0]); a.inputs[1].default_value=.5; b=node(nt,'ShaderNodeMath',operation='ABSOLUTE'); L(a.outputs[0],b.inputs[0]); c=node(nt,'ShaderNodeMapRange'); c.inputs[1].default_value=.5; c.inputs[2].default_value=0; L(b.outputs[0],c.inputs[0]); return c.outputs[0]
        s2=node(nt,'ShaderNodeMath',operation='MULTIPLY'); L(soft(sp.outputs[0]),s2.inputs[0]); L(soft(sp.outputs[1]),s2.inputs[1]); L(s2.outputs[0],mx.inputs[2]); L(mx.outputs[0],mu.inputs[0]); L(k.outputs['Fac'],mu.inputs[1]); L(col.outputs['Color'],em.inputs[0]); L(mu.outputs[0],em.inputs[1]); L(tr.outputs[0],add.inputs[0]); L(em.outputs[0],add.inputs[1]); L(add.outputs[0],out.inputs[0]); return m
    alb=node(nt,'ShaderNodeAttribute',attribute_name='alb'); geo=node(nt,'ShaderNodeNewGeometry'); s=mood['size']; mp=node(nt,'ShaderNodeVectorMath',operation='MULTIPLY_ADD'); L(geo.outputs['Position'],mp.inputs[0]); mp.inputs[1].default_value=(1/s[2],1/s[2],0); mp.inputs[2].default_value=(-s[0]/s[2],-s[1]/s[2],0); t=node(nt,'ShaderNodeTexImage',image=im,extension='EXTEND'); L(mp.outputs[0],t.inputs[0])
    z=node(nt,'ShaderNodeSeparateXYZ'); L(geo.outputs['Position'],z.inputs[0]); fall=node(nt,'ShaderNodeMapRange'); fall.inputs[1].default_value=0; fall.inputs[2].default_value=9; fall.inputs[3].default_value=1; fall.inputs[4].default_value=.12; L(z.outputs[2],fall.inputs[0])
    lp=node(nt,'ShaderNodeVectorMath',operation='SCALE'); L(t.outputs[0],lp.inputs[0]); L(fall.outputs[0],lp.inputs['Scale']); mul=node(nt,'ShaderNodeVectorMath',operation='MULTIPLY_ADD'); L(alb.outputs['Color'],mul.inputs[0]); L(lp.outputs[0],mul.inputs[1]); L(col.outputs['Color'],mul.inputs[2])
    mix=node(nt,'ShaderNodeMix',data_type='RGBA'); L(fog.outputs[0],mix.inputs[0]); L(mul.outputs[0],mix.inputs[6]); mix.inputs[7].default_value=(*mood['fog'][:3],1); L(mix.outputs[2],em.inputs[0]); L(em.outputs[0],out.inputs[0]); return m
solid=material('solid'); glow=material('glow'); sun=-np.array(mood['sun'])
for m,ps in parts.items():
    off=0; T=[]
    for p in ps: T.append(p[5]+off); off+=len(p[0])
    v,n,c,a,bb=[np.concatenate([p[i] for p in ps]) for i in range(5)]; T=np.concatenate(T); alb=lin(c[:,:3]/255.); al=c[:,3]/255.
    if m==6:
        ty=a[:,2]; hal=ty==1; keep=~hal[T[:,0]]; let=(ty==0); at={'lit':('FLOAT_COLOR',np.c_[alb,np.ones(len(alb))]),'guv':('FLOAT_VECTOR',np.c_[a[:,0],np.where(ty==2,.5,a[:,1]),a[:,1]*0]),'k':('FLOAT',a[:,3]*np.where(ty==2,.35,1)),'letter':('FLOAT',let*1.)}
        if keep.any(): mesh('glow',v,T[keep],at).data.materials.append(glow)
        continue
    y=n[:,1:2]; amb=np.where(y>0,np.array(mood['side'])*(1-y)+np.array(mood['sky'])*y,np.array(mood['side'])*(1+y)-np.array(mood['ground'])*y); lit=alb*(amb+np.array(mood['moon'])*np.clip(n@sun,0,1)[:,None]*.55); g=al<.1
    if m==7: lit=alb*.6; alb=alb*0
    if m!=5: lit[g]=alb[g]*2.2; alb=np.where(g[:,None],0,alb)
    mesh('m%d'%m,v,T,{'lit':('FLOAT_COLOR',np.c_[lit,np.ones(len(lit))]),'alb':('FLOAT_COLOR',np.c_[alb,np.ones(len(alb))])}).data.materials.append(solid)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(*[x*.8 for x in mood['fog'][:3]],1)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.clip_end=900; cam.data.clip_start=.2
# a stand-in for the heroine, 1.75 m
hero=mesh('hero',np.array([[x,y,z] for x in(-.28,.28) for y in(0,1.75) for z in(-.18,.18)],'f4'),np.array([[0,1,3],[0,3,2],[4,6,7],[4,7,5],[0,4,5],[0,5,1],[2,3,7],[2,7,6],[0,2,6],[0,6,4],[1,5,7],[1,7,3]]),{'lit':('FLOAT_COLOR',np.tile([.9,.75,.1,1],(8,1))),'alb':('FLOAT_COLOR',np.zeros((8,4)))}); hero.data.materials.append(solid)
from PIL import Image, ImageDraw
ims=[]
for s in SP:
    n,_,q=s.partition(':'); [setattr(f.inputs[i],'default_value',mood['fog'][3+i-1]+(9999 if n[:3]=='top' or n[:3]=='air' else 0)) for f in fogs for i in (1,2)]; q=[float(x) for x in q.split(',')] if q else []; cam.data.type='PERSP'; cam.data.clip_start=.2; cam.data.angle=2*math.atan(math.tan(math.radians(30))*W/H); hero.hide_render=False
    if n=='top': cam.data.type='ORTHO'; cam.data.ortho_scale=300*W/H if W>H else 300; cam.location=(0,0,400); cam.rotation_euler=(0,0,0); cam.data.clip_start=(400-float(os.environ.get('CUT',9)))
    elif len(q)==6: cam.location=(q[0],q[2],q[1]); cam.rotation_euler=(Vector((q[3],q[5],q[4]))-cam.location).to_track_quat('-Z','Y').to_euler(); hero.hide_render=True
    else:
        x,z,yaw,pit=q[:4]; y,p=math.radians(yaw),math.radians(pit); fw=Vector((math.sin(y)*math.cos(p),math.cos(y)*math.cos(p),-math.sin(p))); hero.location=(x,z,.12); hero.rotation_euler=(0,0,-y); cam.location=Vector((x,z,1.75))-fw*5.6+Vector((math.cos(y),-math.sin(y),0))*.5; cam.rotation_euler=fw.to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=os.environ.get('PV','/tmp/pv')+'/out/_f.png'; bpy.ops.render.render(write_still=True); i=Image.open(os.environ.get('PV','/tmp/pv')+'/out/_f.png').convert('RGB'); ImageDraw.Draw(i).text((8,6),n,fill=(255,255,255)); ims.append(i)
R=math.ceil(len(ims)/COLS); S=Image.new('RGB',(W*COLS,H*R)); [S.paste(i,(W*(k%COLS),H*(k//COLS))) for k,i in enumerate(ims)]; S.save(OUT,quality=88)
