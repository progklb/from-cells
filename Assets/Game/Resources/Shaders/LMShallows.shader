// The surface of the tide over the whole journey. Vertex red carries depth in units of 40 metres.
// Depth is judged against the view (_IsoView, set each frame): the same pool is deep and dark to a cell
// and a clear shallow to a crawler, so the water seems to fall away as the body grows.
// Ripples are sized to the view too, so the water reads as water at every scale.
Shader "LongMemory/Shallows"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.32,0.6,0.62,0.18)
        _Deep ("Deep", Color) = (0.05,0.12,0.22,0.55)
        _Foam ("Foam", Color) = (0.85,0.9,0.88,0.5)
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
                float4 _Shallow, _Deep, _Foam;
            CBUFFER_END
            float4 _WorldFog, _WorldSky;
            float _WorldFogStart, _WorldFogEnd, _IsoView;

            struct Attributes { float3 pos : POSITION; float4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float depth : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.world);
                o.depth = v.color.r;
                return o;
            }

            float Glint(float2 p, float t)
            {
                float a = sin(p.x * 0.9 + t * 0.5 + sin(p.y * 0.6 + t * 0.3) * 2.0);
                float b = sin(p.y * 1.1 - t * 0.4 + sin(p.x * 0.5 - t * 0.2) * 2.0);
                return smoothstep(0.86, 0.98, a * b);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float scale = 7.0 / max(_IsoView, 0.05);
                float2 p = i.world.xz * scale;
                float glint = Glint(p, t) + Glint(p * 0.37 + 11.0, t * 0.7) * 0.6;
                float metres = i.depth * 40.0;
                float d = saturate(metres / max(0.3, _IsoView * 0.45));
                float4 col = lerp(_Shallow, _Deep, smoothstep(0.0, 1.0, d));
                float foam = smoothstep(_IsoView * 0.012, 0.0, metres) * (0.6 + 0.4 * sin(t * 1.3 + (i.world.x + i.world.z) * scale * 0.8));
                // Shallow water gives back a little of the sky; deep water swallows it.
                col.rgb = lerp(col.rgb, _WorldSky.rgb, 0.22 * (1.0 - d));
                col.rgb += glint * 0.05 * (1.0 - d * 0.5);
                col = lerp(col, _Foam, foam * _Foam.a);
                float dist = distance(i.world, _WorldSpaceCameraPos);
                col.rgb = lerp(col.rgb, _WorldFog.rgb, saturate((dist - _WorldFogStart) / max(1.0, _WorldFogEnd - _WorldFogStart)));
                return col;
            }
            ENDHLSL
        }
    }
}
