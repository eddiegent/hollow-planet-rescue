// Lets a headset draw for one eye only: 0 is both, 1 is left, 2 is right.
// Shapes for the other eye shrink to a single point before any of their dots are worked out.
#ifndef HOLLOW_PLANET_EYES
#define HOLLOW_PLANET_EYES

float _EyeOnly;

float4 ForThisEye(float4 pos)
{
    #if defined(USING_STEREO_MATRICES)
    if (_EyeOnly > 0.5 && abs(unity_StereoEyeIndex + 1 - _EyeOnly) > 0.5) return float4(0, 0, 0, 1);
    #endif
    return pos;
}

#endif
