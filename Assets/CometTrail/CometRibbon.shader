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
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" "RenderPipeline" = "UniversalPipeline" }
        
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
            int _PointsCount;
            float _LifeTime;

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };
            //Varyings vert (uint vertexID : SV_VertexID)
            Varyings vert (uint vertexID : SV_VertexID, uint instanceID : SV_InstanceID)
            {
                Varyings o;

                // Розраховуємо зміщення для конкретного ліхтарика
                // _PointsCount - це скільки точок в одному шлейфі (наприклад, 64)
                uint offset = instanceID * (uint)_PointsCount;// 
                
                uint segmentIdx = vertexID / 6;
                uint vertexInSegment = vertexID % 6;
                uint quadIndices[6] = {0, 1, 2, 2, 1, 3};
                uint localIdx = quadIndices[vertexInSegment];

                //uint pointIdx = segmentIdx + (localIdx / 2);
                uint pointIdx = offset + segmentIdx + (localIdx / 2);
                uint side = localIdx % 2; 

                TrailPoint p = _TrailBuffer[pointIdx];
                
                // Напрямок між точками для розвороту стрічки
                uint nextIdx = min(pointIdx + 1, (uint)_PointsCount - 1);
                uint prevIdx = max((int)pointIdx - 1, 0);
                float3 dir = normalize(_TrailBuffer[nextIdx].position - _TrailBuffer[prevIdx].position + float3(0, 0.001, 0));

                // Білборд: дивимося на камеру
                float3 viewDir = normalize(p.position - _WorldSpaceCameraPos);
                float3 right = normalize(cross(dir, viewDir));

                // КЛЮЧОВА ЛОГІКА ЗВУЖЕННЯ:
                // Вираховуємо, наскільки "стара" ця точка відносно _LifeTime
                float lifeRatio = saturate(p.timeAlive / _LifeTime);
                
                // Чим старіша точка (чим далі вона від кульки), тим вона вужча (width -> 0)
                // pow(..., 0.7) робить форму більш схожою на полум'я, а не на пряму лінію
                float widthMultiplier = pow(1.0 - lifeRatio, 0.7);

                // Якщо точка прожила свій термін, її ширина стає 0 (трикутник замикається)
                float3 worldPos = p.position + right * (side - 0.5f) * _Width * widthMultiplier;

                o.positionCS = TransformWorldToHClip(worldPos);
                o.uv = float2((float)pointIdx / _PointsCount, (float)side);
                o.alpha = widthMultiplier; // Альфа також залежить від віку точки

                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // Маска для боків (UV.y від 0 до 1) - робить стрічку об'ємною
                float sideMask = i.uv.y * (1.0 - i.uv.y) * 4.0;
                
                // Посилюємо яскравість біля "носа" (кульки)
                float headGlow = pow(1.0 - i.uv.x, 2.0) * 0.5 + 0.5;

                // Фінальний колір вогню
                float3 finalRGB = _Color.rgb * headGlow * 2.0;
                float finalAlpha = i.alpha * sideMask;

                return float4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }
    }
}
