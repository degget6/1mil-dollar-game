import json,sys,re
# hard.py out.json card=.8 buff=.8 hp=1.4 sp=1.1 steady=.08 up= most= least= low= high= xp=
b=json.load(open('/tmp/nb/t1.json')); a=dict(x.split('=') for x in sys.argv[2:]); g=lambda k,d:float(a.get(k,d))
for w in b['weapons']:
    for u in w['ups']:
        if u['stat']!='Count': u['add']=round(u['add']*g('card',.8),4)
for f in b['buffs']:
    if f['stat'] in('Damage','AtkSpeed','Area','Range','Crit','CritDmg','Luck','XpGain','Evade','MothDmg','MothRate','MothBurst'): f['add']=round(f['add']*g('buff',.8),4)
for r,i in zip(b['deck']['rarities'],range(4)): r['mul']=round(1+(r['mul']-1)*g('rar',1),3)
for es in [b['enemies']]+[l['enemies'] for l in b['levels'] if l.get('enemies')]:
    for e in es[:4]: e['hp']=round(e['hp']*g('hp',1.4),1)
    es[0]['speed']=round(es[0]['speed']*g('sp',1.1),2)
for es in [b['enemies']]+[l['enemies'] for l in b['levels'] if l.get('enemies')]:
    for e in es[:4]: e['dmg']=round(e['dmg']*g('dmg',1),2)
b['blades'][2]['arc']=g('uarc',1.7)
r=b['run']; r['steady']=g('steady',.08); r['hpPerMin']=r['hpPerMin']; b['deck']['xpMul']=g('xp',.7); b['deck']['hpPerMin']*=g('grow',1); b['feel'].update(up=g('up',1.5),most=g('most',8),least=g('least',.5),low=g('low',.6),high=g('high',1.2))
json.dump(b,open(sys.argv[1],'w'),ensure_ascii=False)
