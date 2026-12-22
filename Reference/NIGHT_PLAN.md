# Night plan (2026-12-22)

## What Bogdan asked for, in his words
"Окей починай роботу якщо що я лягаю спати тому працюй поки у тебе не закінчаться ліміти, працюй над картой, математикою апгредів скілів, над звуками зброї середовища. Придумай якогось зомбі в такому ж стилі ворога які будуть спавнитись, + придумай велику локацію і починай її робити, зроби це нічне місто де буде велика луна, ну і велика карта, працюй до кінця лімітів не питаючи у мене нічого... можеш спавнити саб агентів скільки тобі потрібно ... але для кожної справи своя модель, для легкої задачі по типу ресерча більш легку модель, там де дизайн або математика більш складні моделі. Також придумай сітку прокачки зброї, стаміни, можеш проаналізувати такі ж ігри, і прочитай їх математику щоб збалансувати гру"
And: "роби це в коді а не в клоді" (read as: do the work in Claude Code, in the project on this Mac).

Earlier wishes: like Megabonk but prettier, painted Deadlock look mixed with Marvel Rivals; original characters; must not cost much FPS; map = city centre, buildings close the map edges so it looks realistic.

## Art bible
Style: painterly toon. 2-3 soft light bands, thick dark outlines on characters, visible brush-like variation, cool moonlight against warm windows.
Palette: night sky #1a1838 to violet #4a2c5e, moon #ffe9b8, moonlight #9db4ff, warm window #ffc65a, asphalt #2c2a3e, buildings #3a2f52 / #523a5c / #2f3a5a, hero yellow #f0b01e, wine #8c2338, black #1b1a24, skin #f4c6a6, hair #17151f with highlight #5d6a96, zombie skin #7fa06a with sickly glow #c6ff5a, XP #5ad8ff, danger #e2452b.
One toon shader family for the whole frame. No default grey, no default skybox.

## Hero "Бешкетниця" (Reference/hero-v11.png, approved to start)
Adult street courier; cold and cocky. Sleek flat black bob with fringe, thin black rectangular glasses, brown eyes, sharp brows, dusty-rose lips. Yellow sleeveless vest with black collar and hem and envelope badge, wine V-neck top, brown belt, glossy black trousers to the ankle, black heels, black fingerless gloves, bolt tattoo, red pendant. Katana with yellow-wrapped hilt and gold guard, black scabbard with red ribbon.
Bogdan disliked: angry cartoon faces, hood, red hair, stick figure, big hair, sleeves, boot shafts, bright red lips, four-fingered hands. Never sexualise the design; no real person's likeness.

## Game (first playable)
- Third-person chase camera, WASD + mouse orbit, gamepad if cheap. Shift/right-click = dash (uses stamina), hold Shift to sprint is optional. Attack swings automatically (as in Megabonk).
- Zombies chase through the streets; types: walker, runner, brute, and a boss at the end. Target 200-300 alive.
- Kill drops XP gem, magnet radius, level up pauses and offers 3 upgrades with rarities.
- Timed run (about 10 min) with a visible goal, win, lose and restart.
- Weapon grid: sword nodes in 3 branches (for example blade/damage, tempo/speed, wind/area+waves) with prerequisites, plus skills (exploding parcel left by dash, moon slash, etc.) and stats (HP, regen, armor, crit, speed, magnet, stamina).
- Stamina: max, regen, regen delay, dash cost, i-frames.
- All numbers in ONE data file that both the game and a headless balance simulation read. Useful sourced formulas are in Reference/research.md: Brotato XP (L+3)^2, armor 1/(1+A/15), RoR2 time scaling with +30% HP / +20% damage per enemy level. Many Megabonk base numbers were NOT found: do not present invented ones as Megabonk's.
- Simulate several player skill levels; aim for a first-time player lasting 4-6 min and a good build winning about half the time. Report real simulated results.

## Map
Big night city centre, roughly 240 x 240 m playable: a central square with a landmark, avenues, side streets, a park, a market, parking. Continuous facades close the edges, silhouettes behind them. HUGE moon low over the skyline, visible from the square. Lit windows, street lamps, neon. No gaps to fall out of; zombies need routes everywhere (flow field on a grid is cheaper than hundreds of NavMesh agents).
FPS: shared materials, static batching/instancing, few real-time lights (fake pools of light with emissive/additive quads), one shadow-casting light, short shadow distance, pooling, animated crowds that avoid hundreds of Animators.

## Sound
Own synthesised WAV files, no downloads: sword swings (several variations), hits, crit, dash, parcel explosion, zombie groans/death, XP pickup, level up, UI, hurt, city night ambience loop, simple music loop if time.

## Order (always leave the game playable, commit after each stage)
1. Data + balance sim. 2. Core loop with simple shapes. 3. City. 4. Models (Blender.app headless is on this Mac) + shader. 5. Sounds. 6. Upgrades UI in Ukrainian, HUD. 7. Look at real screenshots, fix, profile, build a Mac app and run it.
Zombie: first a concept picture in the hero's style (code in Reference/hero-source), then the model.
