#ifndef TESTFIELD_LAND_LIGHT
#define TESTFIELD_LAND_LIGHT

// The painted sky's own colour at its horizon, in linear light.
#define LAND_HORIZON half3(0.611h, 0.768h, 0.871h)
// What the sky alone gives where the sun does not reach, as a share of full light.
#define LAND_SHADOW half3(0.36h, 0.42h, 0.50h)
#define LAND_MIDDLE float2(18.0, 46.5)

// Far things fade into the horizon, and the land's own rim is gone from sight wherever it is seen from.
half LandHaze(float3 positionWS)
{
    float away = distance(positionWS, _WorldSpaceCameraPos);
    float haze = 1.0 - exp(-pow(max(away - 25.0, 0.0) / 620.0, 1.5));
    float rim = smoothstep(470.0, 660.0, distance(positionWS.xz, LAND_MIDDLE)) * smoothstep(60.0, 260.0, away);
    return (half)max(haze, rim);
}

half3 LandShade(half light) { return lerp(LAND_SHADOW, half3(1.0h, 1.0h, 1.0h), light); }

#endif
