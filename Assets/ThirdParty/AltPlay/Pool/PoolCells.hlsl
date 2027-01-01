// AltPlay's solver (Shaders/SolverCells.hlsl, after Swash, see LICENSE-Swash.txt) for a pool: walls all round in place of the open sea's rim.
// The host gives At, FoamAt, Bed, CellPosition and _N, _Dx, _Dt, _FrameDt.
#ifndef POOL_CELLS
#define POOL_CELLS

#define DRY 0.0004
#define G 9.81
#define WAVE_COURANT 0.66
#define FLOW_COURANT_THIN 0.45
#define FLOW_COURANT_DEEP 0.3

// Depth that can actually pass a face, taken from the upstream side.
float FaceDepth(float4 a, float4 b, float vel)
{
    float za = a.x + a.w, zb = b.x + b.w;
    float up = vel > 0.0 ? za : (vel < 0.0 ? zb : max(za, zb));
    return max(up - max(a.w, b.w), 0.0);
}
// Gravity on a face, lowered only where waves would outrun the time step.
float FaceGravity(float4 a, float4 b, float k)
{
    float h = max(max(a.x + a.w, b.x + b.w) - max(a.w, b.w), 1e-4);
    return min(G, WAVE_COURANT * WAVE_COURANT / (k * k * h));
}
float Friction(float speed, float hf)
{
    const float manning = 0.021;
    return 1.0 + _Dt * (G * manning * manning * speed * exp2(-1.3333333 * log2(hf)) + 3.0e-6 / (hf * hf));
}
float SpeedCap(float hf, float k)
{
    return min(lerp(FLOW_COURANT_THIN, FLOW_COURANT_DEEP, smoothstep(0.6, 1.5, hf)) / k, 3.2 * sqrt(G * (hf + 0.02)));
}

float4 MomentumCell(int2 i)
{
    float4 C = At(i), E = At(i + int2(1, 0)), W = At(i + int2(-1, 0)), S = At(i + int2(0, 1)), N = At(i + int2(0, -1));
    if (C.x + E.x + S.x < DRY) return float4(C.x, 0, 0, C.w);
    float4 EE = At(i + int2(2, 0)), SS = At(i + int2(0, 2)), SE = At(i + int2(1, 1)), NE = At(i + int2(1, -1)), SW = At(i + int2(-1, 1));

    float k = _Dt / _Dx;
    float headC = C.x + C.w;
    float qxW = FaceDepth(W, C, W.y) * W.y;
    float hE = FaceDepth(C, E, C.y);
    float qxC = hE * C.y;
    float qxE = FaceDepth(E, EE, E.y) * E.y;
    float qzN = FaceDepth(N, C, N.z) * N.z;
    float hS = FaceDepth(C, S, C.z);
    float qzC = hS * C.z;
    float qzS = FaceDepth(S, SS, S.z) * S.z;
    float qzE = FaceDepth(E, SE, E.z) * E.z;
    float qzNE = FaceDepth(NE, E, NE.z) * NE.z;
    float qxS = FaceDepth(S, SE, S.y) * S.y;
    float qxSW = FaceDepth(SW, S, SW.y) * SW.y;

    // Viscosity on converging flow alone: takes out the jitter of short waves.
    float calm = min(0.01, 0.07 * _Dx * _Dx / _Dt) * _Dt / (_Dx * _Dx);
    float outC = qxC - qxW + qzC - qzN;
    float outE = qxE - qxC + qzE - qzNE;
    float outS = qxS - qxSW + qzS - qzC;

    float u = 0.0;
    if (hE > DRY && i.x < _N.x - 1)
    {
        float hm = max(0.5 * (C.x + E.x), 0.5 * hE);
        float a = 0.5 * (qxW + qxC), b = 0.5 * (qxC + qxE), c = 0.5 * (qzN + qzNE), d = 0.5 * (qzC + qzE);
        float adv = max(a, 0.0) * (C.y - W.y) + min(b, 0.0) * (E.y - C.y) + max(c, 0.0) * (C.y - N.y) + min(d, 0.0) * (S.y - C.y);
        u = C.y - k * adv / max(hm, 0.004) - FaceGravity(C, E, k) * k * (E.x + E.w - headC)
          + calm * smoothstep(0.015, 0.12, min(C.x, E.x)) * (outE - outC) / max(hm, 0.004);
        float vm = 0.25 * (C.z + E.z + N.z + NE.z);
        float hf = max(hm, 0.002);
        u /= Friction(sqrt(u * u + vm * vm), hf);
        float cap = SpeedCap(hf, k);
        u = clamp(u, -cap, cap);
    }
    float v = 0.0;
    if (hS > DRY && i.y < _N.y - 1)
    {
        float hm = max(0.5 * (C.x + S.x), 0.5 * hS);
        float a = 0.5 * (qzN + qzC), b = 0.5 * (qzC + qzS), c = 0.5 * (qxW + qxSW), d = 0.5 * (qxC + qxS);
        float adv = max(a, 0.0) * (C.z - N.z) + min(b, 0.0) * (S.z - C.z) + max(c, 0.0) * (C.z - W.z) + min(d, 0.0) * (E.z - C.z);
        v = C.z - k * adv / max(hm, 0.004) - FaceGravity(C, S, k) * k * (S.x + S.w - headC)
          + calm * smoothstep(0.015, 0.12, min(C.x, S.x)) * (outS - outC) / max(hm, 0.004);
        float um = 0.25 * (C.y + S.y + W.y + SW.y);
        float hf = max(hm, 0.002);
        v /= Friction(sqrt(v * v + um * um), hf);
        float cap = SpeedCap(hf, k);
        v = clamp(v, -cap, cap);
    }
    // The walls keep every wave in, where a beach lets it run out: so it dies away by itself.
    return float4(C.x, float2(u, v) * exp(-0.12 * _Dt), C.w);
}

bool Finite(float x) { return (asuint(x) & 0x7f800000u) != 0x7f800000u; }

float4 ContinuityCell(int2 i)
{
    float4 C = At(i), E = At(i + int2(1, 0)), S = At(i + int2(0, 1)), W = At(i + int2(-1, 0)), N = At(i + int2(0, -1));
    if (i.x == 0) W.y = 0.0;
    if (i.y == 0) N.z = 0.0;
    float flow = FaceDepth(C, E, C.y) * C.y - FaceDepth(W, C, W.y) * W.y + FaceDepth(C, S, C.z) * C.z - FaceDepth(N, C, N.z) * N.z;
    float4 s = C;
    s.x = max(C.x - _Dt / _Dx * flow, 0.0);
    // No wave stands 30 m deep: that is water that blew up, and it would stay.
    if (!(Finite(s.x) && Finite(s.y) && Finite(s.z)) || s.x > 30.0) s = float4(max(POOL_LEVEL - s.w, 0.0), 0, 0, s.w);
    return s;
}

// Foam that moves on with the water, spreads and goes in patches; and the level, depth and slope that are drawn.
void SurfaceCell(int2 i, out float4 foamOut, out float4 surfOut)
{
    float4 C = At(i), E = At(i + int2(1, 0)), S = At(i + int2(0, 1)), W = At(i + int2(-1, 0)), N = At(i + int2(0, -1));
    float h = C.x, z = C.x + C.w;
    float2 vel = 0.5 * float2(W.y + C.y, N.z + C.z);
    float speed = length(vel);
    float4 wet = float4(E.x > DRY, W.x > DRY, S.x > DRY, N.x > DRY);
    float4 level = float4(E.x + E.w, W.x + W.w, S.x + S.w, N.x + N.w);
    float4 beside = lerp(z.xxxx, level, wet);
    float2 slope = float2(beside.x - beside.y, beside.z - beside.w) / (2.0 * _Dx);

    float height = z, depth = h;
    if (h <= DRY)
    {
        // The level next door carries on into dry cells, so the drawn waterline runs between cells.
        float count = dot(wet, 1.0);
        float around = count > 0.0 ? dot(wet, level) / count : C.w;
        depth = count > 0.0 ? min(around - C.w, 0.0) : -0.05;
        height = C.w + max(depth, 0.0);
        slope = 0.0;
    }

    float rise = -(FaceDepth(C, E, C.y) * C.y - FaceDepth(W, C, W.y) * W.y + FaceDepth(C, S, C.z) * C.z - FaceDepth(N, C, N.z) * N.z) / _Dx;
    float celerity = sqrt(G * max(h, 0.03));
    float breaking = smoothstep(0.10, 0.36, rise / celerity) * smoothstep(0.10, 0.34, length(slope)) * smoothstep(0.004, 0.03, h);
    float tip = (dot(1.0 - wet, 1.0) > 0.5 && h > DRY && rise > 0.0) ? smoothstep(0.25, 0.9, speed) : 0.0;

    float2 uv = (float2(i) + 0.5) / _N, size = _N * _Dx;
    float2 back = uv - vel * (1.0 + 0.12 * breaking) * _FrameDt / size;
    float4 f = max(FoamAt(back), 0.0);
    float wetTile = FoamAt(uv).y;
    f.x += (breaking * 6.0 + tip * 0.9) * _FrameDt;
    float pace = lerp(2.2, 1.0, smoothstep(0.0, 0.05, h));
    f.x = min(f.x, max(2.0, 0.97 * FoamAt(back).x));
    [branch] if (f.x > 0.02)
    {
        const float2 wide = 1.0 / _N;
        float beside_ = 0.25 * (FoamAt(back + float2(wide.x, 0.0)).x + FoamAt(back - float2(wide.x, 0.0)).x + FoamAt(back + float2(0.0, wide.y)).x + FoamAt(back - float2(0.0, wide.y)).x);
        f.x = lerp(f.x, beside_, (1.0 - exp(-5.0 * _FrameDt)) * (1.0 - 0.8 * breaking));
    }
    f.x = max(f.x * exp(-_FrameDt * pace * (0.11 + 0.45 * f.x)) - 0.012 * _FrameDt, 0.0);
    // Dries in bites, one frame in eight: at 16 bits the small steps of every frame can get lost, and the tiles would stay dark.
    float bite = frac(sin(dot(float2(i), float2(12.9898, 78.233)) + frac(_Time.y * 0.731) * 91.7) * 43758.5453) < 0.125 ? 8.0 * _FrameDt : 0.0;
    f.y = h > DRY ? 1.0 : max(wetTile * exp(-bite / 22.0) - 0.004 * bite, 0.0);
    foamOut = float4(f.x, f.y, 0.0, breaking);
    surfOut = float4(height, depth, slope);
}
#endif
