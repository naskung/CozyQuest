# The streamed world

**Read this before touching the land past the village, chunk loading, or where the player may farm, build or
settle.** Handoff for any AI agent or developer. Added 2026-09-25 by Claude Code.

## What it is

Willowmere village no longer sits in a walled 48 m meadow. It is the middle of a **512 × 512 m world** of
**8 × 8 chunks, each 64 × 64 m**. The player walks over chunk borders without a seam. Only the chunks near the player
exist:

- **Near: 3 × 3 chunks** round the chunk the player stands in, loaded whole. They have ground, grass, wildflowers,
  trees, bushes, rocks and colliders. They can be farmed, felled, mined, built on and settled.
- **Far: the ring out to 5 × 5**, drawn cheaply: ground every 4 m and low-poly trees. The whole ring is **one
  renderer**. It exists so the land never visibly ends at the edge of what is loaded. It has no colliders and no
  gameplay.
- Everything else is not in memory. A chunk the player leaves stays loaded for `unloadDelay` (3 s) in case they step
  back. Then it goes back to a pool.

The world is flat inside, so farming and building work everywhere; it rises into wooded hills past its edge. An
invisible wall stands at the edge.

## Coordinates and ids

All of these are in `WorldGrid` (`Scripts/World/WorldGrid.cs`).

- The village is **chunk (0, 0)**, centred on the world origin. Chunk `(x, z)` covers world x from `x·64 − 32` to
  `x·64 + 32` (the same for z).
- Chunk coordinates run from **−4 to 3** each way (`WorldGrid.Min`, `Max`). The world spans x and z from −288 to 224
  (`WorldGrid.Low`, `High`). With an even count, the village cannot be the exact middle; it is one chunk off to the
  north-east.
- `WorldGrid.ChunkOf(position)`, `Centre(chunk)`, `Corner(chunk)`, `Exists(chunk)`, `Inside(position, margin)`,
  `Distance(a, b)` (in chunks).
- **Chunk id**: `chunk_{x}_{z}`, for example `chunk_2_-1`.
- **Resource id**: `chunk_{x}_{z}/{kind}_{cell}`, for example `chunk_2_1/tree_40` or `chunk_1_1/rock_5`. The cell is
  the resource's cell in the chunk's tree grid. It does not depend on what the other cells grew, so ids stay stable.
- **Growing the world later**: change `Min` / `Max` (or add zones outside them). Existing chunk ids, resource ids and
  saves do not change, because an id comes from coordinates alone.

## Files

| File | What it does |
|---|---|
| `Scripts/World/WorldGrid.cs` | Chunk maths, ids, seeds. |
| `Scripts/World/ChunkLayout.cs` | What grows in a chunk, from its seed alone. It covers trees (with ids), bushes, rocks, flowers, tall grass tufts, pebbles, grass tiles, and the "wildwood" past the world's edge. It also holds `Wood(x, z)` (how wooded the land is) and `Height(x, z)` (flat inside, hills outside). |
| `Scripts/World/WorldChunk.cs` | One loaded near chunk (pooled). It makes the ground mesh and floor colliders, the grass carpet (grass tiles, flowers, tufts), and the flora mesh (trees, stumps, bushes, wildwood, plus rocks and pebbles in a second submesh). It takes pooled tree and rock colliders. `Tone(x, z)` is the ground colour, identical to the village meadow's at its edge. |
| `Scripts/World/WorldStreamer.cs` | Chooses what is loaded, builds at most one near chunk a frame, and draws the far ring. It owns the pools, the **store of player changes**, the world-edge walls, and the see-through focus for the foliage shader. `Prepare(position)` loads a place at once, before a teleport. |
| `Scripts/World/ChunkTree.cs` | A chunk tree: a pooled collider that implements `IChoppable`. The first axe blow lifts it out of the flora mesh into its own model, which shakes and topples like a village tree. Felled, it leaves a stump in the flora mesh. |
| `Scripts/World/IChoppable.cs` | What the axe needs: `ChoppableTree` (village) and `ChunkTree` (wild) both implement it. |
| `Scripts/World/ChunkResource.cs` | Marks a chunk rock (a pooled `BreakableRock`) and carries its id. |
| `Scripts/World/GroundTile.cs` | Marks a chunk's floor collider as farmable ground. |
| `Scripts/World/ChunkKit.cs` | The baked meshes and materials chunks are made from. |
| `Shaders/WildFoliage.shader` | The storybook lit look plus a dithered see-through gap between camera and player, in the colour and both depth passes. It is used by the wild trees only. |
| `Editor/VillageBuilder.World.cs` | `InstallWorld`: bakes the kit (`World/Chunk kit.asset`, meshes in `Meshes/Wild *`). It removes the old meadow walls and the painted "Outer meadow / woodland", installs the `Streamed world` node with the streamer, and works out `keepOut` (village things past the meadow's edge that chunk (0, 0) leaves alone). |

`InstallWorld` is the last install step on every rebuild path: `Build`, the wanderer rebuild, and the golden-hour pass.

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

- **Changing how chunks grow** (`ChunkLayout.Grow`, the kit's tree count, the tree grid): bump
  `WorldStreamer.LayoutVersion`. Old world changes are then dropped instead of landing on the wrong trees. You can
  append new loops **after** the tree loop (flowers, tufts and pebbles were added that way) without moving any tree
  or rock.
- **Adding a resource that changes state** (a berry bush, an ore vein): give it an id with
  `WorldGrid.ResourceId(chunk, "kind", cell)`, record its day in the streamer's store (`Record` / `Forget`), and read
  it back in `WorldChunk.Load`. Never save chunk contents themselves.
- **Renderer budget** (< 900 renderers, < 550 shadow casters): a near chunk is **3 renderers** (ground, grass,
  flora) and the far ring is **1**. Trees and rocks are colliders drawn inside the flora mesh. Only a tree or rock
  being struck gets a renderer of its own, for a few seconds. Keep it that way: do not give chunk things a renderer
  each. Measured 2026-09-25: 787 renderers in the village (was 762), 827 with every crop ripe, 388 casters.
- **One build a frame**: `Stream` builds at most one near chunk a frame while walking (about a few milliseconds each).
  A teleport builds what it needs at once through `Prepare`.
- Keep the look: kit meshes are made with `Sculpt` in the village's colours. The ground uses the meadow's own
  `Meadow weave` material. The grass is lit like the ground (`Wild grass`, Storybook lit, seasonal). The trees use
  the orchard crowns' lighting (`Wild foliage`).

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

- The ground inside the world is flat, because farming and building need level ground. Hills are only past the edge.
- There is no water out in the world. The can is filled at the village well or pond, and fishing is only at the pond.
- Chunk bushes, flowers and tufts cannot be dug up. Bushes block the square they stand on; flowers and tufts go with
  the grass when it is cut or built over.
- Birds perch, and squirrels climb, only on the village's own trees.
- The map shows the 3 × 3 chunks round the player (192 m), not the whole 512 m world. It has no record of places
  already explored.
- The village's own orchard trees do not thin out between the camera and the player; only the wild trees do.
- The village (chunk (0, 0)'s authored scene) is always present. It is culled by the camera, not unloaded.
- Plots, blocks and things left on the ground are ordinary scene objects wherever they are. They are not unloaded
  with their chunk. That is fine at today's scale; a very large far-off homestead would count against the renderer
  budget everywhere.
- A tree chopped once or twice but not felled is whole again on the next visit, as in the village.
- Chunk build time has not been profiled on low-end hardware.
