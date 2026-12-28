// Reflections and shadows. See Lighting.cs, which draws the pictures used here.
#ifndef HOLLOW_PLANET_REFLECT
#define HOLLOW_PLANET_REFLECT
#include "Light.cginc"

UNITY_DECLARE_TEXCUBE(_Around); // the world as seen from the ship, blurred more in each smaller version
float4 _SkyColor, _GroundColor; // used in its place when reflections are off
float _Reflect, _Shadows;       // 1 when on

#define SHADOW_TILES 5
sampler2D _ShadowAtlas;               // how far each dot is from the sun, one tile per object
float4 _ShadowSize;                   // width and height of the atlas
float4x4 _ShadowFrom[SHADOW_TILES];   // from the world to a place in the atlas
float4 _ShadowBall[SHADOW_TILES];     // centre, and radius squared, of what each tile covers

/// rough 0 is a mirror, 1 is chalk.
float3 Around(float3 dir, float3 up, float rough)
{
    if (_Reflect > 0.5) return UNITY_SAMPLE_TEXCUBE_LOD(_Around, dir, rough * 6).rgb * 7;
    float edge = 0.08 + rough * 0.7;
    return lerp(_GroundColor.rgb, _SkyColor.rgb, smoothstep(-edge, edge, dot(dir, up))) * 3;
}

float Depth(float2 at) { return tex2Dlod(_ShadowAtlas, float4(at, 0, 0)).r; }

float SunShadow(float3 world, float3 normal)
{
    if (_Shadows < 0.5) return 1;
    for (int k = 0; k < SHADOW_TILES; k++)
    {
        float3 off = world - _ShadowBall[k].xyz;
        if (dot(off, off) >= _ShadowBall[k].w) continue;
        // Starting a little above the surface keeps it from shading itself.
        float3 at = mul(_ShadowFrom[k], float4(world + normal * sqrt(_ShadowBall[k].w) * 0.012, 1)).xyz;
        // Nine dots of the picture, weighted by how much of each lies under this point, so that edges have no steps.
        float2 p = at.xy * _ShadowSize.xy - 1, corner = floor(p), f = p - corner;
        float3 wx = float3(1 - f.x, 1, f.x), wy = float3(1 - f.y, 1, f.y);
        float lit = 0;
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                lit += wx[x] * wy[y] * saturate((Depth((corner + float2(x, y) + 0.5) / _ShadowSize.xy) - at.z) * 400 + 1);
        return lit * 0.25;
    }
    return 1;
}

/// Squeezes bright light into what a screen can show, the way film does.
float3 Film(float3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }

#endif
