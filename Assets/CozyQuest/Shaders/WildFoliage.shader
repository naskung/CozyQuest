// The storybook lit look of the village's props and orchard crowns (see Storybook lit), for the trees and bushes of the
// streamed world, with one thing more: whatever stands between the camera and the wanderer thins out in a soft screen
// door, so a wood never hides them. Shadows are cast whole. The depth passes thin out the same way, so the wanderer
// shows through the gap and ambient occlusion agrees with it.
Shader "CozyQuest/Wild foliage"
{
    Properties
    {
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Gloss("Gloss from vertex alpha", Range(0,1)) = 0
        _Wrap("Soft light wrap", Range(0,1)) = .5
        _Rim("Sky rim", Range(0,1)) = .22
        _Glow("Sunlit leaf glow", Range(0,1)) = .4
        _Seasonal("Takes the season's colour", Range(0,1)) = .5
        _SeeThrough("Thins out between the camera and the wanderer", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CozyNormals.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Gloss, _Wrap, _Rim, _Glow, _Seasonal, _SeeThrough;
            CBUFFER_END
            // The season's colour, set by VillageDaylight (see Storybook lit).
            half4 _CozySeason;
            // Set by WorldStreamer: the wanderer's chest (xyz) and how wide a way is cleared to them, in metres (w).
            float4 _CozyFocus;
            // Anything nearer the camera than the wanderer and within the cleared way is dropped in a 4 x 4 ordered
            // dither, fading in over the edge of the way and over the last metre and a half before the wanderer.
            void SeeThrough(float3 positionWS, float4 positionCS)
            {
                if (_CozyFocus.w <= 0 || _SeeThrough <= 0) return;
                float3 toFocus = _CozyFocus.xyz - _WorldSpaceCameraPos;
                float reach = length(toFocus);
                float3 ray = toFocus / max(reach, .001);
                float3 toPoint = positionWS - _WorldSpaceCameraPos;
                float along = dot(toPoint, ray);
                if (along > reach - .5) return;
                float off = length(toPoint - ray * along);
                float fade = (1 - smoothstep(_CozyFocus.w * .5, _CozyFocus.w, off)) * saturate((reach - .5 - along) / 1.5) * _SeeThrough;
                uint2 cell = uint2(positionCS.xy) & 3;
                const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                clip((bayer[cell.y * 4 + cell.x] + .5) / 16 - fade);
            }
            struct DepthAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct DepthVaryings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
        ENDHLSL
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : COLOR; half fog : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS; output.positionWS = p.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                half3 tinted = input.color.rgb * _BaseColor.rgb;
                half brightness = dot(tinted, half3(.3, .59, .11));
                output.color = half4(lerp(tinted, brightness * _CozySeason.rgb, _CozySeason.a * _Seasonal), input.color.a);
                output.fog = ComputeFogFactor(p.positionCS.z);
                return output;
            }
            half Wrapped(half3 normal, half3 direction) { return saturate((dot(normal, direction) + _Wrap) / (1 + _Wrap)); }
            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                // The normal first: its fallback reads screen derivatives, which want every pixel of the quad still running.
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 normal = CozyNormal(input.normalWS, input.positionWS, view, front);
                SeeThrough(input.positionWS, input.positionCS);
                half3 albedo = input.color.rgb;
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
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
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
                SeeThrough(input.positionWS, input.positionCS);
                return input.positionCS.z;
            }
            ENDHLSL
        }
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
                SeeThrough(input.positionWS, input.positionCS);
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
