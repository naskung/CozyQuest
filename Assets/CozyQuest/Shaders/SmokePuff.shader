// A puff of chimney smoke (ChimneySmoke): a particle quad drawn as a soft, slightly lumpy round cloud, no texture needed,
// greyer and darker as night comes (_CozyNight, set by the clock).
Shader "CozyQuest/Smoke puff"
{
    Properties { _Softness("Softness", Range(.05, 1)) = .75 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Puff"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Softness;
            CBUFFER_END
            float _CozyNight;
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv * 2 - 1;
                output.color = input.color;
                output.color.rgb *= lerp(1.0, .42, saturate(_CozyNight));
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float angle = atan2(uv.y, uv.x);
                // A few soft lobes round the edge, so a puff is a cloud, not a disc.
                float edge = 1 - .09 * (sin(angle * 3 + 1.3) + sin(angle * 5 - .7));
                float d = length(uv) / edge;
                half alpha = saturate(1 - smoothstep(1 - _Softness, 1, d)) * input.color.a;
                // A little shading: lighter at the top of the cloud.
                half3 colour = input.color.rgb * (.86 + .14 * saturate(uv.y * .5 + .5));
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
}
