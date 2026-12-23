using System; using System.Linq; using System.Collections.Generic; using UnityEngine; using Night;
// Small assertions for the park. Run: run.sh check -f balance.json (any mode of the park: it is switched here).
static class ParkCheck {
 const float ARRIVE=100; // health over the armour share of the weakest hero who came to the park in the final runs
 static void Need(bool ok,string what){ if(!ok) throw new Exception("CHECK FAILED: "+what); Console.WriteLine("ok: "+what); }
 public static void Run(string json,CityMap[] maps){
  var b=Balance.Parse(json); var map=maps[3]; var flow=new Flow(map); float full=ARRIVE;
  Need(b.levels.Length==5&&b.levels[3].extra.Length==4&&b.levels[3].extra.Sum(x=>x.share)<.35f&&b.levels[4].extra[0].role==Sim.Leaper,"five places, the park and the moon have their own enemies");
  for(int k=0;k<5;k++){ bool last=k==4; var q=new Sim(b,map,1,flow,k){God=true}; q.EN=0; q.Pos=q.DoorPos; q.BossAsleep=true; q.Add(4,q.DoorPos,false); q.E[0].Mode=-1; q.Tick(.02f,default); q.SafeT=99; q.E[q.BossIndex].Hp=0; q.Tick(.02f,default); Need(q.LastStage==last&&q.BossDead&&q.DoorOpen==!last&&q.Hunting==last,"place "+(k+1)+": door after its boss "+q.DoorOpen); }
  { var q=new Sim(b,map,1,flow,4); q.BossAsleep=false; q.BossDead=true; float h0=q.HpMul; q.HuntT=600; float h1=q.HpMul; q.HuntT=1200; Need(h1>h0*4&&q.HpMul/h1>h1/h0,$"after the last boss strength doubles faster and faster: x{h1/h0:0.0} in ten minutes, x{q.HpMul/h0:0} in twenty"); }
  // a street with one enemy; the hero does what is asked, the crowd never comes
  Sim One(int role,int type,Vector2 at){ var s=new Sim(b,map,31,flow,3); s.EN=0; s.BossAsleep=false; s.Add(type,s.Pos+at,false); if(role>0) s.SetRole(0,role); s.E[0].Cool=0; s.E[0].Hp=s.E[0].MaxHp=1e9f; s.S[(int)Stat.Regen]=0; return s; }
  Vector2 open=default; { var s=new Sim(b,map,31,flow,3); float far=0; for(int k=0;k<16;k++){ var d=new Vector2(MathF.Sin(k*.3927f),MathF.Cos(k*.3927f)); float r=map.Ray(s.Pos,d,25,CityMap.Blocked); if(r>far){far=r;open=d;} } } Vector2 face=open;
  void Go(Sim s,float t,Func<Sim,Input2> f,Action<Sim> each=null){ for(float a=0;a<t;a+=.02f){ for(int i=1;i<s.EN;i++) s.E[i].Hp=-999; s.Tick(.02f,f(s)); while(s.Phase==Phase.Cards) s.Pick(0); if(s.Phase==Phase.Shop) s.LeaveShop(); each?.Invoke(s); s.Events.Clear(); } }
  Input2 Stay(Sim s)=>new Input2{Look=face};
  // every marked blow: who stays is hit, who walks out or (where it helps) jumps is not, the mark is seen long before
  foreach(var (role,type,at,by,jump,name) in new[]{(Sim.Stilt,0,2.5f,8,true,"stilts"),(Sim.Balloon,1,1.5f,11,false,"balloon"),(0,2,1.5f,2,true,"strongman")}){
   float seen=-1,hit=-1,t=0; var s=One(role,type,open*at); Go(s,4,Stay,q=>{ t+=.02f; if(seen<0&&q.Warns.Count>0) seen=t; if(hit<0&&q.Events.Exists(e=>e.Kind==Ev.PlayerHurt)) hit=t; }); Need(seen>0&&hit-seen>.6f&&s.HurtBy[by]>0,$"{name}: the mark is seen {hit-seen:0.00} s ahead, who stays is hit for {s.HurtBy[by]:0}");
   s=One(role,type,open*at); s.S[(int)Stat.SwordDmg]=0; float left=-1; Go(s,2.4f,q=>{ if(q.Warns.Count>0||left>=0) left=Math.Max(left,0); return new Input2{Move=left>=0?open*-1:default}; }); Need(s.HurtBy[by]==0,name+": who walks out of the mark is safe");
   bool hop=false; s=One(role,type,open*at); Go(s,2.4f,q=>{ bool now=!hop&&q.Warns.Count>0&&q.Warns[0].Max-q.Warns[0].T<.35f; hop|=now; return new Input2{Jump=now}; }); Need((s.HurtBy[by]==0)==jump,name+(jump?": a jump clears it":": a jump does not help")); }
  { var s=One(Sim.Balloon,1,open*1.5f); s.E[0].Hp=1; Go(s,2,Stay); Need(s.HurtBy[11]==0&&s.EN>0&&s.Kills>0||s.Kills>0&&s.HurtBy[11]==0,"a balloon clown killed in time does not burst"); }
  // the doll
  { var s=One(Sim.Doll,1,open*12); var p0=s.E[0].Pos; Go(s,2,Stay); Need((s.E[0].Pos-p0).magnitude<.3f&&s.E[0].Mode==1,"a doll stands while she looks at it"); Go(s,1.2f,_=>new Input2{Look=open*-1}); Need((s.E[0].Pos-s.Pos).magnitude<9,"it runs when she turns away"); Go(s,4,_=>new Input2{Look=open*-1}); Need(s.HurtBy[10]>0,"and strikes from behind"); }
  // the moon
  { Sim M(){ var s=new Sim(b,map,31,flow,4); s.EN=0; s.BossAsleep=false; s.Add(1,s.Pos+open*8,false); s.SetRole(0,Sim.Leaper); s.E[0].Cool=0; s.E[0].Hp=s.E[0].MaxHp=1e9f; return s; }
   float seen=-1,hit=-1,t=0; var s=M(); Go(s,4,Stay,q=>{ t+=.02f; if(seen<0&&q.Warns.Count>0) seen=t; if(hit<0&&q.Events.Exists(e=>e.Kind==Ev.PlayerHurt)) hit=t; }); Need(seen>0&&hit-seen>1&&s.HurtBy[13]>0,$"leaper: marked {hit-seen:0.00} s ahead");
   s=M(); bool ran=false; Go(s,2.5f,q=>{ ran|=q.Warns.Count>0; return new Input2{Move=ran?open*-1:default}; }); Need(s.HurtBy[13]==0,"leaper: who walks out of the circle is safe");
   s=M(); s.EN=0; float high=0,air=0; bool first=true; for(float a=0;a<3;a+=.02f){ s.EN=0; s.Tick(.02f,new Input2{Jump=first}); first=false; high=MathF.Max(high,s.Air); if(!s.Grounded) air+=.02f; } Need(high>5&&high<6.2f&&air>1.5f&&air<1.9f,$"a jump on the moon: {high:0.0} m, {air:0.0} s"); }
  // the mime
  { Sim M(){ var s=One(Sim.Mime,0,open*8); s.S[(int)Stat.SwordDmg]=0; return s; } var run=new Input2{Move=open};
   float Way(Func<Sim,Input2> f,out int hits,out int broken){ var s=M(); var from=s.Pos; int h=0,br=0; Go(s,1.5f,q=>{ q.E[0].Pos=q.Pos+open*8; return f(q); },q=>{ h+=q.Events.Count(e=>e.Kind==Ev.WallHit); br+=q.Events.Count(e=>e.Kind==Ev.WallBreak); }); hits=h; broken=br; return (s.Pos-from).magnitude; }
   float stop=Way(_=>run,out int bumps,out _), dash=Way(q=>q.Walls.Count>0&&q.Walls[0].T>.9f?new Input2{Move=open,Dash=true}:run,out _,out int torn), leap=Way(q=>new Input2{Move=open,Jump=q.Walls.Count>0&&q.Walls[0].T>.35f},out _,out _);
   Need(bumps>0&&stop<7&&dash>stop+1&&torn>0&&leap>stop+1,$"a wall of a mime stops who runs ({stop:0.0} m), a dash breaks it ({dash:0.0}), a jump passes ({leap:0.0})");
   var s2=M(); Go(s2,1,q=>run); Need(s2.Walls.Count==1,"one mime, one wall"); s2.E[0].Hp=0; Go(s2,.1f,Stay); Need(s2.Walls.Count==0,"the wall falls with its mime"); }
  // candy
  { var s=One(0,3,open*7); bool stuck=false; float slow=99; Go(s,6,q=>new Input2(),q=>stuck|=q.StickT>0); Need(stuck,"candy sticks"); s.StickT=1; for(int k=0;k<20;k++) s.Tick(.02f,new Input2{Move=open*-1}); slow=s.Vel.magnitude; s.Tick(.02f,new Input2{Move=open*-1,Dash=true}); Need(slow<b.hero.speed*.7f&&s.StickT<=0,"it slows her, a dash tears her free"); }
  // the Director: everything he does is marked, nothing kills a fresh hero, the light goes out once
  { var s=One(0,4,open*7); s.E[0].Mode=0; s.BossIndex=0; s.S[(int)Stat.MaxHp]=1e6f; s.Hp=1e6f; int dark=0,rides=0,whips=0; float early=9; var marks=new Dictionary<int,float>(); s.E[0].MaxHp=1e9f; float t=0,since=-1;
   Go(s,90,_=>new Input2{Move=new Vector2(MathF.Sin(t),MathF.Cos(t))},q=>{ t+=.02f; q.S[(int)Stat.SwordDmg]=0; if(t>30) q.E[0].Hp=4e8f; if(q.Warns.Any(w=>w.Kind==1&&w.Len==q.Chief.whip)){ if(since<0) since=t; } foreach(var e in q.Events){ if(e.Kind==Ev.LightsOut) dark++; if(e.Kind==Ev.Ride) rides++; if(e.Kind==Ev.Whip){ whips++; early=Math.Min(early,t-since); since=-1; } } });
   Need(dark==1&&rides>8&&whips>3&&early>.35f,$"the Director: light out {dark} time, rides {rides}, whip {whips}, warned {early:0.00} s ahead at the least"); }
  // the hardest single blow on arrival, against a hero without any cards for health
  { var s=new Sim(b,map,1,flow,3); float add=0; foreach(var k in Enumerable.Range(0,3)) add=(add*(k==0?0:b.levels[k].relief))+b.levels[k].climb; float heat=add*b.levels[3].relief; float mul=(1+MathF.Pow(b.run.dmgPerMin*heat,b.run.dmgPow))*MathF.Pow(2,heat/b.run.dmgDouble); var all=b.levels[3].enemies.Concat(b.levels[3].extra).Select(e=>(e.name,e.dmg*mul)).Append(("удар чемпіона",b.levels[3].enemies[2].dmg*b.run.championDmg*mul)).ToArray();
   Console.WriteLine($"strength on arrival when each place is left at danger 1: {heat:0.0}, damage x{mul:0.0}: "+string.Join(", ",all.Select(x=>$"{x.Item1} {x.Item2:0}"))); Need(all.Max(x=>x.Item2)<full,$"no single blow on arrival kills the weakest hero who gets here, {full:0} health with her armour"); }
  // a save in the park comes back
  { var s=new Sim(b,map,5,flow,3); var bot=new Bot(s,2,5); for(int k=0;k<900;k++){ s.S[(int)Stat.MaxHp]=1e6f; s.Hp=1e6f; s.Tick(.034f,bot.Step(.034f)); s.Events.Clear(); } while(s.Phase!=Phase.Running){ s.LeaveShop(); s.Pick(0); } var text=s.Save(); var z=new Sim(b,map,9,flow,3); z.Restore(SaveFile.Parse(text)); Need(z.Heat==s.Heat&&z.Level==s.Level&&z.EN>=s.EN*.8f,"a run in the park is saved and taken up again"); }
  { var s=new Sim(Balance.Parse(json),maps[4],7,new Flow(maps[4]),4); s.BossDead=true; bool ok=true; foreach(float min in new[]{10f,45f,90f,300f}){ s.HuntT=min*60; ok&=float.IsFinite(s.HpMul)&&float.IsFinite(s.DmgMul)&&s.DmgMul>1; s.Hp=100; s.SafeT=0; s.HurtT=0; s.Hurt(10*s.DmgMul,s.Pos+Vector2.right,0); ok&=!float.IsNaN(s.Hp); if(min>40) ok&=s.Hp<=0; Console.WriteLine($"   hunt {min} min: hp x{s.HpMul:0.0e0} blow x{s.DmgMul:0.0e0}, left {s.Hp:0.0e0}"); } Need(ok,"however long the hunt, the numbers stay numbers and a blow still kills"); }
  { var s=new Sim(Balance.Parse(json),maps[4],7,new Flow(maps[4]),4); s.BossAsleep=false; s.BossDead=true; s.S[(int)Stat.Evade]=1e6f; s.S[(int)Stat.Armor]=1e6f; s.S[(int)Stat.Regen]=s.S[(int)Stat.MaxHp]*.2f; float end=b.hunt.ringFrom+b.hunt.ringTime+15; while(s.Phase!=Phase.Lost&&s.HuntT<end*60){ s.SafeT=9; s.Tick(.05f,default); while(s.Phase==Phase.Cards) s.Pick(0); s.Events.Clear(); } Need(s.Phase==Phase.Lost&&s.LastHurt==14,$"the dust ends the hunt of a hero no blow can touch who heals a fifth of her health a second: {s.HuntT/60:0.0} min"); }
  Console.WriteLine("all park checks passed");
 }
}
