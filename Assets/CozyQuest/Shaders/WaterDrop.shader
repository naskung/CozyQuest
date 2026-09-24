// Water running from the watering can's rose. A particle quad (stretched along its fall) becomes a clear drop with
// a bright glint; no texture needed.
Shader "CozyQuest/Water drop"
{
    Properties { _Glint("Glint", Range(0,2)) = .7 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Drop"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Glint;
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
                half body = saturate(1 - dot(input.uv, input.uv));
                half2 offset = input.uv - half2(-.3, .3);
                half glint = saturate(1 - dot(offset, offset) * 8) * _Glint;
                half3 color = input.color.rgb * (.72 + .28 * body) + glint;
                return half4(color, input.color.a * smoothstep(0, .4, body));
            }
            ENDHLSL
        }
    }
}
