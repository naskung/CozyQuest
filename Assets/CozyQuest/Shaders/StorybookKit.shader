// The storybook light (soft wrap, sky rim, fog, the scene's shadows and occlusion, the warm fill in the ambient light)
// for a painted-texture kit: Quaternius's Medieval Village MegaKit (Imported/Quaternius/MedievalVillageMegaKit). Colour
// from the texture, detail from its normal map, leaves cut out by alpha (vines), and, like the houses before them, thinning
// out between the camera and the wanderer (CozySeeThrough) so the wanderer is seen indoors and behind walls.
Shader "CozyQuest/Storybook kit"
{
    Properties
    {
        _BaseMap("Colour", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Recolour("Recolour (rgb: the colour of an average texel, a: how much)", Color) = (1,1,1,0)
        _RecolourLuma("The texture's average brightness (linear)", Float) = .2
        [Normal] _BumpMap("Normal map", 2D) = "bump" {}
        _BumpScale("Normal map strength", Range(0,2)) = .8
        _Cutoff("Cut out below this alpha (0: solid)", Range(0,1)) = 0
        _Gloss("Gloss", Range(0,1)) = .12
        _Wrap("Soft light wrap", Range(0,1)) = .4
        _Rim("Sky rim", Range(0,1)) = .14
        _SeeThrough("Thins out between the camera and the wanderer", Range(0,1)) = 1
        [Toggle] _Foliage("Leaves: both sides lit as the front (a crown shades as one mass)", Float) = 0
        _Seasonal("Takes the season's colour", Range(0,1)) = 0
        _VertexShade("Shaded by the model's vertex colour (a tree crown's depth)", Range(0,1)) = 0
        _ShadowStrength("How dark the sun's shadows on it are", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CozyNormals.hlsl"
            #include "CozyWorld.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _Recolour;
                half _RecolourLuma;
                half _BumpScale, _Cutoff, _Gloss, _Wrap, _Rim, _SeeThrough, _Cull, _Foliage, _Seasonal, _VertexShade, _ShadowStrength;
            CBUFFER_END
            // The season's colour, set by VillageDaylight (as in Storybook lit): leaves blend towards their own brightness in it.
            half4 _CozySeason;
            struct DepthAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct DepthVaryings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };
            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            void CutOut(float2 uv)
            {
                if (_Cutoff > 0) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Cutoff);
            }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3; half fog : TEXCOORD4; half3 shade : TEXCOORD5;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS; output.positionWS = p.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = half4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = CozyFog(p.positionWS);
                // Only where the material asks: a model without colours of its own may carry anything in that channel.
                output.shade = _VertexShade > 0 ? lerp(half3(1, 1, 1), saturate(input.color.rgb), _VertexShade) : half3(1, 1, 1);
                return output;
            }
            half Wrapped(half3 normal, half3 direction) { return saturate((dot(normal, direction) + _Wrap) / (1 + _Wrap)); }
            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                CozySeeThrough(input.positionWS, input.positionCS, _SeeThrough);
                half4 texel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                if (_Cutoff > 0) clip(texel.a - _Cutoff);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                if (_Foliage > 0) front = true;
                half3 geometric = CozyNormal(input.normalWS, input.positionWS, view, front);
                // The normal map's detail, about the (safe) geometric normal; a tangent of no length keeps the plain normal.
                half3 normal = geometric;
                half tangentLength = dot(input.tangentWS.xyz, input.tangentWS.xyz);
                if (tangentLength > 1e-6)
                {
                    half3 tangent = input.tangentWS.xyz * rsqrt(tangentLength);
                    half3 bitangent = cross(geometric, tangent) * (input.tangentWS.w > 0 ? 1 : -1) * (front ? 1 : -1);
                    half3 detail = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                    half3 mapped = tangent * detail.x + bitangent * detail.y + geometric * detail.z;
                    half mappedLength = dot(mapped, mapped);
                    if (mappedLength > 1e-6) normal = mapped * rsqrt(mappedLength);
                }
                // Recoloured: the texture's light and dark kept, its hue the material's (one tile texture for red clay, slate,
                // moss and old wood).
                half3 recoloured = _Recolour.rgb * (dot(texel.rgb, half3(.2126, .7152, .0722)) / max(_RecolourLuma, 1e-3));
                half3 albedo = lerp(texel.rgb, recoloured, _Recolour.a) * _BaseColor.rgb;
                albedo = lerp(albedo, dot(albedo, half3(.3, .59, .11)) * _CozySeason.rgb, _CozySeason.a * _Seasonal);
                albedo *= input.shade;
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screen);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lit = sun.distanceAttenuation * lerp(1, sun.shadowAttenuation, _ShadowStrength);
                half3 ambient = SampleSH(normal) * ao.indirectAmbientOcclusion;
                half3 color = albedo * (ambient + sun.color * Wrapped(normal, sun.direction) * lit * ao.directAmbientOcclusion);
                half3 halfway = SafeNormalize(sun.direction + view);
                color += sun.color * (pow(saturate(dot(normal, halfway)), lerp(10, 110, _Gloss)) * _Gloss * _Gloss * .7 * lit);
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
        // Cast whole (never thinned), the leaves cut out.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct ShadowVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            ShadowVaryings ShadowVert(DepthAttributes input)
            {
                ShadowVaryings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, toLight)));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 ShadowFrag(ShadowVaryings input) : SV_Target { CutOut(input.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            half DepthFrag(DepthVaryings input) : SV_Target
            {
                CozySeeThrough(input.positionWS, input.positionCS, _SeeThrough);
                CutOut(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }
        // Normals for ambient occlusion, written the same safe way as the lit pass.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull [_Cull]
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
                CozySeeThrough(input.positionWS, input.positionCS, _SeeThrough);
                CutOut(input.uv);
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
