// The nothing beyond the world's edge: dark ground with a fine grid, fading into fog.
Shader "LongMemory/VoidGrid"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _WorldFog;
            float _WorldFogStart, _WorldFogEnd;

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
                float2 w = i.world.xz;
                float2 g = abs(frac(w / 12.0 - 0.5) - 0.5) * 12.0;
                float2 l = 1.0 - smoothstep(0.0, fwidth(w) * 1.3, g);
                float distant = saturate(1.0 - max(fwidth(w).x, fwidth(w).y) * 0.9);
                float3 col = _WorldFog.rgb + float3(0.1, 0.18, 0.28) * max(l.x, l.y) * 0.45 * distant;
                float d = distance(i.world, _WorldSpaceCameraPos);
                float fade = saturate((d - _WorldFogStart) / max(1.0, _WorldFogEnd * 1.6 - _WorldFogStart));
                return float4(lerp(col, _WorldFog.rgb, fade), 1);
            }
            ENDHLSL
        }
    }
}
