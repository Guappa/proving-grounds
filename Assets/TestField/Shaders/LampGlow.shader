// A lit lamp seen from the front: a bright lens and the soft glow round it.
Shader "TestField/LampGlow"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (1, 0.93, 0.76, 1)
        _Lens ("Lens, of the card's half width", Range(0, 1)) = 0.3
        _Halo ("Glow round it", Range(0, 2)) = 0.55
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Shine
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Lens, _Halo;
            CBUFFER_END

            struct Corner
            {
                float3 at : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Placed
            {
                float4 clip : SV_POSITION;
                float2 spot : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Placed Place(Corner input)
            {
                Placed output = (Placed)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.at);
                output.clip = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.spot = input.uv * 2 - 1;
                return output;
            }

            half4 Shine(Placed input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half away = length(input.spot);
                half facing = saturate(dot(normalize(input.normal), normalize(GetCameraPositionWS() - input.world)));
                half lens = 1 - smoothstep(_Lens * 0.85, _Lens * 1.1, away);
                half halo = saturate(1 - away);
                // Seen from the side the glow goes, as the card would show its edge.
                return half4(_Color.rgb * (lens * 1.2 + halo * halo * halo * _Halo * facing), 0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
