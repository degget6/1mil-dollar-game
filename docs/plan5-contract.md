# Plan 5: rules for helpers (Night Delivery, Unity 6000.7, macOS)
Read first in your own work copy: `Reference/PLAN_5.md` (owner's words), the section "Common rules" of `docs/plan3-contract.md`, the top of `docs/progress.md`. Those common rules hold, with these changes:
- The owner may be PLAYING. Before every Unity run, build or bench: `pgrep -f "Desktop/1mil dollar game/Builds/Vesper Last Night.app"`. If it prints anything, wait until it closes. Never close it, never replace anything in "/Users/bogdanvasylenko/Desktop/1mil dollar game/Builds".
- Tests make no sound and open no window: only `Tools/unity.sh`, `Tools/play.sh` and the bench. Never change the volume of the Mac.
- Never: installs, downloads, sign-ins, music, `git add -A`, `git clean`, `reset --hard`, force-push, any push, deleting files you did not make, touching `Art/*.blend`, Blender or Codex's files. Add files to git by name.
- Work only in your own worktree and branch, only in your files. Need a line elsewhere? Say it in the report.
- A build rewrites `Assets/Art/Baked`, `Assets/Scenes`, `GameAssets.asset`, `ProjectSettings`: put them back with `git checkout -- <path>` before a commit.
- Commits in Ukrainian, small, with both trailers:
  `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`
  `Claude-Session: https://claude.ai/code/session_014RdELNp1RuZTwNRdwmCWJG`
- Text for the player: Ukrainian, short, friendly. Code: compact, like the code around it. Smallest change that does the whole job.
- Look at your pictures yourself. Report only what you saw or measured, and say what was not checked.

# Who owns what in round 1 (A + B)
| Branch | Files |
|---|---|
| `p5-one` (main thread) | `Core/*`, `balance.json`, `UI/SkillTree.cs`, `UI/Hud.cs` except `Settings`, `View/Keepers.cs`, `Game.cs` except the time-scale line, `Editor/Checks.cs`, `Tools/bench`, in `FxView.cs` only `Places` and `Ev.Node` |
| `p5-city` | `Assets/City/**`, `Assets/Resources/citymap*.bytes`, `Core/CityMap.cs`, new `View/ShopHouses.cs` |
| `p5-juice` | `View/FxView.cs` (except the above), `View/CameraRig.cs`, `View/AudioHub.cs`, `View/HeroView.cs`, `Hud.Settings` and the size of the two panels that hold it, the time-scale line of `Game.Update` and `Game.Awake` prefs |

# Contract
- Switch `"shops": false` in `balance.json` = `Balance.shops`. False: the deck of `Core/Arms.cs`, no shops, circle, keepers, arrows, pins or hints. True: everything as in tag `shops-last`.
- Weapon = place in `Balance.weapons`: 0 the sword (always hers), 1-4 the elements (same numbers as `Sim.Lightning..Wind`), then the helpers in the order of `Balance.skills`. `Sim.Arm[w]` is its level, `Sim.W(w, WS.Dmg)` its stat now. Buff = place in `Balance.buffs`, `Sim.BuffLv[b]`. New ones go to the end.
- Cards: kind 4 weapon (`U1`, `U2`: the raised stats + 1, `Trick`: a sword node it brings, 0 none), kind 5 buff, kind 2 item from a chest or a delivery.
- Without shops the game calls `map.DropShops()` right after a map is loaded and `ShopHouses.Hide()` right after a city scene is loaded.
- `night.save` of build 2 must still load. Do not reorder `skills`, `stats`, `nodes`, `rewards`: new ones go to the end.
- Later rounds: C meta file is its own file with a version; D combinations and E events live in new partial files of `Sim`.

# Speed
Keep single commands around a minute: split independent runs and start them side by side in one call (at most 4 processes, `nice`), run builds in the background. Never drop a check to save time, and never overload the Mac: other helpers work on it too.

# New things to level and to find (our own, step A2)
Rule: one clear idea each, no two do the same job. Numbers here are the first ones, the live ones are in `balance.json`.

## Six new helpers (they take a weapon slot, go to the end of `skills` and `weapons`)
| id | Name | What it does | Grows | Helps |
|---|---|---|---|---|
| `lamp` | Ліхтар | Every 7 s puts a street lamp on the ground for 6 s, its light burns whoever stands in it | damage, size, speed, time | holding one place, duration |
| `pigeon` | Поштові голуби | Every 2.4 s two pigeons dive at the enemy with the most health near her | damage, count, crit, speed | bosses, brutes, crit |
| `wet` | Мокра підлога | A wet trail behind her while she runs: slows and hurts | damage, size, time | runners, duration |
| `spikes` | Шипований рюкзак | Hurts whoever touches her; a blow she takes sends spikes all around | damage, size, speed, knock | health, armour |
| `saw` | Піцоріз | A pizza wheel rolls down the street and bounces off the walls | damage, count, time, size | narrow streets, count |
| `cat` | Вуличний кіт | Leaps at the weakest zombie; a kill gives him one more leap at once | damage, count, speed | thinning a crowd |

## Items from chests, deliveries and bosses (they stack)
| Rarity | id | Name | What it does |
|---|---|---|---|
| common | `r_tips` | Банка чайових | +50% coins |
| common | `r_skates` | Крилаті ролики | +12% running speed |
| common | `r_sauce` | Гострий соус | Food also gives +30% damage for 8 s |
| common | `r_cap` | Кепка кур'єра | After 12 m of running the next swing is 2.5 times stronger |
| common | `r_scope` | Далекобачка | +25% damage to those further than 6 m |
| common | `r_weight` | Гантеля | +25% damage to those closer than 3 m |
| common | `r_bell` | Дзвоник | A new level blasts everyone around |
| rare | `r_freeze` | Сумка-холодильник | Zombies near her are slower |
| rare | `r_helpers` | Подвійний дзвінок | Helpers work 30% faster |
| rare | `r_glass` | Скляна куля | +40% damage, minus 25 health |
| rare | `r_apron` | Фартух пекаря | The part of a blow above a quarter of her health is halved (a hard cap made her immortal in the last hour) |
| rare | `r_giant` | Меч-велетень | The sword reaches 25% further |
| rare | `r_hello` | Гарне знайомство | +60% damage to whoever is not hurt yet |
| rare | `r_watch` | Годинник міщанина | Every second without a blow +1% speed of all weapons, up to +30% |
| epic | `r_turbo` | Турборежим | Every 18 s the sword is twice as fast for 6 s |
| epic | `r_thermos` | Рятівний термос | At low health gives back a half, once a minute |
| epic | `r_airmail` | Повітряна пошта | Exploding parcels fall on the thickest crowd |
| epic | `r_chip` | Приціл робота | A crit has 20% to strike once more |
| epic | `r_battery` | Вічний акумулятор | Every 200 kills +1% damage, up to +50% |
| legendary | `r_crown` | Корона мера | +60% damage to bosses, brutes and champions |
| legendary | `r_pocket` | Ще одна кишеня | One more weapon slot |

Chests: four stand in a city, opened with coins on touch, each next one is dearer, a new one appears elsewhere. A chest holds one thing. A delivery or a boss lets her choose one of three, never a common one.
