Shader "AAA/Comet/CometSharpTrail"
{
    Properties
    {
        [HDR] _Color ("Fire Color", Color) = (1, 0.5, 0.1, 1)
        _Width ("Max Width", Float) = 0.4
        _LifeTime ("Dissolve Speed", Float) = 1.0 // Час у секундах до повного зникнення
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+100" "RenderPipeline" = "UniversalPipeline" }
        
        Blend One One // Адитивне змішування (світіння)
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct TrailPoint {
                float3 position;
                float timeAlive;
            };

            StructuredBuffer<TrailPoint> _TrailBuffer;
            float _Width;
            float4 _Color;
            int _PointsPerTrail;
            float _LifeTime;
            int _HeadIndex;

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            //Varyings vert (uint vertexID : SV_VertexID)
           Varyings vert (uint vertexID : SV_VertexID, uint instanceID : SV_InstanceID)
            {
                Varyings o;
                uint offset = instanceID * (uint)_PointsPerTrail;
               
                uint segmentIdx = vertexID / 6;
                uint vertexInSegment = vertexID % 6;
               
                uint quadIndices[6] = {0, 1, 2, 2, 1, 3};
                uint localIdx = quadIndices[vertexInSegment];
                uint side = localIdx % 2;
                int currentIdx = ((int)_HeadIndex - (int)segmentIdx - (int)(localIdx / 2) + (int)_PointsPerTrail) % (int)_PointsPerTrail;
               
                int nextIdxRel = ((int)_HeadIndex - (int)segmentIdx + 1 + (int)_PointsPerTrail) % (int)_PointsPerTrail;
                int prevIdxRel = ((int)_HeadIndex - (int)segmentIdx - 1 + (int)_PointsPerTrail) % (int)_PointsPerTrail;

                TrailPoint p = _TrailBuffer[offset + currentIdx];
                TrailPoint pNext = _TrailBuffer[offset + nextIdxRel];
                TrailPoint pPrev = _TrailBuffer[offset + prevIdxRel];
               
                float3 dir = normalize(pNext.position - pPrev.position + float3(0, 0.0001, 0));
               
                float3 viewDir = normalize(p.position - _WorldSpaceCameraPos);
                float3 right = normalize(cross(dir, viewDir));
               
                float lifeRatio = saturate(p.timeAlive / _LifeTime);
               
                float fadeAlongTrail = 1.0 - ((float)segmentIdx / (float)_PointsPerTrail);
                float widthMultiplier = pow(fadeAlongTrail, 0.7) * saturate(1.0 - lifeRatio);
               
                float3 worldPos = p.position + right * (side - 0.5f) * _Width * widthMultiplier;

                o.positionCS = TransformWorldToHClip(worldPos);
               
                o.uv = float2((float)segmentIdx / (float)_PointsPerTrail, (float)side);
                o.alpha = widthMultiplier;

                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float sideMask = i.uv.y * (1.0 - i.uv.y) * 4.0;
                float headGlow = pow(1.0 - i.uv.x, 2.0) * 0.5 + 0.5;
                
                float3 finalRGB = _Color.rgb * headGlow * 2.0;
                float finalAlpha = i.alpha * sideMask;

                return float4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }
    }
}
