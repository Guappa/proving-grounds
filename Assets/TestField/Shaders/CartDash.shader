// What a cart's two dark screens show: its speed as a number with a bar over it, and a lamp that lights with the headlights.
// Measured in metres on the glass. The left screen's texture runs from 0 to 1, the right one's from 1 to 2.
Shader "TestField/CartDash"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.55, 1.5, 1.5, 1)
        _Kmh ("Speed, km/h", Float) = 0
        _FullBar ("Speed that fills the bar, km/h", Float) = 27
        _Lit ("Headlights lit", Range(0, 1)) = 0
        _Size ("Screen's width and height", Vector) = (0.21, 0.084, 0, 0)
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
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Place
            #pragma fragment Show
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Size;
                float _Kmh, _FullBar, _Lit;
            CBUFFER_END

            struct Corner
            {
                float3 at : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Placed
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Placed Place(Corner input)
            {
                Placed output = (Placed)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.clip = TransformObjectToHClip(input.at);
                output.uv = input.uv;
                return output;
            }

            float ToBox(float2 at, float2 middle, float2 halfSize)
            {
                float2 past = abs(at - middle) - halfSize;
                return max(past.x, past.y);
            }

            float ToLine(float2 at, float2 from, float2 to, float halfThick)
            {
                float2 along = to - from;
                return length(at - from - along * saturate(dot(at - from, along) / dot(along, along))) - halfThick;
            }

            static const float2 DigitHalf = float2(0.013, 0.024);
            static const float Stroke = 0.0033;

            // Seven bars; which of them each digit lights is a bit in the list below, clockwise from the top one, the middle one last.
            float ToDigit(float2 at, uint digit)
            {
                static const uint Bars[10] = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
                uint bars = Bars[digit];
                float2 across = float2(DigitHalf.x - Stroke * 1.4, Stroke), upright = float2(Stroke, DigitHalf.y * 0.5 - Stroke * 1.4);
                float side = DigitHalf.x, end = DigitHalf.y, half_ = DigitHalf.y * 0.5, away = 1;
                if (bars & 1) away = min(away, ToBox(at, float2(0, end), across));
                if (bars & 2) away = min(away, ToBox(at, float2(side, half_), upright));
                if (bars & 4) away = min(away, ToBox(at, float2(side, -half_), upright));
                if (bars & 8) away = min(away, ToBox(at, float2(0, -end), across));
                if (bars & 16) away = min(away, ToBox(at, float2(-side, -half_), upright));
                if (bars & 32) away = min(away, ToBox(at, float2(-side, half_), upright));
                if (bars & 64) away = min(away, ToBox(at, 0, across));
                return away;
            }

            float ToHeadlight(float2 at)
            {
                float dome = max(length(at - float2(0.002, 0)) - 0.02, 0.002 - at.x);
                float away = max(dome, -dome - 0.0042);
                for (int ray = 0; ray < 4; ray++)
                {
                    float height = (ray - 1.5) * 0.0098;
                    away = min(away, ToLine(at, float2(-0.005, height), float2(-0.025, height - 0.004), 0.0018));
                }
                return away;
            }

            half4 Show(Placed input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                bool right = input.uv.x > 1;
                float2 at = (float2(right ? input.uv.x - 1 : input.uv.x, input.uv.y) - 0.5) * _Size.xy;
                float edge = max(length(fwidth(input.uv * _Size.xy)) * 0.7, 0.00001);
                half light;
                if (right)
                {
                    light = saturate(0.5 - ToHeadlight(at / 1.3) * 1.3 / edge) * lerp(0.035, 1, _Lit);
                }
                else
                {
                    uint kmh = (uint)clamp(round(_Kmh), 0, 99);
                    float number = ToDigit(at - float2(0.019, -0.009), kmh % 10);
                    if (kmh > 9) number = min(number, ToDigit(at - float2(-0.019, -0.009), kmh / 10));
                    float2 bar = float2(0.085, 0.0035);
                    float track = ToBox(at, float2(0, 0.032), bar);
                    float filled = max(track, at.x + bar.x - 2 * bar.x * saturate(_Kmh / _FullBar));
                    light = max(saturate(0.5 - min(number, filled) / edge), saturate(0.5 - track / edge) * 0.1);
                }
                return half4(_Color.rgb * light, 0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
