// The streamed world's trees, bushes, rocks and woodland floor in the Stylized Nature MegaKit's painted textures (the
// storybook restyle, 2026-10-01), drawn as the Wild foliage shader draws its vertex-coloured models: one material for a
// whole chunk's flora. Each point says which of the kit's textures it is painted from (a slice of _Layers, uv1.x) and the
// texture is multiplied by its colour (a tree's leaf tint and its crown's shade). A model of the old kind, with no uv1, is
// slice 0 (plain white) times its vertex colours and leans by its uv.x, so it draws exactly as before.
//   uv1: x the slice, y how far it leans in the wind (metres), z how much it takes the season's colour, w 1 for leaves (both
//   sides lit as the front, a glow when the sun is behind them, soft shadows on each other).
Shader "CozyQuest/Wild kit"
{
    Properties
    {
        [NoScaleOffset] _Layers("The kit's textures, one to a slice", 2DArray) = "" {}
        _Cutoff("Cut out below this alpha", Range(0,1)) = .45
        _Wrap("Soft light wrap", Range(0,1)) = .5
        _Rim("Sky rim", Range(0,1)) = .2
        _Glow("Sunlit leaf glow", Range(0,1)) = .4
        _Seasonal("Season's colour on the old models", Range(0,1)) = .5
        _LeafShadow("How dark leaves' shadows on each other are", Range(0,1)) = .6
        _SeeThrough("Thins out between the camera and the wanderer", Range(0,1)) = 1
        _Wind("Leans in the wind", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CozyNormals.hlsl"
            #include "CozyWorld.hlsl"
            TEXTURE2D_ARRAY(_Layers); SAMPLER(sampler_Layers);
            CBUFFER_START(UnityPerMaterial)
                half _Cutoff, _Wrap, _Rim, _Glow, _Seasonal, _LeafShadow, _SeeThrough, _Wind;
            CBUFFER_END
            half4 _CozySeason;
            // An old model (no uv1) leans by its uv.x; a kit model by uv1.y.
            float Reach(float2 uv0, float4 uv1) { return uv1.x > .5 ? uv1.y : uv0.x; }
            half4 Texel(float2 uv, float layer) { return SAMPLE_TEXTURE2D_ARRAY(_Layers, sampler_Layers, uv, round(layer)); }
            struct DepthAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct DepthVaryings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 uvLayer : TEXCOORD2; };
            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionWS = CozySway(TransformObjectToWorld(input.positionOS.xyz), Reach(input.uv, input.uv1), _Wind);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uvLayer = float3(input.uv, input.uv1.x);
                return output;
            }
            void CutOut(float3 uvLayer) { if (uvLayer.z > .5) clip(Texel(uvLayer.xy, uvLayer.z).a - _Cutoff); }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : COLOR;
                half fog : TEXCOORD2; float3 uvLayer : TEXCOORD3; half leaf : TEXCOORD4;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = CozySway(TransformObjectToWorld(input.positionOS.xyz), Reach(input.uv, input.uv1), _Wind);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                bool kit = input.uv1.x > .5;
                half seasonal = kit ? input.uv1.z : _Seasonal;
                half3 tinted = saturate(input.color.rgb);
                half brightness = dot(tinted, half3(.3, .59, .11));
                output.color = half4(lerp(tinted, brightness * _CozySeason.rgb, _CozySeason.a * seasonal), 1);
                output.fog = CozyFog(output.positionWS);
                output.uvLayer = float3(input.uv, input.uv1.x);
                output.leaf = kit ? input.uv1.w : 1;
                return output;
            }
            half Wrapped(half3 normal, half3 direction) { return saturate((dot(normal, direction) + _Wrap) / (1 + _Wrap)); }
            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                bool kit = input.uvLayer.z > .5;
                // Leaves are lit from both sides alike, so a crown shades as one mass.
                half3 normal = CozyNormal(input.normalWS, input.positionWS, view, (kit && input.leaf > .5) ? true : front);
                CozySeeThrough(input.positionWS, input.positionCS, _SeeThrough);
                half4 texel = Texel(input.uvLayer.xy, input.uvLayer.z);
                if (kit) clip(texel.a - _Cutoff);
                half3 albedo = texel.rgb * input.color.rgb;
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screen);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = lerp(1, sun.shadowAttenuation, kit && input.leaf > .5 ? _LeafShadow : 1);
                half lit = sun.distanceAttenuation * shadow;
                half3 ambient = SampleSH(normal) * ao.indirectAmbientOcclusion;
                half glow = _Glow * input.leaf * saturate(dot(view, -sun.direction)) * (1 - saturate(dot(normal, sun.direction)));
                half3 color = albedo * (ambient + sun.color * (Wrapped(normal, sun.direction) * lit * ao.directAmbientOcclusion + glow * lit));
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
        // Cast whole (never thinned), leaning with the leaves, the leaves cut out.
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
            struct ShadowVaryings { float4 positionCS : SV_POSITION; float3 uvLayer : TEXCOORD0; };
            ShadowVaryings ShadowVert(DepthAttributes input)
            {
                ShadowVaryings output;
                float3 positionWS = CozySway(TransformObjectToWorld(input.positionOS.xyz), Reach(input.uv, input.uv1), _Wind);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, toLight)));
                output.uvLayer = float3(input.uv, input.uv1.x);
                return output;
            }
            half4 ShadowFrag(ShadowVaryings input) : SV_Target { CutOut(input.uvLayer); return 0; }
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
                CutOut(input.uvLayer);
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
                CozySeeThrough(input.positionWS, input.positionCS, _SeeThrough);
                CutOut(input.uvLayer);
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
