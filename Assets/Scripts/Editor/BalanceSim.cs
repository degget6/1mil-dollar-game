using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Night.EditorTools
{
    // Headless: bots of five kinds play the first city by of the real rules. The table goes to Logs/balance-sim.md, docs/balance-report.md is written by hand from bigger runs
    public static class BalanceSim
    {
        class R { public float Time, Dmg; public bool Won, Boss; public int Level, Kills, Peak, Nodes, Deliveries; public float[] LevelAt = new float[60]; public float Dps5, Dps10, BossTime; }

        static CityMap Map()
        {
            var t = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/citymap.bytes");
            return t != null ? CityMap.Load(t.bytes) : TestMap.Make();
        }

        public static void Run()
        {
            try
            {
                var args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-runs"), runs = at > 0 ? int.Parse(args[at + 1]) : 60;
                string json = File.ReadAllText("Assets/Resources/balance.json"); var map = Map(); var sb = new StringBuilder(); var clock = System.Diagnostics.Stopwatch.StartNew();
                sb.AppendLine("| Гравець | Забігів | Перемог | 95% інтервал | Дожили до боса | Медіана часу | 25-75% | Рівень | Убито | Вузлів | Доставок | Макс. натовп |").AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
                string[] names = { "Перший вечір", "Новачок", "Звичайний", "Досвідчений", "Схожий на власника" };
                for (int k = -1; k <= Bot.Owner; k++)
                {
                    int skill = k; var res = new R[runs];
                    Parallel.For(0, runs, () => (Balance.Parse(json), new Flow(map)), (i, _, loc) => { res[i] = Play(loc.Item1, map, loc.Item2, skill, 1000 * (skill + 1) + i); return loc; }, _ => { });
                    var t = res.Select(r => r.Time).OrderBy(x => x).ToArray(); Func<float, string> q = f => TimeSpan.FromSeconds(t[(int)(f * (runs - 1))]).ToString(@"m\:ss");
                    string line = $"| {names[k + 1]} | {runs} | {res.Count(r => r.Won) * 100 / runs}% | {Wilson(res.Count(r => r.Won), runs)} | {res.Count(r => r.Boss) * 100 / runs}% | {q(.5f)} | {q(.25f)}-{q(.75f)} | {res.Average(r => r.Level):0} | {res.Average(r => r.Kills):0} | {res.Average(r => r.Nodes):0.0} | {res.Average(r => r.Deliveries):0.0} | {res.Max(r => r.Peak)} |";
                    sb.AppendLine(line); Debug.Log("NIGHT " + line);
                    var bs = res.Where(r => r.Boss).ToArray(); var ws = res.Where(r => r.Won).ToArray(); if (bs.Length > 0) Debug.Log($"NIGHT {names[k + 1]} dps 0-5 {bs.Average(r => r.Dps5):0} dps 5-10 {bs.Average(r => r.Dps10):0}; boss fight when won {(ws.Length > 0 ? ws.Average(r => r.BossTime) : 0):0} s; stuck at time limit {res.Count(r => r.Time > 1795 && !r.Won)}");
                    Debug.Log("NIGHT level times " + names[k + 1] + ": " + string.Join(" ", new[] { 2, 3, 5, 10, 15, 20, 25, 30 }.Select(l => { var a = res.Select(r => r.LevelAt[l]).Where(x => x > 0).ToArray(); return a.Length == 0 ? l + ":-" : $"{l}:{a.Average():0}s"; })));
                }
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/balance-sim.md", "# Симуляція балансу\n\nБоти грають справжні правила гри з Assets/Resources/balance.json без графіки. Це не живі люди: цифри показують напрямок, а не точний досвід гравця.\n\n" + sb);
                Debug.Log($"NIGHT sim took {clock.Elapsed.TotalSeconds:0} s"); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // 95% Wilson interval of a win rate, in percent
        static string Wilson(int won, int n) { double p = (double)won / n, z = 1.96, d = 1 + z * z / n, c = (p + z * z / (2 * n)) / d, h = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n)) / d; return $"{(c - h) * 100:0}-{(c + h) * 100:0}%"; }

        // Compare variants: every json in Logs/try is played, one short line per skill, nothing is saved
        public static void Try()
        {
            int runs = 20; var map = Map();
            foreach (var f in Directory.GetFiles("Logs/try", "*.json").OrderBy(x => x)) for (int k = 0; k < 3; k++)
            {
                string json = File.ReadAllText(f); int skill = k; var res = new R[runs]; Parallel.For(0, runs, () => (Balance.Parse(json), new Flow(map)), (i, _, loc) => { res[i] = Play(loc.Item1, map, loc.Item2, skill, 1000 * skill + i); return loc; }, _ => { });
                var t = res.Select(r => r.Time).OrderBy(x => x).ToArray(); Debug.Log($"NIGHT {Path.GetFileNameWithoutExtension(f)} skill {k} wins {res.Count(r => r.Won) * 100 / runs}% boss {res.Count(r => r.Boss) * 100 / runs}% deaths at " + string.Join(" ", res.Where(r => !r.Won).Where((_, n) => n % 2 == 0).Select(r => (r.Time / 60).ToString("0.0")).OrderBy(x => float.Parse(x))) + $" | level {res.Average(r => r.Level):0} fight {res.Where(r => r.Won).Select(r => r.BossTime).DefaultIfEmpty(0).Average():0} s");
            }
            EditorApplication.Exit(0);
        }

        static R Play(Balance b, CityMap map, Flow flow, int skill, int seed)
        {
            var s = new Sim(b, map, seed, flow); var bot = new Bot(s, skill, seed); var r = new R(); float woke = 0; const float dt = 1 / 30f;
            while (!s.BossDead && s.Phase != Phase.Lost && s.Time < 1800) // the first city only, whole nights are in Tools/bench
            {
                s.Tick(dt, bot.Step(dt)); if (woke == 0 && !s.BossAsleep) woke = s.Time; r.Peak = Math.Max(r.Peak, s.EN); if (s.Level < 60 && r.LevelAt[s.Level] == 0) r.LevelAt[s.Level] = s.Time; s.Events.Clear(); if (!map.Free(s.Pos)) throw new Exception($"NIGHT hero in a wall at {s.Pos}, seed {seed}, time {s.Time}");
                if (r.Dps5 == 0 && s.Time > 300) r.Dps5 = s.DamageDone; if (r.Dps10 == 0 && s.Time > 600) { r.Dps10 = s.DamageDone; }
            }
            if (s.Time >= 1800) { string l = $"NIGHT timeout seed {seed} skill {skill} hero {s.Pos} hp {s.Hp:0} level {s.Level} kills {s.Kills} alive {s.EN} phase {s.Phase}"; for (int i = 0; i < s.EN; i++) if (s.E[i].Type == 4) l += $" boss {s.E[i].Pos} mode {s.E[i].Mode} hp {s.E[i].Hp:0}/{s.E[i].MaxHp:0} away {(s.E[i].Pos - s.Pos).magnitude:0} flow {flow.Dir(s.E[i].Pos)}"; int near = 0; for (int i = 0; i < s.EN; i++) if ((s.E[i].Pos - s.Pos).magnitude < 12) near++; Debug.Log(l + " near " + near); }
            r.BossTime = woke > 0 ? s.Time - woke : 0; r.Dps10 = (r.Dps10 - r.Dps5) / 300; r.Dps5 /= 300; r.Time = s.Time; r.Won = s.BossDead; r.Boss = !s.BossAsleep; r.Level = s.Level; r.Kills = s.Kills; r.Nodes = s.Nodes.Count - 1; r.Deliveries = s.Deliveries; return r;
        }
    }
}
