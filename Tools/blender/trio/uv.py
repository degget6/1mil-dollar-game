import numpy as np, sys, time, xatlas
n=sys.argv[1]; d=np.load(n+'_low.npz'); p,f=d['p'],d['f']; t=time.time()
a=xatlas.Atlas(); 
# the head gets more texture: scaled up while charts are packed
s=p.copy()
a.add_mesh(s,f.astype('u4')); co=xatlas.ChartOptions(); co.max_iterations=2; co.normal_deviation_weight=1.2; co.max_cost=4; po=xatlas.PackOptions(); po.resolution=4096; po.padding=6; po.bruteForce=False; po.create_image=False
a.generate(co,po); vm,idx,uv=a[0]; print(n,'charts',a.chart_count,'util',a.utilization,'size',a.width,a.height,'verts',len(vm),time.time()-t)
np.savez(n+'_uv.npz',p=p[vm],f=idx,t=uv,src=vm)
