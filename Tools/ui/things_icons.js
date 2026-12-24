// Plan 5: six new helpers and the things from the chests. Load after nodes_icons.js.
(()=>{
const P=(L,d,R,o={})=>part(L,d,R,{round:12,...o}),dot=(L,x,y,r,c=INK)=>{L.ctx.fillStyle=c;L.ctx.fill(path(ell(x,y,r)))};
icon('icon_lamp',L=>{P(L,'M52 96L204 96L246 236L10 236Z',C.yel,{line:0,amb:.35});P(L,box(119,92,18,146,5),C.dark);P(L,'M84 40L172 40L188 100L68 100Z',C.moon,{round:16});P(L,'M72 42Q128 2 184 42Z',C.dark);P(L,box(92,224,72,16,6),C.dark)});
icon('icon_lantern',L=>{P(L,'M84 206L172 206L188 246L68 246Z',C.dark);P(L,'M64 88L192 88L176 208L80 208Z',C.moon,{round:20,amb:.1});P(L,'M128 92Q170 134 160 166Q152 200 128 200Q104 200 96 166Q92 146 108 132Q110 146 118 148Q112 118 128 92Z',C.red,{round:16,line:5});P(L,'M130 140Q148 160 144 176Q140 194 128 194Q114 194 113 178Q113 160 130 140Z',C.yel,{round:10,line:0});for(const x of[70,176])P(L,`M${x} 88L${x+10} 88L${x+(x<100?18:2)} 208L${x+(x<100?8:-8)} 208Z`,C.gold,{line:4});P(L,'M48 90Q70 44 128 30Q186 44 208 90Z',C.dark);P(L,ell(128,24,13),C.gold,{line:5});hl(L,[72,78],[92,56],[120,46],9,'#d8e6ff',.8)});
icon('icon_wet',L=>{P(L,'M128 24L212 214L44 214Z',C.yel,{round:18});P(L,box(26,206,204,26,12),C.yel,{round:9});P(L,'M128 84Q166 134 166 160A38 38 0 0 1 90 160Q90 134 128 84Z',C.cyan,{round:16,line:6});hl(L,[106,164],[108,146],[122,122],8)});
icon('icon_spikes',L=>{for(let k=0;k<9;k++)P(L,'M-15 -78L0 -124L15 -78Z',C.steel,{m:M(128,134,-120+k*30),line:5});P(L,box(56,56,144,170,40),C.wine,{round:26});P(L,box(76,140,104,66,18),C.red,{round:14,line:5});P(L,box(100,132,56,18,7),C.yel,{line:4})});
icon('icon_saw',L=>{P(L,'M22 226Q14 206 34 190L112 120L140 150L62 222Q42 240 22 226Z',C.red,{round:16});P(L,ell(158,100,88),C.steel,{round:22});P(L,ell(158,100,24),C.yel,{line:5});hl(L,[92,92],[104,46],[156,26],11)});
icon('icon_sauce',L=>{P(L,box(106,14,44,44,8),C.grn);P(L,'M98 54L158 54Q160 84 186 104L186 224Q186 240 170 240L86 240Q70 240 70 224L70 104Q96 84 98 54Z',C.red,{round:22});P(L,box(66,126,124,72,6),C.cream,{line:5});P(L,'M130 134Q166 166 128 192Q92 176 112 156Q116 164 122 162Q118 148 130 134Z',C.yel,{line:4})});
icon('icon_cap',L=>{P(L,'M44 160Q38 60 132 54Q222 58 216 160Z',C.red,{round:26});P(L,'M190 140Q246 150 248 178Q196 196 130 172L44 166L44 146Z',C.wine);P(L,ell(118,112,28),C.yel,{line:5});P(L,ell(130,52,12),C.yel,{line:4})});
icon('icon_scope',L=>{P(L,'M54 70L108 70L122 196Q86 226 30 200Z',C.dark,{round:18});P(L,'M148 70L202 70L226 200Q170 226 134 196Z',C.dark,{round:18});P(L,box(108,92,40,48,8),C.gold);for(const x of[78,178]){P(L,ell(x,196,42),C.dark);P(L,ell(x,196,27),C.cyan,{line:4});P(L,box(x-30,44,60,30,8),C.steel)}});
icon('icon_weight',L=>{P(L,box(60,112,136,32,8),C.steel);for(const[x,h]of[[20,104],[52,160],[172,160],[204,104]])P(L,box(x,128-h/2,32,h,10),C.dark,{round:9});hl(L,[62,64],[62,90],[62,120],7)});
icon('icon_bell',L=>{P(L,ell(128,214,20),C.gold);P(L,'M128 26Q196 34 198 112Q200 168 228 200L28 200Q56 168 58 112Q60 34 128 26Z',C.yel,{round:26});P(L,ell(128,26,15),C.gold,{line:5});hl(L,[82,142],[80,92],[112,56],11)});
icon('icon_hello',L=>{P(L,'M74 236L66 150L38 116Q30 98 50 96L82 122L74 46Q80 26 98 42L112 104L114 30Q128 12 140 30L142 104L160 42Q180 30 184 52L172 120L188 96Q212 90 206 112L178 176L168 236Z',C.skin,{round:16});P(L,box(66,208,108,34,10),C.red)});
icon('icon_chest',L=>{P(L,'M24 118L24 88Q28 40 78 38L178 38Q228 40 232 88L232 118Z',C.box,{round:20});P(L,box(24,112,208,110,12),C.box,{round:20});for(const x of[50,184])P(L,box(x,40,22,182,5),C.gold,{line:5});P(L,box(20,106,216,18,6),C.gold,{line:5});P(L,box(104,96,48,56,10),C.yel);dot(L,128,120,9);L.ctx.fillStyle=INK;L.ctx.fill(path('M123 122L133 122L137 142L119 142Z'))});
})();
(()=>{
const P=(L,d,R,o={})=>part(L,d,R,{round:12,...o});
const knife=(L,m)=>{P(L,'M-17 30L-17 -70L18 -124L18 30Z',C.steel,{m,round:9,ang:1.4});hl(L,[-6,20],[-6,-30],[8,-92],5,'#fff',1,m);P(L,box(-32,28,64,14,6),C.gold,{m,round:6});P(L,box(-14,40,28,66,9),C.wine,{m,round:9})};
icon('icon_twins',L=>{knife(L,M(92,132,-28,.98));knife(L,M(164,132,28,.98))});
icon('icon_umbrella',L=>{P(L,'M128 118L128 206Q128 236 100 234Q80 230 82 210',C.dark,{stroke:15,round:7});P(L,'M16 132Q26 28 128 26Q230 28 240 132Q212 108 184 132Q156 108 128 132Q100 108 72 132Q44 108 16 132Z',C.red,{round:24});P(L,'M92 32Q70 70 72 132Q100 108 128 132Q156 108 184 132Q186 70 164 32Q128 20 92 32Z',C.cream,{line:5});P(L,box(122,8,12,24,5),C.gold,{line:4})});
})();
(()=>{ // Raven's rifle, drawn lying to the right and turned up like the other weapons
const P=(L,d,R,o={})=>part(L,d,R,{round:8,...o}),m=new DOMMatrix().translate(128,132).rotate(-38);
icon('icon_rifle',L=>{P(L,'M-122 -14L-82 -20L-70 -14L-70 14L-88 16L-116 40L-126 38Z',C.dark,{m});P(L,'M-22 12L8 12L22 66L-8 72Z',C.dark,{m,round:6});P(L,'M-62 10L-38 10L-44 56L-68 52Z',C.wine,{m,round:7});P(L,box(66,-8,54,12,4),C.steel,{m,round:4});P(L,box(110,-13,18,22,5),C.dark,{m,round:4});P(L,'M-76 -22L74 -22L74 14L-76 18Z',C.steel,{m,round:7});P(L,box(18,-16,52,24,6),C.dark,{m,round:5});P(L,box(-34,-50,44,30,8),C.dark,{m,round:7});P(L,ell(10,-35,11),C.red,{m,line:4});hl(L,[-66,-14],[-30,-16],[10,-14],5,'#fff',1,m)});
})();
