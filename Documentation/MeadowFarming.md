# Meadow farming and equipment

Implemented 2026-09-16 by Codex. Validation evidence is in `PlaytestReport.txt`.

## Play loop

`1` Hoe → face the footprint → `F` till → `3` Seeds → `F` plant → wait 20 seconds → `E` harvest.
`2` Axe → face a nearby tree → three separate `F` swings → the tree topples away from you, lies on the meadow a few seconds and clears → two logs and a stump.

`ChoppableTree` hinges the crown and a baked `Felled trunk` (hidden until then) on the far lip of the cut, falls with a
gravity-like ease and a small rebound, throws leaves in the crown's own colours into the shared `Felled tree leaves`
particles, and plays `VillageToolAudio.PlayTreeCreak` / `PlayTreeFall`, which do not count as tool impacts.

Each successful hoe or axe action has two layers of feedback: a brief, airy tool whoosh as it leaves
the hand, then a material impact at the low point of the strike. Hoe impacts combine a heavy soil
thump, loose grit, and a short scrape; axe impacts combine a wood crack, trunk resonance, and dry
fibre chips. Five local variants per layer prevent repeated actions from sounding identical. Invalid
uses do not make a false contact sound.

The toolbelt starts with one reusable hoe, one reusable axe and 24 seeds. Each meadow harvest yields
four golden turnips and returns one seed. The original six raised beds still use E for free sowing
and harvesting. E always remains available for the cottage door. Tool use never moves the player.

## Inventory and held equipment

Press `Tab` or `I` to open the satchel. The game pauses the character's movement and tool use while
the panel is open; press `Tab`, `I`, or `Esc` to close it. The top section is the 12-slot backpack and
the bottom section is the 10-slot `IN HAND` quick bar, selected by the `1` through `0` keys. Every item
uses an icon first, with a small name and quantity underneath.

Drag a tool from `IN HAND` onto a backpack cell to store it. The character no longer holds or can use that
tool. Drag a stowed tool from the backpack to any lower quick slot to bring it back and hold it immediately.
There are ten lower quick slots, selected by the `1` through `0` keys. Dragging within either tool section
swaps tool positions. Crop and wood stacks live in the same upper grid and can be re-ordered by dragging;
rearranging never changes amounts.

While dragging, only the item's icon follows the pointer; a gold destination cell shows where it will land.
This input is read directly from Unity's Input System so it works reliably in both the editor Game view and a
standalone build, rather than depending on the editor's UI event forwarding.

There are 12 freely placed meadow plot slots, each 1.2 metres wide. The marker sits 1.35 metres ahead
of the character's facing direction. The full footprint must be supported by the meadow collider.
Paths, house/mine footprints, shrubs, existing crops and colliders reject placement. Trigger volumes
also block placement, so a future water area should have a trigger or a protected ground footprint.
The scene currently has no water. A clear line of reach is required. Invalid actions do not spend seeds.

Soil, inventory, growth and tree state persist for the current Play session only. R returns the
player home without clearing them. Save/load and a way to remove or relocate soil are future work.

## Code and scene ownership

- `PlayerToolbelt`: serializable `ToolStack` equipment slots, item selection, Input System bindings,
  action cooldown, held-tool animation, marker and HUD feedback. Its slots can swap, so number keys
  follow the arranged inventory position rather than a hard-coded tool name. Add future equipment
  kinds here, with their own world components rather than coupling equipment to the player motor.
  It poses the tool inside the hand grip only; it never places the tool in the world itself.
- `VillageWalkAnimation`: owns the character rig, including `Right hand grip`, an empty node in the
  right palm registered as an arm limb. Anything parented to it is held by the hand instead of
  floating alongside the body, and it swings with that arm. `ToolGripPoint` is where the fist closes
  on the handle, `ToolCarryTilt` how the tool rests there, and `ToolWristAt` the turn about the fist
  during a swing: the arm leads the arc, the tool rotates about the hand that holds it. While a tool
  is out, the toolbelt sets `VillagePlayer.Carrying`, that arm's walk swing eases off, and the hand
  slides out from under the sleeve by `CarryOffset`. That offset is what keeps the shaft outside the
  arm: the palm sits directly below the sleeve, so anything rising out of a closed fist at the rest
  position passes straight through it. Rotations of the tool are about the arm's own axis, so once the
  grip is outboard of the sleeve the whole swing stays outboard too. Check any change to the carry
  pose, the swing gains or the tool's shape against the play check: it probes the handle and both
  heads against the character's own boxes at every point of the arc, walking and swinging.
- `VillageToolAudio`: creates twenty short runtime clips (five variants each for `hoe whoosh`, `axe
  whoosh`, `hoe in soil`, and `axe on wood`) locally on the player. `PlayerToolbelt` starts the whoosh after a successful action
  and schedules the impact for the contact point in the existing 0.55-second tool arc. It owns two
  audio sources so the whoosh and impact can overlap. Adjust `ToolSoundSettings` on the player to
  tune their master, swing, or impact gain; do not replace the clips with borrowed audio.
- `MeadowFarming`: baked meadow collider and protected footprints, footprint/reach validation,
  activation of reusable plot slots, local grass clearing. Mesh changes use private runtime copies;
  source art assets are never modified by gameplay.
- `FarmPlot`: shared growth and harvest logic for both raised beds and meadow crops. `needsSeeds`
  prevents bare meadow soil being sown for free through E. Harvest returns seeds only for meadow plots.
- `ChoppableTree`: three hits, trunk impact feedback, crown removal and a small retained collider.
  No falling rigidbodies; full bags reject the final hit before changing the tree.
- `InventoryWindow`: the `Tab` / `I` panel, standard Unity UI buttons, movement lock while open,
  drag-and-drop transfers between the upper backpack and ten-slot lower quick bar, stack moves, and selection of
  the equipment that appears in the character's hand. It renders simple low-poly-style UI pictograms
  for hoes, axes, seed pouches, turnips, logs and generic items; these are native Unity UI shapes, not
  borrowed art assets.
- `VillageBuilder`: bakes all art, plots, hand grip, held tool and marker into the scene and binds
  existing trees. `Install meadow tools` preserves the village layout and rebuilds a tool that was
  baked before the grip existed; `Build starter village` also includes equipment.

Each meadow plot adds three renderers at full growth: soil, a combined leaf cluster and a combined
root cluster. They share generated mesh assets and cast no shadows. Small nearby tufts are hidden
when soil is tilled; triangles under soil are removed from private grass carpet meshes. The play
check fills all plot slots and ripens them before enforcing the 900 renderer / 550 caster budget.

After moving scenery, run Install meadow tools to refresh protected footprints. New walkable
surfaces are unsuitable unless explicitly supported by MeadowFarming. Future water should carry
a trigger covering its footprint, and future tree art needs a ChoppableTree with its crown assigned.

## Next

Save/load; storage or selling; clearing/relocating soil; data-driven equipment actions; watering;
larger plot counts with chunked crop rendering. Cottage interaction continues to use the existing
in-place HingedDoor and BuildingCutaway components.
