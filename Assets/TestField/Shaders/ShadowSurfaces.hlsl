// The level surfaces a shadow can fall on besides the main floor: benches, pedestals and the floors of other rooms. Filled from
// the scene by ShadowSurfaces.cs. An empty one has half sizes under nothing.
#ifndef SHADOW_SURFACES_INCLUDED
#define SHADOW_SURFACES_INCLUDED

#define SURFACES 16
#define SURFACE_FIELDS float4 _Surface0, _Surface1, _Surface2, _Surface3, _Surface4, _Surface5, _Surface6, _Surface7, _Surface8, _Surface9, _Surface10, _Surface11, _Surface12, _Surface13, _Surface14, _Surface15, _TopsA, _TopsB, _TopsC, _TopsD;
#define SURFACE_AREAS { _Surface0, _Surface1, _Surface2, _Surface3, _Surface4, _Surface5, _Surface6, _Surface7, _Surface8, _Surface9, _Surface10, _Surface11, _Surface12, _Surface13, _Surface14, _Surface15 }
#define SURFACE_TOPS { _TopsA.x, _TopsA.y, _TopsA.z, _TopsA.w, _TopsB.x, _TopsB.y, _TopsB.z, _TopsB.w, _TopsC.x, _TopsC.y, _TopsC.z, _TopsC.w, _TopsD.x, _TopsD.y, _TopsD.z, _TopsD.w }

float Inside(float2 spot, float4 area)
{
    float2 within = area.zw - abs(spot - area.xy);
    return step(0, min(within.x, within.y));
}

#endif
