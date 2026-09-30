# Kenney (CC0): sounds, and the town kit

| Source pack | Files | Used for |
|---|---|---|
| [RPG Audio](https://kenney.nl/assets/rpg-audio) 1.0 | `beltHandle1-2.ogg` | taking a tool in hand from the quick bar |
| [RPG Audio](https://kenney.nl/assets/rpg-audio) 1.0 | `handleCoins*.ogg`, `bookFlip1-3`, `bookOpen`, `bookClose`, `cloth1-4`, `handleSmallLeather*`, `dropLeather`, `knifeSlice*`, `chop`, `metalPot1-3`, `metalLatch`, `metalClick`, `creak1-3` | coins, pages and books, putting things in a store, the prep table's knife, pots, latches, creaking seats |
| [Impact Sounds](https://kenney.nl/assets/impact-sounds) 1.0 | `impactMining_000-004`, `impactWood_heavy_000-004`, `impactPlank_medium_000-004`, `impactGlass_light_000-004`, `impactMetal_light_000-004` | the pickaxe on stone, setting furniture down, building with the hammer, glass, sharpening |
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
