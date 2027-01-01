// Made in part from AltPlay's code (https://github.com/Ladypoly/AltPlay) and outside this repository's licences: see CREDITS.md.
// The frost gun's ice, seen into: hairline cracks near the surface, a paler net deeper in, frost in patches and a rim that catches light.
// PC bends the picture behind it. Quest has no such picture, so there the view behind shows through unbent and only the layers inside bend.
// The track is laid from the places in _Ring, which AltPlay's graphs write: where and when in row 0, (lean, metres along, kind) in row 1.
Shader "TestField/FrostIce"
{
    Properties
    {
        [NoScaleOffset] _Detail ("Cracks (r), Net (g), Frost (b), Bubbles (a)", 2D) = "black" {}
        [NoScaleOffset] _Ring ("Places of the Track", 2D) = "black" {}
        [NoScaleOffset] _LightMap ("Light on the Grounds (rgb, halved), Roof Height (a)", 2D) = "gray" {}
        _LightArea ("Corner and Size of That Map in Metres", Vector) = (0, 0, 1, 1)
        [NoScaleOffset] _OutsideView ("What It Mirrors Outdoors", Cube) = "black" {}
        [NoScaleOffset] _InsideView ("What It Mirrors Indoors", Cube) = "black" {}
        _Clear ("Clear Ice", Color) = (0.55, 0.76, 0.79, 1)
        _Deep ("Deep Ice", Color) = (0.07, 0.27, 0.33, 1)
        _Frost ("Frost", Color) = (0.8, 0.88, 0.9, 1)
        _FrostShare ("Share Covered in Frost", Range(0, 1)) = 0.3
        _Thickness ("Thickness of the Track", Range(0.02, 0.4)) = 0.15
        _Bend ("How Far It Bends the View", Range(0, 0.2)) = 0.09
        [Toggle(SOLID)] _Solid ("A Mesh of Its Own", Float) = 0
    }

    SubShader
    {
        // Before the soft shadows, so that what stands on the ice throws one on it.
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-101" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex IceVertex
            #pragma fragment IceFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local SOLID
            #pragma shader_feature_local_fragment SEEN_ON_QUEST
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #if !defined(SHADER_API_MOBILE) && !defined(SEEN_ON_QUEST)
            #define BENDS_VIEW 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #endif

            CBUFFER_START(UnityPerMaterial)
                float4 _LightArea;
                half4 _OutsideView_HDR;
                half4 _InsideView_HDR;
                half4 _Clear;
                half4 _Deep;
                half4 _Frost;
                half _FrostShare;
                float _Thickness;
                half _Bend;
                half _Solid;
            CBUFFER_END
            TEXTURE2D(_Detail);
            SAMPLER(sampler_Detail);
            TEXTURE2D(_LightMap);
            SAMPLER(sampler_LightMap);
            TEXTURECUBE(_OutsideView);
            SAMPLER(sampler_OutsideView);
            TEXTURECUBE(_InsideView);
            SAMPLER(sampler_InsideView);

            #define LAID_FROM float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23)
            #define LEAN_OF_NEWEST (-asin(clamp(UNITY_MATRIX_M._m10, -1.0, 1.0)))
            #include "FrostTrack.hlsl"
            #define ROOF_SCALE 32.0
            #define TOWARDS_SUN half3(0.379, 0.788, -0.485)

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                #ifndef SOLID
                // Across from the middle, depth, metres round the section from the middle of the top, and a number of its own.
                float4 section : TEXCOORD0;
                // Icicles only: sideways and along from where it hangs, how far down it, and 1.
                float4 icicle : TEXCOORD1;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 place : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half3 alongWS : TEXCOORD3;
                half4 light : TEXCOORD4; // the light there, and how far under a roof
                half4 body : TEXCOORD5; // thickness in metres, frost laid on, how close to an edge, metres an icicle hangs below the slab plus 1 (0 for the slab)
                half melted : TEXCOORD6;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half4 LightAt(float3 positionWS)
            {
                half4 found = SAMPLE_TEXTURE2D_LOD(_LightMap, sampler_LightMap, (positionWS.xz - _LightArea.xy) / _LightArea.zw, 0);
                return half4(found.rgb * 2.0, saturate((found.a * ROOF_SCALE - positionWS.y) * 0.5));
            }

            Varyings IceVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                #ifdef SOLID
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.alongWS = half3(TransformObjectToWorldDir(float3(0.0, 0.0, 1.0)));
                output.place = input.positionOS.zx + input.positionOS.y * float2(0.31, 0.83);
                output.body = half4(0.32, saturate(input.normalOS.y) * 0.12, 1.0 - abs(input.normalOS.y), 0.0);
                #else
                Place at;
                float3 ahead, right, up;
                float openEnd;
                if (!Track(input.positionOS.x, input.positionOS.y, LASTS + 1.0, at, ahead, right, up, openEnd))
                {
                    output.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                    return output;
                }
                float side = input.positionOS.z, along = at.more.y;
                float seed = SeedOf(along, side);
                float age = _Time.y - at.when, grown = Grown(age), melted = Melted(age);
                float reach = ReachOf(seed, age), thickness = ThicknessOf(seed, age);
                output.melted = melted;
                float3 position;
                if (input.icicle.w > 0.5)
                {
                    float number = IcicleNumber(input.section.w, input.positionOS.x);
                    float size = Random(number);
                    float longest = IcicleLength(number, age);
                    float down = input.icicle.z;
                    float2 girth = input.icicle.xy * (0.022 + 0.05 * size) * grown * (1.0 + 0.35 * sin(down * 19.0 + number));
                    position = OnIcicle(at.position, right, up, side, number, age, along, down) + right * girth.x + ahead * girth.y;
                    output.normalWS = half3(normalize(right * input.normalOS.x + ahead * input.normalOS.z - float3(0.0, 0.12, 0.0)));
                    output.alongWS = half3(0.0, -1.0, 0.0);
                    output.place = float2(position.y * 0.9 + number, dot(input.icicle.xy, float2(0.06, 0.06)));
                    output.body = half4(0.05 + 0.05 * size, 0.3 * saturate(1.0 - down * 4.0), 0.7, 1.0 + down * longest - thickness * 0.55 - 0.03);
                }
                else
                {
                    // The lower rim hangs down between the icicles, so they grow out of it.
                    float isLowerRim = smoothstep(0.6, 0.9, abs(side)) * step(0.6, input.section.y);
                    float depth = input.section.y * thickness + isLowerRim * 0.09 * grown * (1.0 - 0.8 * melted) * Swells(seed * 5.3 + 3.0);
                    float isLast = openEnd * (input.positionOS.y - 0.5) > 0.49 ? 1.0 : 0.0;
                    // At an end the section closes on itself behind a rough, broken face.
                    depth = lerp(depth, thickness * 0.5, isLast);
                    // By how far across, so that top and underside meet.
                    float broken = (Random(side * 3.7 + round(input.positionOS.x)) - 0.35) * 0.34 * grown;
                    float isNearEnd = openEnd * (input.positionOS.y - 0.5) > 0.4 ? 1.0 : 0.0;
                    position = at.position + right * side * HALF_WIDTH * reach - up * depth + ahead * openEnd * isNearEnd * (broken + isLast * 0.05);
                    output.normalWS = half3(normalize(right * input.normalOS.x + up * input.normalOS.y + ahead * openEnd * (isLast * 3.0 + isNearEnd * 0.6)));
                    output.alongWS = half3(ahead);
                    output.place = float2(along + openEnd * isNearEnd * depth, input.section.z);
                    float isEdge = smoothstep(0.72, 1.0, abs(side));
                    output.body = half4(max(thickness, 0.02), 0.16 * isEdge + 0.35 * isNearEnd, max(isEdge, isNearEnd), 0.0);
                }
                output.positionWS = position;
                #endif
                output.light = LightAt(output.positionWS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half3 Mirrored(half3 bounce, half underRoof)
            {
                half3 outside = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_OutsideView, sampler_OutsideView, bounce, 2.0), _OutsideView_HDR);
                half3 inside = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_InsideView, sampler_InsideView, bounce, 2.0), _InsideView_HDR);
                return min(lerp(outside, inside, underRoof), 1.4);
            }

            half4 IceFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 smoothNormal = normalize(input.normalWS);
                half3 along = normalize(input.alongWS - smoothNormal * dot(input.alongWS, smoothNormal) + half3(1e-4, 0.0, 0.0));
                half3 across = cross(along, smoothNormal);

                half4 surface = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, input.place * 0.42);
                half wet = saturate(input.melted * 4.0);
                // Water running down over it, off the slab's sides and along the icicles.
                half running = wet * SAMPLE_TEXTURE2D(_Detail, sampler_Detail, float2(input.positionWS.x + input.positionWS.z, input.positionWS.y * 0.35 + _Time.y * 0.22) * 1.9).g * (1.0 - 0.7 * abs(smoothNormal.y));
                half3 normal = normalize(smoothNormal + along * ((surface.b - 0.5) * 0.08 + running * 0.35) + across * (surface.g - 0.25) * 0.3 * (1.0 - 0.6 * wet));
                half facing = saturate(dot(normal, view));

                // Inside the ice the line of sight is steeper, which is what makes its layers look close.
                half3 inward = refract(-view, normal, 0.763);
                half steep = max(-dot(inward, smoothNormal), 0.35);
                float2 drift = float2(dot(inward, along), dot(inward, across)) / steep;
                half4 shallow = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, (input.place + drift * input.body.x * 0.35) * 0.42 + 0.37);
                half4 deeper = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, (input.place + drift * input.body.x) * 0.3 + 0.71);

                half path = input.body.x / steep;
                half3 passes = exp(-path * half3(5.2, 1.9, 1.5));
                half throughput = dot(passes, half3(0.3, 0.5, 0.2));
                half3 light = input.light.rgb * (0.76 + 0.24 * normal.y);

                half frost = smoothstep(1.0 - _FrostShare - 0.06, 1.0 - _FrostShare + 0.24, surface.b * 0.86 + 0.06 + input.body.y - 0.6 * wet);
                half milk = saturate(0.16 + 0.5 * deeper.g + 0.3 * shallow.b * shallow.b) * (1.0 - 0.75 * input.melted);
                half3 inside = lerp(_Deep.rgb, _Clear.rgb, saturate(throughput * 0.75 + milk * 0.7)) * light;
                half lines = saturate(surface.r * 0.5 + shallow.r * 0.75 + shallow.a * 0.5) * (1.0 - 0.6 * wet);
                half solidity = saturate(1.0 - throughput * (1.0 - milk));

                half3 colour = inside * solidity;
                #ifdef BENDS_VIEW
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS) + mul((float3x3)UNITY_MATRIX_V, normal - view * dot(normal, view)).xy * _Bend / max(input.positionCS.w, 0.5);
                half3 behind = SampleSceneColor(screen);
                // An app that hands no picture over gives one of a few pixels.
                bool hasPicture = _CameraOpaqueTexture_TexelSize.z > 64.0;
                // An icicle has the slab behind it, which that picture lacks.
                if (hasPicture && input.body.w == 0.0)
                {
                    colour += behind * passes * (1.0 - milk);
                    solidity = 1.0;
                }
                #endif
                colour = lerp(colour, _Frost.rgb * light * 0.8, lines * 0.55);
                colour = lerp(colour, _Frost.rgb * light * (0.72 + 0.2 * surface.b), frost * 0.85);
                solidity = max(solidity, max(lines * 0.55, frost * 0.85));

                half grazing = Pow4(1.0 - facing) * (1.0 - facing);
                half shine = (0.03 + 0.05 * wet + 0.75 * grazing) * (1.0 - 0.6 * frost);
                colour = colour * (1.0 - shine) + Mirrored(reflect(-view, normal), input.light.a) * shine;
                half glint = pow(saturate(dot(normalize(view + TOWARDS_SUN), normal)), 160.0) * (1.0 - input.light.a);
                colour += light * (glint * 0.5 + input.body.z * (1.0 - facing) * 0.12);
                solidity = max(solidity, shine);
                half rooted = input.body.w > 0.0 ? smoothstep(1.0, 1.1, input.body.w) : 1.0;
                return half4(min(colour, 1.1), solidity) * rooted;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
