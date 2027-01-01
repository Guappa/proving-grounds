// Notes which things can be seen from where, for hiding the rest (RoomSight.cs). Never in a build.
Shader "Hidden/TestField/SightName"
{
    Properties { _Cull ("Cull", Float) = 2 }
    SubShader
    {
        Cull [_Cull]
        ColorMask 0

        HLSLINCLUDE
        #pragma target 5.0
        #pragma vertex Place
        #pragma fragment Name
        #include "UnityCG.cginc"
        float3 _SightMove;
        struct Spot { float4 onScreen : SV_POSITION; float3 inWorld : TEXCOORD0; };
        Spot Place(float4 at : POSITION)
        {
            Spot spot;
            spot.inWorld = mul(unity_ObjectToWorld, at).xyz + _SightMove;
            spot.onScreen = mul(UNITY_MATRIX_VP, float4(spot.inWorld, 1));
            return spot;
        }
        ENDHLSL

        // What hides the things behind it. It covers every pixel it touches, or a hairline seam between two walls lets a pixel through that no player sees.
        Pass
        {
            ZWrite On
            Conservative True
            HLSLPROGRAM
            float4 Name(Spot spot) : SV_Target { return 0; }
            ENDHLSL
        }

        // Every thing that isn't hidden, also where several lie over each other.
        Pass
        {
            ZWrite Off
            HLSLPROGRAM
            #define SIDES 8
            RWStructuredBuffer<uint> _SightSeen : register(u1);
            uint _SightNumber, _SightSides;
            float3 _SightEye;
            float _SightBack;
            float4 _SightLow[SIDES], _SightHigh[SIDES];

            // The stretch of a line inside a box, empty when its end lies before its start.
            float2 Within(float3 from, float3 way, float3 low, float3 high)
            {
                way = abs(way) < 1e-5 ? 1e-5 : way;
                float3 one = (low - from) / way, other = (high - from) / way, enter = min(one, other), leave = max(one, other);
                return float2(max(max(enter.x, enter.y), max(enter.z, 0)), min(min(leave.x, leave.y), min(leave.z, _SightBack)));
            }

            // Every side of the building this line of sight passes on its way in. Box 0 is what the sides in the air leave out: the middle of the space over the hall.
            uint SidesPassed(float3 seen)
            {
                float3 way = normalize(_SightEye - seen);
                float2 middle = Within(_SightEye, way, _SightLow[0].xyz, _SightHigh[0].xyz);
                uint sides = 0;
                for (uint side = 1; side < SIDES; side++)
                {
                    float2 part = Within(_SightEye, way, _SightLow[side].xyz, _SightHigh[side].xyz);
                    bool leftOut = _SightLow[side].w > 0 && middle.x < middle.y && middle.x <= part.x && middle.y >= part.y;
                    if (part.x < part.y && !leftOut) sides |= 1u << side;
                }
                return sides;
            }

            [earlydepthstencil]
            float4 Name(Spot spot) : SV_Target
            {
                InterlockedOr(_SightSeen[_SightNumber], _SightBack > 0 ? SidesPassed(spot.inWorld) : _SightSides);
                return 0;
            }
            ENDHLSL
        }
    }
}
