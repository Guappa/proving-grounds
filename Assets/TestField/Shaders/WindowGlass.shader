// The windows' and rooflights' glass, after `Library/Reflective Glass`: clear, with a reflection that never fades out fully straight on, broken up by fine scratches.
// Each pane is two faces back to back, so each side mirrors the room it is seen from. Faces that look up mirror the outdoors.
Shader "TestField/Window Glass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.55, 0.68, 0.72, 0.04)
        _TintLight ("Light on the Tint", Range(0, 1)) = 0.5
        _StraightOn ("Reflection Seen Straight On", Range(0, 0.5)) = 0.24
        _StraightOnOutside ("Reflection Seen Straight On from Outside", Range(0, 0.5)) = 0.12
        [NoScaleOffset] [Normal] _Relief ("Fine Scratches", 2D) = "bump" {}
        _ReliefStrength ("Scratch Strength", Range(0, 2)) = 0.1
        _ReliefSize ("Metres One Picture of Scratches Covers", Float) = 1.2
        // Sharp and with lamps at full strength, every scratch that catches one is a white dot that twinkles as the head moves.
        _Softness ("Softness of the Reflection", Range(0, 1)) = 0.15
        _Brightest ("Brightest a Room Is Mirrored", Range(0, 4)) = 0.6
        _Sway ("Unevenness of Large Panes", Range(0, 0.05)) = 0.01
        _IntoRoom ("How Far before a Window Its Room Is Looked Up", Float) = 0.15
        _UnderRoof ("How Far under a Rooflight Its Room Is Looked Up", Float) = 1
        [NoScaleOffset] _OutsideView ("What Rooflights Mirror from Above", Cube) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex GlassVertex
            #pragma fragment GlassFragment
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _OutsideView_HDR;
                float _ReliefSize;
                float _IntoRoom;
                float _UnderRoof;
                half _TintLight;
                half _StraightOn;
                half _StraightOnOutside;
                half _ReliefStrength;
                half _Softness;
                half _Brightest;
                half _Sway;
            CBUFFER_END
            TEXTURECUBE(_OutsideView);
            SAMPLER(sampler_OutsideView);
            TEXTURE2D(_Relief);
            SAMPLER(sampler_Relief);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Laid in the world's own metres, so panes need no UVs.
            half3 ScratchLean(half3 normalWS, float3 positionWS)
            {
                half3 facing = abs(normalWS);
                bool alongX = facing.x > facing.y && facing.x > facing.z;
                bool alongY = !alongX && facing.y > facing.z;
                float2 place = (alongX ? positionWS.zy : alongY ? positionWS.xz : positionWS.xy) / _ReliefSize;
                half2 lean = UnpackNormal(SAMPLE_TEXTURE2D(_Relief, sampler_Relief, place)).xy * _ReliefStrength;
                return alongX ? half3(0.0, lean.y, lean.x) : alongY ? half3(lean.x, 0.0, lean.y) : half3(lean, 0.0);
            }

            // Large panes are never quite flat, so what they mirror sways as one walks past.
            half3 SwayLean(float3 positionWS)
            {
                return _Sway * half3(sin(positionWS.x * 2.1 + positionWS.y * 1.3), sin(positionWS.y * 2.7 - positionWS.x * 0.9), 0.0);
            }

            Varyings GlassVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 GlassFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 normalWS = normalize(input.normalWS);
                half3 unevenWS = normalize(normalWS + ScratchLean(normalWS, input.positionWS) + SwayLean(input.positionWS));
                half3 bounce = reflect(-viewWS, unevenWS);

                bool isUnderSky = normalWS.y > 0.5;
                half3 seen;
                if (isUnderSky)
                {
                    seen = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_OutsideView, sampler_OutsideView, bounce, 0.0), _OutsideView_HDR);
                }
                else
                {
                    // A pane stands exactly on the side its room's probe box shares with the next one, where neither counts for sure.
                    float3 inRoomWS = input.positionWS + normalWS * (normalWS.y < -0.5 ? _UnderRoof : _IntoRoom);
                    seen = min(_Brightest, GlossyEnvironmentReflection(bounce, inRoomWS, _Softness, 1.0, GetNormalizedScreenSpaceUV(input.positionCS)));
                }

                half away = 1.0 - saturate(dot(normalWS, viewWS));
                half share = saturate((isUnderSky ? _StraightOnOutside : _StraightOn) + 0.80 * Pow4(away) * away);
                half3 colour = _Tint.rgb * _Tint.a * _TintLight + seen * share;
                return half4(colour, saturate(_Tint.a + share * 0.8));
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
