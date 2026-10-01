// A miniature's tilt-shift (TiltShiftFeature): sharp across the middle of the view, a soft round blur growing towards the
// top and the bottom (a little faster at the top, which is farther off), so the village reads as a model on a table.
Shader "CozyQuest/Tilt shift"
{
    Properties
    {
        _Band ("Sharp band, share of the screen's height", Range(0, 1)) = .42
        _Fade ("How far the blur takes to grow, share of the height", Range(.05, 1)) = .3
        _Radius ("Most blur, in pixels", Range(0, 12)) = 5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "Tilt shift"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float _Band, _Fade, _Radius;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float off = uv.y - .5;
                off = off > 0 ? off * 1.2 : off;
                float blur = saturate((abs(off) - _Band * .5) / _Fade);
                float radius = blur * blur * _Radius;
                half4 centre = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                if (radius < .1) return centre;
                // A soft disc of taps on the golden angle (Vogel's spiral), weighted towards the middle.
                half4 sum = centre; float weight = 1;
                const int taps = 16;
                [unroll] for (int i = 0; i < taps; i++)
                {
                    float r = sqrt((i + .5) / taps), a = i * 2.39996323;
                    float2 o = float2(cos(a), sin(a)) * r * radius * _BlitTexture_TexelSize.xy;
                    float w = 1.25 - r;
                    sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + o) * w;
                    weight += w;
                }
                return sum / weight;
            }
            ENDHLSL
        }
    }
}
