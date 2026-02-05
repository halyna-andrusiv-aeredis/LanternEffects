// AAA/Lantern/BlurComposite
// Pass 0: BlurH  reads _SourceTex  -> outputs grayscale blur
// Pass 1: BlurV  reads _SourceTexV -> outputs grayscale blur (separate property to avoid RG/material binding issues)
// Pass 2: Composite ring aura reads _GlowTex (blurred) + _MaskTex (original mask)
// ring = max(blur - mask, 0) -> additive glow

Shader "AAA/Lantern/BlurComposite"
{
    Properties
    {
        _SourceTex  ("SourceTex (BlurH input)", 2D) = "white" {}
        _SourceTexV ("SourceTexV (BlurV input)", 2D) = "white" {}

        _GlowTex   ("GlowTex (Composite input)", 2D) = "white" {}
        _MaskTex   ("MaskTex (Composite mask)", 2D) = "black" {}

        _GlowColor ("GlowColor", Color) = (1, 0.85, 0.3, 1)
        _Intensity ("Intensity", Float) = 1
        _BlurRadius ("Blur Radius (pixels)", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        // ---------------------------
        // Pass 0: Blur Horizontal
        // ---------------------------
        Pass
        {
            Name "BlurH"
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBlurH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SourceTex);
            SAMPLER(sampler_SourceTex);
            float4 _SourceTex_TexelSize; // x=1/w, y=1/h

            float _BlurRadius;

            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };

            Varyings Vert(uint id : SV_VertexID)
            {
                Varyings o;
                o.pos = GetFullScreenTriangleVertexPosition(id);
                o.uv  = GetFullScreenTriangleTexCoord(id);
                return o;
            }

            half4 FragBlurH(Varyings i) : SV_Target
            {
                //float2 t = float2(_SourceTex_TexelSize.x, 0);
                float2 t = float2(_SourceTex_TexelSize.x * _BlurRadius, 0);

                half c0 = SAMPLE_TEXTURE2D(_SourceTex, sampler_SourceTex, i.uv - 2*t).r;
                half c1 = SAMPLE_TEXTURE2D(_SourceTex, sampler_SourceTex, i.uv - 1*t).r;
                half c2 = SAMPLE_TEXTURE2D(_SourceTex, sampler_SourceTex, i.uv).r;
                half c3 = SAMPLE_TEXTURE2D(_SourceTex, sampler_SourceTex, i.uv + 1*t).r;
                half c4 = SAMPLE_TEXTURE2D(_SourceTex, sampler_SourceTex, i.uv + 2*t).r;

                half blur = c0*0.05h + c1*0.25h + c2*0.40h + c3*0.25h + c4*0.05h;
                return half4(blur, blur, blur, 1);
            }
            ENDHLSL
        }

        // ---------------------------
        // Pass 1: Blur Vertical
        // Uses _SourceTexV to avoid binding issues.
        // ---------------------------
        Pass
        {
            Name "BlurV"
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBlurV
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SourceTexV);
            SAMPLER(sampler_SourceTexV);
            float4 _SourceTexV_TexelSize;
            float _BlurRadius;

            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };

            Varyings Vert(uint id : SV_VertexID)
            {
                Varyings o;
                o.pos = GetFullScreenTriangleVertexPosition(id);
                o.uv  = GetFullScreenTriangleTexCoord(id);
                return o;
            }

            half4 FragBlurV(Varyings i) : SV_Target
            {
                //float2 t = float2(0, _SourceTexV_TexelSize.y);
                float2 t = float2(0, _SourceTexV_TexelSize.y * _BlurRadius);

                half c0 = SAMPLE_TEXTURE2D(_SourceTexV, sampler_SourceTexV, i.uv - 2*t).r;
                half c1 = SAMPLE_TEXTURE2D(_SourceTexV, sampler_SourceTexV, i.uv - 1*t).r;
                half c2 = SAMPLE_TEXTURE2D(_SourceTexV, sampler_SourceTexV, i.uv).r;
                half c3 = SAMPLE_TEXTURE2D(_SourceTexV, sampler_SourceTexV, i.uv + 1*t).r;
                half c4 = SAMPLE_TEXTURE2D(_SourceTexV, sampler_SourceTexV, i.uv + 2*t).r;

                half blur = c0*0.05h + c1*0.25h + c2*0.40h + c3*0.25h + c4*0.05h;
                return half4(blur, blur, blur, 1);
            }
            ENDHLSL
        }

        // ---------------------------
        // Pass 2: Composite (Aura ring)
        // ring = max(blur - mask, 0)
        // ---------------------------
        Pass
        {
            Name "Composite"
            Blend One One  // additive to camera color

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragComposite
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_GlowTex);
            SAMPLER(sampler_GlowTex);

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            half4 _GlowColor;
            half  _Intensity;

            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };

            Varyings Vert(uint id : SV_VertexID)
            {
                Varyings o;
                o.pos = GetFullScreenTriangleVertexPosition(id);
                o.uv  = GetFullScreenTriangleTexCoord(id);
                return o;
            }

            half4 FragComposite(Varyings i) : SV_Target
            {
                half blurred = SAMPLE_TEXTURE2D(_GlowTex, sampler_GlowTex, i.uv).r;
                half mask    = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, i.uv).r;

                half ring = max(blurred - mask, 0);

                half3 col = _GlowColor.rgb * (ring * _Intensity);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
