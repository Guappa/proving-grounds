Shader "TestField/Land Grass"
{
    // One patch of tufts, wrapped round whoever looks and set on the ground by its height map. Each tuft shrinks into the ground
    // at a distance of its own, before the patch's edge. The mesh gives every point its way from the tuft's foot and, in w, the
    // distance at which the tuft is gone; its normal holds the tuft's brightness and dryness.
    Properties
    {
        _BaseMap ("Tufts, cut in alpha", 2D) = "white" {}
        _LandMap ("Land colours, tree shade in alpha", 2D) = "white" {}
        _NearMap ("Near the building: worn, tufts, light", 2D) = "white" {}
        _HeightMap ("Height of the ground in metres", 2D) = "black" {}
        _LandFrame ("Land map: middle, one over its size", Vector) = (0, 0, 0.001, 0)
        _NearFrame ("Near map: middle, one over its size", Vector) = (0, 0, 0.004, 0)
        _Patch ("Metres the patch covers", Float) = 32
        _ShrinkOver ("Metres a tuft shrinks over", Float) = 4
        _Cutoff ("Cut", Range(0, 1)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+10" }
        Cull [_Cull]

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #define _ALPHATEST_ON 1
            #define LAND_IN_VERTEX 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "LandLight.hlsl"
            #include "LandMaps.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D_FLOAT(_HeightMap); SAMPLER(sampler_HeightMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _LandMap_ST;
                float4 _NearMap_ST;
                float4 _HeightMap_ST;
                float4 _LandFrame;
                float4 _NearFrame;
                float _Patch;
                float _ShrinkOver;
                half _Cutoff;
                float _Cull;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 look : NORMAL; float2 uv : TEXCOORD0; float4 fromFoot : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half3 light : TEXCOORD0; half3 tint : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float2 eye = _WorldSpaceCameraPos.xz;
                float2 place = input.positionOS.xz - input.fromFoot.xz;
                place = eye + (frac((place - eye) / _Patch + 0.5) - 0.5) * _Patch;
                float height = SAMPLE_TEXTURE2D_LOD(_HeightMap, sampler_HeightMap, (place - _LandFrame.xy) * _LandFrame.z + 0.5, 0).r;
                float3 foot = float3(place.x, height, place.y);
                LandHere here = ReadLand(place, _LandFrame, _NearFrame);
                float size = here.tuft * saturate((input.fromFoot.w - distance(foot, _WorldSpaceCameraPos)) / _ShrinkOver);
                // Too small to see, so all its points meet and nothing is drawn.
                size *= step(0.06, size);
                output.positionCS = TransformWorldToHClip(foot + input.fromFoot.xyz * size * 1.5);
                output.light = SampleSH(half3(0.0h, 1.0h, 0.0h)) * LandShade(here.light);
                half dry = (half)input.look.y;
                output.tint = here.colour / GRASS_MEAN * (half)input.look.x * half3(1.0h + dry, 1.0h, 1.0h - dry);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 blade = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alpha = AlphaDiscard(blade.a, _Cutoff);
                // The foot takes the ground's own colour, so a tuft grows out of the grass round it.
                half3 colour = lerp(GRASS_MEAN, blade.rgb, saturate(0.35h + (half)input.uv.y)) * input.tint;
                return half4(colour * input.light, alpha);
            }
            ENDHLSL
        }
    }
}
