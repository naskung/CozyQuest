# Uber Stylized Water — MIT

The vale's river, upland stream and pool are drawn with **Uber Stylized Water** by MatrixRex, v1.1.2
(https://github.com/MatrixRex/Uber-Stylized-Water, commit `950f8b4`, 2026-08-19; guide:
https://matrixrex.github.io/Uber-Stylized-Water/). Downloaded 2026-10-01 at Manas's request.

Licence: **MIT** (`LICENSE.txt`, "Copyright (c) 2025 MatrixRex"): free to use, change and ship, keeping the copyright
notice. The one third-party file it needs, `Third Party/URP_ShaderGraphCustomLighting-main/CustomLighting.hlsl`, is by
Cyanilux, also MIT (its `LICENSE` beside it).

| Folder / file | What | Changed |
|---|---|---|
| `Shader/UberStylizedWater.shader` | the generated shader the asset's materials use | yes, see below |
| `SubGraphs/CubeMap.hlsl`, `Third Party/URP_ShaderGraphCustomLighting-main/` | the two files the shader includes | no |
| `Textures/` (caustics, foam, noise, normal maps) | used by the materials | no |
| `Template Materials/` | the asset's eight looks (Anime, Clear, Genshin, Murky, OldSchool, Tropical, Wavy, Wavy 2) | no |

Not copied: the demo scene and its models (39 MB), the test folder, the shader graph source and its sub-graphs (the
generated shader above is what is used), the planar reflection scripts and prefabs.

## The change: the orthographic camera

The shader takes the water surface's depth from the raw screen position's `w`, which is 1 under an orthographic camera,
so its depth colour, foam, shoreline and refraction were wrong in this game. `Documentation/Tools/patch_uber_water.py`
patches every pass: *Scene Position WS* rebuilds the point behind the water from the depth texture with the inverse
view-projection, and *Depth Fade World Position* and *Water Refraction Screen Space* take the surface's eye depth as
`-TransformWorldToView(p).z`. Both are right for perspective cameras too. The shader is renamed
`CozyQuest/Uber Stylized Water`. To update the asset, copy a fresh `UberStylizedWater.shader` over this one and run the
script again.

## How it is used

`VillageBuilder.ValeUberWater` (`Editor/VillageBuilder.ValeRiver.cs`) copies the **Tropical** template to
`Materials/Vale river water (Uber).mat` and turns off its planar reflection (that needs the asset's reflection camera,
which this game does not use). The waterfall is still Unity's stream-falls water (`../UnityWater`), as this asset is
made for flat water.
