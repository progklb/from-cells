// Unlit vertex-coloured light and shade: sunbeams, the ground's glow, gull shadows and the journey's trail.
// Additive by default; set _Dst to 10 (one minus source alpha) for darkening shapes such as shadows.
Shader "LongMemory/Glow"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination Blend", Float) = 1
        _Pulse ("Pulse", Float) = 0
        _Phase ("Phase", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+5" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend [_Src] [_Dst]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Pulse, _Phase;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos);
                o.color = v.color;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float4 c = i.color * _Tint;
                c.a *= 1.0 + _Pulse * sin(_Time.y * 2.2 + _Phase);
                return c;
            }
            ENDHLSL
        }
    }
}
