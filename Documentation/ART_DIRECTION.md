# CozyQuest Art Direction

**Read this after `PROGRESS.md` and before changing visuals.**

## Approved visual target

CozyQuest should grow toward an **original, warm fantasy-village diorama**: a three-dimensional,
elevated camera view with a hand-crafted, low-poly feel. The supplied visual reference establishes
the mood and quality bar only. Do not copy its map layout, buildings, characters, logo, textures,
or individual props.

The intended feeling is: a welcoming rural village that is busy, sunlit, layered with plants, and
interesting to explore. It is not pixel art and it is not a realistic simulation.

## Visual pillars

1. **Warm daylight**
   - Golden, soft directional light; gentle shadows; a warm village centre.
   - Cooler greens and blue-green shadows at the forest edge for depth.
   - Avoid a flat grey sky, harsh black shadows, or neon colour grading.

2. **Elevated storybook camera**
   - High three-quarter/isometric viewpoint so the player can read paths, roofs, crops, and
     landmarks at a glance.
   - Buildings, paths, fences, and crop rows should guide the eye through the scene.
   - Keep the player visible; foreground scenery must not hide them.

3. **Dense, layered ground**
   - Bare, single-colour planes are not acceptable for finished areas.
   - Build layers: varied grass and earth, worn path edges, stones, grass tufts, flowers,
     leaf litter, bushes, crop rows, and occasional small props.
   - Vary scale, rotation, colour, and placement. Details should cluster naturally rather than
     appear on a perfect grid.

4. **Hand-built low-poly forms**
   - Use simple faceted forms, rounded silhouettes, chunky roof shapes, timber, stone,
     plaster, canvas, and foliage volumes.
   - Readability from the game camera matters more than tiny geometric detail.
   - Prefer original meshes and procedural materials already used by the project. Do not import
     third-party, paid, downloaded, or AI-generated game assets without an explicit user decision.

5. **A living village**
   - Wind, swaying foliage, drifting leaves, foot dust, footsteps, and future NPC activity make
     the world feel inhabited.
   - Movement effects should be gentle and physical, never rigid or arcade-flashy.

## Buildings you can walk into

Buildings are one real object, inside and out. The character walks in through a real doorway and stays
where they are: no teleport, no second copy of the room, no separate interior scene.

- Build the shell hollow — floor, four walls with an opening, roof — and furnish the space inside it.
- While somebody is in the room, the roof and the two walls between the room and the camera fade out
  over roughly a third of a second, and fade back on the way out. The far walls stay, so the room still
  reads as a room rather than a floating floor.
- The cutaway belongs to its own building (`BuildingCutaway`). Entering one house must never change
  another, or anything outside it: hidden walls keep casting their shadow onto the meadow.
- Keep a clear walking lane from the doorway into the room. Furniture goes to the sides.

## Palette and material language

- **Meadow:** layered olive, moss, spring green, and dry-gold grass.
- **Paths:** pale stone with worn brown earth at their edges.
- **Homes:** cream plaster, medium warm timber, dark timber framing, terracotta or rusty-red roofs.
- **Nature:** several greens in one area, with seasonal amber/rust accents and small lavender,
  cream, white, or pink flowers.
- **Accents:** soft amber windows, muted teal details, warm stone.

Avoid large uninterrupted areas of one hue. A scene should feel rich from colour and material
variation, not from gradients or post-processing alone.

## Current project state

The current Willowmere scene is an original procedural prototype. It already contains a cottage,
kitchen garden, paths, fences, a forest edge, a cave entrance, local original materials, layered
ground cover, wind, swaying plants, drifting leaves, and a third-person playable character.

It is **not yet at the visual density or final asset quality of the reference**. The next art pass
should improve composition and the most visible props before expanding the map.

## Visual foundation pass — 2026-09-23

This pass locks the **visual language**, not a copied scene. The generator now gives Willowmere an
original village centre with a stone-and-water well, canvas market stall, timber lanterns, benches,
crates, produce, flower clusters, and a warmer three-colour world light. The palette was shifted
toward olive meadow greens, worn ochre paths, cream plaster, terracotta roofs, muted teal water,
and amber highlights.

- The well is the small central landmark; the market is an arrival-side accent. Both are modular
  procedural low-poly props, not assets taken from the supplied image.
- New `Canvas`, `Water`, and `Accent` materials support future stalls, wells, signs, and interiors.
- `CozyQuest -> Rebuild visual foundation` replaces only generated `Village details` and the lighting.
  It preserves the existing map, cottage interaction, farm plots, inventory, player, and gameplay.
- This is the base for every future area. Build each new gameplay zone to this material, lighting,
  silhouette, and ground-layer standard instead of trying to decorate the entire map at once.

## Next art pass: priority order

1. Make the village centre a stronger focal point: well, market stall, signposts, small benches,
   baskets, crates, and a readable arrival path.
2. Improve cottage silhouettes and roof detail with original modular pieces; add a second and
   third distinct building only after the first reads well from the game camera. Each new building
   gets its own hollow shell and its own cutaway.
3. Shape the farm into recognisable plots: crop varieties, irrigation detail, scarecrow, tools,
   and a gate. Growth must read from the game camera without the prompt: a seedling, a half-grown
   plant and a ripe one should be three different silhouettes, and the edible part should only be
   visible once it is nearly ready to pick.
4. Create depth at the forest/mine transition using cliffs, taller trees, overhangs, and a clear
   visual landmark for the future combat route.
5. Add future interactive feedback only when a gameplay system exists: farming soil response,
   pickup glints, build previews, and combat reactions.

## Rules for any AI or developer

- Read `PROGRESS.md`, this file, and `START_HERE.md` before editing.
- Keep `SampleScene` playable without a generation step.
- `CozyQuest -> Build starter village` rewrites the generated village hierarchy. Update the
  generator together with any persistent generated-art change.
- `CozyQuest -> Rebuild visual foundation` is the safe, focused art refresh: it rebuilds the village
  focal props and lighting without resetting gameplay or the rest of the layout.
- Respect the renderer and shadow-caster budgets documented in `PROGRESS.md`.
- Do not claim visual work is done without checking it in Unity's Game view.
- When visual direction changes, update this file and add a dated entry to `PROGRESS.md`.
