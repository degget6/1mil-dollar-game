import numpy as np, sys, time, fast_simplification as fs, xatlas
name,k,N=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); d=np.load('raw.npz'); P,F,T,L=(d[x] for x in 'PFT')+(d['lab'],) if False else (d['P'],d['F'],d['T'],d['lab'])
sel=L==k; idx=np.cumsum(sel)-1; f=idx[F[L[F[:,0]]==k]].astype('i4'); p=P[sel].astype('f4'); t=T[sel]
lo,hi=p.min(0),p.max(0); mid=(lo+hi)/2; off=np.array([mid[0],lo[1],0],'f4'); p=p-off
np.savez(name+'_high.npz',p=p,f=f,t=t)
q=np.round(p/1e-5).astype('i8'); u,i,inv=np.unique(q,axis=0,return_index=True,return_inverse=True); wp=p[i]; wf=inv.ravel()[f].astype('i4'); ok=(wf[:,0]!=wf[:,1])&(wf[:,1]!=wf[:,2])&(wf[:,0]!=wf[:,2]); wf=wf[ok]
t0=time.time(); lp,lf=fs.simplify(wp,wf,target_count=N,agg=3); print(name,len(wf),'->',len(lf),time.time()-t0,flush=True)
np.savez(name+'_low.npz',p=lp,f=lf)
