# CozyQuest — Progress

**Read this first. Update it last.** This is the shared state file for every AI agent and for Manas.

- Last updated: 2026-11-20
- Last updated by: Codex (non-game writing clarification; game implementation unchanged)
- Active branch: `phase-1` (other branches: `main`, `develop`)
- Unity: 6000.4.10f1, URP 17.4.0, Input System 1.19.0
- Current milestone: **M3 — Economy and player-settled homesteads** (implemented and validated 2026-09-25)
- Status: Cottage, garden, meadow tools, tool action animation, interactive inventory, the
  **golden hour art pass**, recorded sound, and the **new wanderer, wardrobe and HUD** (2026-09-24) are baked
  into `SampleScene`, plus knees, a looser walk and shown tool changes, dropping things, Settings and How to play, and
  **100 crops, a seed stall, and watering with a can filled at the well**, then **soil moisture, fertiliser, 3–5
  growth stages, 1–5 star harvests, days, seasons, day and night, save and load, and seven languages**, then
  **building with a hammer (blocks and house plans), a CRAFT tab, fishing with baits and 25 fish, a pond and a
  rebuilt well** (2026-09-25). The next pass adds a coin economy, market orders, paid supplies, persistent world ids,
  and a player-chosen homestead, then a **minimap and a whole-village map on M**, then **100 kinds of wildlife, a
  pickaxe, shovel, bug net and hand lantern, and the minimap's side in Settings**, then **a streamed 512 × 512 m world
  of 64 m chunks round the village**, where the player can farm, fell, mine, build and settle anywhere, then **200
  furnishings with their own models**, and now **every one of them working** (stores, stations with fuel and recipes,
  planters, animals, lamps, beds, seats and more), 69 goods, buffs, and a recorded sound for every action, station,
  animal and bird, then a **starter homestead art pass** (a shared palette, flagstone paths, a brook with a spring and a
  footbridge, a workshop and yard, four kinds of tree, every village prop redrawn without primitives), then a
  **highland** (a 3 m plateau in the north with the mine in its cliff and the spring falling from it, a 1.5 m bench in
  the west, stone steps up both) and a **new, better-proportioned wanderer** with skinned clothes, then **free CC0
  characters**: the wanderer shown as a KayKit adventurer with its own walk, run and tool animations, three villagers from
  one model, and Quaternius animals and a slime (`Documentation/FREE_CHARACTER_ASSETS.md`), then **tools in the KayKit
  look** (the pack's own axe, the rest redrawn to match), the adventurer's arms reaching for tools and things, gestures for
  using things, and villagers holding the pack's own things the right way up, then an original **Cozy Crafted Fantasy**
  look for the environment, and a **hammer build kit of 54 designs, each in its materials** (205 blocks, 11 materials),
  then **a life for the wanderer**: health, food, water and rest with a face for each mood on a new top-left card,
  hunger, thirst, sleep, hurting and fainting, food and drink that each give their own, drinking at the water, **ten wild
  berry bushes**, and trees that break into logs and rocks into stone, then a tidier HUD (quests on the left, a pickup
  feed, red refusals, an interface size), a game bridge for AI play (MCP), and **a build kit of 165 designs**: the
  village's own buildings in their parts (plinth walls, cottage windows, canopied doors, bargeboarded roof ends, chimneys
  through the roof, an open timber bay…) and a landscape tab (turf, rock, hedges, flowers, trees, water, bridges).
  Then **Willowmere town** south of the village: 25 buildings round a paved square with a fountain,
  streets, a park and a farm, and **25 townsfolk living their days by the clock** (work, walks, evenings in the square,
  the night watch), who talk in a bubble. Then **the town kit**: Kenney's Fantasy Town Kit (CC0), recoloured to our
  palette, is the hammer's build kit (117 designs, three-metre pieces) and the town's buildings, which bend a little by
  hand, light their windows of an evening, smoke from their chimneys and stand in gardens.
  Then **the whole-map environment**: the map found in the scene (terrains, marked ground, the streamed area) and covered
  by chunks of an Inspector-set size, every chunk grown by the rules of its land, with Inspector tools and gizmos.
  Latest full Unity play-mode run: **630 checks, RESULT: PASS** (2026-09-30, after the whole-map environment).
  Evidence is in `Documentation/PlaytestReport.txt`. Not yet
  merged to `main`.

## Session handoff — 2026-11-20

- [x] Completed non-game writing assistance and the requested wording clarification. No game source or assets changed; development status and outstanding checks remain as recorded below.

## Shared documentation

- `START_HERE.md` — beginner play and scene-editing instructions.
- `Documentation/PlaytestReport.txt` — latest automated and live validation evidence.
- `Documentation/ART_DIRECTION.md` — approved visual target, implementation rules, and next art-pass priorities.
- `Documentation/ECONOMY_AND_SETTLEMENTS.md` — M3 loop, settlement rules, save fields, and planned follow-up work.
- `Documentation/WORLD_STREAMING.md` — the streamed world: chunk grid and ids, loading, what is saved, how to change it.
- `AGENTS.md` — mandatory handoff procedure for any AI or developer.

## Fighting sounds: every weapon and every creature its own, all CC0 — 2026-10-08

Manas (Thai): "add the different attack sounds too; find free ones, legally licensed so the game can be sold."

- [x] **Sounds, CC0 only**, the licence read on each source's own page: OpenGameArt packs by rubberduck (80 CC0 RPG SFX,
      80 CC0 creature SFX, 75 CC0 breaking/falling/hit SFX: blades, clangs, spells, the creatures' voices), Kenney's
      Impact Sounds (CC0, its licence file already in `Imported/Kenney/`: punches, the heavy blow, the body struck) and eight
      Freesound recordings (bow, crossbow, arrows landing, bones, a bat). 66 takes in 20 new sets, cut with the new
      `Documentation/Tools/cut_sounds.py` (mono, started at the blow, trimmed, faded, levelled); chosen by drawing each
      candidate's spectrogram (a cave recording of bats was left out: its slices were mostly the cave). Credits in
      `Imported/OpenGameArt/README.md` (new), `Imported/Freesound/README.md`, `Imported/Kenney/README.md`.
- [x] **Each weapon its own** (`Weapons`: `.Sounds(swing, hit, pitch)` on every `WeaponType`): fists whoosh and punch;
      daggers, sword, axes and great sword cut the air with a blade's ring and land with a blade's hit, pitched by weight (the
      daggers' high, the great sword's and war axe's low); the war hammer and the spear swing; the hammer lands heavy; the
      bow and the crossbow sound as they loose; the staff casts. `PlayerCombat`: the swing as the move starts, a shot as it
      looses, the blow once when it lands (a blade on bones rings too), a slam's or nova's thud or burst where it strikes.
      `Projectile`: arrows and bolts thud (louder in a creature than in the ground), magic bursts, the hurled axe bites.
- [x] **Each creature its own voice** (`Monster.Voice`): slimes and slimy blobs squelch and burst, skeletons and skulls
      rattle and fall apart, bats and small flyers squeak, the rest of the 150 grunt, growl and die, deeper the bigger they
      stand (by body height and form scale); most wind-ups to a bite come with a growl (a warning); a bite lands on the
      wanderer with a body blow (it was the land-from-a-jump thump).
- [x] One loader for every sound folder (`VillageBuilder.Audio`: `Takes(manifest, folder, …)`, the Freesound and Kenney
      loaders had been two copies of it; OpenGameArt's is the third user).
- [x] Checked in play: `CozyQuestMarketCheck` 104 PASS, the new line "Every weapon swings and lands with sounds of its
      own, and every creature has a voice (46 takes for the blows and voices)". To hear them: `Library/CozyQuestCombatSounds.ogg`
      (35 s, each weapon and creature in turn; `.txt` beside it says what plays when), `.wav` for any player); `CozyQuestLandsCheck` 81 PASS (the 50
      bodies brought in, a blob fought down with a sword).

## The code tidied: shared helpers, feature folders, a code guide — 2026-10-08

Manas (Thai): "whatever can be a shared function should be, so the same thing is called from one place; make shared
components too, and note them down. I have never written C# and don't know what the folder structure should be — is it
like Flutter? I want it neat and easy to come in and edit."

- [x] **`Documentation/CODE_GUIDE.md`**: Unity explained for a Flutter developer (components, the scene, ScriptableObjects,
      the Editor folder, `.meta` files), every folder and what goes in it, where new code goes, the shared helpers and
      components, the tools, and the copies still to fold in. AGENTS.md points to it and asks every agent to reuse shared
      helpers and list new ones there.
- [x] **Feature folders**: `Scripts/` (110 files were flat) is now `Common`, `Core`, `Language`, `Audio`, `Player`, `Items`,
      `Shops`, `Farming`, `Building`, `Furniture`, `Fishing`, `Combat`, `Nature`, `Town`, `World`, `UI` (with `UI/Hud`) and
      `Bridge`; `Editor/` (103 flat) is `Builder/` (by area: `Vale`, `Town`, `World`, `Homestead`, `Building`, `Furniture`,
      `Items`, `Characters`, `Player`, `Look`), `Checks/`, `Reviews/`, `Import/`, `Inspectors/`, `Common/`. Moved with git,
      each file with its `.meta` (the scene keeps every link); docs' paths rewritten from git's rename list.
- [x] **Shared helpers instead of copies**: `Scripts/Common/Flat.cs` (ground distance, length, height dropped, yaw, yaw to)
      replaces 14 private `Flat` copies (AmbientCreature, FurnitureWorld, WildMonsters, Wildlife, Monster, TownLife,
      WideLands, SaveGame, BridgeCommands, the town builder, five in the play checks) and 32 hand-written yaw sums;
      `Common/StableHash.cs` replaces three copies of the same FNV hash (townsfolk, crops, town lots; the same numbers);
      `Editor/Common/EditorCommon.cs` (`OpenVillageScene`, `Requested`, `Result`) replaces 24 copies of the open-the-scene
      lines. The builder's flat-polygon drawer is `FlatShape` now (it hid the helper), the audit's position text `PlaceText`.
- [x] **Shared component** `Common/HangFromHand.cs`: something carried hanging from a hand, upright under the hand bone (the
      keepers' baskets use it; the watchman's lantern could).
- [x] **Tools kept, not rewritten each time**: `Tools/unity_request.sh` (runs a request when the machine is idle, after Unity
      has recompiled, waits for the answer) and `Tools/film_game.py` (records the running game into a captioned WebP).
- [x] **Checked after the move** (Unity re-imported every file by its `.meta`: no compile errors, no missing scripts): the
      gardens pass PASS (all 85 places walked to from every other); `CozyQuestGardenCheck` 7 PASS, `CozyQuestMarketCheck`
      103 PASS, `CozyQuestLandsCheck` 81 PASS; the bridge's `walk_to` (its ground sums now `Flat.Point`) arrives as before.
      `CozyQuestSurvivalCheck` stops at its 31st check and `CozyQuestStarterCheck` at its 2nd, both on the start map the vale
      replaced on 10-01 (the brook, spring and pond to drink at: all 26 drinking places are `water.brook` now; the
      "Starter homestead" group): the commit before the move (a9e5266) has the same scene, so they failed before it too.
      They need rewriting for the vale, like the town checks.
- [ ] Still copies (CODE_GUIDE.md, "Still to fold in"): ~80 hand-written `.result` writes, the builders' `Ground`/`Facing`
      lambdas, two position-noise hashes, the lantern on the hand bone. Fold each in with its own check run.

## The vale's gardens grow, and their keepers pick, sell and sow — 2026-10-08

Manas (Thai, with a picture of the south-east garden: furrowed soil in a fence, nothing in it): "add vegetables or
something — why is it just dug and bare? And have the NPCs pick them, take them to sell themselves and sow again, a
cycle, so it looks natural."

- [x] **Three gardens growing** (`Scripts/Town/FolkGarden.cs`, `Editor/VillageBuilder.ValeGardens.cs`): Fern's kitchen
      garden (the pictured one: 6 beds of 6 tiles on the dug ridges), Otto's terrace field (its soil ridged afresh north-south,
      6 beds of 3: grains, corn, sunflowers, potatoes, pumpkins…) and Wren's far-bank beds (3 beds of 4: herbs and salads).
      The plants are the crop catalogue's own (the meadow plots' meshes: stages, the produce swelling), drawn bigger than
      on a plot (`plantScale` 1.2–1.34, the tiles spaced so the plants stay even: at the plots' size the beds still read as
      bare from the high view) and a seedling from the moment they are sown; each sowing a crop of the season it is sown
      in, ripe three fifths of the way round; one bed is picked and sown again each day, so the beds stand at every stage. Drawn with `Graphics.RenderMesh` (no renderers, nothing to bump into). The three are kept from the hoe and
      the hammer (`protectedGround`, `keepClear`): they are the villagers'.
- [x] **The cycle, done by the keepers** (`Townsfolk`: `garden`, `basket`; new `TownActivity.Garden` and `Sell`, appended):
      first thing they walk the furrows picking the day's ripe bed plant by plant into a woven basket hung from the left hand
      (what is in it shows over the rim), carry it to a stall — Fern to Lina's fruit stall, Otto to the grocer's booth, Wren
      to his own seed stall — where the pick is laid out and sells down through the day: in the produce crate beside a kit
      stall on the camera's side (made the kit's empty crate, the same size; the kit stalls' counters are under their
      sloping boards, out of the high view), on the seed stall's counter (found by dropping rays on it, surface by
      surface). The turnip, beet and cabbage, modelled first, have no single model: their plot's handful stands in; then back to sow the bed (a sprout per tile), and hoe between the young plants after. Each plant is
      worked from the furrow beside it, walked to straight (`TownLife.Straight`), the nearest reachable first; they finish
      what they are doing before the day goes on (`Townsfolk.Unfinished`). Everything follows the clock: what is not done by
      its hour is done then (sleeping, loading), so nothing is saved and a day replays the same. New lines in all seven
      languages (`town.say.picking`, `.sowing`, `.selling`, with the crop's name).
- [x] **The far bank's beds could not be entered**: their gate opened onto the river's wall. It faces the greenhouse now
      (`ValeFenceGates`); the gardens pass rebuilt that fence and laid the people's ground again (`BakeValeWalk`). Wren lives
      in the west house now (the lane house was across the whole village from his beds). Fern goes to her garden at first light.
- [x] Built by `CozyQuest → Vale gardens` / `Library/CozyQuestGardens.request`, which changes only the gardens, the beds'
      fence and the three keepers, re-lays the ground and walks every way (`Library/CozyQuestGardens.txt`: all 85 places
      walked to from every other; every plant's furrow reached from its gate: 72, 44 and 30 places). The vale build calls
      the same steps (`BuildValeDressing` → `BuildValeGardens`, `BuildValeFolk` → `ValeGardenSpots`, `ValeGardenKeepers`).
- [x] **Checked in play**: `Library/CozyQuestGardenCheck.request` (`Editor/VillagePlayCheck.Gardens.cs`), 7 checks,
      **RESULT: PASS**: three gardens with keepers, baskets and stalls; at noon every bed growing its own crop, a day apart
      (15 stages); a slept-past morning comes out as if lived; the next day another bed; a morning lived at eight times the
      speed: Wren, Fern and Otto each pick their whole bed (4, 6, 3) themselves, carry it all in the basket, lay it out at
      the stall (8:48, 8:58, 9:07), sow the whole bed again themselves, never off the people's ground (but the metre onto and
      off a bench, as everyone); the hoe refused in all three.
- [x] **Filmed in play** for Manas ("show me the planting and the picking"): `Library/CozyQuestGardenCycle.webp` (and a
      smaller `.gif`, stills in `-moments.jpg`): Fern picking the onion bed into her basket, walking it to Lina's stall,
      sowing the bed again, seedlings coming up tile by tile; Thai captions. Recorded through the game bridge (frames from
      its `screenshot`, the clock moved on ten minutes at a time between scenes so no one is snapped). And the growing
      (Manas: "don't forget the vegetables must grow, as was done before"): `Library/CozyQuestGardenGrowth.webp` / `.jpg`, one
      bed photographed at 13:00 day after day — sown seedlings, young plants, the heads forming, ripe cabbages on days 5–6,
      picked on the morning of day 7 and sown again that afternoon. The growing is the farm plots' own: their stages
      (sprout → young → flowering → ripe) and the produce swelling from 62 % grown.

Known limits, for whoever picks this up:
- The full suite's town checks (`VillagePlayCheck.Town.cs`) still look for the old Willowmere town (path nodes, its
  buildings) and Otto digging at nine; they were stale before this (the vale replaced the town) and now Otto works with
  `Garden`. Update them to the vale when the full suite is next run.
- What is on the counters is for show: the shops' stock (`Shops`) is unchanged.

## The wide lands: a 1000 m map, 150 monsters, the shovel digs stumps — 2026-10-05/06

Manas (Thai): "make the map bigger, about 1000; add about 150 more kinds of monster, from free assets that may be
redistributed; the map should have small villages, abandoned houses, waterfalls, mountains, different kinds of land, natural;
and the shovel digs out tree stumps: dug out inside a house-building area, the tree never grows back." Asked and answered:
150 kinds = the 53 free bodies (Quaternius **Ultimate Monsters**, 50, CC0, plus the slime, skeleton and bat) each in about
three forms (colour/element, size, strength, loot, haunt, hours); the "house-building area" = **the homestead flag claims
40 × 40 m round it**; the hamlets' folk **live their days and walk about** like the vale's (a walk grid and routes each).

What was done:
- [x] **Shovel and stumps**: the shovel digs out a stump in front (two strikes, a log tossed away from the digger); outside a
      claim the tree still grows back on its day; inside a homestead flag's 40 × 40 m (`Scripts/HomesteadClaim.cs`,
      `BuildWorld.Flags`) it never does. Village trees (`ChoppableTree.DugOut/Cleared`, saved in `stumpDug`: 1 dug, 2 for
      good) and wild ones (`ChunkTree.DugOut`, `WorldStreamer.IsDugOut/ClearedForGood`, saved in `worldDug`/`worldCleared`)
      alike. The claim's border is drawn on the ground while the shovel or hammer is in hand (`Homestead claim border.mat`,
      installed by `CozyQuest → Wide lands → Install homestead claims` / `Library/CozyQuestClaims.request` and by the vale
      build). Words in all seven languages. **Checked in play**: `Library/CozyQuestLandsCheck.request`
      (`Editor/VillagePlayCheck.Lands.cs`), 50 checks, **RESULT: PASS** (felling, two strikes, the log, nothing to bump
      into, regrowth on its day in the open, nothing a month on inside a claim, saves, a chunk grown again).
- [x] **The world plan** (done, being tuned): `Documentation/Tools/make_wide_lands.py` (numpy + Pillow) bakes
      `World/Wide lands.bytes` (heights 1 m; biome, water level, flags 2 m) and `World/Wide lands.json` (5 hamlets, 12 ruins,
      5 waterfalls, 2 rivers, lakes, 9 paths, 4 bridges); `Library/CozyQuestWideLands.png` is its shaded map. Runtime reader
      `Scripts/World/WideLands.cs` (loaded by `EnvironmentSystem.lands` on every scan). Chunks: height and normals from the
      map, a mesh collider for ground, tone by biome (`ArtPalette.Land*`), rock on steep ground, snow up high, worn paths;
      trees by biome families (`ChunkKit.treeFamily`: broadleaf, fir, autumn, marsh; 15 kit trees), boulders on rocky and
      steep ground, nothing on paths, water, bridges, hamlets' and ruins' ground; grass on the hills; water per chunk (the
      vale's Uber water), walls round deep water (> 1 m; waded shallower), drinking spots on the shore; fishing and filling
      the can at wild water. Farming measures the ground (flat squares only, `till.slope`); the hammer's lattice starts at
      the ground's own height (`BuildWorld.GroundCell`). Installed by `CozyQuest → Wide lands → Install the wide lands`
      (`Library/CozyQuestLands.request`): streamed area −500…500, 5 × 5 chunks loaded, a ring of 9 × 9 afar, the kit's
      trees, the falls (curtain, spray, boulders) and footbridges. Checked in play by teleporting about (river, falls,
      steppe, marsh). `LayoutVersion` 3 with the lands (old saves' world changes are let go).
- [x] **Water out in the world**: rivers, lakes, marsh pools and dew ponds drawn per chunk (`WorldChunk.BuildWater`; the
      water meets the banks smoothly: dry cells beside water carry it too, and it is cut straight along each fall's line);
      deep water walled (wading up to 1 m), drinking spots along the shores (`water.wild`), fishing (`WideLands.Fishable`) and
      the can filled at it. Five waterfalls (`VillageBuilder.WideLandsWater.cs`: a curtain of the vale's falls water each
      side, spray, boulders at the lip and foot) — the tarn's 8 m fall, a 6 m cascade and a 3 m fall on Fallwater, Brightbrook
      over the maple woods' rock step, one off a steppe mesa — and four footbridges where paths cross the rivers. Each fall is
      heard from where its water lands, up to 36 m off (`Scripts/World/FallSound.cs` asks `FurnitureAudio` for the new
      `LoopSound.Waterfall`; "Waterfall Loop" by kwahmah_02, Freesound 274259, CC0, checked on its page, cut to a 24 s
      seamless loop, credited in `Imported/Freesound/README.md`).
- [x] **Hamlets and ruins** (`VillageBuilder.WideLandsHamlets.cs`, `.WideLandsFolk.cs`, `.WideLandsRuins.cs`): five hamlets —
      Reedwater (fishers, a jetty on the mere, tackle shop), Thistledown (farmers, fenced fields, grocer), Stonecrop (miners,
      an adit, anvil, smith), Ashgrove (woodcutters, chopping blocks, carpenter), Dunmere (traders on the steppe, two stalls,
      a night watch) — each four kit houses walked into (`BuildKitHouse`, lifted out of the vale's builder; `ValeHouse.furnish`
      rooms), a green with a roofed well (drink, fill the can), cobbled lanes to every door and the road (`LandsPaving`),
      flowers, bushes, trees, a shop counter, and four people (17 new names, jobs miner and woodcutter, seven languages) living
      their days on the hamlet's own `TownLife` (`primary` false; `Townsfolk.life`), every place reached from every other.
      They share the vale's `Characters/Townsfolk.controller` (the first hamlets build made it afresh for every hamlet, which
      left the vale's folk without a controller, stiff and flooding the log with "Animator is not playing an
      AnimatorController"; fixed, and the lands install gives anyone left without one the controller there is now).
      Twelve abandoned houses: roofless, doorless, weathered materials, broken wall stubs on the camera's side, fallen
      timbers, rubble and weeds. Both put away while the wanderer is far (`FarPlace`). The HUD names the place out there
      (hamlet, abandoned house, waterfall, the mere, the tarn, or the kind of land: `WideLands.PlaceKey`, `land.*`).
- [x] **150 monsters**: Quaternius **Ultimate Monsters** (CC0, 50 animated bodies, `Imported/Quaternius/UltimateMonsters`,
      credited in its README) in `Scripts/MonsterKinds.cs`: each body in three forms (plain, moss, frost, ember, shadow,
      stone, dusk, golden: a colour over the atlas, a size, more levels), by lands, hours (day/night/any), level, loot (existing
      goods) and coins; names `monster.{body}` round `monster.form.{form}` in seven languages. `Scripts/WildMonsters.cs`
      brings the land's own kinds in 28–50 m from the wanderer out on the lands (more by night and further from the vale,
      the abandoned houses haunted by night), never into hamlets, water or up cliffs (`Monster.WildOpen`), and lets them go
      when far. The big ones run when they chase (`Chasing`). Built by `VillageBuilder.WideLandsMonsters.cs`;
      `Library/CozyQuestWildLineup.request` photographs every body. The game bridge lists monsters in `look_around` and
      can bring one in (`debug_spawn_monster`); met kinds are saved (`monstersSeen`).
- [x] **The map (M) of the whole lands**: a click on the map window shows the whole 1000 m (`Textures/UI/Wide lands map.png`,
      a picture of the lands' map) with the hamlets and the mere named and an arrow where the wanderer stands, and another
      click the land round them again (`WorldMap.WholeLands`, `map.hint_lands`/`map.hint_near`). Docs:
      `Documentation/WORLD_STREAMING.md` ("The wide lands"), `AGENTS.md` (map rows and the requests).
- [x] **Checked in play**: `Library/CozyQuestLandsCheck.request`, **81 checks, RESULT: PASS** (2026-10-06): stumps and claims
      as above; the map 1000 m, heights −2.4…54.9 m, 11 kinds of land, the places, every fall drawn and heard (8 m off);
      a hamlet there as the wanderer comes, named on the card, its people on their own ground, all 42 townsfolk with their
      animations, Hollis walking from field to field; a ruin put away far off; the mere's water, walls round its deep water,
      fishing, drinking, wading 17 m out until it is 0.94 m deep; the 50 bodies each brought in standing their height in
      their look, animated; a green blob fought down with a sword for coins; the forest's own creatures coming about the
      wanderer; the whole-lands map on a click. Looked at in play: the river and falls, steppe, marsh, Reedwater, Stonecrop,
      an abandoned house in the pines.

Known limits, for whoever picks this up:
- Old saves: `LayoutVersion` 3 lets go of the streamed world's saved changes (felled wild trees, mined rocks); the vale,
  the bag, buildings and the farm are kept. Things built out past the vale before the lands may sit oddly on the new ground.
- The 150 kinds are 50 bodies × 3 forms (a colour over the atlas, size, strength), not 150 separate models; the slime,
  skeleton and bat of the woods round the vale are as before.
- At Fallwater's upper fall a thin sawtooth of ground shows between the upper water and the curtain's top (cosmetic).
- The vale's `Townsfolk.controller` is shared; a hamlets rebuild must never make it afresh (see above).

## Developer's free shopping (take out before release) — 2026-10-04

Manas (Thai): "let me buy everything for now, I'm the developer; we'll take it out when it's released."

- [x] `Scripts/DevMode.cs`: two switches, both on. **FreeShoppingSwitch**: everything in the 11 shops and at the seed
      stall (seeds, fertiliser, bait) is had for 0 coins (the cards still show the price; "bought … for 0 coins").
      **ShopsAlwaysOpenSwitch**: shops serve at any hour. Used in `Shops.Buy`, `Shops.Open`, `ShopWindow` (the bought
      line) and `SeedWindow`'s three purchases, through `DevMode.Cost(price)` / `DevMode.ShopsAlwaysOpen`.
- [x] The play checks set `DevMode.Suspended` for their run (`VillagePlayCheck.Tests`), so prices, refusals and hours
      are still checked as a player meets them; it resets at every start of play. The market check proves both ways:
      with the switches on, the great sword (320) is had with 30 coins and a shop serves out of hours; suspended, it is shut.
      `CozyQuestMarketCheck.request`: 103 checks, **RESULT: PASS**.
- [ ] **Before release:** set both switches false in `DevMode.cs`, or delete the file and its few uses (search "DevMode").

## An attack faces the mouse, by {Tool} as by a click — 2026-10-04

Manas (Thai): "when attacking, the wanderer should face the same way as the mouse."

- [x] Found in play: a left click already turned the wanderer to the pointer (fists, clicked right of them: turned
      north-east, the screen's right). What did not: **{Tool} (F)** with a weapon in hand struck the way the wanderer
      happened to face. Now `PlayerToolbelt.OnUse` aims a weapon's move at the pointer as `OnAttack` does (tools and the
      game bridge's `use_tool`, which calls `UseSelected` itself, are unchanged).
- [x] After a move, standing still, the wanderer no longer swings back to a way turned to before it (a pick-up's
      `turnTo`): `VillagePlayer.FaceToward` clears it.
- [x] `PlayerCombat.Pointer` gives no point when the mouse is off the screen (off the Game view), so a press then strikes
      ahead instead of toward a point outside the view.
- [ ] Unchanged by design: a click early in a move (before its last .35 s) is not kept, so it neither strikes nor turns;
      only a click near the end is played next, at that click's aim. Say if every click should be kept.
- [x] Market check line added: "A move aimed behind the wanderer turns them to it … and they keep facing it after"
      (`VillagePlayCheck.Market.cs`): 0° off on the move, 0° off after. `CozyQuestMarketCheck.request`: 101 checks, **RESULT: PASS**.

## Each trade at its own workshop, ten weapons with left-click combos — 2026-10-02

Manas (Thai): "the smith belongs in the smithy, the archer in a cabin; each trade sells materials, and what a seller
sells must be something to craft with or use, not just anything; basic attacks by left click only; varied moves per
weapon, 20 moves; about 10 weapons, assets from anywhere that fit the theme, legal and free."

- [x] **Workshops** (`ValeHouses`, `VillageBuilder.ValeQuarter.cs`, `BuildValeMarket`): four new buildings, each with a
      stall by its door (its counter) and its keeper behind it — the **tailor's** on the market street (Clara, now the
      tailor), the **apothecary** past the bakery (Juniper lives there now), the **carpentry** south by the woods (Cedric)
      and the **bowyer's cabin** at the east edge (Hale, a new townsfolk: 22) with an archery range of two straw men
      (`TrainingDummy`: struck or shot they show the blow and rock on their post). The smith sells at the smithy, Bram at his
      anvil. The market street keeps the market's own traders (grocer, fishmonger, travelling merchant). Lanes to each door,
      lanterns, interiors (loom and wheel; cauldron, bottles and drying rack; the benches and saw; bed, bow stand, arrows).
- [x] **What is sold can be used** (`Shops.Use`, checked): 11 shops, 105 lines — every one held (weapons), a tool (the smith
      sells axes, pickaxes, hoes, sickles, shovels, hammers, cans; the fishmonger a rod), shot (arrows, bolts), placed
      (furniture), fished with (bait), eaten or drunk, or an ingredient of a recipe or a station's work. Felt, candles and
      lamp oil were dropped (nothing uses them).
- [x] **Weapons from materials** (`Recipes`): the ten weapons at a workbench from iron, planks, seasoned planks, straps,
      thread, rope, nails, glass and dried herbs; arrows (wood + a feather, ten) and bolts (a plank + iron, eight).
- [x] **Ten weapons** (`Scripts/Weapons.cs`): twin daggers, sword, hand axe, great sword, war axe (KayKit), war hammer,
      spear, bow (Quaternius **Modular Weapons Pack**, CC0, imported to `Imported/Quaternius/ModularWeapons`, laid in the
      hand by the KayKit sword's frame: `QuaterniusWeaponMesh`), crossbow, staff (KayKit); the twin daggers' second knife in
      the left hand (`AnimatedWanderer.offhandPiece`).
- [x] **Left click attacks** (`PlayerToolbelt.OnAttack`, `PlayerCombat`): the weapon in hand plays its combo's next move,
      the wanderer turned to the pointer for the move; bare hands punch. A click near a move's end is kept for the next; the
      combo runs on while the next click comes within .6 s. Not over windows or the tool belt. {Tool} (F) still works.
- [x] **22 moves**, each its own KayKit clip (`AnimatedWanderer.Act`, `WandererActs`): fists punch-punch-kick; twin daggers
      dual slash-stab-chop; sword diagonal-across-stab (lunge); hand axe hack-bash-**throw** (the axe flies and comes back);
      great sword cleave-chop-**spin** (all round); war axe chop-**whirlwind** (three hits all round); war hammer swing-**slam**
      (a blow all round where it lands); spear thrust-thrust-sweep; bow **shoots arrows**, crossbow **bolts** (one from the bag
      a shot; none, no shot); staff **magic bolt**, charged **blast**, **nova** round the wanderer. Shots: `Projectile`, a
      little aim help toward the nearest creature or straw man on the line.
- [x] The north-east woods' skeletons and bats moved out past the bowyer's range; the village's safe ground (no creature
      enters) now takes in the workshops.
- [x] The far woods' firs no longer draw black at the edge of the world (seen from the bowyer's cabin): their leaf colour
      was made linear twice (`VillageBuilder.WildKit.cs`, `WildFarTree`). The bowyer's range is kept open of trees and bushes.
- [x] Keep-clear: nothing grows on the flights of steps or a step past their ends, nor before the greenhouse's door (a
      bush at the foot of the home's terrace steps had shut off its benches when the new buildings moved the planting).
- [x] **Checked in play** (`CozyQuestMarketCheck.request`): every shop at its place and everything sold usable; tools bought
      onto the belt; every weapon in hand with its own model (the Quaternius ones their length, in the hand); every move of
      every combo played in order, each its clip, striking the straw men; arrows and bolts used up, no shot without them.
- [ ] **Still failing from the old map** (not from this work; none of their failures name the market, the workshops, the
      stalls or the straw men): the full suite stops at "Storybook meadow is baked in the saved scene"; the solid check
      counts the vale's ground (Meadow weave), its terrace rock faces, some crowns and the west house's chairs as walked
      through (1162 columns); the survival check looks for the old brook, spring and pond. They want rewriting for the vale.

## Shops to buy and sell at, a market street, weapons and the woods' creatures — 2026-10-02

Manas (Thai): "more market, lots of it, like an MMO: a blacksmith selling weapons and tools, things to buy, booths". Asked:
weapons are for **simple combat** (there was none), the market is **a new street of booths plus the existing shops**, and
shops **buy and sell**.

- [x] **Shops** (`Scripts/Shops.cs`, `ShopWindow.cs`, `VillageShop.cs`): ten shops — blacksmith (weapons, iron, nails,
      lantern posts, tool racks), general store, bakery, the inn (open till 23:00), apothecary (health potions, tonic,
      tea), carpenter (furniture, planks), fishing tackle, florist, tailor, fruit & veg — each selling its goods at twice
      their worth (`Goods.Price`; furniture likewise; weapons and potions at their own prices) and buying back what it deals
      in (`Goods.Takes` by its `Keeps`) at its worth. Open 7:00–19:00. {Use} at a counter opens the shop's window: a Buy and
      a Sell tab, cards with picture, name, price and how many are carried, pages, the coins, a line about the hovered
      thing (a weapon's damage, speed and reach; a potion's mending). Click buys one (Shift: five) or sells one (Shift:
      all). Bought goods go into the bag, weapons onto the tool belt.
- [x] **The market street** (`BuildValeMarket`, `VillageBuilder.Market.cs`): six of the props kit's stalls along the lane
      from the east house to the green, three a side, fronts to the lane, their goods beside them — the apothecary, the
      tailor and the carpenter on one side, the weapons booth, fishing tackle and the general booth on the other — and
      counters at the smithy, the shop, the bakery's stall, the inn's bar, the flower cottage and the fruit, bread and
      flower stalls round the well. Keepers behind the booths: Juniper the herbalist and Hugo the travelling merchant (new;
      21 townsfolk), Clara, Cedric, Gus and Bram there after dinner.
- [x] **Weapons** (`Scripts/Weapons.cs`, `WeaponLooks.cs`, `PlayerToolbelt`, `ToolKind.Weapon`): the dagger (Rogue's
      knife), sword and great sword (Knight's), staff (Mage's) and war axe (Barbarian's) — the KayKit adventurers' own,
      laid in the hand as the axe is, coloured from their atlases, with their pictures baked — each with its damage, swing
      time, reach, arc and price. A weapon is a tool-belt stack (its id in `crop`, so it saves, drops and moves like seeds);
      {Tool} swings it: a slash, a stab (dagger) or a heavy two-handed chop, new states in the wanderer's controller
      (`AnimatedWanderer.Act.Slash/Stab/Heavy`), and a flinch when bitten (`Act.Hurt`).
- [x] **Combat** (`Scripts/PlayerCombat.cs`, `Monster.cs`, `MonsterSpawner.cs`, `CombatText.cs`): when the edge comes
      round, every creature within the weapon's reach and arc takes its damage (±15 %), shown as a rising number, knocked
      back; it turns on the wanderer. The creatures — Quaternius' slime, skeleton and bat (CC0, already imported) — wander
      their haunts in the woods round the village (north of the field terrace, east past the green, the far bank),
      skeletons and bats only by night; they see the wanderer within sight outside the village, chase them, wind up and
      strike (`PlayerVitals.Harm`; at no health the wanderer faints and wakes at home, as before); they never go into the
      village (`MonsterSpawner.Safe`: the old village and the green's quarter), into water or through anything. Dead, they
      give coins and, now and then, slime gel, a bone or a bat's wing (tossed on the ground, gathered by walking over it),
      and their spawner brings another in 45–75 s. Health bars over them once hurt.
- [x] **New goods**: small and large health potions (mend 35 and 80 at a sip; drunk from the bag like any drink), slime
      gel, bones, bat wings; pictures baked (`GoodsDesigns` 4).
- [x] Every new word in all seven languages.
- [x] A dropped weapon lies on the ground as itself, flat (`GroundItems.weapon`, laid by its own mesh), not as a seed
      pouch. The creatures' health bars are unlit quads (sprites drew nothing in this pipeline).
- [x] **Checked in play** (`Library/CozyQuestMarketCheck.request`, `Editor/VillagePlayCheck.Market.cs`, about half a
      minute; screenshots in `Library/CozyQuestMarketShots`): 14 counters for the 10 shops, all 83 things sold pictured,
      named and priced; the smith's window opens by day and not by night (the inn still serves at 22:00); buying a
      sword puts it on the belt and takes its price, a too-dear one is refused, five potions go into the bag; selling
      pays the worth, the smith will not buy bread; the sword shows in the right hand (1.07 m) and a dropped dagger lies
      flat; a swing lands on a slime (damage number, health bar, it turns on the wanderer), it dies paying coins and goes;
      a slime in reach bites; one by the village's edge does not follow the wanderer in; by night skeletons (1.51 m) and
      bats are out.

## A market round the well, unbroken cobbles, nothing on the paths — 2026-10-02

Manas (Thai, with a picture of a barrel by the market stall): "something like a barrel is in the way of the path; make the
paths continuous; and the middle of the village should be a market, the well in the middle as before."

- [x] **Unbroken cobbles** (`ValePaving`, `CobbleMat`, `VillageBuilder.ValeDressing.cs`): the nature kit's path slabs,
      laid end to end, were clusters of stones with grass between. The square and every lane are now one sheet of the
      Medieval kit's cobbles (its fieldstone in mortar, warm and light, 1.8 m to a repeat in the world's frame), its edge
      where the paving's distance field crosses nought on a quarter-metre grid (marching squares), so the lanes run into
      the square and into each other without a seam; none in the river.
- [x] **The market round the well**: four stalls in a ring on the square between the lanes, each facing the well — the
      seed stall (the wanderer's seed shop and its order board) to the north, the props kit's stalls of fruit (east), bread
      and flowers (south) — their goods beside them, bunting strung between; the square's two benches gave way to them (the
      folk who sat there sit on the green's and the home's benches). Sellers behind the stalls: Wren the farmer (new, the
      19th townsfolk) at the seed stall, Lina at the fruit, Pip with the morning's bread, Dora with her flowers of a
      morning (her cart on the green after dinner).
- [x] **Nothing solid on the paths** (`ValeProps.Put`): a prop that stands in the way (a barrel, a crate, a bench) now
      keeps off the lanes when it is placed, as buildings did; the old market's barrel, crates, baskets and flower cart
      by the lane are gone with it.

## A bigger village: the green's quarter, ten more townsfolk; water in the well — 2026-10-02

Manas (Thai): "why is there no water in the well? Make the village bigger and add more NPCs."

- [x] **Water in the well** (`VillageBuilder.ValeDressing.cs`): its dark-teal bottom read as an empty hole; now the river's
      water (Uber Stylized Water) lies a hand under the rim, its ripples moving, over the dark depth.
- [x] **The vale grown to the north-east** (`ValeGround` 109 x 108 m, was 84 x 80; `ValeCore` x to 56 and z to 57, the old
      village's bounds kept as `ValeOldCore`): the new ground is woods (35 % on the forest grid), but for the quarter's
      clearing; the field terrace's far walls now stand inside the world.
- [x] **The green's quarter** (`Editor/VillageBuilder.ValeQuarter.cs`, six more kit houses in `ValeHouses`): a lane on
      from the east house to a village green with an oak in its middle, three benches round it and a ring of flagstones,
      lanterns and a notice board; round it the **inn** (two storeys, a taproom with a bar, tables and the fire below, two
      guest beds upstairs, its woodpile), the **shop** (shelves, the counter, crates), the **smithy** (facing the green: its
      anvil on a log, forge, whetstone and weapon stand before the door; the forge and anvil inside), the **bakery** (oven,
      flour mill, dough table; its stall and an oven outside), the **flower seller's cottage** (planters, a potting bench)
      and the **lane house** up a lane beyond the inn (two storeys, the children's beds upstairs, a washing line). Doors,
      cutaway by floor, stairs and lamps as every house.
- [x] **Ten more townsfolk** (18 in all; their names, jobs and lines were already in every language): Rosa the innkeeper
      and Tomas the cook (the inn), Greta the baker and Pip her apprentice (the bakery; Pip runs errands to the shop, the inn
      and the market), Bram the smith (anvil and forge; the inn for his dinner), Ivy the shopkeeper, Dora the flower seller
      (her cart on the green and her beds), Sam and Tilly the children (the green and the square), Clara the laundress
      (the washing line) and Quill the night watch with his lantern (round the green, the inn, the square, the stone bridge,
      the market and the shop). 68 places, every one walked to from every other (4,692 ways, longest 116 m).
- [x] **Ways kept clear** (`ValeKeptWay`): no bush or tree before any house's door, nor on the way from the watermill's
      door to its footbridge (a bush in flower, put there when the trees' draws shifted, cut the mill off); the mill's crate
      moved to its side.
- [x] **No lane under a house** (Manas, with a picture: "why is there a house on the path?"): the lane on to the green
      first ran straight on from the east house's door, under its south corner (the house stands square to the world, so
      its corner reaches down the picture); it now leaves the east house's lane before the door and goes round below the
      corner, and the flower cottage's path keeps off its corner. The build now says where any lane runs within a house's
      walls but at its own door (`ValeLanesUnderHouses`).
- [x] **The wanderer stops against things** (Manas: "walking into things it should stop, but it keeps running on the
      spot"; `Scripts/VillagePlayer.cs`, `StrideSpeed`): the legs and footsteps followed how far the body moved each frame,
      and pushing into a crate or a wall it slid along it or jiggled against it, so it ran on the spot facing it. They now
      follow how fast it gets on the way it is pushed, smoothed over 0.08 s: straight into something it stands; sliding
      along a wall at a slant it still walks.
- [x] The vale build draws the people's ground as the camera sees it (`Library/CozyQuestValePlan.png`): picture space,
      10 m grid, places, ways from the square, and free ground no one can reach in purple.
- [x] Checked in play (summer 9:10): the quarter's houses round the green, Ivy at her counter, Pip at the shop, Sam and
      Tilly on the green, Bram at the anvil, Dora at her beds, Greta at her stall.

## Two-storey houses have an upstairs — 2026-10-02

Manas (Thai): "some houses are two storeys on the outside, so why is there only one floor when you go in?" The home and
the west house were built with an upper storey that was only ever a shell (no stairs, no floor to stand on).

- [x] **Stairs and an upper floor** (`VillageBuilder.ValeKit.cs`, `ValeStairTop`): the Medieval Village MegaKit's wooden
      `Stair_Interior_Solid` (a storey high, 4.7 m) up along the back wall from west to east, ending on an edge of the
      2 m floor grid with a landing beyond it and room at its foot; the two back-row floor cells before its top are the
      stairwell, trimmed (`HoleCover_Straight`) and railed (`Balcony_Simple_Straight`) along its front and west end. Walked
      up on a ramp (RaisedGround), solid beneath in steps (walked round, never under); the upper floor stood on round the
      well (a box to each 2 m cell), rails in the way (`VillageBuilder.ValeHouses.cs`). Checked in play: up and down the
      home's stairs (0.83 → 3.97 m) and the west house's (1.95 → 5.05 m).
- [x] **The house opens by the floor you are on** (`Scripts/HouseCutaway.cs`, `levels`): downstairs (feet under 1.8 m
      over the floor) everything above and the ground-floor walls facing the camera go, as before; upstairs only the roof
      and the upper walls facing the camera, so the bedroom and the stairwell are seen with the storey below it whole. The
      kit house is now in parts for it: ground walls staying / facing the camera, upper walls staying / facing the
      camera, the upper floor with its rails, the roof (with the top ceiling and chimney), the stairs. One-storey houses
      open as before. `Library/CozyQuestHouseShots.request` shoots each floor (`house-*-open-floor0/1.png`).
- [x] **Furnished round the stairs**: the home is a living room below (table, fireplace, sofa, bookshelf) and a bedroom
      above (the bed, slept in with {Use}, a bedside table, the kit's cabinet for a wardrobe, a chest, a chair, a rug,
      a lamp); the west house a kitchen below (range and prep table along the front now) and a bedroom above. The
      catalogue's wardrobe is drawn as the props kit's `Cabinet` indoors (it read as a chimney through the floor).
- [x] **The door is seen from inside** (Manas, 2026-10-02: "inside, I can't find the door"): the door's leaf no longer
      goes with the wall it hangs in, and the kit's `DoorFrame_Round_WoodDark` stands in for that wall while it is gone
      (`HouseCutaway.Level.shown`: there only while the wanderer is on that floor), in every house.
- [x] **Not through a floor** (`Scripts/PlayerInteractor.cs`): {Use} only reaches from just below the feet to a little
      over the head, so the bed upstairs is not slept in from the room below it (it was).

## The vale's people live their days, and never walk through anything; the dog and cat — 2026-10-01/02

Manas (Thai, with a picture of a villager with a bench through them and a tiny cat): "why do they sit through the wood?
Make the villagers lively, going about their day as if they had a mind of their own; the dog and cat walk oddly and are
abnormally small." Then (urgent): "NPCs must not walk through anything, nor along ways no one could walk; I just saw one
walk straight through the water."

- [x] **The picture**: the vale's three old villagers (`VillageNpc`) were put on spots fixed before the square had its
      benches, so one sat on the paving with a bench through them. They are put away (inactive) by the vale build.
- [x] **Seven townsfolk living their days in the vale** (`Editor/VillageBuilder.ValeFolk.cs`, the town's `Townsfolk` and
      `TownLife`, their names, jobs and lines already in every language): Lina the fruit seller keeps the market stall,
      Otto the farmer digs the terrace field, Fern the gardener the garden and the greenhouse, Cedric the carpenter chops
      at the woodpile, Gus the fisher fishes the pool and the river, Abel the elder reads on the benches and strolls (the
      bridge, the garden's gate, the market, the fields' steps), Finn the child plays on the square. Out of their doors in
      the morning, home or on a bench at noon, round the well together of an evening, home to bed; each part with its
      chance and jitter, so no two days are alike. 32 places (doors, yards, stall, field, garden, greenhouse, woodpile, pool,
      river bank, two seats on each bench, a ring round the well, the square, the strolls).
- [x] **Never through anything, never over water** (`Scripts/Town/TownLife.cs`). The water walk came from the routing's
      shortcuts: with no way along the old path graph (the mill was cut off by the upland stream), or within 2.5 m of a
      place, they walked straight there, checked only against colliders (water has none). Now the vale build lays the
      ground as the people know it, **`TownLife.walk`**: a 0.5 m grid over the whole vale (168 x 160 cells), each cell
      either no one's (the river's channel and the pool, except under a bridge's deck; anything solid from a kerb's height
      to the head, with a body's room round it) or the height of what is stood on there (the ground, a stair rising along
      its flight, a bridge's deck rising to its crown), laid after the build's colliders. The way is found over it with
      **A\*** (eight ways round, no corner cut, no rise of more than a stair's between cells, inside the village only), from
      the free cells within 1.5 m they can step to straight, to the free cells within 1.5 m of the place that step straight
      into it (those in front first: a bench is sat on from its front); then straightened (the farthest of the next cells
      walked to straight) so no grid corners are walked. Every straight walk (`TownLife.Straight`: the shortcut, the
      straightening, a child's running about, the dog and cat) keeps to dry cells, never climbs or drops more than a kerb
      between quarter-metre steps and goes through nothing solid; only what one stands up from or sits down on (a bench,
      within a metre) is left out. With no way at all they stay put, never cut across; mid-walk (on a bridge, a stair) they
      finish the step they are on first. The build checks every place from every other and from the square (1,024 ways,
      longest 77 m) and draws the ground and the ways (`Library/CozyQuestValeFolk*.png`).
- [x] **A footbridge over the upland stream** (`ValeBridges`, "Mill footbridge", a metre above the fall): the watermill was
      cut off from the village by the stream (no one could get home there but through the water). Bridges on the upland
      stand at its height. The boulders beside the upland stairs' foot that closed the way between the west house and the
      pool are left out (no boulder by a stair's foot within 1.1 m of a house or 1.4 m of the pool).
- [x] **On the benches**: sat across the bench, facing whichever long side looks to the well (or away from the home's
      wall); its two seats where a step forward off it is onto open ground (two benches' ends stand against the stall, a
      bush and the home's planter).
- [x] **Livelier**: they open their house door going in and out and it shuts behind them (heard from the door); standing
      at work they look about them now and then; chatting, they turn to whoever they are chatting with and now and then one
      says something (heard when the wanderer is within 9 m and nobody else is speaking); greeting the wanderer, they stop,
      turn to them and wave.
- [x] **The dog and cat** (`Scripts/AmbientCreature.cs`): they walked sideways: the Quaternius rigs have no bone called a
      head (what the import turned them by), so every walking animal (dog, cat, wolf) is turned by its legs' IK targets to
      face the way it walks. Sized by the height of the head (the top of the front half of its bones; a skinned renderer's
      bounds in the editor are about twice the animal, and the cat's tail stands higher than its head): the dog's head at
      0.42 of the wanderer's height, the cat's at a quarter. Each turns before it sets off, eases in and out of its pace,
      and its walk plays as fast as it goes (its speed measured from the clip: how fast a planted foot slides back), so its
      feet keep to the ground; never into water or through anything (the ground's grid); the dog tags along after the
      wanderer within 7 m where it can walk straight to them, the cat keeps out of reach.
- [x] Checked in play (summer, 10:30–16:40): Gus walked from the pool up the upland stairs and over the new footbridge
      home to the mill at 11:00, Cedric after him from the woodpile; Lina home at noon, Abel strolling and then sat on the
      bench by the stall; nobody in the water.

## Towards a "detailed stylized 3D storybook fantasy village" — 2026-10-01

Manas (Thai): asked how much it would take to restyle to "detailed stylized 3D storybook fantasy village, warm
golden-hour lighting, isometric view"; three steps were proposed (1 light and tone, 2 more detail on what is there,
3 a painted-texture kit for the houses and nature); "do every step".

- [x] **Step 1 — light and tone** (`ValeSoftLook`, `VillageDaylight.fill`, `Scripts/TiltShiftFeature.cs`,
      `Shaders/TiltShift.shader`): a warm fill on what faces away from the sun, added to the ambient light (every material
      takes it, no shadow); Storybook craft's light wrap .4 (lit and shaded sides meet softly); the grade at contrast +11,
      saturation +11 (between the hard +20/+14 and the washed-out +8/+6); a **tilt-shift** on the main camera (a
      RenderGraph pass before the post effects: sharp across the middle, a soft disc blur growing to the top and bottom),
      added to `Settings/PC_Renderer` by the vale build.
- [x] **Step 2 — more detail**: a forest round the inside of the village core's border (81 trees, a third firs; the
      streamed woods fill the band beyond), flowers down both sides of every lane (219 drifts), and shafts of the afternoon
      sun at the forest's edge (`ValeSunbeams`, faded by VillageDaylight). Checked in play at 15:30
      (`Library/CozyQuestIso/storybook-step1-2.jpg`).
- [x] **Step 3 — painted-texture kits** (Quaternius, all CC0, credited in `Imported/Quaternius/README.md`):
      - **Houses**: the four houses put together from the **Medieval Village MegaKit** on its 2 m grid
        (`VillageBuilder.ValeKit.cs`, `Shaders/StorybookKit.shader`: texture, normal map, cut-out vines, the game's light and
        see-through). Roofs from one tile texture recoloured (`_Recolour`): red clay (home), slate grey (west), straw green
        (east), old wood (mill). Window glass copied a hair out for the evening lamplight (Window glow). A kit lantern beside
        each door, lit at night. (The first build drew nothing: the FBX root's ×100 and its z-up turn were dropped by
        `RawKitPiece`; fixed by keeping the root's transform.)
      - **Doors and the cutaway** (Manas: "walking in, the roof should go, not fade; open the door with E"): every house has
        a kit door leaf (`HingedDoor`, {Use} opens and shuts it, shut it blocks the way). `Scripts/HouseCutaway.cs`: while the
        wanderer is inside, the roof, the storey above and the walls facing the camera (worked out from the fixed camera
        direction at build) are hidden at once, with their shadows, so the room is lit; back the moment they step out.
        Ground floors are light boards.
      - **Trees and bushes** from the **Stylized Nature MegaKit** (`VillageBuilder.ValeTrees.cs`): five broadleaves, five
        firs (6.6 / 7.4 m at scale 1), white leaf masks tinted from a few greens, gold and orange, crowns shaded as one
        mass (normals out from the crown, darker inside and under, soft leaf shadows), bark recoloured grey-brown. Still
        ordinary village trees (axe, stump, regrowth, sway, see-through, season colour). Bushes and the drifts' flowers and
        grass are the kit's too.
      - **Props** from the **Fantasy Props MegaKit** (`VillageBuilder.ValeProps.cs`): barrels, crates, farm crates, benches,
        pots outdoors; the market's stall cart; tables, chairs, bookcase, cabinets, chests, crates, workbenches and the bed
        indoors (the bed still sleeps). Fences are the Medieval kit's wooden fence.
      - **Painted detail** on everything still hand-modelled (`StorybookLit.shader` "Painted detail", tiles in
        `Textures/Painted/`): wood grain, stone or a soft brushed mottle by colour on Storybook craft; stone only on the rock
        faces, boulders and the stone bridge (`Storybook stone`); a broad mottle on the ground. The paths' flagstones drawn
        in the kit's own PathRocks texture; the vale's grass greener in broad patches; the lane halos tighter.
      - **River banks**: below the fall the Kenney rock faces (a brown sawtooth along the water) are gone; the banks are the
        ground's grassy slope, with the nature kit's painted boulders (`Rock_Medium_1`–`3`) in the water here and there and
        round the pool. The stone bridge in grey field stone.
      - **White and purple blaze over the home in play** (Manas's screenshot, fixed 2026-10-01): the kit houses' meshes are
        saved over the old procedural houses' assets (`Refill`), whose `Mesh.Clear()` kept the old vertex layout, so a colour
        channel nobody filled held leftover memory (up to 2e38); once Storybook kit read vertex colours (the tree crowns'
        shade) the houses lit to near float max and bloom spread it. `Refill` now clears the layout (`Clear(false)`) and the
        shader reads colours only where `_VertexShade` is on. `Editor/BlazeProbe.cs` (while playing,
        `Library/CozyQuestBlazeProbe.request`) counts NaN, endless and over-bright points in the main camera's raw view, with
        each suspect (lights, kit houses, props, leaves, glow, water, particles) taken out in turn: 388 such points before,
        0 after; the screen checked clean in play.
      - Checked in play (2026-10-01): {Use} opens the home's door, walking in hides its roof and the near walls at once,
        stepping out brings them back, the bed still sleeps ({Use}).
      - [ ] Still to do: the terrace walls (Kenney rock faces, read as brown planks), the well, the greenhouse and the
        market stall's frame are still hand-modelled (painted detail only); the streamed woods outside the vale still use
        the old trees (their chunk meshes are one material without leaf textures).

## Every model to the storybook theme — 2026-10-01

Manas (Thai): "every model should match the new theme: craft tools, build pieces, characters, animals, vegetables, fruit,
the trees not yet changed, all of nature". Asked: characters stay the chibi KayKit ones, polished; animals, vegetables and
fruit are restyled from our own models (no free textured pack matches). Free CC0 packs checked on quaternius.com (Ultimate
Crops, Farm Animal, Ultimate Animated Animals and Survival are flat untextured low poly; Modular Character Outfits Fantasy
and Universal Base Characters are textured but adult-proportioned).

- [x] **The streamed woods** (`VillageBuilder.WildKit.cs`, `Shaders/WildKit.shader`): the chunk kit's eight trees (five
      broadleaves, three firs), its stump, three bushes, three rocks, the woodland floor's mushrooms and fern from the
      Stylized Nature MegaKit. A chunk's flora is one mesh in one material, so the kit's textures are one texture array
      (`World/Nature layers.asset`, BC3, ten 1024 slices, mips that keep the leaves' cut-out coverage) and each point names
      its slice in uv1 (with its lean, its season share and whether it is a leaf); a model with no uv1 draws from the white
      slice by its vertex colours and leans by its uv.x as before (logs, berry bushes, the trees seen from afar, now soft
      lumps in the near trees' colours). Built by the vale build and by the world's chunk kit builder.
      Checked in play: the woods by the vale's east edge in the kit's trees, a wild tree felled in three blows into logs,
      no broken points on screen (BlazeProbe: 0).
- [x] **Kit models in the craft material** (`VillageBuilder.CraftKit.cs`): Storybook lit can draw a point from a slice of
      a texture array (`_KitLayers`, `Materials/Kit layers.asset`: the Medieval Village and Fantasy Props MegaKits'
      textures) named in uv1 (slice, u, v); a model without uv1 is drawn from its vertex colours as before. Kit glass keeps
      the build kit's glass colour so its windows light up of an evening.
- [x] **Furniture**: 34 of the furniture catalogue's pieces are the Fantasy Props MegaKit's (chests, crates, cabinets,
      beds, tables, chairs, benches, shelves, barrels, the anvil, cauldron, pot, vase, banner, stall and cart), turned to
      face as ours do and sized to our model's width; icons baked again (`Library/CozyQuestKitFurniture.request`, also run
      by the catalogue's rebuild). The rest (loom, spinning wheel, stove, fireplace...) keep ours, with painted detail.
- [x] **The hammer's pieces**: ten "storybook" blocks from the Medieval Village MegaKit on the town kit's 3 m lattice
      (plaster, timber and brick walls; three windows; an archway; a door that opens; a wood floor; a fence), beside the
      town kit's and the crafted ones (no block removed: 671 in the catalogue; old saves load). Their pictures from outside.
- [x] **Characters and animals** (chibi KayKit kept, as asked): Storybook textured has a painted mottle (`_Painted`, the
      Painted soft tile in each model's own frame, so it stays on it as it moves) and the vale build turns it on (.22)
      with a warmer rim (.26) on every material in that shader (the wanderer, villagers, townsfolk, animals, monsters). The
      Quaternius animals already come in with smoothed normals (75°); the character importer now leaves the MegaKit
      folders to their own rules.
- [x] **Crops and fruit**: already hand-modelled in the storybook way (veined, graded leaves; rounded produce) and in
      the craft material with its painted detail; looked at close up (`Library/CozyQuestShowcase.request`).
- The hand tools stay in the KayKit adventurers' look on purpose (they are held by the KayKit characters).
- [x] **The last old stone** (`Library/CozyQuestOldLooks.request` lists what in the scene still wears an old look): the
      terrace walls, the upland stream's walls and the home's plinth are painted stone faces (`StoneFaces`: a sheet a little
      out from each run, bulging by a slow noise, leaning back and rounding over at the top, in the nature kit's
      Rocks_Diffuse, 2.4 m to a repeat) in place of Kenney's fluted cliff pieces (they read as brown planks); every boulder
      (the fall's lip and foot, the spring, the river's end, the wall feet, the stairs) and the five rocks to break are the
      kit's `Rock_Medium` rocks. `CliffRun` and `Boulder` keep their callers: what they lay is drawn by `ValeRock`.
- [x] **The terrace walls again** (Manas, with a picture: "looks like something cut and pasted on; not pretty, make it fit
      the scene"): the nature kit's rock texture (its moss dark blobs read as holes on a flat sheet with ruled edges) gave
      way to the Medieval kit's fieldstone in mortar with its normal map (`Kit stone wall`, the west house's ground storey's
      stone, a shade greener), the face nearly flat and leaning back like a dry-stone wall, a course of capstones standing a
      hand out over its top and running back into the bank, and the nature kit's grass growing along its foot and hanging
      over its capstones, with ferns, flowers and rocks at its feet here and there (`KitScatter`, "Wall plants").
      Then (Manas: "looks like paper" where a wall ends) each run is a solid block: its face, the capstones' underside,
      front and top (0.55 m deep, as deep as the wall), its back in the bank, and both ends closed (`StoneFaces`).
- [x] **The terrace field hung over the wall** (Manas, with a picture: "why has it come loose? it looks odd"): the field
      terrace's sown field and its fence (`ValeFieldsNE`, x 3.5–11.5, z 18.75–24.25) ran 2.3 m past the terrace's south-east
      edge, over the stone wall and the lower ground. Moved to x 1–8, z 20.5–26: every corner at least 1.4 m inside the
      edge; its gate still faces the steps up from the lane.
- [x] **Stairs and well**: the four flights between the terraces are the Medieval kit's stone stairs
      (`Stairs_Exterior_Straight`) stretched to each flight (its colliders as before); the well's drum is the kit's uneven
      stone (`KitDrum`), its roof the kit's round-tile roof at about half size, its bucket the props kit's.
- [x] Checked in play (2026-10-01, summer 15:00 and spring 9:00): the square, the houses, the stone walls and stairs, the
      woods and a berry bush; BlazeProbe 0 broken points. Still hand-modelled (painted detail only): the market stall's
      frame, the greenhouse, the street lamps, the signpost, the crops and the hand tools (kept in the KayKit look).
- [x] **Berry bushes** in the woods: the nature kit's bush leaves in each kind's green, the size of its old bush, round its
      own berries, stems and flowers (still picked as before).

## Every house in the vale is walked into — 2026-10-01

Manas (Thai): "I want every house to be walked into."

- [x] **All four houses** (`ValeHouseMesh`: `walkIn` is now always true; `ValeInside` in place of `ValeHomeInside`): a
      doorway in the front wall (no frame post across it any more — the bays fell into the doorway of the west and east
      houses and the mill), floorboards and a ceiling, wall colliders with the door gap, a warm lamp, and on a plinth a floor
      (`RaisedGround` box at the plinth's height) with a ramp up the stone steps to the door. Furniture from the catalogue:
      the home as before (its bed sleeps); the **west house** a kitchen (iron range, prep table, pantry, drying rack, a table
      for two); the **east house** a weaving room (loom, spinning wheel, dye table, wardrobe, sofa); the **watermill** a
      store (chests, crates, a seed chest, a workbench). The houses no longer have a solid box round them.
- [ ] Checking in play: walking in through each door.
- [x] **Each house its own** (Manas: "make each house different"; `ValeHouse.roof/stoneGround/boards/timber/pitch`):
      the home keeps red clay tiles, cream plaster and a dark frame; the **west house** has a blue-grey slate roof (55°)
      over a ground storey of stone (no frame on it) and a timbered upper storey; the **east house** is a one-storey
      cottage under a deep golden thatch (`ThatchSlope`: thick soft courses of straw, a fat rounded ridge) with white walls
      in a light oak frame; the **watermill** is clad in upright boards with dark seams under wooden shingles. `TileSlope`
      takes the tones and the tile size.
- [x] **A smoother picture** (Manas: "smoother, it looks hard"): the highest soft-shadow quality; the grade softened by
      `ValeSoftLook` in the vale build (contrast +20 → +8, saturation +14 → +6, bloom .25 → .32, scatter .8); the edges
      smoothed by rendering at 1.25× and scaling down (`Settings/PC_RPAsset` `m_RenderScale` 1.25) with the camera's SMAA.
      **MSAA 4x was tried and taken back out**: in play it put white blazes on the wanderer's hat, the stall and the cart
      (Manas: "what happened?") — bloom spreading pixels that went bad only with MSAA on (the editor's shots, rendered
      without MSAA, had none). The pixels' source was not found; with MSAA off they are gone — checked in play at 15:30
      (`Library/CozyQuestIso/no-blaze-soft.jpg`).

## The vale tidied: villagers on the ground, things placed clear, the mill wheel in the water, dug gardens — 2026-10-01

Manas (Thai, with three screenshots): "it still looks stiff and some places odd; things are placed oddly, not lined up,
on top of each other; some NPCs walk in the air; the ground looks odd; the farm is oddly flat."

- [x] **Villagers walked in the air**: they (and the animals) stand on the highest collider under them
      (`Solidity.Floor`), and the river's invisible rails are 7 m tall boxes — the woodcutter's stroll cut across the banks
      and walked on top of them. `ValeBlockersOnly` (after `RebindValePlay`) gives every box/capsule blocker of the vale
      (rails, bridge sides, house boxes, the home's walls, the well, props) a `SolidBody`, so feet pass through them
      (366 colliders); what is stood on (the ground, the levels, steps and ramps) is a mesh collider or `RaisedGround` and is
      left alone. The woodcutter's route now follows the lanes and crosses each bridge end to end.
- [x] **The mill wheel stood on the grass** 2–3 m from the stream (the mill was square to the world, the stream runs on
      the slant). The mill is turned square to the picture (yaw -45, `ValeStreamU` sets it beside the stream), the wheel
      stands in the water with its paddles dipping, on an axle from the wall. `ValeHouse.Half` now boxes a house at any
      angle, `ValeHouse.Local` gives points in its own frame, and `ValeUnderHouse` measures a turned house by its walls.
- [x] **Things placed clear of each other** (`Editor/VillageBuilder.ValePlacing.cs`): every catalogue prop, lantern, the
      signpost, the cart and the greenhouse is checked where the plan puts it — not in a house, the river or the pool, on
      steps, across a fence line, across the edge of a level (half on a terrace), by the well, or over something already
      there — and moved to the nearest clear spot within 1.5 m if it is (the build report lists what moved). One lane
      lantern stood on the garden's fence. The garden's gate is now where the lane from the market arrives.
      `Library/CozyQuestValeAudit.request` lists overlapping things, things in the river, floating or sunk ones.
- [x] **The dug gardens** (the south-east garden and the far bank's beds, both open for the hoe): ridges and furrows a metre
      apart in the ground itself (`ValeHeight`, every other half-metre row 7 cm down) in dark soil, the furrows darker.
- [x] **The ground**: the earth halo round the lanes is narrower and softer (it glowed orange a metre and more round every
      lane); ferns and the odd Kenney rock at the foot of the rock faces break their long lines; the river's and pool's rock
      faces stand half a metre into the water and over a metre deep (the ground's diagonal grid showed as dark teeth in
      front of them).
- [x] **Checked in play** (10:00–10:30): the woodcutter walked the lane, over the stone bridge on its deck and on along
      the far bank, feet on the ground throughout (`Library/CozyQuestIso/tidy-*.jpg`); the rock faces read as rock along
      the river and the terraces; the garden furrowed; seven props moved off bad spots at build (a lantern off the garden
      fence; a basket and a crock off other things; the home's rain barrel off its level's edge; the wheelbarrow, the
      greenhouse and the potting table off fence lines). The placement audit's remaining notes are parts of one thing (the
      stall's board and packets, the signpost's board, apples in their trees).
- [x] **Even paving** (Manas, with a close-up: "why not make them even?"): the square and the lanes are now one kind of
      MegaKit stone (`RockPath_Square_Wide`), one size, laid square and edge to edge — a 2 m grid on the square, slabs the
      lane's width end to end down each lane — pressed to 0.4 of their height so their tops lie nearly level; no round
      clusters, random turns or strays at the edges any more.
- [x] **The footbridge landed on a fence** (Manas: "it is on top of the bridge"): the far bank's fenced beds took in the
      greenhouse and their corner met the footbridge's south end, with the lane squeezed past the greenhouse's corner. The
      beds now lie south-west of the greenhouse (`ValeBedsSW` = -21, -32.5, 6.5 × 4.5), and the placement check keeps
      everything off a bridge or where one lands and a building (the greenhouse) off the lanes, moving it further if it
      must (up to 1.5 m plus half its size).
- [ ] **Next**: the mill wheel stands along the stream, so this camera sees it edge-on (it reads as a ladder); a face-on
      wheel would need a mill race across the picture. The gardens are furrowed ground, not yet planted.

## The vale's stone and water from free kits, and the roofs' black bands — 2026-10-01

Manas (Thai): "fix the roofs, they are still odd — black"; then "use https://github.com/MatrixRex/Uber-Stylized-Water for
the water, and change the stones along the sides — little stones set in a row look silly; change everything made like
that; look at Kenney Nature Kit, Quaternius Ultimate Stylized Nature, Quaternius Stylized Nature MegaKit — whichever
fits, free and legal". (Asked: the paving too — yes, MegaKit flagstones.)

- [x] **The roofs' black bands were not shadows** (`Library/CozyQuestRoofTest.request` → `Library/CozyQuestShots/roof-*.png`
      renders the east house as it is, without the sun's shadows and with the sun from the far side: the bands stayed in
      all three). `TownModels` bends a house with `Handmade.Bend`, which sags a roof by up to 0.24 m in waves a few metres
      long; the tiles (many points) followed it, but the dark sheet under them was one 10 m box bent only at its corners,
      so it stood up through the tiles in tile-stepped bands. The same sag pushed the straight wall-top beams and wall tops
      up through the eaves. Fixed twice over: `TileSlope` lays the sheet in cells of about a tile, and the vale's houses are
      no longer bent (`models.bend = false`; they are made by hand already, every tile a little askew). Checked in the
      roof shots. (Reproduced first outside Unity by decoding `Meshes/East house.asset` and bending it in Python.)
- [x] **Water: Uber Stylized Water** (MatrixRex, MIT, v1.1.2) in `Imported/UberStylizedWater` (README: source, licence,
      what was copied): the river, the upland stream and the pool, from its Tropical template
      (`Materials/Vale river water (Uber).mat`, made by `ValeUberWater`; planar reflection off, colours a little towards
      teal). Its generated shader is patched for the orthographic camera (`Documentation/Tools/patch_uber_water.py`: the
      point behind the water from the depth texture with the inverse view-projection; the surface's eye depth from the
      view-space position) — without it the depth colour, shoreline foam and refraction are wrong. The waterfall keeps
      Unity's falls water (Uber is for flat water). The river now starts at the pool's rim so the two never overlap.
- [x] **No more rows of little stones** (`Editor/VillageBuilder.ValeStone.cs`):
      terrace walls, the river's channel and the pool's rim are **Kenney Nature Kit cliff pieces** (CC0; `cliff_large_rock`
      below, `cliff_top_rock` with its lip of grass on top, `CliffRun` stands them side by side along any line, a little
      turned and set in and out), in a cool grey stone; the rows of river stones at the waterline are gone; the rocks at the
      fall, the spring, the river's end and beside the stairs are **Kenney rocks** (`rock_large*`, `rock_tall*`,
      `rock_small*`); the square and lanes are **Quaternius Stylized Nature MegaKit flagstones** (CC0, free Standard
      version; `RockPath_*` clusters coloured from the kit's own painted texture) — 108 clusters in place of 1,693 setts;
      the house plinths and chimneys, the well's drum, the greenhouse's footing and the stone bridge's walls, parapets and
      deck are plain dressed stone (broad slabs, solid walls) in place of stone courses. Credits in
      `Imported/Kenney/README.md` and `Imported/Quaternius/README.md`; import rules for the MegaKit in
      `Editor/MegaKitImport.cs`. Considered and not used: Quaternius Ultimate Stylized Nature (its Google Drive download was
      over quota that day) and the MegaKit's three big rocks (the walls needed wall pieces, which only Kenney has).
- [x] **Checked in play** at 9:30 and 15:30 (`Library/CozyQuestIso/stone-water-*.jpg`): roofs whole and lit, turquoise
      water with foam lines along the rock, flagstone paths, plain stone well and bridge.
- [x] **Rock colour and placement** after the play check: the stone is a slate grey (`ValeRockLook`; a warm or mid grey
      read as pale yellow under the golden 15:30 sun) with Kenney's overhanging grass in the meadow's light greens (its
      darkest read as dark teeth along the river). The terrace faces stand **half a metre out** from each level's edge and
      0.85 m deep (`BuildValeWalls`): the ground's half-metre grid runs across the (diagonal) edges and slopes the grass down
      up to 0.7 m beyond them, which buried a face set at the edge — the terrace showed a band of grass, not rock. The
      river's faces are unchanged (the channel's own slope sits behind them).
- [ ] **Next**: the editor shots (`VillageShots`) show the Uber water but Unity's falls water flat (no depth there); the
      flagstone clusters are many stones each, so from far off the lanes still read as cobbles — larger clusters or fewer
      stones if Manas wants calmer lanes; the rock faces are plain where the sun is strong.

## The vale's water: Unity's stream water (free, Unity Companion License) — 2026-10-01

Manas (Thai): "the water still looks odd — go and find something free to use, legally licensed."

- [x] **Unity's own stream water**, from the Shader Graph package's *Production Ready* sample (already in this project's
      package cache; Unity Companion License, which covers use and change in a Unity project), copied to
      `Assets/CozyQuest/Imported/UnityWater/` with its sub-graphs and textures (`README.md` there: source, licence, changes).
      Flowing ripple normals, refraction of the bed, colour that deepens with depth, foam where water meets stone, soft edges;
      the falls version foams where steep. Considered and not used: MIT stylized-water repositories on GitHub (more work to
      fit URP 17 and this camera) and CC0 water textures (would still need our own shader).
- [x] **Patched for this game** (`Documentation/Tools/patch_unity_water.py` redoes it from the package): depth from the
      view-space position, because the sample's raw screen `w` is 1 under the orthographic camera (no depth colour or foam
      otherwise); ripples along UV1 so ribbons that bend flow along the river (the sample flows along object Z only); foam
      band depth/3 (was /8). Shaders `CozyQuest/Unity water/WaterStream` and `.../WaterStreamFalls`.
- [x] **The river rebuilt for it** (`VillageBuilder.ValeRiver.cs`, `ValeWater` makes `Materials/Vale river water.mat` and
      `Vale waterfall.mat`): ribbons reach in under the walls; uv0 across 0–1 and the end fade (in at the spring and the pool's
      rim, out at the rock heap), uv1 metres; the pool a disc drifting to its outlet, no longer under the river's start; the
      fall a single-sided curtain arcing off the lip and dropping into the pool, faded in and out by vertex red, with
      normals that face out. The bed (`ValeHeight`) shelves from 0.3 m at the walls to 0.85 m mid-stream and the pool is a
      1.1 m bowl, in warm gravel (`ValeGroundTone`), so the water has depth to colour.
- [x] **Checked in play** (rebuilt with `Library/CozyQuestVale.request`: PASS, no shader errors): turquoise water, lighter
      in the shallows and along the banks, darker in the pool's bowl; the fall a pale foaming curtain into the pool; the
      walls, bridge and rocks shadow it. Screenshots `Library/CozyQuestIso/water-after-river.jpg`, `-bridge.jpg`,
      `-falls.jpg`. Drinking, fishing and the rails are unchanged.
- [ ] **The editor review shots** (`VillageShots`, `vale-*.png`) draw this water flat dark teal: their off-screen render has
      no scene depth for it, so the depth colour sits at its deepest. Judge water in play, or make the shot camera
      produce the depth texture.
- [ ] **Next (water)**: no splash or foam ring at the fall's foot yet; the foam along the walls and the ripples are faint
      at play zoom (the foam band is a constant in the graphs — `patch_unity_water.py` sets it — the ripple scale and
      speed are on the materials). If a more cartoon look is wanted, a CC0 toon water
      (https://github.com/darkstornmetu/ToonWaterShader_URP) is the next candidate; it would need the same
      orthographic-depth fix.

## The vale village: a new start map like the concept picture, and an isometric camera — 2026-10-01

Manas (Thai, with his concept picture of a cozy fantasy village seen from high up): a new map, view, village and terrain
like the picture, the size of the picture (not 512 m), its houses buildable with the hammer too (chosen: replace the old
map; the hammer builds the same houses). Then: "set the camera to an isometric cozy fantasy village, like the picture".

- [x] **`CozyQuest → Build the vale village (new map)`** (`Library/CozyQuestVale.request`, result and report in
      `Library/CozyQuestVale.result` / `.txt`; files `Editor/VillageBuilder.Vale.cs` (plan, levels, walls, steps),
      `.ValeRiver.cs` (spring, fall, pool, channel, bridges, rails, drinking and fishing), `.ValeHouses.cs` (the houses),
      `.ValeDressing.cs` (square, lanes, market, gardens, props, trees, re-hooking play); `Scripts/VillageSpin.cs` (the mill wheel)).
      The plan is written in picture space (u right, v up the screen, the well at 0,0) and turned by the camera's yaw
      (`ValeYaw`), so the village reads from the camera as the picture does; houses stay square to the world (the lattice).
- [x] **What is built**: an 84 × 80 m world (the meadow box and the streamed area resized; the chunks grow woods only in the band
      round the village core, which is marked hand-made); a 3.1 m upland (spring, watermill with a turning wheel), a 1.4 m west
      terrace (the west house), a 1.6 m field terrace (sown, fenced), the home's 0.8 m plinth, all in dry-stone walls with stone
      steps; the river from the spring over a 3.8 m fall into a pool, down a stone-walled channel, under a stone arch bridge and a
      wooden footbridge; a round cobbled square with a roofed well, cobbled lanes; three two-storey timber-framed houses (stone
      plinths, jettied upper storeys, windows with shutters and flower boxes, tiled porch roofs, steep roofs laid tile by tile,
      dormers, smoking chimneys, vines, an awning) and the watermill; the seed stall with its order board, a covered cart,
      a fenced garden (open for the hoe), fenced beds on the far bank, a greenhouse, 33 trees with an apple orchard, bushes,
      flowers and grass in ~150 drifts, 4 breakable rocks, 12 lanterns, bunting, 27 catalogue props.
- [x] **Play re-hooked**: the home is walked into and its bed sleeps (CottageBed); the well fills the can; the stall sells seeds;
      25 drinking places along the banks; fishing in the river and the pool; the farm's protected ground and the hammer's
      keep-clear cover lanes, houses, river, steps and props; footstep surfaces; spawn by the well; villagers (one strolls to the
      far bank, one stands at the stall, one sits on a bench) and animals moved in; the explore quest's places moved to the home,
      the garden and the mill; every lamp brightens after dark; the solid pass run (775 boxes).
- [x] **The isometric camera** (`ValeYaw = -45`, `ValePitch = 40`, `ValeZoom = 14` in `VillageBuilder.Vale.cs`; `DioramaOffset` and
      `IsoZoom` follow them): orthographic, the classic diagonal (looking north-west), 40° down so the house fronts read as in the
      picture, 14 m half-height (the whole square and the houses round it), wheel 6.5–24 m, the hammer 17–34 m. Checked in play
      through the bridge (`camera`: orthographic, pitch 40, bearing -45, zoom 14) — `Library/CozyQuestIso/vale-camera-play.jpg`.
- [x] **The sun kept on the camera's side all day** (`VillageDaylight.bearing`, set to `ValeSunBearing` = 340 by the pass; it
      turns 13° an hour): in the east at 9:00, the south-south-east at 15:00, the south-south-west at 18:00, the camera standing
      to the south-east. Was 250, which suited 15:00 but put the morning sun (the game starts at 9:00) in the north behind the
      houses: the front roofs caught it edge-on and each dormer threw a long, tile-stepped dark shadow down them (Manas: "the
      roof shadows still look odd"). (200, the first try, darkened the camera-facing roofs at every hour.)
- Review shots: `Library/CozyQuestValeShots.request` → `Library/CozyQuestShots/vale-*.png` (whole, play, square, each house, falls,
  bridge, market, far bank, close).
- [ ] **Next (look)**: (the dark notches on the roofs under the dormers were the morning sun's dormer shadows — see the sun
      above); (the fall is now a foaming curtain — see the water
      section above); the upland's long straight wall is plain; the houses are heavy (274k points for four: thin the tiles); the play grade is
      a little washed out at 15:30; only 2 of 6 orchard trees found room; the west terrace's steps read as planks.
- [ ] **Next (play)**: the hammer's plans of these houses (the block versions, `forBlock` in `ValeHouseMesh`, are ready but not
      yet in the catalogue); a play check for the new map (the full suite still expects the old village).

## The map cleared, and the 512 m world taken away — 2026-10-01

Manas (Thai, after asking for a new village like his concept picture): "delete the whole map, clear it, and take the 512
thing out first". Context: the night before, every uncommitted change (Codex's "reference village" and the start of
Claude's) was discarded from the working tree at 23:14, so this starts from commit f817a1d.

- [x] **`CozyQuest → Clear the map (empty ground)`** (`Editor/VillageBuilder.ClearMap.cs`; `Library/CozyQuestClearMap.request`, with
      `dry` as its text only reporting, to `Library/CozyQuestClearMap.txt`). It takes away every group the map was drawn with —
      20 of them: the cottage, the kitchen garden, the forest and meadow dressing, the pond, the lanes, the village details
      (the well, the market stall and order board), the mine, the homestead (brook, workshop, highland), the golden-hour dressing,
      the meadow rocks, the village life props, the drinking places, the environment's marks, Willowmere town with its
      townsfolk, and the 1,275 leftover solid boxes — and keeps what plays (the wanderer, the HUD, the farm, the build world,
      the clock, the weather, wildlife, the map camera, ground items, villagers and animals, the streamed-world system).
- [x] **The world is 64 × 64 m** (was 512 × 512): the meadow box is the only ground (plain grass in the meadow's tones, top at
      y 0), marked hand-made so the chunks grow nothing on it; the streamed ground is off; 3 × 3 chunks of 32 m; the world's
      walls stand at its edges (a run east stops at x 31.7). The farm's protected ground, the hammer's keep-clear areas, the
      footsteps' surfaces, the sunbeams and dead map pins were let go. The wanderer starts at (0, 0).
- [x] **Checked in play**: no errors in the Console from the clear or in Play; walking, running, the sickle and the hoe work on
      the new ground.
- Gone until the new village brings them back: the bed (sleep; fainting still wakes you in place), the well (can refill),
      the seed stall and market orders, water to drink and fish in, trees and rocks to gather. The explore quest's three
      landmarks (cottage, garden, mine) still point at their old spots.
- Backup of the scene before the clear: `Assets/Scenes/Backups/SampleScene (before clearing the map).unity`.
- The full play check expects the old village (cottage, garden, pond, town…) and will fail until it is rewritten for the
  new map.

## The isometric village look: high orthographic camera, warm light, soft trees, a lived-in village — 2026-09-30

Manas (Thai; a full brief with a reference picture of a warm, dense fantasy village seen from high above — mood and
quality only, nothing copied): make the whole game a warm, detailed stylised 3D fantasy village in one world; a **high
isometric orthographic camera** (50–60° down) that shows houses, the market, the fields, the brook and the paths at once,
follows softly and zooms (far enough out for building); warm afternoon light, soft shadows, occlusion, a warm grade and
haze; nothing boxy; roofs and trees thinning out over the wanderer; every tree and rock a resource; grass, bushes and
trees swaying; the start a real part of the village; detailed tiled roofs for what the player builds too. Keep the
character, tools, animation, inventory, farming and gameplay; compile clean; play-test; before/after pictures.

Handoff: **`Documentation/ART_DIRECTION.md` → "The isometric village look (2026-09-30)"**; `AGENTS.md` → Performance (the
camera), "Seeing a change from outside Unity" (the new requests) and "Playing the game through MCP" (`camera`).

- [x] **Camera** (`Scripts/VillageCamera.cs`): orthographic, 52° down, the old bearing (the keys walk the same way), 45 m back,
      half-height 13 m in play; mouse wheel 6.5–24 m (not over the interface or with a window open); the hammer draws it back
      to 17 m and lets it out to 34 m, and gives the old zoom back when put away. Near 1 m, far 160 m. Checks: zoom limits,
      the hammer's pull-back, orthographic 52° (`VillagePlayCheck.cs`). Bridge/MCP: `camera` (read or set the zoom).
- [x] **Light and grade** (`ConfigureVillageLighting`, `ConfigureStorybookPostProcessing`, `VillageDaylight` golden a little
      warmer): warmer sky fill; warm haze only far up a wide view; exposure 0, contrast 20, saturation 14, white balance +5,
      split tone, **Color Curves** calming lime/yellow-green to olive, bloom .25, vignette .22; SSAO .95 / .45 m; sunbeams .1.
      **Depth of field is switched off**: URP's reads depth as a perspective camera's and blurred the whole orthographic view
      in play (found by bisecting in the running game).
- [x] **Fog fixed for the orthographic camera** (`Shaders/CozyWorld.hlsl` `CozyFog`): every custom shader (Storybook lit and
      textured, Wild foliage, Meadow and foliage, Brook and Pond water) now measures fog along the view from the near plane,
      as URP's own lit shaders do; the clip-space shortcut laid a milky veil over everything in play (worst at dusk).
- [x] **See-through** (`CozySeeThrough`, measured along the view for an orthographic camera; 2.1 m wide): trees as before and
      now **Storybook craft** — roofs, walls, fences and props between the camera and the wanderer dither away (checked in
      play behind the cottage). Low things beside them and the raised tool never thin.
- [x] **Wind** (`CozySway`, uv.x of each model = how far it leans; `_Wind` on Wild foliage, Orchard foliage, Wild grass,
      Storybook foliage): streamed trees, bushes, flowers, tall grass and grass tiles, and the village's bushes, grass and
      flowers lean in slow swells with a flutter; shadow and depth passes lean too.
- [x] **Soft trees** (`VillageBuilder.KenneyNature.cs`: `NatureLook.puff`, `Clumps`, `soft`, `clearUnder`): broadleaf, birch
      and willow crowns everywhere (streamed, village, town) are soft round clumps over the Kenney crown's own faces; bushes
      too; firs and rocks soft-shaded; far trees keep Kenney's flat faces. No tree clump hangs below 2.25 m above its foot,
      so trees block no more than before. The Kenney pass still reports play unchanged (1,064 lines, identical).
- [x] **Ground**: the wild's sun-dried and bare-earth patches softened (`WorldChunk.Tone`, only past the meadow), so the start's
      edge shows no seam from above.
- [x] **Tiled roofs for the hammer** (`VillageBuilder.KenneyKit.cs` `KitRoofTiles`): every town-kit roof piece (clay or slate)
      has real tile courses on its sloped planes over a darkened sheet, laid after its cells are measured. Build kit rebuilt:
      282 designs, 645 blocks, 16 plans (the same counts).
- [x] **Village life** (`VillageBuilder.VillageLife.cs`, `Library/CozyQuestLife.request`): a market corner (crates, barrels,
      baskets, flower cart, supply cart, crock), bunting over the lane on a pole, the cottage's rain barrel, woodpile, firewood
      rack and planter, a trough by the well, planters, a lantern and a stone seat where the lane meets the town, bushes,
      grass, flowers, 2 choppable trees and 2 breakable rocks along the highland's straight cliffs, flower drifts round the pond
      and the east meadow's edges (its middle left open for building): ~120 things in 6 clusters (one renderer each), every spot
      checked; solid; footprints kept from the hoe and hammer. Left out where they did not fit: a wheelbarrow and a basket by
      the garden, and two edge bushes.
- [x] **Town square**: warm cobbles in rings round the fountain with a darker band; a tiered eight-sided fountain (kept inside
      its collider); bunting between its corner lamps.
- [x] **Town paths repaired** (found by the rebuild; `Library/CozyQuestWays.request` names what blocks): the crafted market
      awnings walled the square's east side and garden fences and the dock's rail cut three more links, splitting the townsfolk's
      paths into five pieces. Now: `ClearTownWays` makes a **detour** round anything across a link (`Detour`), two short paths run
      **between the market stalls**, stalls 2 and 3 stand a body's width further apart (`MarketStallZ`), the dock path goes round
      the rail's end. Result: one piece, 191 nodes, nothing cut off.
- [x] **{Use} next to busy spots** (`PlayerInteractor`): its list of nearby colliders held 16, and beside the market stalls'
      many solid boxes the baker was crowded out; now 96. Same rule (nearest usable within 2 m).
- [x] **Checks**: both assemblies compile (outside Unity, zero errors; no shader errors in Unity). Town check: **PASS**. Play test
      through the bridge: walk, run, sickle, hoe (tilled), seeds (sown), axe (tree down in 3, 3 logs), pickaxe (3 stones, gathered
      into the bag), hammer (build view 17 m, plank floor built), zoom 7–24 m, see-through behind the cottage, afternoon and dusk.
      Full suite: **SUITE_RESULT**.
- Pictures: before `Library/CozyQuestIso/before-*.jpg` (perspective), after `Library/CozyQuestIso/after-*.jpg` (in play) and
  `Library/CozyQuestIso/compare-*.jpg` (side by side); editor renders `Library/CozyQuestShots/iso-*.png`.
- Bridge (testing only): `render` switches fog, a post effect (and one of its values) or named renderers in the running game —
  how the veil and blur were found; changes to a volume profile last in the editor, so switch back.
- [ ] Next: the town houses' side walls are still plain plaster (the facades face the streets); the hedges in some town
      gardens read as green boxes from above; the grass reads a little lime-yellow in full afternoon sun (the curves at .21–.27);
      the wild past the village is still open meadow at the start's edge (denser woods there would change the chunk layouts:
      bump `WorldStreamer.LayoutVersion`).

## Kenney nature over the whole map: the map's trees, bushes, rocks, grass, flowers and woodland floor — 2026-09-30

Manas (Thai; a full brief): restyle only the **visual environment of the current map** with the Kenney assets — no new
map, no change of size, gameplay, camera, farming, building, player controller or the places of anything that matters;
paths kept (edges dressed only); stylised low poly, never realistic; the whole map; mind the performance; tell which
Kenney models replace what, back the scene up first, verify the systems, play test and read the console.

- [x] **Step 1–2, what was there and what replaces what.** Only the Fantasy Town Kit (trees, rocks, hedges) and Kenney's
      sounds were in the project; they have no grass, flowers, bushes, logs, stumps or mushrooms. So Kenney's **Nature
      Kit 2.1** (CC0, checked on its page and in its `License.txt`) was imported: 44 models, `Imported/Kenney/NatureKit/`,
      credited in `Imported/Kenney/README.md`. Mapping: trees — Nature Kit `tree_oak`, `tree_default`, `tree_detailed`,
      `tree_fat` (birches `tree_thin`, `tree_detailed`) and the Town Kit's `tree`, `tree-high`, `tree-crooked` (firs) and
      `tree-high-round`; bushes — Kenney tree crowns set on the ground; rocks — `rock_largeA`–`F`; pebbles — `stone_small*`,
      `rock_smallA`; tall grass — `grass`, `grass_large`, `grass_leafs`; flowers — the nine `flower_*`; woodland floor —
      `log`, `stump_old`, `stump_round`, `stump_roundDetailed`, `mushroom_redGroup`, `mushroom_tanGroup`,
      `plant_bushSmall`. Ground and water: Kenney has no terrain or water material for a continuous map, so the ground
      keeps its mesh and material (with soft bare-earth patches and a worn verge along paths, buildings and fields
      added outside the village) and the pond and brook, already dressed with reeds, lilies and stones, are unchanged.
- [x] **Step 3, backup:** `Assets/Scenes/Backups/SampleScene (before Kenney nature).unity`.
- [x] **Step 4, the whole map** (`Editor/VillageBuilder.KenneyNature.cs`, `CozyQuest → Kenney nature (whole map)`,
      `Library/CozyQuestNature.request`): every face recoloured into our palette by its material name (leaves, grass,
      bark, cut wood, stone, dirt, flower colour), flat facets, colours in linear space. Streamed world (all 64 chunks):
      the chunk kit's 8 trees, stump, 3 bushes, 4 flower patches, 3 tufts, 2 pebble clusters, 3 rocks — the same count
      of each, so every chunk grows them in the same places — and a new **woodland floor** (`ChunkKit.details`,
      `ChunkLayout.details`, own seed, dense in deep woods → medium at their edges → sparse in the open → none in towns,
      no colliders). Village: 44 trees (Kenney crowns on faceted six-sided trunks; colliders, sway, felling and stumps
      kept), 24 bushes, 72 grass patches, 66 wildflower clusters, 5 meadow rocks. Town: 37 garden trees, birches and
      shrubs (`TownGreenery`, also used on every town rebuild). 5,473 faces in the whole kit; still three renderers a near
      chunk and one for the far map. Later rebuild passes keep the Kenney look (`BuildChunkKit`, `DressVillageTrees`,
      `Build`, `RebuildEnvironment`).
- [x] **Step 5, nothing about play changed:** the pass snapshots the camera (place, angle, lens, follow), the wanderer,
      their controller, tool belt and build tool, the farm and every plot, the building world, every collider in the
      scene, the map's bounds, chunks and areas, and where every plant of every chunk grows — **1,056 lines, identical
      before and after** (`Library/CozyQuestNature.txt`). Lighting was not changed.
- [ ] **Step 6, the full play-mode suite:** the first run went to **397 PASS** and stopped on "The woods mix
      broadleaves, firs, birches and willows", which read the kind from the old crown mesh names; fixed
      (`VillagePlayCheck.Starter.cs` reads "Kenney crown Pine 1" too). The rerun stopped at check 25, "S moves correctly at
      walking speed": the parallel village-arrival work (below, uncommitted) put a cottage and props at the check's start
      point (3, −16). Rerun the suite once that work settles. Console: `Townsfolk.cs:183` ArgumentOutOfRange (walking with
      `leg` past the end of `route`) repeats every frame in play since the town was rebuilt for the village arrival; it is
      not from this pass (which touches no townsfolk, paths or colliders).
- New checks (`VillagePlayCheck.cs`): every kit model and every village crown is Kenney's; the woodland floor is
  denser in deep woods than at their edges, and there than in the open; nothing of it grows where the rules forbid.
- Review shots: `Library/CozyQuestNatureShots.request` → `Library/CozyQuestShots/nature-*.png`.
- Docs: `Documentation/ART_DIRECTION.md` ("Kenney nature over the whole map"), `Documentation/WORLD_STREAMING.md`,
  `AGENTS.md`, `Imported/Kenney/README.md`.
- Asked afterwards (Manas: "why are the roofs doubled — take the plain one off"): every town house had two roofs, the
  kit's plain one standing over the hand-laid tile roof of the town-detail pass. `KitLotPieces(…, tiledRoof: true)` now
  leaves the kit's roof pieces out of the town's houses (chimneys kept), and `TownTiledRoof` closes both gable ends in
  the walls' colour. Town rebuilt (`CozyQuestTown.request`: 27 buildings, 26 chimneys, 25 townsfolk).

## Willowmere village arrival — 2026-09-30

**Why this pass exists:** The player started beside a finished homestead but reached the town through an empty gap and
an oversized first row of buildings. It read as a staged town set, not as one continuous village where people live.

- [x] Added a narrow, lightly flagged **Village threshold** lane from the starter village into Willowmere's north street.
- [x] Added two small, inward-facing arrival cottages at the threshold. Their gardens are made by the existing garden
      generator, so fences, paths, shrubs and domestic details remain varied each time the town is rebuilt.
- [x] Rescaled the first four north-street houses to one storey and a one-by-two town-kit footprint. The inn, hall and
      other landmark buildings remain larger deeper in the town, where that scale has a purpose.
- [x] Added a bench, rain barrel, harvest basket, woodpile, flower beds, lantern and planted edge to make the threshold
      look inhabited. The two trees and two shrubs use the imported **Kenney Nature Kit** meshes through `TownGreenery`;
      the pack is documented as CC0 in `Assets/CozyQuest/Imported/Kenney/README.md`.
- [x] Rebuilt `SampleScene` using `CozyQuestTown.request`: **25 buildings, 24 smoking chimneys, 234 props in 11
      clusters, 16 lamps, 171 path nodes, 115 townsfolk places and 25 townsfolk**.

**Verification:** `Documentation/Tools/compile_outside_unity.py` reports zero errors in both runtime and editor
assemblies (2026-09-30). The Unity town generator completed successfully. The existing Unity Console still shows one
separate warning, `The referenced script (Unknown) on this Behaviour is missing!`; it is not a compiler error and was
already present before this art pass, but it should be located and removed in a dedicated cleanup pass.

## The whole-map environment: the map found in the scene, covered by chunks, grown by rules — 2026-09-30

Manas (Thai; a full brief): the environment scatters only part of the map. Cover the **whole map**, found **from the
scene** (terrains, ground meshes, tile/grid systems), never with fixed bounds, a radius from the player or the origin,
or constant areas; if the map grows to 1000 × 1000 it must be covered without touching code. Rules by land (forest,
village, farm, path, building, water), chunks of a size set in the Inspector covering the bounds with nothing left out,
Refresh World Bounds that adds new ground without undoing the old, Inspector buttons (Scan Whole Map, Generate Whole Map,
Refresh World Bounds, Regenerate Selected Chunk, Regenerate Whole Map, Clear Generated Environment), debug gizmos. Report
the causes first, then fix, then show the bounds, chunks, chunk size and area covered, and confirm from the scene that no
ground lies outside.

Handoff: **`Documentation/WORLD_STREAMING.md` → "The whole-map environment"**; `AGENTS.md` → "The world past the village".

- **Causes found**: the map was hard-coded in `WorldGrid` (8 × 8 chunks of 64 m round the origin, consts); nothing read
  the scene's ground (there is no Unity Terrain; the ground past the village is laid by the chunks at run time); only the
  3 × 3 chunks round the wanderer were grown, the 5 × 5 ring drawn and the rest nothing, and nothing at all in the
  editor; the village meadow was a fixed 24 m square (`ChunkLayout.VillageHalf`) and the town a fixed rectangle
  (`ChunkLayout.Towns`) left out wholesale; the town's grass and flowers (`TownWildEdges`) were scattered only inside
  that rectangle; the woods thinned by distance from the origin; the chunk size could not be set.
- [x] **`EnvironmentSystem`** (`Scripts/World/`, on the `Streamed world`): scans the scene — every Unity terrain, every
      ground mesh marked `EnvironmentGround`, the streamed area set in its Inspector — for the world bounds, and covers
      them with chunks of `chunkSize` (Inspector, a multiple of 8) via `WorldGrid.Configure`; the world's edges are the
      scanned bounds. Scans as it wakes (editor) and at the start of play, so new ground is found on its own.
- [x] **Rules by land** (`EnvironmentArea` marks, `EnvironmentRules`, `ChunkLayout.Grow`): settlement (few trees, more
      flowers), hand-made (left as it is), path, building, farm, water, clear (nothing on them; tall grass, weeds,
      flowers and pebbles gathered along path edges, wall feet and field margins); wild woods and meadow open out round
      any settlement and close in at the world's edge; everything at the height of the ground under it (streamed ground,
      terrain height, or a raycast onto marked ground). The streamed ground, floor and grass tiles leave holes where the
      scene brings its own ground; grass blades are cut on every path, building, field and water area.
- [x] **Marked by the builders**: the village meadow (ground of its own, a settlement under the same rules as the town), what the village has past its
      meadow (hand-made), the town (a settlement over its plan's extent; streets, square and garden paths; each
      building, field, prop cluster, the fountain). `TownWildEdges`, `ChunkLayout.Towns`/`InTown`/`VillageHalf`,
      `WorldStreamer.keepOut`/`paved` are gone.
- [x] **In play**: the whole map drawn from afar (`WorldStreamer.drawWholeMap`; `farReach` when off); `nearReach` chunks
      loaded whole with colliders; the edge walls rebuilt from the scanned edges; layouts regrown whenever the map or its
      rules change. `LayoutVersion` is 2 (plus the chunk size): older saves' felled trees are let go.
- [x] **Editor**: the six buttons and a report in the Inspector (`Editor/EnvironmentSystemEditor.cs`); Generate Whole
      Map previews every chunk in the Scene view (never saved, gone in play); Refresh World Bounds previews only the chunks
      the map grew by and the old ones whose growth changed; gizmos for the world bounds, chunks, ground found and areas by
      kind. `Library/CozyQuestEnvironmentInstall.request`, `…Scan.request`, `…Grow.request`.
- [x] **Found in the scene now**: world bounds x −288…224, z −288…224 (**512 × 512 m**, the world as it was), **8 × 8 = 64
      chunks of 64 m**, covering **262,144 m²** = the whole map; 2 pieces of ground (the streamed ground, the village
      meadow), **both inside**; areas: 183 path, 144 clear, 31 hand-made, 28 building, 2 farm, 1 water, 1 settlement.
      Grown over the whole map: 1,725 trees, 1,019 bushes, 243 rocks, 878 berry bushes, 14,788 flower patches, 15,047
      tufts, 1,612 pebbles, 4,060 grass tiles; no chunk empty; **nothing on a path, building, field, water or hand-made
      place**. In the town: 2 trees a hectare against 69 in the wild.
- [x] **Growing the map** (`GrowTest`, `Library/CozyQuestEnvironmentGrow.request`, **PASS**; nothing kept): the
      streamed ground widened to 1000 × 1000 m → 17 × 17 = 289 chunks, all ground covered, Refresh rebuilt 253 (the new
      and the old edge chunks whose woods changed); put back → 8 × 8 again (28 rebuilt); a Unity terrain added past the
      east edge (x 264…464, z −100…100, 2 m up) → bounds 752 × 512 m, 12 × 8 = 96 chunks, all covered, 40 rebuilt,
      **5,130 trees, bushes, flowers and tufts grown on it, every one at its height**; taken away → 64 chunks (8 rebuilt).
- [x] **Checks**: the map found and covered with none left out; every chunk of the whole map grown by its rules (none
      astray, grass along edges, few trees in town); the whole map drawn from afar; in the town nothing on its streets,
      buildings, fields or props and grass and flowers along them. Full Unity play-mode run: **630 checks, RESULT: PASS**
      (622 renderers of 900, 263 shadow casters of 550).

### World nature contract — 2026-09-30

Manas noticed that the home meadow, the village and the streamed world could look as if they were made by separate
rules. They are now deliberately one system: a settlement is still a settlement wherever the player stands, while a
path, house, field, water or placed prop is the narrow exception that prevents growth.

- [x] **No starter-meadow exception**: `InstallEnvironment` now marks the starter meadow as `Settlement`, not
      `Handmade`. It keeps its authored ground, but uses the same environmental decisions as Willowmere town; this avoids
      treating the first clearing as a separate square of world.
- [x] **Trees are resources, not baked decoration**: town trees are individual Kenney-style trees with their trunk
      collider, `ChoppableTree`, persistent world id, falling trunk, leaf burst, regrowth/save behaviour and the same
      camera-fade material as streamed trees. The town builder enforces this again on every rebuild.
- [x] **Village rocks are resources too**: the former combined decorative meadow boulder mesh has been split into five
      `BreakableRock` objects, each with collision, persistent id and rock-chip particle effect. Streamed rocks retain
      the same rule.
- [x] **Explicit contract pass**: `CozyQuest → Enforce world nature rules` rebuilds old town decoration into these
      resource objects, gives every authored tree the foliage/bark fade material, and re-scans the environment. It is
      also invoked by the town builder, so a future town refresh cannot quietly restore decoration-only trees.

**Verification:** external compile reports zero errors in both assemblies. Unity completed the contract pass with
**92 axe trees** and **10 mineable rocks**, reporting that all tree materials fade with the camera. The scene was also
opened in Play mode after the pass. The pre-existing `referenced script (Unknown) ... missing` warning remains a separate
cleanup item; it is not a compiler error.

## Hand-crafted town facades and player build plans — 2026-09-30

Manas asked for the village houses and market stalls to carry the close-up detail of the starter cottage and reference
art, while keeping those same richer pieces available to build with the hammer.

- [x] **Detailed player builds restored.** The one-metre Cozy Crafted parts are no longer retired when the Town Kit is
      rebuilt. The hammer now offers both families: **8 handcrafted plans** (including `village_cottage` with stone
      plinths, shutters, flower boxes, a canopied door and tile roof; plus `open_workshop`) and the **8 larger
      three-metre Town Kit plans**. The detailed plans use the fine grid; town-kit plans retain their 3 m snap grid.
- [x] **Town frontage pass.** Every town building keeps its existing town-kit body, collider and interior cutaway, then
      receives a no-collider crafted facade: irregular stone course, plaster/stone/brick frontage, timber posts and
      rails where appropriate, framed windows, alternating shutters, flower boxes, a planked door and canopy, tile eaves
      and roof trim. This makes the visible village read as hand-built rather than as bare modular pieces.
- [x] **Market pass.** The three square stalls now gain individual striped canvas awnings, scalloped edges, timber
      posts, counters and filled produce crates, layered over the existing working market furniture.
- [x] **Scope kept safe.** No player model, tools, inventory, farming, doors, movement or building collision was
      changed; the new facade meshes are visual-only and their underlying building systems remain authoritative.

**Verification:** `Documentation/Tools/compile_outside_unity.py` reports zero errors in both assemblies. Unity rebuilt
the build catalogue with **282 designs, 645 blocks and 16 plans**; the saved catalogue contains `garden_hut`,
`village_cottage`, `open_workshop`, `town_cottage` and `town_hall`, with the old crafted blocks active. Unity's focused
town play-mode validation ended **RESULT: PASS** (paths, 28 kit-built town buildings, lighting, smoke, gardens,
townsfolk, interaction, map labels and town ground rules). The separate existing Console warning about one missing script
remains for a future cleanup pass.

## The town kit: Kenney's Fantasy Town Kit for the build kit and the town, and a town made by hand — 2026-09-29

Manas (Thai), 2026-09-28: the build kit's structures and the town look stiff and lifeless, not pretty. A first pass made
them "handmade" (below). Then, 2026-09-29: Kenney has free modular walls, doors, roofs and trees for letting players build
houses — why not use them and replace the build with them? Chosen (asked): **replace the build kit and the town's
buildings with Kenney's Fantasy Town Kit 2.0 (CC0)**, **recoloured to the village's palette**. The art-direction rule of
2026-09-27 (all environment models our own) changes for the buildings; the rest stays Cozy Crafted.

Handoff: **`Documentation/ART_DIRECTION.md` → "The town kit"** (scale, colour, glass, the lattice and slots, how roofs
close, how to add a design) and **"Willowmere town"**; **`AGENTS.md` → "Building, fishing and crafting"** and "The town".

- [x] **Imported** `Imported/Kenney/FantasyTownKit/` (167 FBX models, the palette texture, licence, credits in
      `Imported/Kenney/README.md`; import rules `Editor/KenneyImport.cs`). The Nature Kit was looked at and left: an older,
      faceted style that would clash.
- [x] **Converted** (`Editor/VillageBuilder.KenneyKit.cs`): three times Kenney's size (a storey 3 m, a door about 2.2 m),
      each point coloured from its palette swatch into ours and stored in linear space (plaster, oak, slate, clay tile,
      leaf green; the lantern's post iron), a pane of glass set in every window's hole, door leaves that swing.
- [x] **The hammer builds the town kit**: 117 designs in the 9 tabs (walls and openings in plaster or boards, roofs in
      slate or tile, floors and paving, frame, stairs, fences and hedges, chimneys, lanterns, stalls, carts, trees, rocks,
      fountains, the windmill and the watermill), 166 blocks, names in all seven languages (every character checked
      against the cut fonts; 檐 reworded). Pieces stand on a three-metre lattice and claim only the cells they need, so a
      square holds a floor, walls on its edges and a roof (`BlockType.span`, `fills`; `BuildWorld.Snap`, `KeyOf`,
      `Stands`). 8 plans of whole houses (`KitHouse`: hipped over two deep, gabled over one, pointed over a tower, dormers
      and chimneys). The first kit's 479 blocks stay `retired` so older saves load.
- [x] **The town rebuilt of the kit**: 25 buildings (most houses two squares by two, narrow townhouses with a gable to the
      street, inn, bakery, store, hall and barn three by two, eight of two storeys, a tower at the hall), the kit's
      lanterns, trees and fountain, fences and hedges round the gardens. All 25 come to about 54,000 points (2.7 million
      before).
- [x] **Made by hand and lived in** (2026-09-28, kept): built things bend a little (`Handmade.Bend`), glass lights up warm
      of an evening window by window (`Handmade.WindowLight`, `Shaders/WindowGlow.shader`), chimneys smoke by the hour and
      season (`ChimneySmoke`, `Shaders/SmokePuff.shader`), gardens round the houses with paths the townsfolk walk, tall
      grass and flowers along walls and over the lawns (also along walls the hammer builds), lots turned and set back.
- [x] **Fixed on the way**: pieces sharing a square overwrote each other in `BuildWorld` (now known by their first filled
      cell); Kenney's palette gave washed-out colours until stored in linear space; the glass test assumed sRGB.
- [x] **Checks**: the town (17: bent buildings, windows that light, smoking chimneys, gardens and paths, and the earlier
      ones) and the build kit moved onto the town kit (a board wall along an edge for 4 wood, solid, refused in mid-air,
      taken down; plaster for clay; the palette, its paging and tabs; every one of the 645 blocks standing and coming
      down; a built kit chimney smokes and a built kit window lights; the plans; a hut built from its plan).
      Town check: **17 checks, RESULT: PASS**. Full Unity play-mode run: **629 checks, RESULT: PASS** (626 renderers of
      900, 263 shadow casters of 550).
      Two flaky checks steadied on the way: the shovel's picks the square the shovel itself aims at (at the meadow's edge a
      bush was in reach of one point and not the other) and one not dug yet today; townsfolk's talk triggers no longer
      count as in the way of tilling or digging (`MeadowFarming.CanTill`).
      Review images: `Documentation/ArtReview/Town-kit-*.png` and the `Town-*.png` sheets (retaken).
- Untouched: the wanderer, villagers, townsfolk, animals, tools, the inventory, the starter village's own buildings.

## Willowmere town: a big village south of the old one, with 25 townsfolk living their days — 2026-09-28

Manas (Thai): make where I am a big village, with NPCs in different places and a natural life cycle. Chosen (asked):
grow Willowmere south — a main street, a town square, about 20 houses, bakery, smithy, inn, town hall, a farm and about
24 townsfolk on the clock — leaving the starter village as it is.

Handoff: **`AGENTS.md` → "The town"** (how it is laid out, adding a house or a townsperson and their day) and
**`Documentation/ART_DIRECTION.md` → "Willowmere town"** (the styles, what each building is made of, the people).

- [x] **The plan** (`VillageBuilder.Town.cs`, x −46…46, z −98…−23): the main street from the village's south lane to a
      **paved square with a fountain**, on past the town hall to the farm; west and east roads; a farm track to **two
      fields**; a **park** with a looping path, benches, trees and play spots. Streets are flagstone paths like the
      village's (`PathPiece` takes how thickly stones are laid). The wild keeps out (`ChunkLayout.Towns`, `InTown`) and
      the grass tiles' blades keep off the paving (`WorldStreamer.paved`, cut in `WorldChunk.BuildGrass`) — both replaced
      2026-09-30 by the town's areas for the whole-map environment (see that entry).
- [x] **25 buildings of the hammer's build kit blocks** (superseded 2026-09-29: now of the town kit, see the entry above) (`HousePieces`, 11 styles): 20 houses in six styles (cottage,
      brick, stone, log, timber, plank), **the Willow Inn**, **the bakery**, **the store**, **the town hall** with its
      tower, **the smithy** with an open bay, and **the barn**. The scene keeps only which block goes where; `TownModels`
      puts each building together into one mesh and renderer when it loads, leaving out faces inside closed buildings.
- [x] **Dressing**: market stalls, benches, a picnic table, flower beds and planters, lamp posts with warm lights, a
      notice board, a well, the inn's sign, bunting and woodpile, counters, the smithy's anvil and forge, farm props, an
      orchard and park trees, merged into clusters.
- [x] **25 townsfolk** (`Town/Townsfolk.cs`, `Town/TownLife.cs`; the roster in `VillageBuilder.Townsfolk.cs`): one
      KayKit Rogue recoloured per person, some with a borrowed head, hood, helmet or held thing, children smaller.
      Each has a home, a job and **a day by the clock**: up and out in the morning, at work (the smith hammering at the
      anvil, the baker at the counter, farmers digging, the storekeeper sweeping the step then at the counter, the teacher
      reading in the pavilion, the fisher at the dock, the children playing in the park and the square…), home at midday, the afternoon, **out in the square and
      on the benches of an evening**, home at night — all indoors asleep but **the night watch walking his rounds with a
      lantern**. They walk the town's path graph (Dijkstra over ~3 m nodes), sit, chat in rings, play, and wave or cheer
      now and then; the day is drawn from its seed (±15 minutes, some stops by chance or elsewhere), **market day** every
      seventh day brings out the stalls, summer evenings run later and winter mornings start later; sleeping or loading
      snaps everyone to where they would be.
- [x] **Talking**: beside a townsperson {Use} offers "Talk to Greta (Baker)"; they turn to the wanderer and answer in a
      bubble over their head (`Town/TownBubble.cs`) with a line for their job, the time of day, what they are doing or
      market day. A townsperson passing close greets the wanderer now and then.
- [x] **The map** names the town square, the inn, bakery, smithy, town hall, park and farm; the **HUD's place line** names
      the nearest of them while the wanderer is in the town (it said "Village green" everywhere before).
- [x] **Words**: 89 new keys (names, jobs, lines, places) in all seven languages, every character checked against the cut
      fonts.
- [x] **Checks** (`VillagePlayCheck.Town.cs`, `Library/CozyQuestTownCheck.request`, also in the full run): paths and
      places; 25 buildings standing and solid; streets, square, fountain and props; nothing wild in the town; 25 complete
      townsfolk in 20+ colourings; every place in every day reachable; at 2:30 all indoors but the watch on patrol; at
      9:00 the smith hammering, the baker at the counter, the farmer digging, the shopkeeper out; people setting off in
      the morning; 6+ out socialising at 18:00; talking to the baker; the map's pins.
      Also checked: the card names the nearest town place, and no grass blade pokes through the square's paving.
      Town check: **14 town checks, RESULT: PASS**. Full Unity play-mode run: **626 checks, RESULT: PASS** (621 renderers of
      900, 263 shadow casters of 550; 507 and 215 before the town).
      Review images: `Documentation/ArtReview/Town-*.png`.
- Known (resolved 2026-09-29, the town kit's buildings come to about 54,000): the town's buildings came to about 2.7 million points (the blocks are detailed; draw calls, not triangles, are
  this project's budget, and the whole town adds 25 building renderers). The town's houses are not entered.
- Untouched: the wanderer, the three village villagers, the tools, the starter village.

## The build kit grows to 165 designs: the house in its parts, and the landscape — 2026-09-28

Manas (Thai): add another 100–200 build designs; whatever the village has should be in the build menu too, with its
materials, so a player can build a copy; and a house should come apart into its structure — doors, windows, stairs, roofs.

Handoff: **`Documentation/ART_DIRECTION.md` → "The hammer's build kit"** (the table of every design, the materials and what
they cost, how to build a house from its parts, where the models are kept, how to add a design).

- [x] **111 new designs** (54 → 165) in `VillageBuilder.BuildDesignsHouse.cs` (the list; floors, walls, windows and doors),
      `.BuildDesignsRoofs.cs` (roofs, frame, stairs, fences, lights and more) and `.BuildLandscape.cs` (the landscape tab):
      floors 6 (ceiling, rug, tiled, trapdoor, hearthstone, low platform), walls 13 (the cottage's wall on a stone plinth,
      studded, quoins, gable and gable peak, the workshop's board-and-batten, log corner, tower, chimney stack, panelled,
      shelves, battlement, ruined), windows and doors 13 (the cottage's blue-shuttered window with its flower box, leaded,
      chapel, mullioned, high, shop, serving hatch; door under a tiled canopy, the blue cottage door, glazed, barn and
      fanlight doors; cellar doors), roofs 15 (roof ends with bargeboards, mossy, bellcast, steep and its ridge, pyramid, hip
      end, door canopy, porch, skylight, flat, gable roof, a roof with the cottage's chimney through it, the market stall's
      striped canopy), frame 9, stairs 6, fences 11, lights and more 7 (lamp post, hanging sign, bunting, window box, hay
      bale, chopping block, a well), and **landscape 31** (grass block, slope and corner; lanes of earth, flagstones or
      cobbles; gravel; rock, rocky slope, boulder, pile of stones; hedges, topiary, a flowering bush, tulip bed, wildflowers,
      reeds, ferns, mushrooms; stump, fallen log; a young broadleaf, fir and birch two cells high; pond water, water lilies,
      brook stones, a pond bank; the jetty, a footbridge, a stone bridge; a mine entrance).
- [x] **5 new materials**: cobbles (stone), striped canvas (the workshop's cloth), earth and turf (clay), greenery (fibre),
      water (clay). Canvas also comes to the slope, ridge, low roof and awning (a tent or a market stall from the kit);
      cobbles to the floor, platform, path and stairs. **479 blocks** in all (205 before).
- [x] **Village props that are furniture** (barrels, crates, benches, the stall's counter, scarecrow, bird house,
      fountain, campfire, weather vane…) stay in the furniture catalogue, which already builds them; not repeated.
- [x] **Two plans made of the new parts** (`Gabled(...)`): the **village cottage** and the **open workshop** (8 plans in all).
- [x] **Built wells and water can be drunk from** (`BuildWorld.MakeSolid` gives them a `DrinkingWater`).
- [x] **Palette paging**: arrows and "1 / 2" by the tab heading when a tab has more than 12 designs (the runtime side came
      in `0ba769a`; the builder now makes the arrows). 10 tabs (9 kinds and the plans) — this fixes the known failing check
      from `0ba769a` (the Landscape tab had no blocks and the palette was never rebuilt).
- [x] **The models are kept a file a tab** (`Building/Block models - {Tab}.asset`, `MeshBundle`): the catalogue went from
      36 MB to 0.3 MB and the largest file is Openings at 29 MB, so nothing nears git's limits. Unchanged designs rebuild
      byte for byte.
- [x] **Names** for the 111 designs, 5 materials, the Landscape tab and 2 plans in all seven languages; every character
      checked against the cut fonts (two Chinese names reworded: 蕨 and 桦 are not in the Chinese font).
- [x] **Tools**: the preview makes sheets of ten designs (`Library/CozyQuestBlocks-{Tab}-{n}.png`) and can be asked for one
      tab (the tab's name as the request's text); `Piece.In(stuff)` lays part of a piece in another material.
- [x] **Checks**: 160+ designs in 9 tabs and 400+ blocks, each with a clean model, picture, cost and name; the palette's
      10 tabs and paging; the landscape tab; every block solid in its cell; a built well and pond water drinkable (a wall
      not); both new plans made only of existing blocks and holding their parts.
      Kit rebuild: **165 designs, 479 blocks, 8 plans, PASS**. Full Unity play-mode run: **612 checks, RESULT: PASS**
      (the old palette failure fixed).
      Review images: `Documentation/ArtReview/Build-kit-165-designs.png` (every design in every material, sheets of ten) and
      `Documentation/ArtReview/Build-plans-village-cottage-and-workshop.png`.
- Untouched: the player, villagers, animals, tools and their icons, the inventory, the hammer's own actions.

## A tidier HUD: quests on the left, a pickup feed, red refusals, an interface size — 2026-09-27

Manas (Thai): the coins as a gold coin in or beside the status card; the right-hand text listing what was collected should
have no card, show at the bottom left above the minimap for a moment and fade; the quests on the left under the status
card, closable or foldable, and J for a quest page; make it responsive for every screen size; drop the line at the bottom
("spotted this", "what the hoe is for") and instead show a small red rising message when an action fails (the axe swung at
open ground: it has to be a tree); and the interface should not be so big that it covers the screen.

- [x] **Right-hand cards gone** (explore, satchel, coin purse, market order: `VillageHud` no longer has `places`,
      `satchel`, `order` or `bag`). **Coins** are a gold coin and the amount in the wanderer's card, under the face.
- [x] **Quests** (`Hud/Quests.cs`: explore the village's three places, the market order, and the quest board's creature once
      the board is built) in a card under the wanderer's card (`QuestTracker`): name, progress, what to do and the reward;
      the chevron folds it to its heading, the cross hides it (both remembered; no J key cap on the card, Manas asked); it steps aside while the hammer's palette is
      open. **J** (`Control.Quests`, in Settings and How to play) or the new scroll button top right opens the **quest page**
      (`QuestWindow`): every quest with its steps and reward, those done, and a button to show or hide the card.
- [x] **Pickup feed** (`PickupFeed`): what comes into the bag ("+3 Wood" with its picture, more of the same adding up),
      coins earned and a few notices, in lines with no card just above the minimap (on its side of the screen), fading after
      about three seconds.
- [x] **Messages**: the hint and news line over the hotbar is gone (it now only names a tool for a moment when it is taken in
      hand). A failed tool use or a refused action rises in **small red letters** over the wanderer (`RefusalText`,
      `PlayerToolbelt.Refuse`; e.g. "Face a nearby tree to chop it."); news worth a moment goes to the feed
      (`PlayerToolbelt.Notify`: a bite, hunger warnings, an order done, what a furnishing did); "spotted a creature" and
      tool hints are no longer shown. See AGENTS.md "Messages on screen".
- [x] **Responsive** (`Hud/HudLayout`): an **interface size** in Settings → Display (80, 90 — the new default — 100, 110,
      125%) sets the canvas's reference size; the left column (wanderer's card, good turns, hammer palette, quests) is
      stacked from the top and each card shrinks as needed so it never runs into the minimap; the prompt for {Use} is
      smaller; the red line and the feed draw under windows.
- [x] **Checks**: 17 new HUD checks (coins in the card, the quest card under it, fold, close, J opens and closes the page and
      shows the card again, the feed's "+3 wood" above the minimap and its fade, the red refusal and its fade, the tool name's
      flash, the interface size); four older checks moved from the old cards to the feed and the quests. Full run **607 PASS**
      (+ the pre-existing palette failure, logged for that run and restored); survival run 74 PASS. Screens:
      `Library/CozyQuestUi/survival-*.png` (refusal, quests, settings-display, hud-80, hud-125).

## An MCP for the game: an AI assistant can look at and play the running game — 2026-09-27

Manas: "ทำ mcp หน่อย" (make an MCP), then chose "MCP for the game itself" (read the wanderer's state, walk, act in the game).

- [x] **The game bridge** (`Scripts/Bridge/`): `GameBridge` listens on **127.0.0.1:47777** while the game plays (in the
      editor and development builds; created at start and kept through loading a save, not part of the scene), one JSON
      request a line, answered on the main thread by `BridgeCommands`; `BridgeJson` reads and writes the JSON. Commands:
      hello, state (position, facing, tool in hand, health/food/water/rest and mood, buffs, date and time, coins, bag, what
      {Use} would use, the last message), inventory (with what each food gives), nearby (trees, rocks, berry bushes, things on
      the ground, water, plots, furniture, anything usable; ids, distances, compass directions), messages (what the tool line
      said), walk_to (the wanderer's own motor through `VillagePlayer.Autopilot`, stepping round obstacles, reports arrived or
      stuck), face, select_tool, use_tool (the tool key, aimed, several times), interact (the {Use} key,
      `PlayerInteractor.Current` or a thing by id within reach), eat (by key or name), sleep, save, screenshot (JPEG), and
      set_time, skip_time, set_vitals and teleport for testing.
- [x] **The MCP server** `Tools/cozyquest_mcp.py` (stdio JSON-RPC, Python standard library only, protocol 2024-11-05 to
      2025-06-18), registered in `.mcp.json` as **cozyquest**, with 20 tools (`game_status`, `start_game`, `stop_game`,
      `get_state`, `get_inventory`, `look_around`, `get_messages`, `walk_to`, `face`, `select_tool`, `use_tool`, `interact`,
      `eat`, `sleep`, `save_game`, `screenshot` as an image, and four `debug_*`). `start_game`/`stop_game` use
      `Library/CozyQuestPlay.request` (new) and `CozyQuestStop.request`.
- [x] **Switch**: `CozyQuest → Game bridge for AI (MCP)` turns it off for Play in the editor. While it is on, the game keeps
      running when Unity is not in front (so the assistant's requests are answered); put back when play stops.
- [x] **Tested end to end** through the MCP server against the game in Unity: start_game, set the time, found and walked
      to a ripe cloudberry bush, picked it (+4), ate one, took the axe, walked to a tree, felled it in three blows, walked
      over its three logs (in the bag), messages, screenshots (the logs by the wanderer), stop_game. Play checks: survival
      run **57 PASS** (54 + 3 new: the bridge listens; answers a state request from another thread; refuses an unknown
      command with a reason).

## Life: health, food, water and rest; berry bushes; trees that break into logs — 2026-09-27

Manas (Thai, with a HUD screenshot): when a tree is felled it should break into 2–3 logs as it falls, one for each wood it
drops, like the rocks; add about ten kinds of berry bush with edible berries; redesign the interface with bars for
health, food and water; add a life cycle, with hunger and thirst, each food giving different energy and water; and face
pictures that show how the wanderer is (sleepy, hungry, hurt…).

- [x] **Trees break into logs** (`ChoppableTree`, `ChunkTree`): three chops topple the tree as before; half a second after
      it lands it breaks up with a puff of leaves into **2 or 3 logs** (`Pieces`) lying along where the trunk fell, one wood
      each. **Rocks** (`BreakableRock`) split into **3 or 4 lumps of stone** round where they stood. The pieces are ground
      items (`GroundItems.Scatter`, models `LogMesh`/`RubbleMesh`) **gathered by walking over them** (`GroundItem.gather`:
      they fly into the bag), or picked up with {Use}; they are saved where they lie. A full bag no longer stops the last
      blow; the pieces wait on the ground.
- [x] **Ten wild berry bushes** (`Berries`, `World/BerryBush`): wild strawberry, bilberry, blackberry, gooseberry,
      redcurrant, sea buckthorn, elderberry, lingonberry, cloudberry and wild rose (rosehips). Each has its own model laden
      and bare (`BerryLooks` in `VillageBuilder.Survival.cs`, baked into the chunk kit), its seasons (at least three kinds
      ripe in every season), how many a picking gives and the days to fruit again. They grow in the streamed world (thickest
      at the woods' edges and round the village), from a seed of their own after everything else, so no tree or rock
      moved and `LayoutVersion` stays 1. {Use} picks one into the bag; a picked bush is bare until it fruits again and its
      chunk remembers the day (saved by id like a felled tree). Blackberry, gooseberry, sea buckthorn and wild rose scratch
      bare hands (−3 health); gloves keep them off. The berries are goods with pictures, prices and names in seven
      languages, and go into jam and dried fruit.
- [x] **Life** (`PlayerVitals`): health, food, water and rest, each 0–100. Awake, food falls about 4.5 an hour, water 6.5
      and rest 5.5 (running uses more; water goes faster in summer, food in winter); asleep 1.5, 2 and +14. An empty belly
      (−3/h), no water (−5/h) or no rest (−1.5/h) wear health away; with food and water half full or more it mends (+1.5/h,
      +4/h asleep, more well fed). Landing faster than 16 m/s hurts (the plateau's 3 m edge is safe). At no health the
      wanderer faints and wakes at home the next morning with a little of everything back. Rest under 12 slows the walk,
      none slows it more; starving, parched or badly hurt slow it too. A warning is said the first time each gets low.
- [x] **What things give**: every food and drink has its own food, water, health and rest (`Goods`: bread +26 food −2
      water, soup +24/+28 and +4 health, smoked fish +30 −8 (salty), tea +26 water and +10 rest, the tonic +18 health, a
      feast a lot of everything…), and crops can now be eaten raw (`Goods.Raw`: roots fill, leaves and fruit are juicy,
      a watermelon is mostly water; grain, flour and the like are not eaten; better stars give more). A meal still gives
      its buff. In the bag a meal or berries are eaten with a click as before, a crop with a **right-click**; the line under
      the bag says what each gives ("Food +8 · Water +3").
- [x] **Drinking**: {Use} at the brook, the spring or the pond's edge (`DrinkingWater`, 15 places laid along them) when
      thirsty; the well gives a drink too, and fills the can in the same use.
- [x] **The wanderer's card** (`VitalsCard`, `BuildStatusCard`): the top-left place and date cards became one card: a round
      frame with the wanderer's **face**, the mood's name under it, the village's name with the time beside it, the place,
      the date, and **four bars** (health, food, water, rest) with drawn icons and numbers. Ten faces, drawn in code like
      the rest of the HUD (`FacePixel`): happy, fine, hungry, thirsty, sleepy, hurt, starving, parched, exhausted and about
      to faint (`Documentation/ArtReview/Vitals-faces.png`). Low bars pulse, health flashes and the face winces when hurt,
      and the face nods off when sleepy. The buffs card sits under it.
- [x] **Save version 6**: the four bars, berry bushes picked (as world changes), and logs and stone lying on the ground
      (`SavedGround.look`, `.gather`). Older saves load with the bars full.
- [x] **Tools**: `CozyQuest → Install vitals, berries and logs` (`Library/CozyQuestSurvival.request`) installs only these;
      `CozyQuest → Preview berry bushes` (`Library/CozyQuestBerryPreview.request`) photographs the ten bushes laden and bare
      with a log and a lump of stone (`Documentation/ArtReview/Berry-bushes.png`). Every rebuild path runs
      `InstallSurvival` before `InstallWorld`, and `BuildChunkKit` bakes the bushes.
- [x] **Checks**: the tree, rock, wild tree and wild rock checks now look for their logs and lumps on the ground and walk
      over them; a new section checks the card and its ten faces, the bars running down awake and filling asleep, starving
      and mending, summer thirst, the face for each mood, walking slower with no rest, what a gooseberry, a cloudberry, a raw
      carrot, a watermelon, smoked fish and soup each give, a right-click eating a crop, drinking at the brook and the
      well, a 3 m drop that does not hurt and a 12 m one that does, fainting and waking at home, the ten kinds in the kit
      with pictures and names, something ripe in every season, picking a bush, thorns with and without gloves, fruiting
      again, and bare out of season; the save check keeps the bars and a picked bush. `PlayerVitals.Steady` holds the bars
      through the rest of the run.
- [x] **The satchel card** (right column) lists the newest five kinds and "…and N more", so a bag of many kinds (berries
      add some) no longer runs past the cards under it.
- [x] **Results**: full run **587 PASS** (526 before: +6 for the trees' and rocks' ground pieces, +53 vitals and berry
      checks, +2 save checks); survival-only run 54 PASS. Budgets unchanged: 507 renderers (555 with every crop ripe), 215
      casters. In-play frames: `Documentation/ArtReview/Logs-stone-and-berries-in-play.png`, `Vitals-card-moods.png`
      (`CozyQuestUiSurvival.request` makes them).
- **Known issue (pre-existing, not from this work; fixed 2026-09-28 by the 165-design build kit)**: commit `0ba769a` ("update", 16:18) added a `Landscape` tab to
  `BuildCategory` (and palette paging, `MeshBundle`) without rebuilding the scene's hammer palette or giving the tab any
  blocks, so the check "The palette shows its 9 tabs…" fails (8 shown) and stops a full run there. The full runs above
  logged that one check instead of throwing and it was then put back as it was (its message now prints the counts).
  Whoever finishes the Landscape tab: rebuild the palette (`CozyQuestBlocks.request`) and update the check's tab count.
- Untouched: the wanderer's model and rig, the villagers, animals, tools and their icons (the goods' pictures were
  re-rendered unchanged with the berries'), the build kit and its palette.

## Village trees thin out over the wanderer, like the wild ones — 2026-09-27

Manas (screenshots, twice): a village tree stays solid over the wanderer, while a streamed-world tree thins out.

- [x] **Why**: the streamed world's trees use `Wild foliage`, which dithers whatever stands between the camera and the
      wanderer (focused by `WorldStreamer`). The village's crowns used `Orchard foliage` on plain `Storybook lit`, and their
      trunks `Storybook craft`.
- [x] **Fix**: `VertexMaterial` puts `Orchard foliage` and a new `Orchard bark` on `Wild foliage` (see-through on, the same
      light as before); `DressVillageTrees` gives the trunks the bark. The environment rebuild does this with the rest;
      `CozyQuest → Village trees thin out over the wanderer` (`Library/CozyQuestTreeFade.request`) does only the trees and
      photographs one with and without the wanderer behind it (`Documentation/ArtReview/Village-tree-fade.png`).
- [x] **Check** (starter run, on the scene's renderers, not only the materials): every village crown and trunk thins out,
      88 of 88, PASS. The rest of that starter run passed as far as it went (31 checks, no failure); Unity left Play mode
      before it finished, so it wants re-running.
- Note: an in-flight Codex change for the same fade (plus denser wild grass and wild hills) was no longer in the working
  tree when this was done (it had been reset to `89d18e4`); this is a separate implementation of the fade only.

## The white blaze in play, fixed in the shaders — 2026-09-27

Manas (a screenshot of a white blaze with a black dot in play): fix it, and say what it is.

- [x] **What it was**: 52 saved meshes carry normals of no length at a few points (scanned from the asset files: the fishing
      rod's shaft, 258 points; the small wildlife; the old wanderer's head and seed pouch; the ranger cap; crop leaves; the pond
      plants; the baits). Normalising such a normal gives NaN: a black spot. Storybook lit and two other shaders also borrowed
      URP Lit's DepthNormals pass, which wrote that NaN into the normals ambient occlusion reads; the occlusion blurred it round,
      and bloom spread it into the blaze. The earlier fix mended the meshes being rebuilt, not the ones already saved.
- [x] **The fix, without touching the protected tools, creatures or wanderer**: `Shaders/CozyNormals.hlsl`. A point whose
      normal has no length takes its face's own normal (from screen derivatives, turned to the camera). Used by Storybook lit,
      Storybook textured, Wild foliage, Meadow and foliage and Ghost. The first three and Meadow and foliage now have their own
      DepthNormals pass instead of URP Lit's. Every other normal is lit exactly as before.
- [x] **At the source**: `Sculpt.Build`'s smooth path now mends points `RecalculateNormals` leaves without a normal
      (`MendNormals`), so rebuilt crops, plants and the like no longer carry them.
- [x] **Probe**: `CozyQuest → Probe for NaN pixels` (`Library/CozyQuestNaNProbe.request`) renders the worst of those meshes from
      ten sides into a high-range image and counts NaN pixels, in Storybook lit and in URP Lit as a control.
      Result: **PASS**: 11 meshes, 10 views each, **0 NaN pixels in Storybook lit, 9,909 in URP Lit** (the rod shaft
      alone 9,815). The control confirms the cause and the fix.

## The hammer's build kit: 54 designs, each in its materials — 2026-09-27

Manas: add about 50 designs to the hammer's build menu, and let the player choose the material each is made of.

Handoff: **`Documentation/ART_DIRECTION.md` → "The hammer's build kit"** (designs, materials, costs, how to add one).

- [x] **54 designs in 8 tabs** (`VillageBuilder.BuildDesigns.cs`): floors (floor, platform, foundation, path, deck), walls
      (wall, half wall, thin wall, pillar, braced wall, wall with a niche, ivy wall, fireplace, chimney), windows and doors
      (square, round, arched, shuttered, tall and wide windows; plank, arched and stable doors; doorway, archway), roofs
      (slope, ridge, hip corner, valley, low roof, awning, dormer, turret), frame (post, beam, column, brace, buttress),
      stairs (stairs, ramp, low steps), fences (fence, picket fence, garden wall, railing, gate, wattle fence), lights and
      more (lantern, wall lamp, hanging lantern, homestead flag, planter, rose trellis, signpost).
- [x] **11 materials** (`VillageBuilder.BuildKit.cs`): plank, log, fieldstone, brick, plaster and timber, cut stone; thatch,
      clay tile, wood shingle, slate; iron. Each design comes in the ones that make sense (walls and openings in all six
      wall materials, roofs in all four roof materials), **205 blocks** in all, every one an original Cozy Crafted model
      and a baked picture. Costs: plank, log and shingle cost wood; fieldstone and slate stone; thatch fibre; brick, cut
      stone and clay tile the workshop's goods of those names; plaster clay and a wood; iron the workshop's iron. A door's
      leaf is wood whatever its frame. The fifteen blocks from before keep their ids and costs (except the clay-tile roof,
      which now costs tiles instead of stone and wood), so saves, plans and checks still find them.
- [x] **The palette** (`BuildPanel`): a row of tabs, the chosen tab's designs, the chosen design's materials as swatches;
      the pointer over any of them names it; the chosen block's name ("Arched window · Brick"), material and cost. Each tab
      remembers what was chosen there; a design keeps the material in hand when it comes in it. `{Pattern}` steps through
      the designs, tab after tab, then the plans.
- [x] **Build world**: two new shapes (appended, so saves keep their numbers): `Boxes` (a block made of its own boxes: half
      walls, beams, lamps, planters) and `Gate` (a swinging leaf between posts); any block can glow after dark
      (`BlockType.glow`: lanterns, lamps, fireplaces); slopes that are not a plain wedge (hip, valley, low roof, turret,
      low steps) carry a convex collider made from their corners.
- [x] **Two new plans**: a timber cottage (plaster walls, shuttered windows, shingle roof) and a brick house (arched windows
      and door, clay-tile roof, brick floor, a lantern).
- [x] **Names** in all seven languages (tabs, designs, materials, plans); the old `block.*` names replaced. The cut fonts
      already held every new character but one (Chinese 龛), so that name was reworded instead of re-cutting the fonts.
- [x] **Tools**: `CozyQuest → Preview build kit` (`Library/CozyQuestBlockPreview.request`) photographs every design in
      every material, a sheet a tab, to `Library/CozyQuestBlocks-*.png`, without touching the scene;
      `CozyQuest → Rebuild build kit and palette` (`Library/CozyQuestBlocks.request`) rebuilds only the catalogue, its
      pictures and the palette.
- [x] **Checks** added: 50+ designs in 8 tabs, each block with a clean model (no zero normals), a picture, a cost and a
      name; tab, design and material picking; the palette showing 9 tabs, the wall designs and a wall's 6 materials; a brick
      wall built from and refunded in bricks; every block placed, solid in its cell and taken down again.
      Full Unity play-mode run: **526 checks, RESULT: PASS** (the 519 before and 7 new; the tidy-rows check that stopped the
      earlier run passed). Review images: `Documentation/ArtReview/Build-kit-54-designs.png` (every design in every material, a panel a
      tab) and `Documentation/ArtReview/Build-palette-walls-brick.png`.
- Untouched: the player, villagers, animals, tools and their icons, the inventory and tool actions (the hammer's own swing
  and `PlayerToolbelt` are as they were; only what it builds and its palette changed).

## Cozy Crafted Fantasy: an original look for the environment — 2026-09-27

Manas (a written brief): create an original visual style, "Cozy Crafted Fantasy", for the environment, buildings, nature,
player-built pieces, furniture, materials, lighting and build UI. The free KayKit Adventurers pack may be used only for its
character models; no KayKit environment, prop, building, accessory or texture may be copied; no paid packs or reuploads.
Rules: chunky but soft low-poly silhouettes, 6–10 sided rounded forms, small bevels and no sharp default cubes, a limited
warm palette, simple materials with subtle variation and no copied atlases, consistent scale, a handcrafted village. Start
with the starter homestead. Do not touch the player, NPCs, animals, tools, tool icons, grips, inventory, quick slots, tool
switching or tool actions, nor the integrated KayKit files; list what stays untouched before editing. Document the rules,
separating third-party character assets, original assets and placeholders.

Handoff: **`Documentation/ART_DIRECTION.md` → "Cozy Crafted Fantasy"** (rules, the three lists, what the rebuild never
touches).

- [x] **Untouched systems listed to Manas before editing** (player, wardrobe, villagers, creatures and wildlife, tools and
      their meshes and icons, inventory, quick slots, switching and actions, the imported KayKit and Quaternius files); the
      tensions flagged: the tools and the villagers' mug, axe and book come from the Adventurers pack's accessories.
- [x] **An environment-only rebuild**: `CozyQuest → Rebuild environment (Cozy Crafted)` (`Library/CozyQuestEnvironment.request`)
      rebuilds the places and re-attaches only their wiring (well, stall parts, rocks, where the hammer builds, the build
      palette, night lamps, map places, footstep ground, the wildlife's lamps and perches). The golden-hour pass, which also
      rebuilds the wanderer and the tools, is not used for this work.
- [x] **The rules in code**: `Sculpt` switches, off unless a builder asks (`bevel`, `maxSides`, `grade`, `vary`, with
      `crease`); `Crafted(seed)` turns them on. About 45 environment builders use it.
- [x] **The cottage, crafted** (`VillageBuilder.CozyCottage.cs`): timber frame and plaster on an irregular stone plinth,
      windows with frames, glazing bars, blue shutters and flower boxes, a varied terracotta tile roof with ridge caps and
      bargeboards, gables with king posts and round attic windows, a stone chimney with a pot, a door canopy, floorboards
      and beams inside; the old boxes keep only their colliders. The cutaway now fades crafted meshes smoothly
      (`CozyQuest/Storybook lit` has opt-in blending).
- [x] **Layered foliage** for the broadleaves, in the village and in the streamed world (near and far versions); firs,
      birches, willows, trunks, stumps, bushes, rocks and pebbles under the same rules; the cliff faces crease-shaded.
- [x] **Workshop, footbridge, brook, spring, pond bank and dock, paths, fences, signposts, bench, boulders, lanterns,
      stall, mine, well, breakable rocks, hedgerows, garden dressing, tulip bed, highland steps and dressing**: Cozy Crafted.
- [x] **Storage and craft stations** (the 200 furnishings): the palette is the village's own again (`FP` reads `ArtPalette`;
      the KayKit-sampled colours from earlier today are gone); chamfers, grading and creases kept.
- [x] **Player-built blocks and plans**: bevelled, graded, varied. **Build palette**: larger pictures and text.
- [x] Fixed on the way: the footstep-ground bake read the cottage parts' renderers; it now falls back to their colliders.
- [x] Fixed after Manas saw a white blaze with a dark dot: faces too small for Unity's `normalized` (under 1e-5) got
      zero normals, which light as NaN and bloom turns into a blaze. `Sculpt.Creased` and `KitMesh.Build` now normalise by
      hand and fall back to the face's own normal. 155 environment and 245 furniture meshes scanned clean. The fishing
      rod's shaft had the same fault; it is a tool mesh (protected), and the shaders now handle it (see the blaze entry above).
- [x] **Checks**: the starter-homestead run, 41 checks, PASS. The full run after the rebuild stopped at check 212 of 519
      (211 passed): the tidy-rows hoe check, just as Manas came back to the machine (the hoe aims by the pointer). It had
      passed in every earlier run. Re-run with the build kit (the entry above): 526 checks, PASS.
- Still placeholder / not in this style (see the document): the meadow ground and grass, the highland's grassy tops,
  the kitchen garden and crops (outside the brief), the goods and small items (inventory, left alone), the buried soil slab
  and the mine's dark inside; the camera is still the perspective diorama camera.

## Everything the wanderer uses in the axe's look: tools, furnishings, goods — 2026-09-27

Manas (in Thai): the tools and other things should be in the same theme as the axe; then "go", "carry on", and "have you
done phase 3 yet? — start": the tools first, then the furnishings and things.

Handoff: `Documentation/FREE_CHARACTER_ASSETS.md` ("Tools in the pack's look", "Furnishings, goods and small things in
the same look"); rules in `Documentation/ART_DIRECTION.md` ("Tools, furnishings, goods and small things").

- [x] **Measured how the pack builds its weapons** (`CharacterProbe`: `Library/CozyQuestMeshDump.request` writes them to
      `Library/CozyQuestMeshes/*.json`): few chunky bevelled parts; shading soft over turns up to about 50° and crisp
      beyond; each part painted from one atlas swatch, light at the top (its UVs follow height); no fine detail.
- [x] **`Editor/KitMesh.cs`**: a builder that makes meshes by those rules (bevelled slabs and boxes, low-sided turned and
      tube shapes, crease shading, paint straight from the Barbarian's atlas swatches).
- [x] **Every tool rebuilt** (`VillageBuilder.KitTools.cs`): every handle is the axe's own (curved shaft, pommel,
      blue-grey grip, band), cut and carried on as wood to each tool's length (`KitHandle`; the sickle's slimmer, like the
      pack's daggers); heads built with `KitMesh`: hoe (a broad blade tipped down like a 7), pickaxe, shovel, sickle,
      hammer, net, lantern, rod, watering can. Icons, dropped tools and the ones on the body follow.
      `CozyQuest → Tools: render the lineup` shows them beside the pack's axe.
- [x] **The 200 furnishings and 69 goods restyled at once** through their shared helpers: chamfered boxes
      (`Sculpt.Chamfer`), at most eight sides round, each part graded light to dark (`Sculpt.Grade`), crease shading
      (`Sculpt.crease`), woods/metals/stones in the pack's swatch colours (`FP`). Seed pouch, sack, fertiliser, logs and
      stone follow. Pictures re-baked (`FurnitureDesigns` 7, `GoodsDesigns` 3).
- [x] **Checks**: **full run 519 checks, RESULT: PASS** (the first run caught the new sickle's thick butt swinging through
      the hidden hand-built boot; the sickle's handle is now slimmer and its butt drawn in, `KitHandle(butt, girth)`);
      starter checks pass; pose review clean (no tool through the body, fishing included). Budgets unchanged.
- Not done (asked Manas): the village's own props, trees, cliffs and buildings are built by about sixty separate model
  builders, not the shared helpers, so they keep the storybook look for now.

## Tools in the KayKit look, reaching and gestures, villagers holding things right — 2026-09-27

Manas (in Thai): shouldn't the tools and crafted things match the theme? Picking things up and putting them away looks
strange or does nothing; putting a tool on the back looks strange; the NPC holds the axe upside down; why doesn't my axe
look like the NPC's, in the same theme?

Handoff: `Documentation/FREE_CHARACTER_ASSETS.md` ("Tools in the pack's look", "Reaching and gestures", villagers).

- [x] **The axe is the pack's own** (the Woodcutter's one-handed axe, `Accessories/axe_1handed.fbx`, 0.97 m, colours read
      from the Barbarian's atlas into the mesh, held where the pack's hand slot holds it). The shared long handle no longer
      shows with it; the hand takes the tucked axe just under its head (`PlayerToolbelt.AxeGrab` 0.3).
- [x] **Every other hand tool redrawn in the pack's style and colours** (`Kit…` colours read from the KayKit atlases):
      thick eight-sided handles bound in the blue-grey leather, chunky steel heads with a bright edge, gold fittings — hoe,
      sickle, pickaxe, shovel, hammer, bug net, lantern, rod and watering can. Icons, dropped tools and the ones riding on
      the body are built from the same meshes. Furnishings and props are unchanged (asked Manas whether to do them next).
- [x] **A swing leads with the blade the pack's way** (`AnimatedWanderer.SwingTurn`: a half turn for the axe and hammer,
      a quarter turn the other way for the rest; it was the wrong way round), and a tool only follows the hand through its
      own swing, not through a pick-up or a reach.
- [x] **Reaching** (`AnimatedWanderer.Reach`, a two-bone reach on the adventurer's arms after the Animator): changing
      tools, the hand goes back over the shoulder to the hoe and out to the axe at the belt; picking up, the adventurer bends
      further (the spine bends and turns the picking shoulder forward, and the body leans in as far as the thing is beyond
      reach) and the free hand goes down to the thing, takes it and carries it — the thing now rides in the drawn hand
      (`VillagePlayer.HoldingPalm`), not the hidden one. Tested at the farthest a dropped thing lands (0.10 m from it).
- [x] **Gestures for using things** (`PlayerInteractor.Used`): a chest, a station, a door, the well or the stall gets the
      pack's `Interact`; pulling a crop or lifting a furnishing plays the pick-up.
- [x] **Villagers hold the pack's own things in the pack's pose** (the Barbarian's axe and mug, the Mage's book, borrowed
      with their exact hand slot and pose; the axe was the left-hand one in the right hand, blade up). A carry layer holds
      their carrying arm steady while they stand or walk (`VillagerCarries`, `VillageNpc.carryLayer`): the axe forward at the
      side with the blade down, the mug upright in front (probed: the walk alone swung the axe head down behind them, the
      pack's idle tipped the mug on its side).
- [x] **Checks** (`VillagePlayCheck.Characters.cs`): the hand reaches the back and the belt when tools change (within
      8 cm); the axe is the Woodcutter's (same length) and its blade leads a chop; the Woodcutter never carries it head down
      or blade up and the Baker's mug stays upright; picking up, the free hand goes down to the thing and carries it; using
      the well plays the reach with the hoe still carried. Review shots now leave out whatever stands between the camera and
      the subject. **Full run: 519 checks, RESULT: PASS.** Budgets unchanged (556 renderers, 601 with every crop ripe,
      236 shadow casters). Review sheet: `Documentation/ArtReview/Adventurer-reach-and-KayKit-tools.png`.
- [x] Fixed on the way: `FurniturePlacement` kept the bag it found in its `Awake`, which can run before the wanderer's
      (a latent race that failed "Selecting a crafted furnishing…" in one run); it now looks again when selecting. The
      shovel's "same square" check aims its second dig from where the first stood (the wanderer had turned between them).
- Limits (honest): the adventurer's arms are short, so a thing lying far ahead is reached by bending and leaning in and
  rises the last few centimetres to the hand; reaching for the hoe the hand can stop up to 8 cm short of the middle of the
  back; the reach turns the upper arm and forearm, not the wrist.

## Free CC0 characters: an animated adventurer, villagers, animals — 2026-09-27

Manas (in Thai, a task list): find and install free character models, only from the Unity Asset Store, Kenney, itch.io
or official sources with a clear licence that allows commercial games (nothing ripped, trial, unclear or bought);
stylized low-poly fantasy, soft, bright, readable from the isometric camera, at home in the warm village (not realistic,
anime, pixel art or hard-edged low poly); a rigged player with at least idle, walk, run and use-tool animations; NPCs on
the same skeleton; animals (a bird, rabbit, frog or cat); monsters if free (slime, wolf, mushroom). Summarise each pack
before importing; import without overwriting what exists; hook the player to the controller (walk, run, dig, chop, hold
tools); make at least three NPCs from one model; match materials to the scene's light; compile and play-test; write it
all up. Not done until the model is tested walking, running and using tools.

Handoff: **`Documentation/FREE_CHARACTER_ASSETS.md`** (what, licences, links, how to use, limits).

- [x] **Packs** (all CC0, summarised to Manas before import): KayKit Character Pack: Adventurers 1.0 (official GitHub; 5
      characters on one rig, 75 animations, accessories), Quaternius Animal Pack Vol.2 and Animated Monster Pack (OpenGameArt,
      by the author). Licences and our notes beside the files in `Imported/KayKit/` and `Imported/Quaternius/`.
- [x] **The wanderer as a KayKit adventurer** (the Rogue, about 1.7 m, `AnimatedWanderer`): the hand-built rig still runs
      unseen for all gameplay; the puppet's Animator (`Characters/Wanderer.controller`) walks and runs at the game's pace and
      plays a clip for every action (dig/till, chop, swipe, hammer, water/sow, cast and fish, pick up, jump, sit). The
      hand-made wanderer is kept (`CozyQuest → Wanderer: show the hand-made wanderer`).
- [x] **Dressing it** (Manas, after the first look: "it should be dressable, change this and that"): the wardrobe (C) now
      dresses the adventurer. Shirts, trousers, boots and gloves repaint its atlas in the shader
      (`CozyQuest/Storybook textured` swatches); hats, glasses, masks and bags are worn on its head and back; and **eight
      new KayKit pieces** (green hood, wizard's hat, horned helm, knight's helm; ranger's cloak, knight's mail, mage's robe,
      barbarian's furs) borrowed from the other characters on the same skeleton, named in seven languages with pictures. The
      wardrobe window shows 12 choices (3 × 4).
- [x] **Holding tools** (Manas: "holding the hoe and tools looks strange"): a carried tool keeps its own angle (head up,
      the can hanging, the rod up) in the adventurer's hand; only through a dig, chop, swipe or hammer does it follow the hand
      slot, turned so its blade leads, and back after. Pours and casts keep their own tilt. Checked frame by frame and by
      close-ups from the side (`Library/CozyQuestPoses/Puppet-*-1/-2.png`).
- [x] **Three villagers from one model** (the KayKit Rogue, atlas repainted, `VillageNpc`): a baker with a mug at the
      stall, a scholar with a book reading on the grass, a woodcutter with an axe strolling a round.
- [x] **Animals and a monster** (`AmbientCreature`): a cat, a dog, a wolf on the plateau, an eagle circling the highland,
      a slime by the mine. The village's own wildlife is unchanged.
- [x] **Materials**: `CozyQuest/Storybook textured`, the storybook light (wrap, rim, fog, shadows, occlusion) on each
      model's own atlas or colours.
- [x] **Checks** (`VillagePlayCheck.Characters.cs`, in real frames, also in the quick starter run): only the adventurer is
      drawn; walking and running play at the wanderer's pace with striding feet; the hoe, axe, sickle, watering can and
      shovel each play their clip with the tool in the puppet's hand all the way through; the hoe rides on its back, is
      carried head up and follows the hand through a dig; the wardrobe repaints and re-dresses it; three villagers from one
      model differ and live their day; the creatures move. Close-ups: `Library/CozyQuestPoses/Puppet-*.png`.
      **Full run: 514 checks, RESULT: PASS.** Budgets: 556 renderers (601 with every crop ripe), 236 shadow casters.
- [x] Fixed on the way: a tool read during the frame (the watering can's pour, the rod's cast) was in the hidden hand
      until the end of the frame; it now moves to the adventurer's hand as soon as the wanderer is posed (`VillagePlayer.Posed`).
- [x] Fixed on the way: `CozyQuest → Rebuild wanderer and wardrobe` (and every rebuild that resets the meadow's protected
      ground or the hammer's keep-clear list) dropped the homestead's own zones (brook, bridge, workshop, highland), so
      after it the hoe could dig in the spring pool. They now come from one place (`HomesteadKeep`) that every reset adds.
      The request watchers also wait while Play mode is still ending, and `Library/CozyQuestStop.request` leaves Play mode
      from outside (a check cut short by a lost focus).
- Limits (honest): the KayKit look is chibi; clothes change the adventurer's colours, not its shape (the three KayKit
  outfits do); no free clip is a real dig or pour (overhead chop and "use item", sped up); switching tools and picking
  up are not re-created on the puppet; villagers and creatures follow set places. See the document.

## Highland and a new wanderer — 2026-09-26

Manas (in Thai): make it feel like there is depth and height, and remodel the character better, like other games; the
current one is oddly boxy and round. Asked how, Manas chose: remodel in-house (not an imported model), more realistic
low-poly proportions (about five heads, not chibi), and ground on several levels that can be walked up and down, with
the farm in the middle staying level.

Handoff: **`Documentation/ART_DIRECTION.md` → "Highland" and "The wanderer and the HUD"**. Review images:
`Documentation/ArtReview/Highland-*.png`, `Wanderer-front.png`, `Wanderer-poses.png`.

- [x] **The highland** (`Editor/VillageBuilder.Highland.cs`, built by `BuildHomestead`): the north rise, a grassy
      plateau 3 m up along the village's north edge, and the west bench, 1.5 m up under the western woods. Cliffs in
      rock strata (lit mossy ledges, stone fronts, shadowed undercuts, cracks, fallen boulders), a grass lip curling over,
      tops in the meadow's own ground with grass blades and wildflowers, and a walkable slope down behind to the wild
      forest (at most about 33°). Both fade into the ground at their ends. Each rise is a row in `Rises`.
- [x] **The mine** now stands in the north cliff (its rocky hill is a crag against the face); **the spring** rises on the
      plateau in a stony pool, runs to the rim and **falls 3 m** into its pool below (the brook is unchanged from there).
- [x] **Stone steps** up both rises: pale treads over laid stone, against the face, climbing away from the camera so the
      risers face the view; a ramp collider through the treads and a landing at the top.
- [x] **Trees** that stood there were raised onto the highland (27 now stand on it); one on the rim or in the steps'
      way steps back onto the top. Loose dressing the land buried was cleared.
- [x] **Rules kept**: the meadow is still level; nothing is tilled or built on the highland or its steps (its boxes are in
      `protectedGround` and `keepClear`); furniture can be placed on the tops; chunk (0, 0) grows nothing under it.
      Ground raised above the meadow carries `RaisedGround`; `Wildlife.SurfaceAt` finds it from above, and walking
      creatures never sink below a rising surface.
- [x] **The wanderer** (`Editor/VillageBuilder.Wanderer.cs`): about five heads tall (was about three and a half): hips at
      0.88 m (was 0.56), knees 0.47, shoulders 1.33, head drawn at 0.7 of its modelled size. A soft-square torso instead
      of a barrel, narrower shoulders with small caps, long legs with knees and calves, a new face (oval, narrowing to
      the chin; button nose; dark eyes with lashes and a catch of light; brows; a small smile) and soft chestnut locks
      with a swept fringe, and a better fist.
- [x] **Skinned clothes**: each shirt (body, sleeves, neck) and each pair of trousers is one skinned mesh on the `Tunic` /
      `Hips` parts, weighted to the parts the rig already moves, so the body bends at the shoulders, elbows, waist, hips
      and knees. `Sculpt.Skin` records weights; `Refill` keeps weights and bind poses. The rig reads the new proportions
      (`HipHeight` 0.88, `WaistHeight`, `NeckHeight`, the hip hinge from the thigh's box); a few hand keys moved in by a
      few centimetres for the new reach. Hats, glasses and masks still fit (the head keeps its modelled size). Bags and
      straps were refit to the new back (`OnBack`, `Wrap`). The old per-part sleeve, forearm, leg and shin meshes are gone.
- [x] **Checks**: 9 new (`VillagePlayCheck.Highland.cs`): up both flights of steps, the cliff blocks from below, down the
      back slope without a fall, no tilling on the highland, trees stand on it, the spring falls from the rim, the clothes
      are skinned to the rig. The chair check now asks that the hips rest on the seat. **Full run: 499 checks, RESULT:
      PASS.** Pose review: no tool passes through the body.
- [x] Budgets: **551 renderers (596 with every crop ripe), 231 shadow casters** (was 527 / 572 / 227).
- [x] Review shots: `highland`, `highland-steps`, `highland-falls`, `highland-west`, `highland-low` in `VillageShots`.
- Limits (honest): the streamed world past the village is still flat; farming and building are not allowed on the
  highland (only furniture); creatures and the wanderer cannot climb the cliffs, only the steps and the back slopes; the
  wanderer's clothes use linear skinning, so a deep knee or elbow bend pinches a little; the wardrobe's icons and the
  held tools are unchanged; the camera angle is unchanged (45°).
- [ ] Manas to judge the look in the Game view (the character up close with C, and the north end of the village).

## Starter homestead art pass — 2026-09-26

Manas (in Thai): turn the whole game toward a "stylized low-poly 3D isometric fantasy farming adventure" — warm
afternoon light, soft shadows, light AO, grass in many shades, natural path edges, buildings with tiles, wood, stone and
windows, water with depth and flow, trees of several kinds; original, nothing copied. Keep every system (walking,
farming, felling, crafting, the bag, furniture, animals, saving). Change the presentation layer; make a shared material
palette; finish a "starter homestead" first (house, vegetable plots, small workshop, brook and bridge, paths, woods,
open space for furniture); the 200 furnishings must still place and pick up; no placeholder cubes in the main scene; fix
compiler errors; play-test; document everything; be honest about what is still placeholder.

Handoff: **`Documentation/ART_DIRECTION.md` → "The palette" and "Starter homestead"**. Review images:
`Documentation/ArtReview/Starter-*.png`.

- [x] **Shared palette** (`Scripts/ArtPalette.cs`): grass, earth, stone, wood, roofs and walls, water, foliage, flowers,
      cloth, metal and light in one place. The URP materials (`LoadPalette`), the ground colour (`WorldChunk.Tone`, which
      the village meadow now also uses, so meadow and chunks can never seam), the tree crowns and the furniture's `FP`
      read it. Same values as before for everything already baked.
- [x] **Ground**: broad clover and sun-dried patches now reach into the village (softer than out in the wild).
- [x] **Paths** (`BuildNaturalPaths`): the 67 stepping-stone boxes are now trodden-earth paths with soft verges and packed
      flagstones, 2.4 m a mesh; plus a new east path (to the footbridge and out to the wild) and a workshop path. The
      ground map turns each piece's stone patch with it; farming and the hammer keep only the stone band clear.
- [x] **The brook**: a spring in a rocky outcrop under the northern trees with a small waterfall, running 20 m down a
      channel cut into the meadow (grassy lips, damp banks, a sunk bed, stones, reeds, ferns) into the pond, whose bank
      opens for it. **Flowing water** (`CozyQuest/Brook water`): ripples, streaks and foam travel downstream; foam round
      the stones and under the fall. Walls on both lips keep the wanderer out.
- [x] **The footbridge** on the east path: stone footings, arched stringers, a plank deck following the arch, posts and
      rails; walked on over its own collider.
- [x] **The workshop**: an open-fronted timber shed on a stone plinth, clay-shingle roof in the cottage's materials with
      its own cutaway, the catalogue's carpenter's bench, tool rack, sawbench, woodpile and grindstone, a chopping block,
      planks, shelves, a lantern (lit at night with the others).
- [x] **The yard**: open, level meadow between the workshop and the lane, kept clear of trees, bushes, flowers and rocks
      for the player's furniture. Checked: a chest is placed there and picked up again.
- [x] **Trees**: broadleaves (six crowns), firs, silver birches and willows by the water, each with a carved trunk (the
      stump shows the heartwood). Trees in the way of the brook, bridge, workshop, yard and paths gave way; eight were
      planted beside them.
- [x] **No primitives left as props**: fences, signposts, bench, boulders, lanterns, the market stall (striped awning,
      crates of produce, order board on cords), the mine's rocky hillside with timbers and lanterns, the rain barrel,
      wildflower clumps, and inside the cottage the catalogue's table, bench, cupboard, fireplace and rug, a pendant
      lamp and a planked door. Colliders, names and components kept. A stray default **Cube** at the scene's root, sunk
      in the lane (added in commit 026a752), is removed. `CozyQuest → Audit placeholder primitives` lists what is left:
      the cottage's walls, beams, windows and chimney (31), the buried soil slab and the mine's dark inside.
- [x] **Grade**: day saturation 20 → 11, contrast 9 → 12 (the golden-hour light is otherwise unchanged).
- [x] **Console**: `FurnitureInstance.Start(Work, int, Stock)` renamed `StartWork` — Unity took it for a message and logged
      "Start() can not take parameters" on every reload.
- [x] **Checks**: 11 new (`VillagePlayCheck.Starter.cs`): the homestead is built; the brook's shader; over the footbridge
      (0.48 m up at the arch); walking at the brook from three sides never steps in; no digging in the brook or the
      workshop; the workshop's roof opens and closes and the cottage is untouched; the yard takes a chest and gives it
      back; four kinds of tree; no bare primitive props and no default cube. The cottage cutaway check now finds the
      cottage by name (there are two cutaways). **Full run: 490 checks, RESULT: PASS.**
- [x] Budgets: **527 renderers (572 with every crop ripe), 227 shadow casters** — down from 788 / 828 / 389.
- [x] Tools: `Documentation/Tools/compile_outside_unity.py`; requests `CozyQuestHomestead`, `CozyQuestPrimitives`,
      `CozyQuestStarterCheck`, `CozyQuestUiHomestead` (see AGENTS.md).
- Limits (honest): the cottage's walls are still soft boxes on flat materials; no textures or normal maps anywhere
  (colour lives in vertices); the ground is flat; the brook can't be fished and holds no fish; furniture can be placed
  over water (already true of the pond); the workshop's bench is scenery, not a working station; the streamed world has
  no birches or willows yet. Old saves load; a stump saved for a tree that made way is skipped.
- [ ] Manas to judge the look in the Game view.

## Every furnishing at work, and a sound for everything — 2026-09-26

Manas (in Thai): put in all the sound effects — animals, things, how each appliance works; and every craftable must
have its own use: a stove, what is it for, what must be put in it to use it — not just stand there for show.

- [x] **What every piece does** (`FurnitureUses`, one line per piece; `FurnitureInstance` runs it in village minutes,
      so sleeping catches it up; saved per piece in `FurnitureState`): 48 **stations**, 40 **stores**, 12
      **planters**, 23 **lights**, 9 seats, 4 beds, 4 animal homes, and 60 pieces with an action of their own. The play
      check fails any piece that does nothing. {Use} **uses** a piece; **holding {Use} picks it up** (a store must be
      emptied first; a travel trunk packs its contents; expedition chests share one store).
- [x] **Stations make things from what is put in** (`Workshop`, 66 recipes; `FurnitureWindow`): pick a recipe, make
      one or five; what it needs is taken from the bag and from any store within 6 m; fire stations burn wood or
      charcoal put in their fire and wait without it (a woodpile nearby tops them up); what they make waits to be
      collected. The campfire grills fish, bakes potatoes and pops corn; the sawbench makes planks; the kiln bricks,
      pots, charcoal, glass and jars; the forge iron from ore; the spinning wheel thread, yarn and rope; the loom cloth;
      the ovens bread and pies; the churn butter; the barrel sauerkraut and kimchi… Each piece's description (card and
      window) is made from its line (`FurnitureText`) and lists what goes in.
- [x] **69 goods** (`Goods`, bag keys `goods.<id>`, each with its own model and picture, `VillageBuilder.Goods.cs`):
      materials, produce, meals and drinks, with prices. **New materials from the land**: ore from rocks (pickaxe),
      clay and sand dug with the shovel, eggs, wool and milk from animals, honeycomb, mushrooms, apples, fireflies.
- [x] **Furniture from tier 2 is made near a bench** (simple workbench, carpenter's bench, joiner's table) and takes
      planks and, later, its category's material (nails, iron, bricks, rope, cloth, cut stone, glass, dye, then tiles
      and dyed cloth). Crafting also draws on stores within 6 m.
- [x] **Buffs** (`PlayerBuffs`, a card under the clock): meals make you well fed (faster), a bed rested (harvests a
      star better), a wash or bath fresh (creatures let you closer), tea, the totem or the stars lucky (fish bite
      sooner and better), the sharpening wheel sharp (fewer blows). Food is eaten with a click in the bag, or at a table
      where it lasts longer.
- [x] **Everything else a homestead does**: planters grow real crops; hens, sheep, goats and rabbits eat feed and give
      eggs, wool, milk and manure; hives honeycomb; lamps light at dusk and burn oil, candles, wood or fireflies (drawn
      without flame when out); beds sleep you anywhere; seats make time pass six times faster; paths are quicker and
      sound like wood or stone; the delivery crate sells overnight; stalls buy; the notice board takes market orders;
      the quest board wants a creature; the mailbox brings a letter each morning; the lockbox keeps savings; signposts
      are named on the map; the survey tripod finds a hoard; the writing desk saves; sprinklers, scarecrows,
      pollinators, awnings, spice racks and troughs help what is round them; birdhouses and hives draw wildlife; comfort
      lengthens a night's rest. See `Documentation/HOMESTEAD_CRAFTING_CATALOGUE.md` (every piece, in the game's words).
- [x] **A sound for everything** (`VillageSoundBank`, 63 effects and 16 loops; `FurnitureAudio` plays the four nearest
      working stations where they stand): chests, drawers, coins, pages, the knife, pots, the oven door, the anvil, the
      bell, chimes, the clock, the mailbox, eating and drinking, lighting and snuffing, the bath; the fishing cast, plop,
      reel and splash; the pickaxe on stone and rocks breaking; building; hens, the rooster, sheep and goats; crows,
      doves, the woodpecker, ducks, squirrels, cicadas, crickets, bees, fish jumping; a night bed of crickets. All CC0:
      96 more Freesound sources (checked one by one on their pages, credited in the README) and Kenney's RPG Audio,
      Impact Sounds and UI Audio packs (licences kept). The music box plays Brahms (public domain).
- [x] **Text in all seven languages**: about 420 new keys (prompts, windows, descriptions, 69 goods, 8 letters, 10
      tips, 6 stories); fonts re-cut.
- [x] Save version 5 (what each piece holds and does, the homestead, buffs); version 2–4 saves load.
- [x] Full play run: **480 checks, RESULT: PASS** (was 427). New: every piece has a use and says it; the campfire
      grills a fish only with wood, burns and glows while it does, crackles, and opens its window; a chest keeps a
      stack; crafting draws on a chest nearby; a tier-2 piece needs a bench; the crate sells overnight; a planter grows
      and gives carrots; hens lay, a hive and a log produce; a lamp lights at dusk; a chair, a bed and its rest; wash,
      totem and sharpening (a rock splits in fewer blows); the gate; a stall, the lockbox, a letter, a named sign, a
      hoard; a path; picking up with contents; trunks and shared chests; and every sound present.
- Budgets: 788 renderers in the village (828 with every crop ripe), 389 shadow casters (placed furniture is one
  renderer a piece, and the checks leave none behind).
- Limits: animals are in their homes' models, not walking about; lamps' point lights are small and shadowless; the
  planter crop is drawn with `Graphics.RenderMesh` (no shadow of its own); the quest board asks only for bugs and fish.

## Furniture that looks like itself, a CRAFT page by category, and wildlife that keeps out of things — 2026-09-26

Manas: the crafted things should each have their own look; the CRAFT page should be split into categories you can
choose between; and some animals sank into the ground or ran through things, which should not happen.

- [x] **200 furnishings, each modelled on its own** (`VillageBuilder.Furniture.cs`, `.FurnitureKit.cs`,
      `.FurnitureDesignsA`–`D.cs`): Codex's pass drew all 200 from 12 shared shapes built of primitive cubes and
      cylinders (3–7 renderers a piece). Now every piece is its own `Sculpt` model in the village's storybook style
      (soft planks a shade apart, turned legs, casks, laid stone and brick, cloth, pointed flames, warm lamps, plants),
      carrying what it is for: parcels on the delivery crate, warp and cloth on the loom, dyed lengths over the dye
      table, a kettle on the iron range, beans up the trellis, a hen by the coop. One mesh each, baked into
      `Furniture/Furniture catalogue.asset` with a picture rendered from it (`Textures/Icons/Furniture/`); a placed
      piece is one object and one renderer. Beds are 1 × 2, big builds 2 × 2 (`Furnishings.Sizes`); arches, pergolas,
      pavilions, paths, rugs, steps and hanging things are walked through (trigger colliders, still picked up with E).
      Placing shows a see-through ghost, green where it fits, red where it does not. The 12 shared icons are gone.
- [x] **The CRAFT page by category** (`CraftCategory`, `CraftPanel`): twelve tabs with pictures along the top —
      Tools, Fishing, Farming (fertiliser and the garden furniture), Storage, Workshop, Cooking, Home, Outdoor, Lighting,
      Decor, Utility, Advanced — then the chosen category's cards, 15 to a page, with its name and count. The page
      number now shows (it was placed off the top of the panel).
- [x] **Text in all seven languages**: the 200 furniture names, the category names and descriptions, and the placing
      messages were English in code; they are now 230 keys in every language file. Fonts re-cut.
- [x] **Wildlife keeps to the ground and out of things** (`Wildlife`, see `Documentation/WILDLIFE_BEHAVIOUR.md`):
      creatures stand on what is under them (floors, the pond's raised bank, which has no collider, so
      `FishingWater.BankHeight` gives its profile) instead of a fixed ground level; every hop and step is swept
      against solid things with a body the creature's size, fleeing tries other ways round, a fox leaves prey behind a
      fence alone; birds' flight arcs climb over roofs or go elsewhere; insects never enter solids or the ground; fish
      only take goals they can reach without crossing the bank; and ground creatures only appear on clear spots (the
      check caught a snail appearing inside the bee stand by the kitchen garden).
- [x] Fixed on the way: runtime `GetComponent() ?? AddComponent()` (a Unity null slips past `??`) in the furniture
      preview and `FurniturePlacement.Ensure`.
- [x] Full play run: **427 checks, RESULT: PASS** (was 401 before Codex's furniture pass, which had not been run in
      Unity; this is its first validated run). New: every furnishing has its own model and picture and fits its
      footprint; the bag shows each one's picture; a placed piece is one renderer; an arch is walked through; the 12
      category tabs, every recipe under exactly one, a category a page at a time; a frog sits on the pond's raised
      bank; a rabbit fleeing straight at the garden hedge and a fox behind it stop at the hedge; and, watched every
      frame by the pond and at the hedge, no creature is ever under the ground, inside something solid, or a fish out
      of the water. Codex's furniture save check could not pass as written (it asked a piece that the restore had
      replaced) and is fixed.
- Budgets: 788 renderers in the village (828 with every crop ripe), 389 shadow casters.
- Limits: furniture is placeable and decorative only; storage, stations and cooking are still to come (see
  `Documentation/HOMESTEAD_CRAFTING_CATALOGUE.md`). Chunk bushes have no colliders, so animals go round them by the
  layout rather than by physics. Creatures still do not collide with each other.

## The streamed world: 512 m of chunks round the village — 2026-09-25

Manas (spec, in Thai): chunk streaming. The world is 512 × 512 m in 8 × 8 chunks of 64 m. The player crosses them
seamlessly, and only the 3 × 3 round them is loaded. Every chunk supports farming, felling, rock breaking, building
and the homestead flag, so the player can settle anywhere, not only in the village. Nothing that exists may break.
Avoid masses of GameObjects. Save only the player's changes. Old saves must load. Chunk ids must be stable. R goes to
the claimed flag even in another chunk. Keep the storybook art direction.

Handoff: **`Documentation/WORLD_STREAMING.md`**.

- [x] **The grid** (`WorldGrid`): the village is chunk (0, 0); chunks −4…3 each way; world x and z −288…224. Ids are
      `chunk_{x}_{z}`, and resources inside are `chunk_{x}_{z}/tree_{cell}` or `/rock_{cell}`, fixed by coordinates,
      so the world can grow by zones later.
- [x] **Streaming** (`WorldStreamer`, `WorldChunk`): the 3 × 3 round the player loaded whole, one chunk built a frame,
      those left behind released after 3 s into a pool. The ring out to 5 × 5 is drawn from afar in **one renderer**
      (ground and low-poly trees), so the land never ends. A teleport (`Prepare`) loads the ground first.
- [x] **What grows** (`ChunkLayout`, from each chunk's seed): drifts of woodland that open into meadow round the
      village and close into forest at the world's edge; broadleaves in the village's three greens and three autumn
      crowns, and firs; bushes (one with berries); rocks; drifts of daisies, pink campion, cornflowers and buttercups;
      tall grass tufts; pebbles; patches of clover and sun-dried grass. Past the edge, wooded hills, behind a wall.
      The meadow's walls and the old painted "outer meadow / woodland" are gone. The ground matches the meadow exactly
      at its edge.
- [x] **Cheap to draw**: a near chunk is 3 renderers (ground, grass, one flora mesh with trees, stumps, bushes and
      rocks); trees and rocks are pooled colliders. A tree or rock being struck is lifted into its own model to shake
      and fall. Village renderers 787 (was 762), 827 with every crop ripe (was 802), 388 shadow casters.
- [x] **The woods never hide the wanderer**: the wild trees' shader (`Wild foliage`) thins them out in a soft dither
      between the camera and the player.
- [x] **Everything works out there**: the sickle, hoe, seeds and can on wild ground (`GroundTile`); the axe on wild
      trees (`IChoppable`, `ChunkTree`: shakes, topples, stump, regrows in 3 days); the pickaxe on wild rocks (regrow
      in 2); building and the homestead flag on any loaded ground; R to a flag in a far chunk; wildlife anywhere on
      loaded ground; the map centred on the player's chunk, covering the loaded 3 × 3.
- [x] **Saving** (version 3): only the player's changes out there, by id (`worldIds`, `worldDays`, `worldLayout`),
      and only until they grow back. Cut grass, plots, blocks and the home are saved as before, in world space. They
      are restored before the player is placed, so the chunks grow as they were left. **Version 1 and 2 saves load.**
- [x] Two old bugs the open world exposed are fixed. When the plot pool grew past 24, the new plots were copies of a
      sown plot, so they came up already growing. And loading a save with more plots than the scene starts with
      dropped the extra ones.
- [x] Full play run: **399 checks, RESULT: PASS** (42 new). They cover walking over a border with the next chunks
      loading and the old ones unloading; farming, felling, mining, building and claiming a flag 143 m from the
      village; R taking the player there; the chunk grown back as it was left after going away; regrowth; the world's
      edge; world changes saved by id and loaded; a real version-2 save loading. The meadow-boundary check became
      "walking east off the meadow carries on onto the wild ground".
- Limits (see the handoff): flat ground inside the world; no water out there; bushes cannot be removed; birds perch
  only on village trees; the map shows the loaded 3 × 3, not the whole world; the village's own orchard trees do not
  thin out.

## Wildlife, more tools, and the minimap's side — 2026-09-25

Manas: a setting for which side the minimap is on (left by default); animals: fish to see in the water, insects,
birds, "a hundred kinds to start"; whether AGENTS.md says what has been built, for other AIs; and more tools to craft,
"complete", like a pickaxe for breaking rocks.

- [x] **Minimap side**: Settings has a fifth tab, **DISPLAY**, with Left / Right for the minimap (kept for next time;
      left unless chosen). The hammer's palette moved under the date card so a minimap on the left never meets it.
- [x] **Wildlife** (`Wildlife`, `CreatureCatalog`, `VillageBuilder.Wildlife.cs` and `.Creatures.cs`): **100 kinds** —
      the 25 fish of the pond, 30 birds (songbirds, owls, swallows and swifts, a kestrel, a hummingbird, mallards and a
      swan on the pond, a heron in the shallows, a kingfisher), 35 insects (12 butterflies, 3 moths, bees and a hoverfly,
      dragonflies and damselflies, beetles, a firefly, grasshoppers and crickets, a cicada, a water strider, a mayfly, a
      snail, a caterpillar) and 10 small animals (rabbit, squirrel, hedgehog, frog, toad, pond turtle, mouse, fox, bat,
      lizard). Each has its hour and seasons, where it lives and how it moves (21 body plans, 1–4 frames each, an icon).
      A few of each group are about round the wanderer at once, chosen from the kinds that are out; they come and go
      gently and move on after a minute or two. Fish swim under the pond's surface (the kinds that bite then) and now
      and then leap; songbirds hop and peck and fly to the treetops when you come close; butterflies land on flowers;
      dragonflies dart over the water; rabbits and frogs hop away; fireflies glow at night; moths gather at the lamps.
      They are drawn with `Graphics.RenderMesh` (no scene objects, nothing added to the renderer count). The first
      close sighting of a kind says so on the tool line ("Spotted: Kingfisher · 12 of 100 kinds seen"); the kinds seen
      are saved.
- [x] **The pond** is deeper (water 10 cm over its bed, bank raised a little, clearer in the middle) so fish show.
- [x] **More tools** (`ToolKind.Pickaxe`, `Shovel`, `BugNet`, `Lantern`): the **pickaxe** (a starting tool, slot 8)
      breaks rocks for stone — the hammer no longer does and says so; the **shovel** digs a square of meadow once a day
      for worms, a stone or now and then a few old coins (the dug squares are saved); the **bug net** sweeps up the
      insect in front into the bag (`bug.<id>`, with its picture); the **hand lantern** hangs from the hand with its own
      light, brighter at night, {Tool} puts it out and lights it. All four are craftable; the CRAFT tab is now 5 × 4
      (18 recipes). Each has its model, icon, dropped model, sounds and a swing checked by the pose review.
- [x] **AGENTS.md** now opens with a map of every system (scripts, data, builder file), the install order, and
      checklists for adding a tool or a creature.
- [x] Text: 111 new keys in all seven languages (75 creature names, the tools, messages, the display tab); fonts re-cut.
- [x] Full play run: **357 checks, RESULT: PASS** — the hammer refusing rocks and the pickaxe breaking one; the
      shovel, net and lantern crafted; a dig turning something up and the square refusing a second dig; the lantern
      lit, out, lit; 100 creature kinds complete; the net catching a butterfly into the bag and noting it seen; wild
      things round the wanderer on a summer morning and fish in the pond; the DISPLAY tab and the minimap moving
      corner; and the kinds seen and squares dug surviving a save and load. The pose review is clean with the pickaxe,
      shovel and net.
- Notes: creatures do not collide with anything and walk under roofs; a bug in the bag is a keepsake for now (no shop
  buys it yet). The net's sweep is the sickle's, so its handle is short below the fist.

## Reactive wildlife — 2026-09-25

- [x] **Shared disturbances:** tools and falling trees call `Wildlife.Alert`, so nearby birds, insects and small
      animals react to an axe blow or a tree toppling without either the tree or a future NPC needing species-specific
      code. Fish are deliberately left to their water behaviour.
- [x] **Perching follows the branch:** a songbird retains a local point on its chosen village-tree crown. The crown's
      wind sway now carries the bird with it; if that crown disappears while the bird is perched, the bird flies away.
- [x] **Instincts:** the creature catalogue has `CreatureInstinct`. Rabbits, squirrels, mice, frogs and toads are prey;
      hedgehogs and turtles forage; foxes hunt nearby prey unless the player is too close, then flee. Old catalogue
      assets use an id-based fallback until the next creature-catalogue rebuild. See `Documentation/WILDLIFE_BEHAVIOUR.md`.
- [x] **Validation:** full Unity play-mode run: **401 checks, RESULT: PASS**. It includes the current wildlife roles
      and a nearby tool-impact alert, as well as the existing village, farming, economy and streamed-world checks.

## Homestead crafting and wildlife audio plan — 2026-09-25

Manas: the craft menu must eventually make real settlement furniture -- storage chests and cupboards, cooking stations,
fuel stacks, utilities and decorations -- and animals should eventually sound alive.

- [x] **100-item crafting catalogue:** `Documentation/HOMESTEAD_CRAFTING_CATALOGUE.md` defines the original CozyQuest
      furniture/utility backlog, grouped by function and unlock order. It records the required data, placement,
      streaming, save, menu and validation foundation, and a 12-item vertical slice to make first. Furniture must be
      placeable at any legal settlement location, not only by the village cottage or active return-home flag.
- [x] **Wildlife sound handoff:** current sound remains meadow/breeze ambience only; there are no individual animal
      calls yet. The catalogue documents a low-cost positional system for eight animal sound groups, appropriate to
      the `Graphics.RenderMesh` wildlife renderer. `WILDLIFE_BEHAVIOUR.md` links to it.
- [ ] **Next implementation:** fix backpack-to-hand transfer, then build the delivery crate, small chest, simple
      workbench and campfire as the first storage/placement/crafting slice. Do not attempt all 100 recipes in one UI
      pass.

## The map: minimap and M — 2026-09-25

Manas: add a minimap, and M to show the map on screen.

- [x] Code (`WorldMap`, `VillageBuilder.Map.cs`): a "Map camera" straight down over the village (orthographic, 52 m
      across, shadows and post-processing off, sunbeams and particles left out) draws into a texture **twice a second,
      and only while a map is on screen**, so built houses, fields and felled trees show as they are. A round
      **minimap** in the bottom-right corner (wooden ring, N badge) shows 26 m round the wanderer, north up, with a red
      arrow for the wanderer and a flag for the homestead; it steps aside while a window is open. **{Map} (M, new
      control, in Settings and How to play)** or a click on the minimap opens the whole village large, with named pins
      for the cottage, the kitchen garden, the mine, the well, the market and the pond, the homestead flag and the
      arrow; M or Esc closes it. It does not open in the middle of a cast or sleep. Text in all seven languages.
- [x] Baked into `SampleScene` (wanderer rebuild) and checked in the UI review (`map-minimap`, `map-open`,
      `map-open-th` in `Library/CozyQuestUi`).
- [x] The saved scene had no coin purse on the wanderer and no order board at the market (M3 adds them only in the full
      Build, which resets the layout), so buying at the stall failed in play. `InstallEconomyParts` (run with the craft
      install on every rebuild path) now adds just those two, in place.
- [x] Full play run: **334 checks, RESULT: PASS**, with the map (camera straight down drawing into a texture, redrawn
      twice a second while shown, the minimap following the wanderer north up with the arrow in the middle and facing
      east when the wanderer does, M opening the whole village with 6 named places and the arrow where the wanderer
      stands, M and Esc closing it), Settings with 17 controls, and the M3 economy checks (order delivered for 27 coins,
      a homestead claimed, coins, orders and home saved and loaded). One earlier run failed once on "A second harvest
      stacks on top of the first" (the kitchen garden, a timing flake) and passed on the rerun.

## M3 — Economy and player-settled homesteads — 2026-09-25

Manas: the starter village must not be the only place a player can settle. Players should be able to build and farm
throughout open meadow, choose their own home point, and have a reason to use crops, timber, fibre and later fish.

- [x] **Coins and market orders** (`PlayerWallet`, `MarketOrders`): a coin purse starts at 40 coins and does not use a
      bag slot. The market order board at Willowmere asks for one crop or basic material at a time; deliver the full
      order with {Use} to earn coins and post the next order. The first order is turnips, so the loop is readable on a
      fresh save. Orders later rotate across the crop catalogue and wood/fibre.
- [x] **Paid supplies** (`SeedWindow`): seed handfuls, bait and fertiliser now show their price and charge coins. A
      failed purchase because there is no tool slot or bag room refunds the price. An older save receives the starter
      purse during migration.
- [x] **Homestead flag** (`homestead_flag`, `SettlementMarker`, `BuildWorld`): build the flag on any legal open meadow
      cell, then use it to make it the active homestead. {Home} returns beside that flag; the village remains a place
      to visit, not a forced permanent base. Removing the active flag falls back to the original arrival point.
- [x] **Expandable meadow plots** (`MeadowFarming`): the 24 baked plot objects are only the initial pool. It grows in
      batches as fields expand, so a player is not limited to a single garden patch.
- [x] **Stable resource identities** (`PersistentWorldId`, `SaveGame` version 2): trees and rocks save by authored id,
      with position matching retained solely for loading old version-1 saves. Moving scenery in an art pass therefore
      no longer risks restoring a stump or broken rock to a nearby wrong object.
- [x] **Validated 2026-09-25 (Claude Code run, 334 checks PASS)** after the purse and order board were installed in place
      (see "The map" above). Original note: `VillagePlayCheck` now covers a completed market order, a freely chosen homestead tile,
      return-home behaviour, and save/load of coins, delivery progress, and the homestead. `CozyQuestBuild.request`
      and `CozyQuestCheck.request` are waiting for the currently open Unity editor to leave its paused Play session and
      refresh its assets. Do not mark M3 validated until `Library/CozyQuestValidation.txt` records the new result.

## Building, crafting, fishing, and a new well — 2026-09-25

Manas: a hammer tool that builds houses, from ready-made plans or block by block; a CRAFT tab in the bag for tools and
other things ("look at other games for what is needed"); a renovated "บ่อน้ำ"; and fishing with a rod that needs bait,
many kinds of fish, each caught at 1–5, and different baits for different kinds of fish.
Interpretation: "บ่อน้ำ" is the village well (the Thai text already calls it that), so the well was rebuilt, and a new
**pond** was added for fishing, since a well is no place to fish.

- [x] **Hammer** (`ToolKind.Hammer`, slot 6; `BuildTool`, `BuildWorld`, `BuildPanel`): 14 one-metre blocks — plank and
      stone floors, log, plank and stone walls, a window with a flower box, a door (two cells, opens with {Use}), thatch
      and tiled roof slopes, a thatch ridge, stairs, a fence, a post and a lantern that lights up at night — and 4 plans
      that build a whole house at once: garden hut (4 × 4, thatch), log cabin (5 × 5, thatch with a ridge), stone house
      (6 × 4, tiled, a lantern by the door) and a fenced pen. A palette on the left of the HUD shows them (dimmed when
      the bag cannot pay) with the chosen one's cost as have / need. The pointer aims (the ground, or the face of a
      block to build onto); a see-through ghost is green where it fits and red where it does not; {Tool} or a left
      click builds and pays from the bag; right click or {Remove} (new control, V) takes a block down for its cost back;
      {Pattern} next block, {Rows} turns it. Blocks need something under or beside them; not on lanes, buildings, props,
      the pond or tilled soil. Under a roof, everything above head height hides so the camera sees in. Blocks are one
      merged mesh per 8 × 8 patch and level, with a collider each; building clears the grass and tucks bushes away.
- [x] **Materials**: stone from 7 **rocks** about the meadow (three hammer blows, 4 stone, back two days later); trees
      now **grow back** from their stumps after three days.
- [x] **CRAFT tab** (`CraftPanel`, `Recipes`): BAG and CRAFT tabs down the left edge of the bag. 14 recipes: fishing
      rod, hammer, hoe, axe, sickle, watering can; corn, dough, fly, cut, berry and glow bait; growth and quality
      fertiliser (the quality one uses a fish). A card per recipe, the chosen one's picture, description, what it needs
      (green or red, have / need) and a Craft button.
- [x] **Fishing** (`ToolKind.FishingRod`, slot 7; `FishingRod`, `ReelGame`, `ReelPanel`, `FishCatalog`): face water
      and {Tool} casts (a bait goes on the hook); the float lands, and when it dips {Tool} strikes; then hold {Tool} to
      keep a green zone on the fish on a bar beside the wanderer while a meter fills. **25 fish in 6 families** (common,
      bottom feeders, carp, surface feeders, predators, rare), each with difficulty 1–5, a size range, a time of day and
      seasons; **8 baits**, each drawing its own families (worm, cricket, fly, corn, dough, cut, berry, glow). A catch is
      1–5 stars by size, plus one for a perfect fight, shown on a catch card. Worms come from tilled soil and the
      stall, crickets from cut grass, the rest are crafted. {Pattern} changes bait.
- [x] **The pond**, east of the well: water with depth in its colour and a new `Pond water` shader (sky, ripples,
      glints), a muddy bank, river stones, reeds and cattails, lilies, and a plank dock with rope rails. Walled off with
      invisible colliders; the can fills there too.
- [x] **The well**, rebuilt as one crafted model (fitted-stone wall, capstone rim, water, posts, shingled roof,
      windlass, rope and bucket) and now solid to walk round.
- [x] **Saved**: every built block, broken rocks, when trees were felled, and the bait on the hook.
- [x] Seven languages: 138 new keys in every file (fish, baits, blocks, plans, recipes, messages); the CJK, Korean and
      Arabic font subsets were cut again for the new characters.
- [x] Full play run: **321 checks, RESULT: PASS**, including crafting flies and a hammer, refusing cut bait without a
      small fish, three blows breaking a rock for 4 stone and its return, building a wall that stops the wanderer,
      refusing a block in mid-air, taking it down for its wood back, a fenced pen built from its plan for its full cost,
      every fish and bait complete, baits drawing only their families, the moonfish at night and the pike in autumn,
      no cast away from water or without bait, a worm on the hook, a bite, a fight and a fish in the bag, the can
      filled at the pond, and the built pieces and the broken rock back after loading. The pose review has no tool
      passing through the body, the hammer and the rod's cast and hold included.
- Notes: building ignores the meadow's decorative bushes (they give way) but not its lanes and buildings. Standing
  under a roof hides upper floors of every building within 14 m, not only the one you are in. Fish are not sold or
  eaten yet (there is no shop or cooking), and a caught fish only feeds cut bait and quality fertiliser.

## Days, seasons, better farming, saving, and seven languages — 2026-09-25

Manas: soil moisture that falls over time; fertiliser for speed or quality; 3–5 growth stages; harvest quality 1–5
stars; days, seasons, day and night; saving and loading. And: should the text be in separate language files? He wants
Thai, English, Chinese, Korean, Japanese, Russian and "Dubai" (taken as Arabic), with a setting to change language.

- [x] **Time** (`VillageClock`, on the "Village clock" node): ten village minutes every seven seconds (a day is about
      17 minutes), 28-day seasons, four seasons a year. The game starts on spring 1, year 1, at 9:00. The HUD shows the
      date and time under the place card. Everything that grows or dries uses `VillageClock.DeltaMinutes`.
- [x] **Day and night** (`VillageDaylight`): the sun rises at 6, is highest at noon and sets at 6; mid-afternoon is
      the approved golden-hour pose. Dawn and dusk are warm; at night a pale blue moon lights the village, the sky and
      fog go deep blue, a night grade cools the picture, and the lanterns and cottage lamp burn brighter. Sunbeams show
      only while the sun is up.
- [x] **Seasons**: the grass, the meadow and (half as much) the leaves take the season's colour through a new
      `_Seasonal` amount on the Storybook lit shader: fresh green in spring, as painted in summer, ochre in autumn, pale
      frosted blue-grey in winter. Summer dries soil fastest (18 h), winter slowest (34 h).
- [x] **Sleeping**: a bed in the cottage (the bench moved to the front of the table). {Use} on it fades out, lets the
      night pass (crops grow and soil dries as it would have), wakes at 6:00 the next day and auto-saves.
- [x] **Soil moisture** (meadow plots): watering fills it; it drains over the day. A crop grows only while the soil
      has water, so it is watered about once a day. The soil darkens with its moisture; the prompt shows it.
- [x] **Fertiliser** (`ToolKind.Fertiliser`, from the seed stall's new Supplies tab): growth fertiliser makes a crop
      grow half as fast again; quality fertiliser adds stars. One per plot, worked in with {Tool} (patterns apply),
      lasting until the crop is picked.
- [x] **Growth stages**: quick crops show 3 (sprout, young, ripe), roots and cabbages 4, anything that flowers first 5
      (sprout, small, young, in flower, ripe): tomatoes and peppers flower yellow, aubergines lilac, runner beans red,
      gourds carry big yellow blossoms, corn a tassel, the sunflower a bud.
- [x] **Growing time in days** (1.5 to 5.5), and **seasons per crop** (shown as four coloured dots on each seed card).
      Out of season a crop grows at half speed (a quarter in winter) and a star lower. Every season, winter too, has
      crops of its own.
- [x] **Quality, 1–5 stars**: one plus up to two for care (never left dry), 1.5 for quality fertiliser, half for the
      right season (one less out of it), and a little luck. The bag keeps crops by id and stars (`carrot@4`), shows the
      stars in the satchel card, and a slot's picture stays the crop's.
- [x] **Save and load** (`SaveGame`, JSON in `Application.persistentDataPath/Saves`): an auto-save every morning after
      sleeping, and three slots, from a new SAVE tab in Settings (with New game). A save keeps the date and time, where
      the wanderer stands and faces, the bag, quick slots and backpack (with the can's water and seed crops), what is
      worn, the meadow (cut grass, every plot with crop, growth, moisture, fertiliser and care), the kitchen garden,
      felled trees and things left on the ground. Loading reloads the village and puts it all back.
- [x] **Languages: yes, one file per language** (`Assets/CozyQuest/Resources/Languages/<code>.txt`, `key = text`):
      English (the source, 376 keys), Thai, Simplified Chinese, Japanese, Korean, Russian and Arabic, every key in every
      file. No player-facing text is written in code any more: scripts ask `Lang.T` / `Lang.F`, fixed labels carry a
      `LocalizedText`, crops and clothes are named by id. A LANGUAGE tab in Settings lists each language in its own
      script and switches the whole game at once; the choice is kept.
- [x] **Typefaces**: Nunito (English, Russian), Mitr (Thai), Noto Sans SC / JP / KR (cut to Bold and to the
      characters the languages need, 1.1 MB, 1.0 MB and 0.5 MB) and Noto Sans Arabic; every face falls back on the
      others and on a tiny symbol face for ★. `UiFonts` swaps every label to the language's face in the same weight.
- [x] **Arabic** (`ArabicText`): letters joined into their contextual forms (and lam-alef), each line laid out right
      to left with numbers, key names and Latin kept in order, lines broken to the label's width before reversing,
      rich-text tags kept, and labels aligned to the right.
- [x] Full play run: **292 checks, RESULT: PASS**, including every language file complete with matching {…} slots, the
      game switching to Thai, Arabic (joined letters), Chinese, Japanese, Korean and Russian and back, each in its face;
      moisture draining and growth stopping when dry; fertiliser speed and stars; a carrot through all 4 stages to 5
      stars; a neglected crop at 1–2 stars; out-of-season half speed; the clock rolling from winter 28 into the next
      year; noon versus night light; sleeping to 6:00 with an auto-save; and saving, reloading the village and finding
      the clock, the wanderer, the bag, the can, every plot and the stumps as they were.
- Notes: legacy UI text cannot position Thai tone marks exactly (GPOS), so a tone mark over a tall vowel can sit a
  little high; the text stays readable. The crop catalogue is now about 26 MB (more stages). Tree colours do not change
  with the season, only their tint.

## A hundred crops, and watering — 2026-09-24

Manas: many kinds of vegetable seed, about 100; add watering, with a watering can that has to be filled at the well.

- [x] **100 crops in 8 kinds** (`CropCatalog`, built by `VillageBuilder.Crops.cs` into `Assets/CozyQuest/Crops/`):
      roots 15, leafy greens 13, cabbages 12, fruiting 15, gourds 12, beans and peas 12, grains 10, herbs 11. Each
      has its own model at three stages (sprout, young, ripe), the produce that swells on it, one of it on its own
      (its icon, and how it lies when dropped), a growing time (26 to 90 s of watered growth) and a harvest size.
      Every crop is described by what is picked (root, bulb, head, pod, cob, ear, gourd...) and how the plant grows
      (rosette, fronds, bush, vine, tall stalk, herb, grass), in its own colours. The turnip, beet and cabbage keep
      their first models; the turnip stays the starter crop and keeps its name, so saved bags still match.
- [x] **Seeds by crop**: a seed pouch knows its crop (`ToolStack.crop`). Pouches of different crops take their own
      slots; the same crop joins up. A pouch in the hotbar or bag shows the pouch with the crop's picture in its
      corner. Harvesting gives the crop by name and one seed of the same crop back.
- [x] **Seed stall**: the market stall now has a rack of seed packets; **E** there opens the seed window (a tab for
      each kind, a card for each crop with its picture and how many seeds you carry). Clicking a card takes a handful
      of 5 seeds. No money yet.
- [x] **Watering** (`FarmPlot.needsWater` on the meadow plots): a sown plot grows only while its soil is wet, and
      drinks it dry at each stage (34% and 70%), so a crop is watered three times. Wet soil is drawn darker. The raised
      beds in the kitchen garden are unchanged.
- [x] **Watering can** (`ToolKind.WateringCan`, a starter tool, slot 5, holds 20 waterings, kept in the bag like the
      sickle): carried upright by its back handle; **F** lifts it, tips it over the soil in front until water runs
      from the rose (a spray of drops that stop at the ground), sways it across the rows and sets it upright again.
      It waters every dry plot the farming pattern covers, one water each, when the water reaches them.
- [x] **The well** fills it: **F** with the can while standing at the well, or **E** at the well ("Press E to fill
      the watering can · 3/20"). Recorded pour and fill sounds (CC0, credited in the Freesound README).
- [x] Also: a failed tool use now waits only a moment before the next press (it used to wait the whole swing); an
      empty can can still be taken out; nothing in the world offers a prompt while a window is open.
- [x] Full play run: **246 checks, RESULT: PASS**, including: the catalogue has 100 complete crops in 8 kinds; the
      seed stall opens on the roots and each tab shows its own kind; a card gives 5 carrot seeds in their own slot,
      marked with a carrot; carrots sow a carrot plot and do not grow dry; an empty can pours nothing; the tool key and
      E at the well fill it; watered at each stage the carrots ripen with their own roots and give carrots and a seed
      back; a dropped carrot lies as a carrot; the can never passes through the wanderer. Pose review is clean.
- Size: the catalogue asset is about 18 MB (500k vertices, stored compressed). All meadow plots ripe: 808 renderers.

## Grass, the sickle and fibre — 2026-09-24

Manas: grass on the ground should stop a plot being placed until it is cleared; add a sickle to clear it, and
clearing grass gives fibre.

- [x] **The meadow is grass until it is cut** (`MeadowFarming.Grassy`, cut ground kept as 0.3 m cells, so a square
      cut on the grid is exactly the square the hoe then tills). The hoe refuses a grassy square: its outline shows
      terracotta and the tool line says "Grass in the way: cut it with the sickle first."
- [x] **Sickle** (`ToolKind.Sickle`, a starter tool, slot 4): a short leather-bound handle and a thin steel crescent,
      held one-handed. Its stroke (`VillageWalkAnimation.SickleKeys`) winds back to the right, then the body bows
      and turns through a low, flat sweep in front from right to left, the crescent leading forward-left, clear of
      the legs and body. The grass falls as the blade passes (not when the stroke starts), with a spray of green
      clippings and a pluck-and-rustle sound. It uses tidy rows and the farming patterns, like the hoe.
- [x] **Fibre**: 1 for a cut square, 2 for each tall tuft on it, 1 for each wildflower, into the bag (icon and a
      dropped-bundle model too).
- [x] The sickle is kept **in the bag**: too short for the back, and at the hip a swinging arm catches it. Taking
      it out or putting it away, the hand goes to the top of the worn bag and the sickle grows out of it or shrinks
      into it; picked up from the ground, it goes into the bag the same way.
- [x] Fixed on the way: widening the saved quick slots to ten stored the empty ones as default hoes (Unity cannot
      save an empty slot in that array), which gave seven hoes. The builder now saves one of each tool with no gaps.
- [x] Full play run: **221 checks, RESULT: PASS**, including: starter sickle owned, no tool (sickle included) ever
      passes through the wanderer, grass refuses the hoe (terracotta), the sickle cuts at the blade (2 fibre), the
      hoe then tills. Pose review has the sickle stroke with no clipping.

## Farming patterns — 2026-09-24

Manas: let the number of plots made at once be chosen — 2, 4, 8, 12 — and whether they run across or ahead, in
how many rows.

- [x] **Patterns** (`PlayerToolbelt.Patterns`, kept in PlayerPrefs): 1, 2 × 1, 1 × 2, 2 × 2, 4 × 1, 1 × 4, 4 × 2,
      2 × 4, 6 × 2, 2 × 6, 4 × 3, 3 × 4 (across × ahead). A pattern starts at the square in front and runs the grid
      direction the wanderer faces most, centred across. The hoe tills every square that can be tilled with one
      stroke (only the first must be within reach); the seeds sow every bare plot in it, a seed each. Each square
      has its own cream or terracotta outline, and the tool line says "Till 6 of 8 plots · 4×2 (Q) · rows on (T)".
- [x] **Choosing**: **Q** steps to the next pattern (a key in Settings); a round pattern button beside the rows
      switch (shown with the hoe or the seeds) shows the current one and its count, and a click opens a picker of
      all twelve, each drawn as its block of plots with a green marker for the wanderer.
- [x] **24 meadow plots** instead of 12, so a twelve-plot pattern leaves as many again; with all 24 ripe the village
      is 816 renderers (budget 900). An older scene gets the extra plots added on rebuild.
- [x] Settings and How to play are a little taller to fit the new keys.
- [x] Full play run: **216 checks, RESULT: PASS**, including: a 2 × 2 lays out four squares from the one in front,
      one hoe stroke tills all four joined into one bed, one press of the seeds sows all four, Q moves on, the
      picker shows all twelve and choosing 4 × 2 sets it, all 24 plots can be placed and stay in budget.

## Tidy rows and joined soil — 2026-09-24

Manas: tilling is hard to line up. Add a helper, which can be turned on and off, that pulls the square into line,
and make plots tilled side by side join up as one patch of soil.

- [x] **Tidy rows** (`MeadowFarming.Snap`, on by default, kept in PlayerPrefs): with the hoe, the square to till
      jumps onto the grid of the nearest plot (or the meadow's own 1.2 m grid when none is near): the grid square
      nearest the aim, in front of the wanderer and never under their feet. **T** turns it off and on (a key in
      Settings), and a round switch beside the hotbar shows it — gold when on — while the hoe is out; clicking it
      flips it too. The tool line says "rows on (T)".
- [x] **Plots may touch.** Tilling beside a plot used to be refused as overlapping, which forced a gap; now only
      a real overlap is refused.
- [x] **Joined soil** (`MeadowFarming.JoinSoil`, `soilShapes`): 16 tilled-soil shapes, one per set of neighbours.
      Open sides round down under the grass; sides against another plot run flat to the edge, and the furrows
      (0.6 m apart) carry straight on across the join, so a block of plots reads as one bed. Neighbours reshape
      as each new plot is tilled. Art review shot `lineup-soil`.
- [x] Full play run: **210 checks, RESULT: PASS**, including: the square jumps onto the grid, the next plot lines
      up flush beside the first, the two join into one bed (each open only on its outer sides), T turns rows off
      and on. The play check puts back whatever rows setting Manas had saved.

## Picking things up by hand — 2026-09-24

Manas: bend down to pick things up; what goes in the bag is put in the bag by hand, and a tool is picked up and
put on where it rides.

- [x] **Pick-up gesture** (`VillageWalkAnimation.PickUp`, about 1 s): the wanderer turns to the thing, sits into
      the knees and bows over it while a hand goes down to it (the right hand, or the left when the right holds a
      tool), takes it, and straightens up carrying it — into the bag (the hand goes to the top of whichever bag is
      worn and the thing shrinks into it) or, for a tool going to a quick slot, to where it rides: the hoe settles
      across the back and the axe into the belt in exactly the pose they ride in, then the arm comes back. Seeds go
      into the pouch at the hip. The wanderer stands still meanwhile; a number key or X cuts it short.
- [x] What is picked up is counted the moment E is pressed; the gesture is what it looks like
      (`GroundItem.LateUpdate` carries the thing in the palm; the toolbelt keeps the tool's place on the body empty
      until it arrives).
- [x] Full play run: **205 checks, RESULT: PASS**, including: E counts the axe at once and the wanderer bends down
      (head 0.69 m lower, hand 0.11 m off the ground), takes it and tucks it in the belt. Pose review has
      `Pickup-*` frames.

## Dropping things, Settings and How to play — 2026-09-24

Manas: let things be dropped on the ground with G or by dragging them out; add a gear at the top right that opens
settings where the keys can be changed; and move the list of which key does what into an info window. Design it.

- [x] **Dropping** (`GroundItem`, `GroundItems`): **G** drops what is in hand, a step ahead; dragging any slot out
      of the bag window drops it (a tool, the whole seed pouch, or a whole stack of a crop or of wood). It is
      tossed, lands, and lies still where it fell. Walking up to it shows "Press E to pick up the axe"; E takes
      it back (tools into the first free quick slot, then the backpack; seeds join the seeds carried; produce into
      the bag as far as it has room). Each kind has a hidden model under `Ground items`, built from the icon models.
- [x] **Settings** (`SettingsWindow`, the gear): a key for each of 13 controls — click it, press the new key; a key
      another control had is swapped over, never doubled; Esc keeps the old key; 1–0, the arrow keys, I and Esc stay
      fixed. Reset to defaults. Sound tab: master, effects, and meadow-and-breeze volumes. Kept in PlayerPrefs.
- [x] **How to play** (`InfoWindow`, the (i)): every key as it is set now, drawn as key caps, grouped into getting
      about, hands and tools, and the bag and wardrobe, plus a few tips. The key list is gone from the screen corner.
- [x] **Keys everywhere follow Settings** (`VillageKeys`): every action is built from it, and prompts and messages
      write keys as `{Use}`, `{Tool}`… so "Press E to open the door" says the key actually set.
- [x] **One window at a time** (`VillageWindows`): bag, wardrobe, settings and help close each other.
- [x] Full play run: **204 checks, RESULT: PASS** (twice in a row), including 16 new ones for dropping and picking
      up, the gear and the (i), setting keys (J for jump, then a swap of Tool and Drop), How to play following the
      new keys, reset, and the effects slider. The run uses default keys and volumes and never saves over Manas's.
- [ ] Manas to try the gear and the (i), and say whether How to play needs anything else (a map, crops, tips).

## A looser wanderer, and tools fetched from where they ride — 2026-09-24

Manas: the movement still feels stiff, and the arms float away from the shoulders. Make the tools carried on
the body look natural rather than dropped anywhere. Changing tools should show the wanderer putting the old
one away and taking the new one from where it rides (from the back, the belt...). Pressing the same key again,
or X, should leave the hands empty.

- [x] **Knees.** The leg is now a thigh (`Boot`, same box as before) and a `Shin` hinged at the knee that
      carries the `Shoe`. The leg swinging through folds at the knee and straightens as the heel lands; both tuck
      in the air; a strike or a landing sits into both knees so the feet stay on the ground.
- [x] **Looser body.** Shoulders turn against the hips when walking; arms hang slightly away from the body with
      soft elbows that bend more on the forward swing; standing, the weight drifts from foot to foot and the head
      glances about.
- [x] **Arms joined at the shoulder.** The shoulder joints moved in (x 0.34 → 0.31) and the shirt has shoulder
      caps, so the sleeves grow out of the body.
- [x] **Tools on the body, re-placed.** The hoe hangs a little steeper across the back (30°). The axe is pushed
      through the back of the belt, head at the right hip, handle slanting across the seat and clear of the
      legs; because the axe is as long as the wanderer's legs, the belt copy is hatchet-sized (72%) and the
      axe grows to full size as it comes out.
- [x] **Tool changes are shown** (`VillageWalkAnimation.SwitchTool`, 0.3 s + 0.38 s): the right hand carries
      the old tool back to where it rides (reaching over the right shoulder for the hoe, turning the shoulder
      back), lets go, then takes the new one from the back or the belt and brings it round to the carry. The
      grip slides along the handle, so the tool in the fist and the one on the body meet exactly when they swap.
      Choosing seeds dips the hand into the pouch at the hip.
- [x] **Empty hands:** the same number key again, or **X**, puts the tool back where it rides.
- [x] Full play run: **188 checks, RESULT: PASS**, including 5 new ones: the hoe goes back across the back before
      the axe comes out (the hand reaches it, 0.00 m), the axe comes from the belt, the same key empties the hands,
      the hoe is drawn from the back, X empties the hands. Pose review: no clipping in either swing or the change.
- [ ] Manas to play it and say whether the walk, the reach behind and the change speed feel right (timings are
      `StowTime` / `DrawTime` in `VillageWalkAnimation`).

## The wanderer, the wardrobe and a new HUD — 2026-09-24

Manas: a much better character model. Tools in the quick slots should ride on the body when not in hand —
short ones (axe, hammer) tucked at the waist, long ones (hoe, shovel) slung across the back, the seed bag on
a shoulder strap. Add a character window to change shirt, trousers, shoes, hat, gloves and bag, where a
bigger bag gives more slots; glasses, a mouth cover and a mask are one category (one at a time, except that
glasses go with a mouth cover). Make the backpack and hand slots nicer and more inviting.

- [x] **Hand-modelled wanderer** (`VillageBuilder.Wanderer.cs`): round head with face, ears, nose, glossy eyes,
      brows, smile and chestnut hair; a shaped torso with collar, placket and pocket; sleeves, forearms, fists,
      trouser seat and belt with a brass buckle, trouser legs and footwear. Every part keeps its old box
      (`Tunic`, `Sleeve`, `Forearm`, `Hand`, `Boot`, `Satchel`), so the arm rig and the clipping checks are
      unchanged; new parts are `Hips` (turns with the legs, not the chest), `Shoe` (child of `Boot`) and
      `Head hat` / `Head glasses` / `Head mouth` / `Head mask`.
- [x] **Tools on the body** (`PlayerToolbelt.hoeHolster` / `axeHolster` / `seedHolster`): a hoe in a quick slot
      and not in hand is slung across the back, over whatever bag is worn; the axe is tucked through the belt at
      the small of the back; the seed pouch hangs at the right hip from a strap over the left shoulder. A tool
      in the backpack is not on the body. A future hammer goes with the axe and a shovel with the hoe.
- [x] **Wardrobe** (`Wardrobe`, `WardrobeCatalog`, `Assets/CozyQuest/Wardrobe/Wardrobe.asset`, 26 items, each
      with an icon rendered from its own meshes): 4 hats, 4 face items (round glasses and brass goggles for the
      eyes, a bandana for the mouth, a fox mask for the whole face), 4 shirts, 3 trousers, 4 footwear, 3 gloves,
      4 bags — belt pouch 6 slots / 50, satchel 12 / 99, rucksack 18 / 150, traveller's pack 24 / 200. A smaller
      bag is refused while what is carried would not fit.
- [x] **Character window** (`CharacterWindow`, **C**; Esc closes): garment slots on the left, a portrait of the
      wanderer rendered on its own layer (`Wanderer`, 8) that turns when dragged, and choice cards with a
      "nothing" card for hat, gloves and face.
- [x] **New HUD look** (`VillageBuilder.Ui.cs`): drawn nine-sliced sprites in `Assets/CozyQuest/Textures/UI/`
      (parchment cards with stitching, recessed slot sockets, a gold socket for the slot in hand, a stitched
      leather hotbar, number-key discs, a ribbon title, padlocked cells) and the Nunito typeface (OFL). The
      backpack draws 24 cells and padlocks the ones the worn bag does not open.
- [x] `CozyQuest → Rebuild wanderer and wardrobe` (request `Wanderer`), `CozyQuest → Review HUD and windows`
      (request `Ui`, play-mode screenshots in `Library/CozyQuestUi/`); outfit close-ups added to the art review
      shots. Full play run: **182 checks, RESULT: PASS**, including 13 wardrobe checks. Pose review: no clipping.
- [ ] Manas to try the wardrobe and say which outfits or colours to add or change.

## Every sound recorded and real — 2026-09-24

Manas: make all the sound effects more realistic — chopping, a tree falling, footsteps on grass, stone and
cement, and a sound for every action.

- [x] **31 CC0 field recordings from Freesound** (each page checked for CC0; recordists credited in
      `Assets/CozyQuest/Imported/Freesound/README.md`), cut into 82 clips: single steps, chops and digs sliced out
      of longer takes, faded, and levelled by loudness so the takes of one sound match (mostly within 2 dB).
- [x] **Footsteps follow the ground** (`VillageGround`, baked): grass, lane stone, masonry (front step, footing,
      well), cottage floorboards, soil (beds, tulips, tilled plots) and mine gravel. Landing is a heavier step
      plus a thud; a jump rustles clothes; walking into a wall gives a soft knock.
- [x] **Tools and trees:** a real axe into a trunk (10 takes) with the crown's leaves shaking, a spade into soil,
      a stick whoosh; a felled tree plays a recorded fall whose crash lands as the crown does, then leaves settle
      and logs clack into the satchel.
- [x] **Everything else:** creaking door open and a thud only when it meets the frame, satchel open/close/drag,
      tool equip clink, sowing, pulling a crop. **Ambience:** a summer meadow near a village, plus a breeze that
      swells with the wind's gusts. The old generated sounds and most Kenney clips are gone.
- [x] `VillageSoundBank` / `VillageSounds` / `CozyQuest -> Rebuild sounds`. Full play run: **166 checks, RESULT: PASS**:
      every surface and action has takes, footsteps know five kinds of ground, footsteps and ambience peak 0.24,
      and nothing in the whole run clips (loudest 0.61).
- [ ] Manas to listen. Levels live in one place (`VillageBuilder.Audio.cs` → `SoundBank`), and each sound can be tuned
      in the inspector on `Assets/CozyQuest/Audio/Village sounds.asset`.

## Holding and swinging tools like a person, and recorded chop sounds — 2026-09-24

Manas: hold the tools the way a person does; the axe carry and the chop both looked strange. Find real
chopping sounds to replace the generated ones.

- [x] **Arms with elbows.** `Sleeve` (upper arm), new `Forearm` and `Hand`, solved as a two-bone chain; arms
      now reach mid-thigh. `VillageBuilder.BuildArms` makes them; `BuildTools` upgrades an older scene.
- [x] **Carry:** held by the end of the handle at the side, head forward and up (no more hand pushed out
      from the body with the tool leaning back).
- [x] **Two-handed actions** (`HoeKeys` / `AxeKeys` in `VillageWalkAnimation`, 0.6 s, strike at 56%): both
      hands on the handle, the torso turning and bending at the hips while the boots stay planted. Hoe: up
      past the right shoulder, over the top, down into the soil. Axe: wound back above the right shoulder,
      a flat, fast swing into the trunk, a small rebound.
- [x] **Recorded sounds** (Kenney *Impact Sounds* + *RPG Audio*, CC0, 21 clips, licence files kept in
      `Assets/CozyQuest/Imported/Kenney/`): chop + heavy wood knock for the axe, soil thud + grit for the hoe,
      pitched-down creak and a slow wooden crash with leaves for a falling tree. Generated sounds remain as
      the fallback.
- [x] `CozyQuest -> Review tool poses` renders the rig in Play mode from three sides with a clipping report;
      the final poses have no clipping frame. Full play run: **172 checks, RESULT: PASS** (arm swing 57°,
      grip drift 0.000 m, tool clear of the body walking and swinging).
- [ ] Manas to judge the feel in play; the keys are plain numbers in `VillageWalkAnimation` if the swing should
      be bigger, slower or snappier.

## Icons from the real models, and trees that fall — 2026-09-24

Manas: make the axe, hoe and other item pictures match what is held, and when a tree is chopped it should
fall down instead of just disappearing.

- [x] **Icons rendered from the models** (`Editor/VillageBuilder.Icons.cs`, `CozyQuest -> Bake item icons`).
      Hoe and axe are the held tool piece for piece; turnip, cabbage and beet are the garden's own crop
      models; seeds are a burlap pouch with a sprout; wood is two cut logs; unknown items a sack. Each is
      rendered 4× and box-filtered to a 256 px transparent sprite in `Assets/CozyQuest/Textures/Icons/`.
      The hotbar, the satchel grid and the drag ghost all use them. The old rectangle icons are gone.
      `InventoryWindow` now shows cabbage and beet with their own icons.
- [x] **Felling:** the third chop tips the crown and a baked `Felled trunk` over on the far lip of the cut,
      away from the woodcutter. It gathers speed (1.2 s), lands at 80° with a rebound and a burst of leaves in
      that crown's colours, lies there 3 s, then gathers in and clears, leaving the same stump as before.
      A generated trunk creak and a leafy crash play on their own source, so tool impact counts are unchanged.
- [x] Play checks: every icon has its sprite (256 of 256); the third chop starts the fall and awards the logs;
      the tree lands >60° away from the woodcutter; it clears and leaves the stump. **172 checks, RESULT: PASS.**
      In-game captures: `Documentation/ArtReview/Tree-falling.png`, `Tree-felled.png`.

## Golden hour art pass — 2026-09-24

Manas: make it look like the supplied *POLYGON Fantasy Village* image; licensed outside models or newly
generated ones are both fine, and make the vegetables, hoe and tools much nicer. Everything below is
generated locally (no pack was imported); see `Documentation/ART_DIRECTION.md` → "Golden hour look".

- [x] **Light and grade:** low warm western sun, cool sky fill, ACES, saturation, split tone, bloom, warm
      vignette, Bokeh tilt-shift, SSAO 0.7, warm fog. The post profile now has 7 effects (was 3).
- [x] **Camera:** perspective 27° at `VillageCamera.offset` (15.4, 28.3, -23.8), replacing the orthographic
      view. URP shadow distance 35 → 80 m, cascade split 0.55, shadow map 4096.
- [x] **New shaders:** `CozyQuest/Storybook lit` (vertex colour, alpha = gloss, soft wrap, backlit leaf
      glow, rim, lantern lights), `CozyQuest/Sunbeam`, `CozyQuest/Glow mote`. The old
      `Meadow and foliage` shader is no longer used by any material.
- [x] **`Editor/Sculpt.cs`:** a vertex-coloured modelling kit (lathe, tube, block, blob, leaf) so a prop is
      one mesh and one draw call.
- [x] **Crops:** modelled golden turnip, cabbage and purple beet, each with sprout / young / ripe leaf
      meshes. `FarmPlot.stages` + `FarmPlot.foliage` swap the silhouette by growth; `seedling` is now 0.5.
      Raised beds are one planked, mounded mesh each. The 12 meadow plots get the same turnips in place.
- [x] **Tools:** modelled ash-handled hoe (leather grip, socket, gooseneck, honed blade) and axe (bearded
      forged head, polished edge). Each piece sits inside the old primitive's exact box, so the
      no-clipping probe measures the same envelope. They now cast shadows.
- [x] **Dressing (`Willowmere Village/Golden hour`):** meadow and woodland ring to 80 m past the map,
      autumn and green hedgerows behind the fences (with colliders), wheelbarrow, crates and baskets of
      produce, scarecrow, skeps on a stand, tulip bed with a dry-stone wall, 11 sunbeams, pollen on the
      wanderer. Three of the six crown variants are autumn; crowns gained leafy clumps.
- [x] `CozyQuest -> Apply golden hour art` (`Library/CozyQuestLook.request`) and
      `CozyQuest -> Capture art review shots` (`Library/CozyQuestShots.request`, output `Library/CozyQuestShots/`).
- [x] Play check updated: 7 post effects, golden hour dressing baked, perspective camera, crop stage swap.
- [x] Budget: 755 renderers / 367 shadow casters in play, 780 / 366 with every meadow plot ripe (was 864 / 430).
      The garden went from ~222 renderers to ~102.
- [x] Reviewed through five rounds of editor renders and the Play-mode captures in `Documentation/ArtReview`.
- [x] **`SaveMesh` now refills an existing mesh through the Mesh API** (`Refill`) instead of `CopySerialized`.
      `CopySerialized` kept the GUID but never marked the mesh changed, so an open editor went on drawing the
      old GPU copy: regenerated crowns showed their old colours, and ripe leaves from an earlier broken bake
      (NaN widths, now fixed with `Sculpt.Arch`) stayed invisible. Any rebuild command benefits.
- [x] Fixed the double-jump play check (it read `AirJumpsLeft` before the press was stepped). Full run: 169 PASS.
- [ ] Manas to judge the look in the Game view. If an exact match to the image is wanted, the direct route
      is buying the Synty pack and swapping whole prop families (see ART_DIRECTION "Third-party assets").
- [ ] Known: the art-review close-ups come out blurred by depth of field (the per-shot focus override does
      not reach the edit-mode volume). The game view is unaffected. Pollen reads a little like snow specks;
      warm it or thin it if Manas agrees.

An earlier attempt the same night (another agent) placed 247 Quaternius models over the procedural village
and was reverted before reaching git; this pass deliberately kept one consistent, generated style instead.

## Earlier art pass — 2026-09-24 (superseded by the golden hour pass)

- [x] Inspected the baseline Game view and preserved the existing dirty project state. Recovery snapshot:
      `/tmp/CozyQuest-before-art-2026-09-24.tgz` (local convenience backup, not a committed artifact).
- [x] Added `CozyQuest → Refresh storybook art`, an in-place art refresh. It preserves gameplay objects,
      colliders, the cottage doorway, the ten-slot inventory, farm plots, tool/audio logic and map layout.
- [x] Baked original meadow vertex colors, six varied branching canopy meshes, flower ribbons,
      240 batched clay shingles, cottage joinery/shutters/side windows, stone courses and well/crate detail.
- [x] Replaced the blanket yellow appearance with warm daylight, cool ambient fill and a neutral color
      filter. The existing image texture file is retained but no longer used by the meadow material.
- [x] Corrected post-processing persistence: a native `.asset` profile owns its three effect subassets.
- [ ] Final Game-view review and full play validation. First art run stopped on the UpArrow movement
      assertion; rerun with Game focus before drawing a gameplay conclusion. No gameplay scripts changed.

---

## HUD redesign — 2026-09-24

Manas: the UI looked cluttered, too big and not pretty. Five large square dark boxes covered the
corners, the ten quick slots were a wall of text, and the interaction prompt left an empty box on screen.

- [x] `VillageBuilder.BuildHudLayout` rebuilds the whole HUD: rounded cards (built-in `UI/Skin/Background.psd`,
      sliced), roughly half the old size and type. Top left: a small place card (`WILLOWMERE` + current area).
      Top right: a self-sizing column with the explore checklist and a satchel card that only shows when
      something is carried. Bottom centre: a 10-slot icon hotbar with key numbers, the selected slot lit,
      and seed counts. One short tool hint line above it. Controls are two small lines bottom left.
- [x] The interaction prompt is an amber pill that fits its text and hides fully when empty.
- [x] Inventory window 900x620 -> 552x362: square icon slots, stack counts in the corner, and a line that
      names the item under the pointer. Colours are shared via `VillageHud.SlotColor/SlotSelected/SlotTarget`.
- [x] `CozyQuest -> Rebuild HUD` (request file `Library/CozyQuestHud.request`) regenerates only the HUD
      canvas and inventory. A pending HUD request now holds back a queued validation run.
- [x] Both assemblies compile clean with Unity's bundled Roslyn outside the editor.
- [x] Baked once by the editor (`Library/CozyQuestHud.result`: PASS). The validation run that followed
      stopped on "A sown bed ripens on its own clock" (a 1 s timing check, run while Unity was unfocused);
      every HUD check before it passed.
- [ ] Re-bake (Controls line now lists Space) and re-validate: `CozyQuestHud.request` + `CozyQuestCheck.request`
      are queued again. Focus the Unity editor so they run.

## Jumping — 2026-09-24

- [x] `VillagePlayer` now has a **Jump** inspector section: `gravity` 24 (rising), `fallGravityScale` 1.6
      (heavier fall), `maxFallSpeed` 30, `jumpForce` 7.5 m/s (~1.2 m), `doubleJumpForce` 6.5 m/s,
      `airJumps` 1, `coyoteTime` 0.12 s, `jumpBuffer` 0.15 s. `Space` jumps; blocked while the inventory is open.
- [x] `Jump()` only queues a press; `TryJump` fires it from the ground or the coyote window first, then
      spends an air jump. Timers count down after the check, so low frame rates cannot eat a press.
      Hitting a ceiling kills upward speed. `Grounded`, `VerticalSpeed`, `AirJumpsLeft` are public.
- [x] `VillageWalkAnimation`: knee-up/arms-up air pose (no spin on the double jump — Manas asked for none), and a landing
      squash with a footstep and dust scaled by fall speed.
- [x] Six new play checks (`VillagePlayCheck.JumpChecks`, stepped at 1/60): jump height, double jump +
      no third jump, coyote jump, air jump after the coyote window, buffered jump on landing, and an
      early press being dropped. Peak is ~2.05 m, below the 4 m meadow boundary walls.
- [x] Compiles clean with Unity's Roslyn. **Not yet run in Play mode** — the queued validation covers it.

---

## M1 — Playable exploration slice (feature-complete)

Goal: open `Assets/Scenes/SampleScene.unity`, press Play, and walk around Willowmere village with no generator step.

### Done

- [x] Editable village baked into `SampleScene` (cottage, kitchen garden, old forest mine, meadow, trees)
- [x] Character motor — `Assets/CozyQuest/Scripts/VillagePlayer.cs`
      WASD + arrow keys, camera-relative. Walk 4.5 u/s, run 7.5 u/s on either Shift.
      Smooth accel (24) / braking (30), normalized diagonals, `R` respawns.
- [x] Procedural character animation — `Assets/CozyQuest/Scripts/VillageWalkAnimation.cs`
      Leg/arm rig, gait phase, idle breathing, wall recoil, pooled dust puffs.
- [x] Footstep audio, generated at runtime — `Assets/CozyQuest/Scripts/VillageFootstepAudio.cs`
      8 variations, no imported audio files.
- [x] Follow camera with look-ahead — `Assets/CozyQuest/Scripts/VillageCamera.cs`
- [x] Exploration HUD / 3-landmark checklist — `Assets/CozyQuest/Scripts/VillageHud.cs`
- [x] Collision: cottage walls, fence rails, tree trunks, meadow boundary all block
- [x] Editor tooling
      `CozyQuest → Build starter village` (`Editor/VillageBuilder.cs`) — regenerates the village, overwrites hand edits
      `CozyQuest → Validate playable village` (`Editor/VillagePlayCheck.cs`) — automated play test
- [x] Validation run: 45/45 PASS, plus a live Game-view check — `Documentation/PlaytestReport.txt`
- [x] All art is original and local. No downloaded or paid assets.

**Living meadow pass (2026-09-16)**

- [x] Shared wind field — `Assets/CozyQuest/Scripts/VillageWind.cs`
      Gust fronts travel downwind across the map; one `LateUpdate` drives every plant.
- [x] Per-plant bend — `Assets/CozyQuest/Scripts/VillageSway.cs`
      278 sway points in the scene: 87 grass patches, 30 bushes, 45 tree crowns, 68 wildflowers, 48 crops.
      Stiffness is graded — grass leans 3–24 degrees, a tree crown barely 2.
- [x] Drifting leaves — `Assets/CozyQuest/Scripts/VillageLeafDrift.cs`
      34 pooled leaves recycled upwind around the wanderer, riding the same gusts as the grass.
- [x] Generated grass tuft and leaf meshes, double-sided, origin at the base so they bend from the root.
- [x] Broadleaf tree canopies replace the cone crowns on every third tree.
- [x] Fallen leaf litter, densest near the treeline.
- [x] New materials: Grass, Grass light, Grass dry, Bush, Leaf drift.
- [x] Nothing new carries a collider — scene collider counts are unchanged (97 box, 46 capsule).

**Ground cover (2026-09-16, same day)**

The meadow floor was one flat 48x48 box in a single green, which read as felt. Added, all baked into
ten map-wide meshes so the whole pass costs ten draw calls:

- [x] ~1,000 irregular colour shards a centimetre above the meadow, in moss, light green and dry gold.
      This is what stops the ground reading as a flat plane; the geometry on top is the garnish.
- [x] ~170 worn-earth shards that follow the stepping stones, so the lane has a trodden verge.
- [x] ~3,400 ankle-high grass tufts, about 2.2 per square metre, in three shades.
- [x] ~350 pebbles and loose stones, gathering along the lanes and out toward the mine workings.
- [x] `Shard()`, `Pebble()` and `GroundBlades()` build these; `MeshFrom` now switches to a 32-bit index
      buffer when a mesh passes 65,000 vertices, which the map-wide grass carpet does.
- [x] None of it sways, casts a shadow, or carries a collider. Ground cover is scenery only.

Cost: +10 renderers (816 -> 826, budget 900) and about 4.5 MB of generated mesh assets.

**Visual foundation pass (2026-09-23)**

- [x] The original Willowmere visual target is now baked into the scene: warm storybook daylight,
      olive/dry-gold meadow variation, cream plaster, terracotta roof, muted teal water, and amber
      focal highlights. The supplied village image remains a mood and quality reference only; no
      composition, logo, building, or asset was copied.
- [x] `VillageBuilder.BuildDetails()` now creates an original stone well, small canvas market stall,
      timber lanterns, flower clusters, crates, produce, and an arrival-side bench as modular
      low-poly forms. They establish a readable village centre without importing assets.
- [x] `CozyQuest -> Rebuild visual foundation` regenerates just `Willowmere Village/Village details`
      and its lighting. Use it when changing shared prop shapes or the village palette; it preserves
      player systems, farm plots, cottage state, inventory, and the broader map.
- [x] Full Unity validation after the art pass: **151 checks, RESULT: PASS**. The live Game view was
      inspected, and the mature-meadow cap remains **864 renderers / 430 shadow casters**, under the
      900 / 550 budgets.

**Draw-call fix (2026-09-16, same day)**

The first version of the meadow shipped one GameObject per blade-cluster and ran at roughly
5,200 draw calls a frame. Manas reported lag. What changed:

- [x] Undergrowth is baked into shared cluster meshes at build time, not assembled from primitives.
      A grass patch is ~6 tufts in one mesh (6 variants), a bush is ~6 lumps in one mesh (4 variants),
      a broadleaf canopy is one mesh (4 variants), and all fallen leaves of one colour are a single
      map-wide mesh. 668 renderers became 104.
- [x] `Blob()` replaces Unity's 768-triangle sphere primitive for foliage — 48 faceted triangles,
      which also suits the village's hand-built look better.
- [x] Shadow casting off for grass, litter, wildflowers and crops. They are too small to read as
      shadows from the elevated camera and were 40% of the shadow map.
- [x] `PC_RPAsset`: shadow cascades 4 → 2, shadow distance 50 → 35, soft shadow quality High →
      Medium. The camera is orthographic and sees about 38x22 units, so four 50-metre cascades were
      re-drawing every caster four times for detail the screen cannot resolve.
- [x] `VillageSway` uses one `SetLocalPositionAndRotation` instead of two transform writes.
- [x] Two new play checks cap renderers at 900 and shadow casters at 550, so this cannot regress quietly.

| | before the meadow | first version | now |
|---|---|---|---|
| 2026-09-24 | Claude Code | Jump: gravity/fall scale, jump force, double jump, coyote time, jump buffering, air/land animation, 6 play checks; validation queued |
| 2026-09-24 | Claude Code | HUD redesign: compact rounded cards, icon hotbar, auto-hiding prompt/satchel, smaller inventory, `Rebuild HUD` menu; bake + validation queued |
| Renderers | 724 | 1,368 | **816** |
| Shadow casters | 724 | 956 | **414** |
| Shadow cascades | 4 | 4 | **2** |
| Approx. draw calls | ~3,600 | ~5,200 | **~1,650** |

The village now draws in roughly half the calls it did before any of this was added.

**Walk-in cottage (2026-09-16, same day)**

Entering the cottage used to press `E`, teleport the character to a second room built alongside the
house, and switch the exterior off. Manas saw it as warping somewhere else. The house is now one
real building that you walk into.

- [x] `BuildHouse` builds a hollow shell: footing, wooden floor, back and left plaster walls, two
      front wall segments either side of a 1.3 m doorway, and a header over it. The second
      `Cottage interior` room is gone; there is only one cottage in the scene.
- [x] Furniture, hearth, chimney breast, shelf, table, bench and hanging lamp sit on the real floor.
      The line from the doorway to the hearth is kept clear so walking in is never blocked.
- [x] `Assets/CozyQuest/Scripts/BuildingCutaway.cs` — a per-building cutaway. While somebody stands
      inside its room box, the roof, chimney and the two walls facing the camera fade out over a third
      of a second and fade back on the way out. It lives on the building, not on the player, so a second
      house will never dissolve when you enter the first.
- [x] Hidden walls switch to `ShadowsOnly` instead of turning off, so the cottage's shadow on the
      meadow never pops while you are indoors.
- [x] URP transparency is set up properly (`_Surface`, `_SrcBlend`/`_DstBlend`, `_ZWrite`, queue), and
      the opaque materials are swapped back in the moment the building is whole again. The old cutaway
      only animated the alpha channel, which a URP opaque material ignores.
- [x] `Assets/CozyQuest/Scripts/HingedDoor.cs` — `E` swings the oak door on its hinge and nothing else.
      Shut, its leaf blocks the doorway; open, you walk through under your own feet. Deleted:
      `CottageCutaway.cs` and `CottageDoorInteraction.cs`, the two scripts that did the teleporting.
- [x] `PlayerInteractor` re-reads the prompt each frame, so it flips from "open" to "close" as the door swings.
- [x] `CozyQuest → Rebuild cottage` (was `Install cottage interaction`) regenerates the cottage alone
      and strips the missing-script leftovers, so the village does not have to be reset for a cottage change.
- [x] Play checks rewritten: the entry test now measures the largest single-frame step while walking in,
      which fails if anything ever teleports the character again.

Cost: about +8 renderers. Two steps up to the threshold (0.26 m then 0.24 m) stay inside the character
controller's 0.3 m step height.

### In progress

- [x] ~~Bake the new cottage into the scene.~~ Done. The hinged door, the per-building cutaway and the
      walk-in doorway are all baked and pass in play (2026-09-17 run).
- [x] ~~Re-run `CozyQuest → Validate playable village`.~~ Done: 136 checks, RESULT: PASS, including the
      wind, grass, leaves, renderer/shadow budgets, walk-in cottage, farming loop and the held tool.
      Evidence in `Documentation/PlaytestReport.txt`.
- [ ] **Re-bake and re-validate after the anti-clipping pass.** `Library/CozyQuestTools.request` and
      `Library/CozyQuestCheck.request` are both queued: the editor rebuilds the held tool and then runs
      the suite, in that order, within a second of having focus. Until then `SampleScene` still holds
      the wider hoe blade. Note the editor only ticks its watchers while it has focus.
- [ ] Confirm with Manas that the meadow now runs smoothly. If it still does not, the next levers are
      the grass patch count (`BuildUndergrowth`, currently 87) and turning the bushes' shadows off.
- [ ] **Run `CozyQuest -> Build starter village`.** The ground cover pass is written and compiles, but
      Manas had the editor open so it could not be baked into the scene from batch mode. Until that menu
      item is clicked, `SampleScene` still has the old bare meadow floor.

### Next up

- [ ] Decide the M2 scope with Manas before writing code
- [ ] Merge `phase-1` into `develop` / `main`

---

## Current milestone: M2 — First farming loop

Goal: walk to the kitchen garden, sow a bed, let it grow, and carry the crop home in your satchel.

### Done

- [x] `Assets/CozyQuest/Scripts/FarmPlot.cs` — one component per raised bed, an `IInteractable`.
      `E` sows the bare soil, the bed ripens on its own clock (20 s), and `E` again picks the whole bed
      into the satchel and leaves it bare for the next sowing. The prompt carries the state:
      "Press E to sow golden turnips" → "Golden turnips are growing · 48%" → "Press E to pick 8 golden turnips".
- [x] Growth is visible, not just a number. Plants appear as seedlings at 22% scale and swell to full
      size on a smooth curve; the vegetable itself only starts to show at 62% and swells to ripe.
- [x] Three crops, one per garden column, all from the existing palette: **golden turnip** (orange root),
      **garden cabbage** (pale green, nestled in its leaves), **purple beet** (lavender root).
- [x] `Assets/CozyQuest/Scripts/PlayerBag.cs` — the satchel. Running count per kind in the order first
      picked, a capacity of 99, and a `Changed` event. `Take` is there for the future cost of seeds.
- [x] Satchel panel on the HUD, under the exploration card, listing "Golden turnip × 8". The controls
      footer now reads `E   Use`.
- [x] The garden is baked half-planted: three beds stand ripe and three lie bare, so both halves of the
      loop are one step away when you arrive.
- [x] `CozyQuest → Rebuild garden` regenerates the garden, satchel and HUD panel alone.
- [x] Play checks: sow, refuse to pick a seedling, ripen, pick, and confirm the crop reaches the satchel
      and the HUD panel. The grow clock is shortened for the test and restored afterwards.

Crop plants on a bare bed are deactivated, so an unsown garden costs nothing to draw.

- [x] Toolbelt, meadow tilling, seeds and tree chopping (Codex, 2026-09-16). Hoe, axe and seeds on
      `1`/`2`/`3`, `F` to use. Written up in `Documentation/MeadowFarming.md` — read that before
      touching `PlayerToolbelt`, `MeadowFarming`, `FarmPlot` or `ChoppableTree`.

**Tools held in the hand (2026-09-17)**

Manas: the tool looked like it floated along beside the character instead of being carried. It was
parented to the torso at a fixed offset near the hand, so the arm swung and the tool did not.

- [x] `Right hand grip` — an empty node in the right palm, baked into the character by
      `VillageBuilder` and registered as an arm limb by `VillageWalkAnimation`. It shares the right
      hand's shoulder pivot, so anything parented to it is held: the tool now follows the hand through
      the walk cycle, the wall recoil and the whole swing.
- [x] The handle passes through the closed fist. `ToolGripPoint` is the point on the shaft the hand
      closes on, and the tool's local position is derived from its rotation so that point stays in the
      palm however the wrist turns.
- [x] While a tool is out, that arm's walk swing eases down to a third (`VillagePlayer.Carrying`), so
      the wanderer carries the hoe at their side instead of windmilling it.
- [x] The swing was retuned for a tool that is actually held. The arm leads with 36° (hoe) / 40° (axe)
      instead of 68° / 76°, and `ToolWristAt` turns the tool about the fist — 55° back on the wind-up,
      125° forward on the strike. The blade now travels from 1.29 m up, back over the shoulder, then
      down to 0.61 m and 0.39 m in front, clear of the boots. Before this it sat at the shoulder pivot
      and would have spun about its own blade.
- [x] Play checks: the tool hangs from the grip, and the handle stays within 5 cm of the palm across a
      swing that moves the arm more than 25°. A tool welded to the torso fails both. Measured in the
      passing run: arm 36°, drift 0.000 m. The swing is stepped at a fixed 1/60 through the motor, not
      sampled from rendered frames — at the editor's background frame rate those straddled the arc.

**Inventory and tool action pass (2026-09-18)**

- [x] `Assets/CozyQuest/Scripts/InventoryWindow.cs` — `Tab` / `I` opens a true in-game backpack.
      The window uses standard Unity buttons and EventSystem input, so it is stable after reloading
      `SampleScene`. `Esc` also closes it.
- [x] The ten equipment slots are now the live `1` through `0` hotbar. Drag an icon between the lower
      bar and upper backpack to move it. The current held tool moves with its slot instead of changing
      unexpectedly. Backpack stacks use the same drag flow and keep their counts unchanged.
- [x] `VillagePlayer.InputLocked` pauses movement and `PlayerToolbelt` rejects tool actions while the
      inventory is open. Closing it restores normal input.
- [x] Inventory layout reworked to match the requested game-style flow: the 12-cell bag grid is above
      and the ten `IN HAND` quick slots are below. Tools can transfer both ways. A tool stored in the
      bag disappears from the hand and cannot be used until it is put back in a lower quick slot.
- [x] Replaced text-first slots with built-in Unity pictograms for hoe, axe, seed pouch, turnip, log,
      and generic item. They are original UI shapes built by `VillageBuilder`, not copied artwork.
- [x] Fixed the first-run migration for the old `SampleScene`: Unity filled the newly serialized
      `ToolStack[]` with default Hoe values. `PlayerToolbelt` now clears only those legacy placeholders,
      so the upper bag begins empty and contains just the items the player has actually stored.
- [x] The lower `IN HAND` area now has 10 slots. Drag an item to any upper backpack cell to store it;
      drag it to any lower cell to equip it. Only the icon follows the mouse, and a gold destination cell
      shows the drop target. This direct Input System handling works in Unity's Game view as well as a build.
- [x] Verification re-run: 151 checks passed in Unity Play mode on 2026-09-23. This includes dragging a
      held tool up into the bag, confirming the hand is empty, then dragging it back to a lower quick slot.
- [x] `VillageWalkAnimation` drives a full lift, ground strike and recovery for the hoe or axe: both
      arms lead the action, the body dips at impact, and the held tool pivots around the right-hand grip.
      The player never teleports as part of a tool action.
- [x] `VillagePlayCheck` now covers inventory opening/closing, hotbar and stack moves, held-item
      continuity, and the existing hoe/axe anti-clipping checks. Read `Documentation/MeadowFarming.md`
      before extending these systems.

**Tool sound pass (2026-09-23)**

- [x] `VillageToolAudio` generates local clips at runtime, so the project does not need imported sound
      files. A successful hoe or axe action begins with a short air whoosh and lands at the visual
      contact point about 0.34 seconds later.
- [x] Hoe impacts are a low, grainy soil thump; axe impacts are a sharper wooden strike. The two
      sources overlap cleanly, receive small pitch/gain variations, and leave headroom instead of
      clipping Unity's audio output.
- [x] `VillagePlayCheck` confirms the component exists, that a hoe emits both layers, and that three
      axe hits emit three whooshes plus three wood impacts.
- [x] Verification re-run: **155 checks, RESULT: PASS** in Unity Play mode on 2026-09-23.
**The tool no longer passes through the wanderer (2026-09-17, same evening)**

Manas: the tool clips through the body, and it should not, whatever the character is doing. Measured
against the character's own boxes, the shaft sank up to 8.9 cm into the sleeve, the axe head 8.7 cm,
and the hoe blade even nicked the tunic. The cause is the rig: the palm sits directly below the
sleeve, so a shaft rising out of a closed fist has to pass through the arm. No tilt fixes that — the
sleeve starts 6 cm above the palm, so clearing it by leaning alone needs about 60 degrees of lean.

- [x] `VillageWalkAnimation.CarryOffset` — while a tool is out, the hand and its grip slide 12 cm
      outboard and 4 cm forward, out from under the sleeve. The sleeve stays on the shoulder, so the
      arm reads as held a little away from the body, which is how you carry a tool anyway.
- [x] The swing rotates the tool about the arm's own axis, so once the grip is outboard of the sleeve
      the entire arc stays outboard. The hoe blade is 24 cm wide instead of 30 and sits 3 cm outboard
      of the shaft, which is what clears its inner corner past the sleeve and the tunic.
- [x] Carry lean 10 → 14 degrees outward.
- [x] Verified by sampling the handle and both heads against the tunic, sleeves, boots and satchel at
      every point of the arc: no contact anywhere, and still none across 36 variants of the swing gains,
      so the next tuning pass will not quietly reintroduce it.
- [x] New play check: **the held tool never passes through the wanderer, walking or swinging.** It
      probes both tools through a full swing and a walk, stepping the arc and the tool pose by hand.
      `PlayerToolbelt.PoseTool` was split out of `LateUpdate` so the check can pose the tool for any
      point of a swing inside a single frame.
- [x] `Install meadow tools` now rebuilds the held tool every run instead of only when it is missing,
      so a change to the tool's shape or grip reaches a scene that is already baked.

- [x] **Fixed: `1`/`2`/`3` never selected a tool.** The bindings read `<Keyboard>/digit1`, but the Input
      System names those controls `1`, `2` and `3`, so the actions resolved to nothing and the toolbelt
      was stuck on the hoe. Found by the first validation run of the tool system, which failed on
      "Keyboard selects Axe". That check now reports what it actually saw.
- [x] A pending rebuild now holds back a pending validation run, so the checks never run against a
      scene that has not been rebaked yet. `VillagePlayCheck` watches for its request file on
      `EditorApplication.update` like the builder does, instead of once per domain reload, so a request
      left by an agent is picked up whenever it lands.

### In progress

- [x] ~~Bake the hand grip into the scene.~~ Done. `Right hand grip` and the `Held tool` under it are
      saved in `SampleScene`, and the play run confirms the tool hangs from the hand.
      `PlayerToolbelt` still falls back to a tool's authored anchor if it ever meets a scene baked before
      the grip existed, so an old scene looks as it did rather than dropping the tool at the feet.
- [x] ~~Bake the garden into the scene.~~ Done. Eighteen `FarmPlot` components are in the scene — six
      raised beds and twelve meadow plot slots — and the sow, grow and pick checks pass.
- [x] ~~Re-run the validation with the farming checks in place.~~ Done — see the M1 list above.
- [ ] Confirm with Manas how the loop feels: 20 s to ripen, a whole bed per harvest, seeds free.

### Next up

- [ ] Decide whether seeds should cost something — harvest could return seed as well as crop.
- [ ] Somewhere to put the crop down: a storage chest, a delivery crate, or a market stall.
- [ ] Watering from the rain barrel as a growth multiplier.
- [ ] Merge `phase-1` into `develop` / `main`

---

## Known limitations (intentional for M1)

- Exploration progress resets every Play session — no save system yet.
- The cottage can be walked into and its door opens, but there is nothing to do inside yet.
- Farming is sow-and-pick only. No seeds to buy, no watering, no soil quality, and nowhere to put the crop down.
- The satchel empties every Play session along with everything else. No save system yet.
- Single player. `VillagePlayer` is per-character with its own camera and model, so a second input source can drive a second instance later, but no co-op wiring exists.
- Jumping over fences is allowed. (Since 2026-09-25 the meadow is open; the wall is at the edge of the 512 m world.)
- No crafting, construction, combat, NPCs, dialogue, or day/night cycle.
- The wind is decorative. It bends plants and carries leaves but does not affect the player or gameplay.
- There is no wind ambience sound yet. Footsteps are still the only audio.
- Character is built from primitives with a procedural rig. No imported skinned mesh or Animator.

---

## Backlog (not started, not scheduled)

Combat · Local or online co-op · Save/load · NPCs and dialogue · Day/night and seasons · Inventory and UI beyond the HUD · Wind ambience audio · Grass that parts as the player walks through it

---

## Changelog

Newest first. One line per session. Add an entry whenever you change the project.

| Date | By | What changed |
|---|---|---|
| 2026-11-20 | Codex | Completed non-game writing assistance and a follow-up wording clarification; updated the required session handoff only. No game source or assets changed, and no Unity checks were needed. |
| 2026-10-08 | Claude Code | Fighting sounds: 66 CC0 takes (OpenGameArt rubberduck packs, Kenney Impact Sounds, 8 Freesound recordings, each licence read on its page, credited) — each weapon's swing and blow (`WeaponType.swing/hit/pitch`), shots and where they land, creature voices by kind and size (`Monster.Voice`), the wanderer bitten; `Documentation/Tools/cut_sounds.py`; one shared sound loader (`Takes`); market check 104 PASS |
| 2026-10-08 | Claude Code | Code tidied: `Scripts/` and `Editor/` in feature folders, shared helpers (`Flat`, `StableHash`, `EditorCommon`) instead of 14 + 3 + 24 copies, the `HangFromHand` component, `Documentation/CODE_GUIDE.md` (Unity for a Flutter developer, folders, shared helpers), `Tools/unity_request.sh`, `Tools/film_game.py` |
| 2026-10-08 | Claude Code | The vale's gardens grow (`FolkGarden`): Fern's kitchen garden, Otto's terrace field and Wren's far-bank beds grow the catalogue's crops at every stage; each morning the keeper picks a bed into a basket, lays it on a stall's counter and sows it again (`TownActivity.Garden`, `Sell`); the far-bank beds' gate moved off the river's wall; `CozyQuestGardens.request`, `CozyQuestGardenCheck.request` (7 checks, PASS) |
| 2026-10-05/06 | Claude Code | The wide lands: a 1000 × 1000 m world baked offline (`make_wide_lands.py` → `World/Wide lands.bytes/.json`) with mountains, a mere and a tarn, two rivers, five waterfalls (heard, CC0 Freesound loop), four footbridges, eleven kinds of land; five hamlets with four houses and four townsfolk each living their days, twelve abandoned houses; 150 monster kinds (Quaternius Ultimate Monsters, CC0, 50 bodies × 3 forms) brought in by land, hour and danger; the shovel digs out stumps, never regrowing inside a homestead flag's 40 × 40 m claim; the map shows the whole lands on a click. Fixed: hamlet builds no longer remake the shared `Townsfolk.controller` (the vale's folk had lost it). Lands check 81 checks PASS. |
| 2026-10-04 | Claude Code | Developer's free shopping (`DevMode.cs`): shops and the seed stall cost nothing and shops serve at any hour, off during the play checks; to be switched off before release. |
| 2026-10-04 | Claude Code | An attack faces the mouse by {Tool} (F) too, not only by a click; after a move the wanderer keeps that way (no swing back to a pick-up's); no aim when the mouse is off the screen. Market check gains a facing line; market check 101 checks PASS. |
| 2026-10-02 | Claude Code | Each trade at its own workshop (new tailor's, apothecary, carpentry, bowyer's cabin with an archery range; the smith at the smithy), everything sold usable or a crafting ingredient (checked), tools at the smith, weapons and arrows craftable; ten weapons (Quaternius Modular Weapons Pack, CC0, for the war hammer, spear and bow) with left-click combos of 22 distinct moves, arrows, bolts, magic and a thrown axe. Market check PASS. |
| 2026-10-02 | Claude Code | Shops to buy and sell at (ten, a window with Buy/Sell tabs), a market street of six booths with keepers, counters at the smithy, shop, bakery, inn and market; weapons (five KayKit ones, slash/stab/heavy swings) and simple combat with slimes, skeletons and bats in the woods round the village (loot, coins, health bars); health potions; dropped weapons lie as themselves. Market check (`CozyQuestMarketCheck.request`) PASS. |
| 2026-10-02 | Claude Code | A market round the well (seed, fruit, bread and flower stalls with sellers; Wren the 19th townsfolk); the square and lanes one unbroken sheet of cobbles; solid props keep off the lanes. |
| 2026-10-02 | Claude Code | No lane runs under a house (the green's lane round the east house's corner; the build reports any); the wanderer stands when walking into something (legs follow progress the way pushed, `StrideSpeed`). |
| 2026-10-02 | Claude Code | A bigger village: the vale grown to 109 x 108 m and the green's quarter (inn, shop, smithy, bakery, flower cottage, lane house round a green with an oak), ten more townsfolk (18), every place reachable from every other; ways before doors kept clear of bushes; water in the well. |
| 2026-10-02 | Claude Code | Inside a house its door stays in sight: the leaf stays and a kit door frame stands in for the wall gone (`HouseCutaway.Level.shown`). |
| 2026-10-02 | Claude Code | Two-storey houses have an upstairs: the kit's interior stairs along the back wall, a stairwell with rails, an upper floor stood on, the house opened by the floor the wanderer is on (`HouseCutaway.levels`); the home's bedroom (and its bed) upstairs, the west house's too; {Use} never reaches through a floor. |
| 2026-10-02 | Claude Code | Nobody walks through anything or over water: the vale's ground as a 0.5 m grid (`TownLife.walk`: water, solid, or the height stood on, stairs and bridge decks included) and A* over it for the townsfolk, every straight walk checked against it (townsfolk, dog, cat); a footbridge over the upland stream to the watermill; bench seats where one can step off; every place checked reachable from every other. The dog and cat sized by their heads. |
| 2026-10-01 | Claude Code | The vale's people: seven townsfolk living their days by the clock on the vale's own paths and places (`VillageBuilder.ValeFolk.cs`), sitting across the benches, opening their doors, looking about, chatting face to face and greeting the wanderer; the old villagers put away. The dog, cat and wolf turned to walk forwards (they walked sideways), the dog and cat sized against the wanderer, their walks played as fast as they go; the dog follows the wanderer, the cat keeps away. |
| 2026-10-01 | Claude Code | Every model to the storybook theme: the streamed woods (trees, bushes, rocks, mushrooms, fern, berry-bush leaves) from the Stylized Nature MegaKit through one texture array (`Shaders/WildKit.shader`); 34 pieces of furniture and 10 new "storybook" build pieces from the Fantasy Props and Medieval Village MegaKits drawn in the craft material from its texture array (`_KitLayers`); the vale's rock faces as painted stone and its boulders as kit rocks; kit stone stairs and a kit well; a painted mottle and warm rim on the characters and animals. Checked in play. |
| 2026-10-01 | Claude Code | Storybook restyle step 3: the vale's houses from the Medieval Village MegaKit (doors that open with {Use}; roof, upper storey and camera-side walls hidden at once while the wanderer is inside, `HouseCutaway`), trees, bushes, flowers and grass from the Stylized Nature MegaKit, props, fences and furniture from the Fantasy Props and Medieval kits (all CC0), painted detail on the hand-modelled props, stone and ground, textured flagstones, a greener vale. |
| 2026-10-01 | Claude Code | Every vale house is walked into: doorways, floors and door ramps on plinths, wall colliders, lamps, and furniture for each (kitchen, weaving room, mill store, the home). |
| 2026-10-01 | Claude Code | The vale tidied: blockers made SolidBody so villagers no longer walk on the river's rails; the woodcutter keeps to the lanes and bridges; the mill turned to the stream with its wheel in the water; every prop and lantern placed clear of houses, fences, steps, level edges, the river and each other (ValePlacing); furrowed gardens; softer lane halos; ferns and rocks at the walls' feet; river rock faces set into the water. |
| 2026-10-01 | Claude Code | The vale's stone and water from free kits: Uber Stylized Water (MIT, patched for the orthographic camera) for the river, stream and pool; Kenney Nature Kit cliff pieces and rocks (CC0) for the terrace and river walls, the pool's rim and the boulders; Quaternius MegaKit flagstones (CC0) for the square and lanes; plain stone for plinths, chimneys, the well and the bridge. The roofs' black bands fixed (the bent sheet under the tiles; the vale's houses no longer bent). |
| 2026-10-01 | Claude Code | The vale's sun moved to bearing 340 (`ValeSunBearing`): it stays on the camera's side from 9:00 to 18:00, so the morning no longer lays long dark dormer shadows down the front roofs. |
| 2026-10-01 | Claude Code | The vale's water: Unity's stream and falls water from the Shader Graph Production Ready sample (Unity Companion License) in `Imported/UnityWater`, patched for the orthographic camera and bending ribbons (`Documentation/Tools/patch_unity_water.py`); river, pool and fall meshes rebuilt for it, the bed deepened and laid in gravel. Checked in play. |
| 2026-10-01 | Claude Code | The vale village (`CozyQuest → Build the vale village (new map)`): a new 84 × 80 m start map from the concept picture — upland with spring, fall and watermill, terraces in dry-stone walls with steps, a walled river with a stone arch bridge and a footbridge, a cobbled square with a roofed well, three timber-framed houses and the mill, the market, gardens, greenhouse, orchard; every play system re-hooked (bed, well, seeds, water, fishing, farm, hammer, villagers). Isometric camera: orthographic, 45° diagonal, 40° down, 14 m; the late sun to the front-right. Checked in play. |
| 2026-10-01 | Claude Code | Cleared the map (`CozyQuest → Clear the map (empty ground)`): 20 map groups removed (old village, homestead, town and townsfolk, pond, well, stall, leftover solid boxes); the 512 m streamed world shrunk to one 64 × 64 m plain meadow where nothing grows; play systems kept; no errors, walking and farming checked in play. Backup in Assets/Scenes/Backups. |
| 2026-09-30 | Claude Code | The isometric village look: high orthographic camera (52°, zoom 6.5–24 m, 34 with the hammer), warm grade with calmed yellow-greens, fog fixed for orthographic cameras in every custom shader, depth of field off; roofs/walls/props thin out over the wanderer; wind in trees, bushes, grass and flowers; soft clumped tree crowns; tiled roofs on the hammer's town-kit roofs; village-life dressing (market corner, bunting, cottage props, lane planters, highland-edge planting); town square cobbles, tiered fountain and bunting; town path graph repaired (detours, paths between stalls) and {Use} no longer crowded out at busy spots. Town check PASS; full suite SUITE_RESULT. |
| 2026-09-30 | Claude Code | Kenney nature over the whole map: Kenney Nature Kit 2.1 (CC0, 44 models) imported; the chunk kit's trees, stump, bushes, flowers, tufts, pebbles and rocks, the village's 44 trees, 24 bushes, 72 grass patches, 66 wildflowers and meadow rocks, and the town's garden trees drawn as recoloured Kenney models; a woodland floor (logs, stumps, mushrooms, ferns) by wood density; bare-earth patches and path verges outside the village; scene backup; gameplay snapshot identical before and after; full suite pending (stopped by the parallel village-arrival change) |
| 2026-09-30 | Codex | Added a world-nature contract: the starter meadow is now a settlement rather than a separate handmade rule, town trees are individual axe/fade/save resources, decorative meadow boulders are 10 mineable rocks, and every town rebuild re-enforces the same rules as the streamed world. Unity contract pass: 92 axe trees, 10 mineable rocks; both C# assemblies compile with zero errors. |
| 2026-09-30 | Codex | Reworked Willowmere's arrival from the starter village into a lived-in threshold: a narrower lane, two small Kenney-town-kit cottages, smaller first north-street homes, garden-scale domestic props and Kenney Nature Kit CC0 trees/shrubs. Rebuilt the town: 25 buildings, 234 props, 171 path nodes and 25 townsfolk; both C# assemblies compile with zero errors. |
| 2026-09-27 | Claude Code | HUD tidy-up: right-hand cards removed; coins in the status card; quest card on the left (fold/close) and a quest page on J; fading pickup feed above the minimap; red refusal text over the wanderer instead of the hint line; interface size (80–125%, default 90%) and a stacked, shrink-to-fit left column; 21 new keys × 7 languages; 607 checks passed (+ pre-existing palette failure) |
| 2026-09-27 | Claude Code | An MCP for the game: `GameBridge` (127.0.0.1:47777, JSON lines, main-thread commands: state, inventory, nearby, walk_to via `VillagePlayer.Autopilot`, use_tool, interact, eat, sleep, save, screenshot, debug helpers) and `Tools/cozyquest_mcp.py` (stdio MCP, 20 tools, `.mcp.json`); editor switch; tested end to end; survival run 57 PASS |
| 2026-09-27 | Claude Code | A life for the wanderer (`PlayerVitals`): health, food, water and rest bars on a new top-left card (`VitalsCard`) with ten drawn faces for moods, hunger/thirst/tiredness in village time, sleep, fall damage, thorns, fainting home; nutrition for every food and drink, crops eaten raw (right-click), drinking at the well, brook, spring and pond; ten wild berry bushes by season in the streamed world (`Berries`, `BerryBush`); felled trees break into 2–3 logs and rocks into 3–4 lumps of stone gathered by walking over them; satchel card capped; save v6; 7 languages; 587 checks passed (1 pre-existing failure from `0ba769a`'s Landscape tab) |
| 2026-09-27 | Claude Code | Tools in the KayKit look: the wanderer's axe is the pack's own (the Woodcutter's), every other hand tool redrawn chunky in colours from the axe's swatches; `SwingTurn` fixed so blades lead the pack's way; arm reach over the clips (to the back and belt when switching, down to a thing when picking up, with a bend, twist and lean), the thing carried in the drawn hand; `Interact` gesture for using things; villagers hold the Barbarian's axe and mug and the Mage's book in the pack's pose, with carry layers so the axe never hangs head down and the mug stays upright (clip probe); fixed a `FurniturePlacement` Awake race; 519 checks PASS. |
| 2026-09-27 | Claude Code | Free CC0 characters (KayKit Adventurers, Quaternius animals and monsters, licences beside them): the wanderer shown as the KayKit Rogue with its own walk, run and tool clips (`AnimatedWanderer`), dressed by the wardrobe (atlas repainting in `CozyQuest/Storybook textured`, hand-made hats, glasses and bags worn on it, eight new KayKit hats and outfits in seven languages, a 12-card window), tools held at their own angle and swung with the hand; three villagers from one model (`VillageNpc`); animals and a slime (`AmbientCreature`); homestead zones kept on every rebuild; 514 Unity checks passed; 556 renderers |
| 2026-09-26 | Claude Code | Highland and a new wanderer: a 3 m north plateau (the mine in its cliff, the spring falling from its rim) and a 1.5 m west bench with strata cliffs, grassy tops, back slopes and stone steps (`VillageBuilder.Highland.cs`); trees raised onto it; `RaisedGround` and creatures finding raised ground; a five-heads-tall wanderer with skinned shirt and trousers, new face and hair, refit bags and straps, rig constants for the new proportions; 9 new checks, chair check reworded; 499 Unity checks passed; 551 renderers |
| 2026-09-26 | Claude Code | Starter homestead art pass: shared `ArtPalette`; flagstone paths with soft verges; a brook with a spring, waterfall and flowing-water shader into the pond; arched footbridge; open-fronted workshop with its own cutaway; open furniture yard; firs, birches and willows with carved trunks; every village prop (fences, signs, bench, boulders, lanterns, stall, mine, barrel, flowers, cottage furniture and door) redrawn without primitives; stray root Cube removed; quieter day grade; `FurnitureInstance.Start` → `StartWork`; primitive audit, quick homestead check and in-play homestead review; 490 Unity checks passed; 527 renderers (was 788) |
| 2026-09-26 | Claude Code | Every one of the 200 furnishings works (48 stations with recipes and fuel, 40 stores, planters, animals, lamps, beds, seats, 60 one-off actions, effects round them), {Use} uses / hold {Use} picks up; 69 goods with pictures; 66 recipes; bench tiers and made materials in furniture costs; buffs; a recorded CC0 sound for every action, station, animal and bird (96 new Freesound sources + Kenney packs); ~420 keys in 7 languages; save v5; 480 Unity checks passed |
| 2026-09-26 | Claude Code | 200 furnishings each modelled on their own with Sculpt (one mesh, one renderer, own picture; replaces 12 primitive shapes); CRAFT page with 12 category tabs and pages; furniture names and messages in all 7 languages (230 keys); wildlife stands on real surfaces and never walks, hops, flies or swims through things; fixed Unity-null `??` in the furniture preview; 427 Unity checks passed |
| 2026-09-25 | Codex | Added the 100-item homestead crafting catalogue and first-slice plan; documented current wildlife-audio gap and the light-weight positional audio design; linked both handoffs from AGENTS and the wildlife documentation |
| 2026-09-25 | Codex | Reactive wildlife: shared alerts from axe blows and falling village or streamed trees; birds perch at a local crown point and sway with the wind; prey flee and foxes hunt with data-backed creature instincts; added wildlife handoff documentation; 401 Unity checks passed |
| 2026-09-25 | Claude Code | Streamed world: 512 × 512 m in 8 × 8 chunks of 64 m round the village (3 × 3 loaded, 5 × 5 drawn from afar, pooled, one chunk a frame); farming, felling, mining, building and homesteads anywhere; stable chunk and resource ids; save v3 keeps only world changes, old saves load; see-through wild foliage; fixed cloned plots coming up sown and saves losing plots past 24; handoff `Documentation/WORLD_STREAMING.md`; 399 Unity checks passed |
| 2026-09-25 | Claude Code | 100 kinds of wildlife (25 fish, 30 birds, 35 insects, 10 animals) about the village by hour and season; pickaxe (rocks), shovel, bug net, hand lantern; minimap side in Settings (DISPLAY, left by default); deeper pond; AGENTS.md systems map; 357 Unity checks passed |
| 2026-09-25 | Claude Code | Minimap in the corner and a whole-village map on M (map camera drawn twice a second while shown, named places, home flag, facing arrow); 7 languages; coin purse and order board installed in place; 334 Unity checks passed |
| 2026-09-25 | Claude Code | Hammer building (14 blocks, 4 house plans, ghost, palette), rocks for stone, trees that regrow; CRAFT tab with 14 recipes; fishing with a rod, 8 baits and 25 fish in 6 families, 1–5 stars, reeling bar; a pond with a dock; the well rebuilt; 321 Unity checks passed |
| 2026-09-25 | Claude Code | Clock, 28-day seasons, day and night, cottage bed that ends the day; soil moisture over time; growth and quality fertiliser; 3–5 growth stages with flowering; 1–5 star harvests; crop seasons; save/load (auto + 3 slots); seven languages in separate files with their own typefaces and Arabic shaping; 292 Unity checks passed |
| 2026-09-24 | Claude Code | 100 crops in 8 kinds with their own models and icons; seed stall at the market; meadow plots need water at each stage; watering can (slot 5, 20 waterings) filled at the well; seed pouches by crop with a crop badge; 246 Unity checks passed |
| 2026-09-24 | Claude Code | Grass must be cut before tilling; sickle (low sweep, tidy rows and patterns, kept in the bag) gives fibre; fixed saved empty slots turning into hoes; 221 Unity checks passed |
| 2026-09-24 | Claude Code | Farming patterns (1 to 12 plots, across or ahead) for the hoe and seeds, Q and a picker beside the hotbar; 24 meadow plots; 216 Unity checks passed |
| 2026-09-24 | Claude Code | Tidy rows for the hoe (T, switch beside the hotbar); plots may touch; neighbouring soil joins into one bed (16 shapes); 210 Unity checks passed |
| 2026-09-24 | Claude Code | Dropped things lie still once they land (no more spinning or bobbing); 205 Unity checks passed |
| 2026-09-24 | Claude Code | Picking up is shown: bend down, take it in hand, put it in the bag or carry a tool to where it rides; 205 Unity checks passed |
| 2026-09-24 | Claude Code | Drop with G or by dragging out of the bag, pick up with E; Settings behind a gear (key rebinding with swap, volumes); How to play behind an (i) replaces the on-screen key list; keys in every prompt follow Settings; 204 Unity checks passed |
| 2026-09-24 | Claude Code | Knees and a looser walk and idle; arms joined at the shoulder; axe carried hatchet-sized in the back of the belt; tool changes put the old tool back and fetch the new one from where it rides; same key or X for empty hands; 188 Unity checks passed |
| 2026-09-24 | Claude Code | Hand-modelled wanderer; tools ride on the body (hoe slung, axe in the belt, seed pouch on a strap); wardrobe of 26 items with bag-sized backpacks and face-item rules; C character window with a turning portrait; parchment, leather and brass HUD in Nunito; 182 Unity checks passed |
| 2026-09-24 | Claude Code | All sounds replaced with CC0 field recordings: surface-aware footsteps, real chops and tree fall, door, satchel, garden, body, meadow and breeze ambience; sound bank and service; 166 Unity checks passed |
| 2026-09-24 | Claude Code | Elbowed arms and two-handed hoe and axe actions with torso turn; natural one-hand carry; recorded Kenney CC0 chop/soil/creak/crash sounds; pose review tool; 172 Unity checks passed |
| 2026-09-24 | Claude Code | Item icons rendered from the real hoe, axe, crop, seed and log models; felled trees topple, land with leaves and a crash, then clear to a stump; 172 Unity checks passed |
| 2026-09-24 | Claude Code | Golden hour art pass: perspective diorama camera, golden light and grading, modelled crops with 3 growth stages, modelled hoe and axe, hedgerows, garden props, tulip bed, outer woodland, sunbeams, pollen; `Sculpt` kit, Storybook lit shader, art review shots, `SaveMesh` refill fix, double-jump check fix; 169 Unity checks passed |
| 2026-09-24 | Codex (Astra) | In-place storybook art pass: natural meadow color, varied canopies, batched cottage and village detail, flower clusters and neutral daylight; final validation in progress |
| 2026-09-23 | Codex | Added generated hoe/axe whooshes and separate soil/wood impact sounds, synchronized to the tool strike; 155 Unity checks passed |
| 2026-09-23 | Codex | Locked the original warm low-poly visual foundation: rebuilt palette and tri-light lighting, plus a procedural well, market stall, lanterns, flowers, crates, and produce; 151 Unity checks passed |
| 2026-09-23 | Codex | Expanded the in-hand bar to 10 slots; replaced unreliable UI-event drag handling with direct Input System dragging; icon-only preview and gold drop-target feedback; 151 Unity checks passed |
| 2026-09-21 | Codex | Reworked satchel into icon-based upper backpack plus lower IN HAND quick slots; added tool stow/restore and migration for existing scene data; 152 Unity checks passed |
| 2026-09-17 | Claude | Held tool no longer clips the character: hand carries outboard of the sleeve, narrower blade, piercing play check |
| 2026-09-17 | Claude | Tools are held: hand grip node on the rig, tool follows the arm, swing retuned around the fist; fixed the 1/2/3 tool keys |
| 2026-09-16 | Claude | M2 start — farming loop: `FarmPlot` beds sown and picked with E, `PlayerBag` satchel, HUD panel, three crops |
| 2026-09-16 | Claude | Walk-in cottage: hollow house, per-building soft cutaway, hinged door on `E`, cottage teleport deleted |
| 2026-09-16 | Codex | Added `Documentation/ART_DIRECTION.md`: original warm fantasy-village visual target, reference boundaries, and next art-pass priorities |
| 2026-09-16 | Claude | Ground cover: colour shards, worn earth along the lane, ankle-high grass, pebbles. 10 draw calls |
| 2026-09-16 | Claude | Draw-call fix: undergrowth baked into shared cluster meshes, foliage shadows trimmed, 2 shadow cascades. 5,200 → ~1,650 draws |
| 2026-09-16 | Claude | Living meadow: wind field, swaying grass and foliage, broadleaf canopies, leaf litter, drifting leaves; new play checks |
| 2026-09-16 | Astra | Running, procedural walk animation, footstep audio, wall recoil, camera look-ahead, `START_HERE.md`, validation report (commit `4f5ce5c`) |
| 2026-09-15 | Astra | Village builder, materials, meshes, player motor, camera, HUD, first play check (commit `b7053a5`) |
| 2026-09-15 | Manas | Unity project initialized (commit `5d2dea0`) |
