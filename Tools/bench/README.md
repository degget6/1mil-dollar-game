Rules without Unity: whole nights over three cities in seconds.

Folder: any place with `src/` (copy of Assets/Scripts/Core/*.cs), `bench/` (copy of Tools/bench/bench), `out/`, and the maps `city.bytes`, `city2.bytes`, `city3.bytes` (copies of Assets/Resources/citymap*.bytes).

Build: `NB=<folder> Tools/bench/build.sh name`
Run: `NB=<folder> DLL=name Tools/bench/run.sh <mode> -f balance.json -s 1 -n 24 -seed 1000 -hz 20 -cap 100 -th 1 [-brief 1] [-set "levels.1.hp=20;levels.0.rise=12"]`

`-hz` rule steps per second (20 is quick), `-cap` minutes of game after which a run is stopped (counted as alive), `-th` threads.
Bots `-s`: -1 first evening, 0 beginner, 1 ordinary, 2 expert, 3 like the owner (fitted to one run on older rules).
`-leave feel` (default: leaves when it hurts or the danger is old) or a danger, for example `-leave 0.5,1,1.4`. In a list every value is one table.

Modes: `base` whole runs; `branch -e 1,2,3,4` one element first; `ways -only all,noshop,noquest,neither,hop` play without something; `nodes`, `cards`, `rewards` (`-only id,id`) one thing for free; `trace` one run line by line; `map` doors, shops and places; `jump` random flights in three cities; `perf`, `frozen` speed and a sleeping crowd.

How much each skill is worth: `arms.py`, the way to run it is in its first lines.

Quick look at new numbers: `four.sh n seed cfg...` in that folder plays four kinds of players on every `cfg.json` and prints one line for each: minutes (10/25/50/75/90%), where they fell, boss fights in seconds, share of time with nobody within 3 m, level, health lost a minute, hits for a kill, health of the crowd.

Tables: a/b/c are 10%, 50% and 90%; brackets are the 95% interval (Wilson). `hurt` is percent of full health lost per minute. Rows per 5 minutes count only runs that are still going.
Use new seeds for the final table, not the ones you tuned on. Bots are not people.

Only `Main.cs` and `Shim.cs` are compiled; `Extra.cs` and `Slam.cs` are from an older bench and do not match it.
