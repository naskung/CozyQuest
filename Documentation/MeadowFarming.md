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
- `VillageWalkAnimation`: owns the character rig. Each arm is an upper arm (`Sleeve`), `Forearm` and
  `Hand` solved as a two-bone chain, so a hand can be sent to a point and the elbow bends back and out.
  The legs stay on the body pivot; the torso, arms, head and `Right hand grip` hang from an upper-body
  pivot that turns and bends at the hips.
  - **Carrying:** the right hand holds the tool by the end of the handle (`ToolGripPoint`) at the side,
    head forward and up, blade facing down and ahead; that arm's walk swing eases to a third. The hoe and
    the axe are turned differently in the hand (`CarriedKind`), because a hoe blade and an axe head sit
    on different axes of the tool.
  - **Using:** `HoeKeys` and `AxeKeys` are short keyframe tables over `ToolTime` (0.6 s), each giving the
    right hand's position, the handle and blade directions, the torso turn and bend, and whether the left
    hand has joined the handle at `ToolLeftGripPoint`. The hoe goes up past the right shoulder, over the
    top in front and down into the soil; the axe is wound back above the right shoulder and swung flat into
    the trunk. Both hands meet near the middle of the chest, where both arms can reach, and the torso turn
    carries the tool to the side. `StrikeAt` (56%) is the contact frame; `PlayerToolbelt` times the impact
    sound to it.
  - The grip node carries the tool's whole orientation, so `PlayerToolbelt.PoseTool()` only seats the tool
    in the fist and shows the right head.
  - `CozyQuest -> Review tool poses` (`Library/CozyQuestPose.request`) steps the real rig in Play mode and
    renders the carry, a walk and each swing from three sides to `Library/CozyQuestPoses/`, with a report of
    any frame that puts the tool through the body. Use it for any change to the keys or the tool's shape;
    the play check probes the same thing at every point of the arc, walking and swinging.
- **Sound** is all recorded (CC0 field recordings from Freesound, see `Assets/CozyQuest/Imported/Freesound/README.md`):
  - `VillageSoundBank` (`Assets/CozyQuest/Audio/Village sounds.asset`) holds several takes of every sound with a
    level and a pitch spread; `VillageBuilder.Audio.cs` fills it and sets the whole mix in one place.
  - `VillageSounds` on the wanderer plays them from a pool of voices (never the same take twice running, and a
    falling tree is never cut off by footsteps), and runs the meadow and breeze beds; the breeze follows the gusts.
  - `VillageGround` is a baked map of what the floor is made of — lane stone, masonry (front step, footing, well),
    cottage floorboards, bed and tulip soil, mine gravel, tilled plots — and footsteps pick their takes from it.
  - `VillageToolAudio`: whoosh, a real axe biting a trunk with its leaves shaking, a spade into soil; a felled tree
    plays a recorded fall whose crash lands with the crown, then leaves settling and logs clacking into the satchel.
    `PlayerToolbelt` schedules the impact for the strike frame (`ToolTime × StrikeAt`). The swing and impact counts
    are for the play check.
  - Door, satchel open/close/drag, tool equip, sowing, harvesting, jumping, landing and bumping a wall each have their own
    sound. `CozyQuest -> Rebuild sounds` (`Library/CozyQuestAudio.request`) rebuilds the bank and the ground map.
- `MeadowFarming`: baked meadow collider and protected footprints, footprint/reach validation,
  activation of reusable plot slots, local grass clearing. Mesh changes use private runtime copies;
  source art assets are never modified by gameplay.
- `FarmPlot`: shared growth and harvest logic for both raised beds and meadow crops. `needsSeeds`
  prevents bare meadow soil being sown for free through E. Harvest returns seeds only for meadow plots.
- `ChoppableTree`: three hits and trunk impact feedback; the last one topples the crown and felled trunk
  away from the woodcutter, lands it with leaves and a crash, then clears it and keeps a small stump
  collider. No rigidbodies; full bags reject the final hit before changing the tree.
- `InventoryWindow`: the `Tab` / `I` panel, standard Unity UI buttons, movement lock while open,
  drag-and-drop transfers between the upper backpack and ten-slot lower quick bar, stack moves, and selection of
  the equipment that appears in the character's hand. Its icons are rendered from the same models the
  character holds and harvests (`CozyQuest -> Bake item icons`).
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
