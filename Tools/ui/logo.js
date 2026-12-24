// own hand-cut letters, cap height 140
const GL={'V':[104,'M0 2L33 0L53 92L71 1L104 0L69 140L35 139Z'],'E':[82,'M1 2L80 0L79 30L31 32L31 55L70 54L69 83L31 84L31 110L82 108L81 139L0 140Z'],'S':[92,'M88 42L59 46Q57 27 45 27Q32 28 32 39Q33 50 52 56Q92 67 92 101Q90 142 47 142Q2 141 0 95L30 92Q32 114 47 114Q61 113 61 102Q60 91 42 85Q3 74 3 40Q5 -2 46 -2Q86 -1 88 42Z'],
'P':[93,'M0 2L50 0Q94 2 93 46Q91 92 48 92L31 92L32 139L1 140ZM30 29L31 65L47 64Q62 62 62 46Q61 29 47 28Z'],'R':[98,'M0 2L50 0Q93 2 92 44Q90 70 70 81L98 137L65 140L41 87L31 87L32 139L1 140ZM30 29L31 61L47 60Q61 58 61 44Q60 29 47 28Z'],'L':[78,'M0 2L31 0L31 109L78 107L77 139L0 140Z'],'A':[108,'M34 2L72 0L108 138L74 140L69 112L38 114L32 139L0 137ZM53 40L44 88L64 87Z'],
'T':[98,'M0 3L98 0L96 32L65 33L64 140L33 138L34 34L1 35Z'],'N':[100,'M0 3L33 0L69 82L68 2L99 0L98 139L66 140L30 60L31 139L1 140Z'],'I':[34,'M2 2L34 0L32 140L0 137Z'],'G':[99,'M97 46L67 50Q65 28 50 28Q31 29 31 70Q31 112 51 112Q66 111 67 95L50 95L51 68L99 67L98 139L76 140L73 128Q63 142 47 142Q0 140 0 70Q0 -2 51 -2Q93 -1 97 46Z'],'H':[97,'M0 4L31 0L30 52L66 49L66 2L97 0L95 140L64 137L65 80L30 83L31 140L1 138Z']};
function word(t,x,y,k,seed){const r=rng(seed),p=new Path2D(),base=new DOMMatrix([.996,-.087,-.13,1,x,y]).scale(k,k);let X=0;for(const c of t){if(c==' '){X+=52;continue}const[w,d]=GL[c],g=.97+r()*.09;p.addPath(path(d),base.multiply(M(X,(r()-.5)*7-(g-1)*70,(r()-.5)*3.4,g)));X+=w*g+12}return p}
art('logo',()=>{const L=layer(1600,700),x=L.ctx,p=new Path2D();p.addPath(word('VESPER',150,150,1.72,3));p.addPath(word('LAST NIGHT',235,448,1.24,8));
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
  kuwahara(L.cv,3);wobble(L.cv,1.6,9);return down(L.cv)});
