# Wildlife behaviour

This is the handoff for the light-weight wildlife simulation. It makes the world feel responsive without running a
full off-screen ecosystem. Only the handful of creatures currently spawned around the player think or move.

## What exists

- `Wildlife.Alert(position, radius, stimulus)` is the shared entry point for any event that should be noticed.
  `ChoppableTree` and `ChunkTree` call it on every successful axe blow and again when a tree starts to fall.
- Songbirds remember a local point on their selected village tree crown. `VillageSway` moves the crown, so the perched
  bird moves with it. Losing that crown makes the bird take off.
- Bird, insect and small-animal reactions are temporary. They flee from the source and later resume their normal
  movement, so an axe does not permanently empty an area.
- `CreatureType.instinct` describes a creature's survival role: `Ambient`, `Skittish`, `Forager`, `Prey`, or
  `Predator`. The current catalogue marks rabbits, squirrels, mice, frogs and toads as prey; hedgehogs and turtles as
  foragers; and the fox as a predator. A fox chases nearby prey only while the player is not too close. Reaching prey
  makes it leave the active area cleanly; there is no gore or loot system here.

## Ground and obstacles

Creatures are drawn without colliders, so `Wildlife` keeps them honest itself (2026-09-26):

- **Standing on things.** `SurfaceAt(point)` is the top of whatever is under a point: the ground, a floor or deck with a
  collider, or the pond's raised muddy bank (`FishingWater.BankHeight`, which has no collider and follows the profile
  the builder models). Rabbits, squirrels, hedgehogs, foxes, frogs and the rest spawn, hop and walk at that height,
  never at a fixed ground level, so they no longer sink into the bank or a path.
- **Not walking through things.** `CanWalk` sweeps a capsule the creature's own size (from its model and drawn scale)
  along a hop or a walk before it starts, and refuses water, unloaded ground and the wild bushes. `Walk` sphere-casts
  every step and stops short of anything solid, and the creature chooses again. Fleeing tries straight away, then
  45, 90 and 135 degrees round to either side. A fox gives up on prey behind a fence or a wall for a few seconds.
- **Flying clear.** A bird's flight arc is checked in six pieces; one that would pass through a roof or a wall is flown
  higher, and failing that the bird goes somewhere else (landing in a tree's crown is fine: crowns have no collider).
  Butterflies, bees, moths, fireflies and dragonflies (`Drift`) never step into something solid and never below the
  ground; soaring birds climb over what is in their circle.
- **Appearing somewhere clear.** A ground creature is only placed where a body its size would touch nothing solid
  (`Clear`), whatever chose the spot (a flower, a tree's foot, the ring round the wanderer).
- **Fish stay in the water.** A new goal is only taken if the straight way to it stays inside the pond, clear of its
  bank.
- The play check watches every ground creature and fish each frame, by the pond and while a rabbit runs from a noise
  straight at the garden hedge with a fox behind it: none may be under the surface it stands on, inside something
  solid, or out of the water (`Wildlife.Misplaced`).

## Why this is not a world-wide simulation

The 512 m world streams chunks around the player. Wildlife is rendered with `Graphics.RenderMesh`, not one GameObject
per creature, so the behaviour loop is intentionally limited to the currently live creatures. No animal is simulated
inside unloaded chunks, and no predator population is calculated in the background. This keeps the system cheap enough
for play while allowing future game systems to use the same alert API.

## Adding a creature

1. Add the species in `VillageBuilder.Wildlife.cs` through `Wild(...)` and choose a `CreatureInstinct`.
2. Rebuild the creature catalogue with **CozyQuest > Rebuild creature catalogue** if the data needs to be serialized
   into `Creature catalogue.asset` immediately. Runtime fallback keeps the current fox and prey roles working with an
   older asset.
3. Add the behaviour to `Wildlife.Step` only when it needs a movement the existing `CreatureMove` values cannot express.
4. Update this file, `PROGRESS.md`, and the play check when the player can observe a new interaction.

## Calls (2026-09-26)

`Wildlife.AnimalCall` plays a creature's call from where it is, through the shared voice pool (never an
`AudioSource` per creature), with its own cooldown and hours: songbirds by day; crows, magpies and jays caw; wood
pigeons and turtle doves coo; the woodpecker drums; mallards and swans quack; owls hoot and frogs and toads croak after
dark; the fox barks at night; squirrels chatter; cicadas buzz on summer days; crickets and grasshoppers chirp at dusk
and at night; bees hum; now and then a pond fish jumps. A startled bird's wings rush. After dark a bed of crickets
takes over from the meadow's daytime ambience (`VillageSounds`). Every recording is CC0 and credited in
`Assets/CozyQuest/Imported/Freesound/README.md`.

## The homestead and wildlife (2026-09-26)

- A birdhouse, birdbath, hedge border or garden statue (`Area.Birds`) draws songbirds: half the time a songbird that
  appears near the wanderer lands round one of them (`Wildlife.Drawn`). A beehive, a stone brazier or a pollinator
  house (`Area.Insects`, `Area.Pollinate`) draws butterflies, moths and bees the same way.
- A scarecrow or a wind spinner (`Area.Guard`) keeps songbirds off the ground round it, and the crops there come a
  little better.
- Fresh from a wash or a bath (the `Fresh` buff), the wanderer can come twice as close before anything takes fright.

## Current limits and next steps

- Village tree crowns have individual transforms, so birds can perch and sway on them. Wild chunk trees are combined
  into a chunk mesh; birds can still fly through the streamed world, but cannot yet attach to an individually swaying
  wild branch. Add a virtual perch point to `ChunkTree` before claiming that feature for forest trees.
- The existing predator is a fox. A future wolf, tiger or similar large hunter should use `Predator`, a larger notice
  radius, a territory/home point, hunger cooldown, and an authored prey list rather than hard-coded species names.
- AI actors and multiplayer can call `Wildlife.Alert` exactly as tools do. The reaction is position based, so it works
  for any settler, player or falling prop.
- Hedgehogs, rabbits, mice, lizards, turtles, bats and most insects are silent: add a call to `Wildlife.AnimalCall`
  (and a sound set) before giving them one.

## Validation

The full Unity play-mode suite passed with 401 checks on 2026-09-25. It verifies the fox, rabbit and hedgehog roles,
then releases a sparrow beside a tool-impact alert and confirms that wildlife notices it. The normal village, farming,
economy, save/load and streamed-world checks also pass in that run.
