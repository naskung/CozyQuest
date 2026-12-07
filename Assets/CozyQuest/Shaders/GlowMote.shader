// Pollen and dust hanging in the sunlight. A particle quad becomes a soft round glow; no texture needed.
Shader "CozyQuest/Glow mote"
{
    Properties { _Intensity("Intensity", Range(0,4)) = 1.4 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Mote"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Intensity;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv * 2 - 1; output.color = input.color;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half glow = saturate(1 - dot(input.uv, input.uv));
                glow *= glow;
                return half4(input.color.rgb * (glow * input.color.a * _Intensity), 0);
            }
            ENDHLSL
        }
    }
}
