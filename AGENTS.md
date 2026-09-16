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
- `Assets/CozyQuest/Editor/` — `VillageBuilder.cs` (scene generator), `VillagePlayCheck.cs` (automated play test).
- `Assets/CozyQuest/Materials/`, `Meshes/` — original local art.
- `START_HERE.md` — how a human plays and edits the village.
- `Documentation/PlaytestReport.txt` — the last validation result.
- `Documentation/ART_DIRECTION.md` — approved visual target and rules for visual changes. Read it before changing scene art.

## Conventions

- Namespace `CozyQuest` for runtime, `CozyQuest.Editor` for editor code. Classes are `sealed` unless there is a reason not to be.
- The existing code is compact: short members, expression bodies, few comments. Match it.
- **All art must be original and generated locally.** No downloaded, paid, or AI-image assets. Meshes and materials are built in `VillageBuilder.cs`; footstep audio is synthesized at runtime.
- Nothing is generated at game start. The scene is real, editable objects.
- Docs in this repo are written in English.

## Performance

This is a stylised village drawn with hundreds of small objects, so **draw calls are the budget that
bites first**, not triangles. Before adding scenery, bake repeated detail into shared cluster meshes at
build time rather than making one GameObject per blade, leaf or lump, and leave shadow casting off for
anything too small to read as a shadow from the elevated camera. The play check caps the scene at 900
renderers and 550 shadow casters.

## Before you say a change works

Run `CozyQuest → Validate playable village` in Unity with `SampleScene` open and the Game view focused. It runs a short Play test and writes `Library/CozyQuestValidation.txt`. If you touched gameplay, append the result to `Documentation/PlaytestReport.txt`.

`CozyQuest → Build starter village` **overwrites hand edits** inside the Willowmere Village hierarchy. Only run it when you mean to reset the layout.

## Git

Work happens on `phase-1`. `main` and `develop` also exist. Commit only when Manas asks.
