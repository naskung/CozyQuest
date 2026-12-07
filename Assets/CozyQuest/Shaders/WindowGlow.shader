// Lamplight in the windows of an evening (Handmade.WindowLight): a copy of the glass, added over it. Each window's red and
// green (0..1, from where it is) set when its light goes on after dusk and off at bedtime; some are lit early in the
// morning too, and a few burn past midnight. The clock sets _CozyHour (0..24) and _CozyNight (0 day, 1 night).
Shader "CozyQuest/Window glow"
{
    Properties
    {
        _GlowColor("Lamplight", Color) = (1, .66, .32, 1)
        _Intensity("Intensity", Range(0, 6)) = 2.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                half _Intensity;
            CBUFFER_END
            float _CozyHour, _CozyNight;
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half lit : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float r = input.color.r, g = input.color.g, h = _CozyHour;
                float evening = step(17.2 + r * 1.8, h) * step(h, 21.2 + g * 2.6);
                float owl = step(.86, g) * step(h, 1.2 + r);
                float morning = step(.45, r) * step(5.2 + g, h) * step(h, 6.8 + r * .8);
                output.lit = saturate(evening + owl + morning) * saturate(.18 + _CozyNight * 1.6) * (.75 + .25 * input.color.b);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                return half4(_GlowColor.rgb * (_Intensity * input.lit), 0);
            }
            ENDHLSL
        }
    }
}
