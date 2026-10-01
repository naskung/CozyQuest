# Unity stream water — Unity Companion License

The vale's waterfall uses the stream-falls water from Unity's **Shader Graph "Production Ready Shaders"
sample** (package `com.unity.shadergraph` 17.4.0, `Samples~/ProductionReady/Environment/Water`). Copied 2026-10-01
from this project's own package cache. Documentation:
https://docs.unity3d.com/Packages/com.unity.shadergraph@17.4/manual/Shader-Graph-Sample-Production-Ready.html

Licence: the package's `LICENSE.md` — "com.unity.shadergraph copyright © 2020 Unity Technologies ApS. Licensed under the
Unity Companion License for Unity-dependent projects" (http://www.unity3d.com/legal/licenses/Unity_Companion_License).
The licence lets these files be used and changed in a project made with Unity, as this one is. No credit is required.

| File | From the sample | Changed |
|---|---|---|
| `WaterStream.shadergraph` | `ProductionReady/Environment/Water/WaterStream.shadergraph` | yes, see below |
| `WaterStreamFalls.shadergraph` | `ProductionReady/Environment/Water/WaterStreamFalls.shadergraph` | yes, see below |
| `Subgraphs/AlphaMerge`, `BranchOnRP`, `ExpandVec2`, `MotionChaos` `.shadersubgraph` | `Common/Subgraphs/` | no (GUIDs kept) |
| `Textures/foam_detail_tiling.png` | `ProductionReady/Environment/Water/` | no (GUID kept) |
| `Textures/puddle_norm.png` | `ProductionReady/Weather/Rain/Textures/` | no (GUID kept) |

The graphs also use `UV FlowMap`, `FlowMap Time` and `SmallNoiseMask.tga`, which ship inside the Shader Graph package
itself (`GraphTemplates/Subgraphs`), so they are not copied.

## The changes (both graphs; new GUIDs, shader names `CozyQuest/Unity water/<file>`)

1. **Orthographic camera.** The sample takes the water surface's depth from the raw screen position's `w`, which is 1
   under an orthographic camera, so the depth colour, the foam and the soft edges were wrong. It now takes it from the
   view-space position (`Scene Depth (Eye) + Position(View).z`, an Add node in place of the Subtract).
2. **Rivers that bend.** The sample's ripples and foam run along the mesh's object-space Z, for straight planes. They now
   run along **UV1** (metres across, metres upstream), so a ribbon mesh that follows a winding river flows along it.
3. **Scale.** The foam band was sized for a large scene (depth / 8); it is depth / 3 here.

What the meshes give the shaders (built by `VillageBuilder.ValeRiver.cs`): UV0.x 0–1 across (fastest mid-stream);
UV0.y the stream graph's end fade (0 at an end that fades out, 0.5 along the run); UV1 metres across and metres
upstream; the falls graph also fades with vertex colour red (0 at its ends). The materials (`Materials/Vale river
water.mat`, `Materials/Vale waterfall.mat`) are made by `VillageBuilder.ValeWater`, which fills the graphs' texture
slots the same way the sample's materials do.

The edits were made to the graphs' JSON by `Documentation/Tools/patch_unity_water.py`, which copies everything above
from the package again and repeats changes 1–3 (keeping the graphs' GUIDs): run it from the project root.

Since 2026-10-01 only the waterfall uses it (`Materials/Vale waterfall.mat`); the river, stream and pool are Uber
Stylized Water (`../UberStylizedWater`), which Manas chose. `WaterStream.shadergraph` stays for reference.
