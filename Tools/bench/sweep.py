import json,sys,glob,math
f=sys.argv[1]; q=lambda a,k=.5:sorted(a)[int(k*(len(a)-1)+.5)] if a else 0
W=[w['id'] for w in json.load(open('cur.json'))['weapons']]
for c in sys.argv[2:]:
    r=[x for g in glob.glob(f'out/sw/{f}.{c}.*.json') for x in json.load(open(g))]
    if not r: continue
    n=len(r); lg=lambda m:[math.log10(max(1,x['Dps'][m])) for x in r if x['T']>=m*300+290]
    d=' '.join(f"{sum(lg(m))/max(1,len(lg(m))):.2f}" for m in range(1,5)); sh=''
    if c in W: i=W.index(c); sh=f"own {100*sum(x['DmgBy'][i]/max(1,sum(x['DmgBy'])) for x in r)/n:.0f}% lv {q([x['Arms'][i] for x in r])}"
    h=[sum(min(300,x['M1'][m]) for m in range(a,b) if x['T']>m*60+60)/max(1,sum(x['T']>m*60+60 for m in range(a,b))) for x in r for a,b in [(5,25)]]
    print(f"{c:12} n{n} dead {100*sum(not x['Alive'] for x in r)//n:3}% log dps 5-25: {d} hurt {sum(h)/n:.0f} kills {q([x['Kills'] for x in r])//1000}k level {q([x['Level'] for x in r])} {sh}")
