# CozyQuest — Progress

**Read this first. Update it last.** This is the shared state file for every AI agent and for Manas.

- Last updated: 2026-09-16
- Last updated by: Claude (Claude Code)
- Active branch: `phase-1` (other branches: `main`, `develop`)
- Unity: 6000.4.10f1, URP 17.4.0, Input System 1.19.0
- Current milestone: **M1 — Playable exploration slice**
- Status: **Done and validated.** Not yet merged to `main`.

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

### In progress

- (nothing)

### Next up

- [ ] Decide the M2 scope with Manas before writing code
- [ ] Merge `phase-1` into `develop` / `main`

---

## Known limitations (intentional for M1)

- Exploration progress resets every Play session — no save system yet.
- Crop beds and the cottage are scenery only. No interaction.
- Single player. `VillagePlayer` is per-character with its own camera and model, so a second input source can drive a second instance later, but no co-op wiring exists.
- No farming, crafting, construction, combat, NPCs, dialogue, day/night cycle, or inventory.
- Character is built from primitives with a procedural rig. No imported skinned mesh or Animator.

---

## Backlog (not started, not scheduled)

Farming · Crafting · Construction · Combat · Local or online co-op · Save/load · NPCs and dialogue · Day/night and seasons · Inventory and UI beyond the HUD

---

## Changelog

Newest first. One line per session. Add an entry whenever you change the project.

| Date | By | What changed |
|---|---|---|
| 2026-09-16 | Astra | Running, procedural walk animation, footstep audio, wall recoil, camera look-ahead, `START_HERE.md`, validation report (commit `4f5ce5c`) |
| 2026-09-15 | Astra | Village builder, materials, meshes, player motor, camera, HUD, first play check (commit `b7053a5`) |
| 2026-09-15 | Manas | Unity project initialized (commit `5d2dea0`) |
