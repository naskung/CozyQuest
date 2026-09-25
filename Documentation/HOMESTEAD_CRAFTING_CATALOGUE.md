# Homestead Crafting Catalogue

**Status (2026-09-26): 200 furnishings, each with its own model and picture, validated in Unity.** The catalogue is
`Assets/CozyQuest/Scripts/Furnishings.cs` (definitions, categories, tiers, footprints and costs), alongside the
original tools, bait and fertiliser recipes. The CRAFT page shows them under 12 category tabs (Tools, Fishing, Farming
with the garden furniture, Storage, Workshop, Cooking, Home, Outdoor, Lighting, Decor, Utility, Advanced), a page of 15
at a time. Names and category descriptions are in all seven language files (`furniture.<id>`, `furniture.about.<category>`).

Every piece is modelled on its own with `Sculpt` in the village's storybook style (`VillageBuilder.Furniture*.cs`): a
delivery crate with parcels in twine, a loom with its warp and a length of cloth, a spinning wheel with its distaff, a
dye table with three vats and dyed cloth hanging to dry, an iron range with a copper kettle, a beehive of painted
boxes, a mushroom log, a canopy bed with drapes, a garden arch under roses, a glass greenhouse full of pots, an animal
coop with a ramp and a hen, and so on for all 200. Each is one vertex-coloured mesh baked into
`Assets/CozyQuest/Furniture/Furniture catalogue.asset`, with a picture rendered from it in
`Textures/Icons/Furniture/<id>.png`. A placed piece is one object and one renderer (the first pass used 3–7 primitive
cubes and cylinders per piece in 12 shared shapes). Arches, pergolas, pavilions, paths, rugs, steps and hanging
things are walked through: their collider only finds them for picking up.

Furniture is carried as a backpack item. Selecting it starts placement mode, `Q` rotates it, left click places it on
clear loaded ground (a see-through ghost, green where it fits and red where it does not), and right click cancels. It
is consumed only when placement succeeds, and `E` picks it up again. `FurnitureWorld` saves the placed objects
separately from hammer-built blocks, so they can be put at any player settlement, not just Willowmere.

What is not there yet: the pieces are placeable and decorative; storage, cooking, stations and the rest of the
behaviour below are still to come, one family at a time.

## Direction

Willowmere should let a player settle wherever there is legal open ground in the streamed world. Furniture may be placed at any such location; it is not locked to the village or to the one active homestead flag. The flag remains the single chosen return-home point for now. Placed furniture must save in world space and return after chunk streaming or a save/load.

The target is a warm, illustrated fantasy homestead: rounded handcrafted forms, painted materials, rich foliage, and soft golden light. It must be original CozyQuest work, not copied meshes, textures, icons, names, or layouts from the reference image or another game.

The catalogue follows a practical pattern found in cozy settlement games: storage has a clear role, nearby workstations make crafting convenient, cooking is attached to a real station, and furniture can be placed and rearranged. The [Palia gameplay guide](https://support.palia.com/hc/en-us/articles/7475603096980-Gameplay) describes shared storage, cooking, gardening, and furniture making; the [Stardew Valley workbench page](https://wiki.stardewvalley.net/Workbench) shows the useful adjacent-storage crafting pattern. These are mechanic references only, not assets or recipes to copy.

## Required foundation before the catalogue

Do this in the listed order. The existing Recipes.All and PlayerBag are intentionally small and cannot safely become a full furnishing system by adding one hundred more if cases.

1. Add a data-backed PlaceableDefinition: stable id, display/localization key, category, icon, footprint, rotation, recipe, interaction type, model builder, and unlock tier. Use ScriptableObject assets now because storage, stations, icons, descriptions, placement, and future shops will need the same metadata.
2. Add PlacedFurniture: its definition id, world cell, rotation, optional container contents, and optional machine state. Save these separately from BuildWorld blocks so a cabinet is not pretended to be a wall block.
3. Make one placement mode shared by all placeables: a ground ghost, rotation, collision/keep-clear checks, and a remove action that returns the item to the backpack. It must work on any loaded legal ground, including a player settlement outside Willowmere.
4. Give the craft screen categories, search, a scrollable grid, recipe lock states, and a station requirement. A fixed 5-by-4 card layout is only suitable for the current 18 recipes.
5. Implement containers as a reusable component with a capacity, sort, transfer, and crafting-nearby query. The delivery crate and small chest are the first proof that this works.
6. Add stations one family at a time. A station is an interaction and an unlock check first; its pretty model comes through Sculpt using the existing Storybook materials, then has an icon and localized text.
7. Version the save data and add play checks for placement, removal, storage transfer, station gating, streamed-chunk unload/reload, and save/load. Do not declare furniture complete until each of those works.

## First playable slice: make these 12 before expanding

These establish the entire loop without making the menu unreadable. Costs are provisional and only use materials that already exist in the game.

| Id | Item | Provisional recipe | Initial gameplay purpose |
|---|---|---:|---|
| delivery_crate | Delivery crate | 10 wood, 4 fibre | 24 slots; later sends a market order from a homestead. |
| small_chest | Small chest | 12 wood, 4 stone | 24-slot local storage. |
| woodpile | Woodpile | 8 wood | Stores fuel as a visible stack; campfire and cooking use it later. |
| simple_workbench | Simple workbench | 14 wood, 4 stone | Unlocks basic furniture recipes. |
| campfire | Campfire | 8 stone, 4 wood | First cooking station and warm light at night. |
| bedroll | Bedroll | 12 fibre, 4 wood | Lets a player sleep at a remote settlement. |
| tool_rack | Tool rack | 10 wood, 3 stone | Lets tools be stored or equipped without occupying a hand slot. |
| rain_barrel | Rain barrel | 8 wood, 4 fibre | Decorative in the first slice; later refills the watering can after rain. |
| compost_bin | Compost bin | 8 wood, 8 fibre | Turns crop waste into compost in a later farming pass. |
| scarecrow | Scarecrow | 6 wood, 8 fibre | Marks a farm area; later protects nearby crops. |
| stool | Stool | 4 wood | First sit interaction and interior test prop. |
| crate_table | Crate table | 8 wood | First non-storage furniture; validates placement and removal. |

## The 100-item catalogue

Numbers are stable planning ids, not implemented item ids. An item earns a place here only if it supports storage, crafting, farming, comfort, navigation, an upcoming system, or meaningful decoration. Purely decorative objects still belong in a collection, but they must not block functional progress.

### 1. Storage and organization

| # | Item | Function or future hook |
|---:|---|---|
| 1 | Delivery crate | Local storage first; later remote market-order hand-in. |
| 2 | Small chest | 24-slot starter storage. |
| 3 | Large chest | 48-slot general storage. |
| 4 | Reinforced chest | 72-slot late-game storage. |
| 5 | Materials chest | Filters wood, stone, fibre, and crafted materials. |
| 6 | Seed chest | Filters seed pouches and fertiliser. |
| 7 | Pantry cabinet | Filters food and ingredients. |
| 8 | Fishing tackle box | Filters bait, catches, and fishing supplies. |
| 9 | Wardrobe | Clothing storage and outfit-changing point. |
| 10 | Lockbox | Personal valuables; reserve permissions for future co-op. |

### 2. Craft and material stations

| # | Item | Function or future hook |
|---:|---|---|
| 11 | Simple workbench | Basic furniture and utility recipes. |
| 12 | Carpenter's bench | Advanced wood furniture and joinery. |
| 13 | Sawbench | Converts logs into planks and beams. |
| 14 | Stonecutter | Converts stone into cut stone and tiles. |
| 15 | Repair bench | Future tool durability and repairs. |
| 16 | Loom | Turns fibre into cloth. |
| 17 | Spinning wheel | Turns plant fibre into thread. |
| 18 | Dye table | Recolours cloth, banners, and selected furniture. |
| 19 | Kiln | Fires clay into brick, tile, and pottery. |
| 20 | Small forge | Future metal tools and fittings. |

### 3. Cooking and food preservation

| # | Item | Function or future hook |
|---:|---|---|
| 21 | Campfire | Starter cooking and nighttime warmth. |
| 22 | Cooking hearth | Multi-step meal recipes. |
| 23 | Clay oven | Bread, pies, and roasted vegetables. |
| 24 | Iron range | Advanced meals with multiple ingredients. |
| 25 | Cooking pot | Soup, stew, tea, and stock recipes. |
| 26 | Grill rack | Fish, mushrooms, and skewers. |
| 27 | Prep table | Cuts ingredients; unlocks recipe preparation. |
| 28 | Drying rack | Dries herbs, mushrooms, fruit, and fish. |
| 29 | Smokehouse | Smokes fish and meat when hunting is introduced. |
| 30 | Preserving station | Jams, pickles, and bottled vegetables. |

### 4. Farming and garden work

| # | Item | Function or future hook |
|---:|---|---|
| 31 | Rain barrel | Holds rainwater for later watering. |
| 32 | Compost bin | Makes compost from crop waste. |
| 33 | Fertiliser mixer | Improves compost into specialised fertiliser. |
| 34 | Planting bench | Organises seeds and seedling recipes. |
| 35 | Seed maker | Returns seed pouches from mature crops. |
| 36 | Scarecrow | Protects a defined crop radius when pests exist. |
| 37 | Beehive | Honey and pollination activity. |
| 38 | Mushroom log | Slow mushroom growing station. |
| 39 | Herb dryer | Makes cooking and alchemy ingredients. |
| 40 | Flower press | Makes dyes, bouquets, and decorative prints. |

### 5. Home furniture

| # | Item | Function or future hook |
|---:|---|---|
| 41 | Bedroll | Remote sleeping point. |
| 42 | Sturdy bed | Comfortable sleeping point and room focal point. |
| 43 | Bedside table | Small decorative surface. |
| 44 | Dining table | Supports future shared meals. |
| 45 | Dining chair | Sit interaction. |
| 46 | Long bench | Outdoor or indoor seating. |
| 47 | Sofa | Comfortable sit interaction. |
| 48 | Bookshelf | Stores lore books and future blueprints. |
| 49 | Display shelf | Shows trophies, fish, and crafted decor. |
| 50 | Wall cabinet | Compact indoor storage. |

### 6. Construction and outdoor layout

| # | Item | Function or future hook |
|---:|---|---|
| 51 | Wooden fence | Light boundary and animal pen foundation. |
| 52 | Stone fence | Durable boundary variant. |
| 53 | Wooden gate | Openable access through fences. |
| 54 | Garden arch | Decorative entrance and vine support. |
| 55 | Pergola | Outdoor shade and climbing-plant support. |
| 56 | Porch deck | Raised outdoor floor module. |
| 57 | Wooden path | Garden route with wood footstep surface. |
| 58 | Stone path | Durable route with stone footstep surface. |
| 59 | Footbridge kit | Crosses future shallow streams or ditches. |
| 60 | Signpost | Custom settlement label or route marker. |

### 7. Light, heat, and weather

| # | Item | Function or future hook |
|---:|---|---|
| 61 | Woodpile | Visible fuel supply for fire stations. |
| 62 | Firewood rack | Indoor wood storage prop. |
| 63 | Indoor fireplace | House warmth and night light. |
| 64 | Stone brazier | Outdoor light and gathering marker. |
| 65 | Lantern post | Settlement path lighting. |
| 66 | Hanging lantern | Wall or roof light. |
| 67 | Candle chandelier | Interior ceiling light. |
| 68 | Paper lamp | Soft decorative light. |
| 69 | Outdoor torch | Cheap temporary route light. |
| 70 | Wind chime | Wind-reactive sound and visual prop. |

### 8. Garden and decorative life

| # | Item | Function or future hook |
|---:|---|---|
| 71 | Planter box | Small crops or flowers on a deck. |
| 72 | Flower pot | Indoor or porch planting. |
| 73 | Hanging basket | Hanging floral decoration. |
| 74 | Birdhouse | Bird perch and small wildlife sound anchor. |
| 75 | Birdbath | Decorative water point and bird visit anchor. |
| 76 | Garden statue | Decorative landmark. |
| 77 | Fountain | Water feature with ambient sound. |
| 78 | Cloth rug | Indoor decorative floor layer. |
| 79 | Wall tapestry | Interior colour and collection reward. |
| 80 | Framed map | Settlement map display and navigation flavour. |

### 9. Settlement utility

| # | Item | Function or future hook |
|---:|---|---|
| 81 | Tool rack | Equip or store tools from a home base. |
| 82 | Tool cabinet | Higher-capacity tool storage. |
| 83 | Coat stand | Wardrobe and cosmetic display. |
| 84 | Wash basin | Decorative utility; future cleanliness/comfort hook. |
| 85 | Clothesline | Dries cloth and provides a weather cue. |
| 86 | Wheelbarrow | Hauling prop; future farm transport upgrade. |
| 87 | Supply cart | Large shared materials container. |
| 88 | Market stall | Remote selling or player shop in a later milestone. |
| 89 | Notice board | Quests, settlement jobs, and co-op messages later. |
| 90 | Mailbox | Delivery notifications and future correspondence. |

### 10. Advanced homestead and future systems

| # | Item | Function or future hook |
|---:|---|---|
| 91 | Greenhouse frame | Extends growing season after glass exists. |
| 92 | Root cellar shelf | Cool crop storage beneath a house. |
| 93 | Icebox | Early food preservation before a fridge. |
| 94 | Water trough | Future livestock water point. |
| 95 | Feed trough | Future livestock feeding point. |
| 96 | Small animal shelter | Future coop or small-animal home. |
| 97 | Apiary shed | Organises several hives and honey processing. |
| 98 | Outdoor kitchen | Combines prep, fire, and storage for social cooking. |
| 99 | Map table | Planned pins, local routes, and shared expedition prep. |
| 100 | Settlement beacon | Late-game visual landmark; do not add fast travel until its rules are designed. |

## Animal audio: current state and build plan

The current sound bank has grass/stone/wood/soil footsteps, tool impacts, garden and house sounds, and the looping meadow and breeze ambience. The source now also has positional groups for songbirds, frogs/toads, foxes, owls, and startled wings. `Wildlife` schedules them from a creature's actual world position with sparse cooldowns and time-of-day rules. It deliberately uses the shared voice pool, not one AudioSource per rendered creature.

The actual new recordings are intentionally still empty until licensed source files are imported. Do not fill those slots with ripped game audio or untracked downloads. Copy each chosen file into `Assets/CozyQuest/Imported/Freesound/Audio/`, add it to the matching group in `manifest.json`, add a source row to that folder's README, then run `CozyQuest/Rebuild sounds`.

| Group | Candidate source | Licence checked |
|---|---|---|
| Daytime songbird | Freesound: Morning Birds in a Quiet Urban Garden (WhisperingEarth, 798842) | CC0 |
| Owl | Freesound: Owl Hoot (Breviceps, 465697) | CC0 |
| Night insect bed | Freesound: Crickets and Owl (gfrog, 159727) | CC0 |
| Frog/toad and fox | Choose 2-4 natural field recordings per group before import | Verify CC0 at import time |

Validate that calls stop when creatures stream away, do not spam while paused, and remain quieter than footsteps and tool impacts.

## Catalogue expansion: items 101-200

The first 100 are listed in the planning sections above. The second 100 are implemented in the same source catalogue and grouped here for quick review.

| # | Craftable objects |
|---:|---|
| 101-110 | Stone Strongbox, Travel Trunk, Apothecary Cabinet, Curio Case, Wall Locker, Linen Press, Spice Rack, Scroll Cabinet, Treasure Chest, Parcel Shelf |
| 111-120 | Joiner's Table, Wood Lathe, Plank Dryer, Carving Station, Leather Bench, Tanner's Rack, Mason's Table, Glassblower Table, Metal Anvil, Tool Sharpening Wheel |
| 121-130 | Bread Oven, Soup Kettle, Tea Station, Fermentation Barrel, Cheese Press, Flour Mill, Butter Churn, Pickling Crock, Jam Pot, Cold Pantry |
| 131-140 | Potting Table, Irrigation Barrel, Garden Trellis, Orchard Ladder, Seedling Tray, Worm Farm, Pollinator House, Garden Shed, Tool Wash Stand, Harvest Basket |
| 141-150 | Canopy Bed, Dresser, Writing Desk, Reading Chair, Window Seat, Round Table, Tea Table, Kitchen Cupboard, Wall Mirror, Laundry Hamper |
| 151-160 | Stone Steps, Hedge Border, Raised Planter, Garden Pavilion, Water Channel, Wooden Swing, Picnic Table, Stone Seat, Clothes Pole, Trail Marker |
| 161-170 | Oil Lamp, Wall Sconce, Garden Glow Jar, Hearth Screen, Fire Poker Stand, Rain Canopy, Sun Awning, Weather Vane, Wind Spinner, Moon Lantern |
| 171-180 | Painted Planter, Mosaic Fountain, Carved Totem, Flower Cart, Woven Screen, Ceramic Vase, Wall Banner, Garden Clock, Music Box, Story Stone |
| 181-190 | Trade Counter, Quest Board, Guest Bed, Camp Kitchen, First Aid Cabinet, Packing Table, Survey Tripod, Wayfinding Post, Supply Depot, Community Bell |
| 191-200 | Glass Greenhouse, Animal Coop, Animal Pen, Stable Shelter, Honey House, Workshop Pavilion, Bathhouse Tub, Observatory Table, Expedition Chest, Grand Hearth |

## Recommended implementation order after this document

1. Rebuild and play-test the paged catalogue, furniture placement, and save/load implementation before calling it complete.
2. Add storage transfer as the first real station interaction, starting with Delivery Crate and Small Chest.
3. Replace the page-only craft browser with categories and search once the 200-item vertical slice is stable.
4. Import verified CC0 wildlife recordings and validate their distance, cooldown, and mix in the live scene.
