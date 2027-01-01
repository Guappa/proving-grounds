// Laser beams and the spots of light at their ends, any number in one mesh: a nearly white core that falls off into a coloured glow.
// Its glow covers a little of what is behind it, as light alone doesn't show on a white wall.
Shader "TestField/LaserLight"
{
    Properties
    {
        _Core ("Core", Color) = (1, 0.97, 0.94, 1)
        _Glow ("Glow", Color) = (1, 0.05, 0.02, 1)
        _Cover ("Glow covers what is behind it", Range(0, 1)) = 0.75
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        Pass
        {
            Name "LaserLight"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LightVertex
            #pragma fragment LightFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // A core thinner than this to each side breaks up into dashes far away.
            #define LEAST_PIXELS 0.9

            CBUFFER_START(UnityPerMaterial)
                half4 _Core;
                half4 _Glow;
                half _Cover;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION; // a beam's own middle line, or a spot's corner
                float2 across : TEXCOORD0;    // -1 to 1 over the whole light; a beam has only x
                float4 shape : TEXCOORD1;     // core and whole half width in metres, how white the core is, how strong the glow is
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 across : TEXCOORD0;
                nointerpolation half4 shape : TEXCOORD1; // the core's share of the width, white, glow
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings LightVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 spot = TransformObjectToWorld(input.positionOS.xyz);
                float core = input.shape.x, whole = input.shape.y;
                if (input.across.y == 0)
                {
                    // A beam's card turns round it to each eye, so it is as round from every side.
                    float3 toEye = GetCameraPositionWS() - spot;
                    float pixel = 2 * length(toEye) / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                    float wider = max(core, LEAST_PIXELS * pixel) - core;
                    core += wider;
                    whole += wider;
                    float3 aside = cross(TransformObjectToWorldDir(float3(0, 1, 0)), toEye);
                    spot += aside / max(length(aside), 1e-4) * input.across.x * whole;
                }
                output.positionCS = TransformWorldToHClip(spot);
                output.across = input.across;
                output.shape = half4(core / whole, input.shape.z, input.shape.w, 0);
                return output;
            }

            half4 LightFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half away = saturate(length(input.across));
                half core = 1 - smoothstep(input.shape.x * 0.6, input.shape.x * 1.1, away);
                half fade = saturate((1 - away) / (1 - input.shape.x));
                half glow = fade * fade * input.shape.z;
                half3 middle = lerp(_Glow.rgb, _Core.rgb, input.shape.y);
                half bright = lerp(input.shape.z, 1, input.shape.y);
                half cover = max(glow * _Cover, core * bright);
                return half4(lerp(_Glow.rgb * glow, middle * bright, core), cover);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
