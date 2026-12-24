import json,sys,glob
q=lambda a,k:sorted(a)[min(len(a)-1,int(k*len(a)))] if a else 0
for c in sys.argv[1:]:
    p=(c.split(':')+['']*4); f,sk,lv,w=p[0],p[1],p[2] or 'feel',p[3]; r=[x for g in glob.glob(f'/tmp/nb/out/x/{f}.{sk}.{lv}{w}.*.json') for x in json.load(open(g))]
    M=[1,2,3,4,5,6,8,10,12,15,18,22,26,30,36,42,50]; row=lambda k,fm='{:.0f}':' '.join(fm.format(q([x[k][m-1] for x in r if x['T']>=m*60],.5)).rjust(6) if sum(x['T']>=m*60 for x in r)>1 else '     -' for m in M)
    dead=' '.join(str(sum(not x['Alive'] and x['T']<m*60 for x in r)).rjust(6) for m in M)
    print(c,'n',len(r)); print('  min    ',' '.join(str(m).rjust(6) for m in M))
    for n,k,fm in (('level','L1','{:.0f}'),('kills','K1','{:.0f}'),('heat','H1','{:.1f}'),('push','P1','{:.1f}'),('hurt%/m','M1','{:.0f}'),('near3m','Near','{:.1f}'),('nobody','Nobody','{:.2f}'),('alive','A1','{:.0f}')): print('  '+n.ljust(7),row(k,fm))
    print('  hit/kil',' '.join('{:.1f}'.format(sum(x['HitN'][m-1] for x in r)/max(1,sum(x['KillN'][m-1] for x in r))).rjust(6) for m in M)); print('  dead   ',dead)
