# one short line for each config: q.py cfg...
import json,sys,glob,os
q=lambda a,k:sorted(a)[min(len(a)-1,int(k*len(a)))] if a else 0
BB="lightning+fire+wind+b_area"
for f in sys.argv[1:]:
    print('##',f)
    for sk,lv,w in (('0','.7',BB),('0','.35',BB),('2','.8',BB),('2','.9','base')):
        r=[x for g in glob.glob(f'out/h/{f}.{sk}.{lv}.{w}.{os.environ.get('KB','2.1')}.?.json') for x in json.load(open(g))]; n=len(r)
        if not n: continue
        T=[x['T']/60 for x in r]; M=[2,4,6,8,10,13,16,20,25,30,40]
        def med(k,m): 
            a=[x[k][m-1] for x in r if x['T']>=m*60]; return q(a,.5) if len(a)>1 else None
        def s(v): return '-' if v is None else f'{v:.0f}' if v>=10 else f'{v:.1f}'
        hk=lambda m: (lambda a:sum(x['HitN'][m-1] for x in a)/max(1,sum(x['KillN'][m-1] for x in a)) if len(a)>1 else None)([x for x in r if x['T']>=m*60])
        print(f"{sk}:{lv:3} n{n} {'/'.join(str(round(q(T,z))) for z in (.1,.25,.5,.75,.9)):15} city {[sum(x['Stage']==k and not x['Alive'] for x in r) for k in range(5)]}+{sum(x['Alive'] for x in r)} by {' '.join(k+str(sum(not x['Alive'] and x['By']==i for x in r)) for i,k in enumerate(['walk','run','brute','spit','slam','spitshot','ring','charge']) if sum(not x['Alive'] and x['By']==i for x in r))} withboss {sum(not x['Alive'] and x['C'][x['Stage']]['Woke']>=0 and x['C'][x['Stage']]['Fight']<0 for x in r)} boss {[round(q([x['C'][k]['Fight'] for x in r if x['C'][k]['Fight']>0],.5)) for k in range(5)]} nobody {'/'.join(s(med('Nobody',m)) for m in M)} lvl {'/'.join(s(med('L1',m)) for m in M)} hurt {'/'.join(s(med('M1',m)) for m in M)} hk {'/'.join(s(hk(m)) for m in M)} hp× {'/'.join(s(med('P1',m)) for m in M)}")
