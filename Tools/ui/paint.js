// Small painterly engine: shape mask -> fake volume light -> 3 paint bands with bristle noise -> Kuwahara -> ink outline.
const S=2, INK='#14121f';
const hex=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16));
const mix=(a,b,t)=>[a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t];
const css=(c,a=1)=>`rgba(${c[0]|0},${c[1]|0},${c[2]|0},${a})`;
const ss=(a,b,x)=>{x=Math.min(1,Math.max(0,(x-a)/(b-a)));return x*x*(3-2*x)};
function rng(s){return()=>{s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296}}
const TAB=(()=>{const r=rng(7),a=new Float32Array(65536);for(let i=0;i<65536;i++)a[i]=r();return a})();
function noise(x,y){const X=Math.floor(x),Y=Math.floor(y);let u=x-X,v=y-Y;u=u*u*(3-2*u);v=v*v*(3-2*v);
  const a=(Y&255)<<8,b=((Y+1)&255)<<8,p=X&255,q=(X+1)&255;
  return (TAB[a|p]*(1-u)+TAB[a|q]*u)*(1-v)+(TAB[b|p]*(1-u)+TAB[b|q]*u)*v}
// bristle noise: long along `ang`, thin across
function bn(x,y,ang,len,wid,seed=0){const c=Math.cos(ang),s=Math.sin(ang),u=x*c+y*s,v=-x*s+y*c;
  return .6*noise(u/len+seed*17.3,v/wid+seed*5.1)+.4*noise(u/len*2.3+seed*3.7+40,v/wid*2.6+90)}
const cvs=(w,h)=>{const c=document.createElement('canvas');c.width=w;c.height=h;return c};
const layer=(w,h,pad=0)=>{w+=pad*2;h+=pad*2;const cv=cvs(w*S,h*S),ctx=cv.getContext('2d',{willReadFrequently:true});ctx.scale(S,S);ctx.translate(pad,pad);ctx.lineJoin=ctx.lineCap='round';return{w,h,cv,ctx,pad}};
const path=d=>d instanceof Path2D?d:new Path2D(d);
const M=(x=0,y=0,rot=0,sx=1,sy=sx)=>new DOMMatrix().translate(x,y).rotate(rot).scale(sx,sy);
const poly=(...p)=>'M'+p.map(q=>q.map(v=>v.toFixed(2)).join(' ')).join('L')+'Z';
const ell=(x,y,rx,ry=rx)=>`M${x-rx} ${y}A${rx} ${ry} 0 1 1 ${x+rx} ${y}A${rx} ${ry} 0 1 1 ${x-rx} ${y}Z`;
const box=(x,y,w,h,r=0)=>{const p=new Path2D();p.roundRect(x,y,w,h,r);return p};
function star(x,y,n,R,r,rot=-90){const p=[];for(let i=0;i<n*2;i++){const a=(rot+i*180/n)*Math.PI/180,q=i%2?r:R;p.push([x+Math.cos(a)*q,y+Math.sin(a)*q])}return poly(...p)}
// tapered arc blade, angles in degrees
function arc(x,y,R,a0,a1,th,k=.7){const o=[],n=[];for(let i=0;i<=40;i++){const t=i/40,a=(a0+(a1-a0)*t)*Math.PI/180,q=R-th*Math.pow(Math.sin(Math.PI*t),k);
  o.push([x+Math.cos(a)*R,y+Math.sin(a)*R]);n.unshift([x+Math.cos(a)*q,y+Math.sin(a)*q])}return poly(...o,...n)}
// ramp = [shadow, mid, light]
const ramp=(c,d=.5,l=.5)=>{c=hex(c);return[mix(c,[48,18,72],d),c,mix(c,[255,244,214],l)]};
const C={red:ramp('#e2452b',.5,.4),wine:ramp('#a32a45',.5,.32),yel:[hex('#b8641c'),hex('#f0b01e'),hex('#ffe27a')],gold:[hex('#8f4f20'),hex('#e0a02a'),hex('#ffe08a')],
 steel:[hex('#6a76a8'),hex('#c3cdea'),hex('#ffffff')],dark:[hex('#1f1b30'),hex('#3a3557'),hex('#6a6d9c')],cream:[hex('#c99a7c'),hex('#ffefd2'),hex('#fffaf0')],
 cyan:[hex('#2560b4'),hex('#5ad8ff'),hex('#d6f8ff')],teal:[hex('#1c6a80'),hex('#3fc4b8'),hex('#c0fff0')],vio:[hex('#3d2468'),hex('#8a5bd0'),hex('#cfaeff')],
 grn:[hex('#2b6048'),hex('#63b04c'),hex('#c6f07a')],zom:[hex('#40604e'),hex('#86ab6c'),hex('#d2ec9c')],box:[hex('#8a5038'),hex('#d99a58'),hex('#ffd596')],
 moon:[hex('#d79a62'),hex('#ffe3a4'),hex('#fffbe8')],blue:[hex('#2b2f78'),hex('#4f6fd0'),hex('#a4c4ff')],skin:[hex('#c07c70'),hex('#f4c6a6'),hex('#ffe9d2')],blood:[hex('#5c1030'),hex('#c01f38'),hex('#ff6a58')]};
let SEED=1;
function part(L,d,R,o={}){
  const {line=5,round=13,ang=-.7,m,stroke,amb=0,rule='nonzero',rim=.5,vg=.12,nz=.3,ink=INK}=o,seed=SEED++;
  let p=path(d);if(m){const q=new Path2D();q.addPath(p,m);p=q}
  const W=L.cv.width,H=L.cv.height,mk=layer(L.w-L.pad*2,L.h-L.pad*2,L.pad),x=L.ctx;
  x.save();x.strokeStyle=x.fillStyle=ink;
  if(line){x.lineWidth=(stroke||0)+line*2;x.stroke(p);if(!stroke)x.fill(p,rule)}
  x.restore();
  mk.ctx.fillStyle=mk.ctx.strokeStyle='#fff';if(stroke){mk.ctx.lineWidth=stroke;if(o.cap)mk.ctx.lineCap=o.cap;mk.ctx.stroke(p)}else mk.ctx.fill(p,rule);
  const id=mk.ctx.getImageData(0,0,W,H),A=id.data;
  const bl=cvs(W,H),b=bl.getContext('2d');b.filter=`blur(${round*S*.55}px)`;b.drawImage(mk.cv,0,0);const B=b.getImageData(0,0,W,H).data;
  let x0=W,x1=0,y0=H,y1=0;for(let y=0;y<H;y++)for(let i=0;i<W;i++)if(A[(y*W+i)*4+3]){if(i<x0)x0=i;if(i>x1)x1=i;if(y<y0)y0=y;if(y>y1)y1=y}
  const st=3,k=round*S*.55*2.5/(2*st*255),at=(X,Y)=>B[(Math.min(H-1,Math.max(0,Y))*W+Math.min(W-1,Math.max(0,X)))*4+3];
  for(let y=y0;y<=y1;y++)for(let i=x0;i<=x1;i++){const q=(y*W+i)*4;if(!A[q+3])continue;
    const gx=(at(i+st,y)-at(i-st,y))*k,gy=(at(i,y+st)-at(i,y-st))*k,lam=gx*.55+gy*.83,X=i/S,Y=y/S;
    const n=bn(X,Y,ang,46,7,seed)-.5,v=.55+amb+.5*lam+vg*(1-2*(y-y0)/(y1-y0+1))+nz*n;
    let c=mix(R[0],R[1],ss(.36,.44,v));c=mix(c,R[2],ss(.74,.82,v)*.9);
    c=mix(c,R[0],Math.max(0,bn(X,Y,ang+.25,60,10,seed+3)-.62)*.9);
    if(rim)c=mix(c,[157,180,255],ss(.55,.95,-lam)*rim*.75);
    A[q]=c[0];A[q+1]=c[1];A[q+2]=c[2]}
  mk.ctx.putImageData(id,0,0);x.save();x.setTransform(1,0,0,1,0,0);if(o.alpha)x.globalAlpha=o.alpha;x.drawImage(mk.cv,0,0);x.restore();return L}
// tapered highlight stroke through points (quadratic if 3 points)
function hl(L,a,b,c,w=9,col='#fffbe8',al=.92,m,tp=.6){const o=[],n=[];for(let i=0;i<=24;i++){const t=i/24,u=1-t,X=u*u*a[0]+2*u*t*b[0]+t*t*c[0],Y=u*u*a[1]+2*u*t*b[1]+t*t*c[1];
  let dx=2*u*(b[0]-a[0])+2*t*(c[0]-b[0]),dy=2*u*(b[1]-a[1])+2*t*(c[1]-b[1]);const l=Math.hypot(dx,dy)||1,r=w/2*Math.pow(Math.sin(Math.PI*(.06+.88*t)-(tp>1?.06*Math.PI*(1-2*t):0)),tp);dx/=l;dy/=l;o.push([X-dy*r,Y+dx*r]);n.unshift([X+dy*r,Y-dx*r])}
  let p=path(poly(...o,...n));if(m){const q=new Path2D();q.addPath(p,m);p=q}L.ctx.save();L.ctx.globalAlpha=al;L.ctx.fillStyle=col;L.ctx.fill(p);L.ctx.restore()}
// dry brush stroke: bundle of bristles
function brush(x,pts,w,col,al=1,seed=1,dry=.35){const r=rng(seed*7919),[a,b,c]=pts,n=Math.ceil(w/1.3);x.save();x.lineCap='round';x.strokeStyle=col;
  const at=t=>{const u=1-t;return[u*u*a[0]+2*u*t*b[0]+t*t*c[0],u*u*a[1]+2*u*t*b[1]+t*t*c[1]]};
  for(let i=0;i<n;i++){const f=(i+.5)/n*2-1,off=f*w/2,e=Math.pow(Math.abs(f),3);let t0=r()*.05+e*.06,t1=1-r()*r()*dry-e*.1;x.globalAlpha=al*(.55+.45*r())*(r()<dry*.35?.3:1);x.lineWidth=1.2+r()*1.8;x.beginPath();
    for(let j=0;j<=16;j++){const t=t0+(t1-t0)*j/16,p=at(t),q=at(Math.min(1,t+.01)),g=at(Math.max(0,t-.01));let dx=q[0]-g[0],dy=q[1]-g[1];const l=Math.hypot(dx,dy)||1,s=off*(.75+.25*Math.sin(Math.PI*Math.min(1,t*1.2+.15)));x.lineTo(p[0]-dy/l*s,p[1]+dx/l*s)}x.stroke()}x.restore()}
function kuwahara(cv,r){const x=cv.getContext('2d',{willReadFrequently:true}),W=cv.width,H=cv.height,I=x.getImageData(0,0,W,H),s=I.data,out=new Uint8ClampedArray(s.length);
  // summed-area tables, premultiplied
  const w1=W+1,T=[0,1,2,3,4].map(()=>new Float64Array(w1*(H+1)));
  for(let y=0;y<H;y++){const a=[0,0,0,0,0];for(let i=0;i<W;i++){const q=(y*W+i)*4,al=s[q+3]/255,R=s[q]*al,G=s[q+1]*al,B=s[q+2]*al,l=.3*R+.59*G+.11*B+s[q+3]*.5;
    const v=[R,G,B,s[q+3],l*l];for(let k=0;k<5;k++){a[k]+=v[k];T[k][(y+1)*w1+i+1]=T[k][y*w1+i+1]+a[k]}}}
  const sum=(k,x0,y0,x1,y1)=>T[k][y1*w1+x1]-T[k][y0*w1+x1]-T[k][y1*w1+x0]+T[k][y0*w1+x0];
  for(let y=0;y<H;y++)for(let i=0;i<W;i++){let best=1e18,o=[0,0,0,0];for(let k=0;k<4;k++){const x0=Math.max(0,k&1?i:i-r),x1=Math.min(W,(k&1?i+r:i)+1),y0=Math.max(0,k&2?y:y-r),y1=Math.min(H,(k&2?y+r:y)+1),n=(x1-x0)*(y1-y0);
      const R=sum(0,x0,y0,x1,y1)/n,G=sum(1,x0,y0,x1,y1)/n,B=sum(2,x0,y0,x1,y1)/n,A=sum(3,x0,y0,x1,y1)/n,l=.3*R+.59*G+.11*B+A*.5,v=sum(4,x0,y0,x1,y1)/n-l*l;if(v<best){best=v;o=[R,G,B,A]}}
    const q=(y*W+i)*4,a=o[3]/255||1;out[q]=o[0]/a;out[q+1]=o[1]/a;out[q+2]=o[2]/a;out[q+3]=o[3]}
  I.data.set(out);x.putImageData(I,0,0)}
function wobble(cv,amp,seed){const x=cv.getContext('2d'),W=cv.width,H=cv.height,I=x.getImageData(0,0,W,H),s=I.data,O=x.createImageData(W,H),o=O.data;
  for(let y=0;y<H;y++)for(let i=0;i<W;i++){const u=i/S,v=y/S,dx=((noise(u/38+seed,v/38)-.5)*2*amp+(noise(u/7,v/7+seed)-.5)*amp*.5)*S,dy=((noise(u/38,v/38+seed+50)-.5)*2*amp+(noise(u/7+80,v/7)-.5)*amp*.5)*S;
    const X=Math.min(W-1.01,Math.max(0,i+dx)),Y=Math.min(H-1.01,Math.max(0,y+dy)),a=X|0,b=Y|0,f=X-a,g=Y-b,q=(b*W+a)*4,w=[(1-f)*(1-g),f*(1-g),(1-f)*g,f*g],Q=[q,q+4,q+W*4,q+W*4+4];let A=0,R=0,G=0,B=0;
    for(let k=0;k<4;k++){const al=s[Q[k]+3]*w[k];A+=al;R+=s[Q[k]]*al;G+=s[Q[k]+1]*al;B+=s[Q[k]+2]*al}const z=(y*W+i)*4;if(A){o[z]=R/A;o[z+1]=G/A;o[z+2]=B/A;o[z+3]=A}}
  x.putImageData(O,0,0)}
function outlined(cv,r,col=INK){const W=cv.width,H=cv.height,t=cvs(W,H),x=t.getContext('2d');for(let ring of[1,.5])for(let i=0;i<40;i++){const a=i/40*Math.PI*2;x.drawImage(cv,Math.cos(a)*r*S*ring,Math.sin(a)*r*S*ring)}
  x.globalCompositeOperation='source-in';x.fillStyle=col;x.fillRect(0,0,W,H);x.globalCompositeOperation='source-over';x.drawImage(cv,0,0);return t}
function down(cv){const o=cvs(cv.width/S,cv.height/S),x=o.getContext('2d');x.imageSmoothingQuality='high';x.drawImage(cv,0,0,o.width,o.height);return o}
// scale painted content to fill a size x size icon, leaving room for ink
function fit(L,size,m){const W=L.cv.width,H=L.cv.height,A=L.ctx.getImageData(0,0,W,H).data;let x0=W,x1=0,y0=H,y1=0;for(let y=0;y<H;y++)for(let i=0;i<W;i++)if(A[(y*W+i)*4+3]>40){if(i<x0)x0=i;if(i>x1)x1=i;if(y<y0)y0=y;if(y>y1)y1=y}
  const N=layer(size,size),k=Math.min(1.35,(size-m*2)*S/Math.max(x1-x0,y1-y0)),x=N.ctx;x.setTransform(1,0,0,1,0,0);x.imageSmoothingQuality='high';x.drawImage(L.cv,size*S/2-(x0+x1)/2*k,size*S/2-(y0+y1)/2*k,W*k,H*k);return N}
function finish(L,{ink=9,kw=3,wob=1.3}={}){if(kw)kuwahara(L.cv,kw);let c=ink?outlined(L.cv,ink):L.cv;if(wob)wobble(c,wob,SEED%31);return down(c)}
// full-canvas shader: fn(x,y)->[r,g,b,a 0..1]
function shade(L,fn){const W=L.cv.width,H=L.cv.height,x=L.ctx,I=x.createImageData(W,H),d=I.data;for(let y=0;y<H;y++)for(let i=0;i<W;i++){const c=fn((i+.5)/S,(y+.5)/S),q=(y*W+i)*4;d[q]=c[0];d[q+1]=c[1];d[q+2]=c[2];d[q+3]=c[3]*255}x.putImageData(I,0,0)}
const OUT={};const art=(n,f)=>OUT[n]=f;
function run(){const re=new RegExp(decodeURIComponent(location.search.slice(1))||'.');let h='';for(const n in OUT)if(re.test(n)){SEED=[...n].reduce((a,c)=>a*31+c.charCodeAt(0)|0,7)&1023;h+=`<i id="${n}">${OUT[n]().toDataURL('image/png').split(',')[1]}</i>\n`}document.body.innerHTML=h}
