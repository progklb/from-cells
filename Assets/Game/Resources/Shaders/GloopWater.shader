// Stylised shallow water for the land stages. Wobbly surface, foam bands, transparent edge.
Shader "Gloop/Water"
{
    Properties
    {
        _Color ("Color", Color) = (0.15,0.55,0.65,0.8)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END
            float4 _GloopFog;
            float _GloopFogStart, _GloopFogEnd, _GloopSnow;

            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            Varyings vert(float3 pos : POSITION)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(pos);
                w.y += sin(_Time.y * 1.3 + w.x * 0.35 + w.z * 0.2) * 0.08;
                o.world = w;
                o.pos = TransformWorldToHClip(w);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float a = sin(i.world.x * 0.9 + t * 0.7 + sin(i.world.z * 0.6 + t * 0.4) * 2.0);
                float b = sin(i.world.z * 1.1 - t * 0.5 + sin(i.world.x * 0.5 - t * 0.3) * 2.0);
                float glint = smoothstep(0.86, 0.98, a * b);
                float3 col = _Color.rgb + glint * 0.35;
                col = lerp(col, float3(0.85, 0.93, 1.0), _GloopSnow * 0.75);
                float d = distance(i.world, _WorldSpaceCameraPos);
                col = lerp(col, _GloopFog.rgb, saturate((d - _GloopFogStart) / max(1.0, _GloopFogEnd - _GloopFogStart)));
                return float4(col, _Color.a);
            }
            ENDHLSL
        }
    }
}
