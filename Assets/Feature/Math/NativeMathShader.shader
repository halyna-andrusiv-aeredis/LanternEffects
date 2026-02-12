Shader "Custom/ParticleBillboard"
{
    Properties
    {
        _Size ("Particle Size", Float) = 0.05
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        Blend One One
        ZWrite Off
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Particle {
                float3 pos;
                float3 vel;
                float life;
                float speedMult;
            };

            StructuredBuffer<Particle> _Particles;
            float _Size;

            struct v2f {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
            };
            
            v2f vert (uint id : SV_VertexID)
            {
                v2f o;
                float3 worldPos = _Particles[id].pos;
                o.pos = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
                o.color = float4(1.0, 0.8, 0.4, _Particles[id].life);
                return o;
            }
            
            [maxvertexcount(4)]
            void geom(point v2f input[1], inout TriangleStream<v2f> outStream)
            {
                float life = input[0].color.a;
                if (life <= 0) return;
                
                float4 center = input[0].pos;
                
                if (center.z < -center.w) return;

                float2 aspect = float2(_ScreenParams.y / _ScreenParams.x, 1.0);
                float size = _Size * saturate(life * 2.0); 

                v2f o;
                o.color = input[0].color;
                
                float2 offsets[4] = {
                    float2(-1, -1), float2(1, -1), float2(-1, 1), float2(1, 1)
                };

                for (int i = 0; i < 4; i++) {
                    float2 offset = offsets[i] * size * aspect;
                    o.pos = center + float4(offset, 0, 0);
                    outStream.Append(o);
                }
                outStream.RestartStrip();
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return i.color * i.color.a * 1.5;
            }
            ENDCG
        }
    }
}