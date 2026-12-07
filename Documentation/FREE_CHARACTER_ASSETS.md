# Free character assets

Handoff for any AI agent or developer. Added 2026-09-27 by Claude Code at Manas's request: find free, commercially
usable, clearly licensed character models (Unity Asset Store, Kenney, itch.io or official sources only; no ripped,
trial or unclear files; nothing bought), a stylized low-poly fantasy look that reads from the isometric camera and sits
in the warm village, and hook them up to the game.

## What was chosen, and why

| Pack | Author | Source | Licence | What it has | Used for |
|---|---|---|---|---|---|
| **KayKit Character Pack: Adventurers 1.0** | Kay Lousberg | [GitHub (official)](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) · [itch.io](https://kaylousberg.itch.io/kaykit-adventurers) | **CC0 1.0** (`LICENSE.txt` in the pack) | 5 characters (Knight, Barbarian, Mage, Rogue, Rogue Hooded) on **one shared rig**; **75 animations** (checked in the file: Idle, Walking A/B/C, Running A/B, 1H/2H melee chop, slice, stab, Use_Item, Interact, PickUp, Throw, Sit_Chair, Sit_Floor, Lie, Jump, Cheer, Block, Dodge, Death…); hand slots (`handslot.l/.r`) for holding things; 25+ accessories; one gradient atlas per character | The wanderer (the Rogue, wearing the others' hats, heads, bodies and capes from the wardrobe) and three villagers (Rogue) |
| **Animal Pack Vol.2** | Quaternius | [OpenGameArt, by the author](https://opengameart.org/content/animated-animales-low-poly) | **CC0** (stated on the page) | Cat, Dog, Eagle, Wolf, Piranha; Idle and Walk (Eagle: Idle, Flying) | A cat, a dog, a wolf, an eagle |
| **Animated Monster Pack** | Quaternius | [OpenGameArt, by the author](https://opengameart.org/content/lowpoly-animated-monsters) | **CC0** (`License.txt` in the pack) | Slime, Skeleton, Dragon, Bat; idle, walk or fly, attack, hit, death | A slime (the skeleton and bat are imported, not placed) |

KayKit was chosen for the people because it is the closest free match to the brief: soft, chunky, bright, readable from
above, one texture per character, and a full animation set on a skeleton all five share. Checked and passed over:
Kenney's animated characters (blockier than the brief wanted), Quaternius's Ultimate Animated Character Pack (its
download goes through Google Drive; a harder, more angular style), KayKit's EXTRA/SOURCE tiers (paid), and the Unity
Asset Store (needs Manas's own login to download).

Not found free with a clear licence: a rabbit, a frog or a walking mushroom. The cat, eagle, wolf and slime cover the
brief ("at least a bird, rabbit, frog or cat"; "a slime, wolf or mushroom if free").

Where the files are, with their licences and our notes: `Assets/CozyQuest/Imported/KayKit/` and
`Assets/CozyQuest/Imported/Quaternius/` (each has a README). Also listed in `Documentation/ART_DIRECTION.md`,
"Third-party assets".

## What was added to the game

- **The wanderer is shown as the KayKit Rogue** (`Wanderer puppet` under the player's model, about 1.7 m), with the
  storybook light (`CozyQuest/Storybook textured`: the village's own wrap, rim, fog, shadows and occlusion on the pack's
  atlas). The hand-built rig still runs underneath, unseen, for everything the game measures (tool timing, reach,
  picking up, the play checks), so no gameplay changed. `AnimatedWanderer` (on the player) drives the puppet's Animator
  from the wanderer's state, dresses it from the wardrobe, and holds the tools (below).
- **Dressing (the wardrobe, C)** works on the adventurer (2026-09-27, Manas: "it should be dressable, change this and
  that"). `Wardrobe.Apply` calls `AnimatedWanderer.Dress`:
  - shirts, trousers, boots and gloves **repaint the adventurer's own atlas** in the shader (swatches 8 and 9 tunic and
    trim, 15 trousers, 19 boots, 21 gloves; bare hands are painted skin), keeping each swatch's shading;
  - the hand-made **hats, glasses, masks and bags are worn on it**, scaled to its head (about 2.4 times as wide) and its
    back (`Worn on the head`, `Worn bag`, `Worn pouch`);
  - **eight new pieces only the adventurer can wear**, borrowed from the other KayKit characters and bound to the same
    skeleton: the green hood, a wizard's hat, a horned helm, a knight's helm (hats), and a ranger's cloak, knight's
    mail, mage's robe and barbarian's furs (outfits with their capes). Named in all seven languages, with pictures
    rendered from the pack's own parts.

  The wardrobe window shows twelve choices (three by four) so a slot's eight things and "nothing" fit.
- **Holding tools** (2026-09-27, Manas: "holding the hoe and tools looks strange"). A carried tool keeps the angle the
  hand-made pose gives it (head up and forward at the side, the can hanging, the rod up), in the adventurer's hand. Only
  through the tool's own swing (dig, chop, swipe, hammer) does it follow the hand slot, turned so its blade leads the way
  the pack's weapons do (towards the slot's -x: `SwingTurn`, a half turn for the axe and hammer, a quarter turn for the
  hoe, sickle, pickaxe, shovel and net), and back after (`SwingHold`). Pouring, sowing and casting keep the tool's own
  angle; so does a tool held through a pick-up or a reach. The hoe rides across its back and the axe at its belt.
- **Tools in the pack's look** (2026-09-27, Manas: the tools and crafted things should match the theme; "why doesn't my
  axe look like the NPC's"):
  - the **axe is the pack's own one-handed axe**, the one the Woodcutter carries: taken from
    `Accessories/axe_1handed.fbx` at the villagers' scale (0.97 m), its colours read from the Barbarian's atlas into the
    mesh, held where the pack's hand slot holds it, in two pieces (steel head, handle with its grip; `KayKitAxeMesh` in
    `VillageBuilder.Crafted.cs`);
  - the **other tools are built in the axe's own language** (second pass, Manas: "the tools and things should be in the
    same theme as the axe"; `VillageBuilder.KitTools.cs`). Measured from the pack's weapons (`CharacterProbe`,
    `Library/CozyQuestMeshes/*.json`), the pack's rules are: a few chunky bevelled parts; faces shaded softly across turns
    of up to about 50 degrees and crisp beyond; each part painted from one swatch of the gradient atlas, light at its top
    and darker below; no fine detail. So:
    - **every handle is the axe's own handle** (its curved shaft, flared pommel, blue-grey wrapped grip and the band under
      the head), cut at the band (or at the grip for a short tool) and carried on as a wooden shaft of the same thickness
      to the length each tool needs, turned so its bow leans the way the tool leads (`KitHandle`);
    - **every head is built with `KitMesh`** (`Editor/Common/KitMesh.cs`: bevelled slabs and boxes, low-sided turned and tube
      shapes, crease shading, paint straight from the Barbarian's atlas swatches — steel 11, wood 13, grip 18, gold 17,
      bright steel 10, cream 25): a broad hoe blade tipped down like a 7, a thick curved pick, a pointed spade, a thick
      crescent sickle on a gold collar, a block hammer with a bright face, a gold-hooped net, a lantern with gold posts, a
      rod with a steel reel and gold guides, a tinned can with a gold band and rose;
    - the hotbar icons, the tools lying on the ground and the ones riding on the body are all built from the same meshes;
      `CozyQuest → Tools: render the lineup` (or `Library/CozyQuestToolPreview.request`) renders them all beside the
      pack's axe to `Library/CozyQuestToolLineup.png`.
- **Furnishings, goods and small things in the same look** (third pass, Manas: "and the things"): the 200 furnishings
  and the 69 goods are all drawn through the same few helpers (`FBox`, `FPlank`, `FLathe`, `FCyl`, `FBlob`, `FRod`…,
  `VillageBuilder.Furniture.cs`), so they were changed there, once: boxes are now chamfered like the pack's
  (`Sculpt.Chamfer`), turned parts have at most eight sides, every part is shaded light at its top and darker below
  (`Sculpt.Grade`), the meshes are crease-shaded (`Sculpt.crease` 50°), and the palette's woods, metals and stones are
  the pack's swatch colours (`FP`). The seed pouch, sack, fertiliser, logs and stone follow. Pictures are re-baked from
  the new models (`FurnitureDesigns` 7, `GoodsDesigns` 3).
- **Reaching and gestures** (2026-09-27, Manas: picking up and putting things away looked strange or did nothing, and
  so did putting a tool on the back). Laid over the clips, after the Animator, by a two-bone reach on the adventurer's
  arms (`AnimatedWanderer.Reach`):
  - changing tools, its right hand goes where the hand-made hand does: back over the shoulder to where the hoe rides, to
    the axe at the belt, and back, the tool turning to lie as it will ride there;
  - picking a thing up, it bends further than the pack's pick-up (the spine bends and turns the picking shoulder forward,
    and the body leans in by as much as the thing lies beyond its reach, up to 0.4 m) and its free hand (the left one
    when a tool is in the right) goes down to the thing itself, takes it, and carries it to the bag or to where it rides:
    the thing travels in the hand that is drawn (`VillagePlayer.HoldingPalm`);
  - using something (a chest, a station, a door, the well, the stall) puts a hand out to it (the pack's `Interact`);
    pulling a crop or lifting a furnishing plays the pick-up (`PlayerInteractor.Used`).
- **Animations** (`Assets/CozyQuest/Characters/Wanderer.controller`, built from the pack's clips):
  - stand, walk and run by pace (Idle, Walking_A, Running_A, sped to the game's 4.5 and 7.5 m/s);
  - **dig/till** (hoe, shovel, pickaxe): 2H_Melee_Attack_Chop;
  - **chop** (axe): 2H_Melee_Attack_Slice;
  - sickle and bug net: 1H_Melee_Attack_Slice_Horizontal;
  - hammer: 1H_Melee_Attack_Chop;
  - watering, sowing and fertiliser: Use_Item;
  - casting the rod: Throw, then 1H_Ranged_Aiming while fishing;
  - picking up, pulling a crop, lifting a furnishing: PickUp;
  - using a chest, a station, a door or the well: Interact;
  - in the air: Jump_Idle; seated: Sit_Chair_Idle (lifted so the hips meet the seat).

  Each action clip plays at the speed that fits the game's own action (a 0.6 s swing, a 1.3 s pour).
- **Three villagers from one model** (`Villagers` in the village; `VillageNpc`), each the KayKit Rogue with its atlas
  repainted (hair, skin, tunic and trim) and its own thing in hand, **borrowed from another KayKit character in the exact
  hand slot and pose that character holds it** (the Barbarian's axe and mug, the Mage's book; 2026-09-27, Manas: "the NPC
  holds the axe upside down" — it had the left-hand axe in its right hand, blade up). While they stand or walk, their
  carrying arm is held steady by a layer of their controller (`VillagerCarries`, `VillageNpc.carryLayer`): the axe as the
  pack's idle holds a weapon, forward at the side with the blade down (the walk alone swung it head down behind them), and
  the mug up in front, upright (the pack's idle tips a cup on its side). Gestures and sitting use the whole body.
  - **Baker**: blonde, red tunic, a mug; stands at the market stall and waves, cheers and offers.
  - **Scholar**: black hair, blue and mustard, a book; sits reading on the grass by the green.
  - **Woodcutter**: auburn, olive and brown, an axe; strolls a round between the workshop yard and the lane.

  They have no colliders, so they never block the wanderer or the checks.
- **Imported creatures** (`Imported creatures`; `AmbientCreature`):
  - a cat by the cottage, a dog in the yard, a wolf up on the north plateau, a slime by the mine: each idles and ambles
    round its spot;
  - an eagle circling over the highland.

  They are painted with the same storybook light, their normals smoothed on import to soften them. The village's own
  100 kinds of wildlife (`Wildlife`) are separate and unchanged.
- **Import rules** (`Editor/Import/CharacterImport.cs`): generic rigs, materials left to the builder, the 75 clips taken from
  `Rogue.fbx` only, cycles set to loop, Quaternius normals smoothed.

## How to use it

- Everything is built by **`CozyQuest → Install imported characters`** (or `Library/CozyQuestCharacters.request`), and
  again by every rebuild path (the wanderer, the golden-hour pass, Build), right after `InstallWildlife`. It rebuilds the
  puppet, both controllers, the materials, the recoloured atlases, the villagers and the creatures.
- **Back to the hand-made wanderer**: `CozyQuest → Wanderer: show the hand-made wanderer`;
  `…show the imported character` switches back. At run time, `AnimatedWanderer.show` does the same. Both wear the same
  wardrobe; the eight KayKit pieces show on the adventurer only (`WardrobeItem.puppetOnly`).
- **A new thing to wear on the adventurer**: in `BuildWardrobeCatalog` (`VillageBuilder.Wanderer.cs`), give an item
  `puppetParts` (parts to show: a head, hat, body, arms or cape; `BorrowedParts` in `VillageBuilder.Characters.cs` lists
  what the puppet carries, and more can be borrowed from any of the five models) and/or `puppetCells` with
  `puppetColours` (swatches to repaint). Add `wear.<id>` to all seven language files.
- **A different base look**: `PlayerModel` in `VillageBuilder.Characters.cs` (all five share the skeleton and the clips).
- **Another villager**: add a row to `looks` in `BuildVillagers` (which atlas swatches to repaint: 0 skin, 1 hair, 8 and
  9 the tunic and trim; which character's held piece to borrow, by its name in that character's file, such as the
  Barbarian's `1H_Axe` or `Mug`, the Knight's `Round_Shield`, the Mage's `Spellbook`; which carry layer, if any; where
  and how they spend the day).
- **Another tool**: author it in the held tool's space (the fist at y 0.06, the handle up +y, the head leading along +z,
  or +x for an axe-like one) with the `Kit…` colours and `KitWrap`/`KitCollar`, put it on the tool with `ToolPiece`, and
  give `SwingTurn` its lead.
- **Another clip for an action**: change `WandererActs` (the clip name as in the pack, and how long the game's action
  lasts). The Animator enters each action from any state on the `Act` trigger with the `Action` number
  (`AnimatedWanderer.Act`).
- Review: the play checks save close-ups to `Library/CozyQuestPoses/Puppet-*.png` (walking, running, each tool mid-swing,
  each villager and creature).

## Checks

`VillagePlayCheck.Characters.cs`, run in real frames with the starter checks (`Library/CozyQuestStarterCheck.request`)
and the full validation:

- the adventurer is what is drawn, on the portrait layer;
- walking and running play at the wanderer's pace with the feet striding;
- the hoe, axe, sickle, watering can and shovel each play their clip with the tool held in the puppet's hand all the way
  through, and the hand really moves;
- the hoe rides on the adventurer's back, is carried head up, and follows the hand through a dig;
- changing tools, the adventurer's hand reaches back to where the hoe rides and out to the axe at the belt (within 8 cm;
  the short arm stops just short of the middle of its back);
- the wanderer's axe is the Woodcutter's own (the same length), and its blade leads a chop;
- the Woodcutter never carries the axe head down or blade up, and the Baker's mug stays upright;
- picking up a thing lying as far as a dropped thing lands (1.05 m ahead, 30° to the other side), the free hand gets
  within 0.1 m of it and the thing rides in that hand;
- using the well puts a hand out to it, the hoe still carried;
- the wardrobe dresses it: a red flannel and blue trousers repaint it, a straw hat and glasses sit on its head, a hood,
  a knight's mail and cape, a rucksack, a wizard's hat and robe swap its parts;
- three villagers from one model differ in colour and held item, one strolls and one sits;
- the creatures are animated and moving.

Full validation on 2026-09-27: **519 checks, RESULT: PASS** (`Documentation/PlaytestReport.txt`). Review images:
`Documentation/ArtReview/Adventurer-reach-and-KayKit-tools.png` (a chop, the reach to the back, a pick-up, the reach
at the well, the Woodcutter and the Baker, and the tools' pictures),
`Documentation/ArtReview/Adventurer-dressed.png`, `Adventurer-tools.png`, `Adventurer-wardrobe.png`,
`Villagers-and-creatures.png`.

A note for code that reads the held tool: the hand-built rig poses the tool in its own (hidden) hand during
`VillagePlayer.Update`; `AnimatedWanderer` moves it into the adventurer's hand straight after (`VillagePlayer.Posed`) and
again after the Animator, so anything reading the tool's position in Update or LateUpdate finds it in the visible hand.
Checks that step `VillagePlayer.Move` by hand bypass this and test the hand-built rig itself.

## Limits

- The KayKit characters are chibi (a very big head, about 2.2 heads tall); this is the pack's style, not the five-head
  wanderer built on 2026-09-26, which is still in the project and can be switched back on.
- On the adventurer, shirts, trousers, boots and gloves change its colours, not its shape (the knight's, mage's and
  barbarian's outfits do change it). Gloves only recolour the Rogue's own arms. The eight KayKit pieces do not show on
  the hand-made wanderer. The bag straps and the seed pouch belong to the hand-made body and are not worn on the
  adventurer.
- No free clip is a real dig or a real pour: tilling uses a two-handed overhead chop, watering the pack's "use item".
  Action clips are sped up to the game's quick actions (the dig about 2.7 times).
- The adventurer's arms are short (chibi): reaching back for the hoe the hand stops up to 8 cm short, and a thing that
  lies far ahead (a dropped thing lands 0.85–1.05 m ahead) is reached by bending and leaning in (the feet slide a little
  with the lean), the thing rising the last few centimetres to meet the hand. The reach turns the upper arm and forearm
  only; the wrist keeps the clip's angle.
- The villagers' carrying arm is held still while they walk (no swing on that side).
- The village's own props, trees, cliffs and buildings keep their storybook look (they are built by about sixty separate
  model builders, not the shared furniture helpers); the tools, furnishings, goods and small things are in the pack's
  style. Crops keep their own organic look.
- Villagers and creatures follow set places and rounds; they do not path-find, talk, trade or react to the wanderer.
- The Quaternius animals are older, more angular models, softened on import; their colours were painted from the
  pack's preview picture because the files carry none.
- The new FBX files are about 100 MB together (KayKit keeps its 75 clips in each character file); `.gitattributes`
  sends `*.fbx` to Git LFS.
