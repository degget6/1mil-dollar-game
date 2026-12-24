# Plan 6 (night of 23.12.2026): five maps, heroes. Contract for helpers
Read first: `Reference/PLAN_5.md` (owner's words), `Reference/PLAN_4.md` (park), "Common rules" in `docs/plan3-contract.md` and the rules at the top of `docs/plan5-contract.md`. They hold, with these changes:
- Mac is plugged in. Silent, no windows. Before a Unity run check `pgrep -f "Desktop/1mil dollar game/Builds/Vesper Last Night.app"`: the owner may be playing, wait then. Never write into the main folder's `Builds`.
- One Unity at a time (`Tools/unity.sh` waits for the lock; three of us share it): compile rarely, look at pictures, no balance runs at all.
- Commits in Ukrainian on your own branch, files by name, trailers: `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`. No push. No `git clean`, `reset --hard`, `--force`.
- Everything is our own: no names, looks or things from other games. No animals anywhere, not even as carousel figures. Player text is Ukrainian.

## The run
Five cities in one night, stage 0..4: night, old town, cyber, **park** (stage 3), **moon** (stage 4, the last). A boss sleeps at the door of each; stage 4 has no door, only the place of its boss: `Sim.DoorPos` is then the delivery place farthest from the spawn.
Files by stage: scene `City{stage}`, prefab `City{stage+1}.prefab`, map `Assets/Resources/citymap{stage+1}.bytes`, crowds `GameAssets.crowds[stage]`.
| Stage | prefix | walker, runner, brute, spitter, boss | specials (roles 4..7) |
|---|---|---|---|
| 3 park | none | clown, clown (faster), strongman, candy, director | stilts, mime, doll, balloon |
| 4 moon | `moon_` | moon_walker, moon_runner, moon_brute, moon_spitter, moon_boss | moon_leaper (own: a high leap onto a marked circle) |
Until a model file is there the walker body of the same size stands in.

## Maps
- New layout files only (`CityGeneratorPark*.cs`, `CityGeneratorMoon*.cs`, new shaders with own names). In shared generator files only the one line in `Levels` and what cannot be avoided, additive.
- No shops, no shop houses, no `ShopHouse()` on the new maps; at least 38 `places`; everything walkable joined; edges closed; spawn at a free open spot facing north (+z), menu is not affected.
- Wide streets and squares: up to 800 enemies must flow, dead ends are bad, houses that hide the camera are few. Same order of size as the others (300 x 300 m).
- Cheap: about the triangles, materials and texture sizes of the cyber city, everything merged the way the others are; moving rides through `FerrisWheel` (at most ~6 movers).
- `CityMap.Blocked` without `Tall` = can be jumped over; `Tall` = never.

## Стан злиття p4-math у p6-core (перервано лімітом, НЕ КОМПІЛЮЄТЬСЯ, перевірки не запускались)

Конфлікти в Balance.cs, Sim.cs, Stages.cs, Main.cs розв'язані: наша версія плюс правила парку, Hunting/HuntT/HuntFrom/Chase.
Лишилось, щоб зібралось:
- Park.cs, Jump.cs: `Clear` (= jumpClear, з leap 0.6 від leap), `rowOf` (int[] за роллю), `LookOf(Enemy)` (номер картинки), роль Leaper = 9 з Ev.Leap/Stomp; `Foe`, `By`, `Special` перевести з `Role - Stilt` на `rowOf[Role]`; leap/hang у Jump і межу 7 м у Fly.
- Метеори боса Місяця: `Boss.rocks`.
- balance.json: прибрати park.mode/cities/level, скласти `levels` = night, old, cyber, park, moon (числа з park.cities і park.level), `role` у кожному extra (4-7, 9), блок `hunt` (hpDouble, dmgDouble, pow). `endless` у класі Level більше немає: прибрати з Hud/Game, там LastStage.
- Save.cs: злиття підняло SaveVersion до 2. План 5 вимагає, щоб збереження збірки 2 відкривались: повернути 1.
- ParkCheck.cs, Main.cs (стенд), Checks: ще рахують режими парку, 3-4 міста.
