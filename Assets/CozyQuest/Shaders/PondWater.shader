// Still pond water. The mesh's vertex colour is the water's own colour and opacity, deeper and darker towards the
// middle; on top of that the sky shows in it at a glancing angle, the sun glints on slow ripples, and it darkens
// with the light at night.
Shader "CozyQuest/Pond water"
{
    Properties
    {
        _Ripple("Ripple strength", Range(0,1)) = .3
        _Sky("Sky in the water", Color) = (.72,.86,.94,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CozyWorld.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Ripple;
                half4 _Sky;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS; output.positionWS = p.positionWS;
                output.color = input.color;
                output.fog = CozyFog(p.positionWS);
                return output;
            }
            // A few slow travelling waves, summed as slopes.
            float3 Ripples(float2 p, float t)
            {
                float2 d = 0;
                d += float2(.8, .6) * cos(dot(p, float2(.8, .6)) * 3.1 + t * 1.1) * .5;
                d += float2(-.5, .86) * cos(dot(p, float2(-.5, .86)) * 4.9 + t * 1.5) * .32;
                d += float2(.95, -.3) * cos(dot(p, float2(.95, -.3)) * 7.7 + t * 2.1) * .2;
                d += float2(-.2, -.98) * cos(dot(p, float2(-.2, -.98)) * 12.3 + t * 2.7) * .12;
                return normalize(float3(-d.x * _Ripple, 1, -d.y * _Ripple));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = Ripples(input.positionWS.xz, _Time.y);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half3 ambient = SampleSH(half3(0, 1, 0));
                half3 lit = input.color.rgb * (ambient + sun.color * (saturate(sun.direction.y) * .7 + .15));
                half fresnel = pow(1 - saturate(dot(normal, view)), 4);
                half3 sky = _Sky.rgb * (ambient * 1.1 + sun.color * .2);
                half3 color = lerp(lit, sky, fresnel * .7);
                half3 halfway = SafeNormalize(sun.direction + view);
                half glint = pow(saturate(dot(normal, halfway)), 220) * 2.5;
                color += sun.color * glint;
                half alpha = saturate(input.color.a + fresnel * .35 + glint);
                return half4(MixFog(color, input.fog), alpha);
            }
            ENDHLSL
        }
    }
}
