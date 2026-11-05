// 2D soft-body shader: vertex colours, membrane wobble, and a travelling wave for tails.
Shader "Gloop/Blob"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Color) = (0,0,0,0)
        _WobbleAmp ("Wobble Amp", Float) = 0.03
        _WobbleFreq ("Wobble Freq", Float) = 3
        _WobbleSpeed ("Wobble Speed", Float) = 2.5
        _WaveAmp ("Wave Amp", Float) = 0
        _WaveFreq ("Wave Freq", Float) = 5
        _WaveSpeed ("Wave Speed", Float) = 9
        _Phase ("Phase", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _Glow;
                float _WobbleAmp, _WobbleFreq, _WobbleSpeed, _WaveAmp, _WaveFreq, _WaveSpeed, _Phase;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float t = _Time.y;
                float3 p = v.pos;
                // uv.x is a per-vertex softness weight, so centres stay put while rims jiggle.
                float2 dir = normalize(p.xy + 1e-4);
                float w = sin(p.x * _WobbleFreq + t * _WobbleSpeed + _Phase) + cos(p.y * _WobbleFreq * 1.3 - t * _WobbleSpeed * 0.8 + _Phase * 1.7);
                p.xy += dir * w * _WobbleAmp * v.uv.x;
                // Tail wave: grows towards the tip (+x), like a whip.
                p.y += sin(p.x * _WaveFreq - t * _WaveSpeed + _Phase) * _WaveAmp * saturate(p.x);
                o.pos = TransformObjectToHClip(p);
                o.color = v.color;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float4 c = i.color * _Tint;
                c.rgb += _Glow.rgb;
                return c;
            }
            ENDHLSL
        }
    }
}
