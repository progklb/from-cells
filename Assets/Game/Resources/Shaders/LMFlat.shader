// Matte flat shading for all 3D. Facet normals come from screen derivatives, so any mesh (even a
// deforming one) reads as cut facets. Global climate uniforms frost and parch everything at once, and in
// the tide the sunbeams light whatever stands in them (see LMSunbeams.hlsl).
Shader "LongMemory/Flat"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        [HDR] _Glow ("Glow", Color) = (0,0,0,0)
        _SwayAmp ("Sway Amp", Float) = 0
        _Phase ("Phase", Float) = 0
        _Flash ("Hit Flash", Float) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "LMSunbeams.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _Tint, _Glow;
        float _SwayAmp, _Phase, _Flash;
    CBUFFER_END

    // Set once per frame by ClimateVisuals.
    float4 _WorldSky, _WorldGround, _WorldFog;
    float _WorldSnow, _WorldScorch, _WorldFogStart, _WorldFogEnd, _WorldWind;
    // 1 while the tide is on screen: frost settles only above sea level (y = 0). 0 everywhere else.
    float _TideSea;
    // The width of the tide's view in metres, so the caustics keep their size on screen as the body grows.
    float _IsoView;

    float3 Sway(float3 world, float3 objectPos)
    {
        // Wind grows with height above the pivot, so canopies move and roots don't.
        float h = saturate(objectPos.y);
        float t = _Time.y;
        float s = sin(t * 1.3 + world.x * 0.5 + _Phase) + 0.5 * sin(t * 2.3 + world.z * 0.7 + _Phase);
        world.xz += s * _SwayAmp * _WorldWind * h;
        return world;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Flat"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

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
                // Facet normal; the interpolated normal only decides which way it faces.
                float3 n = normalize(cross(ddy(i.world), ddx(i.world)));
                if (dot(n, i.normal) < 0.0) n = -n;

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 albedo = i.color.rgb * _Tint.rgb;

                float3 parched = albedo * float3(1.0, 0.74, 0.5) + float3(0.07, 0.03, 0.0);
                albedo = lerp(albedo, parched, _WorldScorch * 0.85);
                float dry = lerp(1.0, smoothstep(-0.05, 0.25, i.world.y), _TideSea);
                albedo = lerp(albedo, float3(0.6, 0.65, 0.72), _WorldSnow * smoothstep(0.5, 0.72, n.y) * dry);

                float ndl = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                float3 ambient = lerp(_WorldGround.rgb, _WorldSky.rgb, n.y * 0.5 + 0.5);
                float3 lit = albedo * (ambient + sun.color * ndl);

                // Sunbeams light whatever stands under the water in them, the top faces most.
                if (_SunbeamCount > 0.0)
                {
                    float beam = SunbeamAt(i.world.xz) * smoothstep(0.15, -0.1, i.world.y) * _TideSea;
                    if (beam > 0.0)
                    {
                        float facing = saturate(n.y * 0.7 + 0.3);
                        float caustic = SunbeamCaustic(i.world.xz, _IsoView) * _SunbeamCaustics * facing;
                        lit += albedo * _SunbeamLight.rgb * beam * (facing + caustic);
                    }
                }

                lit += _Glow.rgb;
                lit = lerp(lit, float3(1, 1, 1), saturate(_Flash));

                float d = distance(i.world, _WorldSpaceCameraPos);
                float fog = saturate((d - _WorldFogStart) / max(1.0, _WorldFogEnd - _WorldFogStart));
                return float4(lerp(lit, _WorldFog.rgb, fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;

            float4 vert(float3 pos : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float3 w = Sway(TransformObjectToWorld(pos), pos);
                float4 clip = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(normal), _LightDirection));
            #if UNITY_REVERSED_Z
                clip.z = min(clip.z, clip.w * UNITY_NEAR_CLIP_VALUE);
            #else
                clip.z = max(clip.z, clip.w * UNITY_NEAR_CLIP_VALUE);
            #endif
                return clip;
            }
            float4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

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
