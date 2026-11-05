// Painted sky dome: vertical gradient plus a fat wobbly sun.
Shader "Gloop/Sky"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _GloopSky, _GloopFog;

            struct Varyings { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(float3 pos : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos);
                o.dir = pos;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 c = lerp(_GloopFog.rgb, _GloopSky.rgb * 1.1, smoothstep(-0.02, 0.45, d.y));
                float3 sunDir = GetMainLight().direction;
                float s = dot(d, sunDir);
                c += smoothstep(0.985, 0.992, s) * float3(1.0, 0.95, 0.7) * 1.5;
                c += pow(saturate(s), 24.0) * float3(1.0, 0.8, 0.5) * 0.25;
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
