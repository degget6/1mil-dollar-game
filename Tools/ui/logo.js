// own hand-cut letters, cap height 140
const GL={'Н':[97,'M0 4L31 0L30 52L66 49L66 2L97 0L95 140L64 137L65 80L30 83L31 140L1 138Z'],'І':[34,'M2 2L34 0L32 140L0 137Z'],'Ч':[95,'M0 2L31 0L31 45Q32 60 48 59L64 57L63 2L95 0L94 140L62 137L63 85Q50 90 36 89Q2 87 1 50Z'],
'А':[108,'M34 2L72 0L108 138L74 140L69 112L38 114L32 139L0 137ZM53 40L44 88L64 87Z'],'Д':[112,'M28 2L94 0L95 108L112 107L110 166L82 162L83 138L30 140L29 167L0 162L1 110L12 109Q26 70 28 2ZM56 30Q55 75 43 109L64 108L64 29Z'],
'О':[100,'M50 -2Q100 -2 100 70Q100 142 49 142Q0 141 0 70Q0 -2 50 -2ZM50 28Q31 29 31 70Q31 112 50 112Q69 112 69 70Q69 28 50 28Z'],'С':[98,'M98 48L68 52Q66 28 50 28Q31 29 31 70Q31 112 51 112Q66 111 68 90L98 94Q94 142 49 142Q0 141 0 70Q0 -2 51 -2Q94 -1 98 48Z'],
'Т':[98,'M0 3L98 0L96 32L65 33L64 140L33 138L34 34L1 35Z'],'В':[95,'M0 2L52 0Q92 2 90 37Q89 58 74 66Q97 76 95 103Q92 140 52 139L0 138ZM30 28L30 55L48 54Q60 52 60 40Q59 27 47 27ZM30 82L30 112L50 112Q64 110 64 96Q63 82 50 81Z'],'К':[101,'M0 2L31 0L30 52L62 1L97 0L60 66L101 138L66 140L35 86L31 92L31 139L1 137Z']};
function word(t,x,y,k,seed){const r=rng(seed),p=new Path2D(),base=new DOMMatrix([.996,-.087,-.13,1,x,y]).scale(k,k);let X=0;for(const c of t){const[w,d]=GL[c],g=.97+r()*.09;p.addPath(path(d),base.multiply(M(X,(r()-.5)*7-(g-1)*70,(r()-.5)*3.4,g)));X+=w*g+12}return p}
art('logo',()=>{const L=layer(1600,700),x=L.ctx,p=new Path2D();p.addPath(word('НІЧНА',255,132,1.5,3));p.addPath(word('ДОСТАВКА',165,402,1.5,8));
  // moon with painted halo
  const g=x.createRadialGradient(1165,235,150,1165,235,234);g.addColorStop(0,'rgba(255,214,130,0.7)');g.addColorStop(1,'rgba(255,190,110,0)');x.fillStyle=g;x.fillRect(800,0,800,700);
  part(L,ell(1165,235,196),C.moon,{round:60,line:9,ang:-.45,nz:.45});x.globalAlpha=.45;x.fillStyle='#d99a62';for(const[a,b,r]of[[1250,120,30],[1300,215,20],[1120,100,18],[1215,270,40],[1075,205,24],[1180,175,12]])x.fill(path(ell(a,b,r,r*.8)));x.globalAlpha=1;
  // letters on their own layer: extrude + paint
  const T=layer(1600,700),tx=T.ctx;tx.lineJoin='round';
  for(const[c,w]of[[INK,34],['#8c2338',8]])for(let i=0;i<=16;i++){tx.save();tx.translate(i*.75,i);tx.fillStyle=tx.strokeStyle=c;tx.lineWidth=w;tx.stroke(p);tx.fill(p,'evenodd');tx.restore()}
  part(T,p,[hex('#f0b01e'),hex('#ffefd2'),hex('#fffdf2')],{rule:'evenodd',line:7,round:17,vg:0,nz:.34,amb:.04,rim:0,ang:-.3});
  // slash: split the lettering along a line and shift halves
  const A=[30,585],B=[1585,135],ux=.9606,uy=-.278,cut=(s,dx,dy)=>{x.save();x.beginPath();x.moveTo(A[0]-200*ux,A[1]-200*uy);x.lineTo(B[0]+200*ux,B[1]+200*uy);x.lineTo(1800,s*3000);x.lineTo(-200,s*3000);x.closePath();x.clip();x.translate(dx,dy);x.setTransform(x.getTransform().multiply(new DOMMatrix().scale(1/S)));x.drawImage(T.cv,0,0);x.restore()};
  cut(-1,-9,-7);cut(1,9,7);
  const sl=(w,c)=>hl(L,A,[(A[0]+B[0])/2,(A[1]+B[1])/2+8],B,w,c,1,undefined,1.15);sl(38,INK);sl(23,'#5ad8ff');sl(12,'#ffffff');
  // parcel dangling on the last letter
  const m=M(1388,206,-4,.56);const f=new Path2D();f.addPath(path('M124 82Q128 48 164 44'),m);x.strokeStyle=INK;x.lineWidth=15;x.stroke(f);part(L,f,C.box,{stroke:7,line:0,round:4});part(L,'M38 90L212 84L218 226L42 230Z',C.box,{m,round:18,line:10});part(L,'M108 87L144 86L148 228L112 229Z',C.dark,{m,round:9,line:4});part(L,'M40 140L215 136L216 170L41 174Z',C.dark,{m,round:9,line:4});
  part(L,'M126 90Q70 84 74 56Q96 40 126 90Z',C.red,{m,round:8,line:6});part(L,'M126 90Q178 94 178 64Q156 48 126 90Z',C.red,{m,round:8,line:6});part(L,star(184,44,4,46,12),C.yel,{m,line:6,round:6,rim:0,amb:.25});
  kuwahara(L.cv,3);wobble(L.cv,1.6,9);return down(L.cv)});
