Shader "AAA/Lantern/MagicSharpTrail"
{
    Properties
    {
        [HDR] _Color ("Magic Color", Color) = (0, 0.8, 1, 1)
        _Width ("Max Width", Float) = 0.5
        _LifeTime ("Life Time", Float) = 2.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct TrailPoint { float3 position; float timeAlive; };
            StructuredBuffer<TrailPoint> _TrailBuffer;
            float _Width, _LifeTime;
            float4 _Color;
            int _PointsPerTrail; // ПЕРЕЙМЕНОВАНО з _PointsCount для синхронізації

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            Varyings vert (uint vertexID : SV_VertexID, uint instanceID : SV_InstanceID)
            {
                Varyings o;
                uint offset = instanceID * (uint)_PointsPerTrail;
                
                uint segmentIdx = vertexID / 6;
                uint vertexInSegment = vertexID % 6;
                uint quadIndices[6] = {0, 1, 2, 2, 1, 3};
                uint localIdx = quadIndices[vertexInSegment];

                uint pointIdx = offset + segmentIdx + (localIdx / 2);
                uint side = localIdx % 2; 

                TrailPoint p = _TrailBuffer[pointIdx];
                
                uint nextIdx = offset + min(segmentIdx + 1, (uint)_PointsPerTrail - 1);
                float3 dir = normalize(_TrailBuffer[nextIdx].position - p.position + float3(0, 0.001, 0));
                float3 viewDir = normalize(p.position - _WorldSpaceCameraPos);
                float3 right = normalize(cross(dir, viewDir));

                float lifeRatio = saturate(p.timeAlive / _LifeTime);
                float widthMultiplier = pow(1.0 - lifeRatio, 0.7);

                float3 worldPos = p.position + right * (side - 0.5f) * _Width * widthMultiplier;

                o.positionCS = TransformWorldToHClip(worldPos);
                // ВИПРАВЛЕНО UV: segmentIdx замість pointIdx
                o.uv = float2((float)segmentIdx / (float)_PointsPerTrail, (float)side);
                o.alpha = widthMultiplier;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float sideMask = i.uv.y * (1.0 - i.uv.y) * 4.0;
                
                // Ефект іскорок
                float2 sparkleUV = i.uv * float2(25.0, 5.0); 
                sparkleUV.x -= _Time.y * 3.0; 
                
                float noise = frac(sin(dot(sparkleUV, float2(12.9898, 78.233))) * 43758.5453);
                float sparkle = pow(noise, 60.0); 
                float sparkleIntensity = sparkle * 80.0;

                float3 finalColor = _Color.rgb * (1.0 + sparkleIntensity);
                return float4(finalColor, i.alpha * sideMask);
            }
            ENDHLSL
        }
    }
}