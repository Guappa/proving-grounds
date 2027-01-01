#ifndef TESTFIELD_LAND_MAPS
#define TESTFIELD_LAND_MAPS

// LandMaps.cs paints both. Land: far colour, and in alpha the light left under trees. Near: worn soil, tuft size, light.
TEXTURE2D(_LandMap); SAMPLER(sampler_LandMap);
TEXTURE2D(_NearMap); SAMPLER(sampler_NearMap);

// The mean colour of Grass.png.
#define GRASS_MEAN half3(0.1432h, 0.1813h, 0.033h)

struct LandHere { half3 colour; half worn, tuft, light; };

LandHere ReadLand(float2 place, float4 landFrame, float4 nearFrame)
{
    float2 landUV = (place - landFrame.xy) * landFrame.z + 0.5;
    float2 nearUV = (place - nearFrame.xy) * nearFrame.z + 0.5;
    half4 land, near;
    #if defined(LAND_IN_VERTEX)
    land = SAMPLE_TEXTURE2D_LOD(_LandMap, sampler_LandMap, landUV, 0);
    near = SAMPLE_TEXTURE2D_LOD(_NearMap, sampler_NearMap, nearUV, 0);
    #else
    land = SAMPLE_TEXTURE2D(_LandMap, sampler_LandMap, landUV);
    near = SAMPLE_TEXTURE2D(_NearMap, sampler_NearMap, nearUV);
    #endif
    float2 fromMiddle = abs(nearUV - 0.5);
    half inside = (half)(1.0 - smoothstep(0.46, 0.495, max(fromMiddle.x, fromMiddle.y)));
    LandHere here;
    here.colour = land.rgb;
    here.worn = near.r * inside;
    here.tuft = near.g;
    here.light = lerp(land.a, near.b, inside);
    return here;
}

#endif
