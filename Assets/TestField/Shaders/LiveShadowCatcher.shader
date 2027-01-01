// The main light's real-time shadow and nothing else, multiplied over baked surfaces and the tops of props.
Shader "TestField/LiveShadowCatcher"
{
    Properties
    {
        _Darkness ("Darkness", Range(0, 1)) = 0.6
        _Surface0 ("Surface 1: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface1 ("Surface 2: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface2 ("Surface 3: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface3 ("Surface 4: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface4 ("Surface 5: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface5 ("Surface 6: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface6 ("Surface 7: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface7 ("Surface 8: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface8 ("Surface 9: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface9 ("Surface 10: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface10 ("Surface 11: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface11 ("Surface 12: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface12 ("Surface 13: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface13 ("Surface 14: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface14 ("Surface 15: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _Surface15 ("Surface 16: middle x z, half x z", Vector) = (0, 0, -1, -1)
        _TopsA ("Tops of surfaces 1 to 4 (m)", Vector) = (0, 0, 0, 0)
        _TopsB ("Tops of surfaces 5 to 8 (m)", Vector) = (0, 0, 0, 0)
        _TopsC ("Tops of surfaces 9 to 12 (m)", Vector) = (0, 0, 0, 0)
        _TopsD ("Tops of surfaces 13 to 16 (m)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-90" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            Offset -1, -1
            // Marks and mats lie a hair above the floor: each spot darkens once, whichever is caught first. Bit 128 is the SDK's, for its passthrough windows.
            Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp NotEqual Pass Replace }

            HLSLPROGRAM
            #pragma vertex Lay
            #pragma fragment Darken
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ShadowSurfaces.hlsl"

            CBUFFER_START(UnityPerMaterial)
                SURFACE_FIELDS
                float _Darkness;
            CBUFFER_END

            // As the soft shadows do (ContactShadow.shader), over the pool's drawn tiles too.
            #define PROUD 0.004

            struct Corner
            {
                float3 at : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Laid
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Laid Lay(Corner input)
            {
                Laid output = (Laid)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.at) + float3(0, PROUD, 0);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.clip = TransformWorldToHClip(output.world);
                return output;
            }

            // Baked benches cast no live shadow, so what stands on one would throw its own straight through the top.
            float UnderBench(float3 world, float3 toLight)
            {
                const float4 areas[SURFACES] = SURFACE_AREAS;
                const float tops[SURFACES] = SURFACE_TOPS;
                // Past the edge too, or what stands near it leaves a sliver on the floor, cut off from the bench's own baked shade.
                const float4 beyond = float4(0, 0, 0.3, 0.3);
                float under = 0;
                for (int index = 0; index < SURFACES; index++)
                {
                    float rise = tops[index] - world.y;
                    float2 through = world.xz + toLight.xz * (rise / toLight.y);
                    under = max(under, step(0, areas[index].z) * step(0.05, rise) * Inside(through, areas[index] + beyond));
                }
                return under;
            }

            half4 Darken(Laid input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normal);
                // A little off the surface, or a prop's top shades itself in stripes.
                float4 spot = TransformWorldToShadowCoord(input.world + normal * 0.012);
                half lit = lerp(MainLightRealtimeShadow(spot), 1, GetMainLightShadowFade(input.world));
                half facing = smoothstep(0.3, 0.7, normal.y);
                half dark = (1 - lit) * facing * _Darkness * (1 - UnderBench(input.world, _MainLightPosition.xyz));
                return half4((1 - dark).xxx, 1);
            }
            ENDHLSL
        }
    }
}
