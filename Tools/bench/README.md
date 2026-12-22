Rules without Unity: thousands of bot nights in minutes.

Folder: any place with `src/` (copy of Assets/Scripts/Core/*.cs), `bench/` (copy of Tools/bench/bench), `out/`, and the maps `city.bytes`, `city2.bytes`, `city3.bytes` (copies of Assets/Resources/citymap*.bytes).

Build: `NB=<folder> Tools/bench/build.sh name`. Old rules: put them in another folder and add `SRC=<that folder> DEF=OLD` (commit 1741d99 is the state of the real 8:57 run).
Run: `NB=<folder> DLL=name Tools/bench/run.sh <mode> -f balance.json -s 3 -n 60 -seed 900000 [-cap 700] [-th 2] [-set "run.hpPerMin=0.3;enemies.4.hp=90000"]`

Bots `-s`: -1 first evening, 0 beginner, 1 ordinary, 2 expert, 3 like the owner (fitted to one run).
Modes: `base` whole nights; `fit` the real run against the bot; `hop` jumping bot against a running one; `branch -e 1..4` one element first; `ways` without shops or deliveries; `nodes`, `cards`, `rewards` (`-only id,id`) one thing for free; `jump` random flights in three cities; `perf`, `frozen` speed and sleeping crowd.
`-free 1`: the first city cannot kill, so every run shows the second one. `-cap` seconds of game per run: 700 is enough for the first city.

Only `Main.cs` and `Shim.cs` are compiled; `Extra.cs` and `Slam.cs` are from an older bench and do not match it.
Intervals in brackets are 95% (Wilson). Use new seeds for the final table, not the ones you tuned on. Bots are not people.
