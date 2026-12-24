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
        // The baked people: heights and clips must not change from build to build.
        static void Bodies()
        {
            var a = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset"); string[] common = { "Attack", "Death", "Move", "Run" }, boss = { "Attack", "Charge", "Death", "Move", "Run", "Sweep", "Throw" }; string tall = "", second = "";
            void Look(GameAssets.Crowd c, string[] want, bool chief)
            {
                var n = c.clips.Select(x => x.name).ToArray(); if (c.id is "park_mime" or "circus_mime") want = want.Append("Hold").ToArray(); if (c.id == "park_doll") want = want.Append("Freeze").ToArray(); if (c.id == "circus_titan") want = want.Append("Throw").ToArray();
                Need2(n[0] == "Move" && n.Skip(1).SequenceEqual(n.Skip(1).OrderBy(x => x, StringComparer.Ordinal)) && n.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(want.OrderBy(x => x, StringComparer.Ordinal)), c.id + " has its clips in order: " + string.Join(", ", n)); Need2(c.clips[0].start == 0 && c.clips.Skip(1).Select((x, k) => x.start == c.clips[k].start + c.clips[k].frames).All(x => x), c.id + " rows follow each other");
                Need2(Mathf.Abs(c.height - c.mesh.vertices.Max(v => v.y)) < .001f, c.id + " is as tall as it stands"); if (chief) { tall += $" {c.id} {c.height:0.00}"; var h = c.clips.First(x => x.name == "Throw").hand; Need2(h != null && h.Length > 10 && h[(int)(h.Length * .55f)].y > c.height * .5f, c.id + " holds what he throws"); }
                float pace = c.clips.First(x => x.name == "Run").pace; Need2(pace > .5f && pace < 8, $"{c.id} runs {pace:0.0} m/s"); Need2(!c.mat.IsKeywordEnabled("_SKIN") || c.mat.GetTexture("_BaseMap") && c.mesh.uv.Length == c.mesh.vertexCount, c.id + " has its picture");
            }
            for (int i = 0; i < a.crowds.Length; i++) for (int j = 0; j < a.crowds[i].kinds.Length; j++) Look(a.crowds[i].kinds[j], j != 4 ? common : i < 3 || i == 5 ? boss : boss.Append("Summon").ToArray(), j == 4);
            foreach (var set in a.crowds) foreach (var t in set.twins) { Look(t.body, t.of != 4 ? common : boss.Append("Summon").ToArray(), t.of == 4); second += $" {t.body.id} for {set.kinds[t.of].id}"; } Need(a.crowds.Length == 8 && a.crowds.Sum(x => x.twins.Length) == 15 && a.hurled.Length == 8 && a.hurled.All(m => m && Mathf.Abs(m.bounds.size.x + m.bounds.size.y + m.bounds.size.z - 2.4f) < .8f), "the new people have their places and there are eight things to throw:" + second);
            Debug.Log("NIGHT boss heights:" + tall); Need(true, "every enemy and boss has its own clips in a fixed order and the height of the standing pose");
        }
        // Every section plays its own nights, so four of them go at once, each with its own numbers and map; those that touch Unity's own things stay on the main thread. All failures are shown together. "-only Growth,Arrival": just these.
        static void Sections(Balance b, CityMap map, Flow flow, byte[] city)
        {
            string json = File.ReadAllText("Assets/Resources/balance.json"); var args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-only"); var only = at < 0 ? null : args[at + 1].Split(','); var failed = new System.Collections.Concurrent.ConcurrentQueue<string>();
            var here = new (string name, Action<Balance, CityMap, Flow> run)[] { ("Stars", Stars), ("Words", Words), ("Shooters", Shooters) };
            var apart = new (string name, Action<Balance, CityMap, Flow> run)[] { ("Deck", Deck), ("Jumps", Jumps), ("Bosses", Bosses), ("Grown", Grown), ("Crowd", Crowd), ("Swords", Swords), ("Guard", Guard), ("Arrival", Arrival), ("Harder", Harder), ("Altars", Altars), ("Growth", Growth), ("Events", Events), ("Saves", Saves), ("Helpers", Helpers), ("Detours", Detours), ("Tram", Trams), ("Lanterns", Lights) };
            bool Asked(string n) => (only == null || Array.IndexOf(only, n) >= 0) && (n != "Deck" || !b.shops); if (only != null) foreach (var n in only) Need2(here.Concat(apart).Any(x => x.name == n), "no section " + n);
            void Do(string name, Action run) { var clock = System.Diagnostics.Stopwatch.StartNew(); try { run(); } catch (Exception e) { failed.Enqueue(name + ": " + e.Message); Debug.LogException(e); } Debug.Log($"NIGHT section {name} {clock.Elapsed.TotalSeconds:0.0} s"); }
            var own = apart.Where(x => Asked(x.name)).Select(x => (x.name, x.run, b: Balance.Parse(json))).ToArray(); // parsed here: JsonUtility belongs to the main thread
            var others = System.Threading.Tasks.Task.Run(() => System.Threading.Tasks.Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(own, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, x => Do(x.name, () => { var m = CityMap.Load(city); x.run(x.b, m, new Flow(m)); })));
            foreach (var x in here) if (Asked(x.name)) Do(x.name, () => x.run(b, map, flow)); others.Wait();
            if (failed.Count > 0) throw new Exception("CHECK FAILED: " + string.Join("\nNIGHT CHECK FAILED: ", failed.Select(x => x.Replace("CHECK FAILED: ", ""))));
        }
        public static void Run()
        {
            try
            {
                var b = Balance.Parse(File.ReadAllText("Assets/Resources/balance.json")); var bytes = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/citymap.bytes"); var map = bytes ? CityMap.Load(bytes.bytes) : TestMap.Make();
                var s = new Sim(b, map, 5); s.Tick(.02f, default); var flow = s.Flow;
                // every walkable metre must be reachable from the start
                var seen = new bool[flow.Walk.Length]; var q = new System.Collections.Generic.Queue<int>(); int c0 = flow.NearestWalk(map.Spawn); q.Enqueue(c0); seen[c0] = true; while (q.Count > 0) { int c = q.Dequeue(); foreach (int d in new[] { 1, -1, flow.W, -flow.W }) { int o = c + d; if (o >= 0 && o < seen.Length && flow.Walk[o] && !seen[o]) { seen[o] = true; q.Enqueue(o); } } }
                int walk = flow.Walk.Count(x => x), got = seen.Count(x => x); Debug.Log($"NIGHT walkable {walk} m2, reachable {got}, places {map.Places.Count}"); Need(got > walk * .985f, "city is one connected area"); Need(map.Places.All(p => seen[flow.NearestWalk(p)]), "every altar place is reachable");
                for (int j = 0; j < map.H; j++) Need2((map.Flags[j * map.W] & 1) != 0 && (map.Flags[j * map.W + map.W - 1] & 1) != 0, "side edge closed"); for (int i = 0; i < map.W; i++) Need2((map.Flags[i] & 1) != 0 && (map.Flags[(map.H - 1) * map.W + i] & 1) != 0, "end edge closed"); Need(true, "map edges are closed");
                Bodies();
                // run and dash into walls in every direction, at a bad frame rate and top speed: nobody may leave the city
                var wr = new Rng(11); int bad = 0; for (int k = 0; k < 4000; k++) { var from = map.Places[k % map.Places.Count]; var wp = from; var dir = Quaternion.Euler(0, 0, wr.F() * 360) * Vector2.up; for (int t = 0; t < 60; t++) { map.Move(ref wp, (Vector2)dir * (45 * .034f), b.hero.radius); if (!map.Free(wp)) { bad++; break; } } } Need(bad == 0, "nobody passes through a wall, even at 45 m/s");
                // shops: one circle in every shop, nodes only in order, a poor hero buys nothing
                if (map.Shops.Count > 0) { Need(map.Shops.Count == 3 && map.Shops.All(p => seen[flow.NearestWalk(p.Pos)]), "three shops, all reachable"); Need(map.Door.Pos != default && seen[flow.NearestWalk(map.DoorPos)], "the door is reachable"); }
                bool sells = b.shops; b.shops = true; s.Phase = Phase.Shop; s.ShopIndex = 0; Need(!s.Buy("l1"), "no coins, no purchase"); s.Pay(99999); Need(!s.Buy("l11") && !s.Buy("x4"), "nodes go in order"); int guard = 0; bool any = true; s.Coins = int.MaxValue / 2; while (any && guard++ < 99) { any = false; foreach (var n in b.nodes) if (n.branch > 0 && s.Buy(n.id)) any = true; } Need(s.Nodes.Count == b.nodes.Length && b.nodes.Length == 51 && b.nodes.All(n => n.branch == 0 || s.Rank(n.id) == s.MaxRank(n)), "all 50 sword nodes can be bought in one shop, up to the last rank"); Need(b.nodes.All(n => n.ranks == 1 || !string.IsNullOrEmpty(n.up)), "every next rank is explained");
                { var c = b.nodes[0]; int p1 = s.Price(c); s.Coins = p1; float blade = s[Stat.SwordDmg]; Need(s.CanAfford() && s.Buy("core") && s.Price(c) > p1 && s[Stat.SwordDmg] > blade && s.CanTake(c) && s.Rank("core") == 2, "the blade can be sharpened for ever, dearer every time"); } s.LeaveShop(); b.shops = sells;
                Need(b.skills.All(k => k.radius.Length == k.damage.Length && k.count.Length == k.damage.Length && k.cooldown.Length == k.damage.Length), "every helper has all its levels"); Need(b.rewards.All(k => k.city == 0 || Resources.Load<Sprite>("UI/" + k.icon)), "new rewards have pictures");
                Sections(b, map, flow, bytes ? bytes.bytes : null);
                // cards apply, win, lose, dash costs stamina, i-frames
                s.Phase = Phase.Running; s.LevelPoints = 1; s.Tick(.02f, default); Need(s.Phase == Phase.Cards && s.Cards.Count == 3, "level gives three cards"); s.Pick(0); Need(s.Phase == Phase.Running, "picking a card resumes the run");
                float st = s.Stamina; s.Tick(.02f, new Input2 { Dash = true, Move = Vector2.up }); Need(s.Stamina < st, "dash costs stamina"); float hp = s.Hp; s.Hurt(10, default); Need(s.Hp == hp, "no damage during the dash");
                s.ChestPoints = 1; s.Tick(.02f, default); Need(s.Phase == Phase.Cards && s.Cards.All(c => c.Kind == 2), "an altar offers its own rewards"); var got1 = b.rewards[s.Cards[0].Index].id; s.Pick(0); Need(s.Has(got1), "the reward is taken");
                var w = new Sim(b, map, 6, flow) { God = true }; void Go(int n) { for (int i = 0; i < n; i++) { w.Tick(.02f, default); while (w.Phase == Phase.Cards) w.Pick(0); } }
                w.Time = w.Lv.rise * 60 * .8f; w.Shoot(Shot.Wave, w.DoorPos, default, 2, 3, 1); Go(100); Need(!w.Events.Exists(x => (x.Kind == Ev.Hit || x.Kind == Ev.Crit) && x.N == 4) && w.BossAsleep && w.BossIndex < 0 && w.E[0].Type == 4 && w.E[0].Mode == -1 && w.DoorPos == map.DoorPos, "neither time nor blows wake the boss"); w.SafeT = 9; w.Pos = w.DoorPos + (map.Spawn - w.DoorPos).normalized * 2; Go(1); Need(w.BossIndex >= 0 && !w.BossAsleep && w.BossHp > 1000 && w.Events.Exists(x => x.Kind == Ev.BossIn), "a step into the circle wakes him");
                Go(50); int alive = w.EN; w.E[w.BossIndex].Hp = 0; w.Pos = w.DoorPos; Go(20); Debug.Log($"NIGHT after the boss: door {w.DoorOpen} crowd {alive} left {w.EN} phase {w.Phase} stage {w.Stage}"); Need(w.DoorOpen && w.EN > alive / 2 && w.Phase == Phase.Running, "killing the boss opens the door, the crowd stays and nobody is thrown out"); Go(1500); Need(w.DoorOpen && w.EN > 50 && w.Danger > .8f, "the city goes on behind an open door");
                w.Coins = 77; w.Give("f1"); w.Give("f1"); int lvl = w.Level; float heat = w.HpMul; w.Pos = map.Spawn; Go(1); while (w.Phase == Phase.Shop) w.LeaveShop(); lvl = w.Level; int fire = w.Rank("f1"); w.Pos = w.DoorPos; w.Tick(.02f, default); Need(w.Phase == Phase.Travel, "the door leads out"); w.NextStage(map, flow); Need(w.Stage == 1 && w.Coins >= 77 && w.Rank("f1") == fire && fire >= 2 && w.Level == lvl && w.Danger == 0 && w.BossAsleep && !w.DoorOpen && w.HpMul > heat, $"everything she has goes to the next city, and its crowd is a step stronger: stage {w.Stage}, coins {w.Coins}, f1 {w.Rank("f1")}, level {lvl} {w.Level}, danger {w.Danger}, asleep {w.BossAsleep}, door {w.DoorOpen}, health x{heat:0.0} x{w.HpMul:0.0}");
                while (!w.LastStage) w.NextStage(map, flow); w.Pos = w.DoorPos; w.Tick(.02f, default); Need(w.Stage == 4 && w.BossIndex >= 0, "the last boss sleeps in his own place"); w.E[w.BossIndex].Hp = 0; Go(200); Need(w.LastStage && w.BossDead && !w.DoorOpen && w.Phase == Phase.Running && w.EN > 5, "the last city goes on after its boss");
                var sh = Empty(new Sim(b, map, 8, flow)); sh.Add(4, sh.Pos + Vector2.up * 9, false); foreach (var kind in new[] { Shot.Wave, Shot.Moon, Shot.Scooter }) sh.Shoot(kind, sh.E[0].Pos, default, 5, 3, 1); int hits = 0; for (int k = 0; k < 20; k++) { sh.Tick(.02f, default); hits += sh.Events.Count(x => (x.Kind == Ev.Hit || x.Kind == Ev.Crit) && x.N == 4); sh.Events.Clear(); } Need(hits == 3, "overlapping shots hit one enemy once each, hits " + hits);
                var z = Empty(new Sim(b, map, 9, flow) { SafeT = 99 }); z.Give("l1"); z.Add(4, z.Pos + Vector2.up * 2, false); int shocks = 0; for (int k = 0; k < 300 && shocks == 0; k++) { z.Events.Clear(); z.Tick(.02f, default); if (z.Events.Exists(x => x.Kind == Ev.Bolt)) shocks = z.Events.Count(x => (x.Kind == Ev.Hit || x.Kind == Ev.Crit) && x.N == 4); } Need(shocks == 4, "lightning with nowhere to jump strikes a lone boss three times after the blade, hits " + shocks);
                var l = new Sim(b, map, 7, flow); l.Hurt(9999, default); l.Tick(.02f, default); Need(l.Phase == Phase.Lost, "zero health loses"); var god = new Sim(b, map, 7, flow) { God = true }; god.Hurt(9999, default, 4); god.Tick(.02f, default); Need(god.Phase == Phase.Running && god.HurtBy[4] > 0, "a test hero sees the blow and lives"); Need(new Sim(b, map, 7, flow).Kills == 0, "a new run starts clean"); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); Debug.Log("NIGHT " + e.Message); EditorApplication.Exit(1); }
        }
        // The three events: never early or with a boss, one at a time, all of them come, none hurts.
        static void Events(Balance b, CityMap map, Flow flow)
        {
            var s = new Sim(b, map, 31, flow) { God = true }; var bot = new Bot(s, 2, 3); bot.LeaveAt = 8; var count = new int[4]; int was = 0; float last = -999, early = 999, gap = 999; bool mixed = false;
            for (float t = 0; t < 3600; t += .05f)
            {
                s.EN = 0; s.Tick(.05f, bot.Step(.05f)); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0);
                if (s.Happening != was) { if (was != 0 && s.Happening != 0) mixed = true; if (s.Happening != 0) { count[s.Happening]++; early = Mathf.Min(early, s.Total); gap = Mathf.Min(gap, s.Total - last); last = s.Total; } was = s.Happening; }
            }
            Debug.Log($"NIGHT events in {s.Total / 60:0} min: lights {count[1]}, trains {count[2]}, golden {count[3]}, caught {s.GoldCaught}, first at {early:0} s, closest {gap:0} s apart");
            Need(early >= 60 && !mixed && gap >= b.events.everyMin - 1, "no event in the first minute, one at a time, minutes apart"); Need(count[1] > 0 && count[2] > 0 && count[3] > 0, "all three events come within an hour");
            var z = Empty(new Sim(b, map, 32, flow)); z.Total = 100; z.HappeningIn = .01f; z.QuestT = 99; z.Add(4, z.Pos + Vector2.up * 20, false); z.BossIndex = 0; z.E[0].Mode = 0;
            for (int i = 0; i < 100; i++) { z.SafeT = 9; z.Tick(.02f, default); } Need(z.BossIndex >= 0 && z.Happening == 0, "no event while a boss is up");
            var c = Empty(new Sim(b, map, 33, flow)); Need2(c.StartHappening(Sim.Train), "the train starts"); int coins = c.Coins; for (int i = 0; i < 800; i++) { c.EN = 0; c.Tick(.02f, default); while (c.Phase == Phase.Cards) c.Pick(0); }
            int lie = c.Gems.Count(g => g.Kind == 3); Need(c.Happening == 0 && lie + c.Coins - coins >= 10 && c.Hp == c[Stat.MaxHp], $"the train drops coins and hurts nobody, {lie} on the street");
            var g = Empty(new Sim(b, map, 34, flow)); Need2(g.StartHappening(Sim.Golden), "the golden one starts"); g.EvPos = g.Pos; g.Tick(.02f, default); Need(g.Happening == 0 && g.GoldCaught == 1 && g.Phase == Phase.Cards && g.Hp == g[Stat.MaxHp], "a caught golden zombie gives a chest thing and does no harm");
            while (g.Phase == Phase.Cards) g.Pick(0); g.StartHappening(Sim.Golden); float hp = g.Hp = 50, far = 0; for (int i = 0; i < 1100; i++) { g.EN = 0; g.Tick(.02f, default); far = Mathf.Max(far, (g.EvPos - g.Pos).magnitude); } Need(g.Happening == 0 && g.Hp >= hp && far > 10, $"left alone it runs {far:0} m off and is gone");
            var q = Empty(new Sim(b, map, 35, flow)); q.StartHappening(Sim.Blackout); var p = new Sim(b, map, 35, flow); p.Restore(SaveFile.Parse(q.Save())); Need(p.Happening == Sim.Blackout && p.HappeningT == q.HappeningT && p.HappeningIn == q.HappeningIn, "an event goes on after a saved run");
        }
        // Another place in the way of a night: every one comes as often, the save remembers it, and in the shopping centre there are sales.
        static void Detours(Balance b, CityMap map, Flow flow)
        {
            var straight = Sim.Straight(b); bool Near(float x, float y) => Mathf.Abs(x - y) <= y * .2f; Need(b.detours.Length > 0 && b.detours.All(d => d.stage >= 0 && d.stage < b.levels.Length - 1 && d.enemies.Length == 5 && Near(d.hp, b.levels[d.stage].hp) && Near(d.dmg, b.levels[d.stage].dmg)), "a detour is as strong as the city it stands in for, and never the last");
            var ways = new int[b.levels.Length]; for (int seed = 0; seed < 2000; seed++) { var r = Sim.Draw(b, seed * 7919); Need2(r.Length == b.levels.Length && r.Select((p, i) => p == i || p >= b.levels.Length && b.Place(p).stage == i).All(x => x), "a way through known places"); for (int k = 0; k < r.Length; k++) if (r[k] != k) ways[k]++; } for (int k = 0; k < 3; k++) Need(ways[k] > 900 && ways[k] < 1100, $"{ways[k]} of 2000 nights take the other way on stage {k + 1}");
            int mall = Array.FindIndex(b.detours, d => d.sale > 0) + b.levels.Length; var way = Sim.Straight(b); way[b.Place(mall).stage] = mall; var s = new Sim(b, map, 71, flow, b.Place(mall).stage, way) { God = true }; Need(s.Place == mall && s.Lv == b.Place(mall) && s.Foes[4].name == b.Place(mall).enemies[4].name && s.Next == straight[s.Stage + 1], "she comes to the shopping centre and goes on to the next city");
            int price = s.ChestPrice, on = 0, offs = 0; float at = 0, end = 0; int before = 0, most = 0; for (int i = 0; i < 6500; i++) { s.Tick(.02f, default); foreach (var e in s.Events) { if (e.Kind == Ev.SaleOn) { if (on++ == 0) { at = s.Time; before = s.EN; Need2(s.Sale && s.ChestPrice == Mathf.RoundToInt(b.deck.chest * .5f), "half the price"); } } if (e.Kind == Ev.SaleOff && offs++ == 0) end = s.Time; } if (s.Sale) most = Mathf.Max(most, s.EN); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0); }
            Need(on >= 1 && offs >= 1 && Mathf.Abs(at - s.Lv.sale) < .1f && Mathf.Abs(end - at - s.Lv.saleTime) < .1f && !s.Sale && s.ChestPrice >= price && most > before, $"the first sale from {at:0} to {end:0} s: chests for half of {price}, {before} foes before and up to {most} during it");
            var z = new Sim(b, map, 9, flow, s.Stage, Sim.RouteOf(b, SaveFile.Parse(s.Save()))); z.Restore(SaveFile.Parse(s.Save())); Need(z.Place == mall && z.Route.SequenceEqual(way) && z.Time == s.Time, "a saved night remembers its way"); bool wrong = false; try { new Sim(b, map, 9, flow, s.Stage).Restore(SaveFile.Parse(s.Save())); } catch (FormatException) { wrong = true; } Need(wrong, "the save of one place does not fit another");
            string old = string.Join("\n", new Sim(b, map, 9, flow, 2).Save().Split('\n').Where(l => !l.StartsWith("Route="))); Need(Sim.RouteOf(b, SaveFile.Parse(old)).SequenceEqual(straight), "a night saved before the detours keeps the usual way"); new Sim(b, map, 9, flow, 2).Restore(SaveFile.Parse(old));
        }
        // The tram of the depot: it runs exactly on its loop, warns before it comes, throws her once, clears the crowd from the rails and leaves the big ones alive.
        static void Trams(Balance b, CityMap first, Flow roads)
        {
            Vector2 was = TramWay.At(0, out _); for (float q = .25f; q < TramWay.Length; q += .25f) { var p = TramWay.At(q, out var d); float off = TramWay.Near(p, out float back); Need2(off < .01f && Mathf.Abs(back - q) < .05f && Vector2.Dot((p - was).normalized, d) > .99f && Mathf.Abs((p - was).magnitude - .25f) < .01f, $"the rails at {q:0.0} m"); was = p; } Need((TramWay.At(0, out _) - was).magnitude < .3f, $"the loop of {TramWay.Length:0} m closes");
            var map = CityMap.Load(File.ReadAllBytes("Assets/Resources/citymap7.bytes")); var flow = new Flow(map); for (float q = 0; q < TramWay.Length; q += .5f) { var p = TramWay.At(q, out var d); var side = new Vector2(d.y, -d.x) * TramWay.Wide; if (q > TramWay.Mouth && q < TramWay.Length - TramWay.Mouth) Need2(map.Free(p) && map.Free(p + side) && map.Free(p - side), $"nothing stands on the rails at {q:0} m, {p}"); } Need(true, "the way of the tram is free");
            int depot = Array.FindIndex(b.detours, d => d.tram > 0) + b.levels.Length, stage = b.Place(depot).stage; var way = Sim.Straight(b); way[stage] = depot; Sim New(int seed) => new Sim(b, map, seed, flow, stage, way) { God = true };
            var s = New(3); Need(s.Place == depot && s.Foes[4].name == b.Place(depot).enemies[4].name && !s.TramOut && s.TramDue(Vector2.zero) == 99, "she comes to the depot"); float spot = 150, bell = -1, hit = -1, due = 99, health = 0; var stand = TramWay.At(spot, out _); int thrown = 0;
            for (int i = 0; i < 2400 && s.Time < 38; i++) { if (hit < 0) { s.Pos = stand; due = s.TramDue(stand); health = s.HurtBy[15]; } s.EN = 0; s.Tick(1 / 60f, default); foreach (var e in s.Events) { if (e.Kind == Ev.TramBell && bell < 0) bell = s.Time; if (e.Kind == Ev.TramHit && e.N == 9) { hit = s.Time; thrown++; health = s.HurtBy[15] - health; } } s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0); }
            Need(Mathf.Abs(bell - (b.Place(depot).tram * .6f - b.tram.bell)) < .1f && Mathf.Abs(hit - bell - b.tram.bell - spot / b.tram.speed) < .3f && due < .1f, $"the bell rings at {bell:0.0} s, the tram comes at {hit:0.0} s, just as foretold"); Need(thrown == 1 && health > b.tram.dmg && TramWay.Near(s.Pos, out _) > TramWay.Wide, $"it hits her once for {health:0} and throws her off the rails");
            var k = New(4); k.TramIn = .1f; Vector2 here = new Vector2(TramWay.X + 14, 0), post = TramWay.At(100, out _); for (int i = 0; i < 20; i++) { k.Pos = here; k.Tick(.02f, default); } k.EN = 0; k.Add(2, post, true); int id = k.E[0].Id, met = 0; k.E[0].Hp = k.E[0].MaxHp = 4000; float left = 4000; // she stands beside the rails, the crowd comes to her over them
            for (int i = 0; i < 260; i++) { if (i % 10 == 0 && k.TramAt < 90) k.Add(0, TramWay.At(96 + i % 40, out _), false); for (int j = 0; j < k.EN; j++) if (k.E[j].Id == id || k.TramAt < 90) k.E[j].Pos = k.E[j].Id == id ? post : TramWay.At(TramWay.Near(k.E[j].Pos, out float on) < 9 ? on : 96, out _); k.Pos = here; k.Tick(.02f, default); foreach (var e in k.Events) if (e.Kind == Ev.TramHit && e.N == 2 && e.V > 1000) { met++; left -= e.V; } k.Events.Clear(); while (k.Phase == Phase.Cards) k.Pick(0); }
            Need(met == 1 && Mathf.Abs(left - 4000 * (1 - b.tram.elite)) < 60 && k.TramKills >= 9, $"it runs over {k.TramKills} of the crowd, a champion loses a third once: {left:0} of 4000");
        }
        // The winter square: she freezes outside the light and gets slower, thaws beside a lantern, lights one by standing at it; its first heat burns the crowd, the crowd eats its fire, the boss blows it out and hits harder in the dark.
        static void Lights(Balance b, CityMap first, Flow roads)
        {
            var map = CityMap.Load(File.ReadAllBytes("Assets/Resources/citymap8.bytes")); var flow = new Flow(map); var f = b.frost; Vector2 Side(float a, float r) => new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * r; foreach (var p in Lanterns.At) { int open = 0; for (int k = 0; k < 16; k++) if (map.Free(p + Side(k * 22.5f, f.reach * .8f))) open++; Need2(!map.Free(p) && open > 11, $"a lantern stands at {p}, {open} of 16 sides are free"); } Need(true, $"{Lanterns.At.Length} lanterns stand where the map has their posts");
            int winter = Array.FindIndex(b.detours, d => d.cold > 0) + b.levels.Length; var way = Sim.Straight(b); way[b.Place(winter).stage] = winter; Sim New(int seed) => new Sim(b, map, seed, flow, b.Place(winter).stage, way) { God = true }; void Step(Sim q, float dt = .02f) { q.Tick(dt, default); while (q.Phase == Phase.Cards) q.Pick(0); }
            var far = map.Places.OrderByDescending(p => Lanterns.At.Min(l => (l - p).sqrMagnitude)).First(); var s = New(3); Need(s.Icy && s.Place == winter && Enumerable.Range(0, Lanterns.At.Length).All(k => s.Lit(k) == k < Lanterns.First), $"she comes to the winter square, {Lanterns.First} lanterns burn"); float pace = 0; float Run(Sim q) { q.EN = 0; q.Pos = far; float go = 0; for (int i = 0; i < 25; i++) { q.EN = 0; q.Tick(.02f, new Input2 { Move = Vector2.up }); go = Mathf.Max(go, q.Vel.magnitude); while (q.Phase == Phase.Cards) q.Pick(0); } q.Pos = far; return go; }
            pace = Run(s); float cold = -1; for (int i = 0; i < 4000 && cold < 0; i++) { s.EN = 0; s.Pos = far; Step(s); if (s.Chill >= 1) cold = s.Time; } float numb = Run(s); Need(Mathf.Abs(cold - b.Place(winter).cold) < .2f && Mathf.Abs(numb / pace - (1 - f.slow)) < .03f, $"frozen through after {cold:0.0} s, then {numb:0.0} instead of {pace:0.0} m/s");
            int lamp = Enumerable.Range(0, Lanterns.At.Length).First(k => s.Ready(k)); Vector2 post = Lanterns.At[lamp], beside = Enumerable.Range(0, 16).Select(k => post + Side(k * 22.5f, f.reach * .8f)).First(p => map.Free(p)); s.Events.Clear(); s.EN = 0; for (int k = 0; k < 6; k++) s.Add(0, post + Side(k * 60, 5), false); for (int k = 0; k < s.EN; k++) s.E[k].Hp = s.E[k].MaxHp = 1000; float on = -1, begun = s.Time, least = 1000;
            for (int i = 0; i < 100 && on < 0; i++) { s.Pos = beside; Step(s); foreach (var e in s.Events) if (e.Kind == Ev.LanternOn) { on = s.Time - begun; Need2(e.N == lamp, "that very lantern"); } if (on > 0) least = Enumerable.Range(0, s.EN).Where(k => s.E[k].MaxHp == 1000).Select(k => s.E[k].Hp).DefaultIfEmpty(0).Max(); s.Events.Clear(); } Need(on > 0 && Mathf.Abs(on - f.kindle) < .1f && s.Lit(lamp) && least < 1000 * (1 - f.heat) + 1 && s.Kindled == 1, $"standing beside it lights the lantern after {on:0.0} s, its heat leaves the crowd at most {least:0} of 1000 health");
            begun = s.Time; float thaw = -1, dark = -1; for (int i = 0; i < 3000 && dark < 0; i++) { s.EN = 0; s.Pos = beside; Step(s); if (thaw < 0 && s.Chill <= 0) thaw = s.Time - begun; if (!s.Lit(lamp)) dark = s.Time - begun; } Need(thaw > 0 && thaw < f.melt + .2f && Mathf.Abs(dark - f.burn) < .2f && !s.Ready(lamp), $"she thaws in {thaw:0.0} s, alone the lantern burns {dark:0.0} s and then rests");
            var z = New(4); z.EN = 0; for (int k = 0; k < 20; k++) z.Add(0, Lanterns.At[0], false); float gone = -1; for (int i = 0; i < 3000 && gone < 0; i++) { z.Pos = Lanterns.At[0] + Side(0, 14); for (int k = 0; k < z.EN; k++) z.E[k].Pos = Lanterns.At[0] + Side(k * 18, 1.2f); z.Tick(.02f, default); while (z.Phase == Phase.Cards) z.Pick(0); if (!z.Lit(0)) gone = z.Time; } Need(gone > 0 && Mathf.Abs(gone - f.burn / (1 + f.eat * f.eaters)) < 1.5f, $"a crowd round it eats the fire in {gone:0.0} s");
            var w = New(5); w.Pos = w.DoorPos; Step(w); Need(w.BossIndex >= 0, "she wakes the boss"); int near = Enumerable.Range(0, Lanterns.At.Length).OrderBy(k => (Lanterns.At[k] - w.E[w.BossIndex].Pos).sqrMagnitude).First(); w.LampT[near] = 1000; float blown = -1, from = w.Time; for (int i = 0; i < 2000 && blown < 0; i++) { w.LampT[near] = Mathf.Max(w.LampT[near], blown < 0 && w.Lit(near) ? 1000 : 0); w.Pos = w.DoorPos + new Vector2(0, -8); w.E[w.BossIndex].Hp = w.E[w.BossIndex].MaxHp; Step(w); foreach (var e in w.Events) if (e.Kind == Ev.LanternOut && e.V > 0) blown = w.Time - from; w.Events.Clear(); } Need(blown > 0 && blown < f.snuff + 2 && w.Ready(near), $"the boss blows a lantern out after {blown:0.0} s, she can light it again at once");
        }
        // A run put away and taken up again: the same numbers, the crowd is back at a distance, nothing is won by it. Whatever is broken is refused.
        static void Saves(Balance b, CityMap map, Flow flow)
        {
            string dir = Path.Combine(Path.GetTempPath(), "night_check_" + System.Diagnostics.Process.GetCurrentProcess().Id), path = Path.Combine(dir, "night.save"); Directory.CreateDirectory(dir);
            Sim Again(Sim a, Flow f) { SaveFile.Write(path, a.Save("run=7\n")); var d = SaveFile.Read(path); if (d == null) throw new Exception("CHECK FAILED: the save is not read: " + SaveFile.Error); Need2(d["run"] == "7", "lines of the caller come back"); var q = new Sim(b, f.Map, 99, f, a.Stage); q.Restore(d); return q; }
            string Differ(Sim x, Sim y) { var p = SaveFile.Parse(x.Save()); var q = SaveFile.Parse(y.Save()); p.Remove("crowd"); return p.Count < 60 ? "too little is saved" : string.Join(", ", p.Where(k => !q.TryGetValue(k.Key, out var v) || v != k.Value).Select(k => k.Key + " " + k.Value + " > " + (q.TryGetValue(k.Key, out var v) ? v : "nothing"))); }
            void Play(Sim s, float time) { var bot = new Bot(s, 2, 5); for (float t = 0; t < time; t += .034f) { s.Tick(.034f, bot.Step(.034f)); s.Events.Clear(); } }
            var a = new Sim(b, map, 41, flow) { God = true }; a.Time = a.Total = a.Lv.rise * 60 * .4f; foreach (var id in new[] { "l1", "l2", "l2", "f1", "w4", "f11" }) a.Give(id); a.GiveReward("r_turbo"); a.GiveCard("drone"); a.Pay(50); a.ChestPoints = 1; Play(a, 60); while (a.Phase != Phase.Running) { a.LeaveShop(); a.Pick(0); } a.Hp = 33; a.PhoenixUsed = true;
            var z = Again(a, flow); Need(Differ(a, z) == "" && z.Hp == 33 && z.Danger == a.Danger && z.Kills > 0 && z.Rank("l2") == 2 && z.Has("r_turbo") && z.SkillLv.Sum() == a.SkillLv.Sum(), "a saved run comes back with the same numbers " + Differ(a, z));
            int near = 0; for (int i = 0; i < z.EN; i++) if (z.E[i].Type < 4 && (z.E[i].Pos - z.Pos).magnitude < 10) near++; Need(z.EN >= a.EN * .8f && near < z.EN / 8 && z.SafeT == Sim.Grace && z.BossAsleep && z.E[0].Mode == -1, $"the crowd is back at a distance, {a.EN} before, {z.EN} now, {near} close"); float hp = z.Hp; z.Hurt(20, default); Need(z.Hp == hp, "a moment of grace"); Play(z, 20);
            a.LevelPoints = 1; a.SafeT = 9; a.Tick(.01f, default); while (a.Phase == Phase.Shop) { a.LeaveShop(); a.Tick(.01f, default); } z = Again(a, flow); Need(a.Phase == Phase.Cards && z.Phase == Phase.Cards && z.Cards.SequenceEqual(a.Cards) && Differ(a, z) == "", "the same cards lie on the table"); a.Pick(0); a.SafeT = 9; a.Tick(.02f, new Input2 { Jump = true }); while (!a.High && a.Phase == Phase.Running) a.Tick(.02f, default); z = Again(a, flow); Need(z.Grounded && map.Free(z.Pos), "saved in the air, she stands on the street");
            while (a.Phase != Phase.Running) { a.LeaveShop(); a.Pick(0); } a.Pos = a.DoorPos; a.Tick(.02f, default); Need2(a.BossIndex >= 0, "the boss wakes"); a.E[a.BossIndex].Hp *= .3f; for (int i = 0; i < 9; i++) a.Tick(.02f, default); z = Again(a, flow); Need(z.BossIndex >= 0 && z.E[z.BossIndex].Hp == a.E[a.BossIndex].Hp && z.E[z.BossIndex].MaxHp == a.E[a.BossIndex].MaxHp && !z.BossAsleep, "the boss keeps his wounds"); Play(z, 10);
            while (a.Phase != Phase.Running) { a.LeaveShop(); a.Pick(0); } a.E[a.BossIndex].Hp = 0; a.Tick(.02f, default); z = Again(a, flow); Need(z.DoorOpen && z.BossDead && z.BossIndex < 0 && Array.FindIndex(z.E, 0, z.EN, e => e.Type == 4) < 0, "the door stays open, the boss stays beaten");
            var next = CityMap.Load(File.ReadAllBytes("Assets/Resources/citymap2.bytes")); var nf = new Flow(next); while (a.Phase != Phase.Running) { a.LeaveShop(); a.Pick(0); } a.NextStage(next, nf); Play(a, 40); z = Again(a, nf); Need(z.Stage == 1 && Differ(a, z) == "" && z.Heat == a.Heat && z.Total > z.Time, "it goes on after a change of city " + Differ(a, z)); Play(z, 20);
            string good = a.Save(); Need(SaveFile.Parse(good) != null && SaveFile.Parse(good.Substring(0, good.Length / 2)) == null && SaveFile.Parse("") == null && SaveFile.Parse("{\"a\":1}") == null && SaveFile.Parse(good.Replace("night=" + Sim.SaveVersion, "night=0")) == null, "a cut, foreign or old save is refused"); bool Fits(string t) { try { new Sim(b, next, 1, nf, 1).Restore(SaveFile.Parse(t)); return true; } catch (Exception e) when (!(e is NullReferenceException)) { return false; } }
            string With(string key, string v) => System.Text.RegularExpressions.Regex.Replace(good, "(?m)^" + key + "=.*$", key + "=" + v); Need(Fits(good) && !Fits(With("Hp", "NaN")) && !Fits(With("Hp", "abc")) && !Fits(With("stage", "2")) && !Fits(With("cards", "1 99 0 0")) && !Fits(With("Pos", "9999 9999")) && !Fits(With("nodes", "")), "a save with broken numbers is refused");
            File.WriteAllText(path, "\0\0\0"); Need(SaveFile.Read(path) == null, "a broken file is no save"); SaveFile.Write(path, good); SaveFile.Write(path, good + "x=1\n", true); Need(SaveFile.Read(path)["x"] == "1" && Directory.GetFiles(dir).Length == 1, "the last of two writes stays, nothing is left aside"); SaveFile.Delete(path); Need(SaveFile.Read(path) == null, "no file, no save"); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 100; i++) a.Save(); Debug.Log($"NIGHT one save takes {w.Elapsed.TotalMilliseconds / 100:0.00} ms of the frame, {good.Length} letters"); Directory.Delete(dir, true);
        }
        // The deck: an element is within reach from the first level, no card is dead or doubled, slots hold, bans last, a run of an older build is refused.
        static void Deck(Balance b, CityMap map, Flow flow)
        {
            var met = new System.Collections.Generic.HashSet<string>(); bool spark = true, dead = false, twins = false, felt = true, slots = true; string empty = ""; int cards = 0;
            for (int k = 0; k < 200; k++)
            {
                var s = new Sim(b, map, k, flow) { God = true }; var r = new Rng(k + 1);
                for (int n = 0; n < 110; n++)
                {
                    s.LevelPoints = 1; s.SafeT = 9; s.Tick(.001f, default); if (n == 3) s.Reroll(); Need2(s.Phase == Phase.Cards && s.Cards.Count > 0 && (n > 60 || s.Cards.Count == 3), $"cards on level {n}: {s.Cards.Count}");
                    if (n == 0) spark &= s.Cards.Exists(c => c.Kind == 4 && c.Index > 0 && c.Index <= Sim.Wind); twins |= s.Cards.Select(c => c.Kind * 1000 + c.Index).Distinct().Count() < s.Cards.Count;
                    foreach (var c in s.Cards)
                    {
                        cards++; bool arm = c.Kind == 4; met.Add(arm ? b.weapons[c.Index].id : b.buffs[c.Index].id); if (c.Trick > 0) { met.Add(b.nodes[c.Trick].id); dead |= !s.CanTake(b.nodes[c.Trick]) || b.nodes[c.Trick].branch != c.Index; }
                        bool owned = (arm ? s.Arm : s.BuffLv)[c.Index] > 0; dead |= c.Kind < 4 || s.CardText(c) == ""; slots &= owned || (arm ? s.FreeWeapons : s.FreeBuffs) > 0; felt &= !arm || !owned || s.UpgradeOf(c, c.U1) > 0 && c.U1 != c.U2; felt &= arm || c.Value > 0;
                        if (arm && owned) foreach (int u in new[] { c.U1, c.U2 }) if (u > 0 && b.weapons[c.Index].ups[u - 1].W == WS.Size && s.SizeOf(c.Index, s.UpgradeOf(c, u)) <= s.SizeOf(c.Index, 0) * (1 + b.run.least * .9f)) empty = b.weapons[c.Index].id + " on level " + n; // a card about size really widens the weapon
                        if (!arm && System.Text.RegularExpressions.Regex.IsMatch(s.CardText(c), @"(^|[^\d,])0%")) empty = b.buffs[c.Index].id + " " + s.BuffLv[c.Index] + ": " + s.CardText(c); // nor does a buff say plus nothing
                    }
                    s.Pick(r.Int(s.Cards.Count));
                }
                slots &= s.FreeWeapons >= 0 && s.FreeBuffs >= 0;
            }
            Need(spark, "the first level always offers an element"); Need(!dead && !twins, "no card is dead or doubled"); Need(slots, "slots are never overfilled, full ones bring only what she has"); Need(felt, "every card raises something"); Need(empty == "", "no card promises what she can no longer get " + empty); Need(met.Count > b.weapons.Length + b.buffs.Count(u => string.IsNullOrEmpty(u.hero)) + 35, $"nearly everything comes up, {met.Count} kinds in {cards} cards");
            var q = new Sim(b, map, 4, flow) { LevelPoints = 1, SafeT = 9 }; q.Tick(.001f, default); var gone = q.Cards.Find(c => c.Index > 0); int bans = q.Bans; Need(q.Ban(q.Cards.IndexOf(gone)) && q.Bans == bans - 1 && q.Cards.Count == 3, "a banned card is replaced"); bool back = false; for (int n = 0; n < 400; n++) { q.LevelPoints = 1; while (q.Phase == Phase.Cards) { back |= q.Cards.Exists(c => c.Kind == gone.Kind && c.Index == gone.Index); q.Phase = Phase.Running; } q.SafeT = 9; q.Tick(.001f, default); } Need(!back, "and never comes back"); int coins = q.Coins, skips = q.Skips; Need(q.Skip() && q.Skips == skips - 1 && q.Coins > coins, "a skipped level pays a few coins");
            var m = new Sim(b, map, 1, flow); foreach (var id in new[] { "l1", "l3", "f1" }) m.Give(id); bool before = m.Has("x1"); m.Give("f3"); Need(!before && m.Has("x1"), "lightning and fire wake their mix");
            foreach (var w in b.weapons) { var s = new Sim(b, map, 5, flow); int i = Array.IndexOf(b.weapons, w); s.GiveArm(w.id, 9); Need2(s.Arm[i] == (i == 0 ? 10 : 9) && w.ups.All(u => s.W(i, u.W) >= new Sim(b, map, 5, flow).W(i, u.W)), "levels of " + w.id); } Need(true, "every weapon grows");
            // A real save of build 2: helpers have moved since, so it is refused and not read wrong.
            Need(SaveFile.Parse(File.ReadAllText("Tools/bench/fixtures/build2.save.txt")) == null, "a run of an older build is refused");
            // Things: every one can be found, stacks and does not break the run; every new helper hurts someone.
            foreach (var r in b.rewards) { var s = new Sim(b, map, 6, flow); int slots0 = s.WeaponSlots; s.GiveReward(r.id); s.GiveReward(r.id); Need2(s.Items[Array.IndexOf(b.rewards, r)] == 2 && (r.id != "r_pocket" || s.WeaponSlots == slots0 + 2), "stack of " + r.id); for (int k = 0; k < 200; k++) { s.God = true; s.Tick(.05f, default); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0); } } Need(true, "every thing stacks and lives");
            {   // The witch of the moths: they hurt by themselves, her cards come only to her and take no slot, her flutter is safe and puts the crowd to sleep.
                int who = Array.FindIndex(b.heroes, h => h.moths > 0); Need(who >= 0 && b.moth != null, "the witch of the moths is there"); bool Hers(Card c) => c.Kind == 5 && b.buffs[c.Index].hero == b.heroes[who].id; int seen = 0, alien = 0;
                for (int h = 0; h < b.heroes.Length; h++) { var d = new Sim(b, map, 20 + h, flow) { God = true }; d.SetHero(h); for (int n = 0; n < 150; n++) { d.LevelPoints = 1; d.SafeT = 9; d.Tick(.001f, default); if (d.Cards.Exists(Hers)) { if (h == who) seen++; else alien++; } if (d.Phase == Phase.Cards) d.Pick(n % d.Cards.Count); } } Need(seen > 10 && alien == 0, $"her cards come only to her, {seen} times");
                var s = Empty(new Sim(b, map, 7, flow) { God = true }); s.SetHero(who); int free = s.FreeBuffs; foreach (var u in b.buffs) if (!string.IsNullOrEmpty(u.hero)) s.GiveArm(u.id); Need(s.FreeBuffs == free && s.Moths.Count == 0, "her cards take no slot");
                void Ring(float r) { for (int n = 0; n < 6; n++) { s.Add(0, s.Pos + new Vector2(Mathf.Sin(n), Mathf.Cos(n)) * r, false); s.E[s.EN - 1].Hp = s.E[s.EN - 1].MaxHp = 5000; } } Ring(6); for (int k = 0; k < 60; k++) { s.Tick(.05f, default); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0); } Need(s.Moths.Count == b.heroes[who].moths + 1 && s.DamageBy[Sim.MothArm] > 0, "the moths bite, " + (int)s.DamageBy[Sim.MothArm]);
                string told = new NightLog(s).Line(s); int sum = 0; foreach (System.Text.RegularExpressions.Match cut in System.Text.RegularExpressions.Regex.Matches(told, @":(\d+)%")) sum += int.Parse(cut.Groups[1].Value); Need(told.Contains("moths:") && Mathf.Abs(sum - 100) < 5, "the journal tells of all the damage, the moths too: " + told);
                while (s.EN > 0) s.E[--s.EN] = default; Ring(1.2f); s.Stamina = 100; s.SafeT = 0; s.Tick(.02f, new Input2 { Dash = true }); bool nap = false, safe = true; while (s.DashT > 0) { safe &= s.SafeT > 0; s.Tick(.02f, default); for (int n = 0; n < s.EN; n++) nap |= s.E[n].Stun > 1; } Need(nap && safe, "her flutter is safe and leaves the crowd asleep");
            }
            foreach (var id in new[] { "lamp", "wet", "spikes", "saw", "drone" })
            {
                var s = Empty(new Sim(b, map, 7, flow) { God = true }); s.GiveArm(id, 3); int w = Array.FindIndex(b.weapons, x => x.id == id); for (int k = 0; k < 160; k++) { if (k % 40 == 0) for (int n = 0; n < 6; n++) { s.Add(0, s.Pos + new Vector2(Mathf.Sin(n), Mathf.Cos(n)) * (id == "spikes" ? 1.2f : 3), false); s.E[s.EN - 1].Hp = s.E[s.EN - 1].MaxHp = 5000; } s.Tick(.05f, new Input2 { Move = new Vector2(k % 40 < 20 ? 1 : -1, 0) }); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0); }
                Need(s.DamageBy[w] > 0, "helper " + id + " hurts, " + (int)s.DamageBy[w]);
            }
            { var s = Empty(new Sim(b, map, 8, flow) { God = true }); for (int k = 0; k < 400 && s.Chests.Count == 0; k++) { s.Tick(.05f, default); while (s.Phase == Phase.Cards) s.Pick(0); } Need(s.Chests.Count > 0, "a chest stands in the city"); int price = s.ChestPrice; s.Pos = s.Chests[0].Pos; s.Coins = 0; s.Tick(.001f, default); bool shut = s.Opened == 0; s.Coins = price; s.Tick(.001f, default); s.SafeT = 9; s.Tick(.001f, default); Need(shut && s.Opened == 1 && s.ChestPrice > price && s.Phase == Phase.Cards && s.Cards.Count == 1 && s.Cards[0].Kind == 2, "a chest opens for coins only, holds one thing, the next is dearer"); int all = s.Items.Sum(); s.Pick(0); Need(s.Items.Sum() == all + 1, "and the thing is hers"); s.ChestPoints = 1; s.SafeT = 9; s.Tick(.001f, default); Need(s.Phase == Phase.Cards && s.Cards.Count == 3 && s.Cards.TrueForAll(c => c.Rarity > 0), "a delivery or a boss: one of three good ones"); }
        }
        // The story: every city has its four lines and every line fits its place on the screen.
        static void Words(Balance b, CityMap map, Flow flow)
        {
            var t = Story.I; Need(t.cities.Length == b.Places, "the story knows every city"); void Fit(string line, int most) => Need2(!string.IsNullOrEmpty(line) && line.Length > 5 && line.Length <= most, $"{line?.Length} letters in \"{line}\"");
            Fit(t.menu, 46); Fit(t.won, 56); foreach (var c in t.cities) { Fit(c.arrive, 46); Fit(c.wake, 46); Fit(c.fall, 46); Fit(c.lost, 56); }
            // the same in the real letters: a wider line would break in two and leave its place (sizes as in Hud.cs)
            var letters = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset").font); letters.material = new Material(letters.material); letters.atlasPopulationMode = TMPro.AtlasPopulationMode.Static; // a copy: measuring writes into the font
            var pen = new GameObject("pen").AddComponent<TMPro.TextMeshProUGUI>(); try { pen.font = letters; pen.textWrappingMode = TMPro.TextWrappingModes.NoWrap; string worst = "";
            void Wide(System.Collections.Generic.IEnumerable<string> lines, float size, bool bold, float most, string what) { pen.fontSize = size; pen.fontStyle = bold ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal; float top = 0; string which = ""; foreach (var line in lines) { float w = pen.GetPreferredValues(line).x; if (w > top) { top = w; which = line; } } worst += $" {what} {top:0}/{most}"; Need2(top > 100 && top <= most, $"{what}: {top:0} of {most} wide: {which}"); }
            Wide(t.cities.SelectMany(c => new[] { c.arrive, c.fall }).Concat(b.levels.Concat(b.detours).Select(l => (l.enemies != null && l.enemies.Length == 5 ? l.enemies : b.enemies)[4].name + " впала! Двері відчинено")), 30, true, 800, "banner"); Wide(t.cities.Select(c => c.wake), 28, false, 700, "boss"); Wide(t.cities.Select(c => c.lost).Append(t.won), 28, false, 880, "end"); Wide(new[] { t.menu }, 28, false, 800, "menu"); Need(true, "every line of the story fits its place:" + worst); } finally { UnityEngine.Object.DestroyImmediate(pen.gameObject); UnityEngine.Object.DestroyImmediate(letters.material); UnityEngine.Object.DestroyImmediate(letters); }
            var s = new Sim(b, map, 3, flow, 4); Need(t.End(s) == t.cities[4].lost, "a lost night has its words"); s.BossDead = true; Need(t.End(s) == t.won, "the child is saved when the last boss falls");
        }
        // What stays after a night: its file is whole, tolerant and never thrown away; nothing in it touches the save of a run.
        static void Stars(Balance b, CityMap map, Flow flow)
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "night_meta_" + Guid.NewGuid().ToString("N")); System.IO.Directory.CreateDirectory(dir); string path = System.IO.Path.Combine(dir, "night.meta");
            try
            {
                Balance.Prize P(string id) => Array.Find(b.prizes, x => x.id == id); var m = Meta.Load(path); var s = new Sim(b, map, 1, flow); Need(m.Stars == 0 && m.Finish(s) == 10 && m.Buy(P("look_neon")) && m.Look == "look_neon", "one short night opens the first look"); m.Finish(s); m.Finish(s); m.Choose(P("twins")); Need(m.Blade == "twins" && m.Stars == 20 && !m.Buy(P("look_lime")), "every weapon is free from the first night, no look without stars");
                Need(m.Found("x1") && !m.Found("x1"), "a mix is found once"); var n = Meta.Load(path); Need(n.Text() == m.Text() && n.Blade == "twins" && n.Mixes.Contains("x1") && n.Runs == 3, "stars and prizes are read back");
                System.IO.File.WriteAllText(path, m.Text().Replace("meta=1", "meta=9").Replace("end=1", "hats=3\nend=1")); string newer = System.IO.File.ReadAllText(path); var f = Meta.Load(path); f.Finish(s); Need(f.Blade == "twins" && System.IO.File.ReadAllText(path) == newer, "a file of a newer game is read and left alone");
                System.IO.File.WriteAllText(path, "meta=1\nstars=7"); var c = Meta.Load(path); Need(c.Stars == 0 && System.IO.File.Exists(path + ".broken"), "a cut file is put aside, not lost");
                m.Dress(s); Need(s.WeaponSlots == b.deck.weaponSlots && s.BuffSlots == b.deck.buffSlots && s.Kit.id == "twins", "only the chosen weapon comes to the run, no bought strength"); var again = new Sim(b, map, 2, flow); again.Restore(SaveFile.Parse(s.Save())); Need(again.Kit.id == "twins", "and stays after a break");
                System.IO.File.WriteAllText(path, "meta=1\nstars=5\nblade=twins\nhero=moth\nopen=look_neon slot_buff slot_weapon twins umbrella\nend=1\n"); var o = Meta.Load(path); o.Save(); Need(o.Stars == 385 && Meta.Load(path).Stars == 385 && o.Open.Count == 1 && b.heroes[o.HeroIn(b)].id == "coat", "strength sold by older versions is taken back once and paid for in stars, a hidden heroine gives way");
            }
            finally { System.IO.Directory.Delete(dir, true); }
            // Weapons differ but none is far ahead: damage per second against one tough enemy.
            var dps = new float[b.blades.Length]; for (int k = 0; k < dps.Length; k++) { var s = Empty(new Sim(b, map, 3, flow) { God = true }); s.Outfit(b.blades[k].id); s.Add(2, s.Pos + Vector2.up * 1.8f, false); s.E[0].Hp = s.E[0].MaxHp = 1e6f; for (int t = 0; t < 600; t++) { s.EN = 1; /* the crowd would bring levels, and a lucky card is worth more than the difference */ s.E[0].Pos = s.Pos + s.Face * 1.7f; s.Tick(.034f, default); s.Events.Clear(); } dps[k] = s.DamageBy[0] / 20.4f; } Need(dps.Min() > dps.Max() * .7f, "all weapons are about as strong on one enemy: " + string.Join(" ", dps.Select(x => x.ToString("0"))));
            { var s = Empty(new Sim(b, map, 4, flow)); s.Outfit("umbrella"); s.SafeT = 0; float h = s.Hp; s.Hurt(20, s.Pos + s.Face, 0); float front = h - s.Hp; s.HurtT = 0; h = s.Hp; s.Hurt(20, s.Pos - s.Face, 0); Need(front < (h - s.Hp) * .8f && front > 0, "the umbrella stops a part of a blow from the front"); }
            { var s = Empty(new Sim(b, map, 4, flow) { Hero = 1 }); s.SafeT = 0; s.Tick(.02f, new Input2 { Dash = true, Move = Vector2.up }); s.Hurt(20, s.Pos + s.Face, 0); bool slow = s.EnemySpeed < .5f; var o = Empty(new Sim(b, map, 4, flow)); o.SafeT = 0; o.Tick(.02f, new Input2 { Dash = true, Move = Vector2.up }); o.Hurt(20, o.Pos + o.Face, 0); Need(slow && o.EnemySpeed == 1, "only the second heroine slows time with a dodge"); }
            foreach (var x in b.nodes.Where(q => q.branch == Sim.Mix)) { var s = new Sim(b, map, 5, flow); foreach (var w in new[] { "l1", "f1", "m1", "w1" }) if (x.need.Any(q => q[0] == w[0])) s.Give(w); foreach (var q in x.need) s.Give(q); Need2(s.Has(x.id) && s.Events.Exists(e => e.Kind == Ev.MixFound && b.nodes[e.N].id == x.id), "mix " + x.id); } Need(true, "six secret mixes wake up and tell about it");
        }
        static Sim Empty(Sim s) { s.EN = 0; return s; } // a street without the sleeping boss: the first added enemy is number 0
        // The jump: over a slam and a bench, never through a house, never out of the city.
        static void Jumps(Balance b, CityMap map, Flow flow)
        {
            var hop = new Input2 { Jump = true, Move = Vector2.up }; var run = new Input2 { Move = Vector2.up };
            float Cross(byte wall, bool jump) { var m = TestMap.Make(); m.Stamp(new Vector2(0, 3), new Vector2(8, 1), 0, wall); var h = new Sim(b, m, 3); for (int k = 0; k < 90; k++) { h.SafeT = 9; h.Tick(.02f, jump && h.Pos.y > 1.2f && h.Grounded && h.Pos.y < 2.5f ? hop : run); } return h.Pos.y; }
            Need(Cross(CityMap.Blocked, false) < 2.6f && Cross(CityMap.Blocked, true) > 4, "she jumps over a bench but cannot run through it"); Need(Cross(CityMap.Blocked | CityMap.Tall, true) < 2.6f, "she cannot jump over a house");
            var s = new Sim(b, map, 5, flow); float st = s.Stamina, top = 0; s.Tick(.02f, new Input2 { Jump = true }); Need(s.Stamina < st && !s.Grounded && s.Events.Exists(e => e.Kind == Ev.Jump), "jump costs stamina"); float flight = .02f; while (!s.Grounded && flight < 3) { top = Mathf.Max(top, s.Air); s.Tick(.01f, default); flight += .01f; } Need(top > 1.5f && top < 2 && flight > .55f && flight < .8f && s.Events.Exists(e => e.Kind == Ev.Land), $"a jump is {top:0.00} m high and {flight:0.00} s long");
            s = new Sim(b, map, 5, flow); s.Tick(.02f, new Input2 { Jump = true }); while (!s.High) s.Tick(.02f, default); float hp = s.Hp; foreach (int by in new[] { 0, 1, 2, 4, 5, 6 }) s.Hurt(5, default, by); Need(s.Hp == hp, "low blows and a slam pass under a jump"); s.Hurt(5, default, 7); Need(s.Hp < hp, "a charging boss does not"); while (!s.Grounded) s.Tick(.02f, default); s.HurtT = 0; hp = s.Hp; s.Hurt(5, default, 4); Need(s.Hp < hp, "a slam hits her on the ground");
            var r = new Rng(21); int bad = 0, yard = 0, over = 0; Sim q = null; Vector2 dir = Vector2.up;
            for (int k = 0; k < 4000; k++)
            {
                if (k % 50 == 0) { q = new Sim(b, map, k, flow); if (k % 100 == 0) q.Give("w4"); q.S[(int)Stat.MaxHp] = 1e9f; }
                Vector2 at; do at = new Vector2(map.Origin.x + r.F() * map.W * CityMap.Cell, map.Origin.y + r.F() * map.H * CityMap.Cell); while (!flow.Lands(at, b.hero.radius));
                q.Pos = at; q.Phase = Phase.Running; q.Hp = 1e9f; q.Stamina = 1e4f; float dt = k % 2 == 0 ? 1 / 60f : .034f; float a = r.F() * 6.28f; dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                for (int t = 0; t < 70 && q.Phase == Phase.Running && (t < 40 || !q.Grounded); t++)
                {
                    q.Tick(dt, new Input2 { Move = dir, Jump = t == 1 || r.F() < .1f, Dash = r.F() < .05f, Sprint = k % 3 == 0 }); byte f = map.At(q.Pos.x, q.Pos.y);
                    if ((f & CityMap.Tall) != 0 || q.Grounded && (f & CityMap.Blocked) != 0) bad++; else if ((f & CityMap.Blocked) != 0) over++; if (q.Events.Exists(e => e.Kind == Ev.Land) && !flow.Lands(q.Pos, .3f)) yard++; q.Events.Clear(); q.Stamina = 1e4f;
                }
            }
            Need(bad == 0 && yard == 0 && over > 500, $"4000 random jumps and dashes: in walls {bad}, in closed yards {yard}, moments over low things {over}");
        }
        // A long fight, near and far by turns: the boss uses all he has and never the same blow twice in a row.
        static void Bosses(Balance b, CityMap map, Flow flow)
        {
            for (int city = 0; city < b.Places; city++)
            {
                var lv = b.Place(city); var way = Sim.Straight(b); if (city >= way.Length) way[lv.stage] = city; var s = new Sim(b, map, 50 + city, flow, city < way.Length ? city : lv.stage, way) { God = true }; s.Pos = s.DoorPos; s.Tick(.02f, default); Need2(s.BossIndex >= 0, "the boss wakes"); var used = new System.Collections.Generic.SortedSet<int>(); int last = 0, mode = 0, blows = 0, twice = 0;
                for (int k = 0; k < 15000 && s.BossIndex >= 0; k++)
                {
                    ref var e = ref s.E[s.BossIndex]; e.Hp = e.MaxHp * (k < 7500 ? 1 : .4f); if (k % 200 == 0) { var p = e.Pos + (Vector2)(Quaternion.Euler(0, 0, k) * Vector2.up) * (k % 400 == 0 ? 4 : 11); map.Resolve(ref p, b.hero.radius); s.Pos = p; }
                    s.Tick(.02f, default); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0); if (s.BossIndex < 0) break; int now = s.E[s.BossIndex].Mode; if (mode == 0 && now > 0) { blows++; used.Add(now); if (now == last) twice++; last = now; } mode = now;
                }
                Need(blows > 30 && twice == 0 && (lv.boss != null && lv.boss.rides > 0 ? new[] { 1, 4, 5, 6, 7 } : new[] { 1, 2, 6, 7 }).All(used.Contains), $"boss {city + 1}: {blows} blows of kinds {string.Join(" ", used)}, the same twice in a row {twice}");
            }
        }
        // What cards of build 3.2 promise: the drone learns rockets and parcels, the blade has an end, a free dash is free.
        static void Grown(Balance b, CityMap map, Flow flow)
        {
            (int rockets, int row) Drone(int lv)
            {
                var s = Empty(new Sim(b, map, 7, flow) { God = true }); s.GiveArm("drone", lv); int rockets = 0, row = 0; var seen = new System.Collections.Generic.HashSet<int>();
                for (int k = 0; k < 600; k++) { if (k % 40 == 0) for (int n = 0; n < 6; n++) { s.Add(0, s.Pos + new Vector2(Mathf.Sin(n), Mathf.Cos(n)) * 6, false); s.E[s.EN - 1].Hp = s.E[s.EN - 1].MaxHp = 5000; } s.Tick(.02f, default); foreach (var q in s.Shots) if (q.Kind == Shot.Rocket && seen.Add(q.Id)) rockets++; if (s.Events.Exists(e => e.Kind == Ev.Raid)) row = Mathf.Max(row, s.Parcels.Count(p => p.By > 0)); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0); }
                return (rockets, row);
            }
            var d3 = Drone(b.drone.rocketLevel - 1); var d4 = Drone(b.drone.rocketLevel); var d7 = Drone(b.drone.raidLevel - 1); var d8 = Drone(b.drone.raidLevel);
            Need(b.drone.rocketLevel == 4 && b.drone.raidLevel == 8 && d3.rockets == 0 && d4.rockets > 0 && d7.row == 0 && d8.row == b.drone.raidCount, $"the drone: rockets {d3.rockets} on level 3, {d4.rockets} on level 4, a row of {d7.row} parcels on level 7, {d8.row} on level 8");
            float far = 0; foreach (var blade in b.blades) { var s = new Sim(b, map, 3, flow); s.Outfit(blade.id); s.GiveArm("sword", 50); s.Fury = 1; foreach (float x in new[] { 1, 2, 5, 50 }) { s.S[(int)Stat.Range] = s.S[(int)Stat.Area] = x; far = Mathf.Max(far, s.Range); } } Need(far > b.sword.reachSoft && far <= b.sword.reachMost, $"the blade ends at {far:0.00} m of {b.sword.reachMost}");
            { var s = Empty(new Sim(b, map, 4, flow) { God = true }); s.GiveArm("b_dash"); void Rest(float t) { for (; t > 0; t -= .02f) { s.EN = 0; s.Tick(.02f, default); while (s.Phase == Phase.Cards) s.Pick(0); } } Rest(b.sword.dashRest + 1); int had = s.Charges; float st = s.Stamina; s.Tick(.02f, new Input2 { Dash = true }); bool free = s.DashT > 0 && s.Stamina >= st && s.Charges == had - 1; Rest(.6f); st = s.Stamina; s.Tick(.02f, new Input2 { Dash = true }); Need(had == 1 && free && s.Stamina < st, "the first dash of the card is free, the next one costs stamina"); }
        }
        // The boss's guard: a weak build is felt in full, a storm of damage is damped, and he still falls.
        static void Guard(Balance b, CityMap map, Flow flow)
        {
            // a blow every fifth of a second for ten seconds, each a share of his health; returns the share he lost and whether he fell
            (float lost, float asked, bool fell) Beat(float perSecond, int seconds)
            {
                var s = new Sim(b, map, 41, flow) { God = true }; s.Pos = s.DoorPos; s.Tick(.02f, default); s.S[(int)Stat.Crit] = 0; int arm = Array.FindIndex(b.weapons, x => x.id == "scooter"); float max = s.E[s.BossIndex].MaxHp, asked = 0;
                for (int k = 0; k < seconds * 50 && s.BossIndex >= 0; k++)
                {
                    var p = s.E[s.BossIndex].Pos + Vector2.up * 12; map.Resolve(ref p, b.hero.radius); s.Pos = p; // out of reach of her own blade
                    if (k % 10 == 0) { s.Shoot(Shot.Scooter, s.E[s.BossIndex].Pos, default, .03f, 1, perSecond * max / 5, arm); asked += perSecond; }
                    s.Tick(.02f, default); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0);
                }
                return (s.DamageBy[arm] / max, asked / 5, s.BossDead);
            }
            float free = b.run.bossGuard; var weak = Beat(free * .8f, 10); var storm = Beat(free * 20, 10); float hope = free * 16 + (storm.asked - free * 16) * b.run.bossSoft; // six seconds of guard are saved up, ten more come back
            Need(free > 0 && Mathf.Abs(weak.lost / weak.asked - 1) < .05f, $"a weak build is felt by the boss in full: {weak.lost:P1} of {weak.asked:P1}"); Need(storm.lost < storm.asked * .5f && Mathf.Abs(storm.lost / hope - 1) < .1f, $"a storm of damage is damped by his guard: {storm.lost:P1} of {storm.asked:P1}"); Need(Beat(free * 20, 120).fell, "the boss under his guard still falls");
        }
        // Build 3.6: no build stands still in front of a boss, one magnet on the street.
        static void Harder(Balance b, CityMap map, Flow flow)
        {
            var d = Empty(new Sim(b, map, 61, flow) { God = true }); d.S[(int)Stat.Evade] = 5; const int blows = 20000;
            float Missed(int by) { int n = 0; for (int k = 0; k < blows; k++) { d.HurtT = d.SafeT = 0; d.Events.Clear(); d.Hurt(1, d.Pos + Vector2.up, by); if (d.Events.Exists(e => e.Kind == Ev.Evade)) n++; } return n / (float)blows; }
            float crowd = Missed(0); var boss = new[] { 4, 6, 7, 12 }.Select(Missed).ToArray(); Need(d.Dodge < .5f && Mathf.Abs(crowd - d.Dodge) < .02f && boss.All(x => Mathf.Abs(x - d.Dodge / 2) < .02f), $"with evade 5 the crowd misses {crowd:P1}, a boss {string.Join(" ", boss.Select(x => x.ToString("P1")))}");
            // a minute and a half of burning enemies, 50 a second, and all the luck
            var s = Empty(new Sim(b, map, 62, flow) { God = true }); foreach (var id in new[] { "f1", "f3", "f5" }) s.Give(id); s.S[(int)Stat.Luck] = 5; int most = 0, drops = 0; Vector2 was = default;
            for (int k = 0; k < 4500; k++)
            {
                s.Add(0, s.Pos + (Vector2)(Quaternion.Euler(0, 0, k * 37) * Vector2.up) * 12, false); s.E[s.EN - 1].Hp = .1f; s.E[s.EN - 1].Burn = 3; s.Tick(.02f, default); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0);
                int lie = 0; foreach (var g in s.Gems) if (g.Kind == 2) { lie++; if (g.Pos != was) { drops++; was = g.Pos; } } most = Mathf.Max(most, lie);
            }
            Need(s.Kills > 3000 && most == 1 && drops >= 2 && drops <= 90 / b.run.magnetEvery + 1, $"{s.Kills} burning enemies with luck 5: {drops} magnets fell, never more than {most} at once");
            // the owner's night of build 3.5
            string old = File.ReadAllText("Tools/bench/fixtures/build35.save.txt"); int lay = SaveFile.Parse(old)["gems"].Split(';').Count(x => x.Split(' ').Length > 2 && x.Split(' ')[2] == "2"); var moon = CityMap.Load(File.ReadAllBytes("Assets/Resources/citymap5.bytes")); var o = new Sim(b, moon, 1, null, 4); o.Restore(SaveFile.Parse(old));
            int left = o.Gems.Count(g => g.Kind == 2); int level = o.Level, kills = o.Kills; var bot = new Bot(o, 2, 5); for (int k = 0; k < 300; k++) { o.Tick(.034f, bot.Step(.034f)); o.Events.Clear(); Need2(Fine(o.Pos) && !float.IsNaN(o.Hp), "broken numbers in the old night"); } Need(lay > 100 && left == 1 && level == 107 && o.Kills > kills && o.Gems.Count(g => g.Kind == 2) <= 1, $"a night of build 3.5 goes on in 3.6 on level {level}: of {lay} magnets {left} is left");
        }
        // Altars: one lights up far off and pays on arrival. The owner's nights of the time of deliveries, also with a parcel in her hands, go on.
        static void Altars(Balance b, CityMap map, Flow flow)
        {
            void Calm(Sim s) { while (s.Phase == Phase.Cards) s.Pick(0); s.Events.Clear(); }
            bool Reach(Sim s) { Calm(s); int done = s.Deliveries, coins = s.Coins; s.SafeT = 9; s.Pos = s.QuestFrom; s.Tick(.02f, default); return s.QuestStage == 0 && s.Deliveries == done + 1 && s.Coins >= coins + b.magic.questCoins && s.Events.Exists(e => e.Kind == Ev.QuestDone) && s.Phase == Phase.Cards && s.Cards.Count > 0 && s.Cards.All(c => c.Kind == 2); }
            var a = Empty(new Sim(b, map, 71, flow) { God = true }); a.QuestT = .01f; a.Tick(.02f, default); float far = (a.QuestFrom - a.Pos).magnitude; int was = a.Deliveries; Need(a.QuestStage == 1 && far > 20 && a.Events.Exists(e => e.Kind == Ev.QuestStart), $"an altar lights up {far:0} m away"); Calm(a); a.Tick(.02f, default); Need(a.Deliveries == was && a.QuestStage == 1, "an altar far away gives nothing"); Need(Reach(a), "an altar gives its gift on arrival, in one step");
            foreach (var (file, city, level) in new[] { ("build35", 5, 107), ("build36", 2, 45) }) foreach (int stage in new[] { 0, 2 })
            {
                string t = File.ReadAllText($"Tools/bench/fixtures/{file}.save.txt"); if (stage == 2) t = System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(t, "(?m)^QuestStage=.*$", "QuestStage=2"), "(?m)^QuestT=.*$", "QuestT=50");
                var d = SaveFile.Parse(t); Need2(d != null && d["QuestStage"] == stage.ToString(), "the old night is read"); var m = CityMap.Load(File.ReadAllBytes($"Assets/Resources/citymap{city}.bytes")); var o = new Sim(b, m, 1, null, city - 1); o.Restore(d); o.God = true; Need2(o.Level == level && o.QuestStage == stage, "the old night keeps its level"); if (stage == 2) Need(Reach(o), $"a night of {file} with a parcel in her hands: the parcel became an altar");
                var bot = new Bot(o, 2, 5); for (int k = 0; k < 300; k++) { o.Tick(.034f, bot.Step(.034f)); o.Events.Clear(); Need2(Fine(o.Pos) && !float.IsNaN(o.Hp), "broken numbers in the old night"); } Need(o.Level >= level, $"the owner's night of {file} goes on, level {o.Level}");
            }
        }
        // Build 3.10: the night grows by the clock and by the city alone, as in Megabonk, and what she sets off stays around her.
        static void Growth(Balance b, CityMap map, Flow flow)
        {
            var g = b.growth; bool Near(float x, float y) => Mathf.Abs(x - y) < .002f * y; var s = Empty(new Sim(b, map, 81, flow) { God = true });
            float Hp(int city, float total, float stay) { var l = b.levels[city]; float over = Mathf.Max(0, stay - l.rise); return (1 + g.hpMin * total + l.hp + Mathf.Pow(g.swarmHp, over) - 1) * (1 + g.rankHp * Mathf.Min(stay, l.rise)); }
            float Dmg(int city, float total, float stay) { var l = b.levels[city]; float over = Mathf.Max(0, stay - l.rise); return (1 + g.dmgMin * total + l.dmg + Mathf.Pow(g.swarmDmg, over) - 1) * (1 + g.rankDmg * Mathf.Min(stay, l.rise)); }
            foreach (float min in new[] { 0, 1, 5, 10, 12, 14 }) { s.Time = s.Total = min * 60; float hp = s.HpMul, dmg = s.DmgMul; Need(Near(hp, Hp(0, min, min)) && Near(dmg, Dmg(0, min, min)), $"minute {min}: health x{hp:0.00}, blows x{dmg:0.00}"); s.Level = 90; s.Hp = 1; s.S[(int)Stat.Damage] = 9; Need2(s.HpMul == hp && s.DmgMul == dmg, "the crowd looks at her level or at her wounds"); }
            for (int i = 1; i < b.levels.Length; i++) Need(b.levels[i].hp > 2 * b.levels[i - 1].hp && b.levels[i].dmg > b.levels[i - 1].dmg, $"city {i + 1} is a step up: +{b.levels[i].hp} health, +{b.levels[i].dmg} blows");
            var w = new Sim(b, map, 82, flow) { God = true }; w.Time = w.Total = 240; w.Pos = w.DoorPos; w.Tick(.02f, default); float stay = w.Stay; Need2(w.BossIndex >= 0, "the boss is awake"); for (int k = 0; k < 500 && w.BossIndex >= 0; k++) { w.Tick(.02f, default); w.Events.Clear(); while (w.Phase == Phase.Cards) w.Pick(0); } Need(w.Time > 249 && w.Stay - stay < .001f, $"the clock of the city stands still while she fights the boss: {stay:0.00} {w.Stay:0.00}");
            var e = Empty(new Sim(b, map, 83, flow) { God = true }); e.Add(0, e.Pos + Vector2.up * 9, false); e.Add(0, e.Pos + Vector2.down * 9, false, true); Need(e.E[1].Elite && Near(e.E[1].MaxHp, e.E[0].MaxHp * g.eliteHp) && e.E[1].Radius > e.E[0].Radius && g.elite > 0 && g.elite < .05f, $"an elite has x{e.E[1].MaxHp / e.E[0].MaxHp:0.0} health and is bigger");
            // a row of foes on a circle around her, each in reach of the next one only: the first burns down, how far does the fire go?
            var f = Empty(new Sim(b, map, 84, flow) { God = true }); f.Give("f1"); f.Give("f3"); f.SafeT = 99; for (int k = 0; k < 10; k++) { f.Add(0, f.Pos + (Vector2)(Quaternion.Euler(0, 0, k * 19) * Vector2.up) * 9, false); ref var q = ref f.E[f.EN - 1]; q.Hp = .01f; q.Stun = 1e6f; } f.E[0].Burn = 3; f.E[0].Spread = b.magic.spread; int burnt = 0;
            for (int k = 0; k < 400; k++) { f.Time = f.Total = 1; f.Tick(.02f, default); foreach (var x in f.Events) if (x.Kind == Ev.Ignite) burnt++; f.Events.Clear(); while (f.Phase == Phase.Cards) f.Pick(0); } Need(burnt == b.magic.spread, $"a flame leaps on {burnt} times and dies out");
            Need(s.Broad(1) == 1 && s.Broad(2) > 1.5f && s.Broad(50) <= 1 + b.run.broad && s.Broad(3) - s.Broad(2) < s.Broad(2) - s.Broad(1), $"size grows slower and slower: x2 gives {s.Broad(2):0.00}, x50 {s.Broad(50):0.00}");
        }
        // A new city starts with a small crowd that grows to its usual size.
        static void Arrival(Balance b, CityMap map, Flow flow)
        {
            // the clock is held, so the street fills up to what this moment wants
            int Crowd(float time, float arrive) { float was = b.run.arrive; b.run.arrive = arrive; try { var s = Empty(new Sim(b, map, 43, flow, 1) { God = true }); for (int k = 0; k < 6000; k++) { s.Time = time; s.Tick(.02f, default); s.Events.Clear(); while (s.Phase == Phase.Cards) s.Pick(0); } return s.EN; } finally { b.run.arrive = was; } }
            float ar = b.run.arrive; int first = Crowd(0, ar), half = Crowd(ar / 2, ar), full = Crowd(ar, ar), usual = Crowd(ar, 0); Need(first > 30 && first < full * .4f && half > first * 1.5f && half < full && Mathf.Abs(full - usual) <= usual * .05f, $"city 2 starts with {first} enemies, {half} after {ar / 2} s, {full} after {ar} s, without the soft start {usual}");
        }
        // Shield bearers and chargers: what the picture promises is what the rules do.
        static void Crowd(Balance b, CityMap map, Flow flow)
        {
            // one enemy at arm's length, turned to her or away; the first blow of the sword is an ordinary one. Returns how much health is left, 0..1
            float Hit(float turn, bool jump, int blows, out int guard, out int broken)
            {
                var s = Empty(new Sim(b, map, 31, flow) { SafeT = 99 }); s.Add(0, s.Pos + Vector2.up * 1.6f, false); s.SetRole(0, Sim.Bearer); s.E[0].Hp = s.E[0].MaxHp = 1e6f; s.E[0].Yaw = 180 + turn; s.E[0].Stun = 9; guard = broken = 0; int done = 0;
                for (int k = 0; k < 400 && done < blows; k++) { s.E[0].Pos = s.Pos + Vector2.up * 1.6f; s.E[0].Yaw = 180 + turn; s.E[0].Stun = 9; s.Tick(.02f, new Input2 { Jump = jump && k == 0 }); while (s.Phase != Phase.Running) s.Pick(0); foreach (var e in s.Events) { if (e.Kind == Ev.GuardHit) { guard++; done++; } if (e.Kind == Ev.GuardBreak) { broken++; done++; } if (e.Kind == Ev.Hit || e.Kind == Ev.Crit) done++; } s.Events.Clear(); }
                return s.E[0].Hp / 1e6f;
            }
            Need(Hit(0, false, 1, out int g, out int br) == 1 && g == 1 && br == 0, "a shield stops a blow from the front"); Need(Hit(180, false, 1, out g, out br) < 1 && g == 0, "a blow from behind passes the shield"); Hit(0, true, 1, out g, out br); Need(br == 1, "a blow from the air breaks the shield"); Need(Hit(0, false, 4, out g, out br) < 1 && br == 1 && g < 3, "the third blow breaks the shield");
            foreach (bool jump in new[] { false, true })
            {
                var s = Empty(new Sim(b, map, 32, flow)); s.Add(0, s.Pos + Vector2.up * 7, false); s.SetRole(0, Sim.Charger); s.E[0].Hp = s.E[0].MaxHp = 1e6f; s.E[0].Cool = 0; float hp = s.Hp, warned = -1, rush = -1; bool line = false; s.Time = 1;
                for (int k = 0; k < 150 && s.E[0].Mode < 3; k++) { for (int i = 1; i < s.EN; i++) s.E[i].Hp = -999; float before = s.Time; bool hop = jump && s.E[0].Mode == 2 && (s.E[0].Pos - s.Pos).magnitude < 4.5f; s.Tick(.02f, new Input2 { Jump = hop }); while (s.Phase != Phase.Running) s.Pick(0); if (warned < 0 && s.Warns.Exists(w => w.Kind == 1 && w.Len > 0)) { warned = before; line = true; } if (rush < 0 && s.E[0].Mode == 2) rush = before; }
                Need(line && rush - warned > .6f, $"a rush is warned {rush - warned:0.00} s ahead"); Need(jump ? s.HurtBy[0] == 0 : s.HurtBy[0] > 0, jump ? "a jump clears the rush" : "whoever stays on the line is hit");
            }
        }
        // Volt's bolt leaps from body to body, Raven's bullets go through a row; walls stop both, and nobody can lend them a sword.
        static void Shooters(Balance b, CityMap map, Flow flow)
        {
            int volt = Array.FindIndex(b.heroes, h => h.id == "volt"), raven = Array.FindIndex(b.heroes, h => h.id == "raven"); Vector2 at = map.Spawn, way = Vector2.up; float most = 0; for (int k = 0; k < 72; k++) { float a = k * 5 * Mathf.Deg2Rad; var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); float r = map.Ray(at, d, 12, CityMap.Tall); if (r > most) { most = r; way = d; } } Need2(most > 9, "an open street at the start");
            Sim Row(int hero, float first, float gap, int n) { var s = Empty(new Sim(b, map, 5, flow) { God = true, SafeT = 99 }); s.SetHero(hero); s.Pos = at; for (int k = 0; k < n; k++) { s.Add(0, at + way * (first + gap * k), false); s.E[k].Hp = s.E[k].MaxHp = 1e6f; s.E[k].Firm = 99; } return s; }
            (int hit, int kinds, float dist) Blow(Sim s, Ev ev) { int kinds = 0; float dist = 0; for (int t = 0; t < 18; t++) { s.Tick(.02f, default); kinds += s.Events.Count(e => e.Kind == ev); foreach (var e in s.Events) if (e.Kind == ev) dist = Mathf.Max(dist, (e.B - at).magnitude); s.Events.Clear(); } int hit = 0; for (int k = 0; k < s.EN; k++) if (s.E[k].Hp < s.E[k].MaxHp) hit++; return (hit, kinds, dist); }
            var none = Blow(Row(1, 5.5f, 1, 3), Ev.Zap); var bolt = Blow(Row(volt, 5.5f, 1.5f, 3), Ev.Zap); var gun = Blow(Row(raven, 5.5f, 1, 3), Ev.Gun); Need(none.hit == 0 && bolt.hit == 3 && bolt.kinds == 3 && gun.hit == 3 && gun.kinds >= 3, $"five metres away: the katana reaches {none.hit}, the bolt {bolt.hit} in {bolt.kinds} leaps, {gun.kinds} bullets {gun.hit}");
            var alone = Blow(Row(volt, 11.5f, 1, 1), Ev.Zap); var wide = Row(volt, 3, 1.2f, 6); wide.S[(int)Stat.Range] = 2; Need(alone.hit == 0 && Blow(wide, Ev.Zap).hit == 6, "too far is too far, and a longer bolt finds more enemies");
            {   // the same street with a wall across it: whoever stands behind is safe
                var shut = CityMap.Load(map.Save()); shut.Stamp(at + way * 3, new Vector2(8, 1), Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, CityMap.Blocked | CityMap.Tall); bool safe = true, open = true;
                foreach (int hero in new[] { volt, raven }) foreach (var m in new[] { shut, map }) { var s = Empty(new Sim(b, m, 5, m == map ? flow : null) { God = true, SafeT = 99 }); s.SetHero(hero); s.Add(0, at + way * 5, false); bool shot = false; for (int t = 0; t < 20; t++) { s.E[0].Pos = at + way * 5; s.Pos = at; s.Tick(.02f, default); shot |= s.Events.Exists(e => e.Kind == Ev.Zap || e.Kind == Ev.Gun); s.Events.Clear(); } if (m == map) open &= shot; else safe &= !shot; }
                Need(safe && open, "nobody shoots through a wall");
            }
            { var s = new Sim(b, map, 5, flow); s.Outfit("umbrella", volt); string a = s.Kit.id; s.Outfit("umbrella", raven); string c = s.Kit.id; var again = new Sim(b, map, 2, flow); again.Restore(SaveFile.Parse(s.Save().Replace("BladeKind=" + s.BladeKind, "BladeKind=0"))); string d = again.Kit.id; s.Outfit("umbrella", 1); string e = s.Kit.id; s.SetHero(volt); s.SetHero(1); Need(a == "bolt" && c == "rifle" && d == "rifle" && e == "umbrella" && s.Kit.id == "sword", "the bolt and the rifle stay with their heroes, also in a night saved by an older version"); }
            { var s = new Sim(b, map, 5, flow); int i = Array.FindIndex(b.buffs, x => x.id == "b_reach"); var card = new Card { Kind = 5, Index = i, Value = .1f }; string sword = s.CardText(card); s.SetHero(raven); string rifle = s.CardText(card); Need(sword != rifle && rifle.Contains("10") && s.NameOf("sword", "") == "Гвинтівка", "cards speak of the weapon in his hands"); foreach (var kit in b.blades) if (kit.words != null) foreach (var w in kit.words) Need2((string.IsNullOrEmpty(w.icon) || Resources.Load<Sprite>("UI/" + w.icon)) && (w.id.StartsWith("sword") || b.weapons.Any(x => x.id == w.id) || b.buffs.Any(x => x.id == w.id) || b.items.Any(x => x.id == w.id) || b.nodes.Any(x => x.id == w.id)), "a word for " + w.id); }
        }
        // Build 3.11: a parcel falls without a dash, the siren stuns, a bolt strikes a lone boss magic.leaps times at most.
        static void Helpers(Balance b, CityMap map, Flow flow)
        {
            // n enemies held around her at two metres, nobody else on the street
            Sim Ring(int n, string card) { var s = Empty(new Sim(b, map, 91, flow) { God = true, SafeT = 99 }); s.GiveCard(card); for (int k = 0; k < n; k++) { s.Add(0, s.Pos, false); s.E[k].Hp = s.E[k].MaxHp = 1e6f; } return s; }
            void Step(Sim s, int n) { s.EN = n; for (int k = 0; k < n; k++) s.E[k].Pos = s.Pos + (Vector2)(Quaternion.Euler(0, 0, k * 90) * Vector2.up) * 2; s.Events.Clear(); s.Tick(.02f, default); while (s.Phase == Phase.Cards) s.Pick(0); }
            float Parcel(int n) { var s = Ring(n, "parcel"); for (int k = 1; k <= 1000; k++) { Step(s, n); if (s.Events.Exists(e => e.Kind == Ev.ParcelDrop)) return k * .02f; } return -1; }
            float close = Parcel(3), alone = Parcel(0); Need(close >= b.magic.mail && close < b.magic.mail + .1f && alone < 0, $"without a dash a parcel falls among three enemies after {close:0.0} s, on an empty street never in 20 s");
            var w = Ring(3, "siren"); bool woke = true, wail = false; for (int k = 0; k < 500 && !wail; k++) { Step(w, 3); wail = w.Events.Exists(e => e.Kind == Ev.Siren); if (!wail) for (int i = 0; i < 3; i++) woke &= w.E[i].Stun <= 0; }
            float nap = Enumerable.Range(0, 3).Min(i => w.E[i].Stun); Need(wail && woke && nap > 0, $"the siren stuns everyone near for {nap:0.0} s, nothing else did");
            int Leaps(int cards)
            {
                var s = Empty(new Sim(b, map, 92, flow) { God = true, SafeT = 99 }); s.GiveCard("lightning"); int up = Array.FindIndex(b.weapons[Sim.Lightning].ups, u => u.stat == "Count") + 1; Need2(up > 0, "lightning has a card for leaps");
                for (int k = 0; k < cards; k++) { s.Cards.Clear(); s.Cards.Add(new Card { Kind = 4, Index = Sim.Lightning, U1 = up }); s.Phase = Phase.Cards; s.Pick(0); }
                s.Add(4, s.Pos + Vector2.up * 2, false); s.E[0].Hp = s.E[0].MaxHp = 1e9f; for (int k = 0; k < 300; k++) { s.Events.Clear(); s.Tick(.02f, default); if (s.Events.Exists(e => e.Kind == Ev.Bolt)) return s.Events.Count(e => (e.Kind == Ev.Hit || e.Kind == Ev.Crit) && e.N == 4) - 1; } return -1; // less the blade itself
            }
            // how many of 400 deals offer more leaps to a bolt that has already got some
            int Offers(int cards)
            {
                var s = Empty(new Sim(b, map, 93, flow) { God = true, SafeT = 99 }); s.GiveCard("lightning"); int up = Array.FindIndex(b.weapons[Sim.Lightning].ups, u => u.stat == "Count") + 1, n = 0;
                for (int k = 0; k < cards; k++) { s.Cards.Clear(); s.Cards.Add(new Card { Kind = 4, Index = Sim.Lightning, U1 = up }); s.Phase = Phase.Cards; s.Pick(0); }
                s.LevelPoints = 1; s.EN = 0; s.Tick(.001f, default); for (int k = 0; k < 400; k++) { s.Rerolls = 1; Need2(s.Reroll(), "a new deal"); n += s.Cards.Count(c => c.Kind == 4 && c.Index == Sim.Lightning && (c.U1 == up || c.U2 == up)); } return n;
            }
            int some = Offers(2), none = Offers(30); Need(some > 8 && none == 0, $"cards for more leaps in 400 deals: {some} while they help, {none} when the bolt leaps as often as it may");
            int few = Leaps(2), many = Leaps(30); Need(few == 5 && many == b.magic.leaps && many <= 12, $"a bolt strikes a lone boss {few} times with 2 cards of leaps and {many} times with 30");
        }
        // Every node by itself, every element whole and everything together: no exceptions, no broken numbers.
        static void Swords(Balance b, CityMap map, Flow flow)
        {
            var sets = b.nodes.Where(n => n.branch > 0).Select(n => new[] { n.id }).Concat(Enumerable.Range(1, 5).Select(e => b.nodes.Where(n => n.branch == e).Select(n => n.id).ToArray())).Append(b.nodes.Select(n => n.id).ToArray()).ToArray(); int events = 0; var seen = new System.Collections.Generic.HashSet<Ev>();
            foreach (var set in sets) foreach (string who in set.Length > 1 ? new[] { "coat", "volt", "raven" } : new[] { "coat" })
            {
                var s = new Sim(b, map, 12, flow, set.Length > 1 ? 2 : 0); s.SetHero(Array.FindIndex(b.heroes, h => h.id == who)); foreach (var id in set) for (int k = 0; k < 5; k++) s.Give(id); var bot = new Bot(s, 1, 4); float len = set.Length > 1 ? 40 : 12; if (set.Length > 1) s.Pos = s.DoorPos; s.Time = s.Lv.rise * 40; s.S[(int)Stat.MaxHp] = 1e6f;
                for (float t = 0; t < len; t += .034f)
                {
                    s.Hp = 1e6f; var i = bot.Step(.034f); i.Jump |= (int)(t * 3) % 4 == 0; s.Tick(.034f, i); events += s.Events.Count; foreach (var e in s.Events) seen.Add(e.Kind); s.Events.Clear();
                    Need2(Fine(s.Pos) && !float.IsNaN(s.Hp) && !float.IsNaN(s.Air), "NaN hero, sword " + string.Join(",", set)); for (int k = 0; k < s.EN; k++) Need2(Fine(s.E[k].Pos) && !float.IsNaN(s.E[k].Hp), "NaN zombie, sword " + string.Join(",", set)); foreach (var p in s.Shots) Need2(Fine(p.Pos), "NaN shot");
                }
            }
            Need(new[] { Ev.Gust, Ev.WindBlade, Ev.Tornado, Ev.Hurricane, Ev.Jump, Ev.Land, Ev.Bolt, Ev.Pull, Ev.Sky, Ev.Eclipse, Ev.Zap, Ev.Gun }.All(seen.Contains), $"{sets.Length} swords played without broken numbers, {events} events");
        }
        static bool Fine(Vector2 v) => !float.IsNaN(v.x) && !float.IsNaN(v.y) && Mathf.Abs(v.x) < 1000 && Mathf.Abs(v.y) < 1000;
        static void Need2(bool ok, string what) { if (!ok) throw new Exception("CHECK FAILED: " + what); }
    }
}
