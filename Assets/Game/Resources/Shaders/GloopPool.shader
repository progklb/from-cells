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

            // Domain-warped sine lattice: lines appear where the product crosses zero. Seamless everywhere.
            float causticLayer(float2 w, float t)
            {
                float2 q = w + sin(w.yx * 1.3 + t) * 0.7;
                float a = sin(q.x + t * 0.7) * sin(q.y - t * 0.6);
                return pow(1.0 - saturate(abs(a)), 7.0);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * 0.55;
                float murk = 0.5 + 0.25 * sin(i.world.x * 0.07 + t) + 0.25 * sin(i.world.y * 0.09 - t * 0.7 + i.world.x * 0.03);
                float3 col = lerp(_Deep.rgb, _Shallow.rgb, murk);
                float c = causticLayer(i.world * 0.42, t) + causticLayer(i.world.yx * 0.27 + 7.0, -t * 0.8) * 0.7;
                col += _Caustic.rgb * c * 0.22;
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
