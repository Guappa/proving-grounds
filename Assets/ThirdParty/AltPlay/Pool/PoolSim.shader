// AltPlay's water (Shaders/World/WaterWorld.shader and TouchWorld.shader) cut down to a pool. It steps itself in Custom Render Textures.
Shader "QuestWater/Pool/Water"
{
    Properties
    {
        [NoScaleOffset] _State("Water state", 2D) = "black" {}
        [NoScaleOffset] _Foam("Foam", 2D) = "black" {}
        [NoScaleOffset] _Touch("Touch", 2D) = "black" {}
        [NoScaleOffset] _Tiles("Tiles", 2D) = "black" {}
    }
    SubShader
    {
        Lighting Off Blend Off ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        // Declared again at full precision: phones read a plain sampler2D at 16 bits, too coarse for thin water.
        #define _SelfTexture2D _SelfTexture2D_low
        #include "UnityCustomRenderTexture.cginc"
        #undef _SelfTexture2D
        sampler2D_float _SelfTexture2D, _State, _Touch, _Tiles;
        sampler2D _Foam;
        #include "PoolShape.hlsl"

        static int2 _N;
        static float _Dx, _Dt, _FrameDt;
        int2 Begin(v2f_customrendertexture i)
        {
            _N = POOL_CELLS_WIDE;
            _Dx = POOL_SIZE.x / _N.x;
            // Never longer than waves can stand: under 72 frames a second the water slows down instead of blowing up.
            _Dt = _FrameDt = min(unity_DeltaTime.x, 0.66 * _Dx / (sqrt(9.81 * 2.6) + 1.6));
            return int2(i.globalTexcoord.xy * _N);
        }
        float2 CellPosition(int2 i) { return (float2(i) + 0.5 - 0.5 * _N) * _Dx; }
        float4 Cell(int2 i) { return float4((clamp(i, 0, _N - 1) + 0.5) / _N, 0, 0); }
        float4 Was(v2f_customrendertexture v) { return tex2Dlod(_SelfTexture2D, float4(v.globalTexcoord.xy, 0, 0)); }
        float4 StateAt(float2 p) { return tex2Dlod(_State, float4((floor(saturate(p / POOL_SIZE + 0.5) * POOL_CELLS_WIDE) + 0.5) / POOL_CELLS_WIDE, 0, 0)); }
        float4 TouchRow(int k, float row) { return tex2Dlod(_Touch, float4((k + 0.5) / TOUCHES, (row + 0.5) / 2.0, 0, 0)); }

        float4 PackNear(uint near) { return float4(near & 255u, (near >> 8) & 255u, (near >> 16) & 255u, near >> 24); }
        uint UnpackNear(float4 t) { uint4 n = (uint4)(t + 0.5) & 255u; return n.x | (n.y << 8) | (n.z << 16) | (n.w << 24); }
        uint Near(float2 p) { return UnpackNear(tex2Dlod(_Tiles, float4(p / POOL_SIZE + 0.5, 0, 0))); }

        // How much of the cell at p the body or hand holds, 0 to 1, where it reaches into the water.
        float Grip(int k, float4 at, float2 p, float level)
        {
            float r = k < BODIES ? 0.34 : 0.2;
            float low = k < BODIES ? at.y - 1.65 : at.y - 0.06;
            return (1.0 - smoothstep(0.45 * r, r, length(p - at.xz))) * smoothstep(0.0, 0.08, level - low);
        }
        void Push(inout float4 s, float2 p, uint near)
        {
            [branch] if (near == 0) return;
            float2 was = s.yz;
            for (int k = 0; k < TOUCHES; k++)
            {
                if (((near >> k) & 1u) == 0) continue;
                float4 at = TouchRow(k, 0);
                float2 off = p - at.xz;
                float grip = Grip(k, at, p, s.x + s.w);
                if (grip <= 0.0 || s.x < 0.01) continue;
                float3 v = TouchRow(k, 1).xyz;
                v.xz *= min(1.0, 2.6 / max(length(v.xz), 0.01));
                s.yz = lerp(s.yz, v.xz, (1.0 - exp(-14.0 * _Dt)) * grip);
                // Going in, it drives the water aside.
                s.yz += off / max(length(off), 0.05) * clamp(-v.y, 0.0, 3.0) * (k < BODIES ? 5.0 : 10.0) * _Dt * grip;
            }
            float cap = 0.3 * _Dx / _Dt, speed = length(s.yz);
            if (any(s.yz != was) && speed > cap) s.yz *= cap / speed;
        }
        float Churn(float2 p, float4 s)
        {
            uint near = Near(p);
            float foam = 0.0;
            if (s.x < 0.01) near = 0;
            [loop] for (int k = 0; near != 0 && k < TOUCHES; k++)
            {
                if (((near >> k) & 1u) == 0) continue;
                float3 v = TouchRow(k, 1).xyz;
                foam += Grip(k, TouchRow(k, 0), p, s.x + s.w) * (max(length(v.xz - s.yz) - 0.35, 0.0) * 1.8 + min(k < BODIES ? max(-v.y, 0.0) : abs(v.y), 3.0) * 1.5) * (k < BODIES ? 1.0 : 1.8);
            }
            return min(foam, 6.0) * _FrameDt;
        }
        // A slow swell from the deep end's wall, by the clock that all players share, so that the water laps at the walk-in end.
        float WaveMaker() { return 0.085 * sin(6.2831853 * _QWClock / 3.0) * (0.7 + 0.3 * sin(6.2831853 * _QWClock / 45.0)); }

        #define SOURCES(water, foam) \
            float4 At(int2 i) { return tex2Dlod(water, Cell(i)); } \
            float4 FoamAt(float2 uv) { return tex2Dlod(foam, float4(uv, 0, 0)); }
        ENDHLSL

        Pass
        {
            Name "Momentum"
            HLSLPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment Frag
            SOURCES(_SelfTexture2D, _Foam)
            #include "PoolCells.hlsl"
            float4 Frag(v2f_customrendertexture v) : SV_Target
            {
                [branch] if (POOL_RESTS) return Was(v);
                return MomentumCell(Begin(v));
            }
            ENDHLSL
        }
        Pass
        {
            Name "Continuity"
            HLSLPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment Frag
            SOURCES(_SelfTexture2D, _Foam)
            #include "PoolCells.hlsl"
            float4 Frag(v2f_customrendertexture v) : SV_Target
            {
                int2 i = Begin(v);
                float2 p = CellPosition(i);
                float bed = PoolBed(p.x);
                // A headset that slept can lose the texture: an empty cell starts again from still water.
                float4 was = Was(v);
                [branch] if (dot(abs(was), 1) == 0.0) return float4(max(POOL_LEVEL - bed, 0.0), 0.0, 0.0, bed);
                [branch] if (POOL_RESTS) return was;
                float4 s = ContinuityCell(i);
                s.w = bed;
                // The last part keeps the level where it belongs, whatever the waves and bodies add up to.
                if (i.x == 0) s.x += (WaveMaker() * s.x / _Dx + 2.0 * (POOL_LEVEL - s.x - s.w)) * _Dt;
                Push(s, p, Near(p));
                return s;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Foam"
            HLSLPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment Frag
            SOURCES(_State, _SelfTexture2D)
            #include "PoolCells.hlsl"
            float4 Frag(v2f_customrendertexture v) : SV_Target
            {
                [branch] if (POOL_RESTS) return Was(v);
                float4 foam, surf;
                int2 i = Begin(v);
                SurfaceCell(i, foam, surf);
                foam.x = min(foam.x + Churn(CellPosition(i), At(i)), 2.0);
                return foam;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Surface"
            HLSLPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment Frag
            SOURCES(_State, _Foam)
            #include "PoolCells.hlsl"
            float4 Frag(v2f_customrendertexture v) : SV_Target
            {
                float4 was = Was(v), foam, surf;
                [branch] if (POOL_RESTS && abs(was.x) > 1e-4) return was; // height 0: worked out before there was water
                SurfaceCell(Begin(v), foam, surf);
                return surf;
            }
            ENDHLSL
        }
        Pass
        {
            // Row 0: where players and hands are, counted from the pool's middle. Row 1: how fast.
            Name "Touch"
            HLSLPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment Frag
            float4 _QWBody0, _QWBody1, _QWBody2, _QWBody3, _QWBody4, _QWBody5, _QWBody6, _QWBody7,
                   _QWBody8, _QWBody9, _QWBody10, _QWBody11, _QWBody12, _QWBody13, _QWBody14;
            #include "../Shaders/World/TouchGlobals.hlsl"
            float4 Row(int k, float row) { return tex2Dlod(_SelfTexture2D, float4((k + 0.5) / TOUCHES, (row + 0.5) / 2.0, 0, 0)); }
            float4 Now(int k)
            {
                float4 at[TOUCHES] = { _QWBody0, _QWBody1, _QWBody2, _QWBody3, _QWBody4, _QWBody5, _QWBody6, _QWBody7,
                    _QWBody8, _QWBody9, _QWBody10, _QWBody11, _QWBody12, _QWBody13, _QWBody14, TOUCH_OF(_QWMe),
                    TOUCH_OF(_QWHand0), TOUCH_OF(_QWHand1),
                    TOUCH_OF(_QWOther0), TOUCH_OF(_QWOther1), TOUCH_OF(_QWOther2), TOUCH_OF(_QWOther3),
                    TOUCH_OF(_QWOther4), TOUCH_OF(_QWOther5), TOUCH_OF(_QWOther6), TOUCH_OF(_QWOther7) };
                // This player also comes in the list of all players: once is enough.
                if (k < BODIES - 1 && distance(at[k].xyz, at[BODIES - 1].xyz) < 0.4) return 0;
                if (dot(abs(at[k].xyz), 1) == 0.0) return 0;
                return float4(at[k].x - POOL_MID.x, at[k].y, at[k].z - POOL_MID.y, at[k].w);
            }
            float4 Frag(v2f_customrendertexture v) : SV_Target
            {
                int k = (int)(v.globalTexcoord.x * TOUCHES);
                float4 now = Now(k);
                if (v.globalTexcoord.y < 0.5) return now;
                float3 was = Row(k, 0).xyz, way = now.xyz - was;
                // Arriving, leaving and teleporting are not pushes.
                if (dot(abs(was), 1) == 0.0 || dot(abs(now.xyz), 1) == 0.0 || dot(way, way) > 0.5) return 0;
                return float4(lerp(Row(k, 1).xyz, way / max(unity_DeltaTime.x, 0.004), 0.4), 0);
            }
            ENDHLSL
        }
        Pass
        {
            // Which of them are near each 2 m of the pool.
            Name "Tiles"
            HLSLPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment Frag
            float4 Frag(v2f_customrendertexture v) : SV_Target
            {
                const float side = POOL_SIZE.x / TILES.x;
                float2 centre = (floor(v.globalTexcoord.xy * TILES) + 0.5) * side - 0.5 * POOL_SIZE;
                uint near = 0;
                for (int k = 0; k < TOUCHES; k++)
                {
                    float3 t = TouchRow(k, 0).xyz;
                    float2 d = abs(t.xz - centre);
                    if (dot(abs(t), 1) > 0.0 && max(d.x, d.y) < 0.5 * side + TOUCH_REACH) near |= 1u << k;
                }
                return PackNear(near);
            }
            ENDHLSL
        }
        Pass
        {
            // Drops of water, one to a column. Row 0: place and seconds left, row 1: speed.
            Name "Drops"
            HLSLPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment Frag
            float4 _QWThing0, _QWThing1, _QWThing2, _QWThing3; // place in the world, its foot, and half its width
            // In whole numbers: a sine's last digits come in steps, which line the drops up.
            float Hash(float n)
            {
                uint x = asuint(n) * 747796405u + 2891336453u;
                x = ((x >> ((x >> 28) + 4u)) ^ x) * 277803737u;
                return ((x >> 22) ^ x) * (1.0 / 4294967296.0);
            }
            // How hard the water runs into the pool's wall, `along` metres round its three sides; and where that is and which way is in.
            float WallHit(float along, out float2 p, out float2 inward)
            {
                float2 half_ = 0.5 * POOL_SIZE;
                inward = along < POOL_SIZE.y ? float2(1, 0) : along < POOL_SIZE.y + POOL_SIZE.x ? float2(0, 1) : float2(0, -1);
                p = inward.x > 0.0 ? float2(-half_.x, along - half_.y) : float2(frac((along - POOL_SIZE.y) / POOL_SIZE.x) * POOL_SIZE.x - half_.x, -inward.y * half_.y);
                float4 there = StateAt(p + inward * 0.2);
                float crest = StateAt(p + inward * 0.07).x + there.w - POOL_LEVEL;
                p += inward * 0.03;
                return there.x > 0.05 ? smoothstep(0.0015, 0.008, max(-dot(there.yz, inward), 0.0) * max(crest, 0.0)) : 0.0;
            }
            float Breaks(float2 p) { return tex2Dlod(_Foam, float4(p / POOL_SIZE + 0.5, 0, 0)).w; }
            float2 OnSlope(float a, float b) { return float2(0.5 * POOL_SIZE.x - 7.0 * a, (b - 0.5) * POOL_SIZE.y); }

            struct Hit { float2 at, way; float strength, reach, outward, chosen; };
            void Take(inout Hit best, Hit other, float dice)
            {
                // Every place that is hit gets its share, not the hardest alone.
                other.chosen = saturate(4.0 * other.strength) * (0.3 + 0.7 * dice);
                if (other.chosen > best.chosen) best = other;
            }

            // Spray where a wave hits. 64 drops make a burst: together they look for a hard hit once a second and leave from there within a moment.
            // Calm water runs at most 0.04 m/s into a wall and breaks nowhere, so it throws none.
            #define BURST 64
            Hit HardestHit(float dice)
            {
                Hit best = (Hit)0;
                UNITY_UNROLL for (int i = 0; i < 8; i++)
                {
                    float a = Hash(dice + 13.7 + i), b = Hash(dice + 41.1 + i), c = Hash(dice + 67.3 + i);
                    Hit wall = (Hit)0;
                    wall.strength = WallHit(a * (POOL_SIZE.y + 2.0 * POOL_SIZE.x), wall.at, wall.way);
                    wall.reach = 0.5;
                    wall.outward = 0.5;
                    Take(best, wall, c);

                    Hit slope = (Hit)0;
                    slope.at = OnSlope(b, c);
                    float2 flow = StateAt(slope.at).yz;
                    float pace = length(flow);
                    slope.way = flow / max(pace, 0.01);
                    slope.strength = smoothstep(0.1, 0.6, Breaks(slope.at)) * smoothstep(0.3, 1.0, pace);
                    slope.reach = 0.45;
                    slope.outward = min(pace, 1.5);
                    Take(best, slope, a);
                }
                float4 things[THINGS] = { _QWThing0, _QWThing1, _QWThing2, _QWThing3 };
                UNITY_UNROLL for (int k = 0; k < BODIES + THINGS; k++)
                {
                    bool body = k < BODIES;
                    float4 at = body ? TouchRow(k, 0) : things[max(k - BODIES, 0)];
                    bool someone = dot(abs(at.xyz), 1) > 0.0;
                    if (!body) at.xz -= POOL_MID;
                    float4 there = StateAt(at.xz);
                    float pace = length(there.yz), wide = body ? 0.2 : at.w, foot = body ? at.y - 1.65 : at.y;
                    float2 flow = there.yz / max(pace, 0.01);
                    Hit thing = (Hit)0;
                    thing.at = at.xz - flow * (wide + 0.04);
                    thing.way = -flow;
                    thing.strength = someone && foot < there.x + there.w ? smoothstep(0.4, 1.3, pace) : 0.0;
                    // Who runs or swims throws splashes already.
                    if (body) thing.strength *= 1.0 - smoothstep(0.4, 0.9, length(TouchRow(k, 1).xz));
                    thing.reach = 1.1 * wide;
                    thing.outward = 0.4;
                    Take(best, thing, Hash(dice + 91.3 + k));
                }
                return best;
            }
            float4 Spray(int slot, bool first)
            {
                int burst = (int)((uint)(slot - SPLASHES) / BURST);
                float turn = _Time.y + burst * 0.618, dice = slot * 7.13 + floor(turn) * 3.7;
                // The drops of a burst leave one after another, over a tenth of a second.
                if (abs(frac(turn) - 0.05 - 0.1 * Hash(dice + 2.9)) > 0.03) return 0;
                Hit hit = HardestHit(burst * 5.3 + floor(turn) * 11.9);
                float a = Hash(dice + 13.7) * 2.0 - 1.0, b = Hash(dice + 21.1) * 2.0 - 1.0, c = Hash(dice + 27.3), high = Hash(dice + 41.3);
                float2 across = float2(-hit.way.y, hit.way.x), p = hit.at + across * a * abs(a) * hit.reach;
                float4 s = StateAt(p);
                bool flies = hit.strength > 0.0 && c < 0.4 + hit.strength && all(abs(p) < 0.5 * POOL_SIZE) && s.x > 0.02;
                // Highest in the middle of the burst, fanning out to its sides.
                float up = (1.5 + 2.6 * hit.strength) * (0.3 + 0.7 * high) * (1.0 - 0.45 * abs(a));
                float2 out_ = hit.way * hit.outward * (0.3 + 1.1 * Hash(dice + 33.3)) + across * (0.8 * a + 0.25 * b);
                // It lives until it is back at the water.
                float4 made = first ? float4(p.x, s.x + s.w + 0.01, p.y, 0.2 * up + 0.08) : float4(out_.x, up, out_.y, 0);
                return flies ? made : 0.0;
            }
            float4 Frag(v2f_customrendertexture v) : SV_Target
            {
                [branch] if (POOL_RESTS) return Was(v);
                float x = (floor(v.globalTexcoord.x * DROPS) + 0.5) / DROPS, dt = min(unity_DeltaTime.x, 0.03);
                int slot = (int)(x * DROPS);
                bool first = v.globalTexcoord.y < 0.5;
                float4 at = tex2Dlod(_SelfTexture2D, float4(x, 0.25, 0, 0)), fly = tex2Dlod(_SelfTexture2D, float4(x, 0.75, 0, 0));
                if (at.w > 0.0)
                {
                    fly.y -= 9.8 * dt;
                    at.xyz += fly.xyz * dt;
                    at.w -= dt;
                    return first ? at : fly;
                }
                // Both rows throw the same dice.
                float dice = slot * 7.13 + frac(_Time.y * 0.37) * 311.7;
                float3 r = float3(Hash(dice), Hash(dice + 1.7), Hash(dice + 4.1)) * 2.0 - 1.0;
                [branch] if (slot >= SPLASHES)
                {
                #if POOL_SPRAY
                    return Spray(slot, first);
                #else
                    return 0;
                #endif
                }
                int k = slot < 128 ? BODIES + (slot >> 6) : (int)((uint)(slot - 128) % (uint)BODIES);
                float4 from = TouchRow(k, 0);
                float3 speed = TouchRow(k, 1).xyz;
                if (dot(abs(from.xyz), 1) == 0.0) return 0;
                float2 p = from.xz + r.xy * (k < BODIES ? 0.22 : 0.07);
                if (any(abs(p) > 0.5 * POOL_SIZE)) return 0;
                float4 s = StateAt(p);
                float level = s.x + s.w, pace = length(speed);
                bool through = k < BODIES ? from.y - 1.65 < level : abs(from.y - level) < 0.16;
                float strength = saturate((pace - 0.5) / 2.0);
                if (s.x < 0.03 || !through || Hash(dice + 9.3) > strength * 14.0 * dt) return 0;
                pace = min(pace, 4.0);
                float3 out_ = float3(0.4 * speed.x, 0.9 + 0.65 * pace * (0.6 + 0.4 * r.z), 0.4 * speed.z) + float3(r.x, 0.0, r.y) * (0.35 + 0.35 * pace);
                return first ? float4(p.x, level + 0.02, p.y, 0.45 + 0.25 * r.z + 0.08 * pace) : float4(out_, 0);
            }
            ENDHLSL
        }
    }
}
