// Made in part from AltPlay's code (https://github.com/Ladypoly/AltPlay) and outside this repository's licences: see CREDITS.md.
// The water that runs off the frost gun's melting ice: drops off each icicle and off the slab's edge between them, a ring and a splash where one lands and a wet spot that dries.
// All of it follows from how old the ice is, so every copy sees the same with nothing sent, and no drop needs a step of its own.
Shader "TestField/FrostWater"
{
    Properties
    {
        [NoScaleOffset] _Detail ("Frost (b)", 2D) = "black" {}
        [NoScaleOffset] _Ring ("Places of the Track", 2D) = "black" {}
        [NoScaleOffset] _LightMap ("Light on the Grounds (rgb, halved)", 2D) = "gray" {}
        [NoScaleOffset] _Ground ("Height (r), Slope (gb), Water (a)", 2D) = "black" {}
        _LightArea ("Corner and Size of Those Maps in Metres", Vector) = (0, 0, 1, 1)
        [NoScaleOffset] _View ("What It Mirrors", Cube) = "black" {}
        _Thickness ("Thickness of the Track", Range(0.02, 0.4)) = 0.15
        _SeenFrom ("Seen from, in Metres", Float) = 30
    }

    SubShader
    {
        // Over the pool's surface.
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-44" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _LightArea;
                half4 _View_HDR;
                float _Thickness;
                float _SeenFrom;
            CBUFFER_END
            // The newest ice is still hard, so where the gun is makes no difference here.
            #define LAID_FROM here.position
            #define LEAN_OF_NEWEST here.more.x
            #include "FrostTrack.hlsl"
            TEXTURE2D(_Detail);
            SAMPLER(sampler_Detail);
            TEXTURE2D(_LightMap);
            SAMPLER(sampler_LightMap);
            Texture2D<float4> _Ground;
            float4 _Ground_TexelSize;
            TEXTURECUBE(_View);
            SAMPLER(sampler_View);

            // Kinds of card, as FrostMelt.cs numbers them.
            #define DROP 0.0
            #define RING 1.0
            #define SPOT 2.0
            #define SPLASH 3.0
            // Seconds and metres.
            #define DRIPS_FROM 18.5
            #define ICICLES 8.5
            #define LAST_DROP (LASTS - 0.7)
            #define DRIES 3.0
            #define SWELLS_FOR 0.35
            #define RINGS_FOR 0.4
            #define GRAVITY 9.81
            #define LONGEST_FALL 12.0
            // Lower than this under the ground found there, the ice is on another floor.
            #define DEEPEST 0.6

            struct Attributes
            {
                float3 positionOS : POSITION; // place, share between it and the next, side
                float4 card : TEXCOORD0; // corner, kind, a number of its own: up to ICICLES an icicle's, past that a place on the edge
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 card : TEXCOORD1; // corner, how strong
                nointerpolation half kind : TEXCOORD3;
                half3 light : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct Ground { float3 spot, right, ahead; bool isWater; };

            Ground GroundAt(float2 at)
            {
                float2 across = (at - _LightArea.xy) / _LightArea.zw * _Ground_TexelSize.zw;
                int2 texel = clamp((int2)floor(across), 0, (int2)_Ground_TexelSize.zw - 1);
                float4 found = _Ground.Load(int3(texel, 0));
                float2 past = (across - texel - 0.5) * _Ground_TexelSize.xy * _LightArea.zw;
                Ground ground;
                ground.spot = float3(at.x, found.x + dot(past, found.yz) + 0.006, at.y);
                ground.right = float3(1.0, found.y, 0.0);
                ground.ahead = float3(0.0, found.z, 1.0);
                ground.isWater = found.w > 0.5;
                return ground;
            }

            float3 LowestAt(Place at, float3 right, float3 up, float side, float own, float number, float age)
            {
                float down = own < ICICLES ? 1.0 : 0.0;
                float3 spot = OnIcicle(at.position, right, up, side, number, age, at.more.y, down);
                return spot - up * (1.0 - down) * 0.5 * ThicknessOf(SeedOf(at.more.y, side), age);
            }

            Varyings WaterVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = float4(2.0, 2.0, 2.0, 1.0);

                Place at;
                float3 ahead, right, up;
                float openEnd;
                if (!Track(input.positionOS.x, input.positionOS.y, LASTS + DRIES, at, ahead, right, up, openEnd)) return output;
                float age = _Time.y - at.when;
                float away = distance(at.position, _WorldSpaceCameraPos);
                if (age < DRIPS_FROM || away > _SeenFrom) return output;

                float side = input.positionOS.z, kind = input.card.z, own = input.card.w;
                float number = IcicleNumber(own, input.positionOS.x);
                float3 hard = LowestAt(at, right, up, side, own, number, DRIPS_FROM);
                Ground below = GroundAt(hard.xz);
                float height = hard.y - below.spot.y;
                if (height < -DEEPEST || height > LONGEST_FALL) return output;
                float longest = sqrt(2.0 * max(height, 0.0) / GRAVITY);

                float2 corner = input.card.xy;
                float3 position;
                half strong;
                if (kind == SPOT)
                {
                    if (below.isWater) return output;
                    strong = smoothstep(DRIPS_FROM + longest, LASTS - 1.0, age) * (1.0 - smoothstep(LASTS, LASTS + DRIES - 0.2, age));
                    float radius = (0.16 + 0.16 * Random(number + 31.0)) * (0.35 + 0.65 * smoothstep(DRIPS_FROM, LASTS, age));
                    position = below.spot + (below.right * corner.x + below.ahead * corner.y) * radius;
                }
                else
                {
                    // Long enough for a drop to swell, fall and ring out before the next.
                    float every = SWELLS_FOR + longest + RINGS_FOR + 0.1 + 0.5 * Random(number + 17.0);
                    float turn = (age - DRIPS_FROM) / every - Random(number + 23.0);
                    float into = frac(turn) * every;
                    float letGo = age - into + SWELLS_FOR;
                    if (turn < 0.0 || letGo > LAST_DROP) return output;
                    float3 tip = LowestAt(at, right, up, side, own, number, min(age, letGo));
                    float size = lerp(0.0055, 0.0095, Random(number + floor(turn)));
                    float fallen = max(into - SWELLS_FOR, 0.0);
                    Ground landing = GroundAt(tip.xz);
                    float flight = sqrt(2.0 * max(tip.y - landing.spot.y, 0.0) / GRAVITY);
                    float since = fallen - flight;
                    if (kind == DROP)
                    {
                        if (since > 0.0 || tip.y < landing.spot.y) return output;
                        float3 toEye = _WorldSpaceCameraPos - tip;
                        float3 aside = normalize(float3(toEye.z, 0.0, -toEye.x) + float3(1e-4, 0.0, 0.0));
                        // Never under about a pixel and a half, or it flickers out in the distance.
                        size = max(size * saturate(into / SWELLS_FOR), away * 0.0009);
                        float stretched = 1.3 + min(fallen * GRAVITY * 0.35, 1.8);
                        position = tip + aside * corner.x * size + float3(0.0, corner.y * size * stretched - 0.5 * GRAVITY * fallen * fallen, 0.0);
                        strong = 1.0;
                    }
                    else
                    {
                        if (since < 0.0 || since > RINGS_FOR || flight <= 0.0) return output;
                        float share = since / RINGS_FOR;
                        strong = 1.0 - share;
                        if (kind == RING)
                        {
                            float radius = (landing.isWater ? 0.26 : 0.1) * sqrt(share) + 0.01;
                            position = landing.spot + (landing.right * corner.x + landing.ahead * corner.y) * radius;
                        }
                        else
                        {
                            float turned = 6.2832 * Random(number + kind * 5.0 + floor(turn));
                            float hop = 0.5 + 0.12 * min(flight * GRAVITY, 6.0);
                            float3 thrown = float3(cos(turned) * 0.45, hop, sin(turned) * 0.45) * since;
                            thrown.y -= 0.5 * GRAVITY * since * since;
                            if (thrown.y < 0.0) return output;
                            float3 toEye = normalize(_WorldSpaceCameraPos - landing.spot);
                            float3 aside = normalize(cross(float3(0.0, 1.0, 0.0), toEye) + float3(1e-4, 0.0, 0.0));
                            position = landing.spot + thrown + (aside * corner.x + cross(toEye, aside) * corner.y) * size * 0.45;
                        }
                    }
                }
                output.positionWS = position;
                output.kind = kind;
                output.card = half3(corner, strong * (1.0 - smoothstep(_SeenFrom * 0.75, _SeenFrom, away)));
                output.light = SAMPLE_TEXTURE2D_LOD(_LightMap, sampler_LightMap, (position.xz - _LightArea.xy) / _LightArea.zw, 0).rgb * 2.0;
                output.positionCS = TransformWorldToHClip(position);
                return output;
            }

            half3 Mirrored(half3 view, half3 normal)
            {
                return min(DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_View, sampler_View, reflect(-view, normal), 3.0), _View_HDR), 1.2);
            }

            half4 WaterFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half2 corner = input.card.xy;
                half kind = input.kind, strong = input.card.z, fromMiddle = length(corner);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                if (kind == SPOT)
                {
                    // The frost pattern frays its edge.
                    half frayed = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, input.positionWS.xz * 0.9).b;
                    half wet = strong * smoothstep(1.0, 0.45, fromMiddle + 0.45 * (frayed - 0.5));
                    half grazing = Pow4(1.0 - saturate(view.y));
                    return half4(Mirrored(view, half3(0.0, 1.0, 0.0)) * (0.02 + 0.3 * grazing) * wet, wet * 0.3);
                }
                if (kind == RING)
                {
                    half band = smoothstep(0.55, 0.85, fromMiddle) * smoothstep(1.0, 0.9, fromMiddle) * strong;
                    return half4(input.light * 0.4 * band, band * 0.3);
                }
                // A teardrop, round below and pointed above.
                half wide = sqrt(saturate(1.0 - corner.y * corner.y)) * (kind == DROP ? 1.0 - 0.75 * saturate(corner.y) : 1.0);
                half across = corner.x / max(wide, 0.01);
                half inside = smoothstep(1.0, 0.7, abs(across)) * strong;
                half3 aside = normalize(half3(view.z, 0.0, -view.x) + half3(1e-3, 0.0, 0.0));
                half3 normal = normalize(aside * across * 0.8 + view * 0.6 + half3(0.0, corner.y * 0.6, 0.0));
                half rim = abs(across) * abs(across);
                half3 colour = input.light * (0.12 + 0.3 * rim) + Mirrored(view, normal) * (0.25 + 0.5 * rim);
                half solid = 0.35 + 0.45 * rim;
                return half4(colour * inside, solid * inside);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
