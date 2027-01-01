// The pool of area 10 and where it lies. The same numbers as in PoolWater.cs.
#ifndef POOL_SHAPE
#define POOL_SHAPE
#define POOL_MID float2(-19.0, 89.0)
#define POOL_SIZE float2(28.0, 12.0)
#define POOL_CELLS_WIDE int2(196, 84) // 14 cm, as AltPlay's
#define POOL_LEVEL -0.15
#define POOL_DEEP 2.5
#define POOL_SLOPE (2.5 / 16.0) // the floor rises over 16 m to the walk-in end
// The floor at a place counted from the pool's middle.
float PoolBed(float x) { return max(-POOL_DEEP, (x - 0.5 * POOL_SIZE.x) * POOL_SLOPE); }

#define BODIES 16
#define HANDS 2
#define OTHERS 8 // hands of other players: left and right of the first four in the space
#define TOUCHES 26
#define TILES int2(14, 6)
#define TOUCH_REACH 0.95
#define SPLASHES 192 // drops thrown by players: 64 for each hand, 64 for bodies
#define DROPS 704 // the rest is spray: the most that can be in the air at once
#define THINGS 4 // props that stand in the water
#define POOL_SPRAY 1 // 0: no spray where waves hit

float _QWClock;
#ifndef QUEST_WATER_SEA_SET
float _QWRest; // SeaSet.hlsl has it too
#endif
// The graph "Sea level here" says that they are elsewhere: then the water stands still, and costs next to nothing.
#define POOL_RESTS (_QWRest > 0.5)
#endif
