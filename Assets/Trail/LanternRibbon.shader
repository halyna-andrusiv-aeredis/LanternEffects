Shader "AAA/Lantern/MagicSharpTrail"
{
    Properties
    {
        [HDR] _Color ("Magic Color", Color) = (0, 0.8, 1, 1)
        _Width ("Max Width", Float) = 0.5
        _LifeTime ("Life Time", Float) = 2.0
        _FadeStart ("Fade Start Ratio", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct TrailPoint { float3 position; float timeAlive; };
            StructuredBuffer<TrailPoint> _TrailBuffer;
            float _Width, _LifeTime, _FadeStart;
            float4 _Color;
            int _PointsCount;

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            Varyings vert (uint vertexID : SV_VertexID)
            {
                Varyings o;
                uint pointIdx = (vertexID / 6) + ((vertexID % 6) / 2);
                uint side = (vertexID % 6) % 2; 

                TrailPoint p = _TrailBuffer[pointIdx];
                
                uint nextIdx = min(pointIdx + 1, (uint)_PointsCount - 1);
                float3 dir = normalize(_TrailBuffer[nextIdx].position - p.position + float3(0, 0.001, 0));
                float3 viewDir = normalize(p.position - _WorldSpaceCameraPos);
                float3 right = normalize(cross(dir, viewDir));

                float lifeRatio = saturate(p.timeAlive / _LifeTime);
                
                // Якщо lifeRatio > 1 (точка мертва), widthMultiplier стане 0
float widthMultiplier = 1.0 - saturate(lifeRatio); 

// Додатково можна додати перевірку на "свіжість" перших точок
if (p.timeAlive > _LifeTime) widthMultiplier = 0;
                widthMultiplier = pow(widthMultiplier, 0.7);

                float3 worldPos = p.position + right * (side - 0.5f) * _Width * widthMultiplier;

                o.positionCS = TransformWorldToHClip(worldPos);
                o.uv = float2((float)pointIdx / _PointsCount, (float)side);
                o.alpha = widthMultiplier;
                return o;
                
            }

            half4 frag (Varyings i) : SV_Target
        {
            // Маска боків (щоб блискітки не обривалися на краях стрічки)
            float sideMask = i.uv.y * (1.0 - i.uv.y) * 4.0;
            
            // 1. ГЕНЕРАЦІЯ ШУМУ
            // Збільшуємо 15.0 до 30.0, якщо хочеш дрібніші іскри
            float2 sparkleUV = i.uv * float2(25.0, 5.0); 
            sparkleUV.x -= _Time.y * 3.0; // Швидкість руху іскорок по шлейфу
            
            float noise = frac(sin(dot(sparkleUV, float2(12.9898, 78.233))) * 43758.5453);
            
            // 2. ФОРМУВАННЯ ГOСТРОТИ (SPARKLE)
            // Збільшуй 50.0 (наприклад до 80.0), щоб іскри були меншими і рідшими
            float sparkle = pow(noise, 60.0); 
            
            // 3. ЯСКРАВІСТЬ (МНОЖНИК)
            // Множимо на 50.0 або 100.0, щоб вони світилися в HDR
            float sparkleIntensity = sparkle * 80.0;

            // 4. КОЛІР
            // Додаємо іскри до основного кольору. 
            // i.alpha змушує іскри зникати разом із хвостом.
            float3 finalColor = _Color.rgb * (1.0 + sparkleIntensity);
            float finalAlpha = i.alpha * sideMask;

            return float4(finalColor, finalAlpha);
        }
            ENDHLSL
        }
    }
}