using System; using System.Linq; using Night;
static class Extra {
 public static void Run(string mode,string json,CityMap map,int runs,int seed,int[] sk,Func<string,string,string> A){
  var b=Balance.Parse(json); string only=A("only",""); var ids=only!=""?only.Split(','):mode=="nodes"?b.nodes.Skip(1).Select(n=>n.id).ToArray():new[]{"none"}.Concat(b.stats.Select(x=>x.id)).Concat(b.skills.Select(x=>x.id)).ToArray();
  if(mode=="branch") ids=new[]{"1","2","3"};
  foreach(var id in ids){ Bench.R[] r;
   if(mode=="branch") r=Bench.Many(json,map,sk[0],runs,seed,(s,t)=>t.Branch=int.Parse(id));
   else if(mode=="cards") r=Bench.Many(json,map,sk[0],runs,seed,(s,t)=>t.Prefer=id);
   else { float at=float.Parse(A("at","60")); int dose=int.Parse(A("dose","3")); r=Bench.Many(json,map,sk[0],runs,seed,null,at,s=>{ if(id=="none") return; int k=Array.FindIndex(b.stats,x=>x.id==id),q=Array.FindIndex(b.skills,x=>x.id==id); var n=Array.Find(b.nodes,x=>x.id==id);
      if(q>=0) s.SkillLv[q]=Math.Min(5,s.SkillLv[q]+dose); else if(k>=0){ s.S[(int)b.stats[k].S]+=dose*b.stats[k].add; if(b.stats[k].add2!=0) s.S[(int)b.stats[k].S2]+=dose*b.stats[k].add2; } else if(n!=null&&s.Nodes.Add(id)){ if(!string.IsNullOrEmpty(n.stat)) s.S[(int)Enum.Parse<Stat>(n.stat)]+=n.add; if(!string.IsNullOrEmpty(n.stat2)) s.S[(int)Enum.Parse<Stat>(n.stat2)]+=n.add2; } }); }
   int w=r.Count(x=>x.Won); var c=Bench.Wilson(w,runs); var late=r.Where(x=>x.D10>0).ToArray();
   Console.WriteLine($"{mode} {id,-8} win {100.0*w/runs,3:0} [{c.Item1:0}-{c.Item2:0}] boss {100*r.Count(x=>x.Boss)/runs,3} avgtime {r.Average(x=>x.Time):0} hurt/min {r.Average(x=>x.By.Sum()/x.Time*60):0} dps {(late.Length>0?late.Average(x=>x.D10/600):0):0} fight {Bench.Med(r.Where(x=>x.Won).Select(x=>x.Fight)):0}"); } } }
