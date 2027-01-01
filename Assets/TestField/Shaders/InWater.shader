// Made in part from AltPlay's code (https://github.com/Ladypoly/AltPlay) and outside this repository's licences: see CREDITS.md.
// Laid once more over a loose item while it is in the pool (PoolThings.cs): the water's tint for each spot's own depth and the light ripples,
// so that it looks as deep as the tiles beside it. What is out of the water keeps its look.
Shader "TestField/InWater"
{
    Properties
    {
        [NoScaleOffset] _Surf("Surface", 2D) = "black" {}
        [NoScaleOffset] _DetailTex("Ripples and caustics", 2D) = "gray" {}
    }
    SubShader
    {
        // After every solid thing and before the soft shadows and the surface.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Geometry+500" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            // colour * (alpha + what is there): one draw both dims each colour by its own share and adds the water's.
            Blend SrcAlpha SrcColor, Zero One
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _FOVEATED_RENDERING_NON_UNIFORM_RASTER
            #include "Assets/ThirdParty/AltPlay/Pool/PoolDraw.hlsl"

            // The share of a sunlit thing's light that comes through the ripples.
            #define RIPPLED 0.7h
            #define MIDDLING 0.3h

            struct Attributes { float3 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half up : TEXCOORD1; half under : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.under = PoolOverEyes() > 0.0 ? 1.0h : 0.0h;
                o.ws = TransformObjectToWorld(v.pos);
                o.up = half(TransformObjectToWorldNormal(v.n).y);
                o.cs = TransformWorldToHClip(o.ws);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 xz = i.ws.xz - POOL_MID;
                float2 surface = SAMPLE_TEXTURE2D_LOD(_Surf, sampler_LinearClamp, PoolUV(xz), 0).xy;
                float sunk = surface.x - i.ws.y;
                clip(min(min(0.5 * POOL_SIZE.x - abs(xz.x), 0.5 * POOL_SIZE.y - abs(xz.y)), min(sunk, surface.y - 1e-4)));
                float3 stepX = ddx(i.ws), stepY = ddy(i.ws);
                float texels = log2(max(sqrt(max(max(dot(stepX, stepX), dot(stepY, stepY)), 1e-12)) * 512.0, 1e-6)) - 0.7;

                // What the water makes of black and of white; everything else lies between.
                float3 fromEye = i.ws - GetCameraPositionWS();
                half3 black, white;
                if (i.under > 0.5h)
                {
                    black = Tone(UnderFog(0.0h, fromEye));
                    white = Tone(UnderFog(1.0h, fromEye));
                }
                else
                {
                    half path = WaterPath(-normalize(fromEye), sunk, -i.ws.y);
                    half3 body = WaterBody(half(sunk)), through = WaterThrough(path);
                    // PoolSurface lays the veil itself.
                    half veil = WaterVeil(path);
                    half3 veiled = Tone(body) * veil;
                    black = saturate((Tone(body * (1.0h - through)) - veiled) / (1.0h - veil));
                    white = saturate((Tone(lerp(body, 1.0h, through)) - veiled) / (1.0h - veil));
                }
                half left = i.under > 0.5h ? 1.0h : NetKept(fromEye);
                half net = NetFromAbove(i.ws.xz + (i.up > 0.5h ? 0.0 : i.ws.y), texels, left);
                half rippled = RIPPLED * saturate(0.4h + 0.6h * i.up) * half(smoothstep(0.03, 0.3, sunk));
                half3 kept = max(white - black, 0.004h) / Tone(1.0h) * lerp(1.0h, (0.45h + 1.5h * net) / 0.99h, rippled);
                // One alpha serves three colours and none may pass 1, so the sum is exact for a middling tone and near it for the rest.
                half3 middling = black + MIDDLING * kept;
                const half3 seen = half3(0.30, 0.59, 0.11);
                half added = max(dot(black, seen) / dot(kept, seen), max(middling.r, max(middling.g, middling.b)) - MIDDLING);
                return half4(middling / (added + MIDDLING), added);
            }
            ENDHLSL
        }
    }
}
