// Soft toon lighting for all 3D life. Global climate uniforms paint snow and scorch on everything.
Shader "Gloop/Toon"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Color) = (0,0,0,0)
        _OutlineWidth ("Outline Width", Float) = 0.025
        _OutlineColor ("Outline Color", Color) = (0.08,0.06,0.12,1)
        _SwayAmp ("Sway Amp", Float) = 0
        _Phase ("Phase", Float) = 0
        _Flash ("Hit Flash", Float) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _Tint, _Glow, _OutlineColor;
        float _OutlineWidth, _SwayAmp, _Phase, _Flash;
    CBUFFER_END

    // Set once per frame by ClimateVisuals.
    float4 _GloopSky, _GloopGround, _GloopFog;
    float _GloopSnow, _GloopScorch, _GloopFogStart, _GloopFogEnd, _GloopWind;

    float3 Sway(float3 world, float3 objectPos)
    {
        // Wind grows with height above the object's pivot, so grass bends and roots don't.
        float h = saturate(objectPos.y);
        float t = _Time.y;
        float s = sin(t * 1.7 + world.x * 0.5 + _Phase) + 0.5 * sin(t * 3.1 + world.z * 0.7 + _Phase);
        world.xz += s * _SwayAmp * _GloopWind * h;
        return world;
    }

    float FogFactor(float3 world)
    {
        float d = distance(world, _WorldSpaceCameraPos);
        return saturate((d - _GloopFogStart) / max(1.0, _GloopFogEnd - _GloopFogStart));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Toon"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float3 pos : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; float4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = Sway(TransformObjectToWorld(v.pos), v.pos);
                o.world = w;
                o.pos = TransformWorldToHClip(w);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                Light sun = GetMainLight();

                float3 albedo = i.color.rgb * _Tint.rgb;

                // The planet's mood is painted on everything that faces the sky.
                float up = saturate(n.y);
                float snowMask = smoothstep(0.35, 0.75, up + 0.15 * sin(i.world.x * 2.3) * sin(i.world.z * 2.7));
                float3 parched = albedo * float3(1.05, 0.72, 0.42) + float3(0.1, 0.04, 0.0);
                albedo = lerp(albedo, parched, _GloopScorch * 0.8);
                albedo = lerp(albedo, float3(0.92, 0.97, 1.0), _GloopSnow * snowMask);

                // Two-step toon ramp, softened so it feels gummy rather than cel-hard.
                float ndl = dot(n, sun.direction) * 0.5 + 0.5;
                float ramp = smoothstep(0.42, 0.5, ndl) * 0.55 + smoothstep(0.68, 0.76, ndl) * 0.45;
                float3 ambient = lerp(_GloopGround.rgb, _GloopSky.rgb, n.y * 0.5 + 0.5);
                float3 lit = albedo * (ambient + sun.color * ramp * 0.85);

                // Candy rim plus a little specular blob.
                float rim = pow(saturate(1.0 - dot(n, view)), 3.0);
                lit += _GloopSky.rgb * rim * 0.35;
                float3 h = normalize(sun.direction + view);
                lit += smoothstep(0.965, 0.985, dot(n, h)) * 0.35 * sun.color;

                lit += _Glow.rgb;
                lit = lerp(lit, float3(1, 1, 1), saturate(_Flash));
                lit = lerp(lit, _GloopFog.rgb, FogFactor(i.world));
                return float4(lit, 1);
            }
            ENDHLSL
        }

        // Inverted-hull outline. Disabled per-material for terrain.
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float3 pos : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = Sway(TransformObjectToWorld(v.pos), v.pos);
                float3 n = TransformObjectToWorldNormal(v.normal);
                float dist = distance(w, _WorldSpaceCameraPos);
                w += n * _OutlineWidth * clamp(dist * 0.08, 0.5, 2.5);
                o.world = w;
                o.pos = TransformWorldToHClip(w);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                return float4(lerp(_OutlineColor.rgb, _GloopFog.rgb, FogFactor(i.world)), 1);
            }
            ENDHLSL
        }

        // Depth so URP depth-prepass features don't drop us.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float3 pos : POSITION) : SV_POSITION { return TransformWorldToHClip(Sway(TransformObjectToWorld(pos), pos)); }
            float4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
