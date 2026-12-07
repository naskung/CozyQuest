// The storybook light (soft wrap, sky rim, fog, the scene's shadows and occlusion) for imported models whose colour
// comes from a texture: the CC0 characters, animals and monsters. Same lighting as CozyQuest/Storybook lit.
Shader "CozyQuest/Storybook textured"
{
    Properties
    {
        _BaseMap("Colour", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Gloss("Gloss", Range(0,1)) = .1
        _Wrap("Soft light wrap", Range(0,1)) = .3
        _Rim("Sky rim", Range(0,1)) = .16
        _Glow("Sunlit leaf glow", Range(0,1)) = 0
        _Seasonal("Takes the season's colour", Range(0,1)) = 0
        // A painted look (the storybook restyle, 2026-10-01): a soft brushed mottle over the model's colour, in its own frame
        // so it stays on it as it moves. Off unless the material asks.
        _Painted("Painted mottle", Range(0,1)) = 0
        _PaintScale("Painted mottle: tiles per metre", Float) = 5
        [NoScaleOffset] _PaintMap("Painted mottle", 2D) = "grey" {}
        _PaintLuma("Painted mottle: the map's average brightness", Float) = .2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CozyWorld.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CozyNormals.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Gloss, _Wrap, _Rim, _Glow, _Seasonal;
                half _Painted, _PaintScale, _PaintLuma;
            CBUFFER_END
            // A KayKit atlas is 8 x 4 swatches of shaded colour. Where a swatch is repainted (a = 1, set per renderer by the
            // wardrobe), its own shading is kept and carried over to the new colour; _SwatchLight is each swatch's mean.
            float4 _Swatch[32];
            float _SwatchLight[32];
            TEXTURE2D(_PaintMap); SAMPLER(sampler_PaintMap);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD3; half fog : TEXCOORD2; float3 positionOS : TEXCOORD4; half3 normalOS : TEXCOORD5; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS; output.positionWS = p.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = CozyFog(p.positionWS);
                output.positionOS = input.positionOS.xyz; output.normalOS = input.normalOS;
                return output;
            }
            half Wrapped(half3 normal, half3 direction) { return saturate((dot(normal, direction) + _Wrap) / (1 + _Wrap)); }
            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 normal = CozyNormal(input.normalWS, input.positionWS, view, front);
                // The imported characters' colour comes from their texture (a palette atlas) instead of their vertices.
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                int cell = (int)(saturate(1 - input.uv.y) * 3.999) * 8 + (int)(saturate(input.uv.x) * 7.999);
                float4 paint = _Swatch[cell];
                if (paint.a > .5) albedo = paint.rgb * clamp(dot(albedo, half3(.3, .59, .11)) / max(_SwatchLight[cell], .02), .45, 1.6);
                albedo *= _BaseColor.rgb;
                if (_Painted > 0)
                {
                    half3 w = pow(abs(input.normalOS), 4); w /= max(w.x + w.y + w.z, 1e-4);
                    float3 q = input.positionOS * _PaintScale; half3 luma = half3(.2126, .7152, .0722);
                    half mottle = dot(SAMPLE_TEXTURE2D(_PaintMap, sampler_PaintMap, q.zy).rgb, luma) * w.x + dot(SAMPLE_TEXTURE2D(_PaintMap, sampler_PaintMap, q.xz).rgb, luma) * w.y
                        + dot(SAMPLE_TEXTURE2D(_PaintMap, sampler_PaintMap, q.xy).rgb, luma) * w.z;
                    albedo *= clamp(lerp(1, mottle / max(_PaintLuma, .02), _Painted), .6, 1.4);
                }
                half gloss = _Gloss;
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
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        // Normals for ambient occlusion, written the same safe way as the lit pass (URP Lit's own pass would normalise a
        // normal of no length to NaN, which the occlusion blurs round and bloom spreads into a blaze).
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _WRITE_RENDERING_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
            #include "CozyNormals.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Gloss, _Wrap, _Rim, _Glow, _Seasonal;
                half _Painted, _PaintScale, _PaintLuma;
            CBUFFER_END
            struct NormalsAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct NormalsVaryings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            NormalsVaryings NormalsVert(NormalsAttributes input)
            {
                NormalsVaryings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            void NormalsFrag(NormalsVaryings input, out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 normalWS = CozyNormal(input.normalWS, input.positionWS, GetWorldSpaceNormalizeViewDir(input.positionWS), true);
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
