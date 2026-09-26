# Free character assets

Handoff for any AI agent or developer. Added 2026-09-27 by Claude Code at Manas's request: find free, commercially
usable, clearly licensed character models (Unity Asset Store, Kenney, itch.io or official sources only; no ripped,
trial or unclear files; nothing bought), a stylized low-poly fantasy look that reads from the isometric camera and sits
in the warm village, and hook them up to the game.

## What was chosen, and why

| Pack | Author | Source | Licence | What it has | Used for |
|---|---|---|---|---|---|
| **KayKit Character Pack: Adventurers 1.0** | Kay Lousberg | [GitHub (official)](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) · [itch.io](https://kaylousberg.itch.io/kaykit-adventurers) | **CC0 1.0** (`LICENSE.txt` in the pack) | 5 characters (Knight, Barbarian, Mage, Rogue, Rogue Hooded) on **one shared rig**; **75 animations** (checked in the file: Idle, Walking A/B/C, Running A/B, 1H/2H melee chop, slice, stab, Use_Item, Interact, PickUp, Throw, Sit_Chair, Sit_Floor, Lie, Jump, Cheer, Block, Dodge, Death…); hand slots (`handslot.l/.r`) for holding things; 25+ accessories; one gradient atlas per character | The wanderer (Rogue Hooded) and three villagers (Rogue) |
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

- **The wanderer is shown as the KayKit hooded Rogue** (`Wanderer puppet` under the player's model, about 1.7 m), with
  the storybook light (`CozyQuest/Storybook textured`: the village's own wrap, rim, fog, shadows and occlusion on the
  pack's atlas). The hand-built rig still runs underneath, unseen, for everything the game measures (tool timing,
  reach, picking up, the play checks), so no gameplay changed. `AnimatedWanderer` (on the player) drives the puppet's
  Animator from the wanderer's state and puts the held tool in the puppet's right hand slot every frame, the hoe across
  its back and the axe at its belt.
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
- **Back to the hand-made wanderer** (and its wardrobe): `CozyQuest → Wanderer: show the hand-made wanderer`;
  `…show the imported character` switches back. At run time, `AnimatedWanderer.show` does the same.
- **Another KayKit character as the wanderer**: set `PlayerModel` in `VillageBuilder.Characters.cs` to `Knight`,
  `Barbarian` or `Mage` (all share the skeleton and the clips) and use its atlas.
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
- the hoe rides on the adventurer's back;
- three villagers from one model differ in colour and held item, one strolls and one sits;
- the creatures are animated and moving.

## Limits

- The KayKit characters are chibi (a very big head, about 2.2 heads tall); this is the pack's style, not the five-head
  wanderer built on 2026-09-26, which is still in the project and can be switched back on.
- The **wardrobe** (hats, shirts, trousers, shoes, gloves, bags) dresses the hand-made wanderer only; while the adventurer
  shows, the wardrobe window still works (bag sizes still count) but the clothes do not appear on it.
- No free clip is a real dig or a real pour: tilling uses a two-handed overhead chop, watering the pack's "use item".
  Action clips are sped up to the game's quick actions (the dig about 2.7 times).
- Switching tools and picking up are shown by the clip and the tool changing hands; the hand-made wanderer's reach to the
  back or the belt is not re-created on the puppet. A thing being picked up still travels to the hand-made hand's
  (unseen) position.
- The seed pouch on its strap belongs to the hand-made body and is hidden on the adventurer.
- Villagers and creatures follow set places and rounds; they do not path-find, talk, trade or react to the wanderer.
- The Quaternius animals are older, more angular models, softened on import; their colours were painted from the
  pack's preview picture because the files carry none.
- The new FBX files are about 100 MB together (KayKit keeps its 75 clips in each character file); `.gitattributes`
  sends `*.fbx` to Git LFS.
