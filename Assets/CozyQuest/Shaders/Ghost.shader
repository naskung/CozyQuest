// The see-through preview of a block or a plan the hammer is about to build: tinted green where it fits and red
// where it does not, a little of the block's own colour showing through, its edges brighter, breathing gently.
Shader "CozyQuest/Ghost"
{
    Properties
    {
        _BaseColor("Tint", Color) = (.55,1,.6,.45)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CozyNormals.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS; output.positionWS = p.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = CozyNormal(input.normalWS, input.positionWS, GetWorldSpaceNormalizeViewDir(input.positionWS), true);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1 - saturate(abs(dot(normal, view))), 2);
                half shade = .75 + .25 * saturate(normal.y * .5 + .5);
                half3 color = lerp(_BaseColor.rgb, input.color.rgb, .3) * shade + _BaseColor.rgb * rim * .6;
                half breathe = .85 + .15 * sin(_Time.y * 4);
                return half4(color, saturate(_BaseColor.a * (.7 + .6 * rim) * breathe));
            }
            ENDHLSL
        }
    }
}
