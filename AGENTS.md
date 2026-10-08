# Working on CozyQuest

Instructions for any AI agent on this project (Claude Code, Astra, Cursor, Copilot, …).

## The one rule

1. **Start every session by reading `PROGRESS.md`.** It says what is done, what is in flight, and what is next.
   If the work changes visuals, read `Documentation/ART_DIRECTION.md` immediately afterwards.
2. **End every session by updating `PROGRESS.md`.** Move finished items to Done, add a Changelog row with today's date and your name, and set `Last updated` / `Last updated by`.

If you skip step 2, the next agent starts blind.

## Project

CozyQuest ("Willowmere") is a cozy exploration/farming game in Unity 6000.4.10f1 with URP and the new Input System.

- `Assets/Scenes/SampleScene.unity` — the whole playable scene. Ready to Play, no generator step needed.
- `Documentation/CODE_GUIDE.md` — **how the code is laid out**: the folders, where new code goes, and the shared helpers
  and components to reuse (`Flat`, `StableHash`, `HangFromHand`, `EditorCommon`…). Read it before adding code.
- `Assets/CozyQuest/Scripts/` — runtime, one folder per feature (`Common`, `Core`, `Player`, `Farming`, `Town`, `World`,
  `UI`…; CODE_GUIDE.md lists them). A file's folder changes nothing in the code; move a file with its `.meta`.
- `Assets/CozyQuest/Editor/` — `Builder/` (`VillageBuilder*.cs`, the scene generator, split by area into folders),
  `Checks/` (`VillagePlayCheck*.cs`), `Reviews/`, `Import/`, `Common/` (`EditorCommon`, `Sculpt.cs`, the vertex-coloured
  modelling kit for props, crops and tools); `VillageShots.cs` (art review renders) is in `Reviews/`.
- `Assets/CozyQuest/Materials/`, `Meshes/` — original local art.
- `START_HERE.md` — how a human plays and edits the village.
- `Documentation/PlaytestReport.txt` — the last validation result.
- `Documentation/ART_DIRECTION.md` — approved visual target and rules for visual changes. Read it before changing scene art.

## What the game has (a map for agents)

What exists today, where it lives, and how it is made. `PROGRESS.md` has the history and the latest check count;
this is the map. Runtime scripts are in `Assets/CozyQuest/Scripts/<Feature>/`, builders in `Assets/CozyQuest/Editor/Builder/`
(`Documentation/CODE_GUIDE.md` has the folders).

| System | Runtime scripts | Data / assets | Built by (Editor) |
|---|---|---|---|
| The wanderer: walking, running, jumping, the rig, picking up, wardrobe (about five heads tall; the shirt and trousers are skinned to the rig's parts) | `VillagePlayer`, `VillageWalkAnimation`, `PlayerInteractor`, `Wardrobe`, `CharacterWindow` | `Wardrobe/` catalogue | `VillageBuilder.Wanderer.cs` (proportions and `BodyBones` at the top) |
| Camera (the high isometric view: orthographic, 52° down, soft follow, mouse-wheel zoom, drawn back with the hammer; roofs, walls, props and trees over the wanderer thin out, `Shaders/CozyWorld.hlsl`) and HUD: down the left the wanderer's card (face, place, date, time, four bars, coins), the good turns and the quest card (fold, close; J opens the quest page); what is picked up in fading lines above the minimap; a small red line by the wanderer when something cannot be done; the tool's name over the hotbar for a moment; the hotbar and prompts. Sized by the interface size (Settings → Display) and stacked to fit any screen | `VillageCamera`, `VillageHud`, `VitalsCard`, `UI/Hud/HudLayout`, `UI/Hud/QuestTracker`, `UI/Hud/QuestWindow`, `UI/Hud/Quests`, `UI/Hud/PickupFeed`, `UI/Hud/RefusalText`, `UiFonts`, `LocalizedText` | `Textures/UI/` | `VillageBuilder.cs` (`BuildHudLayout`), `VillageBuilder.Ui.cs`, `VillageBuilder.Survival.cs` (`BuildStatusCard`), `VillageBuilder.Hud.cs` (`BuildHudExtras`) |
| Life: health, food, water and rest (0–100 bars running down in village time, faster running, water in summer, food in winter; slowly asleep, when rest fills), a face for each `Mood`, starving, thirst and exhaustion wearing health away, hard landings and thorns hurting, fainting home to the next morning, slower steps when low; drinking at the well, the brook, the spring and the pond | `PlayerVitals` (`Nutrition`, `Mood`, `Steady` for the checks), `VitalsCard`, `DrinkingWater`, `VillageWell`, `CottageBed` (sleep rates, `PassOut`) | what each thing gives: `Goods` (`food`, `water`, `health`, `rest`), crops raw by `Goods.Raw`; faces and bar pictures `Textures/UI/Face *.png`, `Icon *.png`, `Bar *.png` | `VillageBuilder.Survival.cs` (`InstallSurvival`, `FacePixel`, `BuildDrinkingWater`) |
| Wild berry bushes: 10 kinds out in the streamed world, each fruiting in its own seasons, picked with {Use} (thorny ones scratch bare hands), bare until they fruit again | `Berries` (`BerryKind`), `World/BerryBush`, `ChunkLayout.berries` (grown from a seed of their own, after everything else), `WorldChunk` | `World/Chunk kit.asset` (`berryBushes`, `berryBare`); the berries are goods | `VillageBuilder.Survival.cs` (`BerryLooks`, `BerryBushMesh`, `DrawBerries`), baked by `BuildChunkKit` |
| Windows: bag (BAG / CRAFT tabs), Settings (controls, sound, language, saves, display), How to play, seed stall, map | `InventoryWindow`, `CraftPanel`, `SettingsWindow`, `InfoWindow`, `SeedWindow`, `WorldMap` | | `VillageBuilder.Menus.cs`, `.Building.cs` (craft tab), `.Map.cs` |
| Tools in hand (`ToolKind`): hoe, axe, seeds, sickle, watering can, fertiliser, fishing rod, hammer, pickaxe, shovel, bug net, hand lantern | `PlayerToolbelt` (use, hints, pieces), `VillageToolAudio`, `GroundItems` | `Textures/Icons/`, `Crops/Item icons.asset` | `VillageBuilder.cs` (`BuildTools`), `.Crafted.cs`, `.Watering.cs`, `.Fishing.cs`, `.Tools.cs`, `.Icons.cs` |
| Farming: meadow plots, cutting grass, tilling, 100 crops, watering, fertiliser, stars | `MeadowFarming`, `FarmPlot`, `CropCatalog`, `Items` | `Crops/Crop catalogue.asset` | `VillageBuilder.Crops.cs`, `.Watering.cs` |
| Trees and rocks: a felled tree breaks into 2–3 logs where it falls, a rock into 3–4 lumps of stone (ground pieces, one each, gathered by walking over them); both come back after days | `ChoppableTree`, `ChunkTree`, `BreakableRock`, `IChoppable` (what the axe needs), `GroundItems.Scatter`, `GroundItem.gather` | `GroundItems.log`, `.rubble` | `VillageBuilder.cs`, `.Building.cs` (`BuildRocks`), `.Survival.cs` (`BuildGroundPieces`) |
| The streamed world and the whole-map environment: the map found in the scene (terrains, ground marked `EnvironmentGround`, the streamed area set in the Inspector) and covered by chunks of the size set in the Inspector (today 512 × 512 m, 8 × 8 of 64 m); every chunk grows trees, bushes, rocks, grass, weeds, flowers, pebbles and a woodland floor (logs, stumps, mushrooms, ferns) by the rules of its land (areas marked `EnvironmentArea`: settlement, hand-made, path, building, farm, water, clear); 3 × 3 loaded whole round the wanderer, the whole map drawn from afar; the world's edge | `World/`: `EnvironmentSystem`, `EnvironmentArea`, `EnvironmentGround`, `EnvironmentRules`, `WorldGrid`, `WorldStreamer`, `WorldChunk`, `ChunkLayout`, `ChunkTree`, `ChunkResource`, `GroundTile`, `ChunkKit`; `Shaders/WildFoliage.shader` | `World/Chunk kit.asset`, `Meshes/Kenney *` (Kenney's nature, recoloured), `Meshes/Wild *` (grass tiles), `Imported/Kenney/NatureKit/` | `VillageBuilder.World.cs` (`InstallWorld`, `InstallEnvironment`), `VillageBuilder.KenneyNature.cs` (the map's nature from Kenney's kits; woodland floor), `EnvironmentSystemEditor.cs` (Inspector buttons, editor preview, report) — see `Documentation/WORLD_STREAMING.md` |
| The wide lands (2026-10-05): the map 1000 × 1000 m round the vale — mountains with snow, a tarn, pine and maple hills, forests, a steppe of mesas, a marsh, the mere, two rivers, five waterfalls, paths and footbridges; five hamlets with their own people and shops; twelve abandoned houses; the HUD names the place; the map's whole-lands view on a click | `World/WideLands` (the baked map: height, biome, water, flags; `Places`), `World/FarPlace`, `WorldChunk` (`Tone`, `BuildWater`), `ChunkLayout` (biomes, boulders), `Town/TownLife` (`primary`, `All`), `WorldMap` (`ShowLands`) | `World/Wide lands.bytes`, `.json`, `Textures/UI/Wide lands map.png` — made by `Documentation/Tools/make_wide_lands.py` | `VillageBuilder.WideLands.cs` (`CozyQuest → Wide lands → Install the wide lands`, `Library/CozyQuestLands.request`), `.WideLandsWater.cs`, `.WideLandsHamlets.cs`, `.WideLandsFolk.cs`, `.WideLandsRuins.cs` — see `Documentation/WORLD_STREAMING.md` "The wide lands" |
| The wide lands' creatures: 150 kinds (50 Ultimate Monsters bodies × 3 forms) by land, hour and danger, brought in round the wanderer out on the lands, never in hamlets, water or up cliffs | `MonsterKinds` (bodies, forms, kinds), `WildMonsters` (the spawner, `Bring`, `Seen`), `Monster` (`Become`, `WildOpen`, `Chasing`) | `Imported/Quaternius/UltimateMonsters` (CC0); names `monster.{body}`, `monster.form.{form}` | `VillageBuilder.WideLandsMonsters.cs` (`Library/CozyQuestWildLineup.request` photographs them) |
| Stumps and homestead claims: the shovel digs a stump out (two strikes, a log); inside a homestead flag's 40 × 40 m claim the tree never grows back, elsewhere it does on its day; the claim's border shows with the shovel or hammer in hand | `HomesteadClaim`, `ChoppableTree`/`ChunkTree` (`DigStump`, `DugOut`), `WorldStreamer` (`IsDugOut`, `ClearedForGood`), `BuildWorld.Flags` | saved: `stumpDug`, `worldDug`, `worldCleared` | `VillageBuilder.WideLands.cs` (`InstallClaims`) |
| Crafting: 218 recipes under 12 category tabs (tools, fishing, farming, then the furniture by use), a page at a time; takes from the bag and any store within 6 m; furniture from tier 2 is made near a bench | `Recipes` (`CraftCategory`, `CategoryOf`, `In`, `StockOf`, `HasBench`), `CraftPanel`, `Stock` | code (`Recipes.All`); see `Documentation/HOMESTEAD_CRAFTING_CATALOGUE.md` | `VillageBuilder.Building.cs` (`BuildCraftTab`) |
| Furniture: 200 placeable pieces, each with its own `Sculpt` model and picture; one renderer each when placed | `Furnishings` (definitions, footprints, costs), `FurnitureCatalog`, `FurnitureWorld`, `FurniturePlacement` | `Furniture/Furniture catalogue.asset` (meshes inside, with each piece's other look: put out, bare soil, gate open), `Textures/Icons/Furniture/` | `VillageBuilder.Furniture.cs` (bake, icons, vocabulary), `.FurnitureKit.cs`, `.FurnitureDesignsA`–`D.cs` (`InstallFurniture`) |
| What furniture does: stores, stations (recipes, fuel, jobs), lamps, planters, animals, beds, seats, water, effects on things round it, one-off actions; {Use} uses a piece, holding {Use} picks it up; the window it opens | `FurnitureUses` (one line per piece), `FurnitureInstance` (state and behaviour, ticked in village minutes), `FurnitureWindow`, `Homestead` (one-off actions, sleep, sit, mail, quest board, digging), `FurnitureText` (what each says it does), `FurnitureAudio` (station loops) | saved per piece (`FurnitureState`) and for the homestead (`HomesteadState`) | `VillageBuilder.FurnitureWindow.cs` |
| Goods: 69 things the homestead makes or gathers (planks, bricks, cloth, glass, iron, eggs, honey, bread, soups, jams, teas…); 66 station recipes; selling prices | `Goods` (bag keys `goods.<id>`, prices, what stores keep), `Workshop` (recipes), `Items` | `Textures/Icons/Goods/` | `VillageBuilder.Goods.cs` (models and pictures) |
| Buffs: well fed (faster), rested (harvests a star better), fresh (creatures let you closer), lucky (fish), sharp tools | `PlayerBuffs` (on the wanderer; HUD card under the clock) | saved in `SaveData.buffs` | `InstallFurniture` adds it |
| Building with the hammer: the town kit (Kenney's Fantasy Town Kit, CC0): 117 designs in 9 tabs (166 blocks, three-metre pieces on a three-metre lattice, several to a square), 8 plans, the homestead flag; the first kit's 479 one-metre blocks kept `retired` so older saves load. What is built is bent a little by hand, its windows light up of an evening, its chimneys smoke, grass grows along its walls | `BuildTool`, `BuildWorld` (`Lattice`, `Snap`, `KeyOf`, `Stands`), `BuildPanel`, `BlockCatalog` (`BlockType.span`, `fills`, `hinge`, `retired`), `MeshBundle`, `SettlementMarker`, `Handmade`, `ChimneySmoke` | `Building/Block catalogue.asset` (the list and plans), `Building/Block models - Town kit.asset` (the kit's models), `Building/Block models - {Tab}.asset` (the first kit's), `Imported/Kenney/FantasyTownKit/` | `VillageBuilder.KenneyKit.cs` (conversion, designs, `KitHouse`, plans), `KenneyImport.cs`, `VillageBuilder.Building.cs` (`BuildBlockCatalog`); the first kit: `.BuildKit.cs`, `.BuildDesigns*.cs`, `.BuildLandscape.cs` |
| Fishing: the pond, rod, 8 baits, 25 fish, the reeling bar | `FishingRod`, `ReelGame`, `ReelPanel`, `FishingWater`, `FishCatalog` | `Fishing/Fish catalogue.asset` | `VillageBuilder.Fishing.cs` |
| Wildlife: 100 kinds (25 fish, 30 birds, 35 insects, 10 small animals), alerts and instincts | `Wildlife`, `CreatureCatalog` | `Wildlife/Creature catalogue.asset` | `VillageBuilder.Wildlife.cs` (species), `.Creatures.cs` (models); see `Documentation/WILDLIFE_BEHAVIOUR.md` |
| Economy and homesteads (M3): coins, market orders, paid stall | `PlayerWallet`, `MarketOrders`, `SeedWindow` | | `VillageBuilder.cs`, `.Building.cs` (`InstallEconomyParts`) |
| Map: minimap (either bottom corner) and the land round the player on {Map} (centred on their chunk, 192 m across) | `WorldMap` | | `VillageBuilder.Map.cs` |
| Time, seasons, day and night, sleeping | `VillageClock`, `VillageDaylight`, `CottageBed` | | `VillageBuilder.Time.cs` |
| Saving and loading (version 6: the world's changes by id, berry bushes picked among them; what each furnishing holds and does; the homestead; buffs; the wanderer's four bars; logs and stone left lying) | `SaveGame` (`SaveData`), `PersistentWorldId`, `WorldStreamer` (`Saved`, `Restore`) | JSON in `persistentDataPath/Saves` | |
| Seven languages | `Lang`, `ArabicText`, `LocalizedText`, `UiFonts` | `Resources/Languages/*.txt`, `Imported/Fonts/` | `Documentation/Tools/make_fonts.py` |
| Sound: every action, station, animal and bird; a night bed of crickets; loops for working stations; fighting (each weapon's swing and blow, `WeaponType.swing`/`.hit`/`.pitch`; shots and where they land; the creatures' voices by kind and size, `Monster.Voice`; the wanderer hurt) | `VillageSounds` (`Play`, `PlayAt`), `VillageSoundBank` (`Sfx`, `Loop`), `VillageFootstepAudio`, `FurnitureAudio`, `Wildlife.AnimalCall` | `Imported/Freesound/`, `Imported/Kenney/`, `Imported/OpenGameArt/` (each its `manifest.json` and README credits; CC0 only, the licence read on each source's own page); new takes cut with `Documentation/Tools/cut_sounds.py` | `VillageBuilder.Audio.cs` (`Takes`: one loader for every folder) |
| Art: the shared palette and the starter homestead (paths, brook and spring, footbridge, workshop, yard, four kinds of tree, props in the furniture kit's hand) | `ArtPalette` (every colour), `WorldChunk.Tone` (the ground's colour, meadow and chunks alike); `Shaders/BrookWater.shader` | `Materials/Brook water.mat`, `Meshes/` (path pieces, brook, bridge, workshop, crowns, trunks…) | `VillageBuilder.Homestead.cs` (the plan, paths, clearing, pipeline), `.Brook.cs`, `.Workshop.cs`, `.Props.cs` — see `Documentation/ART_DIRECTION.md` "Starter homestead" |
| Imported CC0 characters: the wanderer shown as a KayKit adventurer (the hand-built rig still runs unseen underneath; the wardrobe dresses it through `WardrobeItem.puppetParts` / `puppetCells`), three villagers from one model, a few Quaternius animals and a slime | `AnimatedWanderer` (drives the puppet's Animator, holds tools in its hand, reaches its arms to the holsters and to things picked up, gestures at what is used), `VillageNpc` (villagers, with a carry layer for the arm that holds something), `AmbientCreature`; the tools, furnishings, goods and small things are drawn in the KayKit look (the pack's own axe; every tool handle is the axe's, heads built with `Editor/Common/KitMesh.cs` in `VillageBuilder.KitTools.cs`; furnishings and goods through the shared furniture helpers with `Sculpt.Chamfer`, `Sculpt.Grade` and `Sculpt.crease`; `CozyQuest → Tools: render the lineup` for a side-by-side); `Shaders/StorybookTextured.shader` | `Imported/KayKit/`, `Imported/Quaternius/` (licences beside them), `Characters/` (controllers, materials, recoloured atlases) | `VillageBuilder.Characters.cs` (`InstallCharacters`), `CharacterImport.cs` (import rules) — see `Documentation/FREE_CHARACTER_ASSETS.md` |
| The highland: a 3 m plateau in the north (the mine's cliff, the spring's fall) and a 1.5 m bench in the west, stone steps up both | `RaisedGround` (marks its colliders; `Wildlife.SurfaceAt` finds it from above) | `Meshes/North rise *`, `West bench *`, `Highland steps *` | `VillageBuilder.Highland.cs` (`Rises`, `HighlandSteps`; built by `BuildHomestead`) — see `Documentation/ART_DIRECTION.md` "Highland" |
| Willowmere town, south of the village: 25 buildings of the town kit round a paved square with a fountain, streets, a park and a farm, and 25 townsfolk living their days by the clock (asleep at night but the watch, at work, walking the paths, out in the square of an evening; {Use} talks to them in a bubble); the town's places on the map and the HUD | `Town/TownLife` (places, path graph, `Route`, market day), `Town/Townsfolk` (the day's plan, walking, poses, talking), `Town/TownModels` (a building put together from its blocks when it loads), `Town/TownBubble`; its `EnvironmentArea`s (the whole-map environment keeps the wild off its streets, buildings and fields, grows few trees in it, grass and flowers along its edges) | `Characters/Townsfolk.controller`, `Characters/Materials/Townsfolk *.mat`; names and lines `npc.*`, `job.*`, `town.*` in the language files | `VillageBuilder.Town.cs` (plan, buildings, square, fountain, fields, props, places, paths), `.Townsfolk.cs` (the people and their days, the bubble, map pins); `CozyQuest → Build the town` |
| The vale's gardens (2026-10-08): Fern's kitchen garden, Otto's terrace field and Wren's far-bank beds grow the crop catalogue's crops, every bed at its own stage; each morning the keeper picks the day's bed into a basket, takes it to a stall (the pick lies on the counter and sells down through the day) and sows the bed again; all by the village clock, nothing saved; kept from the hoe and the hammer | `Town/FolkGarden` (beds, the day's schedule, drawing the crops and the counter's heap), `Town/Townsfolk` (`garden`, `basket`; `TownActivity.Garden`, `Sell`; `Unfinished`: work is finished before the day goes on) | crops from `Crops/Crop catalogue.asset`; `Meshes/Vale harvest basket.asset`; lines `town.say.picking`, `.sowing`, `.selling` | `VillageBuilder.ValeGardens.cs` (`ValeGardenPlans`: rects, rows, crops, stalls; `CozyQuest → Vale gardens`, `Library/CozyQuestGardens.request`, changes only the gardens, their fence and keepers, then lays the people's ground again and walks every way); the vale build calls the same steps |
| Playing the running game from outside (for AI assistants): the game bridge and the CozyQuest MCP server | `Bridge/GameBridge` (127.0.0.1:47777, one JSON line each way; starts itself in the editor and development builds), `Bridge/BridgeCommands` (state, inventory, nearby, walk_to, use_tool, interact, eat, sleep, screenshot, debug helpers), `Bridge/BridgeJson`; `VillagePlayer.Autopilot`, `PlayerInteractor.Current` | `Tools/cozyquest_mcp.py` (stdio MCP, standard-library Python), `.mcp.json` | `GameBridgeMenu` (on/off), `Library/CozyQuestPlay.request` |
| Checks and reviews | | `Library/CozyQuestValidation.txt`, `Library/CozyQuestUi/`, `Library/CozyQuestPoses/`, `Library/CozyQuestMap.png` | `VillagePlayCheck.cs`, `VillageUiReview.cs`, `VillagePoseReview.cs`, `VillageMap.cs` |

Every rebuild path (`Build`, the wanderer rebuild, the golden-hour pass) ends with the same install steps, in order:
`InstallCrops`, `InstallTime`, `InstallCraft` (catalogues, pond, well, build world, rocks, palette, craft tab, starter
tools, purse and order board), `InstallFurniture` (bakes the 200 models and pictures when their design number is newer,
then the CRAFT page and its tabs, and the furniture window), `InstallMap`, `InstallWildlife`, `InstallCharacters` (the
imported wanderer puppet, villagers and creatures), `InstallSurvival` (the vitals, the wanderer's card, the berries'
pictures, the log and stone pieces and the drinking places; after `BuildHomestead`, whose brook it drinks from), then
`InstallWorld` (last, and it bakes the berry bushes into the chunk kit: after the golden-hour art
in `Build` and the golden-hour pass, which no longer paint land past the meadow). A new system adds its install step
there. The golden-hour pass starts with `ReshapeHomestead` (the paths, village props, mine, fences, flowers, trees and
cottage furnishings, so the install steps measure them) and adds `BuildHomestead` (brook, footbridge, workshop, the
ground cleared and kept clear under them, and the highland with its steps) after `BuildGoldenHour`; `Build` calls
`BuildHomestead` at the same point. `ReshapeHomestead` also raises the trees that stand where the highland rises.

### The world past the village

The village sits in a streamed world of chunks; nothing out there is in the scene. **The map's size is found, not
written**: the `EnvironmentSystem` scans the scene's ground and covers it (WORLD_STREAMING.md → "The whole-map
environment"). Never put a size, a bounds or a radius for the environment in code: widen the streamed area in its
Inspector, add a terrain or mark ground, and mark what a place is with `EnvironmentArea` (a new village: Settlement; its
paths, buildings, fields, water). Before changing where the player may farm, build or settle, or anything that grows out
there, read `Documentation/WORLD_STREAMING.md`. In short:
ground is `MeadowFarming.IsGround` (the meadow or a `GroundTile`), not the meadow collider; a teleport goes through
`VillagePlayer.TeleportTo` (it loads the ground first); chunk contents come from their seed and are never saved, only
the player's changes by id (`WorldGrid.ResourceId`); change how chunks grow and you bump
`WorldStreamer.LayoutVersion`; a chunk is three renderers, so never give wild things a renderer each.

**The map's nature is Kenney's** (since 2026-09-30; ART_DIRECTION.md → "Kenney nature over the whole map"): the wild
trees, stump, bushes, flowers, tufts, pebbles, rocks and woodland floor in `World/Chunk kit.asset`, the village's tree
crowns and trunks, bushes, grass patches, wildflowers and meadow rocks, and the town's garden trees and shrubs are
Kenney Nature Kit / Town Kit models recoloured by `VillageBuilder.KenneyNature.cs` (`CozyQuest → Kenney nature (whole
map)`, `Library/CozyQuestNature.request`). It swaps looks only: keep each kind's mesh count in the chunk kit (the layouts
depend on it) and rerun the pass (it checks that nothing about play changed) rather than editing meshes by hand. What
stops the wanderer is measured from the models, not set by hand (`Solidity`): the streamed trees' and village trees'
trunks reach round their crowns at body height, and bushes, logs, stumps, rocks and berry bushes get pooled colliders
as big as what they draw, so a new look never leaves an old-sized collider behind. Other rebuild passes end in it again while `Imported/Kenney/NatureKit` is present.

The village is no longer flat everywhere: the highland rises round its north and west. Its ground is not the meadow
(`IsGround` is false there, and its boxes are in `protectedGround` and `keepClear`), so nothing is tilled or built on
it. Anything that looks for the ground with a short ray from just above y 0 will start inside it: cast from above onto
`RaisedGround` instead, as `Wildlife.SurfaceAt` does.

### The town

Willowmere town (x −46…46, z −98…−23) is built into `SampleScene` by `BuildTown()` at the end of `Build`, or alone by
`CozyQuest → Build the town` (`Library/CozyQuestTown.request`), which replaces the `Willowmere town` group and nothing
else. The plan (streets, square, fountain, fields, lots) is the top of `VillageBuilder.Town.cs`; the town marks itself for the
whole-map environment from that plan (`TownAreas`: the town a settlement over `TownExtent()`, its streets, square and
garden paths paths, its buildings, fields and props), so moving a lot moves its areas too. Buildings keep only which piece goes where and are combined
when they load (`TownModels`); a building is one `Lot(id, style, x, z, yaw, squares wide, squares deep, storeys)` of the
town kit, its look from `SpecOf(lot)` and put together by `KitHouse` (the same generator as the hammer's plans).

A townsperson is one `Folk` in `TownFolk()` (`VillageBuilder.Townsfolk.cs`): an id and a job (add `npc.{id}` and
`job.{job}` to all seven language files, and `town.say.job.{job}` for what they say at work), a home lot, colours for the
Rogue atlas swatches, and optionally a borrowed head, hat or held thing. Their `day` is a list of stops,
`S(hour, place, activity, chance, other place, other activity, days)`: at that hour (±15 minutes, a little later in
winter mornings, later on summer evenings) they walk to the place along the town's paths and do the activity; with the
chance they go elsewhere instead; `days` limits a stop to market day (every seventh day) or the others. Places are named
spots from `TownSpots` / `TownDressing` (`P("bench sq1a")`), a house's door `D(lot)` (going `Inside` hides them) or its
yard `Y(lot)`. The plan is drawn from the day's seed, so a day replays the same; the clock jumping (sleep, loading)
snaps everyone to where they would be. Every place must be reachable on the path graph (`TownGraph`); the town check
walks every route. After the town is made solid, `ClearTownWays` moves nodes out of anything solid, cuts links that go
through something and ties each place to a node with a clear way into it; a child at play and the ambient animals only
run to spots they can reach straight. The town's runtime cost: 25 building renderers, clustered props, 25 skinned people (hidden indoors).

### Adding a tool

Append it to `ToolKind` (never reorder: saves keep the number). Then: its pieces in the hand (a builder method that
calls `ToolPiece`, no empty nodes under the held tool), `PoseTool` shows them, `Stash`/`Grab` say where it rides,
`UseSelected` does its work, the hint line, which action keys it swings with (`VillageWalkAnimation`), its sound
(`VillageToolAudio`), its icon (`IconNames`, `BuildIconModel`, `IconPose`), its dropped model (`GroundItems`,
`BuildGroundItems`), a recipe, `tool.<name>` and `recipe.<id>` text in every language, the pose review list, and a
play check. Run the pose review: no tool may pass through the body.

### Adding a furnishing

Add its English title to a category's row in `Furnishings.names` (its id is made from the title and saved in games:
never rename one). Give it a footprint in `Furnishings.Sizes` if it is not one square. Model it as a `case "<id>":` in
one of `VillageBuilder.FurnitureDesignsA`–`D.cs` from the kit (`FChest`, `FCupboard`, `FShelves`, `FTable`, `FChair`,
`FBed`, `FHut`, `FShelter`, `FFence`, `FLampPost`, `FPlanter`, `FCart`, …) and the vocabulary (`FBox`, `FPlank`,
`FLathe`, `FCask`, `FPot`, `FStones`, `FBricks`, `FGable`, `FFlame`, `FLeaves`, …). Keep it front to -z, standing on
y 0, inside its footprint (0.88 m a square), in the palette `FP`. If it is walked through or over, add it to
`OpenFurniture`. Bump `FurnitureDesigns`, add `furniture.<id>` to every language file, rebuild, and look at its
picture in `Textures/Icons/Furniture/`. The play check fails any piece without its own model and picture, or one
outside its footprint.

Then give it something to do: a `case "<id>":` in `FurnitureUses.Build` (a store and what it keeps, a station and
its recipes and fuel, a lamp and its fuel, a planter and where its plants stand, seats, a bed, water, an effect on
what is round it, or a `Special` action, and its comfort). Its description is made from that line (`FurnitureText`),
so it never disagrees with what the piece does. A piece that burns or glows is baked a second time put out (`fUnlit`:
`FFlame`, `FLamp` and `FP.Glow`/`Flame`/`Ember` change for it); a planter a second time bare (`fBare`: wrap its
decorative plants in `FPlants`, or use `FLeaves`/`FBlooms`, which leave themselves out); a gate open (`fOpen`). The
play check fails any piece that does nothing or says nothing.

### Adding a good or a station recipe

A good is a line in `Goods` (id, what it is, its price, and for food or drink the buff and its hours and what a mouthful
gives to the food, water, health and rest bars; something salty or dry takes a little water), a model in
`VillageBuilder.Goods.cs` (`DrawGood`; bump `GoodsDesigns`), and `goods.<id>` in every language file. A recipe is a
`W(...)` line in `Workshop` (what goes in, what comes out, village minutes, fuel), listed in the station's
`FurnitureUses` line. Outputs are bag keys, `fertiliser.<mix>`, or seeds of the crop put in.

### Adding a berry bush

Append a `K(...)` line to `Berries.All` (id, seasons, how many a picking gives, days to fruit again, thorny), a line in
the same place in `BerryLooks` (`VillageBuilder.Survival.cs`: leaves, height and width, berry colour, size, shape and
count), a `B(...)` good in `Goods` (price, food, water, health) and `goods.<id>` in every language file. Never reorder or
remove one: a chunk layout stores the kind's index. Keep at least three kinds ripe in every season. Look at it with
`CozyQuestBerryPreview.request`.

### Adding a creature

Add a line to `WildSpecs()` in `VillageBuilder.Wildlife.cs`: an id that never changes (saves remember which kinds were
seen), its group, how it moves (`CreatureMove`, which is also where it lives), its body plan (`Plan`, the model in
`VillageBuilder.Creatures.cs`), size, four colours, looks, hour and seasons. Add `creature.<id>` to every language
file. The pond's fish come from the fish catalogue. `Wildlife` draws creatures with `Graphics.RenderMesh` (no scene
objects, no colliders), a few of each group round the wanderer, and each moves on after a minute or two.

## Conventions

- Namespace `CozyQuest` for runtime, `CozyQuest.Editor` for editor code. Classes are `sealed` unless there is a reason not to be.
- The existing code is compact: short members, expression bodies, few comments. Match it.
- **Shared before copied** (Manas, 2026-10-08: "whatever can be a shared function should be, so the same thing is called
  from one place; note them down"): before writing a small helper, look in `Scripts/Common/` and `Editor/Common/`
  (`Flat` for ground distances and facing, `StableHash`, `Solidity`, `EditorCommon`…); when two scripts need the same
  thing, move it there and call it from both. Reusable behaviour is a component (`HangFromHand`, `HingedDoor`,
  `FolkGarden`). List every new shared helper or component in `Documentation/CODE_GUIDE.md`.
- Art is generated locally today: meshes and materials are built by `VillageBuilder`. Sound is recorded: CC0 takes
  from Freesound and Kenney, cut and levelled offline, credited in `Imported/*/README.md`.
  On 2026-09-24 Manas also approved **legally licensed external models** (CC0, or a purchased licence such as Synty).
  Follow "Third-party assets" in `Documentation/ART_DIRECTION.md` before importing anything, and keep the licence with it.
- New props are modelled with `Sculpt` and drawn with the `Storybook craft` / `Storybook foliage` materials:
  colour in the vertices, one mesh and one draw call per prop. Never draw a visible prop with `Box`/`Sphere`/`Cylinder`
  (the play check fails any bare primitive outside the cottage's walls); `Kit(sculpt, frame, seed, () => ...)` lets any
  prop use the furniture's vocabulary (`FPlank`, `FLamp`, `FCask`, `FStones`…).
- Colours come from `ArtPalette` (`Scripts/Core/ArtPalette.cs`), not from new hex strings. Homestead features (paths, the
  brook, the workshop, the yard) are laid out in the plan at the top of `VillageBuilder.Homestead.cs`.
- Nothing is generated at game start. The scene is real, editable objects.
- **Nothing is walked through.** Whatever the village and the town draw between the knee (0.35 m) and the head (1.6 m)
  stands in something solid; grass, flowers, water and what is walked on (paths, floors, steps, decks) are the named
  exceptions in `VillageBuilder.WalkedThrough` (`VillageBuilder.Solid.cs`). `CozyQuest → Make everything solid`
  (`Library/CozyQuestSolid.request`, also the end of every town build) measures every model's body-height cells
  (`Solidity.Boxes`), puts boxes where no collider stands yet under `Solid bodies` (`SolidBody`: in the way, never
  ground), leaves doorways open, and clears the townsfolk's paths of them. **Run it after any pass that adds or moves
  what stands in the village**, and check with `Library/CozyQuestSolidCheck.request` (`Library/CozyQuestSolid.txt`
  lists anything still walked through, by model and place). Feet that look for the ground use `Solidity.Floor`, which
  skips those boxes; anything that walks by itself picks only ways `Solidity.Clear` finds clear.
- Docs in this repo are written in English.

## Performance

This is a stylised village drawn with hundreds of small objects, so **draw calls are the budget that
bites first**, not triangles. Before adding scenery, bake repeated detail into shared cluster meshes at
build time rather than making one GameObject per blade, leaf or lump, and leave shadow casting off for
anything too small to read as a shadow from the elevated camera. The play check caps the scene at 900
renderers and 550 shadow casters.

The camera is the high isometric view (since 2026-09-30): orthographic, 52° down from the south-east, 45 m back from the
wanderer along its view (`VillageCamera.offset`), half the view's height 13 m in play (the mouse wheel 6.5–24, 34 with the
hammer). The URP shadow distance is 80 m, which covers the farthest ground of the widest view (about 72 m from the camera);
do not cut it back below that or shadows vanish at the top of a wide view. The near plane is 1 m on purpose: it keeps URP's
linear fog measured in true depth for an orthographic camera (the fog is a warm haze over the land furthest up a wide view).

## Seeing a change from outside Unity

The open editor watches `Library/` for request files: `CozyQuestLook.request` re-applies the golden hour art,
`CozyQuestShots.request` renders review views to `Library/CozyQuestShots/*.png` (look at them), and
`CozyQuestCheck.request` runs the play validation, `CozyQuestAudio.request` rebuilds the sound bank and ground map, `CozyQuestWanderer.request`
rebuilds the character, wardrobe and HUD, `CozyQuestUi.request` plays the scene and screenshots the HUD, bag and wardrobe to
`Library/CozyQuestUi/` (`CozyQuestUiCraft.request` does only the crafting, building and fishing views: the CRAFT tab,
the new well and the pond, a catch from the dock, the hammer's palette and ghost, and each plan built),
`CozyQuestHomestead.request` runs the golden-hour pass with the starter homestead, `CozyQuestPrimitives.request` lists every
renderer still drawn with a primitive to `Library/CozyQuestPrimitives.txt`, `CozyQuestStarterCheck.request` plays only the
homestead's checks (about a minute), `CozyQuestUiHomestead.request` captures six in-play homestead frames to
`Library/CozyQuestUi/homestead-*.png`,
`CozyQuestMap.request` saves a straight-down map of the whole village to `Library/CozyQuestMap.png` (the middle pixel is
world 0,0, x to the right, z up, about 40 pixels a metre; handy for finding open ground), `CozyQuestCharacters.request` rebuilds the imported characters (puppet, villagers, creatures), `CozyQuestProbe.request`
reports the imported models' sizes, bones, clips and atlas swatches to `Library/CozyQuestProbe.txt`, `CozyQuestStop.request`
leaves Play mode (for a run cut short when Unity lost focus), `CozyQuestBlockPreview.request` photographs the hammer's build
kit (every design in every material, sheets of ten designs, `Library/CozyQuestBlocks-{Tab}-{n}.png`; a tab's name as the
request's text photographs only that tab) without touching the scene,
`CozyQuestBlocks.request` rebuilds only the build kit's catalogue, pictures and palette, `CozyQuestNaNProbe.request` renders the
meshes known to carry normals of no length and counts NaN pixels to `Library/CozyQuestNaN.txt` (for a white blaze in play),
`CozyQuestTreeFade.request` puts the village trees on the see-through material and photographs one to
`Library/CozyQuestTreeFade.png`, `CozyQuestSurvival.request` installs only the vitals, the wanderer's card, the berry
bushes, the log and stone pieces and the drinking places, `CozyQuestBerryPreview.request` photographs the ten berry
bushes (laden and bare), a log and a lump of stone to `Library/CozyQuestBerries.png` without touching the scene,
`CozyQuestSurvivalCheck.request` plays only the vitals, eating, drinking, fainting, berry bush and game bridge checks
(about a minute), `CozyQuestPlay.request` just plays the village (for the MCP server's `start_game`), `CozyQuestUiSurvival.request` plays and photographs a tree breaking into logs, a rock into stone, a berry bush before
and after picking, the wanderer's card in five moods (and in Thai) and the bag with berries to `Library/CozyQuestUi/survival-*.png`, and
`CozyQuestIso.request` applies the isometric village look (camera, light, grade, materials' see-through and wind, the
nature rebuilt) and renders `Library/CozyQuestShots/iso-*.png` (`CozyQuestIsoShots.request` only the shots),
`CozyQuestLife.request` rebuilds the village-life dressing (market corner, cottage, lane, highland edges, the square's bunting)
and ends with the solid pass, `CozyQuestIsoProbe.request` lists what stands round the start to `Library/CozyQuestIsoProbe.txt`,
`CozyQuestWays.request` tells why the townsfolk's paths fall apart, if they do (`Library/CozyQuestWays.txt`),
`CozyQuestEnvironmentScan.request` scans the map, previews all of it and writes the environment report to
`Library/CozyQuestEnvironment.txt`, `CozyQuestEnvironmentInstall.request` installs the whole-map environment in the scene
(the system, the village's and the town's areas) and reports, `CozyQuestEnvironmentGrow.request` proves the map can grow
(1000 × 1000 m, a terrain added, both taken away again; `Library/CozyQuestEnvironmentGrow.txt`),
`CozyQuestKitPreview.request` photographs every model of the town kit as the builder converts it to
`Library/CozyQuestKit-{n}.png`, with what each claims in `Library/CozyQuestKit.txt`, and test houses to
`Library/CozyQuestKit-houses-front.png` and `-back.png`, `CozyQuestTown.request` rebuilds only the town (buildings, dressing, places, paths, townsfolk, map pins) and saves the
scene, `CozyQuestTownCheck.request` plays only the town's checks (about half a minute), `CozyQuestMarketCheck.request`
plays only the vale's market and combat checks (shops, buying and selling, a weapon's swing, the woods' creatures; about
half a minute, screenshots to `Library/CozyQuestMarketShots/`), `CozyQuestValeTop.request` photographs the vale from
straight above in picture space (u right, v up, a line every 5 m: `Library/CozyQuestValeTop.png`, for placing buildings),
`CozyQuestFolkProbe.request` shows why a townsfolk place is cut off (its cells, what is reachable from the square round it,
the colliders near; place names in `Library/CozyQuestFolkProbe.txt`, points in `.points`), `CozyQuestWeaponProbe.request`
reports the Modular Weapons models' sizes and colours, `CozyQuestUiTown.request` plays and
photographs the town (the square morning, evening and night, the smithy, the main street, the park, the farm, a talk
bubble, and three views from above) to `Library/CozyQuestUi/town-*.png`, and
`CozyQuestGardens.request` plants the vale's gardens and sets their keepers (`Library/CozyQuestGardens.txt`),
`CozyQuestGardenCheck.request` plays the gardens' checks (a morning lived at eight times the speed: picking, the market,
sowing; about a minute), `CozyQuestLands.request` installs the wide lands (map, falls, bridges, hamlets, ruins, creatures, the map view),
`CozyQuestLandsCheck.request` plays the wide lands' and the stumps' checks (a few minutes), `CozyQuestClaims.request` installs
the homestead claims, `CozyQuestWildLineup.request` photographs the 50 creature bodies to `Library/CozyQuestWildLineup*.png`,
`CozyQuestPose.request` renders the wanderer's tool poses
to `Library/CozyQuestPoses/` with a clipping report. After editing scripts, give Unity a few seconds in front to recompile
before queuing a request, or the request runs the old code. Scripts recompiled during Manas's Play session reset
non-serialized state; `VillageSounds` rebuilds its voices after that, but other components may not. **The editor only ticks while it has focus**, so a queued
request waits until Unity is the front window. Do not keep pulling focus if Manas is using the machine.

Before bringing Unity forward, compile outside it: `python3 Documentation/Tools/compile_outside_unity.py` (Unity's own
Roslyn, about six seconds, both assemblies, new files included). Then `Tools/unity_request.sh <Name.request> <result file>`
runs a request for you: it waits until no one has touched the machine for a minute, lets Unity recompile first (a request
left before that runs the old code), and waits for the answer (`... Library/CozyQuestValidation.txt 900 "^RESULT"` for a
play check). To show a behaviour in motion, `python3 Tools/film_game.py` records the running game into a captioned WebP.

## Playing the game through MCP

`.mcp.json` registers **cozyquest**, `Tools/cozyquest_mcp.py`: an MCP server (stdio, Python standard library only) with
tools to look at and play the running game — `game_status`, `start_game`/`stop_game`, `get_state`, `get_inventory`,
`look_around` (things near with ids), `get_messages`, `walk_to`, `face`, `select_tool`, `use_tool`, `interact`, `eat`,
`sleep`, `save_game`, `screenshot` (an image), `camera` (the isometric camera's zoom and angle; set `zoom` for a wide
screenshot), and for testing `debug_set_time`, `debug_skip_time`, `debug_set_vitals`, `debug_teleport`. Each call is one request to the game bridge (`Scripts/Bridge/GameBridge.cs`) on **127.0.0.1:47777**
(`COZYQUEST_PORT`), which carries it out on the main thread the way a player would: `walk_to` drives the wanderer's own
motor (`VillagePlayer.Autopilot`), `use_tool` is the tool key, `interact` the {Use} key (`PlayerInteractor.Current`).

- The bridge starts by itself when the game plays in the editor and in development builds (a release build needs
  `-cozyquest-bridge`; `COZYQUEST_BRIDGE=0` turns it off). It listens on this machine only. While it is on the game keeps
  running when Unity is not the window in front (`Application.runInBackground`), put back as it was when play stops.
  **CozyQuest → Game bridge for AI (MCP)** switches it off and on for the editor (`Library/CozyQuestBridge.off`).
- `start_game` leaves `Library/CozyQuestPlay.request` (Unity plays SampleScene when it next updates: it must be in front,
  so don't pull focus while Manas is using the machine); `stop_game` leaves `Library/CozyQuestStop.request`.
- A new command: a `case` in `BridgeCommands.Run` (throw `BridgeError` with a plain reason when it cannot be done, answer
  with dictionaries of plain values), and a `tool(...)` line in `TOOLS` in the MCP server. The play check (survival
  section) asks the bridge for the state from another thread.
- Manual test from a shell: `printf '{"id":1,"cmd":"state"}\n' | nc 127.0.0.1 47777`.

## Messages on screen

There is no line of hints or news over the hotbar any more. `PlayerToolbelt.Say` only remembers a message
(`belt.Message`, for the checks and the game bridge). Use **`belt.Refuse(text)`** when something the player tried cannot be
done: it rises in small red letters over the wanderer (`RefusalText`); a failed `UseSelected` does this by itself with its
`Message`. Use **`belt.Notify(text)`** for news worth a moment (a bite, a warning of hunger, an order done, what a
furnishing did — `FurnitureInstance.Say` notifies): it shows in the fading lines above the minimap (`PickupFeed`), which
also shows everything that comes into the bag (`PlayerBag.Added`, not while a save loads: `PlayerBag.Quiet`) and coins
earned (`PlayerWallet.Earned`). Leave everything else as `Say`. New quests are gathered in `UI/Hud/Quests.cs`.

## Keys and windows

- Every key the player can change is a `Control` in `VillageKeys`. Build an action with `VillageKeys.Button(...)`
  (or `VillageKeys.Follow` for one binding of a composite) so it follows Settings; never hard-code a key. Write key
  names into player-facing text as `{Use}`, `{Tool}`… and show it through `VillageKeys.Say`.
- Ignore key presses while `VillageKeys.Listening` (Settings is waiting for a new key).
- A window over the game implements `IVillageWindow`, registers with `VillageWindows`, and calls
  `VillageWindows.Opening(this)` before it opens, so only one is ever open.
- The play check calls `SettingsWindow.UseDefaultsForNow()`: it presses the default keys at default volumes and never
  saves over what Manas set.

## Saved arrays of tools

`ToolStack` is a plain serializable class, and Unity cannot save an empty entry in a `ToolStack[]`: a null is saved
as a default stack, which is a hoe. Never pad `PlayerToolbelt.items` or `backpackItems` in the editor; save only
real stacks, with no gaps. The toolbelt pads the quick slots to ten, and empties the backpack, when the game starts.

## Crops

Every crop a meadow plot can grow is a `CropType` in `Assets/CozyQuest/Crops/Crop catalogue.asset`, built by
`VillageBuilder.Crops.cs` (menu `CozyQuest → Rebuild crop catalogue`; the wanderer rebuild does it too). To add or
change one, edit its line in `CropSpecs()`: an id that never changes (saved seed pouches and plots refer to it), a
title (the name in the bag), what is picked and how it grows, and its colours. Its models and its icon are made from
those. Item pictures for the hotbar and the bag come from `ItemIcons` (`Crops/Item icons.asset`); a slot's `Icon`
has one `Picture` and a `Badge` for the crop a seed pouch grows.

## Building, fishing and crafting

- **Blocks and plans** live in `Assets/CozyQuest/Building/Block catalogue.asset` (the blocks' list, the plans and the
  shared colliders), `Building/Block models - Town kit.asset` (the town kit's models) and `Building/Block models - {Tab}.asset`
  (the first kit's), built by `VillageBuilder.Building.cs` (`CozyQuest → Rebuild build kit and palette`,
  `Library/CozyQuestBlocks.request`). Since 2026-09-29 the palette is **the town kit**, Kenney's Fantasy Town Kit
  (`VillageBuilder.KenneyKit.cs`; ART_DIRECTION.md → "The town kit"): a design is one `KD(...)`/`Pair(...)`/`Roofs(...)`
  line in `TownKitDesigns()` naming the Kenney model for each material, its tab, its slot (edge, floor, roof, solid) and
  its cost; its name is `design.town_*` in the seven language files. Its pieces are three metres, on a lattice
  (`BuildWorld.Snap`), and fill only some cells of their square (`BlockType.fills`), so a square holds a floor, walls on its
  edges and a roof; each is known by the first cell it fills (`BuildWorld.KeyOf`: aim, remove and save by that). A plan is a
  `KitPlan(id, KitHouseSpec)` in `KitPlans()`. The first kit's designs (`KitDesigns()` in `.BuildKit.cs` and
  `.BuildDesigns*.cs`) are still built but `retired`: not in the palette, loaded from older saves. Ids never change: saves
  keep blocks by id.
- `BuildWorld` (on "Built things") keeps every placed block, one collider object per block and one merged mesh per 8 × 8
  patch and level (bent a little by hand, its glass lit of an evening, grass along the foot of its walls); it hides what is
  above head height when the wanderer stands under a roof, clears the grass and tucks bushes away under a block. It will
  not build on the lanes, buildings, props or pond (`keepClear`), on tilled plots, or in mid-air. Saved in `SaveGame`
  (`blocks`). `BuildTool` (on the wanderer) aims (snapping town kit pieces to the lattice), shows the ghost and pays;
  `BuildPanel` is the palette on the left of the HUD.
- **Fish and baits** live in `Assets/CozyQuest/Fishing/Fish catalogue.asset`, built by `VillageBuilder.Fishing.cs`
  (`FishSpecs`, `BaitSpecs`). A fish belongs to a family; a bait draws families; the time of day and the season decide
  who is about (`FishType.About`). Keep at least one fish of every family a bait draws about at any hour and season, or
  that bait can go silent. Difficulty 1–5 sets the reeling bar (`ReelGame`); stars are its size plus one for a
  perfect fight.
- **Recipes** are code, in `Recipes.All`: an id, what it makes (a tool, a fertiliser or an item) and its `Ingredient`s
  (any of several ids; `fish.*` is any fish). Add `recipe.<id>` and `recipe.<id>.about` to every language file.
- The play check drives these without the mouse: `BuildTool.IgnorePointer`, `BuildTool.AimAt(cell)`,
  `FishingRod.QuickBite` and `FishingRod.Hand`.

## Words the player reads (seven languages)

- Never write player-facing text in code. Add a key to `Assets/CozyQuest/Resources/Languages/en.txt` (`key = text`,
  `{0}` for values, `{Use}`-style tokens for keys) and to **every** other language file (th, zh, ja, ko, ru, ar), then
  use `Lang.T("key")` or `Lang.F("key", value…)`. The play check fails if any file misses a key or a `{…}` slot.
- Put text on a UI label with `Lang.Show(label, text)`, not `label.text =`: it fills in keys and lays out Arabic.
- A fixed label the builder bakes: make it with `Lang.English("ui.…")`; `LocalizeBaked` gives it a `LocalizedText` with
  the key whose English text matches (keys starting `ui.`, `control.` or `group.`).
- Things in the bag are keys, not names: crops `id@stars` (`Items.Crop`), fish `fish.<id>@stars` (`Items.Catch`), baits
  `bait.<id>` (`Items.Bait`), bugs from the net `bug.<id>` (`Items.Bug`), `wood`, `fibre`, `stone`. Show them with `Items.Label`. Crops are named `crop.<id>`, fish
  `fish.<id>`, other creatures `creature.<id>`, baits `bait.<id>`, blocks `block.<id>`, plans `plan.<id>`, recipes `recipe.<id>` (and `recipe.<id>.about`),
  clothes `wear.<id>`.
- Faces: `UiFonts` moves every label to the language's face. A new script with characters outside the subsets needs
  `Documentation/Tools/make_fonts.py` run again (see `Assets/CozyQuest/Imported/Fonts/README.md`).

## Time and saving

- Anything that grows, dries or waits uses village minutes, `VillageClock.Minutes(Time.deltaTime)`, never real seconds,
  so sleeping and loading catch it up. A long step is taken in pieces.
- Anything new that changes as you play and should survive a reload goes into `SaveGame` (`SaveData`), captured in
  `Capture` and put back in `Apply`; bump `SaveGame.Version` if an old file can no longer be read as it is.
- The play check saves only into `Library/CozyQuestSaveTest` (`SaveGame.TestFolder`) and plays in English at a set
  date; it never touches Manas's saves or language. It holds hunger, thirst and tiredness still (`PlayerVitals.Steady`)
  so no faint carries the wanderer home mid-check; the vitals checks let them go for their own steps.

## Before you say a change works

Run `CozyQuest → Validate playable village` in Unity with `SampleScene` open and the Game view focused. It runs a short Play test and writes `Library/CozyQuestValidation.txt`. If you touched gameplay, append the result to `Documentation/PlaytestReport.txt`.

`CozyQuest → Build starter village` **overwrites hand edits** inside the Willowmere Village hierarchy. Only run it when you mean to reset the layout.

## Git

Work happens on `phase-1`. `main` and `develop` also exist. Commit only when Manas asks.
