"""Raven's rifle, hands and arms are one skin with his coat. This finds the seam (cheapest cut along the creases), opens it and closes both holes, so that the arms can lift the gun.
raven_uv.npz -> raven_cut.npz: the same mesh plus side (1 arms and gun, 0 the rest)."""
import numpy as np, sys, time; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import maximum_flow, breadth_first_order; from joints import *
l=np.load('raven_uv.npz'); L=np.load('raven_low.npz'); P=L['p']; F=l['src'][l['f']]; q=np.stack([P[:,0],-P[:,2],P[:,1]],1).astype(float); J=where('raven'); W=np.load('raven_heat.npy'); B=list(TREE); ix={b:i for i,b in enumerate(B)}
M=np.array([.34404,-.14912,.76644]); stock=np.array([-.08913,-.0297,1.1993]); d=(M-stock)/np.linalg.norm(M-stock); up=np.array([.7775,-.0146,.6227]); up-=d*(up@d); up/=np.linalg.norm(up); np.savez('gun2.npz',M=M,d=d,up=up); print('gun',M,d,up,'length',np.linalg.norm(M-stock))
def tube(x,p,k): e=k-p; t=np.clip(((x-p)@e)/(e@e),0,1); return np.linalg.norm(x-p-t[:,None]*e,axis=1)
c=q[F].mean(1); n=np.cross(q[F[:,1]]-q[F[:,0]],q[F[:,2]]-q[F[:,0]]); n/=np.linalg.norm(n,axis=1)[:,None]+1e-12
loc=np.stack([(c-M)@d,(c-M)@up,(c-M)@np.cross(d,up)],1)
E={k:np.array(v) for k,v in END['raven'].items()}; arm=lambda s:[(J['UpperArm_'+s]*.55+J['LowerArm_'+s]*.45,J['LowerArm_'+s]),(J['LowerArm_'+s],J['Hand_'+s])]
A=(tube(c,M-.03*d,stock)<.03)|((loc[:,0]>-.44)&(loc[:,0]<-.3)&(loc[:,1]<-.03)&(loc[:,1]>-.16)&(abs(loc[:,2])<.03))
for s in 'LR':
    A|=tube(c,J['Hand_'+s]*.65+E['Hand_'+s]*.35,E['Hand_'+s])<.035
    a,b=arm(s); A|=(tube(c,*b)<.034); A|=tube(c,*a)<.075
leg=sum(W[:,ix[x+s]] for x in('UpperLeg_','LowerLeg_','Foot_') for s in 'LR')[F].mean(1); armw=sum(W[:,ix[x+s]] for x in('Clavicle_','UpperArm_','LowerArm_','Hand_') for s in 'LR')[F].mean(1)
away=np.min([tube(c,*x)-r for s in 'LR' for x,r in zip(arm(s)+[(J['Hand_'+s],E['Hand_'+s])],(.125,.09,.09))]+[tube(c,M,stock)-.075,tube(c,M-.36*d,M-.31*d-.17*up)-.05],axis=0)
T=((away>.03)&(c[:,2]<1.25))|(c[:,2]<.72)|((np.hypot(c[:,0]-.045,(c[:,1]-.13)*1.3)<.13)&(c[:,1]>.0)&(c[:,2]>1.0))|(c[:,2]>1.42)&(abs(c[:,0]-.045)<.1); A&=~T; print('seeds',A.sum(),T.sum())
e=np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]); fi=np.tile(np.arange(len(F)),3); e.sort(1); key=e[:,0].astype('i8')*len(P)+e[:,1]; o=np.argsort(key,kind='stable'); key=key[o]; same=np.where(key[1:]==key[:-1])[0]; f1,f2=fi[o[same]],fi[o[same+1]]; ev=e[o[same]]
ln=np.linalg.norm(q[ev[:,0]]-q[ev[:,1]],axis=1); ang=np.degrees(np.arccos(np.clip((n[f1]*n[f2]).sum(1),-1,1))); conc=((c[f2]-c[f1])*n[f1]).sum(1)>0; w=ln*np.where(conc,np.exp(-ang/14),1+ang/60)
N=len(F); cap=np.maximum(1,(w*2e5).astype('i4')); S_,T_=N,N+1; big=10**8; a_,t_=np.where(A)[0],np.where(T)[0]
r=np.concatenate([f1,f2,np.full(len(a_),S_),t_]); k=np.concatenate([f2,f1,a_,np.full(len(t_),T_)]); v=np.concatenate([cap,cap,np.full(len(a_)+len(t_),big,'i4')]); G=coo_matrix((v,(r,k)),shape=(N+2,N+2)).tocsr(); G.sum_duplicates(); G.data=G.data.astype('i4'); t0=time.time(); fl=maximum_flow(G,S_,T_); R=G-fl.flow; R.data[R.data<=0]=0; R.eliminate_zeros(); seen=np.zeros(N+2,bool); seen[breadth_first_order(R,S_,return_predecessors=False)]=True; side=seen[:N]; print('cut',fl.flow_value/2e5,'m, s',round(time.time()-t0,1),'arm side',side.sum())
np.savez('raven_side.npz',side=side)
b=ev[side[f1]!=side[f2]]; m=q[b].mean(1); print('seam edges',len(b),'length',ln[side[f1]!=side[f2]].sum().round(2)); H,edges=np.histogram(m[:,2],bins=np.arange(.7,1.5,.05)); print(dict(zip(edges.round(2),H)))

# ---- open the seam below the shoulders; above, the skin only bends
TOP=1.24; sm=ev[side[f1]!=side[f2]]; sm=sm[q[sm].mean(1)[:,2]<TOP]; par=list(range(len(P)))
def root(i):
    while par[i]!=i: par[i]=par[par[i]]; i=par[i]
    return i
for x,y in sm: par[root(x)]=root(y)
deg=np.bincount(sm.ravel(),minlength=len(P)); whole=np.bincount(ev[side[f1]!=side[f2]].ravel(),minlength=len(P)); ends=(deg>0)&(deg<whole); cutv=(deg>0)&~ends   # where the seam goes on uncut, both sides keep one point
p,f,t,src=l['p'],l['f'].copy(),l['t'],l['src']; print('chains',len({root(x) for x in sm.ravel()}),'edges',len(sm),'ends',ends.sum())
up_=np.zeros(len(p),bool); up_[f[side].ravel()]=True; lo_=np.zeros(len(p),bool); lo_[f[~side].ravel()]=True; both=np.where(up_&lo_&cutv[src])[0]; new=np.arange(len(p)); new[both]=len(p)+np.arange(len(both))
f[side]=new[f[side]]; p=np.concatenate([p,p[both]]); t=np.concatenate([t,t[both]]); src=np.concatenate([src,src[both]]); sv=np.where(up_&~lo_,1.,np.where(lo_&~up_,0.,.5)); sv[both]=0; sv=np.concatenate([sv,np.ones(len(both))])
# caps: a fan over every chain, once for each side, in the colour of one dark point of its rim
ed={}   # welded edge -> (uv points in order of its face) for each side
for sd in (True,False):
    for tri in f[side==sd]:
        for a,b in ((0,1),(1,2),(2,0)): ed[(sd,src[tri[a]],src[tri[b]])]=(tri[a],tri[b])
im=np.asarray(__import__('PIL.Image',fromlist=['x']).open('raven_col.png').convert('L')); h,w_=im.shape; lum=im[np.clip(((1-t[:,1])*h).astype(int),0,h-1),np.clip((t[:,0]*w_).astype(int),0,w_-1)]
P2,T2,S2,V2,F2=[],[],[],[],[]; nf=[]
for r_ in {root(x) for x in sm.ravel()}:
    E_=[(x,y) for x,y in sm if root(x)==r_]
    for sd in (True,False):
        rim=[ed.get((sd,x,y)) or ed.get((sd,y,x)) for x,y in E_]; pts=np.unique(np.array(rim)); dark=pts[np.argmin(lum[pts])]; base=len(p)+sum(map(len,P2)); idx={}; loc_=[]
        for v_ in pts:
            if src[v_] not in idx: idx[src[v_]]=len(loc_); loc_.append(p[v_])
        mid_=np.mean(loc_,0); loc_.append(mid_); P2.append(np.array(loc_)); T2.append(np.repeat(t[dark][None],len(loc_),0)); S2.append(np.array(list(idx)+[src[dark]])); V2.append(np.full(len(loc_),1. if sd else 0.)); c_=base+len(loc_)-1
        for a,b in rim: nf.append((base+idx[src[b]],base+idx[src[a]],c_))
        d1=np.bincount([idx[src[x]] for e_ in rim for x in e_]); o1=np.where(d1==1)[0]
        if len(o1)==2: nf.append((base+o1[0],base+o1[1],c_)); nf.append((base+o1[1],base+o1[0],c_))
        print('chain',len(E_),'side',int(sd),'open ends',len(o1),'dark',lum[dark],'at',np.round([mid_[0],-mid_[2],mid_[1]],2))
p=np.concatenate([p]+P2).astype('f4'); t=np.concatenate([t]+T2).astype('f4'); src=np.concatenate([src]+S2); sv=np.concatenate([sv]+V2); f=np.concatenate([f,np.array(nf,f.dtype)]); np.savez('raven_cut.npz',p=p,f=f,t=t,src=src,sv=sv); print('points',len(p),'triangles',len(f))
