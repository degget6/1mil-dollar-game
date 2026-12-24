import json,struct,numpy as np,time
f=open('/mnt/user-data/uploads/fix/NightDelivery_Trio.glb','rb').read(); n=struct.unpack('<I',f[12:16])[0]; g=json.loads(f[20:20+n]); b=20+n+8
def acc(i):
    a=g['accessors'][i]; v=g['bufferViews'][a['bufferView']]; o=b+v.get('byteOffset',0)+a.get('byteOffset',0); t={5126:'f4',5125:'u4',5123:'u2'}[a['componentType']]; k={'SCALAR':1,'VEC2':2,'VEC3':3}[a['type']]; assert not v.get('byteStride') or v['byteStride']==k*np.dtype(t).itemsize
    return np.frombuffer(f,t,a['count']*k,o).reshape(-1,k) if k>1 else np.frombuffer(f,t,a['count'],o)
print(json.dumps(g)[:1800]); p=g['meshes'][0]['primitives'][0]; P=acc(p['attributes']['POSITION']); F=acc(p['indices']).reshape(-1,3); T=acc(p['attributes']['TEXCOORD_0']); N=acc(p['attributes']['NORMAL']) if 'NORMAL' in p['attributes'] else None
v=g['bufferViews'][g['images'][0]['bufferView']]; o=b+v.get('byteOffset',0); open('tex.'+g['images'][0]['mimeType'].split('/')[1],'wb').write(f[o:o+v['byteLength']])
print(P.shape,F.shape,P.min(0),P.max(0),T.min(0),T.max(0))
t=time.time(); u,inv=np.unique(np.round(P/1e-5).astype('i8')@np.array([1,1<<21,1<<42]),return_inverse=True); print('welded',len(u),time.time()-t)
from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
W=inv[F]; e=np.concatenate([W[:,:2],W[:,1:]]); c,l=connected_components(coo_matrix((np.ones(len(e),'b'),(e[:,0],e[:,1])),(len(u),len(u))),False); lab=l[inv]; tri=lab[F[:,0]]; cnt=np.bincount(tri); order=np.argsort(-cnt); print('components',c)
for k in order[:25]: q=P[lab==k]; print(k,cnt[k],q.min(0).round(3),q.max(0).round(3))
np.savez('raw.npz',P=P,F=F,T=T,lab=lab,**({'N':N} if N is not None else {}))
