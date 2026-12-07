// Soft shafts of late sun. Each beam is a strip that turns about its own axis to face the camera,
// fades at both ends and wherever it meets the ground, and adds light rather than covering anything.
Shader "CozyQuest/Sunbeam"
{
    Properties
    {
        _Intensity("Intensity", Range(0,2)) = .5
        _Shimmer("Shimmer", Range(0,1)) = .35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Beam"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Intensity, _Shimmer;
            CBUFFER_END
            // normal: the beam's axis. uv.x: -1 or 1 across. uv.y: 0 at the top, 1 at the ground. uv2: width at top and foot.
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 width : TEXCOORD1; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screen : TEXCOORD1; half4 color : COLOR; half seed : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 position = TransformObjectToWorld(input.positionOS.xyz);
                float3 axis = normalize(TransformObjectToWorldDir(input.normalOS));
                float3 side = normalize(cross(axis, normalize(GetCameraPositionWS() - position)));
                position += side * input.uv.x * lerp(input.width.x, input.width.y, input.uv.y);
                output.positionCS = TransformWorldToHClip(position);
                output.screen = ComputeScreenPos(output.positionCS);
                output.uv = input.uv; output.color = input.color;
                output.seed = frac(dot(input.positionOS.xz, float2(.13, .29)));
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half across = 1 - abs(input.uv.x);
                across = across * across * (3 - 2 * across);
                half along = smoothstep(0, .3, input.uv.y) * (1 - smoothstep(.62, 1, input.uv.y));
                half streaks = 1 - _Shimmer + _Shimmer * (.5 + .5 * sin(input.uv.x * 7.3 + input.seed * 40 + _Time.y * .35));
                float2 screen = input.screen.xy / input.screen.w;
                float scene = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams);
                half contact = saturate((scene - input.screen.w) / 3);
                half strength = input.color.a * across * along * streaks * contact * _Intensity;
                return half4(input.color.rgb * strength, 0);
            }
            ENDHLSL
        }
    }
}
