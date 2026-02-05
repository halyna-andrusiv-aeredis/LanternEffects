Shader "AAA/Kawase/KawaseBlurMagic"
{
    Properties
    {
        _Offset ("Offset", Float) = 1.0
        _GlowColor ("Glow Color", Color) = (1,1,1,1)
        _GlowIntensity ("Glow Intensity", Float) = 1.0
        
        _ShimmerScale ("Shimmer Scale", Float) = 20.0
        _ShimmerSpeed ("Shimmer Speed", Float) = 1.0
        _ShimmerIntensity ("Shimmer Intensity", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Blend One Zero

        HLSLINCLUDE
        #pragma target 3.0
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

        // Source bound by Blitter.BlitTexture
        TEXTURE2D_X(_BlitTexture);
        SAMPLER(sampler_BlitTexture);
        float4 _BlitTexture_TexelSize;

        TEXTURE2D_X(_MaskTex);
        SAMPLER(sampler_MaskTex);

        TEXTURE2D_X(_GlowTex);
        SAMPLER(sampler_GlowTex);

        float  _Offset;
        float4 _GlowColor;
        float  _GlowIntensity;

        float _ShimmerScale;
        float _ShimmerSpeed;
        float _ShimmerIntensity;

        struct Varyings
        {
            float4 positionHCS : SV_POSITION;
            float2 uv          : TEXCOORD0;
        };

        // Проста функція псевдовипадкового шуму
        float Random(float2 uv)
        {
            return frac(sin(dot(uv, float2(12.9898, 78.233))) * 43758.5453);
        }

        // Функція для створення іскор (шиммеру)
        float GetShimmer(float2 uv)
        {
            // Використовуємо стандартне ділення для Aspect Ratio
            float2 aspect = float2(_ScreenParams.x / _ScreenParams.y, 1.0);
            float2 squareUV = uv * aspect * _ShimmerScale;
            
            // Решта коду залишається такою ж
            float2 id = floor(squareUV);
            float2 gv = frac(squareUV); 

            float t = floor(_Time.y * _ShimmerSpeed);
            float n = Random(id + t);

            float size = _ShimmerIntensity; 
            
            float square = step(0.5 - size * 0.5, gv.x) * step(gv.x, 0.5 + size * 0.5) *
                           step(0.5 - size * 0.5, gv.y) * step(gv.y, 0.5 + size * 0.5);

            float occurrence = step(0.7, Random(id)); 
            
            return square * occurrence * n;
        }

        /*float GetPerspectiveOffset(float2 uv)
        {
            // 1. Читаємо глибину
            float depth = SampleSceneDepth(uv);
            // 2. Робимо її лінійною (у метрах)
            float linearDepth = LinearEyeDepth(depth, _ZBufferParams);
            
            // 3. Формула загасання: на 10 метрах блюр буде в 10 разів меншим.
            // Використовуємо max(..., 0.1), щоб не ділити на нуль, якщо камера впритул.
            return 1.0 / max(linearDepth * 0.2, 0.5); 
        }*/

        float GetPerspectiveOffset(float2 uv)
        {
            float depth = SampleSceneDepth(uv);
            
            // Перевірка: якщо це небо (глибина близька до 0 у Reverse-Z)
            #if UNITY_REVERSED_Z
                if (depth < 0.0001) return 1.0; 
            #else
                if (depth > 0.9999) return 1.0;
            #endif

            float linearDepth = LinearEyeDepth(depth, _ZBufferParams);
            return 1.0 / max(linearDepth * 0.2, 0.5); 
        }

        Varyings Vert(uint vertexID : SV_VertexID)
        {
            Varyings o;
            o.positionHCS = GetFullScreenTriangleVertexPosition(vertexID);
            o.uv          = GetFullScreenTriangleTexCoord(vertexID);
            return o;
        }

        float4 SampleSrc(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_BlitTexture, uv);
        }

        float SampleSrcR(float2 uv)
        {
            return SampleSrc(uv).r;
        }
        ENDHLSL

        // PASS 0 — Downsample
        Pass
        {
            Name "KawaseDown"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings i) : SV_Target
            {
                float pOffset = 1;//GetPerspectiveOffset(i.uv);
                // Використовуємо половину текселя для ідеального кроку
                float2 d = _BlitTexture_TexelSize.xy * (_Offset * pOffset * 0.5);

                // Чотири точки, рознесені симетрично від центру i.uv
                float4 c = SampleSrc(i.uv + float2(-d.x, -d.y));
                c += SampleSrc(i.uv + float2( d.x, -d.y));
                c += SampleSrc(i.uv + float2(-d.x,  d.y));
                c += SampleSrc(i.uv + float2( d.x,  d.y));

                return c * 0.25;
            }
            ENDHLSL
        }

        // PASS 1 — Upsample
        Pass
        {
            Name "KawaseUp"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings i) : SV_Target
            {
                float pOffset = 1;//GetPerspectiveOffset(i.uv);
                // В Upsample крок зазвичай трохи більший для м'якості
                float2 d = _BlitTexture_TexelSize.xy * (_Offset * pOffset);

                // Робимо "хрестоподібну" вибірку
                float4 c = SampleSrc(i.uv + float2(-d.x, 0));
                c += SampleSrc(i.uv + float2( d.x, 0));
                c += SampleSrc(i.uv + float2(0, -d.y));
                c += SampleSrc(i.uv + float2(0,  d.y));
                
                // Додаємо центральну точку для стабільності
                c += SampleSrc(i.uv) * 2.0;

                return c / 6.0;
            }
            ENDHLSL
        }

        // PASS 2 — Copy
        Pass
        {
            Name "Copy"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings i) : SV_Target
            {
                return SampleSrc(i.uv);
            }
            ENDHLSL
        }

        // PASS 3 — Ring = max(blur - mask, 0)
        Pass
        {
            Name "Ring"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings i) : SV_Target
            {
                float blur = SampleSrcR(i.uv);
                float mask = SAMPLE_TEXTURE2D_X(_MaskTex, sampler_MaskTex, i.uv).r;
                float ring = max(blur - mask, 0.0);
                return half4(ring, ring, ring, 1);
            }
            ENDHLSL
        }

        // PASS 4 — Composite: scene + glowColor * ring * intensity
        Pass
        {
            Name "Composite"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature _USE_SHIMMER

            half4 Frag(Varyings i) : SV_Target
            {
                float3 scene = SampleSrc(i.uv).rgb;
                float ring   = SAMPLE_TEXTURE2D_X(_GlowTex, sampler_GlowTex, i.uv).r;

                float shimmerIntensity = 0;

                #ifdef _USE_SHIMMER
                    float shimmer = GetShimmer(i.uv);
                    shimmerIntensity = shimmer * 20.0 * ring;
                    float3 shimmerColor = lerp(_GlowColor.rgb, float3(1, 1, 1), 0.5);
                #else
                    float3 shimmerColor = float3(0,0,0);
                #endif

                float3 finalGlow = (_GlowColor.rgb * ring * _GlowIntensity) + (shimmerColor * shimmerIntensity);
                float3 outCol = scene + finalGlow;

                return half4(outCol, 1);
            }
            
            ENDHLSL
        }
    }
}
