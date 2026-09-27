// Vertex-coloured, softly wrapped light for hand-modelled props, crops and tools. A whole prop is one mesh
// and one draw call: colour lives in the vertices, and vertex alpha says how glossy that part is.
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
        // Opaque unless a building's cutaway fades it (BuildingCutaway sets these and the tint's alpha).
        [HideInInspector] _SrcBlend("Source blend", Float) = 1
        [HideInInspector] _DstBlend("Destination blend", Float) = 0
        [HideInInspector] _ZWrite("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CozyNormals.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Gloss, _Wrap, _Rim, _Glow, _Seasonal;
            CBUFFER_END
            // The season's colour, set by VillageDaylight: the grass and leaves blend towards their own brightness in that
            // colour (rgb), by a. Pale blue-grey in winter, ochre in autumn. Unset, it is zero and changes nothing.
            half4 _CozySeason;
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
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 normal = CozyNormal(input.normalWS, input.positionWS, view, front);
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
                return half4(MixFog(color, input.fog), _BaseColor.a);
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
                half4 _BaseColor;
                half _Gloss, _Wrap, _Rim, _Glow, _Seasonal;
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
