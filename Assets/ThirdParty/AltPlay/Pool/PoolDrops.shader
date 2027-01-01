// AltPlay's splashes (Shaders/World/DropsWorld.shader) for the pool: each drop is one small solid bead, drawn out along its flight; a drop of spray is four, which part as they fly.
Shader "QuestWater/Pool/Drops"
{
    Properties
    {
        [NoScaleOffset] _Drops("Drops", 2D) = "black" {}
        [NoScaleOffset] _Surf("Surface", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _FOVEATED_RENDERING_NON_UNIFORM_RASTER
            #include "PoolDraw.hlsl"
            TEXTURE2D_FLOAT(_Drops);
            struct Attributes { float3 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 cs : SV_POSITION; half3 colour : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int slot = (int)(v.pos.z + 0.05), bead = (int)(frac(v.pos.z + 0.05) * 10.0);
                float4 at = LOAD_TEXTURE2D_LOD(_Drops, int2(slot, 0), 0);
                float3 fly = LOAD_TEXTURE2D_LOD(_Drops, int2(slot, 1), 0).xyz;
                if (at.w <= 0.0 || PoolOverEyes() > 0.0) return o;
                at.xz += POOL_MID;
                float pace = length(fly);
                float3 along = fly / max(pace, 0.01), side = cross(along, GetCameraPositionWS() - at.xyz);
                side /= max(length(side), 0.001);
                float dice = frac(slot * 0.618), size = lerp(0.004, 0.011, dice) * (slot < 128 ? 1.0 : 1.5);
                if (slot >= SPLASHES)
                {
                    // Seconds since it left the water, worked back from its climb and the seconds it has left (Spray in PoolSim.shader).
                    float climbed = (9.8 * (at.w - 0.08) - fly.y) / 0.96, age = max(0.2 * climbed + 0.08 - at.w, 0.0);
                    float3 part = frac(float3(0.618, 0.755, 0.570) * (4 * slot + bead + 1)) * 2.0 - 1.0;
                    at.xyz += part * (0.02 + 0.45 * age);
                    // Mostly fine, with a few big ones, and far away never thinner than a pixel or so.
                    dice = frac((4 * slot + bead) * 0.382);
                    size = max(lerp(0.0025, 0.0085, dice * dice * dice), 0.0009 * distance(at.xyz, GetCameraPositionWS()));
                }
                size *= saturate(at.w * 8.0);
                o.cs = TransformWorldToHClip(at.xyz + (side * v.pos.x + along * v.pos.y * (1.0 + (slot < SPLASHES ? 0.5 : 0.3) * pace)) * size);
                o.colour = (SKY_AMBIENT * 1.5h + SUN_COLOR * 0.25h) * half(0.75 + 0.25 * v.pos.y) * half(0.8 + 0.25 * frac(slot * 0.382));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(Tone(i.colour), 1.0h); }
            ENDHLSL
        }
    }
}
