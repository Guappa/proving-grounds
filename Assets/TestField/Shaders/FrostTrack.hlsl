// Made in part from AltPlay's code (https://github.com/Ladypoly/AltPlay) and outside this repository's licences: see CREDITS.md.
// Where the frost gun's track lies and what shape its ice has at any age, for the ice (FrostIce.shader) and the water that runs off it (FrostWater.shader).
// Before it: _Thickness, and LAID_FROM and LEAN_OF_NEWEST, the place and lean of the gun that lays the newest ice.
#ifndef FROST_TRACK
#define FROST_TRACK

Texture2D<float4> _Ring;

// The first four follow AltPlay's graphs, which write the places and carry the riders.
#define PLACES 256
#define LASTS 25.0
#define HALF_WIDTH 1.15
#define FARTHEST_NEXT 9.0
// AltPlay's own pieces of ice begin to shrink at this age, in seconds.
#define MELTS_FROM 19.0

float Random(float seed) { return frac(sin(seed * 12.9898) * 43758.5453); }

float Swells(float along)
{
    float cell = floor(along);
    return lerp(Random(cell), Random(cell + 1.0), smoothstep(0.0, 1.0, along - cell));
}

struct Place { float3 position; float when; float3 more; };

Place PlaceAt(int index)
{
    index &= PLACES - 1;
    float4 first = _Ring.Load(int3(index, 0, 0));
    Place place;
    place.position = first.xyz;
    place.when = first.w;
    place.more = _Ring.Load(int3(index, 1, 0)).xyz;
    return place;
}

Place Between(Place from, Place to, float share)
{
    from.position = lerp(from.position, to.position, share);
    from.when = lerp(from.when, to.when, share);
    from.more = lerp(from.more, to.more, share);
    return from;
}

// False where there is no ice. `openEnd` is -1 at the first end, 1 at the last and 0 between them.
bool Track(float index, float share, float lasts, out Place at, out float3 ahead, out float3 right, out float3 up, out float openEnd)
{
    at = (Place)0;
    ahead = right = up = 0;
    openEnd = 0;
    float now = _Time.y;
    int number = (int)round(index);
    Place here = PlaceAt(number);
    if (here.when <= 0.0 || here.when > now + 0.5 || now - here.when > lasts) return false;
    Place from = here, to = here;
    if (here.more.z == 1.0) openEnd = share < 0.5 ? -1.0 : 0.0;
    else
    {
        from = PlaceAt(number - 1);
        if (from.when > here.when || from.when <= 0.0) return false;
        from = Between(from, here, 0.5);
    }
    if (here.more.z == 2.0) openEnd = share > 0.5 ? 1.0 : openEnd;
    else
    {
        to = PlaceAt(number + 1);
        if (to.when >= here.when) to = Between(here, to, 0.5);
        else
        {
            // The newest reaches as far as the gun that lays it.
            to.position = LAID_FROM;
            float gap = distance(to.position, here.position);
            openEnd = share > 0.5 ? 1.0 : openEnd;
            if (gap > FARTHEST_NEXT) to = here;
            else
            {
                to.when = now;
                to.more = float3(LEAN_OF_NEWEST, here.more.y + gap, 0.0);
            }
        }
    }
    at = Between(Between(from, here, share), Between(here, to, share), share);
    ahead = lerp(here.position - from.position, to.position - here.position, share) + 0.001 * (to.position - from.position);
    ahead /= max(length(ahead), 1e-6);
    float3 level = float3(ahead.z, 0.0, -ahead.x);
    level /= max(length(level), 1e-6);
    float3 above = cross(ahead, level);
    float leanSine, leanCosine;
    sincos(at.more.x, leanSine, leanCosine);
    up = above * leanCosine + level * leanSine;
    right = level * leanCosine - above * leanSine;
    return true;
}

// How wide it is, of its full width: as it is laid and as the last of it goes.
float Grown(float age) { return min(0.4 + 0.6 * saturate(age / (0.014 * LASTS)), saturate((LASTS - age) / (0.15 * LASTS))); }

// 0 while it is hard, 1 when it is gone.
float Melted(float age) { return smoothstep(MELTS_FROM, LASTS, age); }

float SeedOf(float along, float side) { return along + (side > 0.0 ? 57.0 : 0.0); }

float ReachOf(float seed, float age) { return Grown(age) * (0.8 + 0.13 * Swells(seed * 1.1) + 0.07 * Swells(seed * 3.7 + 11.0)); }

// It thins from below, as riders stand on its top.
float ThicknessOf(float seed, float age) { return _Thickness * smoothstep(0.0, 0.5, Grown(age)) * (1.0 - 0.7 * Melted(age)) * (0.75 + 0.5 * Swells(seed * 0.8 + 5.0)); }

float IcicleNumber(float own, float index) { return own + 7.31 * round(index); }

float IcicleLength(float number, float age)
{
    float size = Random(number);
    return Grown(age) * (1.0 - 0.8 * Melted(age)) * (0.12 + 0.95 * size * size * size);
}

// `down`: 0 where it hangs, 1 at its tip.
float3 OnIcicle(float3 middle, float3 right, float3 up, float side, float number, float age, float along, float down)
{
    float seed = SeedOf(along, side);
    float3 spot = middle + right * (side * HALF_WIDTH * ReachOf(seed, age) * (0.8 + 0.12 * Random(number + 3.0)) + down * 0.05 * (Random(number + 9.0) - 0.5));
    spot -= up * ThicknessOf(seed, age) * 0.45;
    spot.y -= down * IcicleLength(number, age);
    return spot;
}

#endif
