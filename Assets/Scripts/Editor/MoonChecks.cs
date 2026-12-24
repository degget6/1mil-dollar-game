using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Night.EditorTools
{
    // The Moon, the shopping centre, the tram depot and the winter square as the game sees them: reachable, closed even for a high jump, the boss in his own open place, a bot gets about. Run: Tools/unity.sh Night.EditorTools.MoonChecks.Run moonchecks
    public static class MoonChecks
    {
        static void Need(bool ok, string what) { if (!ok) throw new Exception("CHECK FAILED: " + what); Debug.Log("NIGHT check ok: " + what); }
        public static void Run()
        {
            try
            {
                foreach (int id in new[] { 5, 6, 7, 8 }) One(id);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); Debug.Log("NIGHT " + e.Message); EditorApplication.Exit(1); }
        }
        static void One(int id)
        {
                bool moon = id == 5; Debug.Log("NIGHT map " + id); var data = File.ReadAllBytes($"Assets/Resources/citymap{id}.bytes"); var map = CityMap.Load(data); Need(map.Save().SequenceEqual(data), "the file survives loading and saving"); Need(map.Shops.Count == 0 && map.Door.Pos == default == moon, moon ? "no shops, no door" : "no shops, a door"); var flow = new Flow(map);
                bool[] Flood(Func<int, bool> open, int w, int n, int from) { var seen = new bool[n]; var q = new Queue<int>(); q.Enqueue(from); seen[from] = true; while (q.Count > 0) { int c = q.Dequeue(); foreach (int d in new[] { 1, -1, w, -w }) { int o = c + d; if (o >= 0 && o < n && !seen[o] && open(o)) { seen[o] = true; q.Enqueue(o); } } } return seen; }
                var walk = Flood(k => flow.Walk[k], flow.W, flow.Walk.Length, flow.NearestWalk(map.Spawn)); Need(map.Places.Count >= 38 && map.Places.All(p => walk[flow.NearestWalk(p)]), $"all {map.Places.Count} places are reachable");
                int start = Mathf.FloorToInt((map.Spawn.y - map.Origin.y) / CityMap.Cell) * map.W + Mathf.FloorToInt((map.Spawn.x - map.Origin.x) / CityMap.Cell); var f = map.Flags; Need(Flood(k => (f[k] & 1) == 0, map.W, f.Length, start).Count(v => v) == f.Count(v => (v & 1) == 0), "no closed pockets");
                var air = Flood(k => (f[k] & CityMap.Tall) == 0, map.W, f.Length, start); for (int k = 0; k < f.Length; k++) if (air[k] && (k % map.W == 0 || k % map.W == map.W - 1 || k / map.W == 0 || k / map.W == map.H - 1)) throw new Exception("CHECK FAILED: the edge can be jumped at cell " + k); Need(true, "no jump leaves the map");
                var b = Balance.Parse(File.ReadAllText("Assets/Resources/balance.json")); var way = Sim.Straight(b); int stage = moon ? 4 : b.Place(id - 1).stage; if (!moon) way[stage] = id - 1; for (int seed = 5; seed < 8; seed++)
                {
                    var sim = new Sim(b, map, seed, flow, stage, way) { God = true }; if (seed == 5 && !moon) { var boss = sim.DoorPos; Need(sim.BossAsleep && walk[flow.NearestWalk(boss)] && !map.Resolve(ref boss, 3), $"the boss sleeps at {sim.DoorPos}, the ground round him is free"); } else if (seed == 5) { var boss = sim.DoorPos; Need(sim.LastStage && sim.BossAsleep && (boss - new Vector2(0, 104)).magnitude < 1 && !map.Resolve(ref boss, 18), $"the last boss sleeps in the crater at {sim.DoorPos}, 18 m round him are free"); }
                    var bot = new Bot(sim, 2, seed); float run = 0; int stuck = 0; for (float t = 0; t < 90; t += .034f) { var p = sim.Pos; sim.Tick(.034f, bot.Step(.034f)); run += (sim.Pos - p).magnitude; if (sim.Grounded && !map.Free(sim.Pos)) stuck++; sim.Events.Clear(); } Need(run > 200 && stuck == 0, $"a bot runs {run:0} m in 90 seconds and never stands in a wall");
                }
        }
    }
}
