"""put.py numbers.json balance.json: writes changed numbers into the game's file and leaves its layout alone."""
import json,sys,re
new=json.load(open(sys.argv[1])); p=sys.argv[2]; s=open(p).read(); out=[]; last=0; i=0; n=0; added=[]
ws=lambda i: re.compile(r'\s*').match(s,i).end(); dec=json.JSONDecoder()
def walk(i,v):
    global last,n
    i=ws(i)
    if s[i]=='{':
        i=ws(i+1); seen=set(); start=i
        while s[i]!='}':
            k,i=dec.raw_decode(s,i); i=ws(i)+1; seen.add(k); i=ws(walk(i,v[k]))
            if s[i]==',': i=ws(i+1)
        extra=[k for k in v if k not in seen]
        if extra:
            j=i
            while s[j-1].isspace(): j-=1
            out.append(s[last:j]); out.append(''.join(f', {json.dumps(k)}: {json.dumps(v[k],ensure_ascii=False)}' for k in extra)); last=j; added.extend(extra)
        return i+1
    if s[i]=='[':
        i=ws(i+1); k=0
        while s[i]!=']':
            i=ws(walk(i,v[k])); k+=1
            if s[i]==',': i=ws(i+1)
        assert k==len(v); return i+1
    old,e=dec.raw_decode(s,i)
    if old!=v: out.append(s[last:i]); out.append(json.dumps(v,ensure_ascii=False)); last=e; n+=1
    return e
walk(0,new); out.append(s[last:]); r=''.join(out); assert json.loads(r)==new; open(p,'w').write(r); print('changed',n,'added',added)
