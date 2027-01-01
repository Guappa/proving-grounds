// A see-through figure that is faint where it faces the eye and bright along its edges, so it keeps its shape (MovingFloors.cs).
Shader "TestField/SeenByOthers"
{
    Properties
    {
        _Colour ("Colour", Color) = (0.15, 0.62, 1, 1)
        _Middle ("Strength facing the eye", Range(0, 1)) = 0.38
        _Edge ("Strength at its edges", Range(0, 1)) = 0.95
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            // Written, so the arms don't show through the chest.
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Glow
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Colour;
                half _Middle, _Edge;
            CBUFFER_END

            struct Corner
            {
                float3 at : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Placed
            {
                float4 clip : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Placed Place(Corner input)
            {
                Placed output = (Placed)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.at);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.clip = TransformWorldToHClip(output.world);
                return output;
            }

            half4 Glow(Placed input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half away = 1 - saturate(dot(normalize(input.normal), (half3)normalize(GetWorldSpaceViewDir(input.world))));
                return half4(_Colour.rgb, lerp(_Middle, _Edge, away * away));
            }
            ENDHLSL
        }
    }
}
