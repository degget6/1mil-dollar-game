using System;
using System.Linq;
using UnityEngine;

namespace Night
{
    public enum Stat { MaxHp, Regen, Armor, Damage, AtkSpeed, Crit, CritDmg, Speed, Magnet, Stamina, StaminaRegen, Area, XpGain, CoinGain, Leech, Luck, SwordDmg, Knock, BigDmg, Range, Arc, DashCost, SkillDmg, Time, Evade, Extra, Curse, Moths, MothDmg, MothRate, MothJump, MothBurst, Dust, Sting, Dashes, Count } // new ones go to the end: runs are saved by place
    public enum WS { Dmg, Size, Count, Rate, Crit, CritDmg, Knock, Time, N } // what one weapon can have more of

    // All numbers live in Resources/balance.json. The game and the balance simulation read the same file.
    [Serializable] public class Balance
    {
        [Serializable] public class Hero { public float hp, regen, armor, speed, crit, critDmg, magnet, radius, hurtPause, stamina, staminaRegen, staminaDelay, dashCost, dashSpeed, dashTime, dashSafe, sprintMul, sprintCost, jumpHeight, jumpTime, jumpCost, jumpBuffer, jumpClear, chargeClear, landPause, airTurn; public int rerolls; }
        [Serializable] public class Sword { public float damage, cooldown, range, arc, knock, thirdMul, hitDelay, dash, dashMore, dashR, dashRest, fury, furyGain, furyFade, reachSoft, reachMost; } // dash: share of a blow that Shift deals to everyone on the way, dashMore: more of it for every extra dash, dashRest: seconds until one is back; fury: how much longer the blade gets in a row of kills
        [Serializable] public class Run
        {
            public float xpBase, xpPow, xpMul, championDmg, speedPerMin, dmgPerLevel, hordeTime, hordeCrowd, championHp, championSpeed, questFirst, questPause, questTime, healChance, healLuck, healEarly, healAmount, foodPerMin, leechMax, leechFrom, leechMore, magnetChance, carryCrowd, carryRate;
            public float broad, least, wakeR, lootDanger, lootStage, hordeEvery, championEvery, bossSkin, bossGuard, bossSoft, arrive, arriveFrom, magnetEvery, steady, speedLate; public int maxAlive, hordeMax, championXp;
        }
        [Serializable] public class Wave { public float at, alive, rate; public float[] mix, roles; }
        [Serializable] public class Roles { public float chargerHp, bearerHp, guard, rushWarn, rushSpeed, rushLength, rushDmg, rushTired, ambush, lunge; }
        [Serializable] public class Enemy { public string id, name; public float hp, dmg, speed, radius, reach, attack, heavy, coins, area, share, from; public int xp, role; } // area: radius of its marked blow, 0 = by size; share of the crowd and the danger it comes at: only for Level.extra
        [Serializable] public class Boss { public float slamRadius, chargeSpeed, chargeTime, chargeWarn, ringSpeed, pause, ragePerMin, crowd, whip, rideWarn, rideR, rideDmg, dark, throwR, throwDmg, sweepR, sweepDmg; public int summon, ringCount, rides, rocks, throws, lines; } // rides > 0: the Director, whip = its length, dark = seconds without light; rocks: so many stones fall from the sky onto marked circles (rideWarn, rideR, rideDmg)
        [Serializable] public class Rarity { public string name; public float weight, luck, mul; }
        [Serializable] public class StatCard { public string id, stat, stat2, name, text, icon; public float add, add2, max; [NonSerialized] public Stat S, S2; }
        [Serializable] public class Skill { public string id, name, icon, text; public float[] damage, radius, cooldown; public int[] count; }
        [Serializable] public class Node { public string id, name, text, up, stat, stat2, special; public string[] need; public int branch, price, ranks; public float x, y, add, add2; public bool big; }

        // The deck without shops. slots: how many weapons besides the sword and how many buffs fit. same, fresh, spark: how often an owned thing, a new one and a new element come. trick: every so many levels an element learns a trick. The rest replaces the numbers of run and rarities.
        // How the crowd grows, the way Megabonk counts it (docs/balance-report.md): by the minutes of the night, by the city and by the minutes in it, never by what the hero has. hpMin, dmgMin: share of the first strength added every minute of the night. rank: tougher ones join every minute in a city. swarmHp, swarmDmg: how many times it grows every minute after the city is overrun. elite: the chance that an ordinary one is ten times as tough.
        [Serializable] public class Growth { public float hpMin, dmgMin, rankHp, rankDmg, swarmHp, swarmDmg, elite, eliteHp, eliteDmg, eliteXp; }
        [Serializable] public class DroneKit { public int rocketLevel, rocketEach, raidLevel, raidCount; public float rocketR, rocketDmg, raidEvery, raidR, raidDmg; } // what the drone learns: from rocketLevel every rocketEach-th shot is a rocket, from raidLevel it drops a row of parcels on the thickest crowd
        [Serializable] public class Deck { public int weaponSlots, buffSlots, chests, skips, bans, trick, maxLevel; public float chest, chestStep, same, fresh, spark, two, foeDmg, xpMul; public Rarity[] rarities; }
        [Serializable] public class Up { public string stat, name; public float add; [NonSerialized] public WS W; }
        [Serializable] public class Weapon { public string id, name, text, icon; public float dmg; public int count; public Up[] ups; }
        [Serializable] public class Buff { public string id, stat, name, text, icon, hero; /* hero: only she gets this card, and it takes no slot */ public float add; public int max; [NonSerialized] public Stat S; }
        [Serializable] public class Magic { public float burnTime, burn, stun, firm, chain, clash, gust, crash, leash, coinChance, coinsPerMin, priceStep, rankStep, swordStep, coreStep, heels, mail, wail, fade; public int leaps, spread, forks, championCoins, questCoins, bossCoins; }
        [Serializable] public class Word { public string id, name, text, icon; }
        [Serializable] public class Blade { public string id; public float damage, cooldown, range, arc, knock, crit, block; public int shot, hits; public float far, leap, fall, pierce, gap; public Word[] words; } // times the sword; crit is added, block: part of a blow from the front that is stopped
        // shot: 0 a blade, 1 a bolt that leaps, 2 a burst of bullets, see Shots.cs. far: metres beyond the reach of the blade; hits: leaps or bullets; leap: metres to the next target, or half the width of a bullet; fall: strength of every next leap; pierce: bodies one bullet takes; gap: seconds between bullets; words: cards that read differently with this weapon
        [Serializable] public class Prize { public string id, kind, name, text, icon, color; public int price; } // price 0: hers from the start, below 0: not for sale yet
        [Serializable] public class Reward { public string id, name, text, icon, stat, stat2; public float add, add2; public int coins, city, rarity, max; } // city: offered from this city on; icon: a sprite in UI/, empty = reward_<id>
        [Serializable] public class Moth { public float dmg, speed, reach, rest, jump, burst, time, dash, dustR, sleep; } // dmg of one touch; reach: from her; rest: seconds between flights; jump: how far the next target may be; time, dash: how much longer and slower her Shift is; dustR, sleep: the dust
        [Serializable] public class Heroine { public string id, model, name, text; public float hp, speed, staminaRegen, rush, gait; public bool slow, bare; public int moths; public string tint, kit; } // shares of the usual numbers; rush: seconds of quick blows after a dash; slow: a dash through a blow slows time; moths: her own moths, and then Shift is a flutter that leaves sleep dust; gait: speed at which the clip Run does not slide, 6.2 if not said; bare: no blade in the model, nothing to swap or to light up; tint: colour of a stand-in model; kit: the only weapon this hero fights with, empty = the one chosen in the menu
        [Serializable] public class Level { public string id, name, goal; public float rise, hp, dmg, chief, waveFrom, waveTo, horde, champion, sticky, leap, hang, sale, saleTime, saleCrowd, tram, cold; public int stage; public Enemy[] enemies, extra; public Boss boss; } // rise: minutes until the city is overrun; hp, dmg: what this city adds to the strength of a blow and of a body, in shares of the first minute; chief: the same for its boss, times; extra: enemies of their own kind, each with its role (Sim.Stilt and on); sticky: seconds in the candy; leap, hang: a jump is so many times higher and longer here, 0 = as everywhere; stage: of a detour, which city it stands in for; sale: every so many seconds the chests cost half for saleTime, and saleCrowd times as many come running, 0 = never; cold: seconds until she is frozen through outside the light, 0 = it is not cold here
        [Serializable] public class Park { public int walls; public float wallWarn, wallTime, wallPause, wallHalf, stickSlow; }
        // After the last boss: kills are counted, and strength doubles faster and faster, so every night ends. The numbers are minutes.
        [Serializable] public class Hunt { public float hpDouble, dmgDouble, pow, grip, speed, ringFrom, ringTime, ringR, ringDmg; } // ring: minutes, minutes, metres, share of full health per second

        [Serializable] public class Tram { public float speed, bell, dmg, elite, boss; } // of the depot. bell: seconds from the bell to the start; dmg: of a hit on her, like the dmg of a foe; elite, boss: which share of their health one hit takes, all others fall. How often it runs is in the level: tram = seconds from one start to the next
        // Of the winter square, see Frost.cs. melt: seconds to thaw; heal: share of her health that comes back each second in the light; from, slow: from which chill on she gets slower and by how much at the end; reach, kindle: metres and seconds to light a lantern; burn, rest: how long it burns and how long it stays cold after that; eatR, eaters, eat: so many dead at most within so many metres eat its fire, each adds that share to its speed; heatR, heat, elite, boss, push: the first heat takes such shares of health and throws them back; snuff, snuffR: every so many seconds the boss blows out a lantern within so many metres; dark: his blows outside the light, times
        [Serializable] public class Frost { public float melt, heal, from, slow, reach, kindle, burn, rest, eatR, eat, heatR, heat, elite, boss, push, snuff, snuffR, dark; public int eaters; }
        [Serializable] public class Happenings { public float first, everyMin, everyMax, darkTime, darkXp, trainTime, trainSpeed, trainDrop, goldTime, goldSpeed; }

        public Happenings events; public Tram tram; public Frost frost; public Magic magic; public Reward[] rewards; public Level[] levels, detours; public Park park; public Hunt hunt; public Moth moth; public Heroine[] heroes;
        public Hero hero; public Sword sword; public Run run; public Wave[] waves; public Roles roles; public Enemy[] enemies; public Boss boss;
        // shops: true brings back the shops that sell the sword for coins; false: weapons and buffs in slots, all by level cards, see Arms.cs
        public Rarity[] rarities; public float skillChance; public Deck deck; public Growth growth; public DroneKit drone; public Reward[] items; public Blade[] blades; public Prize[] prizes; public Weapon[] weapons; public Buff[] buffs; public bool shops; public StatCard[] stats; public Skill[] skills; public Node[] nodes;

        // Places: the cities of the usual way, then the detours. A night draws its own way through them, see Sim.Draw.
        public int Places => levels.Length + detours.Length; public Level Place(int i) => i < levels.Length ? levels[i] : detours[i - levels.Length];

        public static Balance Parse(string json)
        {
            var b = JsonUtility.FromJson<Balance>(json);
            if (!b.shops) b.rewards = b.items; b.detours ??= new Level[0];
            foreach (var s in b.stats) { s.S = (Stat)Enum.Parse(typeof(Stat), s.stat); if (!string.IsNullOrEmpty(s.stat2)) s.S2 = (Stat)Enum.Parse(typeof(Stat), s.stat2); }
            foreach (var r in b.rewards) { if (!string.IsNullOrEmpty(r.stat)) Enum.Parse(typeof(Stat), r.stat); if (!string.IsNullOrEmpty(r.stat2)) Enum.Parse(typeof(Stat), r.stat2); }
            foreach (var n in b.nodes)
            {   // a typo in the data must fail at load, not in the middle of a run
                if (!string.IsNullOrEmpty(n.stat)) Enum.Parse(typeof(Stat), n.stat);
                if (!string.IsNullOrEmpty(n.stat2)) Enum.Parse(typeof(Stat), n.stat2);
                foreach (var q in n.need) if (Array.FindIndex(b.nodes, m => m.id == q) < 0) throw new Exception("balance.json: node " + n.id + " needs unknown " + q);
            }
            if (b.shops) return b; var r2 = b.run; var k = b.deck; r2.xpMul = k.xpMul; b.rarities = k.rarities; foreach (var e in b.enemies) e.dmg *= k.foeDmg; foreach (var l in b.levels.Concat(b.detours)) { if (l.enemies != null) foreach (var e in l.enemies) e.dmg *= k.foeDmg; if (l.extra != null) foreach (var e in l.extra) e.dmg *= k.foeDmg; }
            for (int i = 0; i < b.weapons.Length; i++)
            {   // a helper keeps its name, picture and first level where it always was, an element its first node
                var w = b.weapons[i]; if (i > Sim.Wind) { var s = b.skills[i - Sim.First]; if (s.id != w.id) throw new Exception("balance.json: weapon " + w.id + " stands where " + s.id + " should"); w.name = s.name; w.text = s.text; w.icon = "icon_" + s.icon; w.dmg = s.damage[0]; w.count = s.count[0]; }
                foreach (var u in w.ups) u.W = (WS)Enum.Parse(typeof(WS), u.stat);
            }
            foreach (var f in b.buffs) f.S = (Stat)Enum.Parse(typeof(Stat), f.stat); return b;
        }
        public static Balance Load() => Parse(Resources.Load<TextAsset>("balance").text);

        // XP for the next level. Shape (level + 3)^2 as in Brotato (see Reference/research.md).
        public int XpFor(int level) => Mathf.RoundToInt(run.xpMul * Mathf.Pow(level + run.xpBase, run.xpPow));
        // Damage taken multiplier, 1 / (1 + armor / 15) as in Brotato.
        public static float ArmorMul(float armor) => 1f / (1f + Mathf.Max(0, armor) / 15f);
    }

    public struct Rng
    {
        public uint s; // open for the saved run
        public Rng(int seed) { s = (uint)seed * 2654435761u + 1013904223u; if (s == 0) s = 1; }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float F() => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * F();
        public int Int(int n) => (int)(F() * n);
    }
}
