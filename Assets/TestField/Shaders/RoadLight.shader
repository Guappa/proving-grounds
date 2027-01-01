// Light from a pair of lamps on the ground ahead. It brightens what lies there by a share, as real light does, so markings stay readable.
Shader "TestField/RoadLight"
{
    Properties
    {
        _Color ("Colour and strength", Color) = (1, 0.92, 0.72, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor One
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Lay
            #pragma fragment Light
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Corner
            {
                float3 at : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Laid
            {
                float4 clip : SV_POSITION;
                float2 spot : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Laid Lay(Corner input)
            {
                Laid output = (Laid)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.clip = TransformObjectToHClip(input.at);
                output.spot = float2(input.uv.x, input.uv.y * 2 - 1);
                return output;
            }

            half4 Light(Laid input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half along = input.spot.x, across = input.spot.y;
                half sides = saturate(1 - across * across);
                half fade = 1 - along;
                half strength = smoothstep(0, 0.18, along) * fade * sides * sqrt(sides);
                return half4(_Color.rgb * strength * 1.9, 0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
