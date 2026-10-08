# Kenney (CC0): sounds, the town kit and the nature kit

| Source pack | Files | Used for |
|---|---|---|
| [RPG Audio](https://kenney.nl/assets/rpg-audio) 1.0 | `beltHandle1-2.ogg` | taking a tool in hand from the quick bar |
| [RPG Audio](https://kenney.nl/assets/rpg-audio) 1.0 | `handleCoins*.ogg`, `bookFlip1-3`, `bookOpen`, `bookClose`, `cloth1-4`, `handleSmallLeather*`, `dropLeather`, `knifeSlice*`, `chop`, `metalPot1-3`, `metalLatch`, `metalClick`, `creak1-3` | coins, pages and books, putting things in a store, the prep table's knife, pots, latches, creaking seats |
| [Impact Sounds](https://kenney.nl/assets/impact-sounds) 1.0 | `impactMining_000-004`, `impactWood_heavy_000-004`, `impactPlank_medium_000-004`, `impactGlass_light_000-004`, `impactMetal_light_000-004` | the pickaxe on stone, setting furniture down, building with the hammer, glass, sharpening |
| [Impact Sounds](https://kenney.nl/assets/impact-sounds) 1.0 (added 2026-10-08) | `impactPunch_medium_000-004`, `impactPunch_heavy_000-004`, `impactSoft_heavy_000-004` | fists landing, the war hammer's blow and slam, the wanderer struck by a creature |
| [UI Audio](https://kenney.nl/assets/ui-audio) 1.0 | `click1-3` | tabs and choices in the windows |

`manifest.json` lists which files make up each sound; `VillageBuilder` loads them into the sound bank.

Licence: Creative Commons Zero (CC0), for every pack — see the `License - *.txt` files beside this one (RPG Audio,
Impact Sounds, UI Audio). Credit to Kenney (www.kenney.nl) is welcome but not required.
Every other sound in the game is a CC0 recording from Freesound: see `../Freesound/README.md`.

## Fantasy Town Kit 2.0 (models)

[Fantasy Town Kit](https://kenney.nl/assets/fantasy-town-kit) 2.0 by Kenney (created 03-08-2025), downloaded
2026-09-29 from kenney.nl: `FantasyTownKit/Models/*.fbx` (167 models), `FantasyTownKit/Textures/colormap.png` (the palette
texture the models' UVs point into), `License.txt`, `Preview.png` and `Sample.png`. Licence: Creative Commons Zero (CC0),
see `FantasyTownKit/License.txt`; credit to Kenney is welcome but not required.

Used as the hammer's build kit and for the town's buildings (`Editor/VillageBuilder.KenneyKit.cs`): each model is taken
at three times its size and coloured into our own palette per point (the palette texture is read, not drawn with), so the
game draws them in its own craft material. Import rules: `Editor/KenneyImport.cs`. The kit's GLB/OBJ copies and its
variation texture were not imported.

## Nature Kit 2.1 (models)

[Nature Kit](https://kenney.nl/assets/nature-kit) 2.1 by Kenney (created 29-04-2020), downloaded 2026-09-29 from
kenney.nl, imported 2026-09-30: 44 of its models in `NatureKit/Models/*.fbx` (trees `tree_oak`, `tree_default`,
`tree_detailed`, `tree_fat`, `tree_thin`, `tree_tall`; `stump_roundDetailed`, `stump_old`, `stump_round`, `log`;
`mushroom_redGroup`, `mushroom_tanGroup`; `plant_bush*`, `plant_flatShort`, `plant_flatTall`; `grass`, `grass_large`,
`grass_leafs`, `grass_leafsLarge`; the nine `flower_*` models; `rock_largeA`–`F`, `rock_smallA`; five `stone_small*`),
`NatureKit/License.txt` and `NatureKit/Preview.png`. Licence: Creative Commons Zero (CC0), stated on the kit's page and
in `NatureKit/License.txt`; credit to Kenney is welcome but not required. The kit's other 285 models and its GLTF, OBJ,
DAE and STL copies were not imported.

Used for the whole map's nature (`Editor/VillageBuilder.KenneyNature.cs`): the streamed world's trees, stump, bushes,
rocks, pebbles, wildflowers, tall grass and woodland floor (logs, stumps, mushrooms, ferns), and the village's tree crowns,
bushes, grass patches, wildflowers and meadow rocks, with the Fantasy Town Kit's firs (`tree`, `tree-high`,
`tree-crooked`) and round tree (`tree-high-round`) and the town's garden trees and shrubs. Each model's faces are
recoloured into our palette by what they are made of (its material names — leaves, grass, bark, cut wood, stone, dirt,
flower colour — which is all its materials are used for; they are never drawn), so the game draws them in its own
materials. Import rules: `Editor/KenneyImport.cs`.

Added 2026-10-01 (same download, same licence) for the vale's stone (`Editor/VillageBuilder.ValeStone.cs`): the cliff
pieces `cliff_rock`, `cliff_large_rock`, `cliff_top_rock`, `cliff_half_rock` (stood side by side as the rock faces of the
terraces, the river's channel and the pool, the top tier with its lip of grass) and the rocks `rock_tallA`–`C`,
`rock_smallB`–`D` (with `rock_largeA`–`F`: the boulders by the fall, the spring, the river's end and the stairs). They take
the place of the walls and rows built from many little stones. 54 of the kit's models are now in `NatureKit/Models`.
