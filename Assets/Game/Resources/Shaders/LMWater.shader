// Still, slightly transparent water with faint moving glints.
Shader "LongMemory/Water"
{
    Properties
    {
        _Color ("Color", Color) = (0.3,0.55,0.72,0.82)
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
            float4 _WorldFog;
            float _WorldFogStart, _WorldFogEnd, _WorldSnow;

            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            Varyings vert(float3 pos : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.pos = TransformWorldToHClip(o.world);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float a = sin(i.world.x * 0.9 + t * 0.5 + sin(i.world.z * 0.6 + t * 0.3) * 2.0);
                float b = sin(i.world.z * 1.1 - t * 0.4 + sin(i.world.x * 0.5 - t * 0.2) * 2.0);
                float3 col = _Color.rgb + smoothstep(0.9, 0.98, a * b) * 0.12;
                col = lerp(col, float3(0.8, 0.86, 0.92), _WorldSnow * 0.8);
                float d = distance(i.world, _WorldSpaceCameraPos);
                col = lerp(col, _WorldFog.rgb, saturate((d - _WorldFogStart) / max(1.0, _WorldFogEnd - _WorldFogStart)));
                return float4(col, _Color.a);
            }
            ENDHLSL
        }
    }
}
