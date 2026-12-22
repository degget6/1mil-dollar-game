# Survivors-like balancing reference: Megabonk, Vampire Survivors, Brotato, Risk of Rain 2

Research date: 2026-12-22. Sources were read through WebFetch/WebSearch. Tags:
- [SRC] = stated in the cited source
- [GUESS] = my own suggestion, not from any source
- [NOT FOUND] = searched, no reliable number located

Note: several community wikis disagree with themselves on individual numbers. Those conflicts are noted inline.

---

## 1. Megabonk (most important)

### Confirmed by source
- **XP gain multiplier cap: 10x** (1000% XP per gem) in the base game. [SRC] https://gamerblurb.com/articles/megabonk-xp-gain-cap-explained-and-why-xp-stops-scaling ; https://megabonk.org/guides/stats/
- **Max character level: 99.** [SRC] https://megabonk-org.pages.dev/database/tomes/xp-tome ; https://megabonk.org/guides/stats/
- **XP Tome per-upgrade values:** Common +7%, Uncommon +8%, Rare +10%, Epic +11%, Legendary +14%. [SRC] https://megabonk-org.pages.dev/database/tomes/xp-tome
- **Total XP gain by character-level (XP Tome page table):** Lv0 100%, Lv10 170%, Lv25 275%, Lv50 450%, Lv75 625%, Lv99 793%. The page also says "693%" in one place, which conflicts with its own table (7.93x matches 793%). [SRC, conflicting] https://megabonk-org.pages.dev/database/tomes/xp-tome
- **Per-level tome values (common, base):** Agility +15% move speed; Cooldown +7.5% attack speed; Damage +0.08x; Evasion +10%; Golden +12%; Health +25 max HP; Knockback +20%; Precision +7% crit chance (another section says +2%, conflict); Projectile Speed +15%; Regen +40 HP regen/min; Shield +25; Silver +12%; Size +10%; Armor +12%; Attraction +75% pickup range; Bloody +10% lifesteal; Duration +15%; Luck +7%; Quantity +1 projectile; Thorns +15; XP +7%; Cursed +3.5% difficulty. [SRC] https://megabonk.org/database/tomes/
- **Luck per source:** Fox +1.5% luck per character level; Luck Tome +8% per level; Clover +10% per item. [SRC] https://megabonk.org/guides/stats/
- **Luck rarity weights (community code analysis, not official):** Common 70, Rare 15, Epic 6, Legendary 1.5. Legendary odds 1.62% at 0% Luck, 4.74% at 100% Luck. [SRC, community] https://megabonk.org/guides/stats/
- **Boss timing:** a 10-minute preparation window before the boss or Final Swarm. Overtime pressure starts at an unstated time. [SRC] https://megabonk.org/guides/mechanics/
- **Boss HP:** early boss "under 7,500" (body) vs "under 8,000" (FAQ); later "past 31,000" vs "30,000+"; tier-2 "about 19,000 to 500,000+" vs "20,000 to over 500,000". Turbo multiplies mob growth by 5x. [SRC, conflicting] https://gamerblurb.com/articles/megabonk-difficulty-and-duration-guide
- **Difficulty per Greed Shrine: +5%.** Charge Shrine: random difficulty boost of 8%. [SRC] https://gamerblurb.com/articles/megabonk-difficulty-stat-guide
- **Cursed Tome: +3.5% difficulty.** [SRC] https://megabonk.org/database/tomes/
- **Final Swarm spawn thresholds (community targets, not guarantees):** Stage 1 / Graveyard 571% (0-2 min), 495% after 2 min; Stage 2 514% / 438%; Stage 3 457% / 381%. [SRC, community] https://megabonk.org/guides/stats/
- **Dragon's Breath weapon:** base damage 16, duration 1.5 s, 200% faster rotation. [SRC] https://megabonk.org/database/weapons/
- **Other starting values:** Poison Flask projectile speed 16; Chunkers +1 projectile; Bone one bounce; Shotgun knockback 3. [SRC] https://megabonk.org/database/weapons/
- **Shield:** recharges after 5 s without damage. Lifesteal: 1 HP chance per attack; above 100% it can steal 2 HP. [SRC] https://megabonk.org/guides/stats/
- **Moai statues:** luck scaling 0.5x / 1x / 1.5x. [SRC] https://megabonk.org/guides/stats/

### Searched, NOT FOUND in accessible sources
- Base HP, base move speed, base armor, base HP regen, base crit chance/damage, base pickup/magnet range: [NOT FOUND]. Checked: megabonk.org/guides/mechanics/, megabonk.org/guides/stats/, destructoid all-stats, selphie1999gaming all-stats, gamerblurb difficulty-stat guide. All say these numbers exist in a stats guide but give no values.
- Dash / stamina numbers: [NOT FOUND]. Destructoid and the other stats pages do not mention dash or stamina at all.
- XP per level formula / XP table (XP needed per character level): [NOT FOUND]. The XP cap and tome %s are the only XP numbers found.
- Enemy HP/damage/speed scaling over time for Megabonk: [NOT FOUND] except the boss HP ranges and the Final Swarm thresholds above.
- Spawn rates and max alive enemies: [NOT FOUND].
- Weapon cooldowns and per-level increments for the 30 weapons: [NOT FOUND] (the weapons database page is an index only).
- Stage length: [NOT FOUND]. Only the 10-minute boss/Final Swarm window is known.
- Pickup radius (base): [NOT FOUND]. Attraction Tome gives +75% pickup range (per tome value above).

Megabonk wiki (megabonk.wiki) redirects to megabonk.org; the stats guide at megabonk.org/guides/stats/ is the right place for base values, but its base-stat section was not in the fetched text. A manual check of the in-game stats screen or a mod (e.g. BonkTuner, Megabonk Community Patch on Thunderstore) is the only route found to exact base numbers. [GUESS as to the best route]

---

## 2. Vampire Survivors

### Confirmed by source
- **XP per gem colour:** blue gems up to 2 XP, green up to 9 XP, red gems "anything beyond" 9. Gorgeous Moon gems give 1 XP next to their normal drop. [SRC] https://vampire-survivors.fandom.com/wiki/Experience_Gem
- **Level-up requirement:** "Each successive level up requires more experience than the previous." No table or formula given on that page. [SRC] same URL.
- **Max level:** not stated on the fetched page. [NOT FOUND]

### Searched, NOT FOUND
- XP-per-level formula/table: [NOT FOUND]. The Level_Up wiki page returned a client error; the search did not surface a numeric table.
- Enemy HP/damage/spawn scaling: [NOT FOUND] in this session.
- Weapon base damage/cooldown tables: [NOT FOUND] in this session (only evolution charts surfaced).
- Upgrade rarity weights and choice count: [NOT FOUND] in this session.

Suggested next step (not done): the Vampire Survivors fandom "Level" or "Experience" pages, or the community spreadsheet linked from the Steam discussions (docs.google.com/spreadsheets links appeared in search results but were not fetched; they are user-generated and would need to be treated as data).

---

## 3. Brotato

### Confirmed by source
- **XP to level:** XP Required = (Level + 3)^2. Per-level: L1 16, L2 25, L3 36, L10 169, L20 529, L25 784, L30 1089, L50 2809, L100 10609. Cumulative: L10 805, L20 4310, L30 12515, L50 51025, L100 369550. [SRC] https://brotato.wiki.spellsandguns.com/Experience
- **XP source:** primary source is the green currency dropped by enemies. Harvesting grants XP and shop money in equal amounts. Pacifist: 0.65 XP per living enemy at wave end and per despawned enemy. [SRC] same URL.
- **Each level-up:** +1 Max HP and an upgrade at end of wave. [SRC] same URL.
- **Upgrades offered per level-up: 4.** [SRC] https://brotato.wiki.spellsandguns.com/Upgrades
- **Upgrade tiers and fixed values:** Tier I-IV. Max HP +3 / +6 / +9 / +12; Damage +5 / +8 / +12 / +16; Attack Speed +5 / +10 / +15 / +20. [SRC] https://brotato.wiki.spellsandguns.com/Upgrades
- **Tier guarantees by level:** L1 100% Tier 1; L5 100% Tier 2; L10, L15, L20 100% Tier 3; L25 and every 5th level after 100% Tier 4. [SRC] https://brotato.wiki.spellsandguns.com/Upgrades
- **Waves per run: 20.** Wave 20 is final (boss wave) unless Endless. [SRC] https://brotato.wiki.spellsandguns.com/Waves
- **Wave durations:** W1 20 s, +5 s per wave up to 60 s (W9-19 = 60 s); W20 = 90 s. [SRC] https://brotato.wiki.spellsandguns.com/Waves
- **Elite / Horde waves by Danger level:** Danger 0-1 none; 2-3 one challenging wave (W11 or W12); 4-5 three challenging waves (W14/15, W17/18 is always Elite). First two challenging waves: Horde 40%, Elite 60%. [SRC] same URL.
- **Armor damage reduction:** positive armor: damage taken = 1 / (1 + Armor/15). Negative: (15 - 2*Armor) / (15 - Armor). [SRC] https://brotato.wiki.spellsandguns.com/Armor
  - Armor 1: 6% reduction; 5: 25%; 10: 40%; 15: 50%; 30: 67%; 45: 75%; 60: 80%. [SRC] same URL.
  - No armor cap listed on the page. [SRC]
- **HP regen:** first point 0.20 HP/s, each further point +0.089 HP/s. [SRC] https://brotato.wiki.spellsandguns.com/Stats
- **Dodge cap:** 60% base; 70% with Cryptid; 90% with Ghost. [SRC] https://brotato.wiki.spellsandguns.com/Stats
- **Damage stat:** +1% all damage per point. [SRC] https://brotato.wiki.spellsandguns.com/Stats
- **Life steal:** can trigger once per 0.1 s; max 10 HP/s. [SRC] https://brotato.wiki.spellsandguns.com/Stats
- **Minimum weapon cooldown: 0.75 s** between attacks (Ball and Chain effect). [SRC] https://brotato.wiki.spellsandguns.com/Damage
- **Character modifiers:** Well Rounded +5 Max HP, +5% speed, +8 Harvesting (unlocked default). Apprentice -2 Max HP per level up, +1 Engineering per level up. [SRC] https://brotato.wiki.spellsandguns.com/Characters

### Searched, NOT FOUND
- Base HP, base speed, base armor, base crit for the default character: [NOT FOUND] in the Characters/Stats pages.
- Rarity weights / drop chances per tier: [NOT FOUND] (Upgrades page defers to Shop page; not fetched).
- Crit chance base and crit damage multiplier: [NOT FOUND].
- Enemy HP/damage/speed/count scaling by wave: [NOT FOUND] in Waves page; enemy numbers on biligame.com/brotato/Enemies were in search results but not fetched.

---

## 4. Risk of Rain 2 (3D, time-scaling difficulty)

### Confirmed by source (riskofrain2.wiki.gg/wiki/Difficulty, "The Math of Scaling Difficulty")
- **Difficulty coefficient:**
  - playerFactor = 1 + 0.3 * (playerCount - 1)
  - timeFactor = 0.0506 * difficultyValue * playerCount^0.2
  - stageFactor = 1.15^stagesCompleted
  - coeff = (playerFactor + timeInMinutes * timeFactor) * stageFactor
  - difficultyValue: Drizzle 1, Rainstorm 2, Monsoon 3.
  [SRC] https://riskofrain2.wiki.gg/wiki/Difficulty
- **Enemy level:** enemyLevel = 1 + (coeff - playerFactor) / 0.33. Per extra level: enemies +30% HP and +20% damage over base. [SRC] same URL.
- **Enemy XP reward:** coeff * monsterValue * rewardMultiplier. Gold: 2 * coeff * monsterValue * rewardMultiplier. [SRC] same URL.
- **Special boss HP:** enemyHP * round((1 + coeff/2.5) * sqrt(livingPlayers) * 10) / 10; damage * round((1 + coeff/30) * 10) / 10. The sqrt came from MathML; the fetch said to verify it. [SRC, verify] same URL.
- **Interactable cost:** baseCost * coeff^1.25. [SRC] same URL.
- **Drizzle:** time at 50% pace, +70 armor, regen multiplier starts 1.5. **Monsoon:** time at 150% pace, regen multiplier starts 0.6. [SRC] same URL.
- **Teleporter charge:** minimum 90 s if all living players stay in radius the full time. Focused Convergence speeds it 30% per stack, capped at 3 stacks. Monsters stop naturally spawning at 99% charge. [SRC] https://riskofrain2.wiki.gg/wiki/Teleporter
- **Stone Golem (example enemy):** HP 480 (+144/level); damage 20 (+4/level); speed 6.6 m/s; armor 0. [SRC] https://riskofrain2.wiki.gg/wiki/Stone_Golem
- **Lynx ambush director:** starts with 40 credits, earns credits 2x as fast, up to 6 monsters per wave. [SRC] https://riskofrain2.wiki.gg/wiki/Teleporter

### Searched, NOT FOUND
- Stage length in minutes: [NOT FOUND]. Teleporter page says stage time is absent.
- Base player HP, move speed, armor, regen, crit for Commando: [NOT FOUND] in this session (Commando wiki page surfaced but not fetched).
- Max alive enemies and spawn rates per minute: [NOT FOUND]. Director credits are mentioned only for curses/shrines.
- Boss exact timing: [NOT FOUND] beyond "a short delay".

Note: the Difficulty page is long (120 KB); only the first 100 KB and a second slice were read. The stage-timing section may exist past 100 KB and was not confirmed.

---

## 5. Cross-game comparisons (sourced numbers only)

| Quantity | Megabonk | Vampire Survivors | Brotato | Risk of Rain 2 |
|---|---|---|---|---|
| XP formula | not found | not found (only "each level needs more") | (L+3)^2 | not applicable (no XP-to-level) |
| Level cap | 99 | not found | not found | not applicable |
| Stage/run length | 10-min boss window | not found | 20 waves (20s rising to 60s, final 90s) | teleporter min 90 s charge; stage length not found |
| Upgrade choices per level | not found | not found | 4 | not applicable |
| Armor formula | not found | not found | 1/(1+A/15) | not found |
| Dodge cap | not found | not found | 60% (70/90 w/ items) | not found |
| XP gain cap | 10x | not found | not found | not found |
| Difficulty scaling | Greed Shrine +5%, Charge +8%, Cursed Tome +3.5%; Turbo x5 mob growth | not found | Danger levels 0-5 | coeff formula above |

---

## 6. Gaps and what to check next (my suggestions, not sourced)

- [GUESS] For Megabonk exact base stats, install BonkTuner or the Megabonk Community Patch on Thunderstore and read the game's stat values directly. This is more reliable than wikis that disagree with each other.
- [GUESS] For Megabonk dash/stamina, search the Megabonk Steam discussions or the patch notes at megabonk.org/guides/patch-notes/ (not fetched).
- [GUESS] For XP-per-level, Megabonk's XP tome page gives a per-character-level multiplier but no base XP requirement; a mod dump is the likely source.
- [GUESS] For Vampire Survivors numbers, a community spreadsheet (linked from Steam discussions) is a likely source; it would need to be read as data.
- [GUESS] Brotato's (L+3)^2 XP curve plus armor formula are both usable directly as design references, since they are verified sourced formulas.

## 7. Source URLs (all fetched)

- https://gamerblurb.com/articles/megabonk-xp-gain-cap-explained-and-why-xp-stops-scaling
- https://gamerblurb.com/articles/megabonk-difficulty-and-duration-guide
- https://gamerblurb.com/articles/megabonk-difficulty-stat-guide
- https://megabonk-org.pages.dev/database/tomes/xp-tome
- https://megabonk.org/database/tomes/
- https://megabonk.org/database/weapons/
- https://megabonk.org/guides/stats/
- https://megabonk.org/guides/mechanics/
- https://megabonk.org/ (redirect target of megabonk.wiki)
- https://www.destructoid.com/all-stats-in-megabonk-explained/ (no numbers)
- https://selphie1999gaming.com/game-guides/megabonk/all-stats-in-megabonk-and-how-they-work/ (no numbers)
- https://vampire-survivors.fandom.com/wiki/Experience_Gem
- https://brotato.wiki.spellsandguns.com/Experience
- https://brotato.wiki.spellsandguns.com/Armor
- https://brotato.wiki.spellsandguns.com/Stats
- https://brotato.wiki.spellsandguns.com/Upgrades
- https://brotato.wiki.spellsandguns.com/Waves
- https://brotato.wiki.spellsandguns.com/Damage
- https://brotato.wiki.spellsandguns.com/Characters
- https://riskofrain2.wiki.gg/wiki/Difficulty
- https://riskofrain2.wiki.gg/wiki/Teleporter
- https://riskofrain2.wiki.gg/wiki/Stone_Golem

## 8. Megabonk 2 (found by the coordinator, 23.12.2026)
Main source: gurugamer.com/pc-console/megabonk-complete-weapon-and-tome-upgrades-guide-25658, version 1.0.7. A community guide, not official; not checked again here.
- Two kinds of level cards: weapons (own stats) and tomes (one global stat for all weapons). Slots of both are limited, more are unlocked permanently. A tome gives its first common upgrade when picked.
- A weapon upgrade raises 1-2 random stats of it (common 1 or 2, higher rarity always 2). Rarity multiplies the common value: 1 / 1.2 / 1.4 / 1.6 / 2. Additive inside a stat; the damage tome multiplies.
- Common values. Sword: damage 11, +2; knockback 2, +0.5; projectiles +1; size +20%. Katana: crit +8%, crit damage +20%, damage 11, +2.2. Fire staff: 10, +2.5, projectiles +1, size +16%. Lightning staff: 7, +2, bounces +1, projectiles +1, size +20%. Tornado: 8, +2, knockback 3, +0.6, size +14%. Black hole: 4, +1.3, duration 2 s, +0.12 s, size +13%.
- Tomes, common: HP +25, regen +40/min, shield +25, armour +12%, evasion +10%, lifesteal +10%, thorns +15, damage +0.08x, crit +7%, attack speed +7.5%, projectiles +1, size +10%, duration +15%, knockback +20%, speed +15%, luck +7%, pickup +75%, XP +7-9%, gold +12%, difficulty +3.5%.
- Start: HP 100, crit 1%, crit damage 2x. XP gain capped at 10x. Rarity weights 70/15/6/1.5 (community).
- Refresh, skip, banish. Unique effects come from items in chests, with rarity, and stack. Gold inside a run, silver for ever. Difficulty raises enemies and rewards together.
- Not found: slots at the start, top levels, chest prices, XP per level, enemy growth. Ours are our own.
