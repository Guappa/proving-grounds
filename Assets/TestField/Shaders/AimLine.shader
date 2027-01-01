// A thin round line of light, or a flat mark, seen through and fading out at its outline from wherever it is looked at.
Shader "TestField/AimLine"
{
    Properties
    {
        _BaseColor ("Middle (A: opacity)", Color) = (1, 0.95, 0.66, 0.5)
        _RimColor ("Outline", Color) = (1, 0.8, 0.2, 1)
        _FadeIn ("Fades in over (metres)", Float) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        Pass
        {
            Name "AimLine"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LineVertex
            #pragma fragment LineFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Far away it stays this many pixels thick to each side, as a thinner line breaks up into dashes.
            #define LEAST_PIXELS 1.25

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                float _FadeIn;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 alongOS : TANGENT; // w: 1 where the line fades in from its start
                float2 shape : TEXCOORD0; // the line's radius, and for a flat mark how far in from its outline, below 0 on a round line
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 alongWS : TEXCOORD2;
                float2 inwardAndFade : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings LineVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 middle = TransformObjectToWorld(input.positionOS.xyz - input.normalOS * input.shape.x);
                float3 outward = TransformObjectToWorld(input.positionOS.xyz) - middle;
                float radius = max(length(outward), 1e-6);
                float pixel = 2 * distance(middle, GetCameraPositionWS()) / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                output.positionWS = middle + outward / radius * max(radius, LEAST_PIXELS * pixel);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.alongWS = TransformObjectToWorldDir(input.alongOS.xyz);
                float metres = input.positionOS.z * length(TransformObjectToWorldDir(float3(0, 0, 1), false));
                output.inwardAndFade = float2(input.shape.y, lerp(1, metres / _FadeIn, input.alongOS.w));
                return output;
            }

            half4 LineFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 along = normalize(input.alongWS);
                float3 toEye = GetCameraPositionWS() - input.positionWS;
                toEye -= along * dot(toEye, along);
                // Only the look across the line counts, so it is as soft seen along the barrel as from the side.
                float curve = saturate(dot(normalize(input.normalWS), toEye / max(length(toEye), 1e-5)));
                float fromMiddle = 1 - saturate(input.inwardAndFade.x);
                float thick = input.inwardAndFade.x < 0 ? curve : sqrt(1 - fromMiddle * fromMiddle);
                half shown = thick * thick * thick * saturate(input.inwardAndFade.y);
                return half4(lerp(_RimColor.rgb, _BaseColor.rgb, thick * thick), shown * _BaseColor.a);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
