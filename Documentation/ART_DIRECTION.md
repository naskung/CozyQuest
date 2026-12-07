# CozyQuest Art Direction

**Read this after `PROGRESS.md` and before changing visuals.**

## Approved visual target

CozyQuest should grow toward an **original, warm fantasy-village diorama**: a three-dimensional,
elevated camera view with a hand-crafted, low-poly feel. On 2026-09-24 Manas supplied a promotional
image for Synty's *POLYGON Fantasy Village* as the target look: golden late-afternoon sun, shafts
of light, lush hedgerows, autumn trees, worked crop rows and a busy village. That image sets the mood
and quality bar only. Do not copy its map layout, buildings, characters, logo, textures, or props.

### The target restated — 2026-09-26

Manas (in Thai) restated the target as a **stylized low-poly 3D isometric fantasy farming adventure**: a 3/4 isometric
camera that shows the play area clearly; low-poly but soft forms with material and light detail, never hard blocks; a
warm, liveable fantasy with a farm, a house, a workshop, woods, a brook, stone paths and flowers; afternoon sun, warm
tones, soft shadows and light ambient occlusion; grass in several shades with flowers, rocks, bushes and natural path
edges; buildings with tiled roofs, wood, stone, windows and props that read from the camera; water with depth, flow and
light reflections; trees of several kinds and sizes; and an original world, with no scene, model or layout copied from
any game, pack or reference. The pass that answered it is **"Starter homestead"** below.

## Cozy Crafted Fantasy — the environment's own style (2026-09-27)

Manas's brief (2026-09-27): an **original** style called **"Cozy Crafted Fantasy"** for the environment, the buildings,
nature, the player's builds, the furnishings, materials, lighting and the build UI. The free KayKit Adventurers pack may be
used **only for its character models**, as a compatibility reference; nothing else from KayKit (environment, props,
buildings, accessories, textures, layouts, paid packs, reuploads) is copied or imported for the environment. The original
assets are made to sit with those characters through shared rules, not shared files. The characters, NPCs, animals,
tools, tool icons, grips, inventory, quick slots, tool switching and tool actions are **left exactly as they are** by this
work (see "What this style never touches" below).

### The rules

| Rule | How it is built (`Editor/Builder/Look/VillageBuilder.CozyCrafted.cs`, `Editor/Common/Sculpt.cs`) |
|---|---|
| Chunky but soft low-poly silhouettes | Few, thick parts; faces shaded softly across turns of up to 50° and crisp beyond (`Sculpt.crease`). |
| 6–10 sided rounded forms | Turned, tubed and blobbed parts are clamped to 6–10 sides (`Sculpt.maxSides`). |
| Small bevels, no sharp default cubes | Every box is drawn with its edges cut off (`Sculpt.bevel` → `Sculpt.Chamfer`); boards 1.2–1.5 cm, beams and walls 3 cm. |
| A limited warm palette | `ArtPalette` (our own values): grass greens, earth ochres, terracotta in four tones, pale stone, warm oak/pine/walnut, a muted blue (`ShutterBlue`, echoing the water), amber lamp glow and window light. No texture atlases. |
| Simple readable materials with subtle variation | One colour a part (vertex colour, `CozyQuest/Storybook lit`), shaded light at its top and darker at its foot (`Sculpt.grade`), each part's colour nudged a few percent (`Sculpt.vary`), so no two boards, stones or tiles match. Flat things (paths, water) are not graded. |
| One scale for the high isometric camera | Real-world metres throughout: doors 2.1 m, walls 3 m, 1 m building blocks, tiles 0.6 × 0.47 m. |
| A handcrafted village | Irregular stones in courses (`StoneCourse`), layered foliage, roof tiles varied in tone and set a little askew, timber frames with braces, original furniture shapes. |

`Crafted(seed)` gives a sculpt with all of these switched on; every environment builder listed below uses it.

A lesson from the first run (2026-09-27): Unity's `Vector3.normalized` returns zero for anything shorter than 1e-5, which
the cross product of a millimetre-sized face is. A zero normal lights as not-a-number, and the bloom turns one such pixel
into a white blaze with a black heart. The crease shading (`Sculpt.Creased`, `KitMesh.Build`) therefore makes faces unit
by hand and gives a face with no direction of its own the direction of the faces round it; the smooth path (`Sculpt.Build`
without crease) mends any point `RecalculateNormals` leaves without a normal (`MendNormals`).

The blaze came back in play (2026-09-27): meshes saved before those fixes still carry such normals, among them the fishing
rod, the small wildlife, the old wanderer's head and seed pouch, crop leaves and the pond plants (52 meshes; the tools and
creatures are protected, so their files are left as they are). The shaders now guard against it instead:
`Shaders/CozyNormals.hlsl` gives a point with a normal of no length its face's own normal (from screen derivatives, turned
to the camera), in every custom lit shader (Storybook lit and textured, Wild foliage, Meadow and foliage, Ghost). Storybook
lit and textured and Meadow and foliage also have their own DepthNormals pass now: URP Lit's, which they borrowed, wrote NaN
into the normals ambient occlusion reads, and the occlusion's blur is what made the dark heart round. Any new lit shader
should normalise its normals with `CozyNormal`, and not borrow `Lit/DepthNormals`.

### 1. Free third-party character assets used

| Asset | Used for | Licence / source |
|---|---|---|
| KayKit Character Pack: Adventurers 1.0 — the character models (Rogue, Rogue Hooded, Knight, Barbarian, Mage), their shared skeleton and 75 animations | The wanderer (Rogue, dressed from the wardrobe with the other characters' heads, hats, bodies and capes) and three villagers | CC0, official GitHub (`Assets/CozyQuest/Imported/KayKit/`, `Documentation/FREE_CHARACTER_ASSETS.md`) |
| From the same pack, beyond the character models (flagged, kept under the "leave characters and tools alone" rule) | The wanderer's axe and every tool handle (from `Accessories/axe_1handed.fbx`); the tools' colours sampled from the Barbarian's atlas; the villagers' mug, axe and book | CC0, same pack. Manas to decide whether these are replaced with original pieces. |
| Quaternius Animal Pack Vol.2 and Animated Monster Pack | A cat, dog, wolf, eagle and slime | CC0, by the author on OpenGameArt (`Assets/CozyQuest/Imported/Quaternius/`) |

(Sounds and typefaces are listed under "Third-party assets" below; none of them is a visual environment asset.)

### 2. Original CozyQuest environment and building assets

All made in code by `VillageBuilder`, rebuilt by **`CozyQuest → Rebuild environment (Cozy Crafted)`**
(`Library/CozyQuestEnvironment.request`):

- **The cottage** (`VillageBuilder.CozyCottage.cs`): a timber-framed house (posts, sill, top plate, rails, studs round
  the windows, corner braces) of cream plaster on a plinth of irregular stones; four windows with chunky frames, sills and
  glazing bars, painted blue shutters and flower boxes; a round-backed roof of terracotta tiles in close tones, a little
  askew, with mossy tiles low down, rounded ridge caps and bargeboards; gables with a tie beam, king post, struts and two
  round attic windows; a chimney of stacked stones with a cap and a pot; a tiled canopy over the door; floorboards,
  ceiling beams and a stone chimney breast inside. It is drawn over the old boxes, which keep their colliders, so the
  doorway, the room, the door and the cutaway behave as before; the cutaway now fades it smoothly (the vertex-colour
  shader has opt-in blending).
- **The workshop, the footbridge, the brook's stones and plants, the spring, the pond's bank, bed and dock, the
  flagstone paths, the split-rail fences, the signposts, the bench, the boulders, the lanterns, the market stall, the
  mine's rocky hillside, the highland's dressing and steps, the well, the breakable rocks, the hedgerows, the garden
  dressing and the tulip bed**: the same builders as before, now under the Cozy Crafted rules (bevelled boxes, 6–10
  sides, crease shading, grading, colour variation).
- **Trees**: the broadleaves' crowns are **layered foliage** — three or four tiers of chunky leaf cushions, each dark
  underneath and sunlit on top, narrowing upwards, with forked branches; firs, birches and willows and every trunk are
  graded and softened by the same rules. **The streamed world** round the village grows the same layered broadleaves
  (a near and a far version) and firs, and its stumps, bushes, rocks and pebbles follow the rules (`VillageBuilder.World.cs`).
- **The highland's cliff faces**: their strata keep their stone colours and are crease-shaded, the ledges crisp.
- **Storage and craft stations** (all 200 furnishings, through the shared furniture helpers): chamfered boxes, at most
  eight sides round, graded parts, crease shading, in the village's own woods, stones and metals (`FP` now reads
  `ArtPalette`; an earlier pass today had sampled KayKit's atlas colours, now removed).
- **The hammer's first build kit** (retired 2026-09-29 for Kenney's Fantasy Town Kit, see "The town kit"; kept so older
  saves load): 165 designs in nine tabs, each in its materials (see "The hammer's first build kit" below),
  every piece original: raised boards, bricks and stones with soft bevelled edges, round logs with ringed ends, rows of
  thatch, clay tile, shingle, slate and striped canvas, timber frames and arches; since 2026-09-28 also every part the
  village's own buildings and grounds are made of, so a player can build their like.
- **The build palette** (the hammer's panel): tabs, design cards and material swatches with the blocks' own pictures.
- **Wild berry bushes** (2026-09-27, `VillageBuilder.Survival.cs`, `BerryLooks`): ten kinds in the streamed world, each its
  own size and silhouette (a low strawberry patch, a lingonberry mat, knee-high bilberry and gooseberry, a bramble with
  arching red canes, currant bushes with hanging strings, a tall silver-green sea buckthorn, the tallest elder with flat
  heads of berries, a wild rose with hips and pink flowers), leafy lobes by the Cozy Crafted rules and berries big enough
  to read from the game's camera, on the lobes' tops and sides. Each has a bare version (picked, or out of season).
  `Library/CozyQuestBerryPreview.request` photographs them all. The berries' bag pictures are a handful on a leaf.
- **Logs and lumps of stone** (`LogMesh`, `RubbleMesh`): what a felled tree and a broken rock break into, lying on the
  ground: a nine-sided length of trunk with ringed pale ends and a branch stub, and two lumps of the rocks' own grey.
- **Lighting**: the golden-hour light is kept (warm low sun, cool sky fill, soft shadows, light ambient occlusion).

### 3. Still placeholder, or not yet in this style

- **The streamed world's wildflowers, tall tufts and grass tiles**, **the highland's grassy tops** (`HighlandTop`) and **the
  meadow ground and grass carpets**: unchanged (organic ground cover).
- **The kitchen garden's raised beds, the farm plots and the crops**: outside this brief, unchanged.
- **The goods and small items** (sack, seed pouch, fertiliser, logs, stone): restyled earlier today with some colours
  sampled from KayKit's atlas; they are inventory items, left alone under the preserve rule. To be moved to `ArtPalette`
  colours if Manas agrees.
- **Primitives still drawn**: the buried soil slab under the meadow and the mine's dark inside (`CozyQuest → Audit
  placeholder primitives`). The cottage's old boxes are no longer drawn (colliders only).
- **The camera** is still the 27° perspective diorama camera, not orthographic; objects are made at real scale, which
  reads the same from either.

### What this style never touches

The environment rebuild does not call the builders for the wanderer, the wardrobe, the villagers, the imported
creatures, the wildlife, the tools, their icons, the hotbar, the inventory or the tool actions (`BuildWandererModel`,
`InstallCharacters`, `BuildTools`, `BakeIcons`, `BuildHudLayout`, `BuildWindows`, `BuildGroundItems`,
`InstallWildlife`…). After rebuilding the places, it re-attaches only the environment's own wiring: the well that
fills the can, the seed stall and the order board, the breakable rocks, where the hammer may build, the build palette, the
lamps the night brightens, the map's places, the footstep surfaces, and which lamps and trees the wildlife uses.

## The town kit: Kenney's Fantasy Town Kit (2026-09-29)

Manas (Thai), after the handmade pass: Kenney has free modular walls, doors, roofs and trees made for letting players put
houses together — why not use them and replace the build with them? Chosen (asked): **replace the build kit and the town's
buildings**, **recoloured to the village's palette**. This changes the 2026-09-27 rule that the environment is all our own
models: the buildings, and what the hammer builds, are now Kenney's (CC0); the rest of the environment is still Cozy
Crafted (and since 2026-09-30 the map's nature is Kenney's too: "Kenney nature over the whole map").

How it is made (`Editor/Builder/Building/VillageBuilder.KenneyKit.cs`, import rules `Editor/Import/KenneyImport.cs`):

- **Scale.** Kenney's unit is a storey. Every model is taken three times as big: a storey is 3 m and a door about 2.2 m,
  the project's own scale (doors 2.1 m, walls 3 m). The street lantern is drawn at .72 of that.
- **Colour.** Each point takes the colour of the palette swatch its UV falls in (`KitSwatches`), our colour for it, as light
  or dark as it sits in Kenney's gradient, **stored in linear space** like every colour `Sculpt` makes (the craft shader
  reads them so; stored as sRGB they came out washed-out). Walls: warm lime plaster (E9DDC2); boards: OakDark; posts and
  frames: between Oak and Pine; low roofs: slate (6E7C86); steep roofs: clay tile (C0583A); hedges and leaves: GrassDeep;
  paving: StonePale; water: Teal. The low roofs' UVs lie exactly on the line between two swatches, so every UV is nudged a
  fifth of a pixel into the swatch below. The lantern's post is iron (`KitModelSwatches`). Blocks are drawn in the craft
  material with everything else; the palette texture is only read.
- **Glass.** Kenney's windows are open holes; `KitGlaze` finds the hole in each window's wall face and sets a pane of our
  glass colour in the middle of the wall, so windows read as glass by day and light up of an evening.
- **Placing.** A piece stands on a three-metre lattice (`BuildWorld.Lattice`, `Snap`), from its square's middle cell, and
  claims only the cells it needs (`BlockType.fills`): a wall, door or window the middle strip of the edge it stands on
  (after the FBX import a wall stands on its square's -x edge, turned: -x 0, +z 1, +x 2, -z 3), a floor the middle cell, a
  roof the column above it, the rest the cells their model fills. So one square holds a floor, walls on its edges and a
  roof. Each piece is known by the first cell it fills (`BuildWorld.KeyOf`), which is where its collider, save entry and
  removal are found. Pieces are as solid as their mesh (a doorway stays open); stairs are ramps; a door's leaf swings.
- **Roofs close** the way the kit's pieces allow (`KitHouse`): over two squares deep, hipped — a corner at each end, slopes
  between, a dormer for one slope; over one deep, gabled pieces in a row, their ridges running along it; a single square,
  a point. The kit's "sloped wall" rises only half a storey and is not a gable end.
- **The palette:** 117 designs in the nine tabs (walls and openings in plaster or boards, roofs in slate or tile), 8 plans
  (cottage, gabled cabin, house with a dormer, two-storey timber house, boarded house, tower, hut, great hall). The first
  kit's 479 blocks stay in the catalogue, marked `retired`, so older saves load; they are not in the palette.
- **Checking a change:** `Library/CozyQuestKitPreview.request` photographs every converted model to
  `Library/CozyQuestKit-{n}.png` with what each claims in `Library/CozyQuestKit.txt`, and test houses to
  `Library/CozyQuestKit-houses-front.png` / `-back.png`.

## The isometric village look (2026-09-30)

Manas's brief (Thai, 2026-09-30, with a reference picture of a warm, dense fantasy village seen from high above, used for
mood and quality only — no model, texture, layout or asset of it copied): the whole game as a **stylised 3D fantasy village**
that is warm, detailed and one world; a **high isometric camera** (orthographic, 50–60° down) far enough out to see houses,
the market, the fields, the brook and the paths at once, following softly, with a zoom that goes out far enough for
building; warm afternoon light, soft shadows, occlusion, a warm grade and a little haze; nothing boxy; trees and roofs thinning
out over the wanderer; every tree and rock a resource; grass, bushes and trees swaying; the start a real part of the village.
The character, tools, animation, inventory, farming and gameplay are untouched.

How it is made (`Editor/Builder/Look/VillageBuilder.Isometric.cs`, request `Library/CozyQuestIso.request`, menu **CozyQuest → Isometric
village look**; shots `Library/CozyQuestShots/iso-*.png`):

- **Camera** (`Scripts/Core/VillageCamera.cs`): orthographic, 52° down, the same bearing as before (so the keys walk the same
  way), 45 m back along its view (only to keep the near plane clear of roofs), half the view's height 13 m in play. The mouse
  wheel zooms 6.5–24 m (a trackpad in finer steps; never while a window is open or the pointer is over the interface); with
  the hammer in hand the view draws back to 17 m and may go out to 34 m, and returns when it is put away. Near plane 1 m,
  far 160 m. The game bridge's `camera` command reads and sets the zoom.
- **Light and grade** (`ConfigureVillageLighting`, `ConfigureStorybookPostProcessing`; the day's light is still
  `VillageDaylight`, its golden afternoon a little warmer): a warmer sky fill so shade reads brown-violet, not blue; linear
  fog from 53 m to 150 m (a warm haze only on the land furthest up a wide view); ACES, exposure 0, contrast 20,
  saturation 14, white balance +5, a warm/violet split tone, **Color Curves hue-vs-saturation** calming lime and
  yellow-green to olive (so sunlit grass is warm, not neon; reds, blues and leaf greens keep their colour); bloom .25 and a
  soft vignette. SSAO .95 at .45 m. The sunbeams are a faint hint (.1): from high above the shafts lay across the land like
  a smear. **No depth of field** (kept in the profile, switched off): URP's lens blur reads depth as a perspective camera's
  and softened the whole orthographic view in play. These values were tuned in the running game, not in editor renders,
  which show the streamed grass differently.
- **Fog for an orthographic camera** (`CozyFog` in `Shaders/CozyWorld.hlsl`): every custom shader measures fog along the
  view from the near plane, as URP's own lit shaders do. The clip-space shortcut (`ComputeFogFactor` of the clip z) laid a
  milky veil over everything in play. A new lit shader should use `CozyFog`.
- **See-through** (`Shaders/CozyWorld.hlsl`, `CozySeeThrough`): anything more than a metre nearer the camera than the
  wanderer's chest, within 2.1 m of the view line, dithers out — measured along the camera's view for the orthographic camera.
  Trees (Wild foliage) as before, and now **Storybook craft** (`_SeeThrough` 1): roofs, walls, fences and props over the
  wanderer. What stands low beside them and the tool raised in their hands never thins. The depth passes thin the same way.
- **Wind** (`CozySway`): a model says how far each point may lean in its uv.x (metres; nothing at its foot); the material
  scales it (`_Wind`: Wild foliage, Orchard foliage, Wild grass, Storybook foliage). Slow swells from the west-south-west
  with a flutter on top; shadows and depth lean too. Village trees keep their own `VillageSway` and their trunks do not lean.
- **Trees, not boxes** (`VillageBuilder.KenneyNature.cs`, `NatureLook.puff`, `Clumps`): every broadleaf, birch and willow
  crown — streamed, village and town — is drawn as soft round clumps set over the Kenney crown's own faces (its silhouette
  kept), a dark heart inside, shaded light at the top and sunward, darker below and within, each clump its own shade. No clump
  hangs lower than 2.25 m above a tree's foot (`clearUnder`), so what stops the wanderer and the townsfolk under a tree (the
  trunk's reach round its crown at body height) is never wider than before. Bushes are clumped too. Firs and rocks keep
  Kenney's shapes, soft-shaded (`soft`). Trees seen only from afar keep Kenney's flat faces (`ChunkKit.farTrees`).
- **Ground**: the land past the village takes the same meadow tones as the village (the sun-dried and bare-earth patches
  out there softer), so the start's edge shows no seam from above.
- **The hammer's roofs** (`VillageBuilder.KenneyKit.cs`, `KitRoofTiles`): every roof piece of the town kit has its sloped
  planes laid with courses of real tiles (clay in seven tones, or slates), staggered, lapped, a little askew, over a darkened
  sheet so the gaps read as grooves — the village's own roof language. Laid after the piece's cells are measured, so a
  tile over the eave never claims the next square.
- **Village life** (`VillageBuilder.VillageLife.cs`, `Library/CozyQuestLife.request`): a market corner by the stall (crates,
  barrels, baskets, a flower cart, a supply cart, a crock), bunting over the lane, the cottage's barrel, woodpile, firewood
  rack and planter, a trough by the well, planters, a lantern and a stone seat where the lane meets the town, and bushes,
  grass, flowers, a few choppable trees and breakable rocks along the foot of the highland's long cliffs; drifts of flowers
  round the pond and the east meadow's edges (its middle left open for building). From the furniture catalogue's own models
  and the village's Kenney bushes, grass and flowers, in six clusters (`TownModels`, one renderer each); every spot checked
  against paths, plots, water, the yard and what already stands; footprints kept from the hoe and the hammer; ends with the
  solid pass.
- **The town square**: warm cobbles (setts in rings round the fountain with a darker band, running courses beyond), a tiered
  fountain (eight-sided basin, two bowls, a finial, water falling from both), bunting between its corner lamps, and the market
  stalls a body's width apart so the square's east side is walked through.

## Kenney nature over the whole map (2026-09-30)

Manas's brief (Thai, 2026-09-30): restyle only the **visual environment of the current map** with Kenney's assets — no
new map, no change of size, gameplay, camera, farming, building, player controller or the places of anything that
matters; paths kept (edges dressed only), the farm grid untouched; stylised low poly, never realistic; the whole map, not
just round the player; mind the performance. Kenney's **Nature Kit 2.1** (CC0) was imported for it (44 models, next to
the Fantasy Town Kit; see `Assets/CozyQuest/Imported/Kenney/README.md`), because the town kit has trees and rocks but no
grass, flowers, bushes, logs, stumps or mushrooms. This ends "the rest of the environment is still Cozy Crafted" for
nature: **the map's trees, bushes, rocks, tall grass, wildflowers and woodland floor are Kenney's**. Buildings (the town
kit), the homestead, props, paths, water, the grass carpet, the berry bushes and the build kit's own landscape pieces are
as they were.

How it is made (`Editor/Builder/World/VillageBuilder.KenneyNature.cs`; request `Library/CozyQuestNature.request` or the menu
**CozyQuest → Kenney nature (whole map)**):

- **Colour.** Every face is recoloured into our palette by what it is made of: a Nature Kit face by its material's name
  (leaves, grass, bark, cut wood, stone, dirt, flower colour, pale), a Town Kit face by the palette colour under it (green
  leaves, warm wood, the rest stone). Leaves run from the crown's shade to its sunlit tip up the crown and on faces
  turned to the sky; bark lightens upwards; stone is warm-cool grey with moss where the kit has grass on a rock; each face
  is nudged ±5% so no two are alike. Flat facets (Kenney's own look), colours **stored in linear space**. The kits'
  materials are only read for their names; nothing is drawn with them.
- **Size.** Trees are fitted to a height (broadleaves 5–6 m, firs 6–7 m in the wild; the village's crowns to the heights
  their old ones had); rocks to the width of the old ones, so the pickaxe's collider round them fits; small things
  (flowers, tufts, grass, leaves) keep the Nature Kit's own proportions at 1.2–2.2 m to its unit, so a buttercup stands
  lower than a tulip.
- **Streamed world (whole map):** the chunk kit's 8 trees (Nature Kit oak, default, detailed and fat trees; the Town Kit's
  round tree and two firs; four greens, an orange and a gold autumn crown), stump, 3 bushes (Kenney crowns sat on the
  ground, a little squat, one with a smaller beside it), 4 wildflower patches (daisy, campion, cornflower, buttercup),
  3 tall-grass clumps, 2 pebble clusters and 3 mossy rocks. The same number of each as before, so every chunk grows them
  in exactly the same places. **New: the woodland floor** (`ChunkKit.details`, `ChunkLayout.details`): fallen logs, old
  stumps, red and pale mushrooms, low stumps and ferns, grown from a seed of their own (nothing else moves) — dense in
  the deep woods (wood > .5), medium at their edges, sparse in the open, none in villages or towns or on anything kept
  clear, never near a tree, rock, bush or berry bush. Drawn with the trees, no colliders: nothing to walk round.
- **Village:** the 44 trees keep their trunks' colliders, sway, fall and stumps: the crown is the Kenney tree's leaves
  (and its bark above where our trunk ends), the trunk a six-sided faceted one in the same unit cylinder, with the cut
  heartwood on top (the stump). Broadleaves are oak, default, fat and round trees in the six crowns; firs the Town Kit's;
  birches the Nature Kit's thin and detailed trees with white bark; willows by the water fat and default trees in willow
  greens. Its 24 bushes are Kenney crowns in two greens, its 72 grass patches drifts of four or five thin grass clumps, its
  66 wildflower clusters three Kenney flowers each, its meadow rocks Kenney rocks at the old width. Bushes and grass
  patches are drawn in Storybook foliage (year-round, as their flat colours were).
- **Town:** its garden trees, birches and shrubs (build-kit blocks placed as props) are drawn as Kenney's round, oak and
  default trees, thin birches and crown bushes (`TownGreenery`, also used whenever the town is rebuilt).
- **Ground:** out past the village (not in its meadow, which is painted from the same `WorldChunk.Tone`, so there is no
  seam), soft patches of bare earth and a worn earth verge along paths, round buildings and at the edges of fields.
- **Kept by later passes:** the chunk kit builder, `DressVillageTrees`, the full village build and the environment rebuild
  all end in Kenney's nature again while the Nature Kit is in the project.
- **Checked:** the pass snapshots the camera (place, angle, lens, follow), the wanderer and their controller, tool belt and
  build tool, the farm and every plot, the building world, every collider in the scene, the map's bounds, chunks and areas,
  and every chunk's layout, before and after, and fails if any differs (`Library/CozyQuestNature.txt`). A copy of the
  scene from before the first run: `Assets/Scenes/Backups/SampleScene (before Kenney nature).unity`. Review shots:
  `Library/CozyQuestNatureShots.request` → `Library/CozyQuestShots/nature-*.png` (village, deep woods, a wood's edge, open
  meadow, town, gardens, pond, from high up, the kit in rows).

## The hammer's first build kit (2026-09-27; retired 2026-09-29, kept for older saves)

Code: `Editor/Builder/Building/VillageBuilder.BuildKit.cs` (materials, costs, laying pieces), `Editor/Builder/Building/VillageBuilder.BuildDesigns.cs` (the
first 54 designs), `Editor/Builder/Building/VillageBuilder.BuildDesignsHouse.cs` (the list of the newer ones; floors, walls, windows and
doors), `Editor/Builder/Building/VillageBuilder.BuildDesignsRoofs.cs` (roofs, frame, stairs, fences, lights and more) and
`Editor/Builder/Building/VillageBuilder.BuildLandscape.cs` (the landscape tab). Every block is one metre on the grid, its origin at the
middle of its cell's floor, facing +z; a door's or a gate's leaf is drawn in its hinge's space (x 0 to 0.8). All of it is
modelled with `Sculpt` under `Crafted(seed)`: no imported meshes, no textures, nothing from KayKit.

Manas's brief for the second pass (2026-09-28, Thai): another 100–200 designs; whatever is in the village should be in the
kit too, with its materials, so a player can build a copy of it; and a house split into its parts (doors, windows, stairs,
roofs…). What stands in the village as a prop the player already crafts (barrels, crates, benches, the market stall's
counter, the scarecrow, the bird house, the fountain…) stays in the furniture catalogue and is not repeated here.

| Tab | Designs (the newer ones in bold) | Materials |
|---|---|---|
| Floors | floor, platform, foundation, path, deck, **ceiling, floor with a rug, tiled floor, trapdoor, hearthstone, low platform** | plank, split log, flagstone, brick (basket weave), cut stone, **cobbles**; tiled floor in clay tile, cut stone chequered with slate, or slate |
| Walls | wall, half wall, thin wall, pillar, braced wall, wall with a niche, ivy wall, fireplace, chimney, **wall on a plinth (the cottage's: a fieldstone course under plaster, plank, log or brick), studded wall, wall with quoins, gable, gable peak, board-and-batten wall (the workshop's), log corner, tower wall, chimney stack, panelled wall, wall with shelves, battlement, ruined wall** | the six wall materials, each design in those that suit it |
| Windows and doors | square, round, arched, shuttered, tall, wide windows; plank, arched and stable doors; doorway, archway; **cottage window (blue shutters and a flower box), leaded, chapel, mullioned, high and shop windows, serving hatch; door with a tiled canopy, cottage door (painted blue, a light and a knocker), glazed, barn and fanlight doors; cellar door** | the wall materials that suit each |
| Roofs | slope, ridge, hip corner, valley, low roof, awning, dormer, turret; **roof end left and right (bargeboards), mossy, curved (bellcast) and steep roofs, steep ridge, pyramid roof, hip end, door canopy, porch roof, skylight, flat roof, gable roof, roof with a chimney, market stall canopy** | thatch, clay tile, wood shingle, slate; **striped canvas** for slopes, ridges, low roofs, awnings, porches and the stall |
| Frame | post, beam, column, brace, buttress, **roof truss, open timber bay (two cells high), wall frame, sill beam, bracket post, pier, mooring post, rafters, arch** | wood, stone or brick as suits each |
| Stairs | stairs, ramp, low steps, **stairs with a rail, walled stairs, round steps, doorstep, rough stone steps, log steps** | the floor materials |
| Fences | fence, picket fence, garden wall, railing, gate, wattle fence, **fence corner, board fence, rope fence, garden edging, balustrade, gate pier, picket gate, stile, zigzag fence, palisade, dry-stone wall** | plank, log, iron, masonry as suits each |
| Lights and more | lantern, wall lamp, hanging lantern, homestead flag, planter, rose trellis, signpost, **lamp post, hanging sign, bunting, window flower box, hay bale, chopping block, well** | wood, iron, stone, brick, canvas, thatch as suits each |
| **Landscape** | **grass block, grass slope, grass corner, lane (trodden earth, flagstones in earth like the village's paths, or cobbles), gravel path, rock, rocky slope, boulder, pile of stones, hedge, low hedge, topiary, flowering bush, tulip bed, wildflowers, reeds, ferns, mushrooms, stump, fallen log, young tree, young fir, young birch (two cells high), pond water, water lilies, brook stones, pond bank, jetty, footbridge, stone bridge, mine entrance** | **earth and turf, greenery, water**, fieldstone, log, plank as suits each |

The new materials cost: cobbles stone; striped canvas the workshop's cloth (half the amount, rounded up); earth and turf,
and water, clay (dug with the shovel); greenery fibre. A built **well** and built **water** can be drunk from like the
village's own (`BuildWorld.MakeSolid` gives them a `DrinkingWater`).

**Building a house from its parts**: walls on a plinth for the ground row, windows on the upper row, a door two cells high;
the roof over every cell with a **roof end** at each open end (its bargeboard on the outside: on a south slope, turned
round, the left end is the east one), and the gable walls stepping up under the roof, a round window high in each. Two
plans are made that way (`Gabled(...)` in `VillageBuilder.Building.cs`): the **village cottage** (plaster on a plinth,
cottage windows, a door under a tiled canopy, round attic windows, a clay tile roof with bargeboards and a chimney through
it) and the **open workshop** (board-and-batten on a plinth, an open timber front of two bays, a shingle roof).
**Gables** (a triangle of wall under a slope, and a peak under a ridge, turned so the tall side faces the ridge) are for a
parapet gable where the roof stops short of the end: a stone coping on masonry, a capping between two bargeboards on the
others. A gable is a whole cell deep, like a wall, so it is not used under an overhanging roof.

**Where the models are kept**: the catalogue (`Building/Block catalogue.asset`) now holds only the blocks' list, the plans
and the shared colliders; the models are in a file a tab (`Building/Block models - {Tab}.asset`, `MeshBundle`), so no one
file grows past what version control takes well. A rebuild of the same designs changes nothing in them.

**The palette** pages a tab with more designs than its twelve cards: arrows and "1 / 2" by the tab's heading, and choosing a
design (by a click or `{Pattern}`) opens its page. Ten tabs: the nine kinds and the plans.

How each material is laid, so a new design matches:

- **Plank**: upright boards a fifth of a cell wide, alternating two tones, raised 2.8 cm with 2.4 cm bevels; rails in dark
  timber. **Log**: round logs every quarter cell, bark with a light-dark swirl and ringed ends, on pale chinking.
- **Fieldstone**: pillowed stones of random length in courses a quarter cell high, the same stones wherever a course is cut,
  a mossy one now and then low down; dark mortar. **Brick**: three to a cell, courses a tenth high, broken joints, three
  tones on pale lime mortar; soldier courses over square heads, a ring of bricks over arches, cream-painted frames.
- **Plaster and timber**: a mottled lime panel (a grid of points each a shade off) in a dark oak frame at every cell edge.
- **Cut stone**: dressed blocks half a cell long in quarter-cell courses, pale and warm, a plinth course and keystones.
- **Roofs**: rows laid from the eave up, the first a little past it; thatch shaggy, clay tiles in channels with a scalloped
  lip, shingles two wide and staggered, slate thin and staggered; ridges capped with a bound bundle, lapped half-round tiles
  or a roll. Undersides, gables and fascias in dark timber.
- **Openings** have a casing on both faces (timber for wood and plaster, a dressed surround for stone and cut stone, bricks
  for brick), glass in the middle of the wall with glazing bars, and a sill in front. Doors are four boards on ledges with
  a brace, strap hinges and a ring, their wood by material (natural, blue-painted with brick, green with plaster).

Adding a design: add a `Design` to `KitDesigns()` (its tab, shape, materials, amount, and boxes or hull if it is not a full
cell), draw it with the helpers (`WallPart`, `HoleWall`, `Casing`, `Glazing`, `FloorTop`, `RoofRows`, `RidgeLine`,
`Facing`, `Raised`), add `design.{id}` to all seven language files, then run `CozyQuest → Preview build kit` to look at it
in every material before `CozyQuest → Rebuild build kit and palette`. The preview makes sheets of ten designs,
`Library/CozyQuestBlocks-{Tab}-{n}.png`; text in `Library/CozyQuestBlockPreview.request` (a tab's name) photographs only
that tab. To lay a part of a piece in another material (a stone plinth under a plaster wall), use `k.In("stone")`. New `BlockShape` values go at the end: saves store
them as numbers.

## Willowmere town, south of the village (2026-09-28)

Manas (Thai): make where the wanderer stands a big village, with townsfolk in different places living a natural day.
Chosen: grow Willowmere south, keeping the starter village as it is.

**Layout** (world metres, x east, z north; the one place it is laid out is the top of `Editor/Builder/Town/VillageBuilder.Town.cs`):
the main street leaves the village's south lane at z −19 and runs to a **paved square** (x −11…11, z −60…−44) with a
**fountain** in its middle (0, −52), then on south past the town hall to the farm; a west and an east road leave the
square's sides; a farm track runs east to two **fields**; a path loops through the **park** in the south-west. The town
town marks its areas for the whole-map environment (`TownAreas`, 2026-09-30): itself a settlement (its extent worked out
from its lots, streets and fields, `TownExtent`), its square, streets and garden paths paths, its buildings, fields and
props; the environment keeps wild trees rare in it, nothing on its paths, buildings and fields, grass blades off its
paving, and grows grass and flowers along their edges.

**Buildings: 25 of the town kit** (Kenney's Fantasy Town Kit, see "The town kit" above; since 2026-09-29), each a
`KitHouse` of squares three metres across: most houses two by two, the narrow ones on the main street one square wide
with a gable to the street, the Willow Inn, the bakery, the store, the town hall and the barn three by two, the inn, the
hall and six houses of two storeys (the upper storey in boards over plaster). A lot's style (`SpecOf`) says what it is
made of: plaster or boards, low slate or steep tile, a dormer, a chimney; the smithy's front is open doorways, the barn's
door a wide arch. The town hall has a three-storey kit tower at its corner. A new house is one `Lot(...)` line (its size
in squares).

The scene keeps only which piece goes where: `TownModels` combines each building into one mesh and one renderer in the
craft material when it loads (in the editor too; the mesh is never saved) and leaves out the faces inside a closed
building (`hollow`), keeping the glass. All 25 come to about 54,000 points (the first kit's came to 2.7 million).
Buildings are solid boxes (the town's houses are not entered; that stays for the player's own).

**Made by hand, and lived in** (2026-09-28; Manas: the buildings and the town looked stiff and lifeless): every building,
and whatever the hammer builds, is bent a little as it is put together (`Handmade.Bend`: walls lean and wander by a few
centimetres, roofs sag and ripple by up to a few tens; nothing moves at the ground, and blocks side by side bend alike);
its glass lights up warm of an evening, each window at an hour of its own, a few early in the morning and past midnight
(`Handmade.WindowLight`, `Shaders/WindowGlow.shader`, `_CozyHour` and `_CozyNight` set by the clock); smoke rises from
the chimneys, thicker at mealtimes and in winter, the bakery's before dawn, the forge's by day (`ChimneySmoke`,
`Shaders/SmokePuff.shader`). Round each house a garden (`VillageBuilder.TownGardens.cs`): the kit's fence or hedge along
the front with a gap for the path, beds under the windows or a bench, pots by the door, shrubs or a rain barrel at the
corners, a woodpile, a washing line, a tree and a beehive, planter or coop out back, and stepping stones from the door to
the street that the townsfolk walk. Tall grass, weeds, wildflowers and pebbles gather along the town's walls, paths and
field margins and in drifts over its lawns, grown by the whole-map environment by the areas the town marks (since
2026-09-30; before, `TownWildEdges` scattered them only inside a fixed rectangle), and along the outside of walls the
hammer builds. The rows are
turned a degree or three and set back a little each.

**Dressing** (`TownDressing`, `TownProps`): market stalls, benches, a picnic table, the kit's street lanterns with warm
lights and its trees, the kit's carved fountain in the square, the notice board, a well, the inn's sign and woodpile, the bakery's and store's counters, the
smithy's anvil and forge, farm props, an orchard and park trees, all from the furniture catalogue and the build kit,
merged into clusters so the town adds few renderers.

**Townsfolk: 25**, one KayKit Rogue model recoloured per person (tunic, trim, hair, skin swatches of its atlas;
`Characters/Materials/Townsfolk *.mat`), some with another KayKit hero's head, hood, helmet or held thing borrowed, and
children at .72 scale. Innkeeper, cook, baker and apprentice, smith, storekeeper, mayor, teacher, three children, two
farmers, gardener, carpenter, fruit seller, florist, fisher, two elders, the night watch (helmet and lantern),
herbalist, merchant, laundress, painter. KayKit remains the only source of character models; nothing here changes the
wanderer or the three village villagers.

Review images: `Documentation/ArtReview/Town-*.png`.

## Third-party assets

Manas approved **legally licensed external assets** on 2026-09-24 (CC0 packs such as Kenney or
Quaternius, or a purchased licence such as a Synty POLYGON pack). Imported so far:

| Asset | Source | Licence | Where |
|---|---|---|---|
| Every sound in the game: footsteps on six surfaces, tools, felling, garden, watering and filling the can, door, satchel, body, meadow and breeze ambience (35 recordings, cut into 89 clips) | Freesound, each page checked CC0; recordists listed | CC0 | `Assets/CozyQuest/Imported/Freesound/` |
| Tool equip clink (2 clips) | Kenney *RPG Audio* | CC0 | `Assets/CozyQuest/Imported/Kenney/` |
| Nunito typeface, Bold and ExtraBold, for all HUD text | google/fonts | SIL OFL 1.1 | `Assets/CozyQuest/Imported/Fonts/` |
| Mitr (Thai), Noto Sans SC / JP / KR and Noto Sans Arabic, cut to Bold and subset; a symbol face (★) cut from Noto Sans JP | google/fonts | SIL OFL 1.1 | `Assets/CozyQuest/Imported/Fonts/` |
| KayKit Character Pack: Adventurers 1.0: 5 characters on one rig, 75 animations, accessories (2026-09-27) | Kay Lousberg, official GitHub / itch.io | CC0 | `Assets/CozyQuest/Imported/KayKit/` |
| Animal Pack Vol.2 (cat, dog, eagle, wolf) and Animated Monster Pack (slime, skeleton, bat) (2026-09-27) | Quaternius, on OpenGameArt | CC0 | `Assets/CozyQuest/Imported/Quaternius/` |
| Fantasy Town Kit 2.0: 167 modular pieces (walls in plaster and boards, doors, windows, roofs low and steep, stairs, floors, paving, fences, hedges, chimneys, lanterns, stalls, carts, trees, rocks, fountains, windmill, watermill) — the hammer's build kit and the town's buildings (2026-09-29) | Kenney, kenney.nl | CC0 | `Assets/CozyQuest/Imported/Kenney/FantasyTownKit/` |
| Nature Kit 2.1: 44 of its models (six trees, stumps, a log, mushrooms, bushes and plants, grass, nine flowers, rocks and stones) — the whole map's nature (2026-09-30) | Kenney, kenney.nl | CC0 | `Assets/CozyQuest/Imported/Kenney/NatureKit/` |

The world, props, tools and crops are still generated by `VillageBuilder`. Since 2026-09-27 the wanderer is shown as
the KayKit hooded Rogue, three villagers are recoloured KayKit Rogues, and a few Quaternius animals and a slime live in
the village; see `Documentation/FREE_CHARACTER_ASSETS.md`. The hand tools follow the KayKit look (the axe is the pack's
own; see "Tools" below). They are drawn with `CozyQuest/Storybook textured` (the
storybook light on each model's own atlas or colours), so they sit in the same light as everything else. If you import
a pack:

- Put it under `Assets/CozyQuest/Imported/<Source>/` with its licence text beside it, and list it here.
- Convert its materials to URP and match them to this palette and lighting before placing anything.
- Replace a whole family of props at once (all trees, all fences). Mixing one imported tree into
  procedural woods reads as two different games. An earlier same-night attempt to scatter 247
  Quaternius models over the procedural village was reverted before it reached git.

The intended feeling is: a welcoming rural village that is busy, sunlit, layered with plants, and
interesting to explore. It is not pixel art and it is not a realistic simulation.

## Visual pillars

1. **Warm daylight**
   - Golden, soft directional light; gentle shadows; a warm village centre.
   - Cooler greens and blue-green shadows at the forest edge for depth.
   - Avoid a flat grey sky, harsh black shadows, or neon colour grading.

2. **Elevated storybook camera**
   - High three-quarter/isometric viewpoint so the player can read paths, roofs, crops, and
     landmarks at a glance.
   - Buildings, paths, fences, and crop rows should guide the eye through the scene.
   - Keep the player visible; foreground scenery must not hide them.

3. **Dense, layered ground**
   - Bare, single-colour planes are not acceptable for finished areas.
   - Build layers: varied grass and earth, worn path edges, stones, grass tufts, flowers,
     leaf litter, bushes, crop rows, and occasional small props.
   - Vary scale, rotation, colour, and placement. Details should cluster naturally rather than
     appear on a perfect grid.

4. **Hand-built low-poly forms**
   - Use simple faceted forms, rounded silhouettes, chunky roof shapes, timber, stone,
     plaster, canvas, and foliage volumes.
   - Readability from the game camera matters more than tiny geometric detail.
   - Prefer original meshes and procedural materials already used by the project. Do not import
     third-party, paid, downloaded, or AI-generated game assets without an explicit user decision.

5. **A living village**
   - Wind, swaying foliage, drifting leaves, foot dust, footsteps, and future NPC activity make
     the world feel inhabited.
   - Movement effects should be gentle and physical, never rigid or arcade-flashy.

## The wanderer and the HUD

- **Since 2026-09-27 the wanderer is shown as the CC0 KayKit Rogue** (chibi, soft, bright), dressed from the same
  wardrobe: clothes repaint its atlas, hand-made hats, glasses, masks and bags are worn on it, and eight KayKit hats and
  outfits borrowed from the pack's other characters are its own. The hand-made wanderer below is still in the project
  and can be switched back on; see `Documentation/FREE_CHARACTER_ASSETS.md`.

- **Proportions (2026-09-26):** about five heads tall, 1.77 m to the crown: hips hinge at 0.88 m, knees at 0.47 m,
  shoulders at 1.33 m (0.215 m out), the chin at 1.425 m. Manas asked for a character "like other games" instead of the
  old chunky one (big round head, barrel torso, short legs), and chose the in-house, better-proportioned route over an
  imported model. The constants are at the top of `Editor/Builder/Player/VillageBuilder.Wanderer.cs`; the rig's matching ones are
  `VillageWalkAnimation.HipHeight`, `WaistHeight` and `NeckHeight`.
- **Skinned clothes:** the shirt (body, both sleeves and the neck) and the trousers (seat, belt and both legs) are one
  `SkinnedMeshRenderer` each, on the `Tunic` and `Hips` parts, weighted to the parts the rig moves (`BodyBones`: Tunic,
  Hips, Head, both Sleeves, Forearms, thighs (`Boot`) and `Shin`s). They bend at the shoulders, elbows, waist, hips and
  knees instead of showing separate tubes. Weights are ramps across each joint (`ShirtSkin`, `ArmSkin`, `TrouserSkin`);
  a tunic's skirt partly follows the thigh behind it. `Sculpt.Skin` records weights as a mesh is built.
- The head, hats, glasses and masks are modelled at their old size and drawn at `HeadScale` (0.7), so every face item
  still fits. The head is an oval that narrows to a small chin, with a button nose, dark eyes with lashes and a catch
  of light, brows, ears and soft chestnut locks with a fringe swept to one side. Hands, shoes and the bag stay rigid.
- The torso is a soft square in section (`Torso` rings, `TorsoSquare`), not a barrel; straps and the seed pouch lie on
  it through `Wrap(angle, height, lift)`. Bags drawn for the old body are carried onto the new back by `OnBack`.
- Every body part keeps its box (`Tunic`, `Sleeve`, `Forearm`, `Hand`, `Boot`, `Satchel`), now in the new proportions.
  The rig reads arm lengths and the hip hinge from those scales and the play check uses them as solids. In the bind
  pose the arms hang straight down, so the rig's rest rotations are identity; keep it that way for new parts.
- The leg is a thigh (`Boot`) and a `Shin` hinged at the knee; the trousers bend across both and shoes hang from the shin.
- Tools ride where a person would carry them and never cross a swinging limb: long ones slung across the back,
  short ones in the back of the belt. A tool too long for the belt rides smaller there and grows as it is drawn.
- A new wardrobe item goes in `BuildWardrobeCatalog`; its icon is rendered from its own meshes.
- HUD surfaces are drawn, not photographed: parchment for cards and windows, leather for the hotbar, recessed
  sockets for slots, gold only for the slot in hand or the item worn. Text on parchment is dark ink
  (`#4A3120`, muted `#8A6A4A`); text floating over the world is cream with a soft shadow. All text is Nunito.
- The screen stays clear: no key list on screen. Two round parchment buttons at the top right open How to play (i)
  and Settings (gear); keys are shown as drawn key caps.
- **The wanderer's card (2026-09-27)** replaces the place and date cards at the top left: a round parchment frame with
  the wanderer's face, the mood's name under it in its colour (green happy, orange hungry, blue thirsty, violet sleepy,
  red hurt), the village's name with the time beside it, the place, the date, and four bars in sunken grooves with a
  drawn icon each (a heart, a drumstick, a drop of water, a crescent moon) and the number. The faces are drawn in code
  like the rest of the HUD (`FacePixel`): a round warm face with a chestnut fringe and ears, and eyes, brows, mouth and
  extras for each of the ten moods (^^ happy; round eyes; eyes up and drooling for hungry; heavy lids, tongue out and a
  sweat drop for thirsty; closed eyes, a yawn and "z z" for sleepy; screwed-up eyes, clenched teeth and a plaster for
  hurt; wan with a wavy mouth for starving; flushed with two drops and heat lines for parched; bags under the eyes for
  exhausted; pale with spiral eyes and circling stars for about to faint). A low bar glows and pulses; health flashes
  when hurt and the face winces. The coins sit under the face, by a drawn gold coin.
- **Keep the screen for the village (2026-09-27).** Nothing on the right but the three round buttons (quests, help,
  settings). The left column is the wanderer's card, the good turns and a small quest card (parchment, fold chevron and ×).
  Pickups are cream lines with a dark outline and no card above the minimap, fading in seconds. Refusals are small red
  letters rising over the wanderer. The default interface size is 90% of the 1280 × 720 design; players choose 80–125%.

## Buildings you can walk into

Buildings are one real object, inside and out. The character walks in through a real doorway and stays
where they are: no teleport, no second copy of the room, no separate interior scene.

- Build the shell hollow — floor, four walls with an opening, roof — and furnish the space inside it.
- While somebody is in the room, the roof and the two walls between the room and the camera fade out
  over roughly a third of a second, and fade back on the way out. The far walls stay, so the room still
  reads as a room rather than a floating floor.
- The cutaway belongs to its own building (`BuildingCutaway`). Entering one house must never change
  another, or anything outside it: hidden walls keep casting their shadow onto the meadow.
- Keep a clear walking lane from the doorway into the room. Furniture goes to the sides.

## Highland — 2026-09-26

Manas (in Thai) asked for a sense of depth and height, with ground on several levels that can be walked up and down.
The village used to be one flat plane. Now the land steps up round its back (`Editor/Builder/Homestead/VillageBuilder.Highland.cs`):

- **The north rise**: a grassy plateau 3 m up along the whole north edge. The mine is cut into its cliff (its rocky
  hill now stands as a crag against the face), and the spring rises on top, runs a few metres in a stony runnel and
  falls from the rim into the pool below. Behind, the top rounds over into a walkable slope (at most about 33°) down to the wild
  forest at ground level, so the woods still rise beyond it.
- **The west bench**: a lower step 1.5 m up under the western woods.
- **Stone steps** climb each against its face: pale treads over darker laid stone, a landing at the top. Each flight
  climbs away from the camera's side, so its risers face the view. A ramp collider runs through the middle of the treads.
- **Cliffs** are drawn in strata: a grass lip that curls over, a band of dark soil, then 5 (north) or 3 (west) layers of
  grey stone, each with a lit, mossy ledge, a stone front and a shadowed undercut, jutting or set back along the face,
  with the odd crack, fallen boulders at the foot and outcrops in the face. The camera looks from the south-east, so the
  south- and east-facing faces are the ones in view.
- **Tops** use the meadow's own ground (`Meadow weave`, `WorldChunk.Tone`), grass blades, wildflowers, a few stones and
  grass hanging over the rim. The trees that stood there were raised onto it (one on the rim steps back onto the top).
- **Rules**: the meadow in the middle is still level, so farming, building and furniture work as before. Nothing is
  tilled or built on the highland or its steps (its boxes are in `protectedGround` and `keepClear`); furniture can be
  put on the tops. Each rise is built in pieces of about 14 m so chunk (0, 0) grows nothing under it. Change a rise
  in the `Rises` table (its rim line, height, top depth, back slope and end taper) and rebuild the homestead.

## The palette — `ArtPalette` (2026-09-26)

Every colour the world is painted with lives in **`Assets/CozyQuest/Scripts/Core/ArtPalette.cs`** (sRGB; runtime code, so the
streamed ground and the editor builders share it). Change a family there and the meadow, the chunks, the props and the
URP materials move together. The furniture's `FP` palette points at it for every shared family (same values, so no
piece needed re-baking); what is left in `FP` are the furniture's own paints, cloths, glass and produce.

| Family | Swatches (hex) | Used for |
|---|---|---|
| Grass | Deep 5C963E, Light 95BF4E, Sun C2D46E, Clover 4E883A, Dry B9B05A, Moss 4A7434, Hill 86944E | The meadow and the streamed ground (`WorldChunk.Tone`, which the village meadow now also uses: one function, no seam), grass tufts, lips of banks |
| Earth | Path 8E805F, Worn A38E66, Damp 6A5A3A, Wet 4E3E28, Soil 5B4130 | Path beds, the workshop's trodden yard, brook and pond banks, the mine threshold |
| Stone | Warm B3A48A, Cool 9A968C, Pale C2BAA8, Dark 6F6B64, Moss 6A8A3A, Mortar CFC5B0 | Flagstones, boulders, the mine hillside, bridge footings, plinths |
| Wood | Oak A0703F, Oak dark 6E4A2C, Pine C99A5E, Walnut 5A3A26, Timber 4B3932, Bark 6E4B34 / 8A6444, Birch E8E0D0 + 4A4640, Weathered 9C9384 | Everything made (FP), trunks, fences (weathered), the footbridge |
| Roofs & walls | Clay C07B4F, Clay sun C17E62, rose B36851, aged 9E594B, Roof red B95743, Trim 7D4038, Thatch D9BF7A, Slate 5F6770, Plaster F0D6A2, Lime DFD5B9 | Cottage and workshop roofs (the same URP clay materials, so both fade in their cutaways), plaster |
| Water | Shallow (.44,.70,.66,a .38), Deep (.15,.38,.42,a .76), Foam, Sky | Pond and brook vertex colours (alpha is how much the water hides) |
| Foliage | Six crown triads (shade, body, tip): three greens, amber, russet, gold; Needle 26513A/4F8454; Birch leaf 8CB84E/D2DC76; Willow 46703A/98B868 | Orchard crowns, wild trees, firs, birches, willows |
| Flowers | Daisy FFFBEE, Campion F58FAE, Cornflower 93B4F2, Buttercup FFD95C, Lavender B9A3D6, Poppy E2553A | Wildflower clumps, window boxes |
| Cloth, metal, light | Canvas D9BF8A + stripe C8563E, Teal, Iron 4E545B / 34383D, Brass C9A15A, Lamp glow FFD18A | The market awning, lanterns, fittings, point lights |

`ArtPalette.Materials` holds the flat colour of every URP material the older builders use (`LoadPalette` reads it).
`Color.Gloss(g)` puts a gloss in the alpha for the Storybook shaders. New art takes its colours from here, not from a
new hex string.

## Palette and material language

- **Meadow:** layered olive, moss, spring green, and dry-gold grass.
- **Paths:** pale stone with worn brown earth at their edges.
- **Homes:** cream plaster, medium warm timber, dark timber framing, terracotta or rusty-red roofs.
- **Nature:** several greens in one area, with seasonal amber/rust accents and small lavender,
  cream, white, or pink flowers.
- **Accents:** soft amber windows, muted teal details, warm stone.

Avoid large uninterrupted areas of one hue. A scene should feel rich from colour and material
variation, not from gradients or post-processing alone.

## Golden hour look — 2026-09-24

This pass moved Willowmere from flat daylight toward the target image.

- **Camera (superseded 2026-09-30 by the isometric village look above):** perspective, 27° field of view, about 40 m from the wanderer at a 45° pitch
  (`VillageCamera.offset` 15.4, 28.3, -23.8). It replaced the orthographic camera, so the far side of the
  village recedes like a miniature. Shadow distance is 80 m with two cascades split at 55%.
- **Light:** a low, warm sun from the west (`Euler(46, 76, 0)`, FFE0B2, 2.0), a cool blue sky fill and
  a warm ground bounce. Shadows fall towards the lower right of the screen, as in the reference.
- **Grading:** ACES tonemapping, +0.2 exposure, +20 saturation, a touch of white balance, warm/cool
  split tone, soft bloom, a warm vignette and a gentle Bokeh tilt-shift focused on the wanderer.
  The colour filter stays white. SSAO at 0.7 grounds everything.
- **Atmosphere:** warm linear fog from 58 m, a meadow and woodland ring out past the playable map so
  the camera never sees an edge, additive sunbeams through the western woods (`CozyQuest/Sunbeam`)
  and pollen hanging in the light around the wanderer (`CozyQuest/Glow mote`).
- **Material language for new props:** `CozyQuest/Storybook lit`. Colour is in the vertex colours and
  vertex alpha is gloss, so one prop is one mesh and one draw call. `Storybook craft` is for wood,
  metal, soil and produce; `Storybook foliage` wraps the light further and glows when backlit.
  Model new props with `Editor/Common/Sculpt.cs` (lathe, tube, block, blob, leaf) rather than primitives.
- **Crops:** golden turnip, garden cabbage and purple beet are modelled: a lathe-turned root or a
  wrapped head, and lobed, cupped, veined leaves. Each has three leaf silhouettes, sprout, young and
  ripe, swapped by `FarmPlot.stages`, and the edible part only swells in near the end.
- **Tools, furnishings, goods and small things (since 2026-09-27, in the KayKit adventurers' look):** the axe is the
  pack's own one-handed axe (the one the Woodcutter carries). Everything else is built by the pack's rules, measured
  from its own weapons: a few chunky bevelled parts, shaded softly over turns of up to about 50° and crisp beyond, each
  part one colour from the pack's gradient atlas, light at its top and darker below, and no fine detail (no stitching,
  rivets or weave). Every tool handle is the axe's own handle (`KitHandle`); heads are built with `KitMesh`
  (`Editor/Common/KitMesh.cs`). The 200 furnishings and 69 goods go through the shared furniture helpers, which chamfer boxes
  (`Sculpt.Chamfer`), keep turned parts to eight sides, grade each part (`Sculpt.Grade`) and crease-shade
  (`Sculpt.crease`); since the Cozy Crafted brief their woods, metals and stones are the village's own `ArtPalette`
  colours (`FP`), not KayKit's. A new tool should follow the tool rules; a new furnishing the Cozy Crafted rules above. Each tool piece is kept in the unit box of its own bounds (`ToolPiece`), so the anti-clipping check
  measures the piece itself.
- **Dressing:** autumn and green hedgerows behind the fences, planked raised beds with mounded rows,
  a wheelbarrow, crates and baskets of the garden's own produce, a scarecrow, straw skeps, a
  five-colour tulip bed with a dry-stone wall, and a third of the crowns in amber, gold and russet.

`VillageBuilder.SaveMesh` refills an existing mesh through the Mesh API so an open editor redraws it; do not
switch it back to `CopySerialized`, or regenerated art keeps showing its old version until Unity restarts.
**Item icons** are rendered from the real models (`CozyQuest -> Bake item icons`, `Assets/CozyQuest/Textures/Icons`): the hoe
and axe icons are the held tool piece for piece, the crops are the garden's own roots and leaves. Re-bake them
whenever a tool or crop model changes; `Rebuild HUD` and `Apply golden hour art` do it automatically.
`CozyQuest -> Apply golden hour art` re-applies all of this in place. `CozyQuest -> Capture art review
shots` renders fixed views to `Library/CozyQuestShots/` without Play mode; look at them before calling
a visual change done.

## Current project state

Willowmere is an original, fully generated low-poly village and starter homestead: cottage, kitchen garden and meadow
plots, workshop and yard, brook with a spring and footbridge, pond and dock, well, market stall, mine, flagstone paths,
four kinds of tree, layered ground cover, wind, wildlife, day and night, and a streamed world round it.

It is **still not at the density or finish of a commercial pack**: the cottage's walls are box-built and surfaces carry
colour in their vertices (no textures, no normal maps). The ground is level in the middle, where the farm is, and rises
to a plateau in the north and a bench in the west ("Highland"). See "Starter homestead" for the list.

## Visual foundation pass — 2026-09-23

This pass locks the **visual language**, not a copied scene. The generator now gives Willowmere an
original village centre with a stone-and-water well, canvas market stall, timber lanterns, benches,
crates, produce, flower clusters, and a warmer three-colour world light. The palette was shifted
toward olive meadow greens, worn ochre paths, cream plaster, terracotta roofs, muted teal water,
and amber highlights.

- The well is the small central landmark; the market is an arrival-side accent. Both are modular
  procedural low-poly props, not assets taken from the supplied image.
- New `Canvas`, `Water`, and `Accent` materials support future stalls, wells, signs, and interiors.
- `CozyQuest -> Rebuild visual foundation` replaces only generated `Village details` and the lighting.
  It preserves the existing map, cottage interaction, farm plots, inventory, player, and gameplay.
- This is the base for every future area. Build each new gameplay zone to this material, lighting,
  silhouette, and ground-layer standard instead of trying to decorate the entire map at once.

## Next art pass: priority order

As of 2026-09-26 the next steps are: (1) the cottage shell as a `Sculpt` building (plastered walls with a timber frame
modelled in, window joinery), keeping its cutaway; (2) birches and willows in the chunk kit, so the wild matches the
village; (3) height in the streamed world too (it is still flat past the village's highland), and farming on terraces;
(4) a second building type and small settlement props for the player's own homesteads. The ground height and a new,
better-proportioned wanderer were done on 2026-09-26 ("Highland", "The wanderer and the HUD"). The older list below is
kept for its history.

1. **The wanderer.** Next to the new crops and tools, the primitive box-and-sphere character is now
   the weakest thing on screen. A proper low-poly model (or a licensed one) with a skinned rig.
2. **Buildings.** The reference's houses are chunky timber frames with thatch or wooden shingles.
   Give the cottage that silhouette, then add a second and third distinct building. Each new building
   gets its own hollow shell and its own cutaway.
3. **Paths and walls.** Cobbled lanes with worn edges instead of stepping stones, and dry-stone walls
   along the lane.
4. **Fields beyond the garden.** A wheat field and crop rows on the outer land, so the farm reads as
   part of a working countryside. Watering detail and a gate for the garden.
5. **Depth at the forest/mine transition:** cliffs, taller trees, overhangs, and a clear landmark for
   the future combat route.
6. **Life:** villagers, chickens and bees, only once a gameplay system needs them.

## Starter homestead — 2026-09-26

The village is now a **starter homestead** vertical slice. It is original: the layout grew out of Willowmere's own map
(the cottage, garden, well, pond and mine did not move), and every model is generated by the builders.

**The plan** is one table at the top of `Editor/Builder/Homestead/VillageBuilder.Homestead.cs` (x east, z north, metres): `PathPlan`
(each path a spine and a half width), `BrookPlan` (the spring at 16.4, 20.2 down to the pond's north bank), the
footbridge (11.8, 6.05 → 15.8, 6.2), `WorkshopAt` (−8, 15.1, 4.8 × 3.4 m) with its grounds, and `HomesteadYard`
(x −4.3…1.6, z 12.8…18.8). Scatter (`MeadowClear`), trees, flowers, rocks, farming (`protectedGround`), the hammer
(`keepClear`) and the ground map all read it. Move something by editing the plan, not by moving scene objects.

- **Paths** (`BuildNaturalPaths`): trodden earth with its own soft verge (the meadow's colour at the rim) and flagstones
  packed in the middle, thinning to the edges, with pebbles and blades along the verge. One mesh every 2.4 m, placed
  at its middle and turned along the path, so the ground map gives each piece a turned stone patch and farming and the
  hammer keep only the stone band clear (`PathBounds`). They replace 67 stepping-stone boxes.
- **The brook** (`VillageBuilder.Brook.cs`): a channel cut out of the meadow surface, grassy lips, damp banks, a
  sandy bed sunk 27 cm, river stones on the waterline and a few in the stream, reeds and cattails, ferns and flowers at
  the spring. The spring is a rocky outcrop with a thin fall of water into a round pool. It runs into the pond, whose
  bank, stones and reeds open at the mouth. Invisible walls on both lips (in short pieces by the bridge, so they meet its
  rails) keep the wanderer out.
- **Water** (`Shaders/BrookWater.shader`, `CozyQuest/Brook water`): the pond's look (vertex colour and opacity, the sky
  at a glancing angle, sun glints, darker at night) plus a current: uv0 is across the stream and metres downstream, so
  ripples, long pale streaks and a lace of foam along the banks travel with it; uv1 carries foam round the stones and
  under the fall. It fades out where it meets the pond.
- **The footbridge**: stone footings on each bank, two arched stringers, a deck of planks following the arch
  (0.42 m rise), posts and two rails each side. A slab `MeshCollider` to walk on; rail walls down to the ground.
- **The workshop** (`VillageBuilder.Workshop.cs`): an open-fronted timber shed on a fieldstone plinth, board-and-batten
  walls up into the gables, a window with shutters, braces, a clay-shingle roof in the cottage's own URP clay materials
  (its `BuildingCutaway` fades the roof when somebody steps in). Inside and round it stand the furniture catalogue's
  own carpenter's bench, tool rack, sawbench, woodpile and grindstone (so it matches what the player crafts), a
  chopping block with an axe, leaning planks, shelves of jars and a lantern with a point light.
- **The yard**: level, open meadow between the workshop and the lane, kept clear of trees, bushes, flowers and rocks,
  with its grass left on. It is ordinary ground: furniture, farming and building all work there.
- **Trees** (`VillageBuilder.Props.cs`): four kinds, chosen by where they stand (`KindOfTree`): broadleaves in the six
  orchard crowns, firs (six drooping tiers), silver birches (white stem with dark marks, loose clumps, one turning gold)
  and willows by the water (a round head, drooping side lobes, 90 hanging curtains). Every trunk is carved (root flare,
  bark ridges, heartwood on the cut, which a stump shows). Felling, stumps, regrowth, sway and perching birds are
  unchanged.
- **Props redrawn in the furniture kit's hand** (`Kit(...)` runs the furniture vocabulary into any sculpt): split-rail
  fences, signposts, the green's bench, the five meadow boulders, the three lanterns, the market stall (posts, planked
  counter, striped awning with a scalloped edge, crates and baskets of produce, the order board on cords), the mine's
  hillside (many rounded, mossy rocks over the old cliff boxes, grass tufts, a timber mouth with two lanterns, a gravel
  threshold), the rain barrel, wildflower clumps (one mesh each: buttercup, lavender, daisy, campion, cornflower), and
  inside the cottage the catalogue's dining table, bench, cupboard, fireplace and rug, a pendant lamp, and a planked
  front door. Every old collider, node name and gameplay component is kept.
- **Light and grade**: the golden-hour set-up is kept; the day grade is a little quieter (saturation 20 → 11, contrast
  9 → 12) so the meadow reads as grass, not lime.

**What is still placeholder or limited** (be honest about these):

- The cottage's walls, beams, window frames, chimney, floor, step and footing are still soft rounded boxes on flat URP
  materials (31 renderers). They read as a building and fade in its cutaway, but they are the last box-built fabric;
  `CozyQuest → Audit placeholder primitives` lists them. The mine's dark inside and the buried soil slab are boxes too.
- The brook cannot be fished and nothing lives in it; its water is a flat surface (no refraction or real reflections;
  the "reflection" is the sky colour at a glancing angle). Furniture can be placed over the pond or the brook
  (`FurnitureWorld.CanPlace` does not look at water; this was already true of the pond).
- The workshop's bench and tools are part of its model, not working furniture.
- The streamed world past the village still has only the broadleaves and firs of the chunk kit (no birches or willows).
- Everything is generated in-house from `Sculpt`; nothing was imported. A licensed pack remains the route to a much
  higher density of detail (see "Third-party assets").

**Tools**: `CozyQuest → Build starter homestead` (or `Library/CozyQuestHomestead.request`) runs the golden-hour pass
with the homestead in it. `CozyQuest → Audit placeholder primitives` (`Library/CozyQuestPrimitives.request`) writes
`Library/CozyQuestPrimitives.txt`. `Library/CozyQuestStarterCheck.request` runs only the homestead's play checks (a
minute instead of ten). `Library/CozyQuestUiHomestead.request` captures six in-play frames to
`Library/CozyQuestUi/homestead-*.png`. Review images: `Documentation/ArtReview/Starter-*.png`.

## Rules for any AI or developer

- Read `PROGRESS.md`, this file, and `START_HERE.md` before editing.
- Keep `SampleScene` playable without a generation step.
- `CozyQuest -> Build starter village` rewrites the generated village hierarchy. Update the
  generator together with any persistent generated-art change.
- `CozyQuest -> Rebuild visual foundation` is the safe, focused art refresh: it rebuilds the village
  focal props and lighting without resetting gameplay or the rest of the layout.
- Respect the renderer and shadow-caster budgets documented in `PROGRESS.md`.
- Do not claim visual work is done without checking it in Unity's Game view.
- Take colours from `ArtPalette`; lay homestead features out in the plan in `VillageBuilder.Homestead.cs`; model props
  with `Sculpt` or the furniture kit through `Kit(...)`, never with `Box`/`Sphere`/`Cylinder` for anything visible. The
  play check fails on any bare primitive outside the cottage's walls, and on a default cube at the scene's root.
- When visual direction changes, update this file and add a dated entry to `PROGRESS.md`.

## Time of day and seasons (2026-09-25)

The golden-hour look is now the mid-afternoon of a day that turns: `VillageDaylight` moves the sun from a warm dawn at
6:00 through a white-gold noon to a warm sunset at 18:00, then a pale blue moon with softer shadows, a cooler grade and
brighter lanterns. Keep new props readable at night (lit by the moon and the lamps, not by emission alone).
Seasons tint only what grows: materials on the Storybook lit shader carry `_Seasonal` (the meadow and grass 1, leaves
and bushes 0.5–0.6, everything built 0), and blend towards the season's colour: fresh green in spring, as painted in
summer, ochre in autumn, frosted blue-grey in winter. Set `_Seasonal` on any new grass or foliage material.

## The pond, the new well, building blocks, fish and baits (2026-09-25)

- **The pond** sits in the open meadow east of the well (centre about x 12, z 0.3, some 6 × 5 m). Its water uses
  `CozyQuest/Pond water`: the mesh's vertex colour is the water's own colour and opacity (sandy and clear at the edge,
  deep teal in the middle, over a darker bed mesh), and the shader adds the sky at a glancing angle, slow ripples and
  sun glints. It darkens with the light at night. Around it: a wet-mud bank that fades into the grass, river stones,
  clumps of reeds and cattails, lily pads with a few pink and white flowers, and a weathered plank dock with rope rails
  from the village side. Grass and bushes are kept out of it (it is in the meadow's keep-out list).
- **The well** is one crafted piece now instead of primitives: a round wall of fitted stones with a capstone rim, dark
  water inside, two posts, a shingled roof, a windlass with its crank, the rope and a bucket. It stays on the same node.
- **Building blocks** are one metre, vertex-coloured and in the same palette as the cottage: plank and flagstone
  floors, log walls with round log ends at the corners, plank walls with a top and bottom beam, stone walls of fitted
  blocks, a window with a flower box, a plank door, thatch and red-tile roof slopes laid in rows with an eave lip, a
  bound thatch ridge, steps, a picket fence, a square post and a lantern. Built blocks are drawn with `Storybook craft`,
  merged into one mesh for every 8 × 8 patch and level. A new block should read at the same size and saturation.
- **Fish** are modelled from their silhouette (slim, deep, round, pike, eel, catfish, sturgeon, crayfish) with a back,
  flank and belly colour and their marks (bars, spots, a stripe, koi patches, speckles), fins in their own colour and a
  bright eye. Their icons are side-on, head to the right. **Baits** are thumb-sized: a coiled worm on soil, a cricket,
  a tied fly, corn kernels, a dough ball, a cut of fish, berries, a glowing ball.
- The **build ghost** uses `CozyQuest/Ghost`: see-through green where a block fits, red where it does not, edges
  brighter, breathing slowly.

## Wildlife and the new tools (2026-09-25)

- **Creatures** are modelled from a handful of body plans (bird, butterfly/moth, bee, dragonfly/damselfly, beetle,
  hopper, snail, caterpillar and each small animal), in vertex colour, a few frames each (at rest, wings up and down,
  mid-hop or mid-stride). They are drawn larger than life so they read from the village camera: insects about 1.8
  times, birds 1.3, small animals 1.2; the pond's fish at 0.8 of their catch models, just under the surface. Keep a
  new creature to its kind's plan and to the palette of the meadow: soft, saturated, no pure black or white.
- Fireflies glow with the additive `CozyQuest/Glow mote` material, pulsing, brighter at night.
- The **pond** water now sits 10 cm over its bed under a bank that stands a little above it, and is a little clearer in
  the middle, so the fish show through.
- **Meadow rocks** are a cool stone grey with a little moss on top (the first pass read as mushrooms in the warm light).
- The **pickaxe**, **shovel**, **bug net** and **hand lantern** follow the tool style (since 2026-09-27 the KayKit one:
  the axe's handle, chunky steel heads, gold fittings); the lantern's glass is a warm amber and it carries its own point
  light.

## The world past the village (2026-09-25)

The meadow opens onto a streamed 512 m world (`Documentation/WORLD_STREAMING.md`). It keeps the village's look:

- **Ground**: the meadow's own tones and material (`Meadow weave`), identical at the village's edge. Further out it has
  broad soft patches of deeper clover and sun-dried ochre, mossier under woods, and a duller olive on the hills past
  the world's edge. It is flat inside the world, because farming and building need level ground.
- **Grass** is lit like the ground it stands on (`Wild grass`: Storybook lit, the whole season's colour), with soft
  upward normals, so the blades read as texture over the ground and never as dark marks. Drifts of **wildflowers**
  (daisies, pink campion, cornflowers, buttercups) and **tall tufts** (lush, deep and sun-dried gold) grow in it.
- **Trees** are the village's rounded storybook crowns in its three greens and three autumn palettes, plus two firs.
  Seven lobes and a crunchy edge of small clumps up close; three plain lobes afar. They are drawn with `Wild foliage`,
  which is lit like the orchard crowns and thins out in a soft dither between the camera and the wanderer.
- **Bushes** come in green, dark green with red berries, and russet. **Rocks** are the meadow's grey boulders with moss.
  **Pebbles** are loose grey and warm stones.
- Woods open into meadow round the village (room to settle close to home) and close into a deep forest at the world's
  edge. The wildwood past the edge rises on hills and hides the wall.
- Keep new wild things to this: `Sculpt`-made, vertex-coloured, soft and saturated, and drawn inside a chunk's
  combined meshes, not one renderer each.

## Homestead furniture (2026-09-26)

All 200 furnishings are modelled one by one with `Sculpt` (`VillageBuilder.Furniture*.cs`), in the same hand as the
village's props:

- **Wood** is built of soft-edged planks, each a shade apart, in oak, pine, walnut, birch and cherry, with painted
  pieces in cream, green, blue, red and yellow. **Stone** is laid in rounded courses of warm and cool greys, **brick**
  in stretcher bond over pale mortar. Iron is dark and a little glossy; brass and copper shine.
- **Cloth** is a soft pillow shape, often striped; **plants** are leafy mounds of a few lobes with small flower heads;
  **flames** are pointed tongues, yellow at the heart and orange to red at the tip, over glowing embers; **lamps** have
  warm, glowing glass.
- Every piece carries a few things that say what it is for: parcels in twine on the delivery crate, jars on the pantry
  cabinet, cloth on the loom, dyed lengths drying over the dye table, a kettle on the range, beans up the trellis,
  a hen by the coop.
- The palette is the `FP` class: the village's own colours, never pure black or white. A piece stands on y 0, faces
  -z, and fits its footprint (0.88 m a square).
- Its picture is rendered from the model, three-quarter from a little above, in the same light as the tool icons.

## The homestead at work (2026-09-26)

- **Goods** (planks, bricks, cloth, glass, iron, eggs, honey, bread, soups, jams, teas…) are small `Sculpt` models in
  the furniture's palette and vocabulary (`VillageBuilder.Goods.cs`): jars with a paper label and a lid, bottles with a
  cork, bowls and plates in cream with a sky-blue rim, soft loaves and lattice pies, stacked planks a shade apart.
  Their pictures are rendered like the furniture's, three-quarter from a little above, 128 px.
- **Fires and lamps put out** are baked as their own look: the flame's tongues gone, the embers charcoal, the glass
  a cool grey. Lit, a piece carries a small warm point light (no shadows) where its flames or lamp are.
- **Planters** are drawn bare in the world; the crop sown in them grows there in the meadow's own stage models,
  scaled to the planter.
- **A gate** has an open look, its leaf swung out to the front on its hinges.
