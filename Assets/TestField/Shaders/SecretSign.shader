// Ink that shows only where a hand lamp shines. A graph gives every copy the lamp's place and aim (_TorchSpot, _TorchWay, nothing
// while it is off) and each panel its sign: where on the panel, in metres from its origin, and which cell of the picture.
Shader "TestField/SecretSign"
{
    Properties
    {
        [NoScaleOffset] _Signs ("Signs (eight cells side by side)", 2D) = "black" {}
        _Sign ("Sign (across, up, cell)", Vector) = (0, 0, 0, 0)
        _SignSize ("Sign Size (metres)", Float) = 0.4
        [HDR] _Pool ("Pool Of Light", Color) = (0.16, 0.07, 0.42, 1)
        [HDR] _Ink ("Ink", Color) = (0.45, 1, 0.75, 1)
        _Reach ("Lamp Reach (metres)", Float) = 7
        _Outer ("Cosine Of The Cone's Edge", Float) = 0.982
        _Inner ("Cosine Of Its Bright Middle", Float) = 0.993
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        Pass
        {
            Name "SecretSign"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SignVertex
            #pragma fragment SignFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Signs);
            SAMPLER(sampler_Signs);

            CBUFFER_START(UnityPerMaterial)
                float4 _Sign;
                half4 _Pool;
                half4 _Ink;
                float _SignSize;
                float _Reach;
                float _Outer;
                float _Inner;
            CBUFFER_END

            float4 _TorchSpot;
            float4 _TorchWay;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 onPanel : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings SignVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.onPanel = input.positionOS.xy;
                return output;
            }

            half Light(float3 positionWS)
            {
                float3 ray = positionWS - _TorchSpot.xyz;
                float metres = max(length(ray), 0.001);
                half inCone = smoothstep(_Outer, _Inner, dot(ray / metres, _TorchWay.xyz));
                // The panel's face looks along its own -Z.
                half before = step(0, dot(ray, TransformObjectToWorldDir(float3(0, 0, 1))));
                return inCone * before * saturate(1 - metres / _Reach);
            }

            half4 SignFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 cell = (input.onPanel - _Sign.xy) / _SignSize + 0.5;
                half inCell = all(cell == saturate(cell));
                half ink = SAMPLE_TEXTURE2D(_Signs, sampler_Signs, float2((saturate(cell.x) + round(_Sign.z)) / 8, saturate(cell.y))).r * inCell;
                half light = Light(input.positionWS);
                return half4(light * (_Pool.rgb + _Ink.rgb * ink), 0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
