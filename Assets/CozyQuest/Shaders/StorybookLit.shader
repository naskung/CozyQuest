// Vertex-coloured, softly wrapped light for hand-modelled props, crops and tools. A whole prop is one mesh
// and one draw call: colour lives in the vertices, and vertex alpha says how glossy that part is. A material can also
// thin out between the camera and the wanderer (roofs, walls and props over them, as the trees do) and lean in the wind
// (grass and flowers whose models carry how far: CozyQuest/CozyWorld.hlsl). Both are off unless the material turns them on.
Shader "CozyQuest/Storybook lit"
{
    Properties
    {
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Gloss("Gloss from vertex alpha", Range(0,1)) = 1
        _Wrap("Soft light wrap", Range(0,1)) = .3
        _Rim("Sky rim", Range(0,1)) = .16
        _Glow("Sunlit leaf glow", Range(0,1)) = 0
        _Seasonal("Takes the season's colour", Range(0,1)) = 0
        _SeeThrough("Thins out between the camera and the wanderer", Range(0,1)) = 0
        _Wind("Leans in the wind (how far is baked into the model)", Range(0,2)) = 0
        // Painted detail (the storybook restyle, 2026-10-01): the brightness of a painted texture laid over the vertex colours
        // in the model's own frame (wood grain on what is coloured as wood, stone on what is grey, a soft brushed mottle on the
        // rest), so a hand-modelled prop reads as painted, as the kits' textured models do. Off unless the material asks.
        _Detail("Painted detail", Range(0,1)) = 0
        _DetailScale("Painted detail: tiles per metre", Float) = .6
        [NoScaleOffset] _DetailWood("Painted detail: wood", 2D) = "grey" {}
        [NoScaleOffset] _DetailStone("Painted detail: stone", 2D) = "grey" {}
        [NoScaleOffset] _DetailSoft("Painted detail: everything else", 2D) = "grey" {}
        _DetailLuma("Painted detail: the maps' average brightness (wood, stone, soft)", Vector) = (.2, .2, .2, 0)
        // The kits' own textures (2026-10-01): a model from a kit carries, in uv1, which slice of this array it is painted
        // from (x) and where on it (y, z); its vertex colour tints the texture. Every other model has no uv1 and is drawn
        // from its vertex colours as before.
        [NoScaleOffset] _KitLayers("Kit textures, a slice to each", 2DArray) = "" {}
        // Opaque unless a building's cutaway fades it (BuildingCutaway sets these and the tint's alpha).
        [HideInInspector] _SrcBlend("Source blend", Float) = 1
        [HideInInspector] _DstBlend("Destination blend", Float) = 0
        [HideInInspector] _ZWrite("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CozyNormals.hlsl"
            #include "CozyWorld.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Gloss, _Wrap, _Rim, _Glow, _Seasonal, _SeeThrough, _Wind;
                half _Detail, _DetailScale;
                half4 _DetailLuma;
            CBUFFER_END
            TEXTURE2D(_DetailWood); TEXTURE2D(_DetailStone); TEXTURE2D(_DetailSoft); SAMPLER(sampler_DetailSoft);
            TEXTURE2D_ARRAY(_KitLayers); SAMPLER(sampler_KitLayers);
            struct DepthAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct DepthVaryings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionWS = CozySway(TransformObjectToWorld(input.positionOS.xyz), input.uv.x, _Wind);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            // The season's colour, set by VillageDaylight: the grass and leaves blend towards their own brightness in that
            // colour (rgb), by a. Pale blue-grey in winter, ochre in autumn. Unset, it is zero and changes nothing.
            half4 _CozySeason;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : COLOR; half fog : TEXCOORD2; float3 positionOS : TEXCOORD3; half3 normalOS : TEXCOORD4; float3 kit : TEXCOORD5; };
            // The painted detail's brightness at a point, projected from the three sides of the model's frame.
            half DetailOf(TEXTURE2D_PARAM(map, samplerMap), float3 p, half3 w)
            {
                half3 luma = half3(.2126, .7152, .0722);
                return dot(SAMPLE_TEXTURE2D(map, samplerMap, p.zy).rgb, luma) * w.x + dot(SAMPLE_TEXTURE2D(map, samplerMap, p.xz).rgb, luma) * w.y
                    + dot(SAMPLE_TEXTURE2D(map, samplerMap, p.xy).rgb, luma) * w.z;
            }
            half3 PaintedDetail(half3 albedo, float3 p, half3 n)
            {
                if (_Detail <= 0) return albedo;
                half3 w = pow(abs(n), 4); w /= max(w.x + w.y + w.z, 1e-4);
                p *= _DetailScale;
                // What it is, from its colour: grey is stone; a darkish orange-brown is wood; the rest is soft.
                half most = max(albedo.r, max(albedo.g, albedo.b)), least = min(albedo.r, min(albedo.g, albedo.b));
                half saturation = (most - least) / max(most, 1e-3), warm = albedo.g / max(albedo.r, 1e-3);
                half stone = saturate(1 - saturation / .25);
                half wood = (1 - stone) * saturate((warm - .18) / .12) * saturate((.75 - warm) / .15) * step(albedo.b, albedo.g) * saturate((.6 - most) / .25);
                half soft = saturate(1 - stone - wood);
                half shade = 0;
                if (wood > .01) shade += wood * DetailOf(TEXTURE2D_ARGS(_DetailWood, sampler_DetailSoft), p, w) / max(_DetailLuma.x, .02);
                if (stone > .01) shade += stone * DetailOf(TEXTURE2D_ARGS(_DetailStone, sampler_DetailSoft), p, w) / max(_DetailLuma.y, .02);
                if (soft > .01) shade += soft * DetailOf(TEXTURE2D_ARGS(_DetailSoft, sampler_DetailSoft), p * .5, w) / max(_DetailLuma.z, .02);
                return albedo * clamp(lerp(1, shade, _Detail), .45, 1.6);
            }
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz; output.normalOS = input.normalOS;
                output.kit = float3(input.uv1.y, input.uv1.z, input.uv1.x);
                output.positionWS = CozySway(TransformObjectToWorld(input.positionOS.xyz), input.uv.x, _Wind);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                half3 tinted = input.color.rgb * _BaseColor.rgb;
                half brightness = dot(tinted, half3(.3, .59, .11));
                output.color = half4(lerp(tinted, brightness * _CozySeason.rgb, _CozySeason.a * _Seasonal), input.color.a);
                output.fog = CozyFog(output.positionWS);
                return output;
            }
            half Wrapped(half3 normal, half3 direction) { return saturate((dot(normal, direction) + _Wrap) / (1 + _Wrap)); }
            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 normal = CozyNormal(input.normalWS, input.positionWS, view, front);
                CozySeeThrough(input.positionWS, input.positionCS, _SeeThrough);
                half3 albedo;
                if (input.kit.z > .5)
                {
                    half4 texel = SAMPLE_TEXTURE2D_ARRAY(_KitLayers, sampler_KitLayers, input.kit.xy, round(input.kit.z));
                    clip(texel.a - .45);
                    albedo = texel.rgb * input.color.rgb;
                }
                else albedo = PaintedDetail(input.color.rgb, input.positionOS, input.normalOS);
                half gloss = input.color.a * _Gloss;
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screen);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lit = sun.distanceAttenuation * sun.shadowAttenuation;
                half3 ambient = SampleSH(normal) * ao.indirectAmbientOcclusion;
                // Leaves glow a little when the sun is behind them, which is most of the storybook look.
                half glow = _Glow * saturate(dot(view, -sun.direction)) * (1 - saturate(dot(normal, sun.direction)));
                half3 color = albedo * (ambient + sun.color * (Wrapped(normal, sun.direction) * lit * ao.directAmbientOcclusion + glow * lit));
                half3 halfway = SafeNormalize(sun.direction + view);
                color += sun.color * (pow(saturate(dot(normal, halfway)), lerp(10, 110, gloss)) * gloss * gloss * .7 * lit);
                half rim = pow(1 - saturate(dot(normal, view)), 3);
                color += albedo * _Rim * rim * (ambient + sun.color * lit * .5);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS; inputData.normalizedScreenSpaceUV = screen;
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    color += albedo * lamp.color * (Wrapped(normal, lamp.direction) * lamp.distanceAttenuation * lamp.shadowAttenuation);
                LIGHT_LOOP_END
                #endif
                return half4(MixFog(color, input.fog), _BaseColor.a);
            }
            ENDHLSL
        }
        // Cast whole (never thinned), leaning with what leans.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 ShadowVert(DepthAttributes input) : SV_POSITION
            {
                float3 positionWS = CozySway(TransformObjectToWorld(input.positionOS.xyz), input.uv.x, _Wind);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, toLight)));
            }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            half DepthFrag(DepthVaryings input) : SV_Target
            {
                CozySeeThrough(input.positionWS, input.positionCS, _SeeThrough);
                return input.positionCS.z;
            }
            ENDHLSL
        }
        // Normals for ambient occlusion, written the same safe way as the lit pass (URP Lit's own pass would normalise a
        // normal of no length to NaN, which the occlusion blurs round and bloom spreads into a blaze).
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _WRITE_RENDERING_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
            void NormalsFrag(DepthVaryings input, out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 normalWS = CozyNormal(input.normalWS, input.positionWS, GetWorldSpaceNormalizeViewDir(input.positionWS), true);
                CozySeeThrough(input.positionWS, input.positionCS, _SeeThrough);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    outNormalWS = half4(PackFloat2To888(remappedOctNormalWS), 0.0);
                #else
                    outNormalWS = half4(normalWS, 0.0);
                #endif
                #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
    }
}
