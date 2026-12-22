const icon=(n,f,o)=>art(n,()=>{const L=layer(256,256,70);f(L);return finish(fit(L,256,11),{ink:7.5,...o})});
// katana, local space: tip at (24,-156), pommel at (0,96)
function katana(L,m,bl=C.steel,hilt=true){
  part(L,'M-12 34C-17 -40 -10 -100 24 -156C30 -100 20 -30 13 34Z',bl,{m,round:9,ang:1.4,amb:.04,rim:.3});
  hl(L,[-4,22],[-9,-60],[17,-128],5,'#ffffff',.95,m);
  if(!hilt)return;
  part(L,box(-8,44,17,54,5),C.yel,{m,round:7});
  L.ctx.save();L.ctx.strokeStyle=INK;L.ctx.lineWidth=3.5;const p=new Path2D();p.addPath(path('M-8 50L9 62M9 50L-8 62M-8 66L9 78M9 66L-8 78M-8 82L9 94M9 82L-8 94'),m);L.ctx.stroke(p);L.ctx.restore();
  part(L,box(-24,32,48,13,6),C.gold,{m,round:6})}
function skull(L,R,m=M(),eye='#14121f',glow){
  part(L,'M128 34C66 34 36 74 38 118C39 146 52 158 66 166L68 204Q70 214 82 214L174 214Q186 214 188 204L190 166C204 158 217 146 218 118C220 74 190 34 128 34Z',R,{m,round:26});
  const x=L.ctx,f=(d,c)=>{const p=new Path2D();p.addPath(path(d),m);x.fillStyle=c;x.fill(p)};
  f('M60 118Q64 92 92 96Q118 102 114 128Q108 152 84 150Q60 146 60 118Z',INK);f('M196 118Q192 92 164 96Q138 102 142 128Q148 152 172 150Q196 146 196 118Z',INK);
  if(glow){f(ell(90,126,13,12),glow);f(ell(166,126,13,12),glow)}
  f('M128 150L142 174L114 174Z',INK);
  for(const X of[94,116,138,160])f(box(X-1,188,5,28,2),INK);
  hl(L,[58,92],[72,58],[112,48],11,'#fffdf4',.9,m)}
const spark=(L,x,y,R=34,c=C.moon,line=4)=>part(L,star(x,y,4,R,R*.26),c,{line,round:5,rim:0,amb:.25});
const boltP='M150 20L62 140L116 140L92 236L196 104L138 104L172 20Z';
const heartP='M128 220C44 156 24 118 34 80C48 38 102 36 128 80C154 36 208 38 222 80C232 118 212 156 128 220Z';
const shoe=(L,m)=>{part(L,'M34 74Q58 90 84 70L98 66Q124 122 184 134Q226 142 228 172L228 186L32 186Q24 130 34 74Z',C.wine,{m,round:18});
  part(L,'M34 122Q56 116 78 132Q92 152 86 184L32 184Z',C.dark,{m,line:4});
  part(L,'M26 178L232 176Q234 206 212 208L44 208Q24 206 26 178Z',C.cream,{m,line:5,round:8});
  for(const[a,b]of[[112,92],[130,108],[150,120]])hl(L,[a-10,b+22],[a,b+8],[a+14,b-2],9,'#ffd45a',1,m);
  hl(L,[176,146],[204,146],[216,162],7,'#ff9a90',.9,m)};
const wind=(L,d,w=13,c=C.teal)=>part(L,d,c,{stroke:w,round:6,line:5,rim:0,amb:.1});

icon('icon_heart',L=>{part(L,heartP,C.red,{round:26});hl(L,[56,112],[52,74],[84,66],15)});
icon('icon_cup',L=>{wind(L,'M104 52Q92 38 106 22',11,C.cream);wind(L,'M148 52Q136 38 150 22',11,C.cream);
  part(L,'M64 84L192 84L176 224Q174 232 166 232L90 232Q82 232 80 224Z',C.cream,{round:20});part(L,'M68 118L188 118L180 184L76 184Z',C.yel,{round:14,line:4});
  part(L,'M52 66Q54 56 66 56L190 56Q202 56 204 66L206 90L50 90Z',C.dark,{round:10});L.ctx.fillStyle=INK;L.ctx.fill(path('M136 126L110 156L128 156L120 178L148 146L131 146Z'));hl(L,[64,70],[100,64],[140,66],6,'#aab2e0',.9);hl(L,[82,126],[84,150],[88,176],8)});
icon('icon_shield',L=>{part(L,'M128 22Q170 48 218 48Q224 176 128 234Q32 176 38 48Q86 48 128 22Z',C.steel,{round:14});part(L,'M128 46Q164 66 198 68Q198 164 128 208Q58 164 58 68Q92 66 128 46Z',C.blue,{round:22,line:4});
  part(L,'M72 118L128 82L184 118L184 150L128 114L72 150Z',C.yel,{round:9,line:4});hl(L,[70,88],[72,78],[112,66],8,'#dbe6ff')});
icon('icon_blade',L=>katana(L,M(118,140,42,1.12)));
icon('icon_clock',L=>{part(L,box(112,14,32,30,8),C.gold,{round:7});part(L,ell(128,136,98),C.yel,{round:18});part(L,ell(128,136,72),C.cream,{round:20,line:5});
  const x=L.ctx;x.strokeStyle=INK;x.lineWidth=15;x.stroke(path('M128 138L128 88M128 138L164 156'));x.fillStyle='#e2452b';x.fill(path(ell(128,138,11)));x.lineWidth=7;x.stroke(path('M70 136L78 136M186 136L178 136M128 194L128 186'));hl(L,[44,130],[46,76],[94,56],11)});
icon('icon_eye',L=>{part(L,'M18 138Q70 62 132 64Q196 66 240 132Q190 206 126 206Q62 204 18 138Z',C.cream,{round:20});part(L,ell(130,134,52),C.yel,{round:18,line:5});L.ctx.fillStyle=INK;L.ctx.fill(path('M130 88Q152 134 130 180Q108 134 130 88Z'));
  L.ctx.fill(path('M14 142Q66 44 134 48Q204 50 246 134Q194 84 132 80Q70 80 14 142Z'));L.ctx.fillStyle='#fff';L.ctx.fill(path(ell(108,114,12)))});
icon('icon_star',L=>{part(L,star(128,138,5,116,54),C.yel,{round:22});hl(L,[60,108],[100,106],[118,62],12);});
icon('icon_shoe',L=>shoe(L,M(0,-14)));
icon('icon_magnet',L=>{const m=M(128,128,32);part(L,'M-94 -92L-94 6A94 94 0 0 0 94 6L94 -92L42 -92L42 6A42 42 0 0 1 -42 6L-42 -92Z',C.red,{m,round:18});part(L,'M-94 -96L-42 -96L-42 -52L-94 -52Z',C.steel,{m,round:12});part(L,'M94 -96L42 -96L42 -52L94 -52Z',C.steel,{m,round:12});hl(L,[-80,-36],[-84,44],[-34,76],11,'#ffd0b8',.95,m)});
icon('icon_bolt',L=>{part(L,boltP,C.yel,{round:18});hl(L,[142,40],[108,84],[86,124],11)});
icon('icon_can',L=>{const m=M(128,128,10);part(L,'M-54 -92L54 -92L64 -72L64 78L52 100L-52 100L-64 78L-64 -72Z',C.cyan,{m,round:22,ang:1.5});part(L,'M-56 -100Q0 -112 56 -100L62 -78Q0 -66 -62 -78Z',C.steel,{m,round:8});part(L,'M-62 78Q0 92 62 78L52 102L-52 102Z',C.steel,{m,round:8,line:4});
  part(L,'M14 -54L-38 18L-6 18L-20 68L40 -8L6 -8L28 -54Z',C.yel,{m,round:9,line:6});hl(L,[-48,-56],[-52,0],[-48,60],9,'#fff',.95,m)});
icon('icon_ring',L=>{part(L,ell(128,162,72,68)+ell(128,162,44,40),C.gold,{round:14,rule:'evenodd'});part(L,'M84 62L108 32L148 32L172 62L128 112Z',C.red,{round:14});L.ctx.fillStyle='#ffb09a';L.ctx.fill(path('M96 60L112 40L126 40L116 62Z'));hl(L,[68,176],[62,140],[86,118],8)});
icon('icon_gem',L=>{const f=(d,c)=>{L.ctx.fillStyle=c;L.ctx.fill(path(d))};part(L,'M70 40L186 40L232 100L128 230L24 100Z',C.cyan,{round:16});f('M70 40L94 100L24 100Z','#a6ecff');f('M186 40L162 100L232 100Z','#3fa2e6');f('M94 100L162 100L128 230Z','#5ad8ff');f('M162 100L232 100L128 230Z','#2a6cc4');f('M70 40L128 40L94 100Z','#ddfaff');f('M128 40L186 40L162 100Z','#7fe2ff');f('M128 40L162 100L94 100Z','#b8f3ff');
  const x=L.ctx;x.strokeStyle='#1d4a92';x.lineWidth=4;x.stroke(path('M24 100L232 100M94 100L128 230L162 100L128 42L94 100L72 42M162 100L184 42'));hl(L,[66,82],[72,62],[84,52],10,'#fff')});
icon('icon_clover',L=>{part(L,'M124 140Q136 190 164 232L146 240Q116 204 110 146Z',C.grn,{round:6,amb:-.1});for(const a of[45,135,225,315])part(L,'M0 6C-54 -26 -66 -58 -48 -82C-32 -100 -8 -94 0 -72C8 -94 32 -100 48 -82C66 -58 54 -26 0 6Z',C.grn,{m:M(128,116,a,1),round:15,line:4});for(const a of[45,135,225,315])hl(L,[0,-14],[2,-34],[0,-54],6,'#e2ffae',.85,M(128,116,a))});

icon('icon_parcel',L=>{L.ctx.strokeStyle=INK;L.ctx.lineWidth=17;const f='M124 82Q128 48 164 44';L.ctx.stroke(path(f));part(L,f,C.box,{stroke:8,line:0,round:4});part(L,'M38 90L212 84L218 226L42 230Z',C.box,{round:22});part(L,'M108 87L144 86L148 228L112 229Z',C.dark,{round:10,line:4});part(L,'M40 140L215 136L216 170L41 174Z',C.dark,{round:10,line:4});
  part(L,'M126 90Q70 84 74 56Q96 40 126 90Z',C.red,{round:8});part(L,'M126 90Q178 94 178 64Q156 48 126 90Z',C.red,{round:8});spark(L,184,44,40,C.yel);hl(L,[54,130],[52,112],[58,104],9)});
icon('icon_moon',L=>{part(L,'M150 22A108 108 0 1 0 236 170A92 92 0 0 1 150 22Z',C.moon,{round:24});const x=L.ctx;x.globalAlpha=.5;x.fillStyle='#d08f62';x.fill(path(ell(74,146,14,11)+ell(112,196,17,12)+ell(80,98,8,7)));x.globalAlpha=1;hl(L,[40,140],[42,76],[100,42],11);spark(L,196,84,36,C.cyan)});
icon('icon_drone',L=>{for(const s of[-1,1]){part(L,`M128 112L${128+s*82} 80`,C.dark,{stroke:16,round:7});part(L,box(128+s*82-8,54,16,34,5),C.dark,{round:6});part(L,ell(128+s*80,54,46,12),C.steel,{round:7})}
  part(L,'M82 100Q128 74 174 100L166 144Q128 162 90 144Z',C.yel,{round:16});part(L,ell(128,120,21),C.dark,{line:4,round:8});L.ctx.fillStyle='#ff5a3a';L.ctx.fill(path(ell(128,120,10)));L.ctx.fillStyle='#ffd8b0';L.ctx.fill(path(ell(124,116,4)));
  L.ctx.strokeStyle=INK;L.ctx.lineWidth=9;L.ctx.stroke(path('M100 148L96 176M156 148L160 176'));part(L,'M82 172L174 170L176 232L84 234Z',C.box,{round:14});part(L,'M118 171L138 170L140 233L120 234Z',C.dark,{line:3,round:6});hl(L,[96,112],[104,100],[122,94],7)});
icon('icon_thunder',L=>{part(L,'M140 124L84 188L118 188L98 240L176 168L142 168L168 124Z',C.yel,{round:12});part(L,'M58 146Q18 142 22 106Q28 76 60 78Q70 28 118 28Q160 28 172 66Q230 60 234 106Q234 146 196 146Z',C.vio,{round:26});hl(L,[80,72],[90,46],[120,44],11,'#efe0ff');hl(L,[38,108],[40,94],[56,92],8,'#efe0ff')});
icon('icon_scooter',L=>{for(const X of[62,196]){part(L,ell(X,198,32),C.dark,{round:10});part(L,ell(X,198,13),C.steel,{round:6,line:3})}
  part(L,'M172 62L200 176',C.steel,{stroke:15,round:7});part(L,'M150 56L186 56',C.dark,{stroke:15,round:7});
  part(L,'M30 176Q30 126 78 126L122 126Q130 164 146 168Q170 168 172 98L190 90Q212 160 202 176Q180 196 160 196L98 196Q90 160 62 160Q42 162 30 176Z',C.yel,{round:18});part(L,'M58 112L130 112Q134 132 120 132L62 132Z',C.wine,{round:8});part(L,'M26 38L108 34L110 110L30 112Z',C.box,{round:14});part(L,'M56 37L78 36L80 111L58 112Z',C.dark,{line:3,round:6});part(L,ell(196,92,14),C.moon,{line:4,round:6});hl(L,[48,146],[64,134],[96,136],8)});

icon('node_core',L=>{part(L,star(128,128,8,112,82,-67),C.gold,{round:16});part(L,ell(128,128,60),C.wine,{line:5,round:20});katana(L,M(125,140,24,1.12))});
icon('node_b1',L=>{part(L,'M34 226C50 150 104 66 214 24C214 110 146 190 74 238Z',C.steel,{round:20,ang:-.9});L.ctx.strokeStyle='#5b6596';L.ctx.lineWidth=5;L.ctx.stroke(path('M54 230C76 160 130 90 206 34'));hl(L,[52,194],[82,112],[176,50],9,'#fff');spark(L,172,118,58,C.yel,6)});
icon('node_b2',L=>{part(L,star(128,176,9,86,42,-90),C.red,{round:12});part(L,star(128,178,9,52,28,-70),C.yel,{round:8,line:0});katana(L,M(128,96,180,1,.98))});
icon('node_b3',L=>{part(L,ell(128,128,84)+ell(128,128,58),C.red,{rule:'evenodd',round:12});for(const a of[0,90,180,270])part(L,box(-9,-112,18,50,5),C.red,{m:M(128,128,a),round:7});part(L,'M40 214Q116 108 218 40Q148 148 40 214Z',C.steel,{round:9});hl(L,[72,180],[130,108],[196,60],5,'#fff');});
icon('node_b4',L=>{skull(L,C.zom,M(0,2),INK);for(const d of['M28 44Q132 110 230 220Q112 146 28 44Z','M228 40Q120 112 26 216Q146 148 228 40Z'])part(L,d,C.red,{round:8,line:6,amb:.1})});
icon('node_b5',L=>{part(L,'M138 18A112 112 0 1 0 238 158A92 92 0 0 1 138 18Z',C.moon,{round:22});hl(L,[34,142],[36,78],[92,44],10);katana(L,M(140,142,38,1.02))});
icon('node_t1',L=>{for(const[y,a]of[[92,20],[136,10],[180,24]])hl(L,[a,y],[a+30,y],[a+58,y],14,'#5ad8ff',1);
  const m=M(152,136,14);for(const[x,y,h,r]of[[-44,-62,64,-10],[-15,-84,80,-3],[14,-80,78,4],[42,-58,60,12]])part(L,box(-13,-12,26,h+16,13),C.skin,{m:m.translate(x,y).rotate(r),round:8,line:4});part(L,'M30 30Q62 -14 76 -6Q86 4 44 70Z',C.skin,{m,round:8,line:4});
  part(L,'M-58 -14Q0 -28 56 -8Q64 40 38 84L-40 84Q-62 44 -58 -14Z',C.dark,{m,round:18});part(L,'M-42 72L42 72L40 98L-40 98Z',C.yel,{m,round:7,line:4});hl(L,[-46,40],[-52,10],[-36,-4],8,'#aab2e0',.9,m)});
icon('node_t2',L=>{for(const[x,y]of[[-34,-26],[30,34]]){part(L,'M30 206Q92 80 222 44Q176 158 30 206Z',C.cyan,{m:M(x,y,0,.96),round:12});hl(L,[62,176],[110,94],[200,60],7,'#fff',1,M(x,y,0,.96))}});
icon('node_t3',L=>{for(const x of[0,58])part(L,`M${70+x} 44L${118+x} 44L${176+x} 128L${118+x} 212L${70+x} 212L${122+x} 128Z`,x?C.yel:C.cyan,{round:12});hl(L,[24,92],[44,92],[72,92],13,'#5ad8ff');hl(L,[12,128],[50,128],[92,128],13,'#5ad8ff');hl(L,[24,164],[44,164],[72,164],13,'#5ad8ff')});
icon('node_t4',L=>{part(L,'M128 20Q206 118 206 158A78 78 0 0 1 50 158Q50 118 128 20Z',C.cyan,{round:28});part(L,'M84 176Q104 150 128 172Q152 194 174 166',C.cream,{stroke:12,line:0,round:5});hl(L,[72,156],[76,122],[108,76],13)});
icon('node_t5',L=>{const arm=(r0,r1,a0,a1,th)=>{const o=[],n=[];for(let i=0;i<=40;i++){const t=i/40,a=(a0+(a1-a0)*t)*Math.PI/180,r=r0+(r1-r0)*t,q=r-th*Math.sin(Math.PI*Math.min(1,t*.85+.15))**.8;o.push([Math.cos(a)*r,Math.sin(a)*r]);n.unshift([Math.cos(a)*q,Math.sin(a)*q])}return poly(...o,...n)};
  for(const a of[0,120,240]){part(L,arm(40,122,-190,-30,40),C.cyan,{m:M(128,128,a),round:11});hl(L,[-58,-36],[-26,-88],[50,-82],7,'#fff',.95,M(128,128,a))}part(L,ell(128,128,20),C.yel,{round:9})});
icon('node_w1',L=>{katana(L,M(84,150,45,1,1.12));part(L,'M120 224L214 130',C.teal,{stroke:12,round:5,line:5});for(const[x,y,r]of[[222,122,45],[112,232,225]])part(L,'M-22 14L0 -18L22 14Z',C.teal,{m:M(x,y,r),round:7})});
icon('node_w2',L=>{part(L,arc(128,184,112,-196,16,62,.55),C.teal,{round:18});hl(L,[36,150],[62,86],[128,82],10,'#fff');hl(L,[142,84],[164,86],[182,98],8,'#fff');katana(L,M(112,206,58,.8))});
icon('node_w3',L=>{part(L,'M120 22Q238 60 236 128Q234 198 120 234Q178 180 178 128Q178 76 120 22Z',C.teal,{round:16});hl(L,[176,60],[220,92],[218,136],9,'#fff');for(const[y,a,b]of[[84,40,136],[128,16,146],[172,40,136]])wind(L,`M${a} ${y}L${b} ${y}`,14)});
icon('node_w4',L=>{shoe(L,M(52,-2,-8,.82));wind(L,'M22 108Q60 104 66 84Q66 62 48 66');wind(L,'M14 148L62 148');wind(L,'M24 188Q60 190 70 210')});
icon('node_w5',L=>{const Y=[[44,96,17],[84,76,15],[122,56,14],[158,38,12],[192,22,10]];for(const[y,w,h]of Y.slice().reverse())part(L,ell(128+(y-120)*.12*(y%4?1:-1),y,w,h+6),C.teal,{round:12,line:5});part(L,'M128 208L148 208L134 240Z',C.teal,{round:4});part(L,boltP,C.yel,{m:M(108,84,8,.6),round:9,line:6});hl(L,[52,46],[80,34],[128,34],7,'#fff')});
icon('node_h1',L=>{part(L,star(128,120,10,112,66),C.blood,{round:16});katana(L,M(120,138,42,1.02));katana(L,M(136,138,-42,-1.02,1.02));spark(L,128,122,40,C.yel,5)});
icon('node_h2',L=>{for(const[x,y,h]of[[78,140,58],[128,170,74],[176,140,46]])part(L,`M${x-13} ${y}L${x+13} ${y}Q${x+10} ${y+h*.5} ${x+13} ${y+h*.72}A13 13 0 0 1 ${x-13} ${y+h*.72}Q${x-10} ${y+h*.5} ${x-13} ${y}Z`,C.blood,{round:9,amb:.05});part(L,heartP,C.blood,{m:M(6,-8,0,.96,.88),round:24});
  part(L,'M52 176Q104 100 212 42Q156 128 52 176Z',C.steel,{round:7,line:6});hl(L,[58,96],[56,66],[84,58],13)});
icon('node_h3',L=>{const g=[[-52,C.vio],[-24,C.blue]];for(const[d,c]of g)katana(L,M(118+d,140+d*.12,30,1.04),c,false);katana(L,M(136,146,30,1.04));});

icon('icon_skull',L=>skull(L,C.cream));
icon('icon_pin',L=>{part(L,'M128 242Q42 142 42 100A86 86 0 0 1 214 100Q214 142 128 242Z',C.yel,{round:24});part(L,ell(128,100,54),C.wine,{round:16,line:5});part(L,'M92 76L164 76L164 126L92 126Z',C.cream,{line:4,round:12});L.ctx.strokeStyle=INK;L.ctx.lineWidth=6;L.ctx.stroke(path('M94 78L128 106L162 78'));hl(L,[56,108],[54,66],[88,38],11)});
icon('icon_arrow',L=>{part(L,'M128 18L226 214Q230 226 216 222L128 182L40 222Q26 226 30 214Z',C.yel,{round:20});L.ctx.globalAlpha=.4;L.ctx.fillStyle='#a04e14';L.ctx.fill(path('M128 24L222 218L128 180Z'));L.ctx.globalAlpha=1;hl(L,[56,186],[84,120],[118,56],11)});
icon('icon_dash',L=>{part(L,'M108 48L232 128L108 208L136 146L22 164Q70 128 22 92L136 110Z',C.cyan,{round:16});hl(L,[134,78],[166,96],[196,118],10,'#fff');hl(L,[46,54],[66,56],[92,58],13,'#fff');hl(L,[46,202],[66,200],[92,198],13,'#fff')});
icon('icon_boss',L=>{part(L,'M54 108L34 30L86 62L128 14L170 62L222 30L202 108Z',C.gold,{round:14});skull(L,C.zom,M(18,52,0,.86,.84),INK,'#ff4a2e');for(const[x,y]of[[128,64],[66,72],[190,72]])part(L,ell(x,y,9),C.red,{line:3,round:5});
  L.ctx.strokeStyle=INK;L.ctx.lineWidth=11;L.ctx.stroke(path('M66 128L112 148M190 128L144 148'))});
icon('icon_forge',L=>{part(L,'M22 122L74 122L74 112L228 112Q226 150 176 158L168 194L196 206L196 232L64 232L64 206L92 194L88 164Q30 164 22 122Z',C.dark,{round:16,amb:.05});hl(L,[84,122],[140,118],[212,122],8,'#c5ccf4');
  const m=M(152,66,28);part(L,box(-94,-9,96,18,8),C.box,{m,round:7});part(L,box(-6,-32,44,64,8),C.steel,{m,round:12});spark(L,92,92,30,C.yel);});
icon('icon_mouse',L=>{part(L,'M128 58Q124 32 146 16',C.dark,{stroke:9,round:4});part(L,'M128 50Q206 50 206 128L206 152Q206 236 128 236Q50 236 50 152L50 128Q50 50 128 50Z',C.cream,{round:26});part(L,'M124 52Q52 52 52 130L124 130Z',C.yel,{round:16,line:4});L.ctx.strokeStyle=INK;L.ctx.lineWidth=8;L.ctx.stroke(path('M52 131L204 131M128 52L128 131'));part(L,box(115,76,26,42,12),C.red,{round:8,line:5});hl(L,[68,118],[70,82],[100,68],9)});
icon('icon_pause',L=>{for(const x of[54,146]){part(L,poly([x,40],[x+58,36],[x+56,220],[x+2,216]),C.cream,{round:16});hl(L,[x+13,58],[x+12,90],[x+14,130],9)}});
icon('icon_pizza',L=>{part(L,'M40 66Q128 10 218 66L134 236Q128 244 122 236Z',C.yel,{round:20});for(const[x,y,r]of[[96,106,20],[154,112,21],[126,166,18]])part(L,ell(x,y,r),C.red,{round:9,line:4});for(const[x,y]of[[126,82],[124,132]])part(L,ell(x,y,8,5),C.grn,{round:3,line:3});part(L,'M34 74Q24 50 44 40Q128 -6 214 40Q232 50 222 74Q212 86 198 74Q128 38 58 74Q44 84 34 74Z',C.box,{round:12});hl(L,[52,54],[90,32],[134,30],8)});
