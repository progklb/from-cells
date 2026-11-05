// The primordial soup: animated caustics and drifting murk, mapped in world space.
Shader "Gloop/Pool"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.04,0.16,0.22,1)
        _Shallow ("Shallow", Color) = (0.08,0.36,0.38,1)
        _Caustic ("Caustic", Color) = (0.4,0.95,0.85,1)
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

            struct Attributes { float3 pos : POSITION; };
            struct Varyings { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(w);
                o.world = w.xy;
                return o;
            }

            // Classic iterated-sine caustic: cheap, organic, and needs no textures.
            float caustic(float2 uv, float t)
            {
                float2 p = uv;
                float c = 1.0;
                float2 i = p;
                const float inten = 0.012;
                for (int n = 0; n < 4; n++)
                {
                    float tt = t * (1.0 - 3.5 / (n + 1.0));
                    i = p + float2(cos(tt - i.x) + sin(tt + i.y), sin(tt - i.y) + cos(tt + i.x));
                    c += 1.0 / length(float2(p.x / (sin(i.x + tt) / inten), p.y / (cos(i.y + tt) / inten)));
                }
                c = c / 4.0;
                c = 1.17 - pow(c, 1.4);
                return pow(abs(c), 8.0);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * 0.45;
                float2 uv = fmod(i.world * 0.14, 6.2831853) - 6.2831853;
                float murk = 0.5 + 0.25 * sin(i.world.x * 0.07 + t) + 0.25 * sin(i.world.y * 0.09 - t * 0.7 + i.world.x * 0.03);
                float3 col = lerp(_Deep.rgb, _Shallow.rgb, murk);
                col += _Caustic.rgb * saturate(caustic(uv, t)) * 0.28;
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
