Shader"AAA/Kawase/LanternMaskKawaseMagic"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        ZWrite Off
        Blend One Zero

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float4 _Color;

        struct Attributes { float4 positionOS : POSITION; };
        struct Varyings { float4 positionHCS : SV_POSITION; };

        Varyings vert (Attributes v)
        {
            Varyings o;
            o.positionHCS = TransformObjectToHClip(v.positionOS.xyz);
            return o;
        }

        float4 frag (Varyings i) : SV_Target { return _Color; }
        ENDHLSL

        Pass
        {
            Name "Mask_SeeThrough"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Always

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        Pass
        {
            Name "Mask_Occluded"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }
}
