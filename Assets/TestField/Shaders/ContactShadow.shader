// A soft shadow under a loose prop in its own outline, whichever way it lies, on the floor, slope or bench below it: the facility has no live light to cast one.
Shader "TestField/ContactShadow"
{
    Properties
    {
        _Strength ("Strength", Range(0, 1)) = 0.88
        _Blur ("Edge softness (m)", Float) = 0.2
        _FadeHeight ("Gone at this height (m)", Float) = 1.8
        [NoScaleOffset] _Views ("Outlines from all round (ShadowViews.cs)", 2D) = "black" {}
        [NoScaleOffset] _Ground ("Height of the ground (ShadowSurfaces.cs)", 2D) = "black" {}
        _GroundArea ("Ground: least x z, size x z", Vector) = (0, 0, 1, 1)
        _Surface0 ("Surface 1: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface1 ("Surface 2: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface2 ("Surface 3: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface3 ("Surface 4: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface4 ("Surface 5: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface5 ("Surface 6: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface6 ("Surface 7: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface7 ("Surface 8: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface8 ("Surface 9: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface9 ("Surface 10: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface10 ("Surface 11: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface11 ("Surface 12: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface12 ("Surface 13: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface13 ("Surface 14: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface14 ("Surface 15: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface15 ("Surface 16: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _TopsA ("Tops of surfaces 1 to 4 (m)", Vector) = (0, 0, 0, 0)
        _TopsB ("Tops of surfaces 5 to 8 (m)", Vector) = (0, 0, 0, 0)
        _TopsC ("Tops of surfaces 9 to 12 (m)", Vector) = (0, 0, 0, 0)
        _TopsD ("Tops of surfaces 13 to 16 (m)", Vector) = (0, 0, 0, 0)
        [ToggleUI] _SeeThrough ("See-through: throws no live shadow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Lay
            #pragma fragment Darken
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ShadowSurfaces.hlsl"

            #define PROUD 0.004
            // Metres the shadow widens for each metre its piece is above the floor.
            #define SPREAD 0.4
            // Within these heights a touching underside goes from dark to pale, and what is left of it above them.
            #define TOUCH 0.12
            #define AWAY 0.65
            // The live shadow of a small or flat piece hides beneath it, so the soft one stays. Between these heights of its top
            // over the floor the live one comes out and takes over, until only the dark line where the prop touches down is left.
            #define LIVE_HIDDEN 0.29
            #define LIVE_SHOWS 0.42
            #define LIVE_BLUR 0.05
            #define LIVE_TOUCH 0.02
            // As in ShadowViews.cs: views along each side of a prop's block, texels along each side of a view, views in a row of the picture.
            #define VIEWS 13
            #define TILE 28
            #define ACROSS 73
            // The ground is one slope where both halves of a step across it rise alike.
            #define SLOPE_STEP 0.25
            #define SAME_SLOPE 0.03

            CBUFFER_START(UnityPerMaterial)
                SURFACE_FIELDS
                float4 _GroundArea, _Views_TexelSize;
                float _Strength, _Blur, _FadeHeight, _SeeThrough;
            CBUFFER_END
            TEXTURE2D(_Views);
            SAMPLER(sampler_Views);
            TEXTURE2D(_Ground);
            SAMPLER(sampler_Ground);

            // Where live shadows are drawn (LiveShadows.cs), a middle and half sizes; none until a graph sets it.
            float4 _LiveShadowArea;

            struct Corner
            {
                float3 at : POSITION;
                float4 middle : TEXCOORD0; // in the prop's own space; w is its radius
                float4 extents : TEXCOORD1; // half sizes; w is its block in the picture
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Laid
            {
                float4 clip : SV_POSITION;
                float4 viewsAB : TEXCOORD0; // the spot in each of the three views, 0 to 1
                float4 viewC : TEXCOORD1; // z: how high the prop's middle is over the spot; w: how high the card is
                float2 world : TEXCOORD2;
                nointerpolation float4 tilesAB : TEXCOORD3; // where each view starts in the picture, in texels
                nointerpolation float4 tileC : TEXCOORD4; // z: radius; w: 1 to read the reach against the view
                nointerpolation float4 shares : TEXCOORD5; // of the three views; w: half the prop's narrow side
                nointerpolation float4 shown : TEXCOORD6; // strength, softness, live, 1 on the ground
                nointerpolation float4 surface : TEXCOORD7;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float GroundAt(float2 spot) { return SAMPLE_TEXTURE2D_LOD(_Ground, sampler_Ground, (spot - _GroundArea.xy) / _GroundArea.zw, 0).r; }

            float Slope(float2 spot, float2 way)
            {
                float middle = GroundAt(spot), before = middle - GroundAt(spot - way * SLOPE_STEP), after = GroundAt(spot + way * SLOPE_STEP) - middle;
                return abs(after - before) < SAME_SLOPE ? (before + after) / (2 * SLOPE_STEP) : 0;
            }

            // Views lie on a square folded out of half a sphere, as ShadowViews.cs lays them.
            float3 Direction(float2 node)
            {
                float2 square = node * 2 / (VIEWS - 1) - 1;
                float2 flat = float2(square.x + square.y, square.x - square.y) / 2;
                return normalize(float3(flat.x, 1 - abs(flat.x) - abs(flat.y), flat.y));
            }

            float2 InView(float2 node, float3 from, float radius)
            {
                float3 along = Direction(node);
                float3 right = normalize(cross(abs(along.y) > 0.9 ? float3(0, 0, 1) : float3(0, 1, 0), along));
                return float2(dot(from, right), dot(from, cross(along, right))) / (2 * radius) + 0.5;
            }

            // Where a view starts in the picture, in texels.
            float2 TileOf(float block, float2 node)
            {
                float place = (floor(block + 0.5) * VIEWS + node.y) * VIEWS + node.x, row = floor((place + 0.5) / ACROSS);
                return float2(place - row * ACROSS, row) * TILE;
            }

            Laid Lay(Corner input)
            {
                Laid output = (Laid)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3x3 turn = (float3x3)GetObjectToWorldMatrix();
                float size = length(turn._m00_m10_m20);
                float3 middle = TransformObjectToWorld(input.middle.xyz);
                float3 axisX = turn._m00_m10_m20 * input.extents.x, axisY = turn._m01_m11_m21 * input.extents.y, axisZ = turn._m02_m12_m22 * input.extents.z;

                const float4 areas[SURFACES] = SURFACE_AREAS;
                const float tops[SURFACES] = SURFACE_TOPS;
                float height = GroundAt(middle.xz), onGround = 1;
                output.surface = float4(middle.xz, 1e4, 1e4);
                for (int index = 0; index < SURFACES; index++)
                {
                    if (tops[index] <= height + 0.01 || middle.y < tops[index] || Inside(middle.xz, areas[index]) < 0.5) continue;
                    output.surface = areas[index];
                    height = tops[index];
                    onGround = 0;
                }
                float2 slope = onGround * float2(Slope(middle.xz, float2(1, 0)), Slope(middle.xz, float2(0, 1)));

                float2 along = axisX.xz;
                if (dot(axisY.xz, axisY.xz) > dot(along, along)) along = axisY.xz;
                if (dot(axisZ.xz, axisZ.xz) > dot(along, along)) along = axisZ.xz;
                along = normalize(along + float2(1e-5, 0));
                float2 across = float2(-along.y, along.x);
                float tall = abs(axisX.y) + abs(axisY.y) + abs(axisZ.y);
                float2 flatHalf = float2(abs(dot(axisX.xz, along)) + abs(dot(axisY.xz, along)) + abs(dot(axisZ.xz, along)),
                                         abs(dot(axisX.xz, across)) + abs(dot(axisY.xz, across)) + abs(dot(axisZ.xz, across)));

                float gap = max(middle.y - tall - height, 0);
                float live = step(0.001, _LiveShadowArea.z) * Inside(middle.xz, _LiveShadowArea) * (1 - _SeeThrough) * smoothstep(LIVE_HIDDEN, LIVE_SHOWS, gap + 2 * tall);
                // A low thing shades the floor beside it no further than it is tall.
                float soft = min(lerp(_Blur, LIVE_BLUR, live), max(1.2 * tall, 0.03));
                float strength = _Strength * saturate(1 - gap / _FadeHeight) * step(height, middle.y);

                float2 offset = input.at.xz * (flatHalf + soft + SPREAD * (gap + tall) * (1 - live));
                float2 fromMiddle = along * offset.x + across * offset.y;
                float rise = dot(fromMiddle, slope);
                float3 laid = float3(middle.x + fromMiddle.x, height + rise + PROUD, middle.z + fromMiddle.y);

                // Straight down in the prop's own space, and the spot too: a line down through it looks the same at every height.
                float3 down = -normalize(turn._m10_m11_m12);
                float against = down.y < 0 ? 1 : 0;
                down *= 1 - 2 * against;
                float2 flat = down.xz / (abs(down.x) + abs(down.y) + abs(down.z));
                float2 at = (float2(flat.x + flat.y, flat.x - flat.y) * 0.5 + 0.5) * (VIEWS - 1);
                float2 first = min(floor(at), VIEWS - 2), past = at - first;
                float2 last = first + 1, side = first + (past.x > past.y ? float2(1, 0) : float2(0, 1));
                float3 from = mul(float3(fromMiddle.x, 0, fromMiddle.y), turn) / size;
                float radius = input.middle.w * size;

                output.viewsAB = float4(InView(first, from, radius), InView(last, from, radius));
                output.viewC = float4(InView(side, from, radius), middle.y - height - rise, height + rise);
                output.tilesAB = float4(TileOf(input.extents.w, first), TileOf(input.extents.w, last));
                output.tileC = float4(TileOf(input.extents.w, side), radius, against);
                output.shares = float4(1 - max(past.x, past.y), min(past.x, past.y), abs(past.x - past.y), min(flatHalf.x, flatHalf.y));
                output.shown = float4(strength, soft, live, onGround);
                output.world = laid.xz;
                output.clip = strength <= 0 ? float4(0, 0, 0, 0) : TransformWorldToHClip(laid);
                return output;
            }

            // x: distance to the outline; y: how far down the prop reaches there. Past the view's edge the distance runs on.
            float2 Seen(float2 spot, float2 tile, float radius, float against)
            {
                float2 kept = clamp(spot, 0.5 / TILE, 1 - 0.5 / TILE);
                half3 found = SAMPLE_TEXTURE2D(_Views, sampler_Views, (tile + kept * TILE) * _Views_TexelSize.xy).rgb * 2 - 1;
                return float2(found.r + 2 * length(spot - kept), lerp(found.g, found.b, against)) * radius;
            }

            half4 Darken(Laid input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float radius = input.tileC.z, against = input.tileC.w, live = input.shown.z, soft = input.shown.y;
                float2 found = Seen(input.viewsAB.xy, input.tilesAB.xy, radius, against) * input.shares.x
                             + Seen(input.viewsAB.zw, input.tilesAB.zw, radius, against) * input.shares.y
                             + Seen(input.viewC.xy, input.tileC.xy, radius, against) * input.shares.z;
                float gap = max(input.viewC.z - found.y, 0);
                // Dark where the prop touches down; the higher its underside, the paler and wider.
                float wide = SPREAD * gap * (1 - live);
                // No wider than the piece itself on the inside, so the middle of a small one stays dark.
                float outline = saturate((soft + wide - found.x) / (soft + wide + min(wide, input.shares.w)));
                float touching = exp(-gap / lerp(TOUCH, LIVE_TOUCH, live));
                float dark = outline * outline * lerp(lerp(AWAY, 0, live), lerp(1, 0.75, live), touching);
                // Not past the edge of a table, a step or the foot of a slope.
                float off = input.shown.w * abs(GroundAt(input.world) - input.viewC.w);
                dark *= Inside(input.world, input.surface) * (1 - smoothstep(0.03, 0.06, off)) * input.shown.x;
                return half4((1 - dark).xxx, 1);
            }
            ENDHLSL
        }
    }
}
