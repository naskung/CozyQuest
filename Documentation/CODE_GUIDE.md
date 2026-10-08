# CozyQuest code guide

How the code is laid out, where new code goes, and the shared helpers and components to reuse. Written for someone new to
C# and Unity (it compares things to Flutter where that helps). `AGENTS.md` is the map of what each system does; this is
the map of the code itself.

## Unity for a Flutter developer

| Flutter | Here (Unity, C#) |
|---|---|
| `lib/` | `Assets/CozyQuest/Scripts/`: the game's code. Each component has a `.cs` file named like it (a file may also hold the small types that go with it). |
| A widget | A **component** (`MonoBehaviour`): a class put on an object in the scene (`Townsfolk`, `FolkGarden`, `HingedDoor`). Unity calls its `Update()` every frame (like `build` + a ticker) and `LateUpdate()` after animation. |
| The widget tree | The scene (`Assets/Scenes/SampleScene.unity`): objects in a hierarchy, each with its components. Fields marked `public` are filled in the scene (like constructor arguments) and saved with it. |
| A model / plain Dart class | A plain C# class or `struct`; `[Serializable]` lets Unity save it inside a component. |
| JSON or config assets | A `ScriptableObject` asset: a data file made by code (`Crops/Crop catalogue.asset` is a `CropCatalog`). |
| A service / Provider | A static class (`Lang`, `VillageSounds`, `Flat`) or a component with a static `Active` (`VillageClock.Active`, `TownLife.Active`). |
| `pubspec.yaml` assets | Everything else under `Assets/` (meshes, materials, textures, sounds). |
| `build_runner` / code generation | `Assets/CozyQuest/Editor/`: tools that run only inside the Unity editor. `VillageBuilder` builds the scene from code. Anything in a folder named `Editor` never ships in the game. |
| Widget tests | `Editor/Checks/`: play checks that play the real scene and write `Library/CozyQuestValidation.txt`. |
| Hot reload | Unity recompiles when it gets focus. From outside, `python3 Documentation/Tools/compile_outside_unity.py` checks the code compiles in ~6 s. |

Two Unity rules that differ from Flutter:

- **Every file has a `.meta` beside it** (Unity's id for the file). Move or rename a file together with its `.meta`
  (or inside Unity), or the scene loses the link to it. Never delete a `.meta` by hand.
- **A file's folder does not change the code.** Folders are only for finding things; all runtime classes are in the
  namespace `CozyQuest`, all editor classes in `CozyQuest.Editor`. Moving a file between folders changes nothing else.

## Folders

### `Scripts/` — the game

| Folder | What is in it |
|---|---|
| `Common/` | **Shared helpers and building-block components** used everywhere (see below). Look here first. |
| `Core/` | The backbone: the clock and seasons, keys, saving, the camera, daylight, the palette, developer switches. |
| `Language/` | The seven languages: `Lang`, labels, fonts, Arabic shaping. |
| `Audio/` | Sounds: the sound bank, footsteps, tools, station loops. |
| `Player/` | The wanderer: moving, animation, the tool belt and bag, vitals, buffs, wardrobe, drinking, the bed. |
| `Items/` | Things in the bag: items, goods, icons, things on the ground, recipes, crafting. |
| `Shops/` | Shops and stalls, the seed stall, market orders. |
| `Farming/` | The player's farm: plots, crops, the crop catalogue. |
| `Building/` | The hammer: blocks, plans, the built world, cutaways, homestead claims. |
| `Furniture/` | The 200 furnishings: catalogue, placing, what each does. |
| `Fishing/` | The rod, water, fish, the reeling game. |
| `Combat/` | Weapons, moves, monsters and their spawners. |
| `Nature/` | Wildlife, trees and rocks, berries, wind and sway. |
| `Town/` | The townsfolk and their days (`TownLife`, `Townsfolk`), their gardens (`FolkGarden`). |
| `World/` | The streamed world, the wide lands, the environment rules. |
| `UI/` | The HUD and windows (`UI/Hud/`: the HUD's parts). A window that belongs to one feature lives with it (the shop window in `Shops/`). |
| `Bridge/` | The game bridge for AI play (MCP). |

### `Editor/` — tools inside the Unity editor

| Folder | What is in it |
|---|---|
| `Common/` | Shared editor helpers: `EditorCommon`, the modelling kits `Sculpt` and `KitMesh`. |
| `Builder/` | `VillageBuilder`, the scene generator: one class split over many files (`partial`), grouped by what they build: `Vale/` (the village), `Town/`, `World/` (the wide lands), `Homestead/` (the first start map), `Building/` (the hammer's kit), `Furniture/`, `Items/` (crops, goods, tools), `Characters/`, `Player/`, `Look/` (art passes). |
| `Checks/` | Play checks (`VillagePlayCheck.*`), each area in its own file, each with a request to run it alone. |
| `Reviews/` | Screenshots, maps and probes for looking at things. |
| `Import/` | How imported models are brought in. |
| `Inspectors/` | Inspector buttons and menu switches. |

### Where new code goes

- A new feature: a folder in `Scripts/` for its runtime code, files in `Editor/Builder/<area>/` for what builds it, a
  `VillagePlayCheck.<Feature>.cs` in `Editor/Checks/`.
- Something two scripts both need: a helper in `Scripts/Common/` (or `Editor/Common/`), never a private copy in each.
- A file name is its class name. A `VillageBuilder` part is `VillageBuilder.<Area>.cs`.

## Shared helpers — use these, never copy them

| Helper | For |
|---|---|
| `Flat` (`Common/Flat.cs`) | Measuring along the ground: `Flat.Distance(a, b)`, `DistanceSq`, `Length(v)`, `Point(v)` (height dropped), `Yaw(way)` (degrees, 0 north, 90 east), `YawTo(from, to)`, `Forward(yaw)`. A `Vector2` is a ground point (x, z). |
| `StableHash` (`Common/StableHash.cs`) | A number from an id that never changes between runs: `StableHash.Of(id)` (never negative), `Full(id)`. |
| `Solidity` (`Common/`) | What is solid: `Room` (space for a body), `Clear` (a straight walk is free), `Floor` (what feet stand on). Anything that walks by itself uses it. |
| `TownLife.Route` / `Straight` / `Walkable` (`Town/`) | Walking for anyone who walks by themselves: A* over the walk grid, never through water or walls. |
| `Lang.T(key)`, `Lang.F(key, …)`, `Lang.Show(label, text)` | Every word the player reads (keys in all seven `Resources/Languages/*.txt`). |
| `VillageSounds.Play(sfx)`, `PlayAt(sfx, where)` | Every sound. |
| `VillageClock.Minutes(dt)`, `.Active.Hour`, `.DayNumber` | Anything that grows or waits: village time, so sleeping and loading catch it up. |
| `belt.Refuse(text)` / `belt.Notify(text)` | Telling the player something could not be done / something happened. |
| `ArtPalette` (`Core/`) | Every colour. |
| A sound for something new | Add an `Sfx` (appended), a field and its line in `VillageSoundBank.Get`, and one line in `VillageBuilder.Audio` (`Set`, `Kn` or `Oga`, all the shared `Takes` loader). A weapon names its sounds in `Weapons` (`.Sounds(swing, hit, pitch)`). |
| `EditorCommon` (`Editor/Common/`) | Editor tools: `OpenVillageScene()`, `Requested(path)`, `Result(name, pass, report)`. |
| `VillageBuilder` helpers (`Editor/Builder/VillageBuilder.cs` and friends) | Building the scene: `Node`, `MeshObject`, `SaveMesh`, `Flat3`, `Kit(…)` with the furniture vocabulary (`FBox`, `FPlank`, `FBasket`…), `KitPropObject`, `ValeHeight`, `ValeHouseCalled`. |

## Shared components — building blocks to put on things

| Component | Put it on… |
|---|---|
| `HangFromHand` (`Common/`) | Something carried hanging from a hand (a basket, a lantern): kept upright under the hand bone. |
| `HingedDoor` (`Common/`) | A door that opens and shuts (townsfolk open it as they pass). |
| `SolidBody` / `RaisedGround` (`Common/`) | A collider that only stands in the way / one that is walked on (stairs, decks, raised floors). |
| `VillageSpin` (`Common/`) | Something that turns (the mill wheel). |
| `VillageSway` (`Nature/`) | Something that sways in the wind. |
| `IInteractable` (`Common/`) | Anything {Use} works on: give it a `Prompt`, `CanInteract`, `Interact`. |
| `LocalizedText` (`Language/`) | A UI label that follows the language. |
| `FolkGarden` (`Town/`) | A garden or field a townsfolk keeps: beds, crops, the daily pick and sowing. Any village can have one. |
| `Townsfolk` (`Town/`) | Someone living a day by the clock (`TownStop`s), talking, working a garden. |

## Tools outside Unity

| Tool | What it does |
|---|---|
| `python3 Documentation/Tools/compile_outside_unity.py` | Compiles both assemblies with Unity's own compiler (~6 s). Run it after every change. |
| `Tools/unity_request.sh <Name.request> <result file> [timeout] [last line]` | Runs an editor request (a build pass or a play check) when the machine is idle, waits for its answer. |
| `python3 Tools/film_game.py record / webp / ask` | Films the running game through the bridge into an animated WebP with captions. |
| `Tools/cozyquest_mcp.py` | The MCP server: plays the running game from an AI assistant. |
| `python3 Documentation/Tools/cut_sounds.py recipe.json` | Cuts downloaded CC0 sounds into the game's takes (mono, started at the blow, trimmed, faded, levelled) and lists them in the folder's `manifest.json`. Credit each source in that folder's README. |

## Still to fold in

Copies found and not yet made shared (each needs its own check run):

- About 80 editor tools write their `.result` by hand: move them to `EditorCommon.Result` one at a time.
- `VillageBuilder` defines `Ground(p)` / `Facing(way)` lambdas in several builders (`Flat3(p, ValeHeight(p.x, p.y))`,
  `Flat.Yaw(way)`): one `ValeGround(p)` helper would do.
- Two position-noise hashes (`Handmade.Hash`, `VillageBuilder.Hash`) give different numbers on purpose (they colour
  things); fold them in only with a look at what changes.
- The watchman's lantern hangs from the hand bone itself and tilts with the wrist; `HangFromHand` would keep it upright.
