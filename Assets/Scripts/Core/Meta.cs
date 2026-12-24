using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Night
{
    // What stays after a night: stars, the looks they opened, which secret mixes were found. A small file of its own, night.meta; the run, the journal and the records are other files.
    public class Meta
    {
        public const int Version = 1;
        public int Stars, Earned, Runs; public string Look = "look_steel", Blade = "sword", Hero = "coat"; public readonly HashSet<string> Open = new HashSet<string>(), Mixes = new HashSet<string>(); readonly SortedDictionary<string, int> heard = new SortedDictionary<string, int>(StringComparer.Ordinal); // how many lines of each row of the story were told
        string path; bool locked; readonly Dictionary<string, string> strange = new Dictionary<string, string>(); // locked: written by a newer game, only read. strange: lines this version does not know are kept

        public static Meta Load(string path)
        {
            var m = new Meta { path = path }; if (path == null || !File.Exists(path)) return m;
            try { m.Read(File.ReadAllText(path)); }
            catch (Exception) { try { File.Copy(path, path + ".broken", true); } catch (Exception) { m.locked = true; } } // a broken file is put aside, never thrown away
            return m;
        }
        void Read(string text)
        {
            var d = new Dictionary<string, string>(); foreach (var l in text.Split('\n')) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i)] = l.Substring(i + 1).Trim(); }
            if (!d.TryGetValue("meta", out var v) || !d.ContainsKey("end")) throw new Exception("not whole"); locked = int.Parse(v) > Version; int I(string k) => d.TryGetValue(k, out var t) ? int.Parse(t, CultureInfo.InvariantCulture) : 0;
            Stars = I("stars"); Earned = I("earned"); Runs = I("runs"); if (d.TryGetValue("look", out var a)) Look = a; if (d.TryGetValue("blade", out var b)) Blade = b; if (d.TryGetValue("hero", out var h)) Hero = h;
            foreach (var x in (d.TryGetValue("open", out var o) ? o : "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) Open.Add(x); foreach (var x in (d.TryGetValue("mixes", out var q) ? q : "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) Mixes.Add(x);
            foreach (var x in (d.TryGetValue("heard", out var w) ? w : "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) { int c = x.IndexOf(':'); if (c > 0 && int.TryParse(x.Substring(c + 1), out int n)) heard[x.Substring(0, c)] = n; }
            if (!locked) Refund();
            foreach (var k in d) if (Array.IndexOf(new[] { "meta", "stars", "earned", "runs", "look", "blade", "hero", "open", "mixes", "heard", "end" }, k.Key) < 0) strange[k.Key] = k.Value;
        }
        // Every night starts from nothing: only looks stay. What older versions sold as strength is taken back and its stars are returned.
        void Refund() { foreach (var (id, price) in new[] { ("slot_weapon", 150), ("slot_buff", 150), ("twins", 20), ("umbrella", 60) }) if (Open.Remove(id)) Stars += price; }
        public string Text() => $"meta={Version}\nstars={Stars}\nearned={Earned}\nruns={Runs}\nlook={Look}\nblade={Blade}\nhero={Hero}\nopen={string.Join(" ", Open.OrderBy(x => x))}\nmixes={string.Join(" ", Mixes.OrderBy(x => x))}\nheard={string.Join(" ", heard.Select(x => x.Key + ":" + x.Value))}\n" + string.Concat(strange.Select(k => k.Key + "=" + k.Value + "\n")) + "end=1\n";
        public void Save() { if (path != null && !locked) SaveFile.Write(path, Text(), true); }

        // Even the shortest night gives ten: the first look opens after the first run, the first weapon by the third.
        public static int Worth(Sim s) => Math.Max(10, (int)(s.Total / 60 * 0.6f) + s.Stage * 8 + (s.LastStage && s.BossDead ? 20 : 0) + s.Deliveries);
        public int Finish(Sim s) { int n = Worth(s); Stars += n; Earned += n; Runs++; Save(); return n; }
        public int Heard(string row) => heard.TryGetValue(row, out int n) ? n : 0;
        public int Hear(string row) { int n = Heard(row); heard[row] = n + 1; Save(); return n; }
        public bool Found(string mix) { if (!Mixes.Add(mix)) return false; Save(); return true; }
        public bool Has(Balance.Prize p) => p.price == 0 || Open.Contains(p.id);
        public bool Buy(Balance.Prize p) { if (p.price < 0 || Has(p) || Stars < p.price) return false; Stars -= p.price; Open.Add(p.id); Choose(p); Save(); return true; }
        public void Choose(Balance.Prize p) { if (!Has(p)) return; if (p.kind == "look") Look = p.id; if (p.kind == "blade") Blade = p.id; if (p.kind == "hero") Hero = p.id; Save(); }
        // Only heroines on the shelf can be played; the others wait in balance.json until they are drawn anew.
        public static Balance.Prize[] Cast(Balance b) => Array.FindAll(b.prizes, p => p.kind == "hero");
        public int HeroIn(Balance b) { var cast = Cast(b); string id = cast.Length == 0 || cast.Any(p => p.id == Hero) ? Hero : cast[0].id; return Math.Max(0, Array.FindIndex(b.heroes, x => x.id == id)); }
        // Before the first step of a new run.
        public void Dress(Sim s) => s.Outfit(Array.Exists(s.B.prizes, p => p.id == Blade && Has(p)) ? Blade : "sword", HeroIn(s.B));
        public Balance.Prize Next(Balance b) => b.prizes.Where(p => p.price > 0 && !Has(p)).OrderBy(p => p.price).FirstOrDefault();
    }

    public partial class Sim
    {
        // What she holds and who she is; chosen in the menu, kept in the save of the run.
        public int BladeKind, Hero; float dodgeT; public Balance.Blade Kit => B.blades[BladeKind];
        public void Outfit(string blade, int hero = 0) { BladeKind = Math.Max(0, Array.FindIndex(B.blades, x => x.id == blade)); SetHero(hero); }
        float rushDash; // seconds of quick blows after every dash
        public void SetHero(int i)
        {
            Hero = Math.Clamp(i, 0, B.heroes.Length - 1); var h = B.heroes[Hero]; S[(int)Stat.MaxHp] = Hp = B.hero.hp * h.hp; S[(int)Stat.Speed] = h.speed; S[(int)Stat.StaminaRegen] = h.staminaRegen; rushDash = h.rush; OwnKit();
        }
        void OwnKit() { string kit = B.heroes[Hero].kit; if (!string.IsNullOrEmpty(kit)) BladeKind = Array.FindIndex(B.blades, x => x.id == kit); else if (Ranged) BladeKind = 0; } // the bolt and the rifle belong to their heroes
        // The heroine in the coat: a blow dodged by a dash at the last moment slows everyone for a while.
        void Dodged() { if (!B.heroes[Hero].slow || DashT <= 0 || dodgeT > 0) return; dodgeT = 3; SlowT = 1.6f; Emit(Ev.TimeSlow, Pos); }
    }
}
