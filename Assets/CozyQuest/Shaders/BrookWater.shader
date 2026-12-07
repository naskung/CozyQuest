// Running brook water. Like the pond, the mesh's vertex colour is the water's own colour and opacity (clear at the edges,
// deep teal in the middle) and the sky shows in it at a glancing angle, the sun glints and it darkens at night. On top,
// it runs: uv0.x is across the stream (-1 to 1) and uv0.y metres downstream, so ripples, streaks and foam travel with
// the current; uv1.x is foam the builder put round stones and under the spring's fall.
Shader "CozyQuest/Brook water"
{
    Properties
    {
        _Ripple("Ripple strength", Range(0,1)) = .45
        _Speed("Current, metres a second", Range(0,2)) = .55
        _Sky("Sky in the water", Color) = (.72,.86,.94,1)
        _Foam("Foam", Color) = (.93,.96,.9,1)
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
                half _Ripple, _Speed;
                half4 _Sky, _Foam;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 flow : TEXCOORD0; float2 foam : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half4 color : COLOR; float2 flow : TEXCOORD1; float2 foam : TEXCOORD2; half fog : TEXCOORD3; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS; output.positionWS = p.positionWS;
                output.color = input.color; output.flow = input.flow; output.foam = input.foam;
                output.fog = CozyFog(p.positionWS);
                return output;
            }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p), u = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }
            // Waves carried downstream, a few crossing ones, summed as slopes; `across` is in metres from the middle.
            float3 Ripples(float across, float down, float t)
            {
                float2 p = float2(across, down - t * _Speed);
                float2 d = 0;
                d += float2(.15, 1) * cos(p.y * 5.3 + p.x * .8) * .45;
                d += float2(.7, .7) * cos(dot(p, float2(3.1, 6.7)) + t * 1.3) * .28;
                d += float2(-.8, .6) * cos(dot(p, float2(-7.3, 9.1)) - t * 1.9) * .2;
                d += float2(.3, -.95) * cos(dot(p, float2(11.2, -13.7)) + t * 2.6) * .12;
                return normalize(float3(-d.x * _Ripple, 1, -d.y * _Ripple));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y, across = input.flow.x * input.foam.y, down = input.flow.y;
                float3 normal = Ripples(across, down, t);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half3 ambient = SampleSH(half3(0, 1, 0));
                half3 lit = input.color.rgb * (ambient + sun.color * (saturate(sun.direction.y) * .7 + .15));
                half fresnel = pow(1 - saturate(dot(normal, view)), 4);
                half3 sky = _Sky.rgb * (ambient * 1.1 + sun.color * .2);
                half3 color = lerp(lit, sky, fresnel * .7);
                // Long, pale streaks drawn out by the current.
                float streak = Noise(float2(across * 7, (down - t * _Speed) * 1.2));
                color += sky * smoothstep(.72, .95, streak) * .18;
                // Foam: where the builder put it (stones, the spring's fall) and a lace along both banks, broken up and running.
                float lace = Noise(float2(across * 9, (down - t * _Speed * 1.3) * 3.1)) * .6 + Noise(float2(across * 23, (down - t * _Speed * 1.3) * 7.7)) * .4;
                float edge = smoothstep(.72, 1, abs(input.flow.x));
                float froth = saturate(input.foam.x * 1.2 + edge * .7) * smoothstep(.45, .8, lace + input.foam.x * .35);
                half3 foam = _Foam.rgb * (ambient + sun.color * .8);
                color = lerp(color, foam, froth * .85);
                half3 halfway = SafeNormalize(sun.direction + view);
                half glint = pow(saturate(dot(normal, halfway)), 200) * 2.5;
                color += sun.color * glint;
                // Where the brook runs into the pond its colour fades out, and so do its sky, glints and foam.
                half presence = saturate(input.color.a * 3);
                half alpha = saturate(input.color.a + (fresnel * .3 + glint + froth * .7) * presence);
                return half4(MixFog(color, input.fog), alpha);
            }
            ENDHLSL
        }
    }
}
