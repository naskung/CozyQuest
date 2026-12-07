# The streamed world

**Read this before touching the land past the village, chunk loading, or where the player may farm, build or
settle.** Handoff for any AI agent or developer. Added 2026-09-25 by Claude Code.

## What it is

Willowmere village no longer sits in a walled 48 m meadow. It is part of a world of chunks. **Since 2026-09-30 the
world's size is not written in code**: the `EnvironmentSystem` (on the `Streamed world` object) scans the scene for the
map's ground — every Unity terrain, every ground mesh marked `EnvironmentGround`, and the streamed ground's area set in
its Inspector — takes the bounds of all of it, and covers them with chunks of the size set in its Inspector (64 m now).
Today that is the first world: the streamed ground from −288 to 224 each way (512 × 512 m), the village meadow inside
it, **8 × 8 chunks of 64 m**. See "The whole-map environment" below. The player walks over chunk borders without a seam.
Only the chunks near the player exist whole:

- **Near: 3 × 3 chunks** round the chunk the player stands in, loaded whole. They have ground, grass, wildflowers,
  trees, bushes, rocks and colliders. They can be farmed, felled, mined, built on and settled.
- **Far: every other chunk of the whole map** (`WorldStreamer.drawWholeMap`, on; off: the ring out to `farReach`),
  drawn cheaply: ground every 4 m and low-poly trees. All of it is **one renderer**. It has no colliders and no gameplay.
- Everything else is not in memory. A chunk the player leaves stays loaded for `unloadDelay` (3 s) in case they step
  back. Then it goes back to a pool.

The world is flat inside, so farming and building work everywhere; it rises into wooded hills past its edge. An
invisible wall stands at the edge.

## Coordinates and ids

All of these are in `WorldGrid` (`Scripts/World/WorldGrid.cs`).

- The grid's lines are fixed so ids never move: chunk `(x, z)` covers world x from `x·size − size/2` to
  `x·size + size/2` (the same for z); the village's chunk is (0, 0). The map need not be there: the chunks that exist are
  whatever cover the scanned bounds (`WorldGrid.MinX`…`MaxX`, `MinZ`…`MaxZ`, set by `WorldGrid.Configure`), and the
  world's edges are the scanned bounds themselves (`WorldGrid.LowX`, `HighX`, `LowZ`, `HighZ`, `Area`; the chunks may reach
  past them, where the wildwood rises). Today: chunks −4…3 each way, the world −288…224.
- `WorldGrid.ChunkOf(position)`, `Centre(chunk)`, `Corner(chunk)`, `Exists(chunk)`, `Inside(position, margin)`,
  `Distance(a, b)` (in chunks).
- **Chunk id**: `chunk_{x}_{z}`, for example `chunk_2_-1`.
- **Resource id**: `chunk_{x}_{z}/{kind}_{cell}`, for example `chunk_2_1/tree_40` or `chunk_1_1/rock_5`. The cell is
  the resource's cell in the chunk's tree grid. It does not depend on what the other cells grew, so ids stay stable.
- **Growing the world**: widen `EnvironmentSystem.streamedArea` in the Inspector, add a Unity terrain, or mark a ground
  mesh `EnvironmentGround`, then press **Refresh World Bounds** (play finds it on its own: the system scans as it starts).
  No code changes. Existing chunk ids, resource ids and saves do not change, because an id comes from coordinates alone.
  Changing the chunk size does regrow everything (`LayoutVersion` includes it).

## Files

| File | What it does |
|---|---|
| `Scripts/World/WorldGrid.cs` | Chunk maths, ids, seeds; the grid's range, chunk size and edges as the scan set them. |
| `Scripts/World/EnvironmentSystem.cs` | Scans the scene for the map (terrains, `EnvironmentGround` meshes, the streamed area), covers it with chunks, loads the areas for the rules, draws the debug gizmos. Its Inspector (`Editor/Inspectors/EnvironmentSystemEditor.cs`): Scan Whole Map, Generate Whole Map, Refresh World Bounds, Regenerate Selected Chunk, Regenerate Whole Map, Clear Generated Environment, and a report. |
| `Scripts/World/EnvironmentArea.cs`, `EnvironmentGround.cs` | Marks: a kind of area (settlement, hand-made, path, building, farm, water, clear) as boxes or its colliders' bounds; ground the scene brings itself. |
| `Scripts/World/EnvironmentRules.cs` | What the scan found, for the growing: areas in a lookup grid, distances to edges and settlements, the ground's height (streamed, terrain, or a raycast onto marked ground). |
| `Scripts/World/ChunkLayout.cs` | What grows in a chunk, from its seed alone. It covers trees (with ids), bushes, rocks, flowers, tall grass tufts, pebbles, grass tiles, the woodland floor (`details`: logs, stumps, mushrooms, ferns; since 2026-09-30, from a seed of its own), and the "wildwood" past the world's edge. It also holds `Wood(x, z)` (how wooded the land is) and `Height(x, z)` (flat inside, hills outside). |
| `Scripts/World/WorldChunk.cs` | One loaded near chunk (pooled). It makes the ground mesh and floor colliders, the grass carpet (grass tiles, flowers, tufts), and the flora mesh (trees, stumps, bushes, the woodland floor, wildwood, plus rocks and pebbles in a second submesh). It takes pooled tree and rock colliders. `Tone(x, z)` is the ground colour, identical to the village meadow's at its edge (past the village: soft bare-earth patches and a worn verge along paths, buildings and fields). |
| `Scripts/World/WorldStreamer.cs` | Chooses what is loaded, builds at most one near chunk a frame, and draws the far ring. It owns the pools, the **store of player changes**, the world-edge walls, and the see-through focus for the foliage shader. `Prepare(position)` loads a place at once, before a teleport. |
| `Scripts/World/ChunkTree.cs` | A chunk tree: a pooled collider that implements `IChoppable`. The first axe blow lifts it out of the flora mesh into its own model, which shakes and topples like a village tree. Felled, it leaves a stump in the flora mesh. |
| `Scripts/World/IChoppable.cs` | What the axe needs: `ChoppableTree` (village) and `ChunkTree` (wild) both implement it. |
| `Scripts/World/ChunkResource.cs` | Marks a chunk rock (a pooled `BreakableRock`) and carries its id. |
| `Scripts/World/GroundTile.cs` | Marks a chunk's floor collider as farmable ground. |
| `Scripts/World/ChunkKit.cs` | The baked meshes and materials chunks are made from. Since 2026-09-30 its trees, stump, bushes, flowers, tufts, pebbles, rocks and woodland floor are Kenney's (CC0), recoloured (`Editor/Builder/World/VillageBuilder.KenneyNature.cs`, meshes `Meshes/Kenney *`); its grass tiles and berry bushes are ours. The same number of each kind as before, so layouts did not move. |
| `Shaders/WildFoliage.shader` | The storybook lit look plus a dithered see-through gap between camera and player, in the colour and both depth passes. It is used by the wild trees only. |
| `Editor/Builder/World/VillageBuilder.World.cs` | `InstallWorld`: bakes the kit (`World/Chunk kit.asset`, meshes in `Meshes/Wild *`). It removes the old meadow walls and the painted "Outer meadow / woodland", installs the `Streamed world` node with the streamer and `InstallEnvironment`: the `EnvironmentSystem`, the village meadow marked ground of its own and hand-made, and what the village has past its meadow marked hand-made ("Environment areas"). `CozyQuest → Install whole-map environment` (`Library/CozyQuestEnvironmentInstall.request`) does that and the town's areas on the scene as it is. |

`InstallWorld` is the last install step on every rebuild path: `Build`, the wanderer rebuild, and the golden-hour pass.

## The whole-map environment (2026-09-30)

Manas asked for the environment to cover the whole map, found from the scene, never from fixed bounds, a radius round
the player or a constant area, in chunks whose size is set in the Inspector, with rules for each kind of land, a
Refresh World Bounds that takes in new ground without undoing the old, editor buttons and debug gizmos.

**What it replaced** (the causes of "only part of the map"): the map was hard-coded in `WorldGrid` (8 × 8 chunks of
64 m round the origin, consts); nothing read the scene's ground; only 3 × 3 chunks round the wanderer were grown, the 5 × 5
ring drawn, the rest nothing (and nothing at all in the editor); the village meadow was a fixed 24 m square
(`ChunkLayout.VillageHalf`) and the town a fixed rectangle (`ChunkLayout.Towns`) left out wholesale; the town's own grass
and flowers (`TownWildEdges`) were scattered only inside that rectangle; the woods thinned by distance from the origin;
the chunk size could not be set.

**How it works now.**

- **The map**: `EnvironmentSystem.Scan` (on waking, in the editor and at the start of play, and from the buttons) takes
  the union of every terrain (`TerrainData.size` at its position), every `EnvironmentGround`'s bounds, and the streamed
  area; that is `worldBounds` and the world's edges. `WorldGrid.Covering` finds every chunk touching it (none left out),
  at `chunkSize` (a multiple of 8).
- **The areas** (`EnvironmentArea`), with their rules in `ChunkLayout.Grow`: *Settlement* (the town) — trees rare and
  well clear of its paths and houses, more flowers, no rocks or berry bushes; *Handmade* (the village meadow, the lanes
  out of it, the mine's hill, the hedges, the highland) — left as it is; *Path* (streets, the square, garden paths) —
  nothing in it, tall grass, weeds, flowers and more pebbles along its edges; *Building* — nothing on it, grass and
  flowers round its foot; *Farm* (fields) — its soil clear, its margins grown; *Water* — nothing; *Clear* (props). Wild
  land is woods or open meadow by `Wood(x, z)`, which opens out round every settlement or hand-made place and closes into
  forest at the world's edge. Everything stands at the height of the ground under it.
- **The streamed ground** (flat ground, floor colliders, grass tiles) is laid only inside `streamedArea` and never where
  the scene brings its own (`EnvironmentGround.ownsGround`, the village meadow); grass blades are cut on every path,
  building, field and water area.
- **In the editor**: Generate Whole Map previews every chunk (ground, trees as seen from afar, bushes, berry bushes,
  the woodland floor, rocks, pebbles, flowers, tall grass) under "Environment preview (editor only)"; never saved, gone in play (the streamed
  world grows the same chunks), rebuilt after play or on opening the scene. Refresh World Bounds scans again, previews the
  chunks the map grew by and only the old chunks whose growth changed (their fingerprint), and drops chunks no longer on
  the map. Gizmos (`gizmos`): the world bounds white, each chunk (previewed green), the ground found cyan, areas by kind.
- **In play**: every chunk of the map is drawn from afar; the `nearReach` chunks round the wanderer are loaded whole with
  colliders (trees to fell, rocks to break, ground to farm). That is how much is solid at once, not how much is grown.
- **Seeing it from outside Unity**: `Library/CozyQuestEnvironmentScan.request` scans, previews and writes the report
  (bounds, chunks, area covered, each piece of ground inside or not, the areas, what grew and whether anything grew where
  it may not) to `Library/CozyQuestEnvironment.txt`; `Library/CozyQuestEnvironmentGrow.request` proves the map may grow
  (widens the streamed ground to 1000 × 1000 m, adds a terrain past the edge, takes both away; nothing kept) to
  `Library/CozyQuestEnvironmentGrow.txt`.

## How it plugs into the other systems

- **Farming** (`MeadowFarming`): `IsGround(collider)` accepts the meadow or any `GroundTile`, and `GroundLevel` is 0
  everywhere. Chunk grass carpets register with `AddCarpet` / `RemoveCarpet` while loaded. The sickle and building
  cut them in place. A chunk re-grows its carpet minus every cut square (`IsCut`, `AnyCut`), so cut grass stays cut
  after unloading and after loading a save. Bushes block tilling on their square (`WorldStreamer.Undergrowth`).
  Plots are the same pooled `FarmPlot`s as in the village, in world space.
- **Building** (`BuildWorld`): a ground-level block may stand on the meadow or on any loaded ground at least 1 m from
  the world's edge (`WorldStreamer.Roams`). Anything else gets `build.off_meadow`. Bushes refuse with `till.in_way`.
- **Homestead**: the flag is an ordinary block, so it can go anywhere a block can. `VillagePlayer.TeleportTo` calls
  `WorldStreamer.Prepare` first, so **Return Home (R)** to a flag in a far chunk loads that ground before the player
  lands.
- **Trees**: `PlayerToolbelt.FindTree` finds any `IChoppable`. A chunk tree breaks into 2–3 logs where it falls (ground
  items, one wood each, gathered by walking over them; dropped even if its chunk is let go mid-fall), and regrows after
  `ChunkTree.RegrowDays` (3).
- **Rocks**: chunk rocks are real `BreakableRock`s, so the pickaxe, the hammer's refusal and the build tool's rock
  check work unchanged. They break into 3–4 lumps of stone and regrow after 2 days. `BreakableRock.Struck` lets the chunk
  lift a rock out of the flora mesh while it shakes.
- **Berry bushes** (2026-09-27): `ChunkLayout.berries`, grown on an 8 m grid from a random of their own
  (`WorldGrid.Seed ^ 0x6B3E15`) **after everything else**, so adding them moved no tree, rock or flower and
  `LayoutVersion` stayed 1. The kind is the plant's variant (`Berries.All`, and the kit's `berryBushes`/`berryBare` in
  the same order); each stretch of 40 m is mostly one kind. Each is a pooled `BerryBush` (a trigger reach, `IInteractable`)
  drawn in the flora mesh, laden while ripe (not picked, and in season) and bare otherwise; the flora is rebuilt on a new
  day, for fruiting again and for the seasons. Id `chunk_{x}_{z}/berry_{cell}`, the day picked kept like a felled tree's,
  for up to `Berries.LongestRegrow` days. They count as undergrowth for tilling and building.
- **Wildlife**: creatures may go anywhere on loaded ground (`WorldStreamer.Roams`), not just the meadow.
- **Map**: `WorldMap.Half` is now 96 m. The map is centred on the player's chunk, so it covers the 3 × 3 near chunks.
  Chunk grass is left out of the map render (`WorldMap.Unmapped`). Village pins hide when the village is off the map.
- **Sound**: footsteps on chunk ground sound like meadow grass (the default).

## What is saved

`SaveGame.Version` is **3**. The chunks themselves are never saved; they grow from their seeds. Only the player's
changes out in the world are saved:

- `worldIds` / `worldDays`: each felled chunk tree, broken chunk rock or (version 6) picked berry bush, by resource id,
  with the day it happened. An entry is dropped once the thing has grown back, so the list stays short.
- `worldLayout`: `WorldStreamer.LayoutVersion`. If a save's version differs from the current one, its world changes
  are dropped (trees simply stand again) rather than applied to the wrong things.

Everything else the player makes out there is saved by its own system in world space, exactly as in the village:
plots and crops, cut grass (`cleared`), built blocks and the claimed home, and things left on the ground.
`MeadowFarming.Reserve` makes room for as many plots as the save has.

`SaveGame.Apply` restores the world changes and the cut grass **before** placing the player, so the chunks round them
grow as they were left. Chunk rocks are kept out of the village's own `rocks` list.

**Version 1 and 2 saves still load**: they have no world fields, so the world grows fresh round the village. The play
check writes a real version-2 file and loads it.

## Rules for changing it

- **Changing how chunks grow** (`ChunkLayout.Grow`, the kit's tree count, the tree grid): bump the base of
  `WorldStreamer.LayoutVersion` (2 since the whole-map rules; the chunk size is part of it). Old world changes are then dropped instead of landing on the wrong trees. You can
  append new loops **after** the tree loop (flowers, tufts and pebbles were added that way) without moving any tree
  or rock.
- **Adding a resource that changes state** (a berry bush, an ore vein): give it an id with
  `WorldGrid.ResourceId(chunk, "kind", cell)`, record its day in the streamer's store (`Record` / `Forget`), and read
  it back in `WorldChunk.Load`. Never save chunk contents themselves.
- **Renderer budget** (< 900 renderers, < 550 shadow casters): a near chunk is **3 renderers** (ground, grass,
  flora) and the far view of the whole map is **1**. Trees and rocks are colliders drawn inside the flora mesh. Only a tree or rock
  being struck gets a renderer of its own, for a few seconds. Keep it that way: do not give chunk things a renderer
  each. Measured 2026-09-25: 787 renderers in the village (was 762), 827 with every crop ripe, 388 casters.
- **One build a frame**: `Stream` builds at most one near chunk a frame while walking (about a few milliseconds each).
  A teleport builds what it needs at once through `Prepare`.
- Keep the look: the kit's nature is Kenney's (Nature Kit and Town Kit, CC0), recoloured face by face into the village's
  colours (`VillageBuilder.KenneyNature.cs`; its grass tiles and berry bushes are made with `Sculpt`). Keep the number of
  each kind of mesh when changing one, or every chunk's layout moves. The ground uses the meadow's own `Meadow weave`
  material. The grass is lit like the ground (`Wild grass`, Storybook lit, seasonal). The trees use the orchard crowns'
  lighting (`Wild foliage`).
- **The woodland floor** (`ChunkLayout.details`) is drawn only: no colliders, so it never changes where the wanderer can
  walk. It keeps off everything the rules keep clear and 1.2 m from trees, rocks and bushes; appended after the berry
  bushes from its own seed, so adding it moved nothing and did not need a new `LayoutVersion`.

## Checks and review

- `VillagePlayCheck.WorldChecks` (38 checks), plus 4 world checks in `SaveChecks`, cover the following. Grid maths and
  ids; a chunk growing the same from its seed; 3 × 3 loaded and the 5 × 5 ring drawn; walking east over x = 32 with
  the next chunks loading one a frame and the old ones unloading after the delay; a far teleport loading ground
  first. Far from the village (chunk 2, 1): cutting, tilling and sowing; felling a wild tree with the axe; breaking a
  wild rock with the pickaxe; building and claiming a homestead flag, then R taking the player there. Going away and
  back: the stump, the broken rock, the cut grass, the plot and the flag all as left. Regrowth after days; the world's
  edge stopping the player. A save keeping the world changes by id and loading them back; a version-2 save loading.
- `Library/CozyQuestUiWorld.request` (run from outside Unity, like the other review requests) saves world shots to
  `Library/CozyQuestUi/world-*.png`. It shoots the village's edge, open meadow, deep woods, the world's edge, the
  map, close-ups of flowers and tall grass, and two views from above.

## Known limitations

- (Since the wide lands, 2026-10-05: the ground rises and falls, with water out in the world; see "The wide lands" above.
  Farming wants level squares; building counts storeys from the ground under each square.)
- Chunk bushes, flowers and tufts cannot be dug up. Bushes block the square they stand on; flowers and tufts go with
  the grass when it is cut or built over.
- Birds perch, and squirrels climb, only on the village's own trees.
- The map (M) shows the 3 × 3 chunks round the player (192 m), not the whole world. It has no record of places
  already explored.
- A map made of pieces that do not touch (a terrain away from the streamed ground) has bounds that take in the gaps:
  nothing grows where there is no ground, but the edge walls stand round the whole bounds, so fill the gaps with ground or
  keep pieces touching.
- The village's own orchard trees do not thin out between the camera and the player; only the wild trees do.
- The village (its authored scene) is always present. It is culled by the camera, not unloaded.
- Plots, blocks and things left on the ground are ordinary scene objects wherever they are. They are not unloaded
  with their chunk. That is fine at today's scale; a very large far-off homestead would count against the renderer
  budget everywhere.
- A tree chopped once or twice but not felled is whole again on the next visit, as in the village.
- Chunk build time has not been profiled on low-end hardware.

## The wide lands (2026-10-05)

Manas asked for a map "about 1000" across with small villages, abandoned houses, waterfalls, mountains and different kinds
of land, natural, and 150 more kinds of monster. **The streamed area is now x, z −500…500** (1000 × 1000 m, 1,089 chunks of
32 m), the vale's own ground (x −44…65, z −42…66) in it as before.

- **Designed offline, baked, read at runtime.** `Documentation/Tools/make_wide_lands.py` (numpy + Pillow; run from the project
  root) lays out the land — the north-west massif (ridged, snow on the peaks) with a tarn on a shelf, pine hills, maple woods
  on hills behind a rock step, broadleaf forests, rolling hills, a steppe of mesas, a marsh of pools, the big lake (the mere)
  with two islands, two rivers (Fallwater, Brightbrook) on designed level profiles, five waterfalls, nine graded paths, four
  bridges, five hamlet sites and twelve ruins, knolls of rock — and writes `Assets/CozyQuest/World/Wide lands.bytes` (heights
  every metre; biome, water level and flags every 2 m), `Wide lands.json` (the places), `Textures/UI/Wide lands map.png`
  (the painted map) and `Library/CozyQuestWideLands.png` (a shaded preview). The land eases down to height 0 at the vale's
  edge. **Change the land there**, run it, then reinstall (below); never hand-edit the bytes.
- `Scripts/World/WideLands.cs` reads it (`EnvironmentSystem.lands`/`landsPlaces`, loaded on every scan and afresh each play):
  `Height`, `Normal`, `Slope`, `BiomeAt`, `Blend`, `FlagsAt`/`Has`/`FlagShare`, `Water`/`WaterCell`/`Depth`/`Fishable`,
  `Places`, `PlaceKey` (what the HUD calls the place). `ChunkLayout.Height` is the lands' height inside the world (the
  wildwood's hills past its edge as before).
- **Chunks on the lands**: ground at the map's heights with its normals (no seams), a mesh collider for the floor (`GroundTile`
  as before), tone by biome blended over the cells (`WorldChunk.Tone`, `ArtPalette.Land*`), rock on steep ground (painted
  stone detail in the ground material), snow over ~35 m, worn earth on paths, shingle on shores, beds under water; grass
  tiles lifted onto the hills and cut on paths, water, rock and snow. Growth by biome (`ChunkLayout.Grow`, `Wood` per biome,
  `TreeFamily`: broadleaf, fir, autumn, marsh — `ChunkKit.treeFamily`, 15 kit trees), boulders on rocky and steep ground
  (`ChunkLayout.boulders`, solid, never broken), nothing on paths, water, bridges, hamlets' and ruins' ground (`KeptClear`,
  `Room`). **`LayoutVersion` is 3 with the lands**: older saves' felled trees and broken rocks are let go.
- **Water per chunk** (`WorldChunk.BuildWater`): a fourth renderer in the kit's water (the vale's Uber water); dry cells beside
  water carry it too (the ground hides it, so the shore is smooth); cut straight along each fall's line; invisible walls round
  deep water (`Wading` = 1 m; none under bridges); pooled drinking spots on shores (`water.wild`). The rod casts on it, the
  can fills at it.
- **Farming and building on hills**: `MeadowFarming.GroundAt` finds the ground under a square; a plot needs flat ground
  (`till.slope`). The hammer's cells and lattice start at the ground's own height (`BuildWorld.GroundCell`; 0 in the vale), so
  a house can stand on a hill.
- **What stands out there** is built into the scene by `CozyQuest → Wide lands → Install the wide lands`
  (`Library/CozyQuestLands.request`, result `Library/CozyQuestLands.result`) under `Willowmere Village/Wide lands`: the
  falls (each heard from where its water lands, up to 36 m off: `FallSound` asks `FurnitureAudio` for the waterfall loop)
  and bridges (`VillageBuilder.WideLandsWater.cs`), the hamlets and their people (`.WideLandsHamlets.cs`,
  `.WideLandsFolk.cs`: their own `TownLife`, `primary` false, every place reached from every other — the build says so; they
  share the vale's `Townsfolk.controller`, never make it afresh), the
  abandoned houses (`.WideLandsRuins.cs`), the creatures (`.WideLandsMonsters.cs`) and the map's whole-lands view. Hamlets and
  ruins are put away while the wanderer is over 110 m off (`FarPlace`). It also sets the streamer to 5 × 5 chunks loaded, a
  ring of 9 × 9 afar (not the whole map), and rebuilds the wild kit's trees.
- **Monsters** (`Scripts/Combat/MonsterKinds.cs`, `Scripts/Combat/WildMonsters.cs`): 50 Ultimate Monsters bodies × 3 forms = 150 kinds,
  brought in round the wanderer by land, hour and danger (`MonsterKinds.Danger`: rises with distance from the vale and on the
  heights); never in hamlets (`MonsterSpawner.Safe` reads `LandFlag.Settle`), water or cliffs (`Monster.WildOpen`). Append
  kinds; never reorder (`monstersSeen` in saves keeps ids).
- **Checks**: `Library/CozyQuestLandsCheck.request` (`Editor/Checks/VillagePlayCheck.Lands.cs`). `Library/CozyQuestWildLineup.request`
  photographs every body. The game bridge's `look_around` lists monsters; `debug_spawn_monster` brings one in.
