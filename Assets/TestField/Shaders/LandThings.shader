Shader "TestField/Land Things"
{
    // Merged oaks, bushes and stones. A thing may grow out of its own middle at one distance and shrink back at another.
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        _GrainMap ("Grain", 2D) = "gray" {}
        _GrainRepeats ("Grain repeats: a metre on rock, across the picture on bark", Float) = 0.7
        _GrainStrength ("Grain strength", Range(0, 3)) = 1.5
        _Seen ("Distance per metre of height: grows from, to, shrinks from, to", Vector) = (0, 0, 0, 0)
        _DesktopReach ("Lod Bias on PC", Float) = 2
        _Cutoff ("Cut", Range(0, 1)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _AlphaToMask ("Alpha to mask", Float) = 0
        [Toggle(_ROCK)] _Rock ("Rock grain", Float) = 0
        [Toggle(_BARK)] _Bark ("Bark grain", Float) = 0
        [Toggle(_CUT)] _Cut ("Cut in alpha", Float) = 0
        [Toggle(_SHRINKS)] _Shrinks ("Grows and shrinks", Float) = 0
    }

    HLSLINCLUDE
    #pragma multi_compile_instancing
    #pragma shader_feature_local _ROCK
    #pragma shader_feature_local _BARK
    #pragma shader_feature_local _CUT
    #pragma shader_feature_local_vertex _SHRINKS
    #if defined(_CUT)
    #define _ALPHATEST_ON 1
    #endif
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "LandLight.hlsl"

    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    TEXTURE2D(_GrainMap); SAMPLER(sampler_GrainMap);

    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _GrainMap_ST;
        float4 _Seen;
        float _GrainRepeats;
        float _DesktopReach;
        half _GrainStrength;
        half _Cutoff;
        float _Cull, _AlphaToMask, _Rock, _Bark, _Cut, _Shrinks;
    CBUFFER_END

    struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 middle : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };

    float3 Place(Attributes input)
    {
        float3 place = TransformObjectToWorld(input.positionOS.xyz);
        #if defined(_SHRINKS)
        float3 middle = TransformObjectToWorld(input.middle.xyz);
        float away = distance(middle, _WorldSpaceCameraPos);
        // The measure Unity picks a model's detail by: height (w), zoom and Lod Bias.
        away /= input.middle.w * abs(UNITY_MATRIX_P._m11);
        #if !defined(SHADER_API_MOBILE)
        away /= _DesktopReach;
        #endif
        float size = saturate((away - _Seen.x) / (_Seen.y - _Seen.x)) * saturate((_Seen.w - away) / (_Seen.w - _Seen.z));
        place = lerp(middle, place, size);
        #endif
        return place;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_AlphaToMask]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half4 light : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = Place(input);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.light = half4(SampleSH(TransformObjectToWorldNormal(input.normalOS)), LandHaze(output.positionWS));
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alpha = 1.0h;
                #if defined(_CUT)
                alpha = AlphaDiscard(colour.a, _Cutoff);
                #endif
                #if defined(_ROCK)
                // The face's own direction, not the smoothed one, or a steep face under a soft edge stretches the grain.
                float3 facing = abs(cross(ddx(input.positionWS), ddy(input.positionWS)));
                float2 grainPlace = facing.y > max(facing.x, facing.z) ? input.positionWS.xz : facing.x > facing.z ? input.positionWS.zy : input.positionWS.xy;
                colour.rgb *= 1.0h + (SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, grainPlace * _GrainRepeats).g - 0.5h) * _GrainStrength;
                #endif
                #if defined(_BARK)
                colour.rgb *= 1.0h + (SAMPLE_TEXTURE2D(_GrainMap, sampler_GrainMap, input.uv * _GrainRepeats).g - 0.5h) * _GrainStrength;
                #endif
                return half4(lerp(colour.rgb * input.light.rgb, LAND_HORIZON, input.light.a), alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformWorldToHClip(Place(input));
                output.uv = input.uv;
                return output;
            }

            half DepthFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                #if defined(_CUT)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff);
                #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
