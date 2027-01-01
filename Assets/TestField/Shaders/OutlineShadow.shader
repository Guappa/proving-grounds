// A soft shadow in a piece's own outline, worked out beforehand from beneath it (OutlineShadows.cs) and laid on the ground or water below.
Shader "TestField/OutlineShadow"
{
    Properties
    {
        [NoScaleOffset] _Shade ("Shade: all of it in red, where it touches in green", 2D) = "black" {}
        _Strength ("Strength", Range(0, 1)) = 0.88
        _FadeHeight ("Gone at this height (m)", Float) = 1.8
        [ToggleUI] _OnGround ("Its foot always lies on the ground, slopes too", Float) = 0
        _Water ("Water: middle x z, half x z", Vector) = (0, 0, 0, 0)
        _WaterLevel ("Water level (m)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Lay
            #pragma fragment Darken
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define PROUD 0.004
            // Clear of the pool's small waves.
            #define OVER_WATER 0.025
            // Share the shadow widens, and steps its picture blurs, for each metre the piece is above what it shades.
            #define SPREAD 0.35
            #define BLUR 3.5

            CBUFFER_START(UnityPerMaterial)
                float4 _Water;
                float _Strength, _FadeHeight, _OnGround, _WaterLevel;
            CBUFFER_END
            TEXTURE2D(_Shade);
            SAMPLER(sampler_Shade);

            // Where live shadows are drawn (LiveShadows.cs), a middle and half sizes; none until a graph sets it.
            float4 _LiveShadowArea;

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
                nointerpolation float3 shown : TEXCOORD1; // strength, live, blur
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Inside(float2 spot, float4 area)
            {
                float2 within = area.zw - abs(spot - area.xy);
                return step(0.001, area.z) * step(0, min(within.x, within.y));
            }

            Laid Lay(Corner input)
            {
                Laid output = (Laid)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 foot = TransformObjectToWorld(float3(0, input.at.y, 0));
                float onWater = Inside(foot.xz, _Water);
                float level = lerp(0, _WaterLevel, onWater);
                float gap = _OnGround > 0.5 ? 0 : max(foot.y - level, 0);
                float3 at = float3(input.at.x * (1 + SPREAD * gap), input.at.y, input.at.z * (1 + SPREAD * gap));
                float3 world = TransformObjectToWorld(at + float3(0, _OnGround > 0.5 ? PROUD : 0, 0));
                if (_OnGround < 0.5) world.y = level + lerp(PROUD, OVER_WATER, onWater);

                // The picture holds for the piece standing up, so it goes as the piece tips over.
                float upright = smoothstep(0.5, 0.85, normalize(GetObjectToWorldMatrix()._m01_m11_m21).y);
                float strength = _Strength * saturate(1 - gap / _FadeHeight) * upright * step(level - 0.4, foot.y);
                // No live shadow is caught on the water.
                output.shown = float3(strength, Inside(foot.xz, _LiveShadowArea) * (1 - onWater), BLUR * gap);
                output.uv = input.uv;
                output.clip = strength <= 0 ? float4(0, 0, 0, 0) : TransformWorldToHClip(world);
                return output;
            }

            half4 Darken(Laid input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half2 shade = SAMPLE_TEXTURE2D_BIAS(_Shade, sampler_Shade, input.uv, input.shown.z).rg;
                return half4((1 - lerp(shade.r, shade.g, input.shown.y) * input.shown.x).xxx, 1);
            }
            ENDHLSL
        }
    }
}
