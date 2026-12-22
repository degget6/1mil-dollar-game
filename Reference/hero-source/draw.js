const INK='#1a1420';
function rng(s){return()=>{s=(s*16807)%2147483647;return s/2147483647}}
let R=rng(7),c;
function mix(a,b,t){const p=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16));a=p(a);b=p(b);return'#'+a.map((v,i)=>Math.round(v+(b[i]-v)*t).toString(16).padStart(2,'0')).join('')}
const sh=(k,t=.42)=>mix(k,'#2a1746',t), li=(k,t=.35)=>mix(k,'#fff1cf',t);
// smooth tapered limb through points [x,y,halfwidth]
function limb(P){const q=[];for(let i=0;i<P.length-1;i++){const a=P[Math.max(0,i-1)],b=P[i],d=P[i+1],e=P[Math.min(P.length-1,i+2)];
 for(let t=0;t<1;t+=.1){const f=k=>.5*(2*b[k]+(d[k]-a[k])*t+(2*a[k]-5*b[k]+4*d[k]-e[k])*t*t+(3*b[k]-a[k]-3*d[k]+e[k])*t*t*t);q.push([f(0),f(1),f(2)])}}
 q.push(P[P.length-1]);const L=[],Q=[];q.forEach((p,i)=>{const a=q[Math.max(0,i-1)],b=q[Math.min(q.length-1,i+1)];let x=b[0]-a[0],y=b[1]-a[1],l=Math.hypot(x,y)||1;L.push([p[0]-y/l*p[2],p[1]+x/l*p[2]]);Q.unshift([p[0]+y/l*p[2],p[1]-x/l*p[2]])});
 return new Path2D('M'+[...L,...Q].map(p=>p.map(v=>v.toFixed(1)).join(' ')).join('L')+'Z')}
const el=(x,y,rx,ry=rx,a=0)=>{const p=new Path2D();p.ellipse(x,y,rx,ry,a,0,7);return p};
const P=d=>typeof d==='string'?new Path2D(d):d;
function part(d,k,o={}){d=P(d);const s=o.s??12;c.strokeStyle=INK;c.lineJoin='round';c.lineCap='round';c.lineWidth=(o.w??5)*2;c.stroke(d);c.save();c.fillStyle=sh(k,o.dark??.42);c.fill(d);c.clip(d);
 c.save();c.translate(-s,-s*.55);c.fillStyle=k;c.fill(d);c.restore();
 // painterly strokes
 for(let i=0;i<(o.n??90);i++){const x=R()*700-20,y=R()*1000;c.globalAlpha=.05+R()*.09;c.strokeStyle=R()<.5?li(k,.5):sh(k,.55);c.lineWidth=3+R()*12;c.beginPath();c.moveTo(x,y);c.quadraticCurveTo(x+30,y-16+R()*20,x+50+R()*50,y-26+R()*20);c.stroke()}
 c.globalAlpha=1;c.save();c.translate(3,3);c.strokeStyle=li(k,.6);c.lineWidth=5;c.globalAlpha=.55;c.beginPath();
 c.globalCompositeOperation='source-atop';c.restore();
 if(o.in)o.in();c.restore();}
function line(d,w=4,k=INK,a=1){c.save();c.globalAlpha=a;c.strokeStyle=k;c.lineWidth=w;c.lineCap=c.lineJoin='round';c.stroke(P(d));c.restore()}
function fill(d,k,a=1){c.save();c.globalAlpha=a;c.fillStyle=k;c.fill(P(d));c.restore()}
function at(x,y,r,f,s=1){c.save();c.translate(x,y);c.rotate(r);c.scale(s,s);f();c.restore()}
function stripes(k,y0,y1,st,h,sk=0){for(let y=y0;y<y1;y+=st)fill(`M-20 ${y}L700 ${y+sk}L700 ${y+h+sk}L-20 ${y+h}Z`,k)}
function skate(x,y,r,k,k2,w){at(x,y,r,()=>{
 for(const q of[-26,40]){part(el(q,50,17),w,{s:5,n:0});fill(el(q,50,6),INK)}
 part('M-46 26L66 26L60 38L-40 38Z','#8d93a6',{s:3,n:0,w:4});
 part('M-34 -62C-14 -70 14 -70 28 -62L32 -22C52 -16 74 -8 74 24L-44 24C-48 -4 -38 -30 -34 -62Z',k,{s:9,n:0,in(){fill('M36 -24C60 -20 90 0 80 30L40 30C50 8 46 -8 36 -24Z',k2);fill('M-60 12L90 12L90 30L-60 30Z',k2)}});
 for(let i=0;i<4;i++)line(`M2 ${-50+i*12}L28 ${-46+i*12}`,4,'#fff4dc')})}
function parcel(x,y,r,s,k,t){at(x,y,r,()=>{
 part('M-44 -34L30 -40L48 -26L48 34L-26 42L-44 28Z',k,{s:0,n:0,in(){fill('M30 -40L48 -26L48 34L34 38Z',sh(k,.35));fill('M-10 -40L8 -40L12 44L-6 44Z',t);fill('M-60 -4L60 -10L60 6L-60 12Z',t)}});
 line('M10 -38C14 -62 34 -60 36 -74',5,'#6b4a2f');fill('M36 -96L42 -80L58 -80L46 -70L52 -54L37 -63L22 -54L27 -70L14 -78L30 -80Z','#ffcf3d');fill(el(37,-73,7),'#fff8dc')},s)}
function hand(x,y,r,k,f=1){at(x,y,r,()=>{c.scale(f,1);part('M-17 -4C-18 -20 -6 -26 8 -24C22 -22 26 -8 22 6C18 20 2 24 -8 18C-16 14 -17 6 -17 -4Z',k,{s:5,n:0,w:4});line('M4 -22C10 -14 10 -8 6 -4M14 -18C18 -10 17 -4 13 0',3)})}
function face(o){const S=o.skin;
 part('M302 246L354 246L356 292C340 306 314 306 300 292Z',S,{s:16,n:0,w:4});
 part('M268 176C266 122 396 118 396 178C396 214 380 244 344 262C332 268 322 264 312 256C284 238 270 212 268 176Z',S,{s:9,n:0});
 // eyes
 const eye=(x,w,f)=>{fill(`M${x-w} 196C${x-w*.5} 178 ${x+w*.6} 178 ${x+w} 194C${x+w*.6} 208 ${x-w*.5} 210 ${x-w} 196Z`,'#fffaf0');fill(el(x+3,194,8,10),o.eye);fill(el(x+3,195,4,6),INK);fill(el(x+6,190,2.6),'#fff');line(`M${x-w-2} 196C${x-w*.5} 176 ${x+w*.6} 176 ${x+w+3} 192`,5)};
 eye(306,17);eye(364,15);
 line('M286 170C298 158 312 160 322 168',6,o.brow);line('M350 164C360 152 374 152 384 160',6,o.brow);
 line('M340 200C346 212 346 216 336 218',3.5,sh(S,.6));
 fill('M310 230C328 238 350 236 368 222C364 244 326 254 310 230Z','#5a1730');fill('M314 232C330 238 350 236 365 225L362 231C348 241 328 242 317 236Z','#fffaf0');line('M308 229C328 239 350 236 370 220',4);
 c.save();c.filter='blur(4px)';fill(el(290,214,13,8),o.blush,.5);fill(el(378,210,11,8),o.blush,.5);c.restore()}
