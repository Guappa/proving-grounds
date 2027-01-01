Shader "TestField/Land Ground"
{
    // Grass worn to soil in places. Up close it shows the grass and soil themselves, further away only the land's painted colours.
    Properties
    {
        _GrassMap ("Grass, height in alpha", 2D) = "white" {}
        _SoilMap ("Soil, height in alpha", 2D) = "white" {}
        _LandMap ("Land colours, tree shade in alpha", 2D) = "white" {}
        _NearMap ("Near the building: worn, tufts, light", 2D) = "white" {}
        _LandFrame ("Land map: middle, one over its size", Vector) = (0, 0, 0.001, 0)
        _NearFrame ("Near map: middle, one over its size", Vector) = (0, 0, 0.004, 0)
        _Repeats ("Repeats a metre: grass, soil", Vector) = (0.625, 0.4, 0, 0)
        _Fade ("Metres the detail fades between", Vector) = (8, 42, 0, 0)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "LandLight.hlsl"
    #include "LandMaps.hlsl"

    TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);
    TEXTURE2D(_SoilMap);

    CBUFFER_START(UnityPerMaterial)
        float4 _GrassMap_ST;
        float4 _SoilMap_ST;
        float4 _LandMap_ST;
        float4 _NearMap_ST;
        float4 _LandFrame;
        float4 _NearFrame;
        float4 _Repeats;
        float4 _Fade;
    CBUFFER_END

    // The mean colour of Soil.png.
    #define SOIL_MEAN half3(0.1615h, 0.1232h, 0.0663h)

    half3 GroundColour(float2 place, half detail, LandHere here)
    {
        half4 grass = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, place * _Repeats.x);
        half4 soil = SAMPLE_TEXTURE2D(_SoilMap, sampler_GrassMap, place * _Repeats.y);
        half bare = smoothstep(0.42h, 0.58h, here.worn + (soil.a - grass.a) * 0.35h * detail);
        half3 near = lerp(grass.rgb * (here.colour / GRASS_MEAN), soil.rgb, bare);
        half3 far = lerp(here.colour, SOIL_MEAN, bare);
        return lerp(far, near, detail);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+20" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half4 light : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.light = half4(SampleSH(TransformObjectToWorldNormal(input.normalOS)), LandHaze(output.positionWS));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                LandHere here = ReadLand(input.positionWS.xz, _LandFrame, _NearFrame);
                half detail = (half)(1.0 - smoothstep(_Fade.x, _Fade.y, distance(input.positionWS, _WorldSpaceCameraPos)));
                half3 colour = GroundColour(input.positionWS.xz, detail, here) * input.light.rgb * LandShade(here.light);
                return half4(lerp(colour, LAND_HORIZON, input.light.a), 1.0h);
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
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // The bake reads the ground's colour here, for the light it bounces.
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex MetaVertex
            #pragma fragment MetaFragmentGround
            #pragma shader_feature EDITOR_VISUALIZATION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 lightmapUV : TEXCOORD1; float2 dynamicUV : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings MetaVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = UnityMetaVertexPosition(input.positionOS.xyz, input.lightmapUV, input.dynamicUV);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                return output;
            }

            half4 MetaFragmentGround(Varyings input) : SV_Target
            {
                MetaInput surface = (MetaInput)0;
                surface.Albedo = GroundColour(input.positionWS.xz, 0.0h, ReadLand(input.positionWS.xz, _LandFrame, _NearFrame));
                return MetaFragment(surface);
            }
            ENDHLSL
        }
    }
}
