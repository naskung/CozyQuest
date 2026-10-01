# Quaternius — CC0

Both packs were published by their author, Quaternius (https://quaternius.com, https://www.patreon.com/quaternius), on
OpenGameArt under **CC0 1.0** (public domain dedication: free for personal and commercial use, no attribution required).
Downloaded 2026-09-27.

| Folder | Pack | Source | Licence |
|---|---|---|---|
| `Animals/` | **Animal Pack Vol.2** (Cat, Dog, Eagle, Wolf; the pack's Piranha is not imported) | https://opengameart.org/content/animated-animales-low-poly (file `Animal Pack Vol.2 by @Quaternius.zip`) | CC0, as stated on the page (the zip has no licence file) |
| `Monsters/` | **Animated Monster Pack** (Slime, Skeleton, Bat; the Dragon is not imported) | https://opengameart.org/content/lowpoly-animated-monsters (file `Animated Monster Pack by @Quaternius.zip`) | CC0; its `License.txt` is kept in `Monsters/` |

Only the FBX files (and the Animal Pack's preview picture) are here; the packs' .blend and .obj copies were left out.
The Animal Pack's files carry no colours, so `VillageBuilder.Characters.cs` paints them from `Animals/Preview.png`.
Credit (optional): Animal Pack Vol.2 and Animated Monsters by Quaternius.

## Stylized Nature MegaKit (Standard, free) — CC0

`StylizedNatureMegaKit/` holds 18 models and 2 textures from Quaternius's **Stylized Nature MegaKit**, the free Standard
version (https://quaternius.com/packs/stylizednaturemegakit.html; downloaded 2026-10-01 from
https://quaternius.itch.io/stylized-nature-megakit, file of 99 MB). Licence: **CC0 1.0**, stated on both pages and in
the pack's `License_Standard.txt`, kept here. Credit (optional): Stylized Nature MegaKit by Quaternius.

| Folder | What | Used for |
|---|---|---|
| `Models/` | the pack's "FBX (Unity)" copies of `RockPath_Round_*`, `RockPath_Square_*` (flagstone clusters), `Rock_Medium_1`–`3`, `Pebble_Round_1`–`5` | the flagstones of the vale's square and lanes (in place of 1,693 little setts) |
| `Textures/` | `PathRocks_Diffuse.png`, `Rocks_Diffuse.png` (the pack's painted textures) | read by the builder to colour each point |

`Editor/VillageBuilder.ValeStone.cs` lays them and colours every point from `PathRocks_Diffuse.png` (read straight from
the file), so they are drawn in the game's own craft material. Import rules: `Editor/MegaKitImport.cs`. The pack's other
models (trees, plants, grass), its OBJ and glTF copies and its other textures were not imported.
