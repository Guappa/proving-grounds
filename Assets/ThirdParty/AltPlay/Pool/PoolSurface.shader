// AltPlay's water as drawn (Shaders/QuestBeach.hlsl), over a tiled pool: a clear layer that mirrors the yard, foam and the water's own colour.
// The floor and walls are PoolLining's, at their real depth, so whoever stands in the water shows between the two.
Shader "QuestWater/Pool/Surface"
{
    Properties
    {
        [NoScaleOffset] _Surf("Surface", 2D) = "black" {}
        [NoScaleOffset] _Foam("Foam", 2D) = "black" {}
        [NoScaleOffset] _DetailTex("Ripples and caustics", 2D) = "gray" {}
        [NoScaleOffset] _PatternTex("Foam lace", 2D) = "gray" {}
        [NoScaleOffset] _Yard("The yard, as the water mirrors it", Cube) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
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
            #pragma multi_compile_fragment _ _FOVEATED_RENDERING_NON_UNIFORM_RASTER
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "PoolDraw.hlsl"
            TEXTURE2D(_Foam);
            TEXTURECUBE(_Yard); SAMPLER(sampler_Yard);
            CBUFFER_START(UnityPerMaterial)
            half4 _Yard_HDR; // how the platform packs the picture
            CBUFFER_END
            #define YARD_EYE float3(-17.5, 1.7, 87.0) // where the picture was taken: area 10's reflection probe
            #define YARD_WALL 69.0 // the building's face, south of the pool
            #define YARD_PIXELS 256.0

            // The picture of the yard the vehicles shine with, already in its finished colours: it takes no Tone.
            // Land and sky are far enough to stand still in it. The building is near, so towards it the look goes to the place on its wall.
            half3 Yard(float3 from, half3 R, half blur)
            {
                float3 wall = from + (float3)R * ((YARD_WALL - from.z) / min(R.z, -1e-3)) - YARD_EYE;
                float3 to = lerp((float3)R, normalize(wall), smoothstep(0.0, 0.35, -R.z));
                return DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_Yard, sampler_Yard, to, blur), _Yard_HDR);
            }
            struct Attributes { float3 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half steep : TEXCOORD1; half under : TEXCOORD2; half spill : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(float3(v.pos.x, 0.0, v.pos.z));
                float4 drawn = Rounded(_Surf, PoolUV(p.xz - POOL_MID));
                o.steep = half(smoothstep(0.2, 0.6, length(drawn.zw)));
                // From the floor up, not the rounded level: that one hangs above the floor where the water ends. Wet tiles need 6 mm, or their film flickers in them.
                p.y = PoolBed(p.x - POOL_MID.x) + max(drawn.y, 0.006);
                bool under = PoolOverEyes() > 0.0;
                if (!under)
                {
                    // A wave never closes over eyes that are in the air: near them it is pressed down to a hollow.
                    float3 eye = MiddleEye();
                    p.y -= clamp(p.y - (eye.y - 0.25 + 0.4 * length(p.xz - eye.xz)), 0.0, max(drawn.y, 0.0));
                }
                // Against the walls a wave stands at most a hand over the rim: what is higher goes up as spray.
                float2 toWall = 0.5 * POOL_SIZE - abs(p.xz - POOL_MID);
                float most = 0.12 + 0.5 * max(min(toWall.x, toWall.y), 0.0);
                p.y = p.y > 0.5 * most ? most * (1.0 - 0.5 * exp(1.0 - 2.0 * p.y / most)) : p.y;
                // Two rings: water over the rim falls steeply and runs out thin on the deck, water below it ends inside the wall.
                if (v.pos.y > 0.5)
                {
                    float2 local = p.xz - POOL_MID;
                    float over = max(p.y, 0.0), low = v.pos.y > 1.5 ? 0.004 : 0.3 * over;
                    p.xz += sign(local) * step(0.5 * POOL_SIZE - 1e-3, abs(local)) * (0.02 + (v.pos.y > 1.5 ? 3.2 : 0.9) * over);
                    p.y = lerp(p.y - 0.02, low, smoothstep(0.0, 0.015, p.y));
                }
                o.spill = 0.5h * half(v.pos.y);
                // With the head tilted one eye can be over the water while the point between them is under it: that eye looks down through a clear surface.
                o.under = under && PoolOver(GetCameraPositionWS()) > 0.0 ? 1.0h : 0.0h;
                o.ws = p;
                o.cs = TransformWorldToHClip(p);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 fromEye = i.ws - GetCameraPositionWS();
                float dist = length(fromEye);
                half3 V = half3(-fromEye / dist);
                float2 xz = i.ws.xz - POOL_MID;
                float2 stepX = ddx(xz), stepY = ddy(xz);
                float metres = sqrt(max(max(dot(stepX, stepX), dot(stepY, stepY)), 1e-12));
                float texels = log2(max(metres * 512.0, 1e-6)) - 0.7;
                #define READ(map, uv, scale) SAMPLE_TEXTURE2D_LOD(map, sampler##map, uv, texels + log2(scale))

                float2 uv = PoolUV(xz);
                half3 ragged = READ(_PatternTex, xz * 0.19, 0.19).xyz;
                // The cells show as steps along the waterline: a fixed noise lets the edge wander.
                uv += (float2)(ragged.yz - 0.5h) * 0.26 / POOL_SIZE * smoothstep(-0.45, -0.1, PoolBed(xz.x)) * (1.0h - i.steep);
                float4 surf = SAMPLE_TEXTURE2D_LOD(_Surf, sampler_LinearClamp, uv, 0);
                UNITY_BRANCH
                if (surf.y > -0.06 && surf.y < 0.3) surf = lerp(Rounded(_Surf, uv), surf, smoothstep(0.2, 0.3, surf.y));
                half4 state = half4(SAMPLE_TEXTURE2D_LOD(_Foam, sampler_LinearClamp, uv, 0));
                half foam = state.x, wet = saturate(state.y), depth = half(surf.y), deep = max(depth, 0.0h);
                half2 slope = half2(surf.zw);
                half cover = smoothstep(0.0h, 0.03h + min(1.5h * fwidth(depth), 0.12h), depth - 0.008h * ragged.x);

                half2 wind;
                half2 s = slope + Ripples(xz, texels, deep, wind);
                half2 turnX = ddx(s), turnY = ddy(s);
                // Waves carry small ripples of their own, which break the sun up into glints; calm water has none.
                half stirred = smoothstep(0.04h, 0.25h, length(slope));
                half2 rough = s + wind * (0.22h * stirred);
                float2 roughX = ddx(rough), roughY = ddy(rough);
                float2 past = max(abs(xz) - 0.5 * POOL_SIZE, 0.0);
                half over = half(saturate(max(past.x, past.y) * 40.0));
                s -= half2(sign(xz) * smoothstep(0.0, 0.05, past)) * 1.2h * (1.0h - i.spill);

                UNITY_BRANCH
                if (i.under > 0.5h)
                {
                    // From below: the sky in a round window overhead, and around it a mirror of the deep.
                    half3 down = normalize(half3(s.x, -1.0h, s.y));
                    half up = saturate(dot(V, down));
                    half window = smoothstep(0.62h, 0.70h, up);
                    half3 c = lerp(UnderBody(-0.25h) * 1.3h, SkyColor(normalize(half3(-V.x * 1.3h, max(-V.y, 0.05h), -V.z * 1.3h))), window);
                    c += half3(0.5, 0.55, 0.5) * saturate(foam) * ragged.x;
                    return half4(Tone(UnderFog(c, fromEye)), 1.0h);
                }

                half3 N = normalize(half3(-s.x, 1.0h, -s.y));
                N = normalize(N + V * max(0.08h - dot(N, V), 0.0h));
                half inv = 1.0h - saturate(dot(N, V));
                half fresnel = 0.02h + 0.98h * inv * inv * inv * inv * inv;
                half3 R = reflect(-V, N);
                R.y = abs(R.y);

                Below below = PoolBelow(float3(xz.x, min(i.ws.y, -0.001), xz.y), V, s);
                // The front of a wave over the rim has the pool's whole width of water behind it.
                below.veil = lerp(below.veil, 0.7h * (1.0h - i.spill), over);
                // As blurred as the mirror turns within a pixel, and more where the ripples have become too small to see: neither sparkles.
                half turn = 2.0h * sqrt(max(dot(turnX, turnX), dot(turnY, turnY)));
                half flatness = inv * inv * inv * inv;
                flatness *= flatness * flatness * flatness;
                half blur = max(log2(max(turn * YARD_PIXELS / HALF_PI, 1e-3h)), 0.5h + 0.5h * clamp(half(texels), 0.0h, 4.0h) + 1.5h * flatness);
                half3 mirrored = Yard(i.ws, R, min(blur, 5.0h));
                // The top of a wave stands clear of the wall and the land: where the ripples turn it to the sky it shines like the sky.
                half crest = smoothstep(0.015h, 0.055h, half(surf.x - POOL_LEVEL)) * (1.0h - over);
                mirrored = lerp(mirrored, max(mirrored, Tone(SkyColor(R))), 0.75h * crest);
                float3 toSun = reflect(-(float3)V, normalize(float3(-rough.x, 1.0, -rough.y)));
                float lobe = saturate(dot(normalize(float3(toSun.x, abs(toSun.y), toSun.z)), normalize(float3(SUN_DIR))));
                // Where the mirror turns a lot within a pixel the sun is spread out, or single pixels flash.
                float sharp = 900.0 / (1.0 + 500.0 * max(dot(roughX, roughX), dot(roughY, roughY)));
                half glint = half(pow(lobe, sharp) * sharp / 900.0) * (1.0h - 0.55h * stirred);
                half4 water = half4(lerp(Tone(below.body) * below.veil, mirrored, fresnel) + SUN_COLOR * 1.6h * glint, 1.0h - (1.0h - below.veil) * (1.0h - fresnel));

                // Foam: density decides how far the lace closes. A lip of it rides on the very edge of the water.
                foam += 0.30h * smoothstep(-0.004h, 0.006h, depth) * (1.0h - smoothstep(0.012h, 0.045h, depth)) * smoothstep(0.9h, 1.0h, wet) + 0.3h * over * (1.0h - i.spill);
                // Only a wave that breaks is white all over: elsewhere the lace stays open, however much is stirred up.
                foam = min(foam, 0.36h + 0.04h * max(foam - 0.36h, 0.0h)) + 0.35h * state.w * saturate(foam);
                // Out on the deck the lace opens up until only strands are left.
                foam *= 1.0h - 0.7h * smoothstep(0.5h, 1.0h, i.spill) * over;
                half white = 0.0h;
                half3 foamLit = 0.0h;
                UNITY_BRANCH
                if (foam > 0.05h)
                {
                    half steep = 0.45h * smoothstep(0.25h, 0.8h, length(slope));
                    half lace = READ(_PatternTex, xz * 0.62 + s * 0.15 + wind * 0.07, 0.62).x;
                    half blur = 0.17h * half(saturate(exp2(texels + 0.7) * 0.62));
                    half open = 1.0h - min(foam * 0.95h, 0.9h);
                    lace = lerp(lace, 0.55h, 0.8h * steep);
                    white = smoothstep(open - 0.2h * steep - blur, open + 0.28h + 0.3h * steep + blur, lace) * smoothstep(0.05h, 0.35h, foam);
                    half3 heaps = normalize(N + half3(wind.x, 0.0h, wind.y) * 0.9h);
                    foamLit = half3(0.90, 0.92, 0.92) * (0.52h + 0.52h * lace) * (SUN_COLOR * 0.5h * saturate(dot(heaps, SUN_DIR) * 0.85h + 0.3h) + SKY_AMBIENT);
                }
                // A film this thin mirrors nothing: on the deck only the foam is seen.
                water *= 1.0h - smoothstep(0.45h, 0.65h, i.spill) * over;
                water = lerp(water, half4(Tone(foamLit), 1.0h), white * 0.94h);

                // Wet tiles keep a thin film of the same mirror over their own darker colour.
                half film = saturate(wet * 1.4h - 0.5h) * (0.04h + 0.6h * inv * inv * inv);
                half3 damp = lerp(Tone(half3(0.02, 0.04, 0.05)), mirrored, saturate(film * 3.0h));
                half dampness = max(0.32h * smoothstep(0.0h, 0.6h, wet), film);
                half4 seen = lerp(half4(damp * dampness, dampness), water, max(cover, white * 0.94h));
                seen *= 1.0h - smoothstep(0.7h, 0.98h, i.spill + 0.3h * (ragged.y - 0.5h)) * over;
                clip(seen.a - 0.004h);
                return seen;
            }
            ENDHLSL
        }
    }
}
