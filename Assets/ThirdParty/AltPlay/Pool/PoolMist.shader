// Mist where a wave hits the pool's wall, its slope or something in the water: soft puffs that ride with some of the drops. PC only.
Shader "QuestWater/Pool/Mist"
{
    Properties
    {
        [NoScaleOffset] _Drops("Drops", 2D) = "black" {}
        [NoScaleOffset] _Surf("Surface", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-40" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Blend One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "PoolDraw.hlsl"
            TEXTURE2D_FLOAT(_Drops);
            struct Attributes { float3 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 cs : SV_POSITION; half3 at : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int slot = (int)(v.pos.z + 0.5);
                float4 at = LOAD_TEXTURE2D_LOD(_Drops, int2(slot, 0), 0);
                if (at.w <= 0.0 || PoolOverEyes() > 0.0) return o;
                at.xz += POOL_MID;
                // The mist hangs over the place of the hit, below the drops.
                float level = SAMPLE_TEXTURE2D_LOD(_Surf, sampler_LinearClamp, PoolUV(at.xz - POOL_MID), 0).x;
                at.y = lerp(level + 0.06, at.y, 0.3);
                float3 toEye = normalize(GetCameraPositionWS() - at.xyz), side = normalize(cross(float3(0, 1, 0), toEye)), up = cross(toEye, side);
                // It widens and thins out as the drop falls back.
                float size = lerp(0.42, 0.14, saturate(at.w * 1.6)) * lerp(0.8, 1.3, frac(slot * 0.618));
                o.cs = TransformWorldToHClip(at.xyz + (side * v.pos.x + up * v.pos.y) * size);
                o.at = half3(v.pos.xy, 0.11 * saturate(at.w * 3.0));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half inside = saturate(1.0h - dot(i.at.xy, i.at.xy));
                half cover = inside * inside * inside * i.at.z;
                return half4(Tone(SKY_AMBIENT * 1.5h + SUN_COLOR * 0.25h) * cover, cover);
            }
            ENDHLSL
        }
    }
}
