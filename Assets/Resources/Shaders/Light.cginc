// Light for everything outside. The planet sits at the origin. Low sunlight comes from the side wherever you
// are, so craters always have long shadows and there is never a dark half where things get hard to see.
// Deep in the caves the light comes from the lamps, which means from above.
#ifndef HOLLOW_PLANET_LIGHT
#define HOLLOW_PLANET_LIGHT

float3 SunDirection(float3 world)
{
    float3 up = world / max(length(world), 0.001);
    float3 side = cross(up, float3(0.36, 0.80, 0.48));
    float3 sun = normalize(up * 0.5 + side);
    return normalize(lerp(up + side * 0.25, sun, smoothstep(236, 252, length(world))));
}

#endif
