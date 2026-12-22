# Common rules for every helper (Night Delivery, Unity 6000.7, macOS, M3)
Read first, in your work copy: Reference/PLAN_3.md (owner's words), docs/progress.md, Reference/NIGHT_PLAN.md (art bible).
- Work ONLY inside your own git worktree and only in the files listed as yours. Never touch "/Users/bogdanvasylenko/Desktop/1mil dollar game" itself. If you need a change in someone else's file, describe it in your report.
- Commit small steps on your own branch, message in Ukrainian, ending with the line `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`. Never rewrite history, never push. Do not commit Assets/Art/Baked, Assets/Scenes, GameAssets.asset or Library unless your brief says so: a build rewrites them, restore them with `git checkout`.
- Mac runs on battery (39% at 17:25 on 22.12.2026). `pmset -g batt` before every heavy job: at 12% commit and stop with a report. Unplugged: avoid long heavy jobs, and note frame times as measured on battery (low power mode or not: `pmset -g | grep lowpower`). The owner is awake: NO windows on his screen and NO sound, ever. Use only batch/headless runs. Never open the game normally, never change volume.
- No downloads, installs, sign-ins, publishing. Do not start other agents.
- Unity only through `Tools/unity.sh Class.Method logname` from your worktree (it waits for a shared lock: one Unity at a time, several helpers share it, so compile only when you have something worth compiling). Build app: `Tools/unity.sh Night.EditorTools.NightBuild.BatchApp build` (goes to your own Builds/). Bot run with pictures: `Tools/play.sh name -skill 2 -speed 3 -quitat 40 ...` (silent, windowless; see docs/progress.md and class Probe in Assets/Scripts/View/Game.cs for options). Checks: `Tools/unity.sh Night.EditorTools.Checks.Run checks`.
- Keep each command around a minute where you can: split independent runs and run them side by side (at most 4 processes, `nice`), run longer ones in background. Never cut a check to save time.
- Look at your pictures yourself (Read tool) and iterate. Do not claim what you did not see or measure.
- Player-facing text is Ukrainian, short, friendly. Code follows the existing compact style.
- Delete only files you made.

# Shared contract (already in the base commit)
- Elements: Sim.Lightning=1 (UP), Flame=2 (RIGHT), Moon=3 (DOWN), Wind=4 (LEFT, new, colour Pal.Gale mint), Mix=5 (diagonals). Pal.Element is indexed by these.
- balance.json nodes: `branch`, `y` = ring 0..4 from the centre, `x` = sideways place -2..2, `need` (all required), `big` = major node. 11 nodes per element (l,f,m,w + 1..11) and mixes x1 lightning+fire (up-right), x2 fire+moon (down-right), x3 moon+wind (down-left), x4 wind+lightning (up-left); mix x,y are only the direction of the diagonal.
- Every shop sells every node (Sim.Buy, Sim.CanTake, Sim.CanAfford(), Sim.Price).
- Jump: Input2.Jump, Sim.Air (metres above the street), Sim.AirV, Sim.Grounded, events Ev.Jump (A=pos, N=0 first / 1 double jump) and Ev.Land (A=pos, V=fall speed, N=1 when the landing blast w6 happened).
- Wind events: Ev.Gust (A=pos, V=yaw, N unused, B.x=length), Ev.WindBlade (A=pos, V=radius: full-circle spin w8), Ev.Tornado (A=pos: spawned; the body itself is a Projectile with Shot.Tornado), Ev.Hurricane (A=pos, V=radius).
- Enemies: Enemy.Role 0 plain, 1 flanker, 2 charger, 3 shield bearer; Enemy.Guard > 0 = shield still up; Ev.GuardHit, Ev.GuardBreak (A=pos). Charger warning uses Warn Kind=1 (line). Low blows that a jump clears: Warn.By etc. stay as they are.

# New run structure (owner's words of 17:12 are in Reference/PLAN_3.md, branch plan3: merge plan3 first)
One continuous game over three cities, 40-90 minutes, NO time limit in a city. Everything carries over. Enemies in a city keep growing until nobody can hold them; the player himself decides to leave; the next city starts comfortable for his build and grows again.
Decision for the door: the city's boss guards the big door from the start. He sleeps until the player walks into the marked circle at the door (never by a clock). Beating him opens the door for good; the crowd does NOT vanish and spawning goes on, so she may stay and loot or walk through. Last city: endless after its boss, kill record.
Contract (rules helper implements it first, in Core):
- Sim.Danger: 0 at a city's start, 1 = the pressure a strong build can no longer hold, may exceed 1. Sim.DangerStep = 0..5 for names and colours.
- Sim.BossAsleep (bool), Sim.DoorPos valid from the start, Sim.WakeR = radius of the circle; the sleeping boss is a normal Enemy of Type 4 with Mode = -1, untouchable; BossIndex stays -1 until he wakes; Ev.BossIn when he wakes; Ev.DoorOpen when he dies.
- Loot grows with danger (coins, experience): greed pays, but not forever.
- Node ranks: Sim.Rank(id) = 0..Sim.MaxRank(node); Balance.Node.ranks (max) and Balance.Node.up (short Ukrainian text of what the next rank adds); Sim.CanTake(n) and Sim.Price(n) speak about the NEXT rank; Sim.Buy(id) buys one rank; Has(id) = rank >= 1. The centre node "core" is an endless sharpening of the blade (small, dearer every time), so a shop is never empty.
- Card levels and new rewards per city: data in balance.json, icons may be named by existing sprites.

# Crowd (owner: "треба щоб аж екран тріскався від мобів")
- Target 600-1000 alive at a city's peak, the largest that keeps 60 FPS at 1920x1080 on the charger. Until measured, rules count with a peak of 700 (run.maxAlive), and must stay good at 500 and 1000.
- The crowd helper owns: View/CrowdView.cs, View/Batch.cs, Shaders/NightCrowd.shader, Core/CityMap.cs, Core/Flow.cs, and inside Core/Sim.cs only the Enemy array size, the neighbour grid and the push-apart code. The rules helper owns every other line of Core, balance.json, BalanceSim, Tools/bench.
