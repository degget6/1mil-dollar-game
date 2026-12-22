using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Night.City;
using UnityEditor;
using UnityEngine;

namespace Night.EditorTools
{
    // The three cities without their shops: open, closed at the edge, nothing left behind. Run: Tools/unity.sh Night.EditorTools.ShopChecks.Run shopchecks
    public static class ShopChecks
    {
        static void Need(bool ok, string what) { if (!ok) throw new Exception("CHECK FAILED: " + what); Debug.Log("NIGHT check ok: " + what); }
        public static void Run()
        {
            try { var b = Balance.Parse(File.ReadAllText("Assets/Resources/balance.json")); for (int id = 1; id <= 3; id++) One(b, id); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); Debug.Log("NIGHT " + e.Message); EditorApplication.Exit(1); }
        }
        static void One(Balance b, int id)
        {
            string n = $"city {id}: ", suffix = id == 1 ? "" : id.ToString(); var data = File.ReadAllBytes($"Assets/Resources/citymap{suffix}.bytes"); var map = CityMap.Load(data); var with = (byte[])map.Flags.Clone(); var shops = map.Shops.ToArray(); var bare = map.Bare.ToArray(); Need(shops.Length == 3 && bare.Length > 300, n + $"three shops, {bare.Length} cells change without them"); Need(map.Save().SequenceEqual(data), n + "the file survives loading and saving");
            // a file of version 3 ends before the new cells
            int tail = 4 + bare.Length * 5, at = data.Length - tail - 12 - 4 - shops.Length * 20 - 4; var old = data.Take(data.Length - tail).ToArray(); if (BitConverter.ToInt32(old, at) != 4) throw new Exception("CHECK FAILED: the version is not where it should be"); old[at] = 3; var o = CityMap.Load(old); Need(o.Shops.SequenceEqual(shops) && o.Door.Equals(map.Door), n + "a file of version 3 still loads"); o.DropShops(); o.DropShops(); Need(o.Shops.Count == 0 && o.Flags.SequenceEqual(with), n + "an old file only forgets its shops");
            map.DropShops(); var f = (byte[])map.Flags.Clone(); map.DropShops(); Need(map.Shops.Count == 0 && map.Flags.SequenceEqual(f) && !f.SequenceEqual(with), n + "dropping twice is the same as once"); Need(bare.All(q => shops.Any(s => (Cell(map, q.cell) - s.Keeper).magnitude < 12)), n + "only the ground round the shops changes");

            var flow = new Flow(map); var seen = Flood(flow.Walk, flow.W, flow.NearestWalk(map.Spawn)); Need(map.Places.All(p => seen[flow.NearestWalk(p)]) && seen[flow.NearestWalk(map.DoorPos)], n + $"all {map.Places.Count} places and the door are reachable");
            var open = f.Select(v => (v & CityMap.Blocked) == 0).ToArray(); int start = Mathf.FloorToInt((map.Spawn.y - map.Origin.y) / CityMap.Cell) * map.W + Mathf.FloorToInt((map.Spawn.x - map.Origin.x) / CityMap.Cell); Need(Flood(open, map.W, start).Count(v => v) == open.Count(v => v), n + "no closed pockets");
            for (int k = 0; k < f.Length; k++) { int x = k % map.W, y = k / map.W; if ((x == 0 || y == 0 || x == map.W - 1 || y == map.H - 1) && (f[k] & 3) != 3) throw new Exception("CHECK FAILED: the edge is open at cell " + k); } Need(true, n + "the edges are closed");
            foreach (var s in shops)
            {   // the house was 8.4 x 5.4 m, its middle 0.8 m behind the keeper; tree tubs stand at its corners in city 3
                Vector2 z = (s.Pos - s.Keeper).normalized, side = new Vector2(z.y, -z.x), c = s.Keeper - z * .8f; int all = 0, free = 0, tall = 0; for (float x = -4; x <= 4; x += .25f) for (float y = -2.5f; y <= 2.5f; y += .25f) { var p = c + side * x + z * y; all++; if (map.Free(p)) free++; if (!map.Free(p, CityMap.Tall)) tall++; }
                var walk = s.Pos; map.Move(ref walk, c - s.Pos, b.hero.radius); var across = c - side * 3.2f; map.Move(ref across, side * 6.4f, b.hero.radius); Need(tall == 0 && free > all * .85f && (walk - c).magnitude < .05f && (across - c - side * 3.2f).magnitude < .05f && seen[flow.CellOf(c)], n + $"where the shop at {s.Pos} was she walks in and across, {free * 100 / all}% is open");
                int bad = 0; for (int k = 0; k < 360; k++) { var p = c; var d = new Vector2(Mathf.Sin(k * Mathf.Deg2Rad), Mathf.Cos(k * Mathf.Deg2Rad)); for (int t = 0; t < 60; t++) { map.Move(ref p, d * (45 * .034f), b.hero.radius); if (!map.Free(p)) { bad++; break; } } } Need(bad == 0, n + "from there nobody runs through a wall");
            }
            // the picture agrees with the grid: houses and what replaces them can be switched, and every closed cell has something standing on it
            var city = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/City/Generated/City{suffix}.prefab")); Transform[] All(string name) => city.transform.Cast<Transform>().Where(t => t.name.StartsWith(name)).ToArray(); var houses = All(ShopHouses.House); var rest = All(ShopHouses.Instead); Need(houses.Length == 3 && rest.Length == 3 && houses.All(t => t.gameObject.activeSelf) && rest.All(t => !t.gameObject.activeSelf), n + "the houses stand until they are hidden");
            var low = rest.SelectMany(t => t.GetComponentsInChildren<MeshFilter>(true)).Where(m => !m.name.Contains("Glow") && !m.name.Contains("Far")).SelectMany(m => m.sharedMesh.vertices).Where(v => v.y < 1.2f).Select(v => new Vector2(v.x, v.z)).ToArray(); Need(low.Length > 0 && bare.Where(q => (q.flags & 1) != 0).All(q => low.Any(v => (v - Cell(map, q.cell)).sqrMagnitude < .8f * .8f)), n + "no invisible walls"); // tubs and planters have corners at most that far apart
            ShopHouses.Hide(); ShopHouses.Hide(); Need(houses.All(t => !t.gameObject.activeSelf) && rest.All(t => t.gameObject.activeSelf) && city.GetComponent<CityLight>().bare.Length == 0, n + "hidden, and something stands there instead"); UnityEngine.Object.DestroyImmediate(city);

            var sim = new Sim(b, map, 5, flow, id - 1) { God = true }; var bot = new Bot(sim, 2, 5); float way = 0; for (float t = 0; t < 90; t += .034f) { var p = sim.Pos; sim.Tick(.034f, bot.Step(.034f)); way += (sim.Pos - p).magnitude; sim.Events.Clear(); } Need(way > 200 && sim.Phase != Phase.Shop && map.Free(sim.Pos), n + $"a bot runs {way:0} m in 90 seconds without shops");
        }
        static Vector2 Cell(CityMap m, int k) => m.Origin + new Vector2(k % m.W + .5f, k / m.W + .5f) * CityMap.Cell;
        static bool[] Flood(bool[] open, int w, int from)
        {
            var seen = new bool[open.Length]; var q = new Queue<int>(); q.Enqueue(from); seen[from] = true;
            while (q.Count > 0) { int c = q.Dequeue(); foreach (int d in new[] { 1, -1, w, -w }) { int o = c + d; if (o >= 0 && o < open.Length && open[o] && !seen[o]) { seen[o] = true; q.Enqueue(o); } } } return seen;
        }
    }
}
