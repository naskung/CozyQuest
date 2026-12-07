# Homestead Crafting Catalogue

**Status (2026-09-26): all 200 furnishings work.** Each has its own model and picture, and each does something:
its line in `Assets/CozyQuest/Scripts/Furniture/FurnitureUses.cs` says what, and its description (on the CRAFT card and at the
top of its window) is made from that line by `FurnitureText`, so the words never disagree with the piece. The
catalogue itself (definitions, categories, tiers, footprints and costs) is `Furnishings.cs`; station recipes are
`Workshop.cs`; the things they make are `Goods.cs`. The full list of what each piece does is at the end of this file.

## How the homestead works

- **Placing and moving.** Crafted furniture is carried in the bag; click it there to place it (a green or red ghost,
  `Q` turns it, right click puts it away). At a placed piece **{Use} uses it and holding {Use} picks it up**. A store
  must be emptied first (a travel trunk packs its contents with it; the expedition chests share one store, so theirs
  are never lost); a station must have finished; a planter must be picked.
- **Stores** (40 of them) keep so many stacks of what they are for: anything, materials, food, crops, fishing gear,
  seeds and fertiliser, tools, wood, feed, cloth, herbs, collectibles or flowers. Their window shows the store beside
  the bag; a click moves a whole stack. **Crafting and every station take what they need from the bag and from any
  store within 6 m** (a supply depot or kitchen cupboard reaches further), the lowest quality first. The delivery
  crate and the parcel shelf sell what is in them overnight; the woodpile and firewood rack feed the fires round them;
  the feed trough feeds the animals round it.
- **Stations** (48) make things from what is put in, in village time (so sleeping catches them up). Pick a recipe,
  make one or five: what it needs is taken at once. Fire stations burn wood (or charcoal, worth three) put in their
  fire, and wait without it; a woodpile nearby tops them up. What a station makes waits in it until collected.
  Examples: the sawbench turns 2 wood into 3 planks; the kiln fires clay into bricks and pots, wood into charcoal and
  sand into glass; the small forge smelts ore with charcoal into iron; the spinning wheel spins fibre into thread and
  the loom weaves thread into cloth; the campfire grills fish, bakes potatoes and pops corn; the clay oven bakes bread
  from flour; the churn makes butter from milk; the fermentation barrel makes sauerkraut over two days.
- **Where the materials come from.** Wood, stone and fibre as before; **ore** from rocks broken with the pickaxe (a
  third of the time); **clay and sand** dug with the shovel (sand mostly near water); eggs, milk and wool from the
  animals; honeycomb from hives; mushrooms from the log; apples from a ladder set by a tree; fireflies from the net.
- **Benches.** Furniture of tier 2 is made near a simple workbench, tier 3 near a carpenter's bench, tier 4 near a
  joiner's table (the workshop pavilion counts as all three). From tier 2 each piece also takes planks, and later
  tiers their category's own material: nails for storage, iron for the workshop, bricks for cooking, rope for
  farming, cloth for the home, cut stone for the outdoors, glass for lamps, dye for decor (then tiles, iron, dyed
  cloth and nails).
- **Goods** (69) are kept as `goods.<id>` in the bag, each with a picture. Meals and drinks are eaten with a click in
  the bag (or at a table, where they last longer): meals leave you **well fed** (walk and run faster); tea makes you
  **lucky** (fish bite sooner and a star better); a tonic leaves you **fresh** (creatures let you come closer); a feast
  gives all of them. Everything has a price at the stalls.
- **Planters** (12) grow a real crop: hold seeds and {Use} to sow, water it with the can, pick it when ripe. Each
  grows its own kind (anything, flowers and herbs, climbers, or greens), some in any season or twice as long wet.
- **Animals.** The coop's hens lay eggs, the pen's sheep give wool, the stable's goats milk, the rabbits' manure is
  fertiliser — each day they eat one feed from their trough or a feed trough nearby. The community bell gathers
  what they have made.
- **Lamps and fires** (23 lights) light themselves at dusk and burn their fuel through the night: wood, lamp oil,
  candles or fireflies in a jar (the moon lantern and the beacon need nothing). Put out, they are drawn without flame.
- **Beds and seats.** A bed sleeps you to morning, rested for its hours, longer with comfort nearby. Sitting makes
  time pass six times as fast; an hour in a comfortable seat rests you, an hour in the reading chair brings luck.
- **Round them.** A scarecrow or wind spinner keeps birds off the crops (better harvests); a pollinator house adds one
  to every harvest near it; a sun awning keeps soil wet longer; an irrigation barrel or water channel waters what is
  round it each morning; a spice rack speeds cooking; a hearth screen halves the fuel of fires near it and a fire
  poker makes them hotter; an apiary or honey house speeds the hives; a water trough makes animals give more; a
  birdhouse, birdbath, hedge or statue draws songbirds, a hive or brazier draws insects.
- **Comfort.** Decor and home pieces add comfort to beds within 8 m (up to 30), which lengthens a night's rest.
- **One-off things.** The notice board takes market orders away from the market; the quest board asks for a creature
  or a fish; the mailbox brings a letter each morning, often with a gift; the lockbox keeps savings that grow a
  little each morning; the market stall, trade counter and flower cart buy from the bag; the repair bench takes
  furniture apart; the wardrobe, coat stand, dresser, mirror and clothes pole open the wardrobe; the maps open the
  map; signposts, trail markers and the beacon are named and show on the map; the wayfinding post points home; the
  survey tripod finds a rich spot to dig; the writing desk saves the game; the bookshelf, scroll cabinet and story
  stone are read; the sharpening wheel, wash basin, bathhouse tub, carved totem, observatory and first aid cabinet
  each give the day a good turn; the gate opens; the music box, chimes, clock and bell sound.
- **Sound.** Every action has its own CC0 recording: a station at work loops where it stands (fire, sizzling,
  boiling, saw, chisel, anvil, loom, spinning wheel, mill, churn, knife, bees, fountain, music box, clock, swing),
  chests creak open, coins clink, the hens cluck and the rooster crows at six.

## Direction

Willowmere should let a player settle wherever there is legal open ground in the streamed world. Furniture may be placed at any such location; it is not locked to the village or to the one active homestead flag. The flag remains the single chosen return-home point for now. Placed furniture must save in world space and return after chunk streaming or a save/load.

The target is a warm, illustrated fantasy homestead: rounded handcrafted forms, painted materials, rich foliage, and soft golden light. It must be original CozyQuest work, not copied meshes, textures, icons, names, or layouts from the reference image or another game.

The catalogue follows a practical pattern found in cozy settlement games: storage has a clear role, nearby workstations make crafting convenient, cooking is attached to a real station, and furniture can be placed and rearranged. The [Palia gameplay guide](https://support.palia.com/hc/en-us/articles/7475603096980-Gameplay) describes shared storage, cooking, gardening, and furniture making; the [Stardew Valley workbench page](https://wiki.stardewvalley.net/Workbench) shows the useful adjacent-storage crafting pattern. These are mechanic references only, not assets or recipes to copy.

## What each piece does

Made from `FurnitureUses` by `FurnitureText`, the same words the game shows on the CRAFT card and in the piece's
window (the play check writes them to `Library/CozyQuestFurnitureUses.txt`). Tier 2 and up are made near a bench.

### Storage

| Piece | Tier | What it does |
|---|---:|---|
| Delivery Crate | 1 | Keeps anything: 12 stacks. Everything in it is sold overnight at the market price. |
| Small Chest | 1 | Keeps anything: 12 stacks. |
| Large Chest | 1 | Keeps anything: 24 stacks. |
| Reinforced Chest | 1 | Keeps anything: 36 stacks. |
| Materials Chest | 1 | Keeps materials (wood, stone, fibre and what the workshop makes): 30 stacks. |
| Seed Chest | 1 | Keeps seeds and fertiliser: 30 stacks. |
| Pantry Cabinet | 1 | Keeps food (crops, fish, meals and drinks): 24 stacks. +1 comfort to beds within 8 m. |
| Fishing Tackle Box | 1 | Keeps bait and fish: 20 stacks. |
| Wardrobe | 1 | Change your clothes here. +1 comfort to beds within 8 m. |
| Lockbox | 1 | Keeps your savings, which grow a little every morning. |
| Stone Strongbox | 3 | Keeps anything: 30 stacks. |
| Travel Trunk | 3 | Keeps anything: 20 stacks. Picked up, it keeps what it holds. |
| Apothecary Cabinet | 3 | Makes Herbal tonic (1 Dried herbs + 1 Honey or the like), Dried herbs (2 herbs). |
| Curio Case | 3 | Keeps bugs, carvings, bowls, feathers and pressed flowers: 12 stacks. +3 comfort to beds within 8 m. |
| Wall Locker | 3 | Keeps tools, seeds and fertiliser: 12 stacks. |
| Linen Press | 3 | Keeps fibre, thread, cloth, wool and leather: 20 stacks. |
| Spice Rack | 3 | Keeps herbs, dried herbs, teas and tonics: 12 stacks. Cooking within 6 m goes a quarter faster. |
| Scroll Cabinet | 3 | Something to read. +2 comfort to beds within 8 m. |
| Treasure Chest | 3 | Keeps anything: 48 stacks. +1 comfort to beds within 8 m. |
| Parcel Shelf | 3 | Keeps anything: 20 stacks. Everything in it is sold overnight, 15% over the market price. |

### Workshop

| Piece | Tier | What it does |
|---|---:|---|
| Simple Workbench | 1 | Crafting near it makes bigger furniture possible. Furniture up to tier 2 is made near it. |
| Carpenter Bench | 1 | Crafting near it makes bigger furniture possible. Furniture up to tier 3 is made near it. |
| Sawbench | 1 | Makes Plank (2 Wood). |
| Stonecutter | 1 | Makes Cut stone (1 Stone). |
| Repair Bench | 1 | Takes furniture apart: half its materials come back. |
| Loom | 1 | Makes Cloth (3 Thread or the like). |
| Spinning Wheel | 1 | Makes Thread (2 Fibre), Yarn (1 Wool), Rope (3 Fibre). |
| Dye Table | 1 | Makes Dye (2 dye plants (beets, berries, flowers)), Dyed cloth (1 Cloth + 1 Dye). |
| Kiln | 1 | Makes Brick, Clay pot, Charcoal, Glass, Glass jar. Burns wood or charcoal. Lights 4 m round it while it burns, and through the night when it has wood. |
| Small Forge | 1 | Makes Iron bar (2 Iron ore). Burns wood or charcoal. Lights 4 m round it while it burns, and through the night when it has wood. |
| Joiner's Table | 3 | Crafting near it makes bigger furniture possible. Furniture up to tier 4 is made near it. |
| Wood Lathe | 3 | Makes Wooden bowl (2 Wood). |
| Plank Dryer | 3 | Makes Seasoned plank (2 Plank). |
| Carving Station | 3 | Makes Wood carving (3 Wood). |
| Leather Bench | 3 | Makes Leather strap (1 Fish leather + 1 Thread). |
| Tanner's Rack | 3 | Makes Fish leather (2 any fish), Felt (2 Wool). |
| Mason's Table | 3 | Makes Tile (1 Cut stone), Cut stone (1 Stone). Works 50% faster. |
| Glassblower Table | 3 | Makes Glass (2 Sand), Glass jar (1 Glass). Burns wood or charcoal. Lights 3 m round it while it burns, and through the night when it has wood. |
| Metal Anvil | 3 | Makes Nails (1 Iron bar). Burns wood or charcoal. |
| Tool Sharpening Wheel | 3 | Sharpen your tools once a day: the axe and pickaxe need fewer blows. |

### Cooking

| Piece | Tier | What it does |
|---|---:|---|
| Campfire | 1 | Makes Grilled fish (1 any fish), Baked potato (1 Potato or the like), Popcorn (1 Sweet corn or the like). Burns wood or charcoal. Lights 7 m round it while it burns, and through the night when it has wood. +2 comfort to beds within 8 m. |
| Cooking Hearth | 1 | Makes Vegetable soup (3 vegetables), Hearty stew (2 vegetables + 1 any fish), Porridge (2 Oats + 1 Milk). Burns wood or charcoal. Lights 5 m round it while it burns, and through the night when it has wood. +2 comfort to beds within 8 m. |
| Clay Oven | 1 | Makes Bread (2 Flour), Pie (1 Flour + 3 fruit or pumpkin), Roast vegetables (3 roots or squash). Burns wood or charcoal. Lights 3 m round it while it burns, and through the night when it has wood. |
| Iron Range | 1 | Makes Omelette, Pancakes, Fish pie, Hearty stew. Burns wood or charcoal. Works 50% faster. |
| Cooking Pot | 1 | Makes Vegetable soup, Herbal tea, Porridge, Candle. Burns wood or charcoal. |
| Grill Rack | 1 | Makes Grilled fish (1 any fish), Vegetable skewers (3 skewer vegetables), Baked potato (1 Potato or the like). Burns wood or charcoal. |
| Prep Table | 1 | Makes Salad, Sushi, Sandwich, Flour. |
| Drying Rack | 1 | Makes Dried fruit (3 fruit), Dried mushrooms (3 Mushroom), Dried herbs (2 herbs). |
| Smokehouse | 1 | Makes Smoked fish (1 any fish). Burns wood or charcoal. |
| Preserving Station | 1 | Makes Preserved vegetables (3 vegetables + 1 Glass jar), Jam (3 fruit + 1 Glass jar), Honey (1 Honeycomb). Burns wood or charcoal. |
| Bread Oven | 3 | Makes Bread (2 Flour), Pie (1 Flour + 3 fruit or pumpkin). Burns wood or charcoal. Makes 2 at a time. Lights 3 m round it while it burns, and through the night when it has wood. |
| Soup Kettle | 3 | Makes Vegetable soup (3 vegetables), Hearty stew (2 vegetables + 1 any fish). Burns wood or charcoal. Makes 2 at a time. |
| Tea Station | 3 | Makes Herbal tea (2 tea herbs). Burns wood or charcoal. Makes 2 at a time. |
| Fermentation Barrel | 3 | Makes Sauerkraut (3 Cabbage or the like), Kimchi (2 Pak choi or the like + 1 Chili pepper). |
| Cheese Press | 3 | Makes Cheese (3 Milk). |
| Flour Mill | 3 | Makes Flour (2 grain), Lamp oil (3 Sunflower or the like). |
| Butter Churn | 3 | Makes Butter (2 Milk). |
| Pickling Crock | 3 | Makes Pickles (3 vegetables for pickling + 1 Glass jar). |
| Jam Pot | 3 | Makes Jam (3 fruit + 1 Glass jar). Burns wood or charcoal. |
| Cold Pantry | 3 | Keeps food (crops, fish, meals and drinks): 48 stacks. |

### Farming

| Piece | Tier | What it does |
|---|---:|---|
| Rain Barrel | 1 | Gathers water for the can: holds 2, one every 12 h. |
| Compost Bin | 1 | Makes Compost (growth fertiliser) (4 any crop). |
| Fertiliser Mixer | 1 | Makes Rich fertiliser (1 any fish + 1 Charcoal + 3 Fibre), Quality fertiliser (1 Egg + 3 Fibre). |
| Planting Bench | 1 | Grows any crop: 4 plants. Grows in any season. |
| Seed Maker | 1 | Makes Seeds of a crop (1 any crop). |
| Scarecrow | 1 | Keeps birds off the crops within 6 m: better harvests. |
| Beehive | 1 | Makes Honeycomb ×1 every 2 days (holds 4). Faster with flowers nearby. Insects gather within 8 m. |
| Mushroom Log | 1 | Makes Mushroom ×2 every 2 days (holds 6). |
| Herb Dryer | 1 | Makes Dried herbs (2 herbs), Herbal tea (2 tea herbs). |
| Flower Press | 1 | Makes Pressed flowers (3 flowers or herbs), Dye (2 dye plants (beets, berries, flowers)), Lamp oil (3 Sunflower or the like). |
| Potting Table | 3 | Makes Herb seeds (1 herbs). |
| Irrigation Barrel | 3 | Waters the soil within 4 m every morning. |
| Garden Trellis | 3 | Grows climbers (beans, peas, cucumbers, tomatoes): 2 plants. 1 more at every harvest. |
| Orchard Ladder | 3 | Set by a tree, it picks 3 apples a day in summer and autumn. |
| Seedling Tray | 3 | Grows greens, herbs and strawberries: 3 plants. Grows half as fast again. |
| Worm Farm | 3 | Makes Worms (2 any crop). |
| Pollinator House | 3 | Crops within 6 m give one more at harvest. +1 comfort to beds within 8 m. |
| Garden Shed | 3 | Keeps tools, seeds and fertiliser: 24 stacks. |
| Tool Wash Stand | 3 | Gathers water for the can: holds 2, one every 12 h. A wash leaves you fresh: animals let you come closer. |
| Harvest Basket | 3 | Keeps crops: 20 stacks. |

### Home

| Piece | Tier | What it does |
|---|---:|---|
| Bedroll | 1 | Sleep here until morning: rested for 4 h, longer with comfort nearby. |
| Sturdy Bed | 1 | Sleep here until morning: rested for 8 h, longer with comfort nearby. +2 comfort to beds within 8 m. |
| Bedside Table | 1 | Keeps anything: 6 stacks. +1 comfort to beds within 8 m. |
| Dining Table | 1 | Eat here: meals last longer. Meals eaten here last 50% longer. +2 comfort to beds within 8 m. |
| Dining Chair | 1 | Sit and watch the day go by: time passes six times as fast. +1 comfort to beds within 8 m. |
| Long Bench | 1 | Sit and watch the day go by: time passes six times as fast. +1 comfort to beds within 8 m. |
| Sofa | 1 | Sit and watch the day go by: time passes six times as fast. An hour here rests you. +3 comfort to beds within 8 m. |
| Bookshelf | 1 | Something to read. +3 comfort to beds within 8 m. |
| Display Shelf | 1 | Keeps bugs, carvings, bowls, feathers and pressed flowers: 6 stacks. +2 comfort to beds within 8 m. |
| Wall Cabinet | 1 | Keeps anything: 10 stacks. |
| Canopy Bed | 3 | Sleep here until morning: rested for 12 h, longer with comfort nearby. +4 comfort to beds within 8 m. |
| Dresser | 3 | Change your clothes here. +2 comfort to beds within 8 m. |
| Writing Desk | 3 | Write in your journal: saves the game. +2 comfort to beds within 8 m. |
| Reading Chair | 3 | Sit and watch the day go by: time passes six times as fast. An hour reading here brings luck. +3 comfort to beds within 8 m. |
| Window Seat | 3 | Sit and watch the day go by: time passes six times as fast. An hour here rests you. +3 comfort to beds within 8 m. |
| Round Table | 3 | Eat here: meals last longer. Meals eaten here last 50% longer. +2 comfort to beds within 8 m. |
| Tea Table | 3 | Eat here: meals last longer. Meals eaten here last 100% longer. +2 comfort to beds within 8 m. |
| Kitchen Cupboard | 3 | Keeps food (crops, fish, meals and drinks): 20 stacks. Crafting and stations within 6 m can use what it holds. +1 comfort to beds within 8 m. |
| Wall Mirror | 3 | Change your clothes here. +1 comfort to beds within 8 m. |
| Laundry Hamper | 3 | Keeps fibre, thread, cloth, wool and leather: 12 stacks. |

### Outdoor

| Piece | Tier | What it does |
|---|---:|---|
| Wooden Fence | 2 | Animals don't get past it. |
| Stone Fence | 2 | Animals don't get past it. |
| Wooden Gate | 2 | Opens and closes. |
| Garden Arch | 2 | Grows climbers (beans, peas, cucumbers, tomatoes): 2 plants. +3 comfort to beds within 8 m. |
| Pergola | 2 | Grows climbers (beans, peas, cucumbers, tomatoes): 2 plants. +2 comfort to beds within 8 m. |
| Porch Deck | 2 | A path. Walk on it 10% faster. +2 comfort to beds within 8 m. |
| Wooden Path | 2 | A path. Walk on it 20% faster. |
| Stone Path | 2 | A path. Walk on it 25% faster. |
| Footbridge Kit | 2 | A path. Walk on it 20% faster. |
| Signpost | 2 | Name it: it shows on the map. |
| Stone Steps | 4 | A path. Walk on it 15% faster. |
| Hedge Border | 4 | Birds come to it from 8 m round. Animals don't get past it. +2 comfort to beds within 8 m. |
| Raised Planter | 4 | Grows any crop: 3 plants. Its soil stays wet twice as long. |
| Garden Pavilion | 4 | Sit and watch the day go by: time passes six times as fast. An hour here rests you. Lights 5 m round it at dusk, by itself. +5 comfort to beds within 8 m. |
| Water Channel | 4 | Waters the soil within 3 m every morning. |
| Wooden Swing | 4 | Sit and watch the day go by: time passes six times as fast. An hour here rests you. +3 comfort to beds within 8 m. |
| Picnic Table | 4 | Sit and watch the day go by: time passes six times as fast. Eat here: meals last longer. Meals eaten here last 50% longer. +2 comfort to beds within 8 m. |
| Stone Seat | 4 | Sit and watch the day go by: time passes six times as fast. +1 comfort to beds within 8 m. |
| Clothes Pole | 4 | Change your clothes here. |
| Trail Marker | 4 | Name it: it shows on the map. |

### Lighting

| Piece | Tier | What it does |
|---|---:|---|
| Woodpile | 2 | Keeps wood and charcoal: 40 stacks. Fires and lamps within 6 m take wood from it. |
| Firewood Rack | 2 | Keeps wood and charcoal: 24 stacks. Fires and lamps within 6 m take wood from it. +1 comfort to beds within 8 m. |
| Indoor Fireplace | 2 | Lights 7 m round it at night, burning wood: one a night. +5 comfort to beds within 8 m. |
| Stone Brazier | 2 | Lights 8 m round it at night, burning wood: one a night. Insects gather within 8 m. +1 comfort to beds within 8 m. |
| Lantern Post | 2 | Lights 8 m round it at night. Burns lamp oil: one lasts 4 nights. |
| Hanging Lantern | 2 | Lights 6 m round it at night. Burns lamp oil: one lasts 3 nights. +1 comfort to beds within 8 m. |
| Candle Chandelier | 2 | Lights 7 m round it at night. Burns candles: one lasts 2 nights. +3 comfort to beds within 8 m. |
| Paper Lamp | 2 | Lights 5 m round it at night. Burns candles: one lasts 2 nights. +2 comfort to beds within 8 m. |
| Outdoor Torch | 2 | Lights 5 m round it at night, burning wood: one a night. |
| Wind Chime | 2 | Chimes in the wind. +2 comfort to beds within 8 m. |
| Oil Lamp | 4 | Lights 5 m round it at night. Burns lamp oil: one lasts 3 nights. +1 comfort to beds within 8 m. |
| Wall Sconce | 4 | Lights 5 m round it at night. Burns candles: one lasts 2 nights. +1 comfort to beds within 8 m. |
| Garden Glow Jar | 4 | Lights 4 m round it at night. Burns fireflies (caught with the net): one lasts 3 nights. +2 comfort to beds within 8 m. |
| Hearth Screen | 4 | Fires within 3 m use half the fuel. +2 comfort to beds within 8 m. |
| Fire Poker Stand | 4 | Fires within 3 m burn hotter: work goes a third faster. +1 comfort to beds within 8 m. |
| Rain Canopy | 4 | Gathers water for the can: holds 3, one every 8 h. +1 comfort to beds within 8 m. |
| Sun Awning | 4 | Soil within 4 m stays wet longer. +1 comfort to beds within 8 m. |
| Weather Vane | 4 | Tells which way the wind blows, and how hard. |
| Wind Spinner | 4 | Keeps birds off the crops within 4 m: better harvests. +1 comfort to beds within 8 m. |
| Moon Lantern | 4 | Lights 6 m round it at dusk, by itself. +2 comfort to beds within 8 m. |

### Decor

| Piece | Tier | What it does |
|---|---:|---|
| Planter Box | 2 | Grows any crop: 2 plants. |
| Flower Pot | 2 | Grows flowers and herbs: 1 plants. +1 comfort to beds within 8 m. |
| Hanging Basket | 2 | Grows greens, herbs and strawberries: 1 plants. +1 comfort to beds within 8 m. |
| Birdhouse | 2 | Makes Feather ×1 every 2 days (holds 3). Birds come to it from 12 m round. +1 comfort to beds within 8 m. |
| Birdbath | 2 | Gathers water for the can: holds 1, one every 24 h. Birds come to it from 12 m round. +2 comfort to beds within 8 m. |
| Garden Statue | 2 | Birds come to it from 8 m round. +4 comfort to beds within 8 m. |
| Fountain | 2 | Gathers water for the can: holds 9, one every 1 h. +4 comfort to beds within 8 m. |
| Cloth Rug | 2 | +3 comfort to beds within 8 m. |
| Wall Tapestry | 2 | +3 comfort to beds within 8 m. |
| Framed Map | 2 | Look at the map here. +2 comfort to beds within 8 m. |
| Painted Planter | 4 | Grows flowers and herbs: 1 plants. +2 comfort to beds within 8 m. |
| Mosaic Fountain | 4 | Gathers water for the can: holds 12, one every 1 h. +6 comfort to beds within 8 m. |
| Carved Totem | 4 | Touch it once a day for luck: fish bite sooner and better. +2 comfort to beds within 8 m. |
| Flower Cart | 4 | A stall: sell from your bag here. Buys flowers at 125% of the market price. +2 comfort to beds within 8 m. |
| Woven Screen | 4 | Animals don't get past it. +2 comfort to beds within 8 m. |
| Ceramic Vase | 4 | Keeps flowers: 1 stacks. +1 comfort to beds within 8 m. |
| Wall Banner | 4 | +3 comfort to beds within 8 m. |
| Garden Clock | 4 | Tells the time and chimes the hour. +2 comfort to beds within 8 m. |
| Music Box | 4 | Plays a waltz. +3 comfort to beds within 8 m. |
| Story Stone | 4 | Something to read. +1 comfort to beds within 8 m. |

### Utility

| Piece | Tier | What it does |
|---|---:|---|
| Tool Rack | 2 | Keeps tools, seeds and fertiliser: 6 stacks. |
| Tool Cabinet | 2 | Keeps tools, seeds and fertiliser: 12 stacks. |
| Coat Stand | 2 | Change your clothes here. +1 comfort to beds within 8 m. |
| Wash Basin | 2 | A wash leaves you fresh: animals let you come closer. +1 comfort to beds within 8 m. |
| Clothesline | 2 | Makes Dried fruit (3 fruit), Dried herbs (2 herbs), Dried mushrooms (3 Mushroom). Works 100% faster. Dries in the sun: by day only. |
| Wheelbarrow | 2 | Keeps anything: 16 stacks. |
| Supply Cart | 2 | Keeps materials (wood, stone, fibre and what the workshop makes): 40 stacks. |
| Market Stall | 2 | A stall: sell from your bag here. Buys anything at 100% of the market price. |
| Notice Board | 2 | Deliver the market's orders here, far from the market. |
| Mailbox | 2 | A letter comes each morning, often with a gift. |
| Trade Counter | 4 | A stall: sell from your bag here. Buys anything at 110% of the market price. +1 comfort to beds within 8 m. |
| Quest Board | 4 | Asks for a creature or a fish: bring it for coins. |
| Guest Bed | 4 | Sleep here until morning: rested for 8 h, longer with comfort nearby. +2 comfort to beds within 8 m. |
| Camp Kitchen | 4 | Makes Grilled fish, Baked potato, Popcorn, Vegetable soup, Herbal tea, Porridge. Burns wood or charcoal. Lights 4 m round it while it burns, and through the night when it has wood. |
| First Aid Cabinet | 4 | A restorative once a day: rested. +1 comfort to beds within 8 m. |
| Packing Table | 4 | Makes Crate of produce (8 any crop + 2 Plank). |
| Survey Tripod | 4 | Finds a rich spot to dig today, and marks it on the map. |
| Wayfinding Post | 4 | Tells you the way to the village and to your homestead. |
| Supply Depot | 4 | Keeps materials (wood, stone, fibre and what the workshop makes): 60 stacks. Crafting and stations within 10 m can use what it holds. |
| Community Bell | 4 | Ring it to gather what your animals have made. |

### Advanced

| Piece | Tier | What it does |
|---|---:|---|
| Greenhouse Frame | 2 | Grows any crop: 4 plants. Grows in any season. |
| Root Cellar Shelf | 2 | Keeps crops: 40 stacks. |
| Icebox | 2 | Keeps food (crops, fish, meals and drinks): 20 stacks. |
| Water Trough | 2 | Gathers water for the can: holds 4, one every 6 h. Animals within 10 m give one more each time. |
| Feed Trough | 2 | Keeps animal feed: 30 stacks. Animals within 10 m eat from it. |
| Small Animal Shelter | 2 | Keeps rabbits: feed them grain, greens or fibre and they give Growth fertiliser every day. |
| Apiary Shed | 2 | Makes Honeycomb ×2 every 2 days (holds 8). Beehives within 10 m make honey faster. |
| Outdoor Kitchen | 2 | Makes Grilled fish, Baked potato, Vegetable skewers, Vegetable soup, Salad, Sushi, Sandwich, Herbal tea. Burns wood or charcoal. Lights 4 m round it while it burns, and through the night when it has wood. +1 comfort to beds within 8 m. |
| Map Table | 2 | Look at the map here. +1 comfort to beds within 8 m. |
| Settlement Beacon | 2 | Lights 12 m round it at dusk, by itself. Name it: it shows on the map. |
| Glass Greenhouse | 4 | Grows any crop: 6 plants. Grows in any season. Its soil stays wet twice as long. |
| Animal Coop | 4 | Keeps hens: feed them grain, greens or fibre and they give Egg every day. |
| Animal Pen | 4 | Keeps sheep: feed them grain, greens or fibre and they give Wool every 2 days. |
| Stable Shelter | 4 | Keeps goats: feed them grain, greens or fibre and they give Milk every day. |
| Honey House | 4 | Makes Honey (1 Honeycomb), Candle (1 Beeswax + 1 Thread). Beehives within 12 m make honey faster. |
| Workshop Pavilion | 4 | Crafting near it makes bigger furniture possible. Furniture up to tier 4 is made near it. +2 comfort to beds within 8 m. |
| Bathhouse Tub | 4 | A hot bath (2 wood) once a day: fresh and rested. +3 comfort to beds within 8 m. |
| Observatory Table | 4 | Stargaze after dark: lucky until the next evening. +1 comfort to beds within 8 m. |
| Expedition Chest | 4 | Keeps anything: 30 stacks. Every expedition chest opens onto the same store. |
| Grand Hearth | 4 | Makes Homestead feast, Hearty stew, Roast vegetables, Bread. Burns wood or charcoal. Lights 9 m round it while it burns, and through the night when it has wood. +6 comfort to beds within 8 m. |

## Animal audio

Done (2026-09-26): songbirds, crows, doves, the woodpecker, ducks, owls, frogs and toads, the fox, squirrels,
cicadas, crickets, bees, fish jumping and startled wings each have their own CC0 recordings, played from where the
creature is, by its hours and with a cooldown each; the night has its own bed of crickets. Sources and recordists are
in `Assets/CozyQuest/Imported/Freesound/README.md`.
