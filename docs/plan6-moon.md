# City 5, the Moon: design, НЕЗАВЕРШЕНО (no code written, nothing compiled or rendered)
## Shared files, still to edit
- `CityGenerator.cs`: `Levels` = `{ NightLevel, OldLevel, CyberLevel, null, MoonLevel }`; `Generate` logs and returns on null. New `Level` fields: `Vector2 sun = (38, 208)` for the hardcoded `moonLight`, `float outside = 18` for the 18 in `HeightMap.At`, `float arena`: `SelfCheck` throws unless the place farthest from the spawn has that much free space.
- `CityGeneratorShots.cs`: `MoonSpots` / `MoonClose` for level 5; names starting with `jump_` lift hero and camera by 6 m; `Count` logs total triangles (needed for the comparison with city 3).
- Do not add letters to `BakeGlyphs`: the atlas is shared and other cities keep its uvs. There is no `!`, `?` or `,`.
## Facts found
- `Stages.cs` takes the farthest place by straight distance, so no other place may be farther from the spawn than the arena. `PickPlaces` moves wishes by up to 8 m.
- No shops: `Patches` gives an empty list. No door: `gate` stays null. `level.zone` / `district` are read only by houses, `Paved` and `StreetLamp`.
- Clear the static lists (`raises`, `holes`, `blocks`, `openCorners`) at the start of the plan. `Mat.Skyline` can use the Prop material.
- Low sun: the ground band in `CityLit` is about 0.55 at 24 degrees, so slopes drawn by normals read well.
## Plan (x east, z north, -150..150, outline = noisy superellipse about 138, all outside Blocked|Tall)
- Spawn (0,-116), tilted rocket (-16,-104). Arena (0,104), free radius 26, broken jumpable rim at 31: 220 m from the spawn.
- Base with domes (0,0), (-26,-10), (26,-10), (0,28), joined by half-buried tubes 1.4 m high (jumpable). Solar rows (40,-45).
- Pizza pad (-78,-75), greenhouse (-95,-5), radar (-80,66), crystals (80,68), mining rig (95,-5), rover yard (80,-70).
- Movers: big dish, drill, base antenna, drones, pizza slice sign.
- Edge: one skin, crater wall 10-12 m high running on into far mountains (no gap). Rover tracks joining the districts are `Keep` lanes.
- `MoonGround`: dust with craters drawn by normals (3 scales, one cell lookup each), authored crater discs (uv = local position), tracks, plates, pizza. `MoonSky`: black, stars, large Earth over the arena (north, about 20 degrees up), small hard sun WNW at 24 degrees.
- Signs: "ШЛЮЗ. ВИТИРАЙТЕ НОГИ", "КРИСТАЛИ НЕ ЛИЗАТИ", "СИРУ ПОКИ НЕМА", "ОГІРКИ БЕЗ ГРАВІТАЦІЇ", "НЕ БУДИТИ".
