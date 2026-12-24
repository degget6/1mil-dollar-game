// frame(w,h,o): signed-distance frame with ink edge, painted rim and brushed inside. d = px inside the edge.
const sdBox=(w,h,m,r)=>(x,y)=>{const qx=Math.abs(x-w/2)-(w/2-m-r),qy=Math.abs(y-h/2)-(h/2-m-r);return r-Math.hypot(Math.max(qx,0),Math.max(qy,0))-Math.min(Math.max(qx,qy),0)};
const sdCut=(w,h,m,c)=>(x,y)=>{const a=w/2-m-Math.abs(x-w/2),b=h/2-m-Math.abs(y-h/2);return Math.min(a,b,(a+b-c)/1.414)};
const sdHex=(w,m)=>(x,y)=>{const R=w/2-m,ax=Math.abs(x-w/2),ay=Math.abs(y-w/2);return R*.866-Math.max(ax,ax*.5+ay*.866)};
function frame(w,h,o){const L=layer(w,h),{sd,ink=9,rim=12,rough=5,R,inside,ang=-.5,glow,out}=o,sh=[20,18,31],seed=o.seed||1;
  shade(L,(x,y)=>{const d0=sd(x,y),e=1.5,nx=sd(x+e,y)-d0,ny=sd(x,y+e)-d0,l=Math.hypot(nx,ny)||1,lam=(nx*.55+ny*.83)/l; // bright on top-left
    const ta=Math.abs(nx)>Math.abs(ny)?Math.PI/2:0,jag=bn(x,y,ta,34,4,seed)-.5,d=d0+jag*rough;
    if(d<0){if(!glow)return[0,0,0,0];const g=Math.max(0,1+d0/glow.r);return[...glow.c,g*g*glow.a]}
    const al=ss(0,1.2,d),n=bn(x,y,ta+.12,50,5,seed+2)-.5,d2=d0+(bn(x,y,ta,60,7,seed+5)-.5)*rough*.9;
    let c=sh;if(d2>ink)if(d2<ink+rim){const v=.5+.36*lam+.55*n+.12*(1-Math.abs((d2-ink)/rim*2-1));c=mix(mix(R[0],R[1],ss(.32,.44,v)),R[2],ss(.72,.82,v))}
      else if(d2<ink+rim+(o.ink2??4))c=sh;else c=inside(x,y,d2-ink-rim,bn(x,y,ang,90,9,seed+7)-.5,lam);
    return[...c,al]});return L}
const done=(L,kw=3)=>{if(kw)kuwahara(L.cv,kw);return down(L.cv)};
const H=hex,V0=H('#1c1732'),V1=H('#2c2148'),V2=H('#3b2a5c');
const warm=[H('#7a4a34'),H('#c98a3a'),H('#ffd27a')];
// diagonal sky-like strokes, as behind the heroine
function strokes(L,cols,n,al,seed,clip,wd=26){const r=rng(seed),x=L.ctx;x.save();x.clip(clip);for(let i=0;i<n;i++){const X=r()*L.w,Y=r()*L.h,l=70+r()*150,a=-.42+r()*.16;brush(x,[[X,Y],[X+l*.5,Y+Math.sin(a)*l*.5-8],[X+l,Y+Math.sin(a)*l]],wd*(.5+r()),cols[r()*cols.length|0],al,seed+i,.4)}x.restore()}

art('panel',()=>{const L=frame(512,512,{sd:sdCut(512,512,8,34),R:warm,ink:8,rim:7,rough:7,inside:(x,y,d,n)=>mix(mix(V1,V2,.5+n*1.1),V0,.55*(1-ss(0,46,d)))});strokes(L,['#4a3570','#241b40','#503a70'],34,.13,5,path(poly([44,44],[468,44],[468,468],[44,468])));
  for(const[a,s,t]of[[36,1,1],[476,-1,1]])for(const y of[36,476])part(L,'M-13 0L0 -13L13 0L0 13Z',warm,{m:M(a,y),line:4,round:6});return done(L)});
art('panel_light',()=>done(frame(256,128,{sd:sdBox(256,128,4,26),R:[H('#4a3a78'),H('#6b56a4'),H('#a892dc')],ink:6,rim:4,ink2:0,rough:5,inside:(x,y,d,n,l)=>mix(mix(H('#3e2f66'),H('#584488'),.5+n*1.2),V1,.5*(1-ss(0,20,d))*(l<0?1:.2))}),2));
const YB=(a,b,c,hi)=>(x,y,d,n)=>{const v=.62-(y-80)/150+n*.75;let k=mix(mix(H(a),H(b),ss(.2,.36,v)),H(c),ss(.82,.94,v));return mix(k,H(hi),ss(4,0,Math.abs(d-9-n*6))*(y<60?.8:0))};
art('button',()=>{const L=frame(512,160,{sd:sdCut(512,160,9,26),R:[H('#7a3a1c'),H('#a8541e'),H('#d98a24')],ink:9,rim:6,ink2:0,rough:9,seed:3,inside:YB('#c87a18','#f0b01e','#ffca45','#fff0b0')});return done(L)});
art('button_hot',()=>{const L=frame(512,160,{sd:sdCut(512,160,9,26),R:[H('#c8641c'),H('#ff9d28'),H('#fff0b0')],ink:7,rim:7,ink2:0,rough:9,seed:3,glow:{c:H('#ffd75a'),r:9,a:.9},inside:YB('#f5a51c','#ffd03a','#ffe98a','#ffffff')});return done(L)});
art('bar_back',()=>done(frame(512,64,{sd:sdCut(512,64,3,14),R:[H('#3a2d5e'),H('#5d4a8c'),H('#9a86cc')],ink:5,rim:3,ink2:3,rough:4,seed:4,inside:(x,y,d,n)=>mix(H('#171326'),H('#2a2142'),ss(8,56,y)+n*.6)}),2));
art('bar_fill',()=>{const sd=sdCut(512,64,3,12);const L=layer(512,64);shade(L,(x,y)=>{const n=bn(x,y,0,70,5,3)-.5,d=sd(x,y)+(bn(x,y,0,30,4,8)-.5)*4;const v=.95-(y/64)*.42+n*.3,g=255*(v>.86?1:v>.6?.88:.74)*(.97+n*.12)*(.75+.25*ss(0,5,d));return[Math.min(255,g),Math.min(255,g),Math.min(255,g),ss(0,1.2,d)]});return done(L,2)});

const RAR=[{c:'#6f8fc0',d:'#2c3a62',l:'#c4d8f6'},{c:'#38b8ea',d:'#1a4c94',l:'#c4f4ff'},{c:'#c24ad0',d:'#5a1f7c',l:'#ffb4f0'},{c:'#f0b01e',d:'#96481c',l:'#fff0a4'}];
const inC=(p=54)=>path(poly([p,p+18],[p+18,p],[512-p-18,p],[512-p,p+18],[512-p,768-p-18],[512-p-18,768-p],[p+18,768-p],[p,768-p-18]));
function card(R,D,o){const c=H(o.c),L=frame(512,768,{sd:sdCut(512,768,12,58),R,ink:9,rim:24,rough:7,seed:o.seed,ink2:6,inside:(x,y,d,n)=>{
    const g=Math.exp(-(((x-256)/190)**2+((y-215)/170)**2)),b=mix(mix(H('#1a162c'),H('#2a2044'),.5+n*.9),D,.34),vg=ss(70,0,d);
    let k=mix(b,c,g*(.42+n*.35));if(o.rays){const a=Math.atan2(y-215,x-256),q=noise(a*5+31,1.5)*.5+.5*(Math.sin(a*14)*.5+.5),r=Math.hypot(x-256,y-215);k=mix(k,H('#ffd860'),ss(.52,.6,q+n*.12)*.36*ss(480,60,r))}
    return mix(k,D,vg*.75)}});return L}
RAR.forEach((r,i)=>art('card_'+i,()=>{const D=H(r.d),R=[D,H(r.c),H(r.l)],L=card(R,D,{c:r.c,seed:11+i,rays:i==3});
  strokes(L,[r.c,r.d,'#120f20'],26,.11,40+i,inC());
  // corner leaves grow with rarity
  for(const[sx,sy]of[[1,1],[-1,1],[1,-1],[-1,-1]]){const m=M(sx>0?0:512,sy>0?0:768,0,sx,sy);
    if(i>0){part(L,'M40 150Q46 74 92 44Q84 98 40 150Z',R,{m,round:9,line:5});part(L,'M150 40Q74 46 44 92Q98 84 150 40Z',R,{m,round:9,line:5})}
    if(i>1){part(L,'M38 216Q36 164 62 138Q66 180 38 216Z',R,{m,round:7,line:5});part(L,'M216 38Q164 36 138 62Q180 66 216 38Z',R,{m,round:7,line:5})}
    part(L,i>0?'M22 58L58 22L84 48L48 84Z':'M26 64L64 26L82 44L44 82Z',R,{m,round:10,line:6})}
  const n=i+1;for(let k=0;k<n;k++)part(L,'M-15 0L0 -20L15 0L0 20Z',R,{m:M(256+(k-(n-1)/2)*42,734,0,1.05),line:6,round:7,amb:.12});
  if(i>1){part(L,'M176 34Q230 40 256 8Q282 40 336 34Q300 72 256 66Q212 72 176 34Z',R,{round:10,line:6});part(L,'M256 22L272 42L256 62L240 42Z',i==3?C.red:C.cyan,{round:7,line:4})}
  return done(L)}));
art('card_skill',()=>{const R=[H('#5c1430'),H('#a32a45'),H('#ea6a6a')],L=card(R,H('#4a1230'),{c:'#c23a4c',seed:21});strokes(L,['#a32a45','#5c1430','#120f20'],26,.12,60,inC());const x=L.ctx;
  // courier tape on two corners, bolt seal on top
  for(const a of[0,180]){x.save();const m=M(256,384,a).translate(-256,-384);const t='M-6 128L128 -6L196 -6L-6 196Z',p=new Path2D();const mm=m.translate(17,17);p.addPath(path('M0 122L122 0L186 0L0 186Z'),mm);part(L,p,C.yel,{round:14,line:7,ang:-.78});x.clip(p);x.fillStyle='#1b1a24';for(let k=-1;k<6;k++){const q=new Path2D();q.addPath(path(`M${k*44} ${186-k*44}l24 -24l-20 -66l-24 24Z`),mm);x.fill(q)}x.restore()}
  part(L,ell(256,40,33),C.yel,{round:12,line:7});part(L,boltP,C.wine,{m:M(224,8,0,.25),round:6,line:3,rim:0});for(const k of[-1,0,1])part(L,'M-13 -12L5 -12L17 0L5 12L-13 12L-3 0Z',C.yel,{m:M(256+k*38,734,0,1.15),line:6,round:7});return done(L)});

const hx=(n,w,on)=>art(n,()=>{const big=w>300,L=frame(w,w,{sd:sdHex(w,on?15:9),R:on?[H('#c8641c'),H('#f8bc28'),H('#fff3b0')]:[H('#3c2e62'),H('#5f4c90'),H('#9482c4')],ink:7,rim:big?17:12,ink2:4,rough:5,seed:big?6:5,glow:on&&{c:H('#ffc93a'),r:15,a:.85},
  inside:(x,y,d,n)=>{const g=Math.exp(-(((x-w/2)/(w*.27))**2+((y-w/2)/(w*.27))**2));return on?mix(mix(H('#6e3420'),H('#8c4a22'),.5+n),H('#ffb52e'),g*(.7+n*.4)):mix(mix(H('#1d1733'),H('#2b2148'),.5+n),H('#43346c'),g*.8)}});
  if(big)for(const a of[30,90,150,210,270,330])part(L,'M-15 0L0 -15L15 0L0 15Z',on?C.yel:[H('#4a3a78'),H('#7a66ac'),H('#b4a4e0')],{m:M(w/2,w/2,a).translate(0,-(w/2-(on?15:9)-16)),line:5,round:7});return done(L)});
hx('hex',256,0);hx('hex_on',256,1);hx('hex_big',320,0);hx('hex_big_on',320,1);

const white=(n,w,h,f)=>art(n,()=>{const L=layer(w,h);shade(L,(x,y)=>[255,255,255,Math.max(0,Math.min(1,f(x,y)))]);return down(L.cv)});
white('circle_soft',256,256,(x,y)=>{const r=Math.max(0,1-Math.hypot(x-128,y-128)/126);return r*r*(3-2*r)});
white('dot',64,64,(x,y)=>ss(0,1.5,29-Math.hypot(x-32,y-32)));
white('ring_white',256,256,(x,y)=>{const a=Math.atan2(y-128,x-128),r=Math.hypot(x-128,y-128),w=9+3*noise(a*2+9,3);return ss(0,1.5,w-Math.abs(r-108-3*(noise(Math.cos(a)*3+9,Math.sin(a)*3+9)-.5)))*(.82+.18*noise(r/2,Math.cos(a)*4+20))});
art('brush_line',()=>{const L=layer(512,64);brush(L.ctx,[[10,35],[256,27],[502,32]],40,'#fff',1,4,.16);brush(L.ctx,[[14,33],[250,30],[470,32]],26,'#fff',1,9,.08);return down(L.cv)});
art('vignette_hurt',()=>{const L=layer(1024,576);shade(L,(x,y)=>{const u=Math.abs(x/512-1),v=Math.abs(y/288-1),e=Math.pow(u**5+v**5,.2),n=bn(x,y,-.45,120,13,3)-.5,k=e+n*.34,c=mix(mix(H('#f0553a'),H('#c01f38'),ss(.7,.92,k)),H('#5c1030'),ss(.95,1.15,k));return[...c,ss(.62,1.08,k)*.88*ss(.5,.72,e)]});
  const x=L.ctx,q=rng(5);for(let i=0;i<90;i++){const t=q()*4|0,a=q(),X=t==0?q()*60:t==1?1024-q()*60:a*1024,Y=t==2?q()*36:t==3?576-q()*36:a*576,len=60+q()*90;brush(x,[[X-len,Y+len*.45],[X,Y-4],[X+len,Y-len*.45]],16+q()*22,['#7a1230','#c01f38','#e2452b'][q()*3|0],.35,i+1,.5)}return done(L,3)});
// Ice that grows from the edges of the screen: every splinter of a broken grid has its own direction, more or less towards the middle.
art('vignette_frost',()=>{const L=layer(1024,576),cell=54,h=(a,b)=>noise(a*7.31+3.7,b*5.17+9.1);shade(L,(x,y)=>{const u=Math.abs(x/512-1),v=Math.abs(y/288-1),e=Math.pow(u**4+v**4,.25);if(e<.45)return[255,255,255,0];
  const X=Math.floor(x/cell),Y=Math.floor(y/cell);let d1=1e9,d2=1e9,cx=0,cy=0;for(let j=-1;j<2;j++)for(let i=-1;i<2;i++){const px=(X+i+h(X+i,Y+j))*cell,py=(Y+j+h(Y+j+40,X+i))*cell,d=Math.hypot(x-px,y-py);if(d<d1){d2=d1;d1=d;cx=px;cy=py}else if(d<d2)d2=d}
  const an=Math.atan2(288-cy,512-cx)+(h(cx,cy)-.5)*1.6,n=bn(x,y,an,90,7,h(cy,cx)*9|0)-.5,rim=1-ss(0,3.5,d2-d1),k=e+n*.5+(h(cx+5,cy)-.5)*.12,a=ss(.78,1.1,k)*.9*ss(.5,.74,e);
  let c=mix(H('#f4fbff'),H('#a9d2f4'),ss(.8,1,k+n*.3));c=mix(c,H('#5f86cc'),ss(1,1.3,k)*.75);c=mix(c,H('#ffffff'),rim*.6);return[...c,Math.min(1,a+rim*.35*ss(.84,1.05,k))]});return done(L,2)});
art('splash',()=>{const L=layer(512,512),x=L.ctx,r=rng(23);x.fillStyle='#fff';const p=[];const N=26;for(let i=0;i<N;i++){const a=i/N*Math.PI*2+(r()-.5)*.12,R=i%2?95+r()*25:135+r()*95;p.push([a,R])}
  x.beginPath();for(let i=0;i<N;i++){const[a,R]=p[i],[b,Q]=p[(i+1)%N],P=(t,s)=>[256+Math.cos(t)*s,256+Math.sin(t)*s];if(!i)x.moveTo(...P(a,R));const w=(b-a);x.bezierCurveTo(...P(a+w*.12,R*(i%2?1:.72)),...P(b-w*.12,Q*(i%2?.72:1)),...P(b,Q))}x.fill();
  for(let i=0;i<N;i+=2){const[a,R]=p[i];x.beginPath();x.arc(256+Math.cos(a)*(R-4),256+Math.sin(a)*(R-4),5+r()*9,0,7);x.fill();if(r()<.75){const q=Math.min(238,R+16+r()*34);x.beginPath();x.ellipse(256+Math.cos(a)*q,256+Math.sin(a)*q,5+r()*8,3+r()*5,a,0,7);x.fill()}}
  wobble(L.cv,3,5);return down(L.cv)});
