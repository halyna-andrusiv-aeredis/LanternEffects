Shader "Hidden/Kawase/DualKawase"
{
    Properties
    {
        _Offset ("Offset", Float) = 1.0
        _GlowColor ("Glow Color", Color) = (1,1,1,1)
        _GlowIntensity ("Glow Intensity", Float) = 1.0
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

        struct Varyings
        {
            float4 positionHCS : SV_POSITION;
            float2 uv          : TEXCOORD0;
        };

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
                float2 d = _BlitTexture_TexelSize.xy * _Offset;

                float4 c =
                    SampleSrc(i.uv + float2(-d.x, -d.y)) +
                    SampleSrc(i.uv + float2( d.x, -d.y)) +
                    SampleSrc(i.uv + float2(-d.x,  d.y)) +
                    SampleSrc(i.uv + float2( d.x,  d.y));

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
                float2 d = _BlitTexture_TexelSize.xy * _Offset;

                float4 c =
                    SampleSrc(i.uv + float2(-d.x, 0)) +
                    SampleSrc(i.uv + float2( d.x, 0)) +
                    SampleSrc(i.uv + float2(0, -d.y)) +
                    SampleSrc(i.uv + float2(0,  d.y));

                return c * 0.25;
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

            half4 Frag(Varyings i) : SV_Target
            {
                float3 scene = SampleSrc(i.uv).rgb;
                float ring   = SAMPLE_TEXTURE2D_X(_GlowTex, sampler_GlowTex, i.uv).r;

                float glow = ring * _GlowIntensity;
                float3 outCol = scene + _GlowColor.rgb * glow;

                return half4(outCol, 1);
            }
            ENDHLSL
        }
    }
}
