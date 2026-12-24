import bpy, numpy as np, math
from mathutils import Matrix, Vector
D=bpy.data
def clean(): bpy.ops.wm.read_factory_settings(use_empty=True); w=D.worlds.new('w'); bpy.context.scene.world=w; w.use_nodes=True
def zup(p): return np.stack([p[:,0],-p[:,2],p[:,1]],1)
def mesh(name,p,f,t,flip=False):
    me=D.meshes.new(name); me.vertices.add(len(p)); me.vertices.foreach_set('co',zup(p).astype('f4').ravel()); me.loops.add(len(f)*3); me.loops.foreach_set('vertex_index',f.astype('i4').ravel()); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start',np.arange(0,len(f)*3,3,dtype='i4'))
    if t is not None:
        uv=me.uv_layers.new(name='UVMap'); tt=t[f.ravel()].copy()
        if flip: tt[:,1]=1-tt[:,1]
        uv.uv.foreach_set('vector',tt.astype('f4').ravel())
    me.polygons.foreach_set('use_smooth',np.ones(len(f),bool)); me.update(calc_edges=True); o=D.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
def mat(name,img,emit=False,nrm=None):
    m=D.materials.new(name); m.use_nodes=True; n=m.node_tree; n.nodes.clear(); out=n.nodes.new('ShaderNodeOutputMaterial'); t=n.nodes.new('ShaderNodeTexImage'); t.image=img; t.interpolation='Cubic' if emit else 'Linear'
    if emit: e=n.nodes.new('ShaderNodeEmission'); n.links.new(t.outputs[0],e.inputs[0])
    else:
        e=n.nodes.new('ShaderNodeBsdfPrincipled'); n.links.new(t.outputs[0],e.inputs['Base Color']); e.inputs['Roughness'].default_value=.7
        if nrm: x=n.nodes.new('ShaderNodeTexImage'); x.image=nrm; nrm.colorspace_settings.name='Non-Color'; y=n.nodes.new('ShaderNodeNormalMap'); n.links.new(x.outputs[0],y.inputs['Color']); n.links.new(y.outputs[0],e.inputs['Normal'])
    n.links.new(e.outputs[0],out.inputs[0]); return m
def stage(w,h,samples=8):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=samples; sc.cycles.use_denoising=False; sc.cycles.max_bounces=1; sc.view_settings.view_transform='Standard'; sc.render.resolution_x,sc.render.resolution_y=w,h; sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.55,.55,.6,1)
    for p,e in (((-2,-3,3),120),((2.5,3,3),120),((3,-2,1.5),60)):
        l=D.lights.new('l','AREA'); l.energy=e; l.size=1.5; o=D.objects.new('l',l); sc.collection.objects.link(o); o.location=p; o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
    c=D.objects.new('c',D.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.type='ORTHO'; return c
def look(c,yaw,at,s,path,pitch=0):
    r=math.radians(yaw); q=math.radians(pitch); at=Vector(at); c.location=at+Vector((5*math.sin(r)*math.cos(q),-5*math.cos(r)*math.cos(q),5*math.sin(q))); c.rotation_euler=(at-c.location).to_track_quat('-Z','Y').to_euler(); c.data.ortho_scale=s; bpy.context.scene.render.filepath=path; bpy.ops.render.render(write_still=True)
