using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // The deck of level cards when there are no shops: weapons with their own numbers and buffs that work for all of them, both in a few slots.
    // When the slots are full only cards for what she already has come up, and that is what makes a build.
    public partial class Sim
    {
        public const int First = Wind + 1, MaxArms = 32; // First: the first helper in Balance.weapons
        public readonly int[] Arm = new int[MaxArms], BuffLv = new int[MaxArms]; readonly float[] arms = new float[MaxArms * (int)WS.N]; readonly int[] banArm = new int[MaxArms], banBuff = new int[MaxArms]; public readonly float[] DamageBy = new float[MaxArms];
        public int WeaponSlots, BuffSlots, Skips, Bans;
        void StartDeck() { var d = B.deck; WeaponSlots = d.weaponSlots; BuffSlots = d.buffSlots; Skips = d.skips; Bans = d.bans; Arm[0] = 1; }

        // One number of one weapon now: what it began with and all its upgrades.
        public float W(int w, WS s)
        {
            if (B.shops) return s == WS.Dmg ? B.sword.damage : s == WS.Crit || s == WS.CritDmg ? 0 : 1;
            float add = arms[w * (int)WS.N + (int)s]; return s == WS.Dmg ? (w == 0 ? (B.sword.damage + add) * Kit.damage : B.weapons[w].dmg + add) : s == WS.Count ? B.weapons[w].count + add : s == WS.Crit || s == WS.CritDmg ? add + (w == 0 && s == WS.Crit ? Kit.crit : 0) : 1 + add;
        }
        // The same for the helpers, by their place in Balance.skills; with shops they grow by a table.
        float Hits(int s) => (B.shops ? B.skills[s].damage[Mathf.Max(0, SkillLv[s] - 1)] : W(First + s, WS.Dmg)) * this[Stat.SkillDmg];
        float Every(int s) => B.shops ? B.skills[s].cooldown[SkillLv[s] - 1] : B.skills[s].cooldown[0] / (W(First + s, WS.Rate) * this[Stat.AtkSpeed] * Zeal);
        float Reach(int s) => B.shops ? B.skills[s].radius[Mathf.Max(0, SkillLv[s] - 1)] * this[Stat.Area] : B.skills[s].radius[0] * Wide(First + s);
        int Many(int s) => B.shops ? B.skills[s].count[SkillLv[s] - 1] : (int)W(First + s, WS.Count) + (int)this[Stat.Extra];
        // And for the elements.
        float Power(int e) => (B.shops ? B.sword.damage * this[Stat.SwordDmg] : W(e, WS.Dmg) * Kit.cooldown) * this[Stat.SkillDmg]; // elements work every few swings, so a quick blade makes each one weaker
        // Size has a ceiling, like the length of the blade: every next card adds less, and nothing grows past 1 + run.broad times its first size.
        public float Broad(float x) => x <= 1 || B.shops ? x : 1 + B.run.broad * (1 - Mathf.Exp((1 - x) / B.run.broad));
        float Wide(int w) => Broad(this[Stat.Area] * W(w, WS.Size));
        // The true size of a weapon with this much of its own share, of the length of the blade and of the size of all attacks, 1 = as it began. The blade has a ceiling of its own.
        float Sized(int w, float own, float range, float area) => w == 0 ? Soft(B.sword.range * Kit.range * range * Mathf.Pow(area, 0.7f) * own) / (B.sword.range * Kit.range) : Broad(area * own);
        public float SizeOf(int w, float more) => Sized(w, W(w, WS.Size) + more, this[Stat.Range], this[Stat.Area]);
        // How much wider everything she has really becomes by one card of a buff, the weapon that gains most: 0.03 = three percent.
        float Widens(Stat s, float add)
        {
            float best = 0; for (int w = 0; w < B.weapons.Length; w++) if (Arm[w] > 0 && (s == Stat.Range ? w == 0 : Array.Exists(B.weapons[w].ups, u => u.W == WS.Size)))
                best = Mathf.Max(best, Sized(w, W(w, WS.Size), this[Stat.Range] + (s == Stat.Range ? add : 0), this[Stat.Area] + (s == Stat.Area ? add : 0)) / SizeOf(w, 0) - 1); return best;
        }
        int More(int e) => B.shops ? 0 : (int)(W(e, WS.Count) + this[Stat.Extra]); // bolts, sickles and the like on top of what a trick gives

        int Free(int[] lv, int from, int slots) { for (int i = from; i < lv.Length; i++) if (lv[i] > 0) slots--; return slots; }
        public int FreeWeapons => Free(Arm, 1, WeaponSlots); public int FreeBuffs { get { int n = BuffSlots; for (int i = 0; i < B.buffs.Length; i++) if (BuffLv[i] > 0 && !Hers(B.buffs[i])) n--; return n; } }
        bool CanBuff(int i)
        {
            var b = B.buffs[i]; if (banBuff[i] > 0 || b.max > 0 && BuffLv[i] >= b.max || BuffLv[i] == 0 && FreeBuffs <= 0 && !Hers(b) || Hers(b) && b.hero != B.heroes[Hero].id || (b.S == Stat.Area || b.S == Stat.Range) && Widens(b.S, b.add) < B.run.least || b.S == Stat.Evade && Mathf.RoundToInt(Truly(b.S, b.add) * 100) == 0) return false; if (b.S != Stat.Extra && b.S != Stat.Time || b.S == Stat.Extra && Ranged) return true;
            for (int w = 1; w < B.weapons.Length; w++) if (Arm[w] > 0) foreach (var u in B.weapons[w].ups) if (u.W == (b.S == Stat.Extra ? WS.Count : WS.Time)) return true; return false; // one more of nothing is a dead card
        }
        bool CanArm(int w) => banArm[w] == 0 && Arm[w] < B.deck.maxLevel && (Arm[w] > 0 || FreeWeapons > 0);

        void DealArms() { Cards.Clear(); while (Cards.Count < 3 && DealOne(Element == 0 && FreeWeapons > 0 && Cards.Count == 0)) { } }
        bool DealOne(bool spark) // spark: this one is a new element, so the sword gets its colour early
        {
            bool weapon = spark || Rng.F() < 0.5f; for (int side = 0; side < 2; side++, weapon = !weapon)
            {
                float sum = 0; int pick = -1; int n = weapon ? B.weapons.Length : B.buffs.Length; var d = B.deck;
                for (int i = 0; i < n; i++)
                {
                    if (weapon ? !CanArm(i) : !CanBuff(i)) continue; if (spark && (i == 0 || i > Wind)) continue; if (Cards.Exists(c => c.Kind == (weapon ? 4 : 5) && c.Index == i)) continue;
                    float w = (weapon ? Arm[i] : BuffLv[i]) > 0 ? d.same : d.fresh * (weapon && i > 0 && i <= Wind ? d.spark : 1); sum += w; if (Rng.F() * sum < w) pick = i;
                }
                if (pick < 0) { spark = false; continue; } var card = new Card { Kind = weapon ? 4 : 5, Index = pick, Rarity = RollRarity(0) };
                if (!weapon) card.Value = B.buffs[pick].add * (Whole(B.buffs[pick].S) ? 1 : B.rarities[card.Rarity].mul); else if (Arm[pick] > 0) Upgrades(ref card); else card.Rarity = 0;
                Cards.Add(card); return true;
            }
            return false;
        }
        // Which of its numbers grow: one or two of a common card, always two of a better one. Every few levels an element learns a trick as well, then only one.
        void Upgrades(ref Card c)
        {
            var ups = new List<int>(); for (int i = 0; i < B.weapons[c.Index].ups.Length; i++) if (!Full(c.Index, i)) ups.Add(i + 1); int a = Rng.Int(ups.Count), b = -1; if (c.Index > 0 && c.Index <= Wind && (Arm[c.Index] + 1) % B.deck.trick == 0) c.Trick = Trick(c.Index);
            if (c.Trick == 0 && ups.Count > 1 && (c.Rarity > 0 || Rng.F() < B.deck.two)) { b = Rng.Int(ups.Count - 1); if (b >= a) b++; }
            c.U1 = ups[a]; c.U2 = b < 0 ? 0 : ups[b];
        }
        // Such a card would give nothing: the bolt out of the blade already leaps as often as it may, or the weapon is as wide as it gets.
        bool Full(int w, int up)
        {
            var u = B.weapons[w].ups[up]; if (u.W == WS.Size) return SizeOf(w, u.add) < SizeOf(w, 0) * (1 + B.run.least);
            return w == Lightning && u.W == WS.Count && 3 + More(w) + (Has("l2") ? 1 + Rank("l2") : 0) >= B.magic.leaps;
        }
        int Trick(int e) { int n = 0, pick = 0; for (int i = 1; i < B.nodes.Length; i++) if (B.nodes[i].branch == e && Rank(B.nodes[i].id) == 0 && CanTake(B.nodes[i])) { n++; if (Rng.Int(n) == 0) pick = i; } return pick; }
        public float UpgradeOf(in Card c, int u) { var up = B.weapons[c.Index].ups[u - 1]; return up.W == WS.Count ? up.add : up.add * B.rarities[c.Rarity].mul; }

        void TakeArm(Card c)
        {
            if (c.Kind == 5) { BuffLv[c.Index]++; Apply(B.buffs[c.Index].S, c.Value); return; }
            int w = c.Index; Arm[w]++; Bought++; if (w >= First) SkillLv[w - First] = Mathf.Min(B.skills[w - First].damage.Length, Arm[w]);
            if (c.U1 > 0) arms[w * (int)WS.N + (int)B.weapons[w].ups[c.U1 - 1].W] += UpgradeOf(c, c.U1); if (c.U2 > 0) arms[w * (int)WS.N + (int)B.weapons[w].ups[c.U2 - 1].W] += UpgradeOf(c, c.U2);
            if (w > 0 && w <= Wind && Arm[w] == 1) Own(Array.Find(B.nodes, n => n.id == "?lfmw"[w] + "1")); if (c.Trick > 0) Own(B.nodes[c.Trick]); if (w <= Wind) Emit(Ev.Node, Pos, 0, w);
        }
        // The two great steps of the drone, said on its card on the level that brings them and once before.
        public string DroneNews(int w) { var d = B.drone; if (d == null || w != First + 2) return ""; int l = Arm[w] + 1; return l == d.rocketLevel ? "Дрон отримує РАКЕТИ!" : l == d.raidLevel ? "Дрон скидає БОМБИ рядком!" : l < d.rocketLevel ? "Ракети з рівня " + d.rocketLevel : l < d.raidLevel ? "Бомби з рівня " + d.raidLevel : ""; }
        // What a buff says about this much of it. more: what it is about to add, for the ceiling of the healing.
        public string BuffText(int i, float much, float more) => string.Format(TextOf(B.buffs[i].id, B.buffs[i].text), Number(B.buffs[i].S, much), Number(Stat.Regen, LeechMost(B.buffs[i].S == Stat.Leech ? more : 0)));
        float Truly(Stat s, float add) => s == Stat.Evade ? DodgeAt(this[Stat.Evade] + add) - Dodge : s == Stat.Area || s == Stat.Range ? Widens(s, add) : add; // what has a ceiling says what is left of it
        public float Summed(Stat s, float sum) => s == Stat.Evade ? Dodge : s == Stat.Area ? Broad(this[s]) - 1 : s == Stat.Range ? Sized(0, 1, this[s], 1) - 1 : sum; // and the same for all cards of a buff together
        string ArmText(Card c) => c.Kind == 5 ? BuffText(c.Index, Truly(B.buffs[c.Index].S, c.Value), c.Value) : c.Trick > 0 ? TextOf(B.nodes[c.Trick].id, B.nodes[c.Trick].text) : TextOf(B.weapons[c.Index].id, B.weapons[c.Index].text);

        // Nothing here is worth it: a few coins instead. Or never show this one again in this run.
        public bool Skip() { if (Phase != Phase.Cards || Skips <= 0 || B.shops) return false; Skips--; Pay(10); Phase = Phase.Running; NextChoice(); return true; }
        public bool Ban(int i)
        {
            if (Phase != Phase.Cards || Bans <= 0 || i < 0 || i >= Cards.Count || Cards[i].Kind < 4 || Cards[i].Kind == 4 && Cards[i].Index == 0) return false;
            Bans--; var c = Cards[i]; (c.Kind == 4 ? banArm : banBuff)[c.Index] = 1; Cards.RemoveAt(i); if (DealOne(false)) { var n = Cards[Cards.Count - 1]; Cards.RemoveAt(Cards.Count - 1); Cards.Insert(i, n); } if (Cards.Count == 0) { Phase = Phase.Running; NextChoice(); } return true;
        }
        // For tests and the bench: by the id of a weapon, a buff or a trick.
        public bool GiveArm(string id, int levels = 1)
        {
            int w = Array.FindIndex(B.weapons, x => x.id == id), b = Array.FindIndex(B.buffs, x => x.id == id); if (w < 0 && b < 0) return false;
            for (int k = 0; k < levels; k++) { var c = new Card { Kind = w >= 0 ? 4 : 5, Index = Mathf.Max(w, b) }; if (b >= 0) c.Value = B.buffs[b].add; else if (Arm[w] > 0) Upgrades(ref c); TakeArm(c); } return true;
        }
        // A run of build 2, bought in shops, goes on with the same strength: what it had is written down as upgrades.
        void FromShops()
        {
            StartDeck(); int n = (int)WS.N; arms[(int)WS.Dmg] = B.sword.damage * (this[Stat.SwordDmg] - 1); Arm[0] = Mathf.Max(1, Rank("core"));
            for (int e = Lightning; e <= Wind; e++) { int all = 0; foreach (var q in B.nodes) if (q.branch == e) all += Rank(q.id); Arm[e] = all; if (all > 0) arms[e * n] = arms[0]; }
            for (int s = 0; s < SkillLv.Length; s++) if ((Arm[First + s] = SkillLv[s]) > 0) { var k = B.skills[s]; int l = SkillLv[s] - 1; int at = (First + s) * n; arms[at] = k.damage[l] - k.damage[0]; arms[at + (int)WS.Count] = k.count[l] - k.count[0]; arms[at + (int)WS.Size] = k.radius[l] / k.radius[0] - 1; arms[at + (int)WS.Rate] = k.cooldown[0] / k.cooldown[l] - 1; }
            for (int i = 0; i < B.rewards.Length; i++) if (Has(B.rewards[i].id)) Items[i] = 1;
            S[(int)Stat.SwordDmg] = 1; S[(int)Stat.Damage] += B.run.dmgPerLevel * (Level - 1);
        }
    }
}
