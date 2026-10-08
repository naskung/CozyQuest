# OpenGameArt sound packs (CC0)

Fighting sounds (added 2026-10-08): blades through the air and landing, metal on bone, spells, and the creatures' voices.
Three packs by **rubberduck** on OpenGameArt, each released under **Creative Commons 0** (public domain): free to use in a
game that is sold, no credit required (given here with thanks). The licence was read on each pack's own page
("License(s): CC0") on 2026-10-08; the packs hold only sound files.

| Pack | Page | Used for (set: source files) |
|---|---|---|
| 80 CC0 RPG SFX | https://opengameart.org/content/80-cc0-rpg-sfx | Swing blade: `blade_01–03`, `metal_02–03`; Clang: `metal_01`; Magic cast: `spell_01–02`; Magic hit: `spell_fire_07`, `spell_fire_06`, `spell_fire_01` (the first 0.6 s); Slime hurt: `creature_slime_02–04`; Slime die: `creature_slime_01`; Monster hurt: `creature_hurt_01–02`; Monster die: `creature_die_01`; Monster growl: `creature_monster_01–02` |
| 80 CC0 creature SFX | https://opengameart.org/content/80-cc0-creature-sfx | Monster hurt: `grunt_01`, `grunt_03–05`; Monster die: `grunt_02`; Monster growl: `monster_02–03`; Slime die: `spit_02`; Squeak: `cute_02–03` |
| 75 CC0 breaking/falling/hit SFX | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | Hit blade: `bfh1_hit_04`, `_05`, `_08`, `_09`; Clang: `bfh1_metal_hit_01–03` |

The files in `Audio/` are cut from the packs' files with `Documentation/Tools/cut_sounds.py`: made mono, started at the
blow, trimmed, faded and levelled to a peak. `manifest.json` lists which files make up each set; `VillageBuilder.Audio`
loads them into the sound bank (`Sfx.SwingBlade`, `HitBlade`, `Clang`, `MagicCast`, `MagicHit`, `SlimeHurt`, `SlimeDie`,
`Squeak`, `MonsterHurt`, `MonsterDie`, `MonsterGrowl`). The packs' other files were not imported.
