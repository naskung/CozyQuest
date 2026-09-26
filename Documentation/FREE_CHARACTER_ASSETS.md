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
  through a swing (dig, chop, swipe, hammer) does it follow the hand slot, turned so its blade leads (`SwingTurn`), and
  back after (`SwingHold`). Pouring, sowing and casting keep the tool's own angle. While tools change hands it is held as
  carried. The hoe rides across its back and the axe at its belt.
- **Animations** (`Assets/CozyQuest/Characters/Wanderer.controller`, built from the pack's clips):
  - stand, walk and run by pace (Idle, Walking_A, Running_A, sped to the game's 4.5 and 7.5 m/s);
  - **dig/till** (hoe, shovel, pickaxe): 2H_Melee_Attack_Chop;
  - **chop** (axe): 2H_Melee_Attack_Slice;
  - sickle and bug net: 1H_Melee_Attack_Slice_Horizontal;
  - hammer: 1H_Melee_Attack_Chop;
  - watering, sowing and fertiliser: Use_Item;
  - casting the rod: Throw, then 1H_Ranged_Aiming while fishing;
  - picking up: PickUp;
  - in the air: Jump_Idle; seated: Sit_Chair_Idle (lifted so the hips meet the seat).

  Each action clip plays at the speed that fits the game's own action (a 0.6 s swing, a 1.3 s pour).
- **Three villagers from one model** (`Villagers` in the village; `VillageNpc`), each the KayKit Rogue with its atlas
  repainted (hair, skin, tunic and trim) and its own thing in hand:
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
- **Import rules** (`Editor/CharacterImport.cs`): generic rigs, materials left to the builder, the 75 clips taken from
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
  9 the tunic and trim; what to hold; where and how they spend the day).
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
- the wardrobe dresses it: a red flannel and blue trousers repaint it, a straw hat and glasses sit on its head, a hood,
  a knight's mail and cape, a rucksack, a wizard's hat and robe swap its parts;
- three villagers from one model differ in colour and held item, one strolls and one sits;
- the creatures are animated and moving.

Full validation on 2026-09-27: **514 checks, RESULT: PASS** (`Documentation/PlaytestReport.txt`). Review images:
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
- Switching tools and picking up are shown by the clip and the tool changing hands; the hand-made wanderer's reach to the
  back or the belt is not re-created on the puppet. A thing being picked up still travels to the hand-made hand's
  (unseen) position.
- Villagers and creatures follow set places and rounds; they do not path-find, talk, trade or react to the wanderer.
- The Quaternius animals are older, more angular models, softened on import; their colours were painted from the
  pack's preview picture because the files carry none.
- The new FBX files are about 100 MB together (KayKit keeps its 75 clips in each character file); `.gitattributes`
  sends `*.fbx` to Git LFS.
