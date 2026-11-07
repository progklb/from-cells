// The pool: a dark instrument field with a fine world-space grid and very faint moving light.
// _Depth darkens the light and thins the grid as the player grows into deeper water.
Shader "LongMemory/Dish"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.03,0.05,0.09,1)
        _Shallow ("Grid", Color) = (0.12,0.2,0.3,1)
        _Caustic ("Caustic", Color) = (0.3,0.8,0.85,1)
        _Depth ("Depth", Range(0,1)) = 0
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
                float _Depth;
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
                // Fade a grid out before its lines crowd together into noise.
                float density = saturate(spacing / (fwidth(w.x) * 14.0) - 0.4);
                return max(l.x, l.y) * density;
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
                col += _Shallow.rgb * gridLine(i.world, 50.0) * 0.4;
                // Rippling light near the surface, nearly gone in the deep.
                float caustic = causticLayer(i.world * 0.3, t) + causticLayer(i.world * 0.11 + 7.0, t * 0.8) * 0.6;
                col += _Caustic.rgb * caustic * lerp(0.022, 0.004, _Depth);
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
