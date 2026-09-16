# CozyQuest — Progress

**Read this first. Update it last.** This is the shared state file for every AI agent and for Manas.

- Last updated: 2026-09-16
- Last updated by: Claude (Claude Code)
- Active branch: `phase-1` (other branches: `main`, `develop`)
- Unity: 6000.4.10f1, URP 17.4.0, Input System 1.19.0
- Current milestone: **M1 — Playable exploration slice**
- Status: **Feature-complete.** The cottage is now a real walk-in building; that and the living-meadow
  pass still need a play-mode validation run — see In progress. Not yet merged to `main`.

## Shared documentation

- `START_HERE.md` — beginner play and scene-editing instructions.
- `Documentation/PlaytestReport.txt` — latest automated and live validation evidence.
- `Documentation/ART_DIRECTION.md` — approved visual target, implementation rules, and next art-pass priorities.
- `AGENTS.md` — mandatory handoff procedure for any AI or developer.

---

## Current milestone: M1 — Playable exploration slice

Goal: open `Assets/Scenes/SampleScene.unity`, press Play, and walk around Willowmere village with no generator step.

### Done

- [x] Editable village baked into `SampleScene` (cottage, kitchen garden, old forest mine, meadow, trees)
- [x] Character motor — `Assets/CozyQuest/Scripts/VillagePlayer.cs`
      WASD + arrow keys, camera-relative. Walk 4.5 u/s, run 7.5 u/s on either Shift.
      Smooth accel (24) / braking (30), normalized diagonals, `R` respawns.
- [x] Procedural character animation — `Assets/CozyQuest/Scripts/VillageWalkAnimation.cs`
      Leg/arm rig, gait phase, idle breathing, wall recoil, pooled dust puffs.
- [x] Footstep audio, generated at runtime — `Assets/CozyQuest/Scripts/VillageFootstepAudio.cs`
      8 variations, no imported audio files.
- [x] Follow camera with look-ahead — `Assets/CozyQuest/Scripts/VillageCamera.cs`
- [x] Exploration HUD / 3-landmark checklist — `Assets/CozyQuest/Scripts/VillageHud.cs`
- [x] Collision: cottage walls, fence rails, tree trunks, meadow boundary all block
- [x] Editor tooling
      `CozyQuest → Build starter village` (`Editor/VillageBuilder.cs`) — regenerates the village, overwrites hand edits
      `CozyQuest → Validate playable village` (`Editor/VillagePlayCheck.cs`) — automated play test
- [x] Validation run: 45/45 PASS, plus a live Game-view check — `Documentation/PlaytestReport.txt`
- [x] All art is original and local. No downloaded or paid assets.

**Living meadow pass (2026-09-16)**

- [x] Shared wind field — `Assets/CozyQuest/Scripts/VillageWind.cs`
      Gust fronts travel downwind across the map; one `LateUpdate` drives every plant.
- [x] Per-plant bend — `Assets/CozyQuest/Scripts/VillageSway.cs`
      278 sway points in the scene: 87 grass patches, 30 bushes, 45 tree crowns, 68 wildflowers, 48 crops.
      Stiffness is graded — grass leans 3–24 degrees, a tree crown barely 2.
- [x] Drifting leaves — `Assets/CozyQuest/Scripts/VillageLeafDrift.cs`
      34 pooled leaves recycled upwind around the wanderer, riding the same gusts as the grass.
- [x] Generated grass tuft and leaf meshes, double-sided, origin at the base so they bend from the root.
- [x] Broadleaf tree canopies replace the cone crowns on every third tree.
- [x] Fallen leaf litter, densest near the treeline.
- [x] New materials: Grass, Grass light, Grass dry, Bush, Leaf drift.
- [x] Nothing new carries a collider — scene collider counts are unchanged (97 box, 46 capsule).

**Ground cover (2026-09-16, same day)**

The meadow floor was one flat 48x48 box in a single green, which read as felt. Added, all baked into
ten map-wide meshes so the whole pass costs ten draw calls:

- [x] ~1,000 irregular colour shards a centimetre above the meadow, in moss, light green and dry gold.
      This is what stops the ground reading as a flat plane; the geometry on top is the garnish.
- [x] ~170 worn-earth shards that follow the stepping stones, so the lane has a trodden verge.
- [x] ~3,400 ankle-high grass tufts, about 2.2 per square metre, in three shades.
- [x] ~350 pebbles and loose stones, gathering along the lanes and out toward the mine workings.
- [x] `Shard()`, `Pebble()` and `GroundBlades()` build these; `MeshFrom` now switches to a 32-bit index
      buffer when a mesh passes 65,000 vertices, which the map-wide grass carpet does.
- [x] None of it sways, casts a shadow, or carries a collider. Ground cover is scenery only.

Cost: +10 renderers (816 -> 826, budget 900) and about 4.5 MB of generated mesh assets.

**Draw-call fix (2026-09-16, same day)**

The first version of the meadow shipped one GameObject per blade-cluster and ran at roughly
5,200 draw calls a frame. Manas reported lag. What changed:

- [x] Undergrowth is baked into shared cluster meshes at build time, not assembled from primitives.
      A grass patch is ~6 tufts in one mesh (6 variants), a bush is ~6 lumps in one mesh (4 variants),
      a broadleaf canopy is one mesh (4 variants), and all fallen leaves of one colour are a single
      map-wide mesh. 668 renderers became 104.
- [x] `Blob()` replaces Unity's 768-triangle sphere primitive for foliage — 48 faceted triangles,
      which also suits the village's hand-built look better.
- [x] Shadow casting off for grass, litter, wildflowers and crops. They are too small to read as
      shadows from the elevated camera and were 40% of the shadow map.
- [x] `PC_RPAsset`: shadow cascades 4 → 2, shadow distance 50 → 35, soft shadow quality High →
      Medium. The camera is orthographic and sees about 38x22 units, so four 50-metre cascades were
      re-drawing every caster four times for detail the screen cannot resolve.
- [x] `VillageSway` uses one `SetLocalPositionAndRotation` instead of two transform writes.
- [x] Two new play checks cap renderers at 900 and shadow casters at 550, so this cannot regress quietly.

| | before the meadow | first version | now |
|---|---|---|---|
| Renderers | 724 | 1,368 | **816** |
| Shadow casters | 724 | 956 | **414** |
| Shadow cascades | 4 | 4 | **2** |
| Approx. draw calls | ~3,600 | ~5,200 | **~1,650** |

The village now draws in roughly half the calls it did before any of this was added.

**Walk-in cottage (2026-09-16, same day)**

Entering the cottage used to press `E`, teleport the character to a second room built alongside the
house, and switch the exterior off. Manas saw it as warping somewhere else. The house is now one
real building that you walk into.

- [x] `BuildHouse` builds a hollow shell: footing, wooden floor, back and left plaster walls, two
      front wall segments either side of a 1.3 m doorway, and a header over it. The second
      `Cottage interior` room is gone; there is only one cottage in the scene.
- [x] Furniture, hearth, chimney breast, shelf, table, bench and hanging lamp sit on the real floor.
      The line from the doorway to the hearth is kept clear so walking in is never blocked.
- [x] `Assets/CozyQuest/Scripts/BuildingCutaway.cs` — a per-building cutaway. While somebody stands
      inside its room box, the roof, chimney and the two walls facing the camera fade out over a third
      of a second and fade back on the way out. It lives on the building, not on the player, so a second
      house will never dissolve when you enter the first.
- [x] Hidden walls switch to `ShadowsOnly` instead of turning off, so the cottage's shadow on the
      meadow never pops while you are indoors.
- [x] URP transparency is set up properly (`_Surface`, `_SrcBlend`/`_DstBlend`, `_ZWrite`, queue), and
      the opaque materials are swapped back in the moment the building is whole again. The old cutaway
      only animated the alpha channel, which a URP opaque material ignores.
- [x] `Assets/CozyQuest/Scripts/HingedDoor.cs` — `E` swings the oak door on its hinge and nothing else.
      Shut, its leaf blocks the doorway; open, you walk through under your own feet. Deleted:
      `CottageCutaway.cs` and `CottageDoorInteraction.cs`, the two scripts that did the teleporting.
- [x] `PlayerInteractor` re-reads the prompt each frame, so it flips from "open" to "close" as the door swings.
- [x] `CozyQuest → Rebuild cottage` (was `Install cottage interaction`) regenerates the cottage alone
      and strips the missing-script leftovers, so the village does not have to be reset for a cottage change.
- [x] Play checks rewritten: the entry test now measures the largest single-frame step while walking in,
      which fails if anything ever teleports the character again.

Cost: about +8 renderers. Two steps up to the threshold (0.26 m then 0.24 m) stay inside the character
controller's 0.3 m step height.

### In progress

- [ ] **Bake the new cottage into the scene.** `Library/CozyQuestCottage.request` is waiting: the next
      time Unity has focus and reloads, it runs `CozyQuest → Rebuild cottage` by itself and saves. Until
      then `SampleScene` still holds the old teleporting cottage and two missing-script objects. The menu
      item does the same thing by hand.
- [ ] **Re-run `CozyQuest → Validate playable village`.** Both assemblies compile clean against Unity's
      own Roslyn, but the play-mode suite needs the editor (it drives a real Input System keyboard), so it
      could not be run headlessly. Checks were added for the wind, grass, leaves, the renderer/shadow
      budgets, and now the walk-in cottage.
- [ ] Confirm with Manas that the meadow now runs smoothly. If it still does not, the next levers are
      the grass patch count (`BuildUndergrowth`, currently 87) and turning the bushes' shadows off.
- [ ] **Run `CozyQuest -> Build starter village`.** The ground cover pass is written and compiles, but
      Manas had the editor open so it could not be baked into the scene from batch mode. Until that menu
      item is clicked, `SampleScene` still has the old bare meadow floor.

### Next up

- [ ] Decide the M2 scope with Manas before writing code
- [ ] Merge `phase-1` into `develop` / `main`

---

## Known limitations (intentional for M1)

- Exploration progress resets every Play session — no save system yet.
- Crop beds are scenery only. The cottage can be walked into and its door opens, but there is nothing to do inside yet.
- Single player. `VillagePlayer` is per-character with its own camera and model, so a second input source can drive a second instance later, but no co-op wiring exists.
- No farming, crafting, construction, combat, NPCs, dialogue, day/night cycle, or inventory.
- The wind is decorative. It bends plants and carries leaves but does not affect the player or gameplay.
- There is no wind ambience sound yet. Footsteps are still the only audio.
- Character is built from primitives with a procedural rig. No imported skinned mesh or Animator.

---

## Backlog (not started, not scheduled)

Farming · Crafting · Construction · Combat · Local or online co-op · Save/load · NPCs and dialogue · Day/night and seasons · Inventory and UI beyond the HUD · Wind ambience audio · Grass that parts as the player walks through it

---

## Changelog

Newest first. One line per session. Add an entry whenever you change the project.

| Date | By | What changed |
|---|---|---|
| 2026-09-16 | Claude | Walk-in cottage: hollow house, per-building soft cutaway, hinged door on `E`, cottage teleport deleted |
| 2026-09-16 | Codex | Added `Documentation/ART_DIRECTION.md`: original warm fantasy-village visual target, reference boundaries, and next art-pass priorities |
| 2026-09-16 | Claude | Ground cover: colour shards, worn earth along the lane, ankle-high grass, pebbles. 10 draw calls |
| 2026-09-16 | Claude | Draw-call fix: undergrowth baked into shared cluster meshes, foliage shadows trimmed, 2 shadow cascades. 5,200 → ~1,650 draws |
| 2026-09-16 | Claude | Living meadow: wind field, swaying grass and foliage, broadleaf canopies, leaf litter, drifting leaves; new play checks |
| 2026-09-16 | Astra | Running, procedural walk animation, footstep audio, wall recoil, camera look-ahead, `START_HERE.md`, validation report (commit `4f5ce5c`) |
| 2026-09-15 | Astra | Village builder, materials, meshes, player motor, camera, HUD, first play check (commit `b7053a5`) |
| 2026-09-15 | Manas | Unity project initialized (commit `5d2dea0`) |
