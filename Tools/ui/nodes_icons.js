// Skill-tree nodes (l* storm, f* fire, m* moon, x* mixes) + coin, shop markers, lock, wheel. Load after paint.js and icons.js.
(()=>{
C.fire=[hex('#b02a20'),hex('#ff7a1e'),hex('#ffc04a')];C.night=[hex('#241646'),hex('#4a2f86'),hex('#7a5ac0')];
const P=(L,d,R,o={})=>part(L,d,R,{round:12,...o});
const flameP='M0 -100C10 -60 68 -34 68 26C68 72 38 100 0 100C-40 100 -68 72 -68 28C-68 -4 -50 -24 -36 -44C-32 -24 -24 -14 -12 -10C-28 -52 -8 -76 0 -100Z';
const flame=(L,x,y,s=1,rot=0,R=C.fire,core=C.yel)=>{const m=M(x,y,rot,s);P(L,flameP,R,{m,round:18*s+3});if(core)P(L,flameP,core,{m:M(x,y,rot,s).translate(0,42).scale(.5),line:0,round:8})};
const bolt=(L,x,y,s=1,rot=0,R=C.yel,line=6)=>P(L,boltP,R,{m:M(x,y,rot,s).translate(-128,-128),line,round:14*s+3});
const moonP='M14 -100A100 100 0 1 0 98 44A78 78 0 0 1 14 -100Z';
const moon=(L,x,y,s=1,rot=0,R=C.moon)=>P(L,moonP,R,{m:M(x,y,rot,s),round:20*s+3});
const orb=(L,x,y,r,R,o={})=>P(L,ell(x,y,r),R,{round:r*.45,...o});
const zap=(L,d,w=14,R=C.cyan)=>P(L,d,R,{stroke:w,round:6,line:5,rim:0,amb:.15});
const head=(L,x,y,s,R=C.zom)=>skull(L,R,M(x,y,0,s).translate(-128,-128));
const tri=(L,x,y,rot,R,s=1)=>P(L,'M-28 20L0 -26L28 20Z',R,{m:M(x,y,rot,s),round:8});
const polar=(a,r,cx=128,cy=128)=>[cx+Math.cos(a*Math.PI/180)*r,cy+Math.sin(a*Math.PI/180)*r];
const cloud='M58 146Q18 142 22 106Q28 76 60 78Q70 28 118 28Q160 28 172 66Q230 60 234 106Q234 146 196 146Z';
const serp=(L,x,y,s,rot,R=C.moon)=>P(L,arc(0,0,100,-200,20,62,.7),R,{m:M(x,y,rot,s),round:14});
const shield=(L,R)=>P(L,'M128 20Q170 48 220 48Q226 176 128 238Q30 176 36 48Q86 48 128 20Z',R,{round:18});
const icon2=(n,f)=>icon('node_'+n,f);

// storm
icon2('l1',L=>{bolt(L,108,136,.95,8);spark(L,196,70,52,C.cyan,6);spark(L,200,190,30,C.cyan,5)});
icon2('l2',L=>{zap(L,'M36 196L78 120L112 160L150 74L180 124L222 52',20);for(const[x,y]of[[36,204],[112,164],[182,128],[222,50]])orb(L,x,y,24,C.yel)});
icon2('l3',L=>{head(L,128,160,.82);for(const[x,y,s,r]of[[52,70,.34,-40],[128,42,.4,0],[204,70,.34,40]])bolt(L,x,y,s,r)});
icon2('l8',L=>{for(const y of[64,128,192])zap(L,`M16 ${y}L${y==128?92:74} ${y}`,18);for(const x of[0,66])P(L,`M${96+x} 52L${136+x} 52L${192+x} 128L${136+x} 204L${96+x} 204L${146+x} 128Z`,C.yel)});
icon2('l7',L=>{P(L,box(98,22,60,30,6),C.steel);P(L,box(62,46,132,190,20),C.cyan,{round:22,ang:1.5});bolt(L,128,142,.66)});
icon2('l10',L=>{head(L,62,178,.52);head(L,194,178,.52);zap(L,'M58 118L52 54L106 92L128 30',18,C.yel);zap(L,'M198 118L204 54L150 92L128 30',18);spark(L,128,150,44,C.yel,7)});
icon2('l6',L=>{P(L,poly([116,92],[140,92],[158,232],[98,232]),C.steel);P(L,box(66,218,124,26,8),C.dark);orb(L,128,92,26,C.gold);P(L,poly([121,70],[128,16],[135,70]),C.gold,{round:4});bolt(L,54,68,.55,-22);bolt(L,204,68,.55,-22,C.cyan)});
icon2('l4',L=>{for(const y of[78,128,178])zap(L,`M18 ${y}L${y==128?70:92} ${y}`,15);P(L,'M92 40L244 128L92 216L128 146L76 150L122 128L76 106L128 110Z',C.cyan,{round:16});bolt(L,164,128,.55,62)});
icon2('l9',L=>{orb(L,128,128,74,C.cyan,{amb:.12});orb(L,120,118,32,C.cream,{line:0,amb:.3});for(let a=-70;a<290;a+=72){const[x,y]=polar(a,70),[u,v]=polar(a+22,96),[p,q]=polar(a+4,120);zap(L,`M${x} ${y}L${u} ${v}L${p} ${q}`,13,C.yel)}});
icon2('l5',L=>{bolt(L,72,186,.52,10);bolt(L,184,186,.52,10);bolt(L,128,196,.6,10,C.cyan);P(L,cloud,C.blue,{m:M(0,-8),round:26})});
icon2('l11',L=>{for(const[a,R]of[[62,C.cyan],[118,C.cyan],[34,C.yel],[146,C.yel],[90,C.yel]]){const[x,y]=polar(a,a==90?128:122,128,58);bolt(L,x,y,a==90?.72:.56,a-90+(a<90?-18:a>90?-30:-26),R)}P(L,ell(128,58,58),C.blue,{round:20});P(L,'M84 44L122 60L116 76L90 68ZM172 44L134 60L140 76L166 68Z',C.cream,{line:5,round:4})});

// fire
icon2('f1',L=>{const m=M(112,162,40,1.12);P(L,'M-8 42C-70 10 -30 -30 -56 -76C-26 -66 -24 -48 -18 -40C-30 -110 10 -130 24 -178C24 -140 62 -120 46 -76C58 -82 62 -96 64 -108C84 -60 70 14 14 42Z',C.fire,{m,round:16});katana(L,m)});
icon2('f2',L=>{flame(L,128,128,1.2);for(const x of[36,220])P(L,poly([x,150],[x+24,190],[x+10,190],[x+10,232],[x-10,232],[x-10,190],[x-24,190]),C.yel,{m:M(0,424,0,1,-1),round:6})});
icon2('f3',L=>{flame(L,128,88,.8);flame(L,52,188,.52,-14);flame(L,204,188,.52,14);tri(L,82,126,218,C.yel,.8);tri(L,174,126,142,C.yel,.8)});
icon2('f4',L=>{flame(L,48,188,.4,-28);flame(L,102,164,.6,-24);flame(L,180,116,1,-18);P(L,'M20 232Q120 236 236 176L236 204Q130 252 20 248Z',C.red,{round:7})});
icon2('f8',L=>{head(L,128,104,.82,C.zom);flame(L,42,82,.38,-20);flame(L,214,82,.38,20);P(L,'M94 164L162 164L162 196L192 196L128 248L64 196L94 196Z',C.cyan)});
icon2('f10',L=>{P(L,'M40 108Q128 62 218 108L134 240Q128 246 122 240Z',C.yel,{round:20});for(const[x,y,r]of[[100,138,20],[154,142,21],[126,188,18]])orb(L,x,y,r,C.red,{line:4});P(L,'M32 118Q22 92 44 82Q128 40 214 82Q234 92 224 116Q212 128 198 116Q128 78 58 116Q44 128 32 118Z',C.box);for(const x of[78,128,178])flame(L,x,x==128?30:42,x==128?.34:.27)});
icon2('f5',L=>{for(let a=0;a<360;a+=45){const R=a%90?C.yel:C.fire,[x,y]=polar(a,52),[u,v]=polar(a,100),[p,q]=polar(a,122);zap(L,`M${x} ${y}L${u} ${v}`,15,R);orb(L,p,q,13,a%90?C.red:C.yel,{line:5})}spark(L,128,128,42,C.cream,6)});
icon2('f7',L=>{P(L,heartP,C.blood,{round:26});flame(L,128,126,.66)});
icon2('f6',L=>{P(L,'M10 214C46 206 60 172 70 118C90 150 92 164 100 168C92 100 130 66 186 40C170 76 178 98 196 112C206 100 206 92 210 82C252 130 254 196 196 222Q120 246 10 214Z',C.fire,{round:22});P(L,'M84 208C128 194 132 150 170 122C168 160 214 160 194 198Q160 222 84 208Z',C.yel,{line:0,round:14})});
icon2('f9',L=>{P(L,ell(128,128,86)+ell(128,128,54),C.fire,{rule:'evenodd'});for(let a=0;a<360;a+=45){const[x,y]=polar(a-90,98);flame(L,x,y,.3,a,C.fire,null)}P(L,ell(128,128,74)+ell(128,128,64),C.yel,{rule:'evenodd',line:0,round:4});flame(L,128,128,.36,0,C.yel,null)});
icon2('f11',L=>{for(const s of[1,-1])P(L,'M14 40C50 34 80 0 82 -92C96 -74 100 -60 96 -44C108 -56 116 -70 116 -84C136 -40 128 0 108 14C116 16 124 14 130 8C118 62 66 80 14 80Z',C.fire,{m:M(128,116,0,s,1),round:14});
  P(L,'M108 104Q128 84 148 104L152 170L176 236L144 208L128 244L112 208L80 236L104 170Z',C.yel);orb(L,128,82,30,C.yel);P(L,'M118 58Q120 30 144 14Q136 40 152 54Z',C.red,{round:6});tri(L,128,102,180,C.red,.42);for(const x of[116,140])orb(L,x,76,5,C.dark,{line:0})});

// moon
const inward=(L,r,angs,R,s=1)=>{for(const a of angs){const[x,y]=polar(a,r);tri(L,x,y,a-90,R,s)}};
icon2('m1',L=>{orb(L,128,128,40,C.moon);inward(L,88,[-90,30,150],C.vio,1.5);for(const a of[-30,90,210]){const[x,y]=polar(a,92);orb(L,x,y,20,C.vio)}});
icon2('m2',L=>{P(L,'M16 214C20 130 70 58 148 54C208 52 240 96 226 138C214 170 172 170 164 142C190 148 196 108 160 108C116 110 110 180 176 188Q214 190 240 170Q224 232 150 234Z',C.vio,{round:20});orb(L,58,62,30,C.moon);hl(L,[50,160],[70,92],[146,76],11,'#fffbe8')});
icon2('m3',L=>{serp(L,128,112,1.05,0);zap(L,'M212 150Q196 232 100 214',15,C.vio);tri(L,88,208,-80,C.vio,1.15)});
icon2('m4',L=>{P(L,'M214 24C134 30 62 90 44 200L30 236L56 230L76 188C110 196 150 182 160 160L130 158C160 150 190 134 198 112L170 112C204 94 222 62 214 24Z',C.cream,{round:18});zap(L,'M40 224Q100 122 196 42',9,C.vio)});
icon2('m8',L=>{head(L,128,96,.8);for(const[x,h]of[[76,34],[128,52],[180,34]])zap(L,`M${x} ${236}L${x} ${236-h}`,14,C.vio);P(L,ell(128,188,86,18)+ell(128,188,64,8),C.moon,{rule:'evenodd',round:5})});
icon2('m10',L=>{const m=M(112,148,45,.95);P(L,'M-94 -92L-94 6A94 94 0 0 0 94 6L94 -92L42 -92L42 6A42 42 0 0 1 -42 6L-42 -92Z',C.vio,{m,round:18});for(const x of[-94,42])P(L,box(x,-96,52,44),C.cream,{m});orb(L,206,50,30,C.gold);P(L,'M196 112L214 128L204 156L184 132Z',C.cyan,{round:5})});
icon2('m7',L=>{serp(L,82,100,.82,-55);serp(L,176,158,.82,125,C.vio)});
icon2('m9',L=>{shield(L,C.vio);moon(L,124,120,.62)});
icon2('m6',L=>{const fig=(x,R,o)=>{orb(L,x,66,36,R,o);P(L,`M${x-30} 108L${x+30} 108L${x+40} 176L${x+24} 236L${x+4} 236L${x} 190L${x-4} 236L${x-24} 236L${x-40} 176Z`,R,o);P(L,'M-8 40L-12 -60L14 -92L12 40Z',o.blade,{m:M(x+44,132,30),line:5,round:6})};fig(160,C.vio,{blade:C.vio,rim:1});fig(84,C.cream,{blade:C.moon})});
icon2('m5',L=>{P(L,'M64 38L192 38Q196 96 146 128Q196 160 192 218L64 218Q60 160 110 128Q60 96 64 38Z',C.cream,{round:20});P(L,'M88 76L168 76Q158 98 128 114Q98 98 88 76Z',C.vio,{line:3});P(L,'M80 210Q92 168 128 164Q164 168 176 210Z',C.vio,{line:3});for(const y of[20,212])P(L,box(44,y,168,26,8),C.vio)});
icon2('m11',L=>{for(let a=0;a<360;a+=30){const[x,y]=polar(a,100);P(L,'M-14 8L0 -26L14 8Z',C.moon,{m:M(x,y,a+90,1,a%60?.7:1.15),round:5})}orb(L,128,128,80,C.moon);orb(L,140,118,68,C.night,{rim:.6})});

// mixes
icon2('x1',L=>{flame(L,128,128,1.22,0,C.fire,null);P(L,flameP,C.cyan,{m:M(128,170,0,.62),line:4});bolt(L,128,150,.74,6,C.yel,7)});
icon2('x2',L=>{flame(L,66,74,.5,-50);flame(L,42,140,.36,-70);P(L,arc(0,0,100,-110,110,68,.7),C.fire,{m:M(130,140,0,1.16),round:16});serp(L,150,138,.9,90,C.moon);flame(L,86,196,.42,-30)});
icon2('x3',L=>{P(L,ell(128,128,104,44),C.vio,{m:M(128,128,-24).translate(-128,-128),round:14});orb(L,128,128,62,C.moon);orb(L,128,128,46,C.dark,{amb:-.25,rim:0});P(L,'M28 150Q60 196 228 92Q214 136 128 172Q48 198 28 150Z',C.vio,{round:8});bolt(L,56,58,.5,-35,C.cyan);bolt(L,204,200,.5,-35,C.cyan)});

// ui
icon('icon_coin',L=>{orb(L,128,128,108,C.gold,{round:22});P(L,ell(128,128,82),C.yel,{line:4,round:18});P(L,moonP,C.cream,{m:M(122,130,-8,.56),line:6,round:10});hl(L,[36,118],[50,52],[116,34],10)});
const marker=(n,R,f)=>icon('icon_shop_'+n,L=>{orb(L,128,128,114,R,{round:16});P(L,ell(128,128,90),C.night,{line:5,rim:0,amb:-.08});f(L)});
marker('bolt',C.cyan,L=>bolt(L,128,128,.77,0,C.yel,7));
marker('flame',C.fire,L=>flame(L,128,128,.72));
marker('moon',C.vio,L=>moon(L,130,128,.68,-10));
icon('icon_lock',L=>{P(L,'M72 130L72 90A56 56 0 0 1 184 90L184 130',C.steel,{stroke:28,round:9,line:7});P(L,box(46,112,164,122,24),C.gold,{round:22});orb(L,128,160,20,C.dark,{line:0});P(L,poly([118,166],[138,166],[146,208],[110,208]),C.dark,{line:0,round:4});hl(L,[62,180],[60,136],[92,126],9)});
icon('icon_wheel',L=>{P(L,poly([128,108],[190,244],[164,244],[128,160],[92,244],[66,244]),C.steel,{round:8});for(let a=0;a<360;a+=45){const[x,y]=polar(a,82,128,112);zap(L,`M128 112L${x} ${y}`,7,C.cream)}P(L,ell(128,112,88)+ell(128,112,72),C.vio,{rule:'evenodd',round:6});for(let a=0;a<360;a+=45){const[x,y]=polar(a,84,128,112);P(L,box(x-18,y-12,36,32,11),[C.red,C.yel,C.cyan,C.moon][a/45%4],{round:8,line:5})}orb(L,128,112,20,C.gold)});

// delivery rewards: ink + gold ring + ink
const reward=(n,f)=>art('reward_'+n,()=>{const L=layer(256,256,70);f(L);const N=fit(L,256,17);kuwahara(N.cv,3);const c=outlined(outlined(outlined(N.cv,6),5,'#ffd45a'),3.5);wobble(c,1.3,SEED%31);return down(c)});
const wave=(L,x,y,r,a0,a1,R,w=14)=>zap(L,`M${x+r*Math.cos(a0*Math.PI/180)} ${y+r*Math.sin(a0*Math.PI/180)}A${r} ${r} 0 0 1 ${x+r*Math.cos(a1*Math.PI/180)} ${y+r*Math.sin(a1*Math.PI/180)}`,w,R);
const parcel=(L,m=M())=>{P(L,'M48 96L208 92L212 216L52 220Z',C.box,{m,round:22});P(L,'M114 94L144 93L148 218L118 219Z',C.red,{m,line:4,round:8})};
reward('turbo',L=>{flame(L,92,150,1.02,-132);katana(L,M(132,128,45,1.08));for(const[x,y]of[[176,180],[200,154]])zap(L,`M${x} ${y}l26 26`,13,C.yel)});
reward('helpers',L=>{P(L,box(76,52,104,168,30),C.cream,{round:22});orb(L,128,112,32,C.gold);orb(L,128,112,15,C.red,{line:4});P(L,box(104,168,48,16,8),C.dark,{line:3});for(const r of[78,112]){wave(L,128,126,r,148,212,C.cyan);wave(L,128,126,r,-32,32,C.cyan)}});
reward('giant',L=>{katana(L,M(96,166,32,1.38));head(L,188,188,.5,C.cream)});
reward('glass',L=>{orb(L,128,112,94,C.cyan,{amb:.1});katana(L,M(132,112,35,.66));L.ctx.strokeStyle=INK;L.ctx.lineWidth=7;L.ctx.stroke(path('M70 42L96 76L76 96L108 126M96 76L124 66M196 150L166 160L176 190'));P(L,'M62 232L84 188Q128 212 172 188L194 232Z',C.vio);hl(L,[52,104],[60,50],[114,34],12)});
reward('thermos',L=>{wave(L,60,56,30,-60,60,C.cream,12);wave(L,104,44,30,-60,60,C.cream,12);P(L,box(64,92,104,142,22),C.teal,{round:26,ang:1.5});P(L,box(76,62,80,36,10),C.steel);P(L,'M168 122Q214 120 210 160Q208 196 168 196',C.steel,{stroke:18,round:8,line:6});P(L,heartP,C.red,{m:M(116,164,0,.38).translate(-128,-128),line:6})});
reward('airmail',L=>{for(const x of[30,96,160,226])zap(L,`M${x} 104L128 182`,6,C.cream);P(L,'M18 108Q22 18 128 16Q234 18 238 108Q210 86 184 108Q156 86 128 108Q100 86 72 108Q46 86 18 108Z',C.red,{round:20});P(L,'M92 24Q72 58 72 108Q100 86 128 108Q156 86 184 108Q184 58 164 24Q128 10 92 24Z',C.cream,{line:4});parcel(L,M(64,128,0,.5))});
reward('skates',L=>{P(L,'M92 44L162 44L164 122Q224 130 226 176L92 180Z',C.red,{round:18});P(L,box(86,176,146,20,6),C.steel);for(const x of[112,204]){orb(L,x,214,26,C.yel);orb(L,x,214,9,C.dark,{line:0})}P(L,'M108 118C60 138 26 118 14 90L40 96L20 64L50 74L36 36C76 46 104 76 108 118Z',C.cream,{round:10})});
reward('freeze',L=>{zap(L,'M84 86Q84 30 128 30Q172 30 172 86',16,C.dark);P(L,box(36,76,184,156,26),C.blue,{round:26});P(L,box(30,64,196,40,14),C.cyan);for(const a of[0,60,120]){const m=M(128,166,a);for(const d of['M0 -50L0 50','M-14 -46L0 -32L14 -46','M-14 46L0 32L14 46']){const q=new Path2D();q.addPath(path(d),m);zap(L,q,9,C.cream)}}});
reward('gold',L=>{P(L,box(38,22,180,212,22),C.night,{round:20});for(const[x,y,r]of[[84,72,32],[172,72,32],[128,128,40],[84,186,32],[172,186,32]])P(L,star(x,y,5,r,r*.48),C.yel,{line:4,round:8})});
reward('tips',L=>{P(L,'M72 62L184 62Q184 82 208 100L208 212Q208 236 180 236L76 236Q48 236 48 212L48 100Q72 82 72 62Z',C.cyan,{round:30,amb:.15});P(L,box(62,28,132,36,10),C.red);for(const[x,y,r]of[[92,196,34],[164,198,34],[128,154,36]]){orb(L,x,y,r,C.gold,{line:5});moon(L,x,y,r/170,-8,C.cream)}hl(L,[66,150],[62,112],[86,94],10)});

// card icons
icon('icon_disco',L=>{for(let a=0;a<360;a+=45){const[x,y]=polar(a+22,108,128,140);P(L,'M-10 20L0 -22L10 20Z',[hex('#a3206c'),hex('#ff4fa8'),hex('#ffc0e0')],{m:M(x,y,a+112),round:6,line:5})}P(L,box(120,20,16,40,4),C.dark);orb(L,128,140,74,C.steel);const x=L.ctx;x.save();x.clip(path(ell(128,140,70)));x.strokeStyle='#5b6596';x.lineWidth=6;for(const d of[-40,0,40]){x.stroke(path(`M50 ${140+d}L206 ${140+d}`));x.stroke(path(ell(128,140,Math.abs(d)+18,76)))}x.restore();hl(L,[72,128],[82,90],[116,76],11,'#fff')});
icon('icon_siren',L=>{P(L,'M68 190L68 130A60 62 0 0 1 128 68L128 190Z',C.red,{round:20});P(L,'M188 190L188 130A60 62 0 0 0 128 68L128 190Z',C.blue,{round:20});P(L,box(46,186,164,40,12),C.dark);zap(L,'M56 88L24 62',15,C.red);zap(L,'M38 140L10 136',15,C.red);zap(L,'M200 88L232 62',15);zap(L,'M218 140L246 136',15);zap(L,'M128 42L128 20',15,C.yel);hl(L,[86,160],[84,108],[112,90],10)});
icon('icon_snack',L=>{P(L,'M36 130L220 130L232 174L24 174Z',C.box);P(L,box(24,170,208,58,10),C.cream,{round:16});for(const x of[88,128,168])orb(L,x,200,13,C.red,{line:3});P(L,box(120,66,16,66,4),C.dark);P(L,ell(72,62,54,18)+'',C.cyan,{round:10});P(L,ell(184,62,54,18),C.cyan,{round:10});orb(L,128,62,18,C.yel)});
icon('icon_leech',L=>{const m=M(96,130,24);P(L,box(-34,18,68,96,10),C.dark,{m,round:14});P(L,box(-29,-18,58,40,5),C.gold,{m});P(L,'M-23 -16L-23 -70Q-6 -104 23 -104L23 -16Z',C.blood,{m,round:14});P(L,'M164 46Q196 56 224 46Q218 96 192 122Q190 80 164 46Z',C.cream,{round:8});P(L,heartP,C.red,{m:M(188,180,0,.42).translate(-128,-128),line:6});tri(L,188,132,0,C.red,.55)});
icon('icon_purse',L=>{for(const[x,y]of[[82,66],[178,70],[130,46]])orb(L,x,y,34,C.gold,{line:5});P(L,'M54 100L202 100Q244 160 222 208Q204 236 128 236Q52 236 34 208Q12 160 54 100Z',C.wine,{round:30});P(L,box(46,86,164,28,12),C.gold);orb(L,128,82,14,C.yel);moon(L,128,172,.34,-8,C.cream)});
icon('icon_reach',L=>{katana(L,M(166,100,45,.88));zap(L,'M70 222L214 222',16,C.yel);zap(L,'M34 186L34 222',1,C.yel);tri(L,44,222,-90,C.yel,1.3);tri(L,228,222,90,C.yel,1.3)});
icon('icon_door',L=>{P(L,box(54,30,148,196,6),C.moon,{round:30,amb:.3,rim:0});P(L,'M76 226L180 226L226 250L30 250Z',C.moon,{line:4,amb:.2,rim:0});for(const s of[1,-1]){const m=M(128,128,0,s,1);P(L,'M-104 -116L-72 -84L-72 90L-104 124Z',C.box,{m,round:10});orb(L,128-s*82,136,8,C.gold,{line:4})}spark(L,128,120,42,C.yel,5);spark(L,150,180,20,C.yel,4)});
icon('icon_parcel_mark',L=>{parcel(L,M(-14,10));orb(L,190,72,56,C.red);P(L,'M178 40L202 40L196 82L184 82Z',C.cream,{line:4,round:6});orb(L,190,99,11,C.cream,{line:4})});
})();
