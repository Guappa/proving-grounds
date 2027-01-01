// What the pool's surface and its lining share: AltPlay's look (Shaders/QuestLook.hlsl, QuestBeach.hlsl) over a tiled floor in place of sand.
#ifndef POOL_DRAW
#define POOL_DRAW
#include "../Shaders/QuestLook.hlsl"
#include "PoolShape.hlsl"

TEXTURE2D(_Surf); // drawn height, signed depth, slope
TEXTURE2D(_DetailTex);  SAMPLER(sampler_DetailTex);
TEXTURE2D(_PatternTex); SAMPLER(sampler_PatternTex);
TEXTURE2D(_TileTex);    SAMPLER(sampler_TileTex);

#define TILE_PIXELS 432.0
#define TILE_AT float4(0.76953125, 0.01953125, 0.2109375, 0.2109375) // where the tiles lie in the atlas inside their padding, see SiteAtlas.json
#define TILE_SIDE 4.0

float2 PoolUV(float2 local) { return local / POOL_SIZE + 0.5; }

// Metres of water over a place; below 0 in the air.
float PoolOver(float3 eye)
{
    float2 local = eye.xz - POOL_MID;
    if (any(abs(local) > 0.5 * POOL_SIZE) || eye.y > 0.5) return -1.0;
    float4 at = SAMPLE_TEXTURE2D_LOD(_Surf, sampler_LinearClamp, PoolUV(local), 0);
    return at.y > 0.0 ? at.x - eye.y : -1.0;
}
float PoolOverEyes() { return PoolOver(MiddleEye()); }

half3 Tiles(float2 at, float metresToPixel)
{
    float2 cell = frac(at / TILE_SIDE);
    float lod = clamp(log2(max(metresToPixel, 1e-5) * TILE_PIXELS / TILE_SIDE) - 0.5, 0.0, 4.5);
    // Half a texel in, so that no neighbour in the atlas shows.
    float edge = 0.5 * exp2(lod) / TILE_PIXELS;
    return half3(SAMPLE_TEXTURE2D_LOD(_TileTex, sampler_TileTex, TILE_AT.xy + clamp(cell, edge, 1.0 - edge) * TILE_AT.zw, lod).rgb);
}

// The tiles under water at a place counted from the pool's middle, lit by the sun through the waves. N points into the pool.
half3 PoolFloor(float3 at, half3 N, float metresToPixel, half net)
{
    float2 on = abs(N.y) > 0.5h ? at.xz + 0.5 * POOL_SIZE : float2(abs(N.x) > 0.5h ? at.z + 0.5 * POOL_SIZE.y : at.x + 0.5 * POOL_SIZE.x, at.y);
    half3 c = Tiles(on, metresToPixel);
    // The rim's shadow: where the sun's ray left the pool on its way here. In water it comes down steeper.
    float2 rim = at.xz + SUN_DIR.xz * (0.75 * -at.y / SUN_DIR.y);
    float2 inside = 0.5 * POOL_SIZE - abs(rim);
    half lit = half(smoothstep(-0.1, 0.15, min(rim.x > 0.0 ? 1.0 : inside.x, inside.y)));
    half falls = saturate(dot(N, SUN_DIR));
    return c * (SKY_AMBIENT * (0.75h + 0.25h * N.y) + SUN_COLOR * (0.36h * lit * falls * (0.45h + 1.5h * net)));
}

half Net(float2 xz, float texels)
{
    float t = _QWClock;
    half net = SAMPLE_TEXTURE2D_LOD(_DetailTex, sampler_DetailTex, xz * 0.22 + t * (47.0 / 3600.0), texels + log2(0.22)).z;
    return net * (SAMPLE_TEXTURE2D_LOD(_DetailTex, sampler_DetailTex, xz.yx * 0.17 - t * (33.0 / 3600.0), texels + log2(0.17)).z + 0.35h);
}
#define NET_MEAN 0.15h // what the lines come to, averaged over the floor
// How much of the lines is left for eyes in the air: all of it near by and looking down, a third far off at a flat look.
half NetKept(float3 fromEye)
{
    float far = dot(fromEye, fromEye);
    half down = half(-fromEye.y * rsqrt(max(far, 1e-4)));
    return (0.4h + 0.6h * half(1.0 / (1.0 + far * far * 2e-4))) * (0.6h + 0.4h * smoothstep(0.1h, 0.5h, down));
}
half NetFromAbove(float2 xz, float texels, half kept) { return lerp(NET_MEAN, Net(xz, texels + 1.5 * (1.0h - kept)), kept); }

// Rounded off between the water's cells (cubic, from four soft reads): plain soft reads show the 14 cm squares as steps.
float4 Rounded(Texture2D map, float2 uv)
{
    const float2 n = POOL_CELLS_WIDE;
    float2 p = uv * n - 0.5, i = floor(p), f = p - i, g = 1.0 - f;
    float2 w0 = g * g * g / 6.0, w1 = (4.0 - 6.0 * f * f + 3.0 * f * f * f) / 6.0, w3 = f * f * f / 6.0, w2 = 1.0 - w0 - w1 - w3;
    float2 low = w0 + w1, high = w2 + w3, a = (i - 0.5 + w1 / low) / n, b = (i + 1.5 + w3 / high) / n;
    return low.y * (low.x * SAMPLE_TEXTURE2D_LOD(map, sampler_LinearClamp, a, 0) + high.x * SAMPLE_TEXTURE2D_LOD(map, sampler_LinearClamp, float2(b.x, a.y), 0))
         + high.y * (low.x * SAMPLE_TEXTURE2D_LOD(map, sampler_LinearClamp, float2(a.x, b.y), 0) + high.x * SAMPLE_TEXTURE2D_LOD(map, sampler_LinearClamp, b, 0));
}
// Metres of water the light crosses between a place `sunk` under the surface and the eye. Bent as it leaves the water, it never gets as long as the look is flat.
half WaterPath(float3 V, float sunk, float depth)
{
    float upward = max(V.y, 0.0);
    return half(sunk * sqrt(1.0 + 0.5625 * (1.0 - upward * upward) / (0.4375 + 0.5625 * upward * upward)) + depth * 0.6);
}
half3 WaterBody(half sunk) { return lerp(half3(0.02, 0.27, 0.30), half3(0.006, 0.11, 0.20), 1.0h - exp(-0.3h * sunk)) * WEATHER_TINT; }
half WaterVeil(half path) { return 1.0h - exp(-0.11h * path); }
half3 WaterThrough(half path) { return saturate(exp(-path * half3(0.30, 0.066, 0.050))); }

// What a look down through the water at a place on its surface meets: the pool's flat floor, its slope or a wall, whichever comes first.
// The look goes straight on and only wavers with the ripples: players and props can't be bent, and tiles bent beneath them would lie elsewhere.
struct Below
{
    float3 hit;
    half3 normal;
    float sunk;
    half path;   // metres of water the light crosses
    half3 body;  // the water's own colour
    half veil;   // how much of it lies over what is in the water; the lining takes the rest of the tint
};
// `at` counts from the pool's middle. V points at the eye, `s` is the surface's slope with its ripples.
Below PoolBelow(float3 at, half3 V, half2 s)
{
    Below below;
    float2 lean = (float2)V.xz / max(V.y, 0.03) + (float2)s * 0.25; // sideways for each metre down
    float2 half_ = 0.5 * POOL_SIZE;
    float flat_ = at.y + POOL_DEEP;
    float falls = 1.0 - lean.x * POOL_SLOPE; // none when the slope drops away faster than the look does
    float sloped = falls > 1e-3 ? (at.y - (at.x - half_.x) * POOL_SLOPE) / falls : 1e3;
    float west = lean.x > 1e-3 ? (at.x + half_.x) / lean.x : 1e3;
    float side = abs(lean.y) > 1e-3 ? (lean.y > 0.0 ? at.z + half_.y : half_.y - at.z) / abs(lean.y) : 1e3;
    below.sunk = max(min(min(flat_, sloped), min(west, side)), 0.0);
    below.normal = below.sunk == west ? half3(1, 0, 0) : below.sunk == side ? half3(0, 0, lean.y > 0.0 ? 1 : -1) : half3(0, 1, 0);
    below.hit = at - float3(lean.x, 1.0, lean.y) * below.sunk;
    below.path = WaterPath(V, below.sunk, -below.hit.y);
    below.body = WaterBody(half(below.sunk));
    below.veil = WaterVeil(below.path);
    return below;
}
half2 Ripples(float2 xz, float texels, half deep, out half2 wind)
{
    half2 r1 = SAMPLE_TEXTURE2D_LOD(_DetailTex, sampler_DetailTex, xz * 0.31 + _QWClock * float2(76.0 / 3600.0, 122.0 / 3600.0), texels + log2(0.31)).xy * 2.0h - 1.0h;
    half2 r2 = SAMPLE_TEXTURE2D_LOD(_DetailTex, sampler_DetailTex, xz.yx * 0.083 + _QWClock * float2(-40.0 / 3600.0, 58.0 / 3600.0), texels + log2(0.083)).xy * 2.0h - 1.0h;
    wind = r1 + r2;
    return (r1 * 0.6h + r2) * 0.07h * smoothstep(0.0h, 0.35h, deep); // walls keep the wind out: less than half of the sea's
}
#endif
