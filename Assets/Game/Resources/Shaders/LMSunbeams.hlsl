// Sunlight reaching the floor of the tide, shared by the flat shader (which lights what stands in it) and the
// water (which clears and glows over it). TideWorld sends the beams nearest the view each frame; every other
// chapter leaves _SunbeamCount at 0, so the light is off.
#ifndef LM_SUNBEAMS_INCLUDED
#define LM_SUNBEAMS_INCLUDED

#define LM_MAX_SUNBEAMS 16

// xy: centre on the ground plane (world x, z). z: radius in metres. w: phase for the slow shimmer.
float4 _Sunbeams[LM_MAX_SUNBEAMS];
float _SunbeamCount;
// The light's colour, already multiplied by its brightness.
float4 _SunbeamLight;
float _SunbeamClearing, _SunbeamCaustics;

// 0 outside every beam, rising to 1 across the middle of one. The edge is soft and the core is solid.
float SunbeamAt(float2 xz)
{
    float b = 0.0;
    int count = (int)_SunbeamCount;
    [loop] for (int k = 0; k < LM_MAX_SUNBEAMS; k++)
    {
        if (k >= count) break;
        float4 s = _Sunbeams[k];
        float d = length(xz - s.xy) / s.z;
        float shimmer = 0.9 + 0.1 * sin(_Time.y * 0.7 + s.w);
        b = max(b, smoothstep(1.0, 0.4, d) * shimmer);
    }
    return b;
}

// A slow net of bright lines, the light focused by the ripples above. Sized to the view, like the ripples.
float SunbeamCaustic(float2 xz, float view)
{
    float2 p = xz * (6.0 / max(view, 0.05));
    float t = _Time.y;
    float a = sin(p.x * 1.7 + sin(p.y * 1.3 + t * 0.9) * 1.6 + t * 0.6);
    float c = sin(p.y * 1.9 + sin(p.x * 1.1 - t * 0.7) * 1.6 - t * 0.5);
    float edge = saturate(1.0 - abs(a + c) * 0.5);
    return edge * edge * edge * edge * edge * edge;
}

#endif
