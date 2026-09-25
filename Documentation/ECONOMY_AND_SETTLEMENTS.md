# Economy And Settlements

**Read this before adding shops, crafting recipes, NPCs, or multiplayer.** This is the M3 handoff document for
CozyQuest. It records what exists, why it exists, and what should come next.

## Player Loop

The current playable loop is deliberately small:

1. Cut grass, fell trees, break rocks, grow crops, or fish.
2. Bring the active order to the board at the Willowmere market stall.
3. Earn coins.
4. Spend coins on seeds, bait, and fertiliser.
5. Use the better harvest or gathered material to complete the next order.

`MarketOrders` begins with four turnips. It then rotates crops from `CropCatalog` and, every fourth order, wood or
fibre. Keep one order active at a time until the loop has been playtested. Do not add a second currency, random loot
boxes, or dozens of recipes before this loop feels good.

## Settlement Rules

The original cottage is a landmark, bed, and place to visit. It is not the player's only home.

- `homestead_flag` is a hammer block, not a separate menu action. Its cost is 6 wood, 2 stone, and 2 fibre.
- It can be built on any legal open grid cell: on the village meadow or anywhere on loaded ground in the streamed
  512 m world (see `WORLD_STREAMING.md`). Existing lanes, authored buildings, the pond, rocks, trees, bushes and
  tilled soil remain protected.
- Press `{Use}` near a placed flag to claim it. `BuildWorld` stores exactly one active home cell.
- `{Home}` returns beside the claimed flag, loading its chunk first when it is far out. Removing that active flag
  clears the claim and restores the original spawn.
- Meadow farm plots now allocate in groups of 24 when the existing pool runs out. This supports a farm around any
  chosen flag without pre-instantiating hundreds of inactive plot objects. New plots start bare, and a save restores
  however many plots it holds (`MeadowFarming.Reserve`).

Do not turn the flag into a teleport network yet. Multiple settlements, fast travel, shared claims, and co-op
permissions are separate design decisions for a later milestone.

## Persistence

`SaveGame.Version` is 3. It saves:

- coin purse and exact active market-order state;
- active homestead cell and all built blocks (in world space, wherever they are);
- the village's tree stumps and broken rocks by `PersistentWorldId`;
- (version 3) felled trees and broken rocks out in the streamed world, by chunk resource id, until they grow back.

Version-2 saves load with no world changes.

Version-1 saves still load. They receive the 40-coin starter purse and use the former position matching only for their
tree and rock entries. New authored trees and rocks must be given an id by `VillageBuilder.SetWorldId`; never add a
resource that changes state without an id.

## Intentional Boundaries

- Item ids and recipes remain code/data hybrids. Move to `ScriptableObject` item definitions when shops, chest storage,
  building unlocks, and quests need shared metadata such as price, icon, category, and description. Do not refactor
  early just to create a catalogue.
- The project remains single-player. `BuildWorld.Active`, `VillageClock.Active`, and related globals are fine for now.
  Before local co-op, route interaction, inventory, wallet, home, and input through a player-specific context instead
  of adding a second player to the current singleton model.
- Fish are not yet market orders. Add fish orders only after the basic crop/material economy is balanced.
- Do not increase the 14 existing recipes until orders create a reason to craft storage, a workbench, cooking, or a
  house upgrade.

## Next Recommended Feature

After M3 is validated, add one **delivery crate / chest** at a claimed homestead. It should only store items at first,
then later become a convenient place to submit market orders remotely. That makes the player-built home practical
without deleting the village market's role.
