// The pool's floor and walls under water, with AltPlay's caustics. From above they waver with the ripples and lie at their real
// depth, so that what stands in the water covers them; from below AltPlay's fog lies over them.
Shader "QuestWater/Pool/Lining"
{
    Properties
    {
        [NoScaleOffset] _Surf("Surface", 2D) = "black" {}
        [NoScaleOffset] _DetailTex("Ripples and caustics", 2D) = "gray" {}
        [NoScaleOffset] _TileTex("Tiles", 2D) = "white" {}
        _LinesFromAbove("Light lines seen from above", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+5" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _FOVEATED_RENDERING_NON_UNIFORM_RASTER
            #include "PoolDraw.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _LinesFromAbove; // 0: evenly lit tiles, as bright on the whole; 1: near by, nine tenths of the contrast the lines have under water
            CBUFFER_END
            struct Attributes { float3 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half under : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.under = PoolOverEyes() > 0.0 ? 1.0h : 0.0h;
                o.ws = TransformObjectToWorld(v.pos);
                o.n = half3(v.n);
                o.cs = TransformWorldToHClip(o.ws);
                return o;
            }
            // The tiles as they show through the surface, before the surface lays its veil over them.
            half4 FromAbove(float3 at, float3 fromEye)
            {
                float level = POOL_LEVEL;
                float2 xz = at.xz;
                UNITY_UNROLL
                for (int guess = 0; guess < 2; guess++)
                {
                    xz = at.xz - fromEye.xz * saturate((level - at.y) / max(-fromEye.y, 1e-3));
                    level = SAMPLE_TEXTURE2D_LOD(_Surf, sampler_LinearClamp, PoolUV(xz), 0).x;
                }
                float4 surf = SAMPLE_TEXTURE2D_LOD(_Surf, sampler_LinearClamp, PoolUV(xz), 0);
                float2 stepX = ddx(xz), stepY = ddy(xz);
                float metres = sqrt(max(max(dot(stepX, stepX), dot(stepY, stepY)), 1e-12));
                float texels = log2(max(metres * 512.0, 1e-6)) - 0.7;
                half cover = half(smoothstep(0.0, 0.05, surf.y) * step(at.y, surf.x));
                clip(cover - 0.004h);
                half deep = half(max(surf.y, 0.0));
                half2 wind;
                Below below = PoolBelow(float3(xz.x, min(surf.x, -0.001), xz.y), half3(normalize(-fromEye)), half2(surf.zw) + Ripples(xz, texels, deep, wind));
                half net = NetFromAbove(below.hit.xz + POOL_MID + (below.normal.y > 0.5h ? 0.0 : below.hit.y), texels, NetKept(fromEye));
                half3 lit = PoolFloor(below.hit, below.normal, metres * (1.0 + 0.3 * below.sunk), lerp(0.36h, lerp(NET_MEAN, net, _LinesFromAbove), smoothstep(0.03h, 0.3h, deep)));
                half3 through = WaterThrough(below.path);
                half3 seen = Tone(lerp(below.body, lit, through));
                return half4(saturate((seen - Tone(below.body) * below.veil) / (1.0h - below.veil)), cover);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                UNITY_BRANCH
                if (i.under < 0.5h) return FromAbove(i.ws - float3(POOL_MID.x, 0.0, POOL_MID.y), i.ws - GetCameraPositionWS());
                float3 stepX = ddx(i.ws), stepY = ddy(i.ws);
                float metres = sqrt(max(max(dot(stepX, stepX), dot(stepY, stepY)), 1e-12));
                float texels = log2(max(metres * 512.0, 1e-6)) - 0.7;
                float3 at = i.ws - float3(POOL_MID.x, 0.0, POOL_MID.y);
                half3 N = normalize(i.n);
                half net = Net(i.ws.xz + (N.y > 0.5h ? 0.0 : i.ws.y), texels);
                return half4(Tone(UnderFog(PoolFloor(at, abs(N.y) > 0.5h ? half3(0, 1, 0) : N, metres, net), i.ws - GetCameraPositionWS())), 1.0h);
            }
            ENDHLSL
        }
    }
}
