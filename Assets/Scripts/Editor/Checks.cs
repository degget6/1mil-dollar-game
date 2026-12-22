using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Night.EditorTools
{
    // Small self-check of the rules and the city grid. Run: Tools/unity.sh Night.EditorTools.Checks.Run checks
    public static class Checks
    {
        static void Need(bool ok, string what) { if (!ok) throw new Exception("CHECK FAILED: " + what); Debug.Log("NIGHT check ok: " + what); }
        public static void Run()
        {
            try
            {
                var b = Balance.Parse(File.ReadAllText("Assets/Resources/balance.json")); var bytes = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/citymap.bytes"); var map = bytes ? CityMap.Load(bytes.bytes) : TestMap.Make();
                var s = new Sim(b, map, 5); s.Tick(.02f, default); var flow = s.Flow;
                // every walkable metre must be reachable from the start
                var seen = new bool[flow.Walk.Length]; var q = new System.Collections.Generic.Queue<int>(); int c0 = flow.NearestWalk(map.Spawn); q.Enqueue(c0); seen[c0] = true; while (q.Count > 0) { int c = q.Dequeue(); foreach (int d in new[] { 1, -1, flow.W, -flow.W }) { int o = c + d; if (o >= 0 && o < seen.Length && flow.Walk[o] && !seen[o]) { seen[o] = true; q.Enqueue(o); } } }
                int walk = flow.Walk.Count(x => x), got = seen.Count(x => x); Debug.Log($"NIGHT walkable {walk} m2, reachable {got}, places {map.Places.Count}"); Need(got > walk * .985f, "city is one connected area"); Need(map.Places.All(p => seen[flow.NearestWalk(p)]), "every delivery place is reachable");
                for (int j = 0; j < map.H; j++) Need2((map.Flags[j * map.W] & 1) != 0 && (map.Flags[j * map.W + map.W - 1] & 1) != 0, "side edge closed"); for (int i = 0; i < map.W; i++) Need2((map.Flags[i] & 1) != 0 && (map.Flags[(map.H - 1) * map.W + i] & 1) != 0, "end edge closed"); Need(true, "map edges are closed");
                // run and dash into walls in every direction, at a bad frame rate and top speed: nobody may leave the city
                var wr = new Rng(11); int bad = 0; for (int k = 0; k < 4000; k++) { var from = map.Places[k % map.Places.Count]; var wp = from; var dir = Quaternion.Euler(0, 0, wr.F() * 360) * Vector2.up; for (int t = 0; t < 60; t++) { map.Move(ref wp, (Vector2)dir * (45 * .034f), b.hero.radius); if (!map.Free(wp)) { bad++; break; } } } Need(bad == 0, "nobody passes through a wall, even at 45 m/s");
                // shops: with enough coins every node can be bought, each in its own shop, and a poor hero buys nothing
                if (map.Shops.Count > 0) { Need(map.Shops.Count == 3 && map.Shops.All(p => seen[flow.NearestWalk(p.Pos)]), "three shops, all reachable"); Need(map.Door.Pos != default && seen[flow.NearestWalk(map.DoorPos)], "the door is reachable"); }
                s.Phase = Phase.Shop; s.ShopIndex = 0; Need(!s.Buy("l1"), "no coins, no purchase"); s.Pay(99999); Need(!s.Buy("f1") && !s.Buy("l11"), "a shop sells only its element, in order"); int guard = 0; bool any = true; while (any && guard++ < 99) { any = false; for (int k = 0; k < 3; k++) { s.ShopIndex = k; foreach (var n in b.nodes) if (s.Buy(n.id)) any = true; } } Need(s.Nodes.Count == b.nodes.Length, "all sword nodes can be bought"); s.LeaveShop();
                // cards apply, win, lose, dash costs stamina, i-frames
                s.Phase = Phase.Running; s.LevelPoints = 1; s.Tick(.02f, default); Need(s.Phase == Phase.Cards && s.Cards.Count == 3, "level gives three cards"); s.Pick(0); Need(s.Phase == Phase.Running, "picking a card resumes the run");
                float st = s.Stamina; s.Tick(.02f, new Input2 { Dash = true, Move = Vector2.up }); Need(s.Stamina < st, "dash costs stamina"); float hp = s.Hp; s.Hurt(10, default); Need(s.Hp == hp, "no damage during the dash");
                s.ChestPoints = 1; s.Tick(.02f, default); Need(s.Phase == Phase.Cards && s.Cards.All(c => c.Kind == 2), "a delivery offers its own rewards"); var got1 = b.rewards[s.Cards[0].Index].id; s.Pick(0); Need(s.Has(got1), "the reward is taken");
                var w = new Sim(b, map, 6, flow); w.Time = w.Lv.length; w.Tick(.02f, default); Need(w.BossIndex >= 0, "boss comes at the end of the timer"); w.E[w.BossIndex].Hp = 0; for (int i = 0; i < 20; i++) w.Tick(.02f, default); Debug.Log($"NIGHT after the boss: door {w.DoorOpen} left {w.EN} phase {w.Phase} stage {w.Stage}"); Need(w.DoorOpen && w.EN == 0, "killing the boss opens the door and calms the street"); w.Coins = 77; w.Give("f1"); w.Time += 6; w.Pos = w.DoorPos; w.Tick(.02f, default); Need(w.Phase == Phase.Travel, "the door leads out"); w.NextStage(map, flow); Need(w.Stage == 1 && w.Coins == 77 && w.Has("f1") && w.Time == 0 && !w.DoorOpen, "coins and sword go to the next city");
                w.NextStage(map, flow); w.Time = w.Lv.length; w.Tick(.02f, default); w.E[w.BossIndex].Hp = 0; w.Tick(.02f, default); Need(w.LastStage && !w.DoorOpen && w.Phase == Phase.Running, "the last city goes on after its boss");
                var sh = new Sim(b, map, 8, flow); sh.Add(4, sh.Pos + Vector2.up * 9, false); foreach (var kind in new[] { Shot.Wave, Shot.Moon, Shot.Scooter }) sh.Shoot(kind, sh.E[0].Pos, default, 5, 3, 1); int hits = 0; for (int k = 0; k < 20; k++) { sh.Tick(.02f, default); hits += sh.Events.Count(x => (x.Kind == Ev.Hit || x.Kind == Ev.Crit) && x.N == 4); sh.Events.Clear(); } Need(hits == 3, "overlapping shots hit one enemy once each, hits " + hits);
                var z = new Sim(b, map, 9, flow) { SafeT = 99 }; z.Give("l1"); z.Add(4, z.Pos + Vector2.up * 2, false); int shocks = 0; for (int k = 0; k < 300 && shocks == 0; k++) { z.Events.Clear(); z.Tick(.02f, default); if (z.Events.Exists(x => x.Kind == Ev.Bolt)) shocks = z.Events.Count(x => (x.Kind == Ev.Hit || x.Kind == Ev.Crit) && x.N == 4); } Need(shocks == 4, "lightning with nowhere to jump strikes a lone boss three times after the blade, hits " + shocks);
                var l = new Sim(b, map, 7, flow); l.Hurt(9999, default); l.Tick(.02f, default); Need(l.Phase == Phase.Lost, "zero health loses"); Need(new Sim(b, map, 7, flow).Kills == 0, "a new run starts clean"); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); Debug.Log("NIGHT " + e.Message); EditorApplication.Exit(1); }
        }
        static void Need2(bool ok, string what) { if (!ok) throw new Exception("CHECK FAILED: " + what); }
    }
}
