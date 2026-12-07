#ifndef COZY_WORLD_INCLUDED
#define COZY_WORLD_INCLUDED
// What the lit shaders of the world share: thinning out between the camera and the wanderer, and leaning in the wind.
// Include after Core.hlsl.

// Set by WorldStreamer: the wanderer's chest (xyz) and how wide a way is cleared to them, in metres (w). Zero: nothing thins.
float4 _CozyFocus;

// Anything more than a metre nearer the camera than the wanderer's chest and within the cleared way is dropped in a 4 x 4
// ordered dither, fading in over the edge of the way and over the next metre and a half. "Nearer" is measured along the
// camera's view: for the high orthographic camera every ray is parallel, so the way runs back along its forward; for a
// perspective camera it runs to where the camera stands. What stands low beside the wanderer (a fence, a crate, the tool
// raised in their hands) is never nearer by that much, so it stays.
void CozySeeThrough(float3 positionWS, float4 positionCS, half amount)
{
    if (_CozyFocus.w <= 0 || amount <= 0) return;
    float3 back = unity_OrthoParams.w > .5 ? -GetViewForwardDir() : normalize(_WorldSpaceCameraPos - _CozyFocus.xyz);
    float3 fromFocus = positionWS - _CozyFocus.xyz;
    float nearer = dot(fromFocus, back);
    if (nearer < 1) return;
    float off = length(fromFocus - back * nearer);
    float fade = (1 - smoothstep(_CozyFocus.w * .5, _CozyFocus.w, off)) * saturate((nearer - 1) / 1.5) * amount;
    uint2 cell = uint2(positionCS.xy) & 3;
    const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    clip((bayer[cell.y * 4 + cell.x] + .5) / 16 - fade);
}

// A gentle lean in the wind. How far a point may lean, in metres, is baked into its model (uv.x: nothing at a tree's foot,
// most at its crown; a model without uvs never moves), and the material scales it (strength). Slow swells travel across
// the land from the west-south-west, with a quicker flutter on top, so neighbours never move in step.
float3 CozySway(float3 positionWS, float reach, half strength)
{
    float weight = reach * strength;
    if (weight <= 0) return positionWS;
    float t = _Time.y;
    float phase = dot(positionWS.xz, float2(.23, .31));
    float swell = sin(t * .8 + phase * .45) * .6 + sin(t * 1.9 + phase * 1.3) * .4;
    float flutter = sin(t * 4.7 + dot(positionWS, float3(2.1, 3.3, 1.7))) * .25;
    positionWS.xz += float2(.82, .57) * (weight * (swell + .25 + flutter));
    return positionWS;
}
// The fog for a point: measured along the camera's view from its near plane, as URP's own lit shaders measure it. Right for
// the high orthographic camera as for a perspective one; the clip-space shortcut (ComputeFogFactor of the clip z) is not,
// and laid a haze over everything near.
real CozyFog(float3 positionWS)
{
    float viewZ = -mul(UNITY_MATRIX_V, float4(positionWS, 1)).z;
    return ComputeFogFactorZ0ToFar(max(viewZ - _ProjectionParams.y, 0));
}
#endif
