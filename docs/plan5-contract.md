# Plan 5: rules for helpers (Night Delivery, Unity 6000.7, macOS)
Read first in your own work copy: `Reference/PLAN_5.md` (owner's words), the section "Common rules" of `docs/plan3-contract.md`, the top of `docs/progress.md`. Those common rules hold, with these changes:
- The owner may be PLAYING. Before every Unity run, build or bench: `pgrep -f "Desktop/1mil dollar game/Builds/NightDelivery.app"`. If it prints anything, wait until it closes. Never close it, never replace anything in "/Users/bogdanvasylenko/Desktop/1mil dollar game/Builds".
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
- Switch `"shops": false` in `balance.json` = `Balance.shops`. False: no shops, keepers, arrows, pins or hints; the sword grows by level cards. True: everything as in tag `shops-last`.
- A sword card is `Card.Kind == 3`, `Index` = place in `Balance.nodes`. Taking it calls the same `Own(node)` as a purchase and emits `Ev.Node` (N = branch).
- Without shops the game calls `map.DropShops()` right after a map is loaded and `ShopHouses.Hide()` right after a city scene is loaded.
- `night.save` of build 2 must still load. Do not reorder `skills`, `stats`, `nodes`, `rewards`: new ones go to the end.
- Later rounds: C meta file is its own file with a version; D combinations and E events live in new partial files of `Sim`.

# Speed
Keep single commands around a minute: split independent runs and start them side by side in one call (at most 4 processes, `nice`), run builds in the background. Never drop a check to save time, and never overload the Mac: other helpers work on it too.
