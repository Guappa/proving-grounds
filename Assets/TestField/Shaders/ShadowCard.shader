// A shadow worked out beforehand for a piece that isn't in the bake, multiplied over the surface it stands on.
Shader "TestField/ShadowCard"
{
    Properties
    {
        [NoScaleOffset] _Light ("Share of the light that arrives", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            // No slope share: seen edge-on it would pull the card in front of whatever stands before it.
            Offset 0, -1

            HLSLPROGRAM
            #pragma vertex Lay
            #pragma fragment Darken
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Light);
            SAMPLER(sampler_Light);

            struct Corner
            {
                float3 at : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Laid
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Laid Lay(Corner input)
            {
                Laid output = (Laid)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.clip = TransformObjectToHClip(input.at);
                output.uv = input.uv;
                return output;
            }

            half4 Darken(Laid input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return half4(SAMPLE_TEXTURE2D(_Light, sampler_Light, input.uv).rrr, 1);
            }
            ENDHLSL
        }
    }
}
