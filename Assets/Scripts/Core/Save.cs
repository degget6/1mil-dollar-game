using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Night
{
    // A run put away and taken up again. Every plain number of the rules is saved by its name, so a new counter in Sim is carried without a word here.
    // The crowd is not saved: it comes back at once in the same number, out of reach, and she has a moment of grace. Health, danger and the boss stay as they were.
    public partial class Sim
    {
        public const int SaveVersion = 2; public const float Grace = 2.5f; // raise the version when balance.json reorders skills or stat cards: they are saved by place
        // What must not come back: the moment itself (a dash, a jump, a blow in the air), places in arrays, and the grid of the city.
        static readonly HashSet<string> Passing = new HashSet<string> { "SafeT", "DashT", "Look", "Vel", "Air", "AirV", "LandT", "jumpT", "spanG", "hoverT", "leaps", "crossed", "hover", "ground", "glide", "hitT", "hurlT", "volley", "volleyN", "volleyGuard", "volleyT", "volleyGap", "volleyDmg", "volleyPush", "ShadowT", "EN", "BossIndex", "ShopIndex", "DoorPos", "flowT", "flowAt", "God", "hw", "hh", "head", "next", "found", "rowOf", "mix", "roles", "inChain" };
        static readonly FieldInfo[] Kept = Array.FindAll(typeof(Sim).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), f => !Passing.Contains(f.Name) && f.Name[0] != '<' && Array.IndexOf(new[] { typeof(int), typeof(float), typeof(bool), typeof(Vector2), typeof(int[]), typeof(float[]) }, f.FieldType) >= 0);
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string F(float v) => v.ToString("R", Inv); static float F(string t) { float v = float.Parse(t, NumberStyles.Float, Inv); return float.IsNaN(v) || float.IsInfinity(v) ? throw new FormatException(t) : v; } static int I(string t) => int.Parse(t, NumberStyles.Integer, Inv);
        static string Text(object v) => v is float f ? F(f) : v is Vector2 p ? F(p.x) + " " + F(p.y) : v is float[] fs ? string.Join(" ", Array.ConvertAll(fs, F)) : v is int[] n ? string.Join(" ", n) : Convert.ToString(v, Inv);

        // more: lines "name=value" of the caller, he gets them back from SaveFile.Parse.
        public string Save(string more = "")
        {
            var t = new StringBuilder("night=" + SaveVersion + "\n"); foreach (var f in Kept) t.Append(f.Name).Append('=').Append(Text(f.GetValue(this))).Append('\n'); if (!Grounded) t.Append("Pos=" + Text(ground) + "\n"); // not in the air: where she jumped from
            t.Append("stage=" + Stage + "\nrng=" + Rng.s + "\ncrowd=" + EN + "\ncards=" + (Phase == Phase.Cards ? string.Join(";", Cards.ConvertAll(c => c.Kind + " " + c.Index + " " + c.Rarity + " " + F(c.Value) + " " + c.U1 + " " + c.U2 + " " + c.Trick)) : "") + "\nnodes=");
            foreach (var id in Nodes) t.Append(id + " " + Rank(id) + ";"); t.Append("\ngems="); foreach (var g in Gems) t.Append(F(g.Pos.x) + " " + F(g.Pos.y) + " " + g.Kind + " " + g.Xp + ";");
            if (BossIndex >= 0) t.Append("\nboss=" + F(E[BossIndex].Pos.x) + " " + F(E[BossIndex].Pos.y) + " " + F(E[BossIndex].Hp) + " " + F(E[BossIndex].MaxHp)); return t + "\n" + more + "end=1\n";
        }
        // Call it on a new Sim made for the saved city. Throws when the save does not fit: throw that Sim away then.
        public void Restore(Dictionary<string, string> d)
        {
            if (I(d["stage"]) != Stage || RouteOf(B, d)[Stage] != Place) throw new FormatException("another city"); Fields(d);
            Nodes.Clear(); ranks.Clear(); foreach (var q in Rows(d["nodes"])) { bool node = Array.Exists(B.nodes, n => n.id == q[0]); if (!node && !Array.Exists(B.rewards, r => r.id == q[0])) continue; Nodes.Add(q[0]); if (node) ranks[q[0]] = Math.Max(1, I(q[1])); } if (!Has("core")) throw new FormatException("no blade");
            for (int i = 0; i < SkillLv.Length; i++) SkillLv[i] = Mathf.Clamp(SkillLv[i], 0, B.skills[i].damage.Length);
            foreach (var q in Rows(d["cards"])) { var c = new Card { Kind = I(q[0]), Index = I(q[1]), Rarity = I(q[2]), Value = F(q[3]) }; if (q.Length > 6) { c.U1 = I(q[4]); c.U2 = I(q[5]); c.Trick = I(q[6]); } if (c.Index < 0 || c.Index >= (c.Kind == 1 ? B.skills.Length : c.Kind == 2 ? B.rewards.Length : c.Kind == 4 ? B.weapons.Length : c.Kind == 5 ? B.buffs.Length : B.stats.Length) || c.Kind == 4 && (c.U1 < 0 || c.U2 < 0 || Mathf.Max(c.U1, c.U2) > B.weapons[c.Index].ups.Length || c.Trick < 0 || c.Trick >= B.nodes.Length) || c.Rarity < 0 || c.Rarity >= B.rarities.Length) throw new FormatException("card"); Cards.Add(c); }
            foreach (var q in Rows(d["gems"])) Gems.Add(new Gem { Pos = new Vector2(F(q[0]), F(q[1])), Kind = I(q[2]), Xp = I(q[3]) }); for (int k = Gems.FindLastIndex(g => g.Kind == 2) - 1; k >= 0; k--) if (Gems[k].Kind == 2) Gems.RemoveAt(k); // nights saved before build 3.6 lie full of magnets
            if (!B.shops && !d.ContainsKey("Arm")) { FromShops(); Cards.Clear(); if (Cards.Count == 0 && d["cards"] != "") LevelPoints++; }
            if (Hp <= 0 || S[(int)Stat.MaxHp] <= 0 || Level < 1 || Time < 0 || !Map.Free(Pos)) throw new FormatException("numbers");
            if (BossDead) { EN = 0; if (!LastStage && !DoorOpen) OpenDoor(); /* a save from when this city was the last one */ } else if (d.TryGetValue("boss", out var boss)) { var q = Rows(boss)[0]; ref Enemy e = ref E[0]; e.Mode = 0; e.Pos = new Vector2(F(q[0]), F(q[1])); e.Hp = F(q[2]); e.MaxHp = F(q[3]); BossIndex = 0; } else if (!BossAsleep) throw new FormatException("boss");
            ground = Pos; Flow.Build(Pos); int crowd = Mathf.Min(I(d["crowd"]), MaxE - 20); for (int k = 0; k < 200 && EN < crowd; k++) { spawnAcc = 12; Spawn(0); }
            var deck = (arms.Clone(), S.Clone(), Arm.Clone()); int owed = LevelPoints; Fields(d); if (!B.shops && !d.ContainsKey("Arm")) { ((float[])deck.Item1).CopyTo(arms, 0); ((float[])deck.Item2).CopyTo(S, 0); ((int[])deck.Item3).CopyTo(Arm, 0); LevelPoints = owed; } OwnKit(); Rng.s = uint.Parse(d["rng"], Inv); SafeT = Grace; Events.Clear(); Phase = Cards.Count > 0 ? Phase.Cards : Phase.Running; // the numbers once more: the newcomers have rolled dice
        }
        // The way of the saved night. Nights from before build 3.16 know only the usual one.
        public static int[] RouteOf(Balance b, Dictionary<string, string> d)
        {
            var r = Straight(b); if (!d.TryGetValue("Route", out var t)) return r; var q = t.Split(' '); for (int i = 0; i < r.Length && i < q.Length; i++) { int p = I(q[i]); if (p < 0 || p >= b.Places) throw new FormatException("place"); r[i] = p; } return r;
        }
        static List<string[]> Rows(string t) { var l = new List<string[]>(); foreach (var x in t.Split(';', StringSplitOptions.RemoveEmptyEntries)) l.Add(x.Split(' ')); return l; }
        void Fields(Dictionary<string, string> d)
        {
            foreach (var f in Kept)
            {
                if (!d.TryGetValue(f.Name, out var t)) continue; var q = t.Split(' '); var y = f.FieldType; // a counter the save does not know keeps its first value
                if (y == typeof(int)) f.SetValue(this, I(t)); else if (y == typeof(float)) f.SetValue(this, F(t)); else if (y == typeof(bool)) f.SetValue(this, bool.Parse(t)); else if (y == typeof(Vector2)) f.SetValue(this, new Vector2(F(q[0]), F(q[1])));
                else { var a = (Array)f.GetValue(this); for (int i = 0; i < a.Length && i < q.Length; i++) a.SetValue(y == typeof(int[]) ? I(q[i]) : (object)F(q[i]), i); }
            }
        }
    }

    // One file with one run. Written aside and then put in place whole, so a crash in the middle leaves the old one. Writes follow each other on another thread: the street does not wait for the disk.
    public static class SaveFile
    {
        static Task last = Task.CompletedTask; public static string Error;
        public static void Write(string path, string text, bool now = false) { last = last.ContinueWith(_ => { try { Put(path, text); } catch (Exception e) { Error = e.Message; } }, TaskScheduler.Default); if (now) last.Wait(); }
        static void Put(string path, string text)
        {
            string aside = path + ".new"; using (var f = new FileStream(aside, FileMode.Create)) { var b = Encoding.UTF8.GetBytes(text); f.Write(b, 0, b.Length); f.Flush(true); } if (File.Exists(path)) File.Replace(aside, path, null); else File.Move(aside, path);
        }
        public static void Delete(string path) { last.Wait(); try { File.Delete(path); File.Delete(path + ".new"); } catch (Exception e) { Error = e.Message; } }
        // Null when there is nothing to go on with: no file, another version, a broken or cut file.
        public static Dictionary<string, string> Read(string path) { last.Wait(); try { return File.Exists(path) ? Parse(File.ReadAllText(path)) : null; } catch (Exception e) { Error = e.Message; return null; } }
        public static Dictionary<string, string> Parse(string text)
        {
            var d = new Dictionary<string, string>(); foreach (var l in text.Split('\n')) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i)] = l.Substring(i + 1); }
            return d.TryGetValue("night", out var v) && v == Sim.SaveVersion.ToString() && d.ContainsKey("end") && d.ContainsKey("stage") ? d : null;
        }
    }
}
