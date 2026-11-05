// The pool: a dark instrument field with a fine world-space grid and very faint moving light.
Shader "LongMemory/Dish"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.03,0.05,0.09,1)
        _Shallow ("Grid", Color) = (0.12,0.2,0.3,1)
        _Caustic ("Caustic", Color) = (0.3,0.8,0.85,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Shallow, _Caustic;
            CBUFFER_END

            struct Varyings { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            Varyings vert(float3 pos : POSITION)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(pos);
                o.pos = TransformWorldToHClip(w);
                o.world = w.xy;
                return o;
            }

            float gridLine(float2 w, float spacing)
            {
                float2 g = abs(frac(w / spacing - 0.5) - 0.5) * spacing;
                float2 aa = fwidth(w) * 1.2;
                float2 l = 1.0 - smoothstep(0.0, aa, g);
                return max(l.x, l.y);
            }

            float causticLayer(float2 w, float t)
            {
                float2 q = w + sin(w.yx * 1.3 + t) * 0.7;
                float a = sin(q.x + t * 0.7) * sin(q.y - t * 0.6);
                return pow(1.0 - saturate(abs(a)), 9.0);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * 0.3;
                float3 col = _Deep.rgb;
                col += _Shallow.rgb * gridLine(i.world, 2.0) * 0.28;
                col += _Shallow.rgb * gridLine(i.world, 10.0) * 0.55;
                col += _Caustic.rgb * causticLayer(i.world * 0.3, t) * 0.018;
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
