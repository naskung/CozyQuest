#ifndef COZY_NORMALS_INCLUDED
#define COZY_NORMALS_INCLUDED
// A mesh can carry a normal of no length at a few points (a sliver of a face too small to have had a direction when it was
// made). normalize() of it is not a number: the point lights as a black spot, ambient occlusion blurs it round, and bloom
// spreads it into a white blaze. Such a point takes its face's own normal instead (from how the position changes across the
// screen), turned towards the camera. Every other normal is normalised as before.
float3 CozyFaceNormal(float3 positionWS, float3 view)
{
    float3 face = cross(ddy(positionWS), ddx(positionWS));
    float length2 = dot(face, face);
    face = length2 > 1e-20 ? face * rsqrt(length2) : float3(0, 1, 0);
    return dot(face, view) < 0 ? -face : face;
}
// front: whether the face is seen from its front (a back face's normal is turned round).
float3 CozyNormal(float3 normalWS, float3 positionWS, float3 view, bool front)
{
    // Worked out before choosing: screen derivatives need every pixel of the quad to take the same path.
    float3 face = CozyFaceNormal(positionWS, view);
    float length2 = dot(normalWS, normalWS);
    return length2 > 1e-10 ? normalWS * rsqrt(length2) * (front ? 1 : -1) : face;
}
#endif
