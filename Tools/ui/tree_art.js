// Scene of the skill circle: night city behind, the disc with four painted sides, medallion, katana, frames. Load after tree_icons.js.
(()=>{
const jpg=(n,f)=>art(n,()=>{const c=f();return{toDataURL:()=>c.toDataURL('image/jpeg',.93)}});
const pol=(a,r,x=128,y=128)=>[x+Math.cos(a*Math.PI/180)*r,y+Math.sin(a*Math.PI/180)*r];
// picture with real transparency: alpha is what was painted
const cut=(n,out,z,f,o={})=>art(n,()=>{size(z);SD=[...n].reduce((a,c)=>a*31+c.charCodeAt(0)|0,11)&1023;const A=canvasOf(o.e||'x');f(A);if(o.glow)for(let i=0;i<A.sub.length;i++){const v=Math.max(A.col[i*3],A.col[i*3+1],A.col[i*3+2]);A.sub[i]=Math.max(A.sub[i],cl(v*o.glow))}const cv=small(develop(A,{vig:0,...o}),out),x=cv.getContext('2d'),I=x.getImageData(0,0,out,out),k=Z/out;for(let j=0;j<out;j++)for(let i=0;i<out;i++){let s=0;for(let a=0;a<k;a++)for(let b=0;b<k;b++)s+=A.sub[(j*k+a)*Z+i*k+b];I.data[(j*out+i)*4+3]=255*cl(s/k/k)}x.putImageData(I,0,0);return cv});

// ---- the city behind. A square is painted, the middle 16:10 is kept; 256 units = 1920 px of the reference screen
jpg('tree_back',()=>{size(1920);SD=41;const A=canvasOf('m');
  back(A,{cols:['#5a4aa8','#3a2c80','#231a58','#120e36','#070620'],cx:128,cy:120,r:150,ang:-.38,n:.55});
  // each side of the sky takes a little of its element
  for(const[x,y,c,k]of[[128,46,'#2f86e0',.5],[244,120,'#ff6a1c',.55],[128,206,'#8a5cff',.4],[12,120,'#2fd896',.42]])spot(A,x,y,120,c,k*.42);
  motes(A,150,{c:'#fff4dc',s0:.12,s1:.55,k:1.2,y1:170});
  // warm light behind the disc, banks of cloud on both sides of it
  spot(A,128,128,122,'#ffb27a',.5);spot(A,128,128,86,'#ffe0b0',.35);motes(A,40,{c:'#ffffff',s0:.5,s1:1,k:1.6,y0:50,y1:140});const cr=rng(8);
  for(const[y,R,k]of[[104,tone('#1d1748','#2f2768','#4b3f92','#7a68c0','#c0a8e8'),.75],[132,tone('#191340','#2a225e','#443882','#6e5cae','#b89ad8'),.85],[160,tone('#120e34','#201a50','#362c72','#5a4a9a','#a084c8'),.95]]){let d='';for(let i=0;i<34;i++){const x=i*8.2-8+cr()*8,e=Math.pow(Math.abs(x-128)/128,1.3);d+=ell(x,y+22-e*26+cr()*8,10+cr()*10,4+cr()*7+e*5)}solid(A,d+`M-10 ${y-2}L50 ${y+12}L206 ${y+12}L266 ${y-2}L266 266L-10 266Z`,R,{round:8,rag:4,ragSize:16,ink:0,shade:.35,rim:.4,rimC:'#ffb488',str:.5,bump:.2,bs:18,a:k})}
  // three rows of houses, each nearer and darker
  const row=(base,hmin,hmax,wd,col,win,wk,seed,lift)=>{const r=rng(seed);let d='',w=[],tops=[];for(let x=-4;x<262;){const b=wd*(.6+r()*.8),e=Math.pow(Math.abs(x+b/2-128)/128,1.6),h=hmin+(hmax-hmin)*(e*.85+r()*.3)*lift;const y=base-h;d+=`M${x} 260L${x} ${y}L${x+b} ${y}L${x+b} 260Z`;tops.push([x,y,b]);for(let i=x+wd*.1;i<x+b-wd*.12;i+=wd*.16)for(let j=y+wd*.16;j<215;j+=wd*.24)if(r()<wk)w.push([i,j,r()]);x+=b*(1.0+r()*.06)}
    for(const[x,y,b]of tops){const q=r();if(q<.3)d+=`M${x+b*.4} ${y}L${x+b*.4} ${y-wd*.5}L${x+b*.44} ${y-wd*.5}L${x+b*.44} ${y}Z`;else if(q<.5)d+=`M${x+b*.2} ${y+1}L${x+b*.2} ${y-wd*.22}L${x+b*.36} ${y-wd*.34}L${x+b*.52} ${y-wd*.22}L${x+b*.52} ${y+1}Z`;else if(q<.7)d+=`M${x+b*.25} ${y+1}L${x+b*.25} ${y-wd*.16}L${x+b*.75} ${y-wd*.16}L${x+b*.75} ${y+1}Z`}
    const m=mask(d);solid(A,m,col,{round:3,ink:.6,shade:.35,rim:.5,amb:-.02,ang:1.5,rimC:'#ffb070'});const g=raster(x=>{for(const[i,j,q]of w){x.globalAlpha=.5+.5*q;x.fillRect(i,j,wd*.07,wd*.12)}});cover(A,g,win,.95);glow(A,g,win,1.6,1.1)};
  row(214,14,74,13,tone('#1c1846','#2c2866','#3e3a84','#5e5aa8','#8c88d0'),'#ffd08a',.3,5,1);mist(A,196,'#5a4aa8',.3);row(222,14,96,20,tone('#120f34','#1f1a50','#2e2768','#4a4090','#7468b8'),'#ffc45a',.34,11,1);mist(A,206,'#6a3c80',.25);row(228,6,112,30,tone('#080616','#120e2c','#1d1740','#352c60','#5a4e90'),'#ffb84a',.36,23,1);
  const cv=develop(A,{vig:.25,smear:9,kw:3,grain:.3}),o=cvs(1920,1200);o.getContext('2d').drawImage(cv,0,-360);return o});
const mist=(A,y,c,k)=>{const m=new Float32Array(Z*Z);for(let j=0;j<Z;j++)for(let i=0;i<Z;i++)m[j*Z+i]=Math.exp(-(((j/U-y)/12)**2))*(.5+.7*fbm(i/U/26,j/U/7,4));cover(A,m,c,k)};

// ---- the disc: 256 units = 1080 px of the screen, so 1 unit = 4.22 px. Sides: up storm, right fire, down moon and sea, left wind
const PX=1080/256,R_IN=490/PX,R_OUT=527/PX;
jpg('tree_disc',()=>{size(1440);SD=77;
  const side=(e,f)=>{const A=canvasOf(e);f(A);return A.col};
  const up=side('l',A=>{back(A,{cols:['#24468f','#1a3276','#122456','#0b143c','#060a24'],cx:128,cy:40,r:125,ang:-.2,n:.8});const r=rng(4);for(let k=0;k<4;k++){let d='';for(let i=0;i<20;i++){const x=14+r()*228,y=6+k*18+r()*12;d+=ell(x,y,9+r()*13,5+r()*7)}solid(A,d,[tone('#0e1a48','#1a2e68','#284886','#3f68aa','#6a9ad4'),tone('#0b143c','#152558','#213c76','#355a98','#5a88c4'),tone('#091030','#111d48','#1a3062','#2b4a84','#4a74b0'),tone('#070c28','#0d173a','#14244e','#223c70','#3c629c')][k],{round:9,rag:5,ragSize:14,str:.5,bump:.25,bs:16,ink:0,shade:.3,rim:.12,amb:-.02,a:.92})}});
  const rt=side('f',A=>{back(A,{cols:['#6e2018','#521620','#381026','#200a20','#100616'],cx:236,cy:150,r:130,ang:1.35,n:.9});motes(A,60,{x0:140,c:'#ff9a3c',s0:.2,s1:.7,k:.6});const r=rng(6);[[tone('#2a0a1c','#451020','#641a20','#8a2c20','#b84a24'),1.5,196],[tone('#34091a','#5c141c','#8a2a1c','#b8481e','#e07a2c'),1.15,214],[tone('#420c18','#7a1e18','#b0401a','#d86a22','#f4a03c'),.8,232]].forEach(([R,s,y],k)=>{let d='';for(let i=0;i<8;i++){const x=150+i*15+r()*10+k*6;d+=tongue(x,y+30,(11+r()*7)*s,(52+r()*46)*s,(r()-.5)*22,(r()-.5)*16)}solid(A,d,R,{round:8,rag:3,ragSize:16,ink:0,shade:.3,rim:.25,ang:1.5,str:.5})})});
  const dn=side('m',A=>{back(A,{cols:['#4a3a9c','#34297a','#221c5c','#13103c','#080720'],cx:128,cy:206,r:110,ang:-.15,n:.5});motes(A,130,{y0:128,c:'#efe6ff',s0:.15,s1:.6,k:.9});spot(A,128,196,60,'#c0a0ff',.35);solid(A,ell(128,190,23),tone('#2c2054','#54408c','#8a74bc','#b8a4dc','#dccef4'),{ball:[128,190,24],shade:0,ink:0,amb:-.04,rim:.3,bump:.3,bs:5});
    for(let i=0;i<7;i++){const y=206+i*7,d=`M-10 ${y}`+Array.from({length:14},(_,k)=>`Q${k*20} ${y+(k%2?4:-4)+i%2*2} ${k*20+10} ${y}`).join('')+'L266 266L-10 266Z';solid(A,d,tone('#0c0a34','#191560','#2c2688','#4e46b8','#8c82e0'),{round:4,ink:.5,shade:.3,rim:.5,amb:-.1,rag:1.5,ang:0})}});
  const lf=side('w',A=>{back(A,{cols:['#1c7a66','#155e58','#0f4148','#0a2434','#060f1e'],cx:44,cy:120,r:120,ang:-.12,n:.9});for(let i=0;i<9;i++){const y=36+i*21;air(A,[[-10,y+6],[50,y-10+(i%3)*8],[120,y+4]],5+(i*7%5),'#3fd6a0',.13)}for(const[x,y,R]of[[30,92,13],[52,170,15],[20,146,9],[66,66,10],[74,128,8]])glow(A,mask(arm(x,y,2,R,0,560,1,3.2)),'#7af0c4',.6,.24)});
  const A=canvasOf('x'),q45=Math.PI/4;
  for(let y=0;y<Z;y++)for(let x=0;x<Z;x++){const X=x/U-128,Y=y/U-128,d=Math.hypot(X,Y);let a=Math.atan2(Y,X)+(fbm(X/9+30,Y/9+30,3)-.5)*.22*cl(d/40);const i=(y*Z+x)*3,w=[Math.cos(a+Math.PI/2),Math.cos(a),Math.cos(a-Math.PI/2),Math.cos(a-Math.PI)].map(v=>ss(Math.cos(q45)-.09,Math.cos(q45)+.09,v)),S=w[0]+w[1]+w[2]+w[3]+1e-6,k=(.5+.62*ss(18,100,d))*(1-.35*ss(108,118,d));for(let c=0;c<3;c++)A.col[i+c]=(up[i+c]*w[0]+rt[i+c]*w[1]+dn[i+c]*w[2]+lf[i+c]*w[3])/S*k}
  // engraved orbits and the four seams
  for(const r of[140,226,318,408])glow(A,mask(ell(128,128,r/PX),{stroke:.55}),'#c8b8ff',0,.13);
  for(let i=0;i<4;i++){const a=45+i*90,p=raster(x=>{for(let r=112;r<352;r+=3){const t=(r-112)/240;x.lineWidth=.35+.8*Math.sin(t*Math.PI);x.beginPath();x.moveTo(...pol(a,r/PX));x.lineTo(...pol(a,(r+3)/PX));x.stroke()}});glow(A,p,'#ffd98a',.2,.5);glow(A,p,'#ffb84a',2.4,.35)}
  // the rim: iron with gold edges, ticks, studs
  const ring=(a,b)=>ell(128,128,b)+ell(128,128,a);solid(A,ring(R_IN,R_OUT),tone('#0a0818','#1c1836','#312b56','#5a528c','#9a92cc'),{rule:'evenodd',round:4,ink:1.6,shade:0,rim:.5,ang:.2,bump:.3,bs:5});
  for(const[r,w]of[[R_IN,1.5],[R_OUT-.6,1.8]])solid(A,ring(r-w/2,r+w/2),T.gold,{rule:'evenodd',round:1.4,ink:.5,shade:0,spec:.4,rim:.4});
  glow(A,raster(x=>{for(let i=0;i<180;i++){const a=i*2;if(Math.abs(((a+45)%90)-45)<31&&Math.abs(((a+45)%90)-45)>1)continue;x.lineWidth=.4;x.beginPath();x.moveTo(...pol(a,R_IN+2.4));x.lineTo(...pol(a,R_IN+4.4));x.stroke()}}),'#ffd98a',0,.6);
  for(let i=0;i<4;i++){const[x,y]=pol(45+i*90,(R_IN+R_OUT)/2);solid(A,star(x,y,4,6.4,3,45),T.gold,{round:2.4,ink:1,spec:.8});solid(A,ell(x,y,2),T.cream||T.moon,{round:1.4,ink:.5,shade:0})}
  return develop(A,{vig:0,smear:7,kw:2,grain:.28,bloom:.7})});

// ---- centre: her katana lies over a medallion with four stones
cut('tree_core',448,896,A=>{const ring=(a,b)=>ell(128,128,b)+ell(128,128,a);for(let i=0;i<4;i++)solid(A,star(128,128,4,124,40,i*45),i%2?T.iron:T.gold,{round:7,ink:2,spec:.4});
  solid(A,ell(128,128,98),T.iron,{round:16,ink:2.4});solid(A,ring(82,97),T.gold,{rule:'evenodd',round:7,ink:2,spec:.8});solid(A,ell(128,128,82),T.night,{ball:[128,128,120],ink:1.8,amb:.06,shade:0,rim:.3,tex:(x,y)=>{const a=Math.atan2(y-128,x-128),d=Math.hypot(x-128,y-128);return .7+.9*noise(Math.cos(a+d/26)*3+9,Math.sin(a+d/26)*3+9+d/40)}});
  solid(A,ring(60,63),T.gold,{rule:'evenodd',round:2,ink:.8,shade:0});for(let i=0;i<16;i++){const[x,y]=pol(i*22.5+11.25,72);solid(A,ell(x,y,2.6),T.gold,{round:2,ink:.8,shade:.2,spec:.5})}
  for(const[a,R]of[[-90,T.cyan],[0,tone('#5a0a14','#c4281c','#ff6a2a','#ffc070','#fff0d0')],[90,T.violet],[180,T.mint]]){const[x,y]=pol(a,90);solid(A,ell(x,y,15),T.gold,{round:7,ink:2,spec:.6});solid(A,ell(x,y,10.5),R,{round:6,ink:1.4,shade:0,spec:1.4,emit:.25})}},{grain:.3});
const KM=()=>M(110,146,45,1.06),bladeD='M-7 34C-10 -30 -6 -84 13 -142C18 -96 12 -28 8 34Z';
cut('tree_katana',640,1280,A=>{const m=KM();solid(A,bladeD,T.steel,{m,round:4,rim:.9,ang:1.5,spec:.5,amb:.1,ink:1.8,rimC:'#9db4ff'});glow(A,mask('M-5 32C-7 -30 -3 -84 10 -128C2 -84 -1 -30 -1 32Z',{m}),'#ffffff',.4,.6);cover(A,mask('M2.4 32C4 -30 7 -80 13 -124',{m,stroke:1}),'#4b5a94',.75);cover(A,mask('M-3.5 30C-3 10 -5 -10 -3 -30C-4 -50 -1 -70 2 -90C3 -104 7 -116 10 -126',{m,stroke:.8}),'#8fa4dc',.55);
  solid(A,box(-6.5,40,13,66,4),T.yellow,{m,round:4,ink:1.8});cover(A,mask(Array.from({length:6},(_,i)=>`M-6.5 ${43+i*10.4}L6.5 ${52+i*10.4}M6.5 ${43+i*10.4}L-6.5 ${52+i*10.4}`).join(''),{m,stroke:2.3}),'#14121f',.95);for(let i=0;i<5;i++)solid(A,ell(0,53+i*10.4,1.7),T.gold,{m,round:1,ink:.4,shade:0,spec:.6});
  solid(A,box(-8,103,16,9,3),T.gold,{m,round:4,ink:1.6,spec:.8});solid(A,ell(0,36,20,6.4),T.gold,{m,round:4,ink:1.8,spec:.9});solid(A,'M4 108C16 118 10 130 22 140C12 142 2 130 2 112Z',T.red,{m,round:3,ink:1.4})},{grain:.25});
art('tree_katana_glow',()=>{size(640);const m=blur(mask(bladeD,{m:KM(),stroke:7}),5),b=blur(mask(bladeD,{m:KM(),stroke:16}),14),o=cvs(320,320),x=o.getContext('2d'),I=x.createImageData(320,320);for(let j=0;j<320;j++)for(let i=0;i<320;i++){const q=(j*320+i)*4,k=j*2*Z+i*2;I.data[q]=I.data[q+1]=I.data[q+2]=255;I.data[q+3]=255*cl(m[k]*.75+b[k]*.6)}x.putImageData(I,0,0);return o});

cut('icon_shop',256,512,A=>{const R=[T.cyan,tone('#5a0a14','#c4281c','#ff6a2a','#ffc070','#fff0d0'),T.violet,T.mint];solid(A,ell(128,128,118),T.gold,{round:14,ink:4,spec:.6});for(let i=0;i<4;i++){const a=(i*90-135)*Math.PI/180,b=a+Math.PI/2,p=(q,r)=>[128+Math.cos(q)*r,128+Math.sin(q)*r].join(' ');solid(A,`M128 128L${p(a,96)}A96 96 0 0 1 ${p(b,96)}Z`,R[i],{round:16,ink:2.4,shade:0,rim:.3,amb:-.08})}
  const m=M(106,150,45,.92);glow(A,mask('M-12 34C-17 -40 -10 -100 24 -156C30 -100 20 -30 13 34ZM-8 44L8 44L8 100L-8 100Z',{m}),'#ffffff',8,.7);solid(A,'M-13 34C-18 -40 -11 -100 24 -150C31 -100 21 -30 14 34Z',T.steel,{m,round:6,ink:4,amb:.16,spec:.4});solid(A,box(-9,42,18,54,5),T.yellow,{m,round:5,ink:4});solid(A,ell(0,38,28,9),T.gold,{m,round:5,ink:3.4,spec:.8})},{grain:.25});

// ---- frames. on = lit metal of its element, off = iron. s small (opening 84), b big (84), z final (76)
const METAL={l:tone('#12204c','#3468b4','#8ed4f8','#e8faff','#ffffff'),f:tone('#4a0c18','#a8381a','#f0902c','#ffd878','#fff8d8'),m:tone('#241458','#6a4cc0','#b89cf8','#efe4ff','#ffffff'),w:tone('#06343a','#148068','#58dca8','#c8ffe6','#ffffff'),x:T.gold};
const OFF=tone('#0b0918','#221d3e','#3f3868','#6f66a4','#a8a0dc');
const ringD=(a,b)=>ell(128,128,b)+ell(128,128,a);
const deco={
 l:(A,R,k,on)=>{const n=k=='s'?8:12;solid(A,star(128,128,n,k=='z'?120:122,k=='z'?92:98,-90),R,{round:6,ink:2.4,spec:.4});if(k!='s')for(let i=0;i<4;i++)solid(A,'M4 -26L-14 4L-3 4L-8 26L15 -5L3 -5L10 -26Z',on?T.yellow:R,{m:M(...pol(i*90+45,k=='z'?102:106),i*90+135,k=='z'?.92:.62),round:4,ink:2,emit:on?.2:0})},
 f:(A,R,k,on)=>{const n=k=='s'?11:15,r=k=='s'?92:k=='b'?92:86;let d='';for(let i=0;i<n;i++){const a=i/n*360-90,[x,y]=pol(a,r),h=(k=='s'?41:k=='b'?42:50)*(i%2?.82:1),w=(k=='s'?16:13),q=M(x,y,a+90);d=d||new Path2D();d.addPath(path(tongue(0,8,w,h,w*.7,w*.3)),q)}if(on)heat(A,mask(d),{r:6,rag:2,gl:0,foot:0,hot:-.02});else solid(A,d,R,{round:6,ink:2.2})},
 m:(A,R,k,on)=>{const z=k=='z';solid(A,ell(120,134,z?112:112)+ell(142,114,z?92:96),R,{rule:'evenodd',round:9,ink:2.4,spec:.5,bump:.2});for(const[a,r,s]of z?[[-45,110,13],[-22,112,8],[-68,112,8],[135,116,9]]:k=='b'?[[-45,112,11],[-22,112,6],[-68,112,6]]:[[-45,112,10]]){const[x,y]=pol(a,r);solid(A,star(x,y,4,s*1.25,s*.5,-90),on?T.moon:R,{round:4,ink:1.8,emit:on?.3:0})}},
 w:(A,R,k,on)=>{const n=k=='s'?4:6;for(let i=0;i<n;i++)solid(A,arm(128,128,k=='z'?88:94,k=='z'?120:120,i*360/n,i*360/n+(k=='s'?86:74),10,20,1,0),i%2&&on?T.teal:R,{round:6,ink:2.2,spec:.3,ang:0});if(k=='z')for(let i=0;i<3;i++)solid(A,arm(128,128,82,112,i*120+30,i*120+110,4,9),on?T.bone:R,{round:4,ink:1.6})},
 x:(A,R,k,on)=>{solid(A,star(128,128,8,122,88,-90),R,{round:7,ink:2.4,spec:.5});for(let i=0;i<4;i++){const[x,y]=pol(i*90,109);solid(A,star(x,y,4,13,7,0),on?T.yellow:R,{round:4,ink:1.8})}}};
for(const k of['s','b','z'])for(const e of k=='s'?'lfmw':k=='b'?'lfmwx':'lfmw')for(const on of[1,0])cut(`frame_${k}${e}${on}`,k=='s'?192:k=='b'?256:320,k=='s'?384:k=='b'?512:640,A=>{const R=on?METAL[e]:OFF,o=k=='z'?76:84;deco[e](A,R,k,on);solid(A,ringD(o,o+20),R,{rule:'evenodd',round:8,ink:2.6,spec:.7,rim:on?.8:.5});solid(A,ringD(o+(k=='s'?6:8),o+(k=='s'?9:12)),on?tone('#3a1420','#8f4a1c','#e0982a','#ffd76a','#fff6cf'):tone('#07060f','#151128','#29234a','#4a4278','#7a72ae'),{rule:'evenodd',round:2,ink:.9,shade:0,spec:.4});
  if(k!='s')for(let i=0;i<(k=='z'?8:4);i++){const[x,y]=pol(i*(k=='z'?45:90)+(k=='z'?22.5:0),o+10);solid(A,ell(x,y,k=='z'?7:7.5),on?T.gold:R,{round:4,ink:1.6,spec:.6});solid(A,ell(x,y,k=='z'?4:4.5),on?(e=='x'?T.red:METAL[e]):OFF,{round:3,ink:.8,shade:0,spec:1,emit:on?.5:0})}
  // the hole stays clean
  const h=mask(ell(128,128,o-1));for(let i=0;i<h.length;i++)A.sub[i]*=1-h[i]},{e,grain:.25,smear:5,bloom:.5});
})();
