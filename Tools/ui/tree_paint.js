// Second painter, for the skill circle. Everything is painted in linear light with real highlights, so glows add up and roll off to white.
// shape -> inflated height -> normal -> key light, element rim light, brush strokes that follow the form -> bloom -> oil smear along the edges.
let Z=640,U=Z/256;                       // working size; coordinates in the drawings are 0..256
const lin=h=>hex(h).map(v=>Math.pow(v/255,2.2)),cl=(x,a=0,b=1)=>x<a?a:x>b?b:x;
const add3=(a,b,k=1)=>[a[0]+b[0]*k,a[1]+b[1]*k,a[2]+b[2]*k],mul3=(a,k)=>[a[0]*k,a[1]*k,a[2]*k];
const fbm=(x,y,o=4)=>{let s=0,a=.5,n=0;for(let i=0;i<o;i++){s+=a*noise(x,y);n+=a;x=x*2.03+17.1;y=y*2.03+9.7;a*=.5}return s/n};
// colour stops dark -> light, hue slides to violet in the shade and to warm in the light
const tone=(...h)=>h.map(lin);
const T={
 steel:tone('#1b1f45','#4b5a94','#a9b8e4','#eef4ff','#ffffff'),gold:tone('#3a1420','#8f4a1c','#e0982a','#ffd76a','#fff6cf'),iron:tone('#0d0b1a','#25213f','#4c4a78','#8d92c4','#dfe6ff'),
 leather:tone('#08070f','#17142a','#2f2b4c','#6b6fa6','#cfd8ff'),bone:tone('#3b2447','#8d6a72','#e4cba6','#fff3d6','#ffffff'),zombie:tone('#12262c','#2f5a48','#76a45c','#c0df84','#f2ffc4'),
 red:tone('#2a0620','#7a1230','#d8322c','#ff8052','#ffd9a8'),wine:tone('#1d0620','#54123a','#9a2447','#e2607a','#ffc4c4'),yellow:tone('#4a1a14','#b3601a','#f6b41e','#ffe06a','#fffbe0'),
 cyan:tone('#0c1c56','#1c5cb8','#46c2ff','#b4f1ff','#ffffff'),blue:tone('#0b0f3a','#25348c','#4c78e0','#a2ccff','#f2faff'),storm:tone('#0a0c26','#20284f','#44548e','#8ea6dc','#e2efff'),
 violet:tone('#12082e','#3a2080','#7e54d8','#c4a4ff','#f6eaff'),moon:tone('#4a2c50','#b0785e','#ffd993','#fff4cf','#ffffff'),mint:tone('#06282e','#127060','#3fd6a0','#aefadb','#f6fffb'),
 leaf:tone('#0a2a24','#1c6a40','#58b84a','#c8f07c','#fbffd8'),wood:tone('#1c0d1c','#50282a','#9a5c36','#dca05c','#ffe4ac'),brick:tone('#1e0c20','#56243a','#a04a40','#d98a62','#ffd2a0'),
 cheese:tone('#8a2c10','#ec8220','#ffb836','#ffdf78','#fff8d4'),skin:tone('#5a2438','#b06a60','#f0bd98','#ffe2c6','#fff8ec'),night:tone('#03030c','#0b0a20','#1b1738','#3f3878','#a29ae8'),teal:tone('#06222e','#12586a','#2aa8a8','#8cf0dc','#f0fffa')};
const EL={l:{c:lin('#59c8ff'),hot:lin('#d8f6ff')},f:{c:lin('#ff6a1c'),hot:lin('#ffd27a')},m:{c:lin('#9a74ff'),hot:lin('#e6d8ff')},w:{c:lin('#4fe6ac'),hot:lin('#dcfff0')},x:{c:lin('#ffc23a'),hot:lin('#fff2c0')}};

function blur(src,r){const n=Math.max(1,Math.round(r*U/1.7)),W=Z,q=1/(2*n+1);let a=src,b=new Float32Array(W*W);for(let p=0;p<3;p++){
  for(let y=0;y<W;y++){let s=0,o=y*W;for(let i=-n;i<=n;i++)s+=a[o+(i<0?0:i>=W?W-1:i)];for(let x=0;x<W;x++){b[o+x]=s*q;const i=x+n+1,j=x-n;s+=a[o+(i>=W?W-1:i)]-a[o+(j<0?0:j)]}}
  const c=new Float32Array(W*W);for(let x=0;x<W;x++){let s=0;for(let i=-n;i<=n;i++)s+=b[(i<0?0:i>=W?W-1:i)*W+x];for(let y=0;y<W;y++){c[y*W+x]=s*q;const i=y+n+1,j=y-n;s+=b[(i>=W?W-1:i)*W+x]-b[(j<0?0:j)*W+x]}}a=c}return a}
const RC=cvs(Z,Z),RX=RC.getContext('2d',{willReadFrequently:true});RX.lineJoin=RX.lineCap='round';
const size=z=>{if(z!=Z){Z=z;U=Z/256;RC.width=RC.height=Z}};
function raster(f){RX.setTransform(1,0,0,1,0,0);RX.globalAlpha=1;RX.globalCompositeOperation='source-over';RX.setLineDash([]);RX.clearRect(0,0,Z,Z);RX.setTransform(U,0,0,U,0,0);RX.fillStyle=RX.strokeStyle='#fff';RX.lineCap=RX.lineJoin='round';f(RX);
  const d=RX.getImageData(0,0,Z,Z).data,m=new Float32Array(Z*Z);for(let i=0;i<m.length;i++)m[i]=d[i*4+3]/255;return m}
const shapeOf=(d,m)=>{let p=path(d);if(m){const q=new Path2D();q.addPath(p,m);p=q}return p};
const mask=(d,o={})=>raster(x=>{const p=shapeOf(d,o.m);if(o.stroke){x.lineWidth=o.stroke;if(o.cap)x.lineCap=o.cap;x.stroke(p)}else x.fill(p,o.rule||'nonzero')});
// ragged painted edge: the mask is read through noise
function rough(m,amp,size,seed=1){const o=new Float32Array(m.length);for(let y=0;y<Z;y++)for(let x=0;x<Z;x++){const u=x/U,v=y/U,X=cl(x+(fbm(u/size+seed*7,v/size,3)-.5)*2*amp*U,0,Z-1)|0,Y=cl(y+(fbm(u/size+50,v/size+seed*3,3)-.5)*2*amp*U,0,Z-1)|0;o[y*Z+x]=m[Y*Z+X]}return o}

let SD=1;const srnd=()=>rng(SD++*977);
function canvasOf(e='l'){return{col:new Float32Array(Z*Z*3),sub:new Float32Array(Z*Z),e:EL[e]||EL.l,E:e}}
// ---- backdrop: long strokes whose colour runs from the light in (cx,cy) to the dark edge
function back(A,o){const{cols,cx=128,cy=128,r=150,ang=-.5,swirl=0,n=.5,rays=0}=o,C=cols.map(lin),s=SD++;
  for(let y=0;y<Z;y++)for(let x=0;x<Z;x++){const X=x/U,Y=y/U,dx=X-cx,dy=Y-cy,d=Math.hypot(dx,dy),t0=Math.atan2(dy,dx);let k;
    if(swirl){const a=t0+swirl*Math.log(1+d/30);k=fbm(Math.cos(a)*2.6+s*3,Math.sin(a)*2.6+d/70,4)*.65+noise(Math.cos(a)*11+s,Math.sin(a)*11+d/28)*.35}else k=bn(X,Y,ang,90,15,s)*.62+bn(X,Y,ang+.18,44,6,s+4)*.38;
    let v=d/r+(k-.5)*n*1.6;if(rays){const q=noise(t0*rays+s,3)*.6+noise(t0*rays*2.7+s,8)*.4;v-=(q-.5)*.9*cl(d/60)}
    v=cl(v)*(C.length-1);const i=Math.min(C.length-2,v|0),f=ss(.12,.88,v-i),q=(y*Z+x)*3;for(let c=0;c<3;c++)A.col[q+c]=C[i][c]+(C[i+1][c]-C[i][c])*f}
}
// ---- light
function glow(A,m,c,r,k=1,o={}){const b=r?blur(m,r):m;if(typeof c=='string')c=lin(c);for(let i=0;i<b.length;i++){const v=b[i]*k;if(v<=.0005)continue;A.col[i*3]+=c[0]*v;A.col[i*3+1]+=c[1]*v;A.col[i*3+2]+=c[2]*v;if(o.sub)A.sub[i]=Math.max(A.sub[i],cl(b[i]*o.sub))}}
const spot=(A,x,y,r,c,k=1)=>{if(typeof c=='string')c=lin(c);for(let j=0;j<Z;j++)for(let i=0;i<Z;i++){const d=Math.hypot(i/U-x,j/U-y)/r;if(d>=1)continue;const v=(1-d)*(1-d)*k*(1+d),q=(j*Z+i)*3;A.col[q]+=c[0]*v;A.col[q+1]+=c[1]*v;A.col[q+2]+=c[2]*v}};
const cover=(A,m,c,a=1,sub=0)=>{if(typeof c=='string')c=lin(c);for(let i=0;i<m.length;i++){const v=m[i]*a;if(v<=0)continue;for(let q=0;q<3;q++)A.col[i*3+q]+=(c[q]-A.col[i*3+q])*v;if(sub)A.sub[i]=Math.max(A.sub[i],m[i]*sub)}};
const dark=(A,m,a)=>{for(let i=0;i<m.length;i++){const v=1-m[i]*a;A.col[i*3]*=v;A.col[i*3+1]*=v;A.col[i*3+2]*=v}};
// ---- a solid thing
function solid(A,d,R,o={}){
  const{round=14,ink=2.6,rim=1,spec=0,amb=0,bump=0,str=.34,ang=-.6,shade=.6,emit=0,key=1,vg=.16,ao=.35,lx=-.55,ly=-.8,a=1}=o,s=SD++;let m=d instanceof Float32Array?d:mask(d,o);if(o.rag)m=rough(m,o.rag,o.ragSize||16,s);
  const cr=o.rimC?(typeof o.rimC=='string'?lin(o.rimC):o.rimC):A.e.c,h1=blur(m,round),h2=blur(m,Math.max(1.2,round*.3)),H=new Float32Array(m.length);let x0=Z,x1=0,y0=Z,y1=0;
  for(let y=0;y<Z;y++)for(let x=0;x<Z;x++){const i=y*Z+x;H[i]=h1[i]*.72+h2[i]*.28;if(m[i]>.01){if(x<x0)x0=x;if(x>x1)x1=x;if(y<y0)y0=y;if(y>y1)y1=y}}if(x1<x0)return A;
  if(bump)for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++)H[y*Z+x]+=(fbm(x/U/(o.bs||12)+s,y/U/(o.bs||12),4)-.5)*bump*.2;
  if(shade){const sh=blur(m,7);const ox=Math.round((o.sx??4)*U),oy=Math.round((o.sy??7)*U);for(let y=Z-1;y>=oy;y--)for(let x=Z-1;x>=Math.max(0,ox);x--){const v=sh[(y-oy)*Z+x-ox]*shade;if(v>.002){const q=(y*Z+x)*3,k=1-v;A.col[q]*=k;A.col[q+1]*=k;A.col[q+2]*=k}}}
  if(ink){const e=blur(m,ink),c=mul3(R[0],.35);for(let i=0;i<e.length;i++){const v=ss(.03,.3,e[i])*a;if(v>0){for(let q=0;q<3;q++)A.col[i*3+q]+=(c[q]-A.col[i*3+q])*v*.94;A.sub[i]=Math.max(A.sub[i],v)}}}
  const st=2,k=round*U*2.6/(2*st),tex=o.tex,at=(x,y)=>H[(y<0?0:y>=Z?Z-1:y)*Z+(x<0?0:x>=Z?Z-1:x)],Hh=y1-y0+1;
  for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){const i=y*Z+x,w=m[i]*a;if(w<=.004)continue;let nx,ny;const X=x/U,Y=y/U;
    if(o.ball){const[bx,by,br]=o.ball;nx=(X-bx)/br;ny=(Y-by)/br;const l=Math.hypot(nx,ny);if(l>.999){nx/=l;ny/=l}if(bump){nx-=(at(x+st,y)-at(x-st,y))*k*.6;ny-=(at(x,y+st)-at(x,y-st))*k*.6}}
    else{nx=-(at(x+st,y)-at(x-st,y))*k;ny=-(at(x,y+st)-at(x,y-st))*k}
    let l=Math.hypot(nx,ny);if(l>1){nx/=l;ny/=l;l=1}const nz=Math.sqrt(Math.max(0,1-l*l));
    // strokes run around the form where it curves and along `ang` where it is flat
    const ta=l>.16?Math.atan2(nx,-ny):ang,mixa=ss(.1,.4,l),st1=bn(X,Y,ang,34,4.2,s)*(1-mixa)+(bn(X*.6+nx*20,Y*.6+ny*20,ta,30,3.6,s+2))*mixa-.5;
    const lam=(nx*lx+ny*ly)*.82+nz*.42;let v=.16+amb+.66*lam*key+vg*(.5-(y-y0)/Hh)+str*st1;v=cl(v);
    let t=v*(R.length-1),j=Math.min(R.length-2,t|0),f=ss(.22,.78,t-j),c=[0,0,0];for(let q=0;q<3;q++)c[q]=R[j][q]+(R[j+1][q]-R[j][q])*f;
    if(tex){const z=tex(X,Y,v,nx,ny);if(z!=null){if(z.length)c=z;else c=mul3(c,z)}}
    const e=1-cl((h2[i]-.5)*2.2);c=mul3(c,1-ao*e*(lam<.35?1:.4));
    if(rim){const b=ss(.42,.95,nx*.62+ny*.66)*(.5+.9*l)*rim*(1+st1*.8);c=add3(c,cr,b*1.15);const t2=ss(.72,1,nx*lx+ny*ly)*rim*.22;c=add3(c,[1,.92,.78],t2)}
    if(spec){const hx=lx*.6,hy=ly*.6,q=Math.max(0,nx*hx+ny*hy+nz*.62),p=Math.pow(cl(q/.98),30)*spec;c=add3(c,[1,.97,.9],p*(1+st1))}
    if(emit)c=add3(c,R[Math.min(3,R.length-1)],emit);
    const g=i*3;for(let q=0;q<3;q++)A.col[g+q]+=(c[q]-A.col[g+q])*w}
  return A}
// highlight dab
const dab=(A,a,b,c,w=6,col='#ffffff',k=1.1,m)=>{const q=raster(x=>hl({ctx:x},a,b,c,w,'#fff',1,m));glow(A,q,col,0,k);return q};
// ---- fire: a silhouette filled by heat; hot inside and at the foot, red at the tips
const FIRE=['#5a0a1c','#c41f18','#ff5a14','#ff9d22','#ffe070','#fffbe2'].map(lin);
const heatRamps={f:FIRE,l:['#0a1a6a','#1a58d8','#38b4ff','#9cecff','#eaffff','#ffffff'].map(lin),m:['#1c0a5a','#5024c0','#9a5cff','#d0a6ff','#f6e6ff','#ffffff'].map(lin),p:['#2c0a5e','#9a1cb0','#ff4a9a','#ff9ac4','#ffe6f0','#ffffff'].map(lin),w:['#04403c','#0f9272','#46e0aa','#a8fadc','#ecfff8','#ffffff'].map(lin)};
function heat(A,m,o={}){const R=heatRamps[o.R||'f'],{r=16,rag=5,gl=1,pow=1,foot=.55,ink=1.6}=o,s=SD++;m=rough(m,rag,o.rs||20,s);const d1=blur(m,r),d2=blur(m,r*.35);let y0=Z,y1=0;for(let y=0;y<Z;y++)for(let x=0;x<Z;x++)if(m[y*Z+x]>.2){if(y<y0)y0=y;if(y>y1)y1=y}
  if(ink){const e=blur(m,ink),c=mul3(R[0],.3);for(let i=0;i<e.length;i++){const v=ss(.03,.4,e[i])*.75;for(let q=0;q<3;q++)A.col[i*3+q]+=(c[q]-A.col[i*3+q])*v;A.sub[i]=Math.max(A.sub[i],cl(v*1.3))}}
  for(let y=0;y<Z;y++)for(let x=0;x<Z;x++){const i=y*Z+x,w=m[i];if(w<.01)continue;const X=x/U,Y=y/U,h=(y-y0)/(y1-y0+1);
    const n=bn(X+(noise(Y/16+s,X/30)-.5)*18,Y,1.45,44,6,s)-.5;let t=.14+cl((d1[i]-.42)*1.9)*.36+cl((d2[i]-.5)*2)*.14+(h-.45)*foot*.55+n*.5+(o.hot||0);t=cl(t)*(R.length-1);const j=Math.min(R.length-2,t|0),f=ss(.2,.8,t-j),g=i*3;for(let q=0;q<3;q++){const c=(R[j][q]+(R[j+1][q]-R[j][q])*f)*pow;A.col[g+q]+=(c-A.col[g+q])*w}}
  if(gl){glow(A,m,R[2],12,.22*gl);glow(A,m,R[2],34,.4*gl)}return m}
// tongue of flame: foot (x,y), half width w, height h, lean and curl in units
const tongue=(x,y,w,h,lean=0,curl=0)=>`M${x-w} ${y}C${x-w*1.25} ${y-h*.42} ${x-w*.2+curl} ${y-h*.5} ${x+lean} ${y-h}C${x+lean*.75+w*.35} ${y-h*.66} ${x+w*1.45+curl*.5} ${y-h*.42} ${x+w} ${y}Q${x} ${y+w*.75} ${x-w} ${y}Z`;
const blaze=(x,y,s,seed=3,n=5,lean=0)=>{const r=rng(seed*131);let p=tongue(x,y,34*s,150*s,(r()-.5)*16*s+lean,(r()-.5)*16*s);for(let i=0;i<n;i++){const k=(i+.5)/n*2-1,h=(1-Math.abs(k)*.55)*(70+r()*48)*s;p+=tongue(x+k*40*s,y-2*s,(13+r()*7)*s,h,k*26*s*(.5+r()*.8)+lean*.7,(r()-.5)*14*s)}return p};
// ---- lightning: a crooked line with branches
function crook(a,b,amp,r,n=5){let p=[a,b];for(let k=0;k<n;k++){const q=[p[0]];for(let i=1;i<p.length;i++){const[u,v]=[p[i-1],p[i]],dx=v[0]-u[0],dy=v[1]-u[1],t=.35+r()*.3,o=(r()-.5)*amp;q.push([u[0]+dx*t-dy*o,u[1]+dy*t+dx*o],v)}p=q;amp*=.9}return p}
function volt(A,pts,w=5,o={}){const r=rng((o.seed||SD++)*313),c=o.c?lin(o.c):A.E=='l'||A.E=='x'?lin('#4ab8ff'):A.e.c,all=[];for(let i=1;i<pts.length;i++)all.push(...crook(pts[i-1],pts[i],o.amp??.55,r,o.n??4));
  const m=raster(x=>{const line=(p,w0,w1)=>{for(let i=1;i<p.length;i++){x.lineWidth=w0+(w1-w0)*i/p.length;x.beginPath();x.moveTo(...p[i-1]);x.lineTo(...p[i]);x.stroke()}};line(all,w,w*(o.tip??.45));
    for(let k=0;k<(o.br??4);k++){const i=(all.length*(.15+r()*.7))|0,[u,v]=all[i],q=all[Math.min(all.length-1,i+3)],a=Math.atan2(q[1]-v,q[0]-u)+(r()<.5?-1:1)*(.5+r()*.6),l=(o.bl||34)*(.5+r());line(crook([u,v],[u+Math.cos(a)*l,v+Math.sin(a)*l],.6,r,3),w*.5,w*.12)}});
  if(!o.noInk){const e=blur(m,2.4);cover(A,e.map(v=>ss(.05,.5,v)),mul3(c,.08),.75)}
  glow(A,m,c,20,1.5*(o.k||1));glow(A,m,c,6,1.5*(o.k||1));glow(A,m,c,1.6,1.4,{sub:2});cover(A,m,[1.6,1.9,2.2],1,1);return m}
// ---- moving air: bundles of bristles along a curve
function air(A,p,w,c='#aefadb',k=.8,o={}){const r=SD++,m=raster(x=>{for(let i=0;i<(o.n||1);i++)brush(x,p,w,'#fff',1,r+i,o.dry??.55)});const f=blur(m,.7);if(o.solid)cover(A,f,c,o.solid,o.sub||0);glow(A,f,c,0,k,{sub:o.sub||0});if(o.halo)glow(A,m,c,8,o.halo);return m}
// spiral arm as a polyline ribbon with a tapered width: centre, radii, angles in degrees, squash and tilt
function arm(cx,cy,r0,r1,a0,a1,w0,w1,sq=1,tilt=0,pw=1){const o=[],n=[],ct=Math.cos(tilt*Math.PI/180),st=Math.sin(tilt*Math.PI/180);for(let i=0;i<=60;i++){const t=i/60,a=(a0+(a1-a0)*t)*Math.PI/180,r=r0+(r1-r0)*Math.pow(t,pw),w=(w0+(w1-w0)*t)*Math.pow(Math.sin(Math.PI*cl(t*.96+.02)),.6)/2;
  for(const[z,l]of[[r+w,o],[r-w,n]]){const x=Math.cos(a)*z,y=Math.sin(a)*z*sq;l.push([cx+x*ct-y*st,cy+x*st+y*ct])}}return poly(...o,...n.reverse())}
// ribbon along any curve f(t) -> [x,y], widest in the middle
function rib(f,w,o={}){const a=[],b=[],n=o.n||70,p=o.p||.6;for(let i=0;i<=n;i++){const t=i/n,[x,y]=f(t),[u,v]=f(Math.min(1,t+.004)),[q,z]=f(Math.max(0,t-.004)),dx=u-q,dy=v-z,l=Math.hypot(dx,dy)||1,k=w/2*(o.w?o.w(t):Math.pow(Math.sin(Math.PI*cl(t*.97+.015)),p));a.push([x-dy/l*k,y+dx/l*k]);b.push([x+dy/l*k,y-dx/l*k])}return poly(...a,...b.reverse())}
// a gust: runs right, then curls into a ring; up = -1 curls upwards
const curlF=(x,y,len,R,up=-1,dir=1)=>t=>{if(t<.5){const u=t/.5;return[x+dir*len*u,y+Math.sin(u*3.1)*-6*up]}const u=(t-.5)/.5,a=Math.PI/2-u*4.9,r=R*(1-u*.62);return[x+dir*(len+Math.cos(a)*r),y+up*(R-Math.sin(a)*r)]};
// ---- sparks, dust
function motes(A,n,o={}){const r=srnd(),c=o.c||A.e.hot,{x0=10,x1=246,y0=10,y1=246,s0=.8,s1=2.6,k=1.6}=o,f=o.at,m=raster(q=>{for(let i=0;i<n;i++){let x=x0+r()*(x1-x0),y=y0+r()*(y1-y0);if(f){const p=f(r);x=p[0];y=p[1]}const s=s0+(s1-s0)*Math.pow(r(),2.4);if(o.streak){const a=o.streak(x,y,r),l=s*(o.len||5);q.lineWidth=s;q.beginPath();q.moveTo(x,y);q.lineTo(x+Math.cos(a)*l,y+Math.sin(a)*l);q.stroke()}else{q.beginPath();q.arc(x,y,s,0,7);q.fill()}}});glow(A,m,c,0,k);glow(A,m,c,4,k*1.6)}
const flare=(A,x,y,R,c='#ffffff',k=2,rot=0)=>{const m=mask(star(x,y,4,R,R*.1,rot-90));glow(A,m,c,1,k,{sub:1.4});glow(A,m,c,R*.22,k*.9);spot(A,x,y,R*.8,c,k*.4)};
// ---- the last pass: bloom, tone curve, oil smear along the image's own lines, canvas grain
function develop(A,o={}){const W=Z,n=W*W,c=A.col;
  {const b=[0,1,2].map(q=>{const f=new Float32Array(n);for(let i=0;i<n;i++)f[i]=Math.max(0,c[i*3+q]-.85);return f});for(const[r,k]of[[4,.35],[13,.3],[34,.22]])for(let q=0;q<3;q++){const f=blur(b[q],r);for(let i=0;i<n;i++)c[i*3+q]+=f[i]*k*(o.bloom??1)}}
  const P=[0,1,2].map(q=>{const f=new Float32Array(n);for(let y=0;y<W;y++)for(let x=0;x<W;x++){const i=y*W+x,d=Math.hypot(x-W/2,y-W/2)/(W/2),v=1-(o.vig??.55)*ss(.62,1.02,d);f[i]=Math.pow(1-Math.exp(-c[i*3+q]*1.28*v),1/2.2)}return f});
  const L=new Float32Array(n);for(let i=0;i<n;i++)L[i]=P[0][i]*.3+P[1][i]*.55+P[2][i]*.15;const l2=blur(L,.8),xx=new Float32Array(n),xy=new Float32Array(n),yy=new Float32Array(n);
  for(let y=1;y<W-1;y++)for(let x=1;x<W-1;x++){const i=y*W+x,gx=l2[i+1]-l2[i-1],gy=l2[i+W]-l2[i-W];xx[i]=gx*gx;xy[i]=gx*gy;yy[i]=gy*gy}
  const a=blur(xx,2.6),b=blur(xy,2.6),d=blur(yy,2.6),TX=new Float32Array(n),TY=new Float32Array(n);for(let i=0;i<n;i++){const t=.5*Math.atan2(2*b[i],a[i]-d[i])+Math.PI/2;TX[i]=Math.cos(t);TY[i]=Math.sin(t)}
  const wn=new Float32Array(n),r=rng(91);for(let i=0;i<n;i++)wn[i]=r();const wnb=blur(wn,.45);
  const O=P.map(()=>new Float32Array(n)),G=new Float32Array(n),len=o.smear??8;
  for(let y=0;y<W;y++)for(let x=0;x<W;x++){const i=y*W+x;let R=0,Gg=0,B=0,g=0,k=0;for(const s of[1,-1]){let X=x,Y=y,px=TX[i]*s,py=TY[i]*s;for(let t=s>0?0:1;t<=len;t++){const j=(Y+.5|0)*W+(X+.5|0),w=1-t/(len+1);R+=P[0][j]*w;Gg+=P[1][j]*w;B+=P[2][j]*w;g+=wnb[j]*w;k+=w;let tx=TX[j],ty=TY[j];if(tx*px+ty*py<0){tx=-tx;ty=-ty}px=tx;py=ty;X=cl(X+tx,0,W-1.01);Y=cl(Y+ty,0,W-1.01)}}O[0][i]=R/k;O[1][i]=Gg/k;O[2][i]=B/k;G[i]=g/k}
  const cv=cvs(W,W),x=cv.getContext('2d',{willReadFrequently:true}),I=x.createImageData(W,W);for(let i=0;i<n;i++){const g=1+(G[i]-.5)*(o.grain??.4);for(let q=0;q<3;q++)I.data[i*4+q]=cl((O[q][i]*1.12-P[q][i]*.12)*g)*255;I.data[i*4+3]=255}x.putImageData(I,0,0);
  if(o.kw??2)kuwahara(cv,o.kw??2);return cv}
const small=(cv,w,h=w)=>{let c=cv;while(c.width>w*2){const t=cvs(c.width/2,c.height/2),x=t.getContext('2d');x.imageSmoothingQuality='high';x.drawImage(c,0,0,t.width,t.height);c=t}const o=cvs(w,h),x=o.getContext('2d');x.imageSmoothingQuality='high';x.drawImage(c,0,0,w,h);return o};
// icon: rgb = the whole painting, alpha .5 = backdrop, 1 = the thing itself (the locked state shows only its silhouette)
const NODE=320;
const node=(n,f,o)=>art('node_'+n,()=>{size(640);SD=[...n].reduce((a,c)=>a*31+c.charCodeAt(0)|0,11)&1023;const A=canvasOf(n[0]);f(A);const cv=small(develop(A,o),NODE),x=cv.getContext('2d'),I=x.getImageData(0,0,NODE,NODE),k=Z/NODE;for(let j=0;j<NODE;j++)for(let i=0;i<NODE;i++){let s=0;for(let a=0;a<k;a++)for(let b=0;b<k;b++)s+=A.sub[(j*k+a)*Z+i*k+b];I.data[(j*NODE+i)*4+3]=128+127*cl(s/k/k)}x.putImageData(I,0,0);return cv});
