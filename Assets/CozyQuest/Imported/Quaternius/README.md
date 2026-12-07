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

`StylizedNatureMegaKit/` holds 44 models and 11 textures from Quaternius's **Stylized Nature MegaKit**, the free Standard
version (https://quaternius.com/packs/stylizednaturemegakit.html; downloaded 2026-10-01 from
https://quaternius.itch.io/stylized-nature-megakit, file of 99 MB). Licence: **CC0 1.0**, stated on both pages and in
the pack's `License_Standard.txt`, kept here. Credit (optional): Stylized Nature MegaKit by Quaternius.

| Folder | What | Used for |
|---|---|---|
| `Models/` | the pack's "FBX (Unity)" copies of `RockPath_Round_*`, `RockPath_Square_*` (flagstone clusters), `Rock_Medium_1`–`3`, `Pebble_Round_1`–`5` | the flagstones of the vale's square and lanes (in place of 1,693 little setts) |
| `Models/` | `CommonTree_1`–`5`, `Pine_1`–`5`, `Bush_Common`, `Bush_Common_Flowers` | the vale's trees (broadleaves, firs, the orchard) and its bushes |
| `Models/` | `Grass_Common_Short`, `Grass_Common_Tall`, `Grass_Wispy_Short`, `Grass_Wispy_Tall`, `Flower_3_Group`, `Flower_3_Single`, `Flower_4_Group`, `Flower_4_Single`, `Clover_1`, `Clover_2`, `Fern_1`, `Mushroom_Common`, `Plant_1`, `Plant_7` | the vale's flowers and grass in drifts |
| `Textures/` | `PathRocks_Diffuse.png`, `Rocks_Diffuse.png` (the pack's painted textures) | read by the builder to colour each point of the stones |
| `Textures/` | `Bark_NormalTree.png` and its `_Normal`, `Leaves_NormalTree.png`, `Leaf_Pine.png`, `Leaves_TwistedTree.png` (white leaf masks), `Flowers.png` | the trees' and bushes' bark, leaves (tinted per tree) and flowers |
| `Textures/` | `Grass.png` (a strip of greens), `Leaves.png` (the plants' leaves), `Mushrooms.png` | the flowers', grass's and plants' colours |
| (in use) | `Rock_Medium_1`–`3`, `Rocks_Diffuse.png` | the vale's boulders, rocks to break and bank stones; `Rocks_Diffuse` also paints the terrace walls (`Editor/VillageBuilder.ValeStone.cs`) |
| (in use) | the trees, bushes, rocks, mushrooms and fern | the streamed woods round the vale, from one texture array (`Editor/VillageBuilder.WildKit.cs`, `World/Nature layers.asset`) |

`Editor/VillageBuilder.ValeStone.cs` lays the stones and colours every point from `PathRocks_Diffuse.png` (read straight
from the file), so they are drawn in the game's own craft material. `Editor/VillageBuilder.ValeTrees.cs` splits each tree
into its bark and its leaves and draws them in the Storybook kit shader (`Shaders/StorybookKit.shader`): the bark with its
normal map, the leaves cut out at alpha .5 and tinted from a few greens, gold and orange. Import rules:
`Editor/MegaKitImport.cs` (normal maps marked, textures kept to 1024 pixels, leaf mip maps keeping their cut-out coverage).
The pack's other models (dead and twisted trees, the other plants, pebbles and petals), its OBJ and glTF copies and its
other textures were not imported.

## Medieval Village MegaKit (Standard, free) — CC0

`MedievalVillageMegaKit/` holds Quaternius's **Medieval Village MegaKit**, the free Standard version
(https://quaternius.com/packs/medievalvillagemegakit.html; downloaded 2026-10-01 from
https://quaternius.itch.io/medieval-village-megakit, `Medieval Village MegaKit[Standard].zip`, 153 MB). Licence:
**CC0 1.0**, stated on both pages and in the pack's `License_Standard.txt`, kept here. Credit (optional): Medieval
Village MegaKit by Quaternius.

| Folder | What |
|---|---|
| `Models/` | the pack's 176 FBX pieces: walls (plaster, uneven brick, a timber grid; straight, with doors, with windows), corners, floors, overhangs, whole round-tile roofs in sizes, gables, dormers, chimneys, vines, windows and shutters, balconies, stairs, fences, a wagon, crates |
| `Textures/` | the colour textures (`T_*_BaseColor.png`, `T_VineLeaf.png`, `T_WindowGradient.png`) and, in `Normals/`, the normal maps made for Unity and Godot |

The hammer's "storybook" pieces (walls in plaster, timber and brick, windows, an archway, a door, a floor and a fence;
`Editor/VillageBuilder.CraftKit.cs`) are these pieces stretched to the build kit's 3 m lattice. The vale's four houses are
put together from these pieces on the kit's 2 m grid (`Editor/VillageBuilder.ValeKit.cs`)
and drawn in the Storybook kit shader (`Shaders/StorybookKit.shader`: the textures, their normal maps, cut-out vine
leaves, the game's own light and its see-through near the wanderer). The one tile texture serves every roof: red clay
as it is, and slate, moss and old wood by recolouring it (its light and dark kept, its hue the material's). The windows'
glass is copied a hair in front of itself for the lamplight of an evening (the Window glow shader). Import rules: `Editor/MegaKitImport.cs` (readable
meshes, normal maps marked, textures kept to 1024 px). The pack's OBJ and glTF copies, its roughness and ORM maps and
its preview were not imported.

## Fantasy Props MegaKit (Standard, free) — CC0

`FantasyPropsMegaKit/` holds Quaternius's **Fantasy Props MegaKit**, the free Standard version
(https://quaternius.itch.io/fantasy-props-megakit, "Name your own price", downloaded 2026-10-01 at no cost as
`Fantasy Props MegaKit[Standard].zip`, 143 MB). Licence: **CC0 1.0 Universal**, stated on the page ("Asset license:
Creative Commons Zero v1.0 Universal"; "Free to use in personal, educational and commercial projects. (CC0 License)")
and in the pack's `License_Standard.txt`, kept here. Credit (optional): Fantasy Props MegaKit by Quaternius.

| Folder | What |
|---|---|
| `Models/` | the pack's 94 "FBX" props: barrels, crates and farm crates, a market stall and a stall cart, benches, tables, chairs, stools, beds, shelves, a bookcase, cabinets, chests, buckets, lanterns and torches, candles, pots and vases, banners, tools, a workbench, an anvil, a cauldron, books and potions |
| `Textures/` | the four shared texture sets' colour and (OpenGL) normal maps: `T_Trim_Cloth`, `T_Trim_Furniture`, `T_Trim_Metal`, `T_Trim_Props` |

They dress the vale (`Editor/VillageBuilder.ValeProps.cs`) in the Storybook kit shader, and 34 of the furniture
catalogue's pieces the wanderer places (chests, crates, cabinets, beds, tables, chairs, benches, shelves, barrels, the
anvil, the cauldron, the stall and the cart) are theirs, drawn in the craft material from its texture array
(`Editor/VillageBuilder.CraftKit.cs`, `Materials/Kit layers.asset`). Import rules:
`Editor/MegaKitImport.cs`. The pack's OBJ and glTF copies, its ORM maps, its Unreal normal maps, its page-noise texture
and its previews were not imported.

## Modular Weapons Pack (Medieval Weapons) — CC0

`ModularWeapons/` holds Quaternius's **Modular Weapons Pack** (also called *LowPoly Medieval Weapons*; 24 models,
September 2018): https://quaternius.com/packs/medievalweapons.html, downloaded 2026-10-02 from the page's own download
folder (https://drive.google.com/drive/folders/1Z6vYiQxY8W73FXuMWzaTQAg9rzbumnOr, its `FBX` folder, its `License.txt` and
`Preview.png`). Licence: **CC0 1.0**, stated on the page and in the pack's `License.txt`, kept here. Credit (optional):
Medieval Weapons by @Quaternius.

| Folder | What | Used for |
|---|---|---|
| `Models/` | all 24 FBX models: `Sword`, `Sword_2`, `Sword_Big`, `Sword_Golden`, `Claymore`, `Dagger`, `Dagger_2`, `Axe`, `Axe_Small`, `Axe_Double`, `Hammer_Small`, `Hammer_Double`, `Spear`, `Scythe`, `Bow_Wooden`, `Bow_Wooden2`, `Bow_Golden`, `Bow_Evil`, `Arrow`, five shields | the war hammer, the spear and the bow in the wanderer's hand (`Editor/VillageBuilder.Market.cs`), the arrows and bolts that fly from the bow and crossbow, the bowyer's and smith's racks |
| `Preview.jpg` | the pack's preview picture, made smaller | reference |

The models carry plain colours in their materials; the builder bakes those into the craft material's vertex colours, as
it does the KayKit weapons.

## Ultimate Monsters — CC0

`UltimateMonsters/` holds Quaternius's **Ultimate Monsters** pack (50 animated monsters, "Atlas" version of Oct 2022):
https://quaternius.com/packs/ultimatemonsters.html, downloaded 2026-10-05 from the page's own public Google Drive folder
(https://drive.google.com/drive/folders/18m4KpzpEzhC9wl7jzr6dUc0N8Jozr79C). Licence: **CC0 1.0 Universal**, stated on
the pack's page ("License: CC0") and in its `License.txt`, kept here (its header names the author's Ultimate Platformer
Pack, a copy-paste slip of the author's; the licence is CC0 all the same). Credit (optional): Ultimate Monsters by Quaternius.

| Folder | What |
|---|---|
| `Big/` | 16 FBX: Alien, Birb, BlueDemon, Bunny, Cactoro, Demon, Dino, Fish, Frog, Monkroose, MushroomKing, Ninja, Orc, Orc_Skull, Tribal, Yeti (Idle, Walk, Run, Punch, HitReact, Death, …) |
| `Blob/` | 17 FBX: Alien, Birb, Cactoro, Cat, Chicken, Dog, Fish, GreenBlob, GreenSpikyBlob, Mushnub, Mushnub_Evolved, Ninja, Orc, Pigeon, PinkBlob, Wizard, Yeti (Idle, Walk, Bite_Front, HitRecieve, Death, …) |
| `Flying/` | 17 FBX: Alpaking (+ Evolved), Armabee (+ Evolved), Demon, Dragon (+ Evolved), Ghost, Ghost_Skull, Glub (+ Evolved), Goleling (+ Evolved), Hywirl, Pigeon, Squidle, Tribal (Flying_Idle, Fast_Flying, Headbutt, HitReact, Death, …) |
| `Atlas_Monsters.png` | the pack's one colour atlas, which every model is painted from |
| `Preview.jpg`, `License.txt` | the pack's preview and licence |

They are the wide lands' 150 kinds of creature (`Scripts/MonsterKinds.cs`: each body in three forms, recoloured from the
atlas; built by `Editor/VillageBuilder.WideLandsMonsters.cs`). The pack's Blend, OBJ and glTF copies were not imported.
