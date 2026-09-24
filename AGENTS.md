# Working on CozyQuest

Instructions for any AI agent on this project (Claude Code, Astra, Cursor, Copilot, …).

## The one rule

1. **Start every session by reading `PROGRESS.md`.** It says what is done, what is in flight, and what is next.
   If the work changes visuals, read `Documentation/ART_DIRECTION.md` immediately afterwards.
2. **End every session by updating `PROGRESS.md`.** Move finished items to Done, add a Changelog row with today's date and your name, and set `Last updated` / `Last updated by`.

If you skip step 2, the next agent starts blind.

## Project

CozyQuest ("Willowmere") is a cozy exploration/farming game in Unity 6000.4.10f1 with URP and the new Input System.

- `Assets/Scenes/SampleScene.unity` — the whole playable scene. Ready to Play, no generator step needed.
- `Assets/CozyQuest/Scripts/` — runtime: player motor, camera, HUD, procedural animation, footstep audio.
- `Assets/CozyQuest/Editor/` — `VillageBuilder*.cs` (scene generator, split by area), `Sculpt.cs` (vertex-coloured
  modelling kit for props, crops and tools), `VillageShots.cs` (art review renders), `VillagePlayCheck.cs` (automated play test).
- `Assets/CozyQuest/Materials/`, `Meshes/` — original local art.
- `START_HERE.md` — how a human plays and edits the village.
- `Documentation/PlaytestReport.txt` — the last validation result.
- `Documentation/ART_DIRECTION.md` — approved visual target and rules for visual changes. Read it before changing scene art.

## Conventions

- Namespace `CozyQuest` for runtime, `CozyQuest.Editor` for editor code. Classes are `sealed` unless there is a reason not to be.
- The existing code is compact: short members, expression bodies, few comments. Match it.
- Art is generated locally today: meshes and materials are built by `VillageBuilder`, audio is synthesized at runtime.
  On 2026-09-24 Manas also approved **legally licensed external models** (CC0, or a purchased licence such as Synty).
  Follow "Third-party assets" in `Documentation/ART_DIRECTION.md` before importing anything, and keep the licence with it.
- New props are modelled with `Sculpt` and drawn with the `Storybook craft` / `Storybook foliage` materials:
  colour in the vertices, one mesh and one draw call per prop. Avoid new primitive-per-part props.
- Nothing is generated at game start. The scene is real, editable objects.
- Docs in this repo are written in English.

## Performance

This is a stylised village drawn with hundreds of small objects, so **draw calls are the budget that
bites first**, not triangles. Before adding scenery, bake repeated detail into shared cluster meshes at
build time rather than making one GameObject per blade, leaf or lump, and leave shadow casting off for
anything too small to read as a shadow from the elevated camera. The play check caps the scene at 900
renderers and 550 shadow casters.

The camera is a perspective view about 40 m from the wanderer, so the URP shadow distance is 80 m. Do not
cut it back below the camera distance or shadows vanish around the player.

## Seeing a change from outside Unity

The open editor watches `Library/` for request files: `CozyQuestLook.request` re-applies the golden hour art,
`CozyQuestShots.request` renders review views to `Library/CozyQuestShots/*.png` (look at them), and
`CozyQuestCheck.request` runs the play validation, `CozyQuestAudio.request` rebuilds the sound bank and ground map, `CozyQuestWanderer.request`
rebuilds the character, wardrobe and HUD, `CozyQuestUi.request` plays the scene and screenshots the HUD, bag and wardrobe to
`Library/CozyQuestUi/`, and `CozyQuestPose.request` renders the wanderer's tool poses
to `Library/CozyQuestPoses/` with a clipping report. After editing scripts, give Unity a few seconds in front to recompile
before queuing a request, or the request runs the old code. Scripts recompiled during Manas's Play session reset
non-serialized state; `VillageSounds` rebuilds its voices after that, but other components may not. **The editor only ticks while it has focus**, so a queued
request waits until Unity is the front window. Do not keep pulling focus if Manas is using the machine.

## Keys and windows

- Every key the player can change is a `Control` in `VillageKeys`. Build an action with `VillageKeys.Button(...)`
  (or `VillageKeys.Follow` for one binding of a composite) so it follows Settings; never hard-code a key. Write key
  names into player-facing text as `{Use}`, `{Tool}`… and show it through `VillageKeys.Say`.
- Ignore key presses while `VillageKeys.Listening` (Settings is waiting for a new key).
- A window over the game implements `IVillageWindow`, registers with `VillageWindows`, and calls
  `VillageWindows.Opening(this)` before it opens, so only one is ever open.
- The play check calls `SettingsWindow.UseDefaultsForNow()`: it presses the default keys at default volumes and never
  saves over what Manas set.

## Saved arrays of tools

`ToolStack` is a plain serializable class, and Unity cannot save an empty entry in a `ToolStack[]`: a null is saved
as a default stack, which is a hoe. Never pad `PlayerToolbelt.items` or `backpackItems` in the editor; save only
real stacks, with no gaps. The toolbelt pads the quick slots to ten, and empties the backpack, when the game starts.

## Crops

Every crop a meadow plot can grow is a `CropType` in `Assets/CozyQuest/Crops/Crop catalogue.asset`, built by
`VillageBuilder.Crops.cs` (menu `CozyQuest → Rebuild crop catalogue`; the wanderer rebuild does it too). To add or
change one, edit its line in `CropSpecs()`: an id that never changes (saved seed pouches and plots refer to it), a
title (the name in the bag), what is picked and how it grows, and its colours. Its models and its icon are made from
those. Item pictures for the hotbar and the bag come from `ItemIcons` (`Crops/Item icons.asset`); a slot's `Icon`
has one `Picture` and a `Badge` for the crop a seed pouch grows.

## Before you say a change works

Run `CozyQuest → Validate playable village` in Unity with `SampleScene` open and the Game view focused. It runs a short Play test and writes `Library/CozyQuestValidation.txt`. If you touched gameplay, append the result to `Documentation/PlaytestReport.txt`.

`CozyQuest → Build starter village` **overwrites hand edits** inside the Willowmere Village hierarchy. Only run it when you mean to reset the layout.

## Git

Work happens on `phase-1`. `main` and `develop` also exist. Commit only when Manas asks.
