using UnityEngine;

namespace Gloop
{
    /// <summary>Lazily-created shared materials. Per-instance variation goes through <see cref="Paint"/>.</summary>
    public static class Materials
    {
        static Material _blob, _toon, _toonNoOutline, _particle;

        public static Material Blob => _blob ? _blob : _blob = new Material(Find("Gloop/Blob"));
        public static Material Toon => _toon ? _toon : _toon = new Material(Find("Gloop/Toon"));
        public static Material Particle => _particle ? _particle : _particle = new Material(Find("Gloop/SoftParticle"));

        /// <summary>Toon lighting without the outline pass; for terrain and very small props.</summary>
        public static Material ToonNoOutline
        {
            get
            {
                if (_toonNoOutline) return _toonNoOutline;
                _toonNoOutline = new Material(Find("Gloop/Toon"));
                _toonNoOutline.SetShaderPassEnabled("SRPDefaultUnlit", false);
                return _toonNoOutline;
            }
        }

        public static Material New(string shader) => new Material(Find(shader));

        static Shader Find(string name)
        {
            var s = Shader.Find(name);
            if (s == null) Debug.LogError($"Shader not found: {name}");
            return s;
        }
    }

    /// <summary>Thin wrapper around a MaterialPropertyBlock, so one mesh renderer can have its own colours.</summary>
    public sealed class Paint
    {
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly int GlowId = Shader.PropertyToID("_Glow");
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int PhaseId = Shader.PropertyToID("_Phase");
        static readonly int WobbleAmpId = Shader.PropertyToID("_WobbleAmp");
        static readonly int WaveAmpId = Shader.PropertyToID("_WaveAmp");
        static readonly int SwayAmpId = Shader.PropertyToID("_SwayAmp");

        readonly Renderer _renderer;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public Paint(Renderer renderer, Color tint)
        {
            _renderer = renderer;
            _block.SetColor(TintId, tint);
            _block.SetFloat(PhaseId, Random.value * 100f);
            Apply();
        }

        public Paint Tint(Color c) { _block.SetColor(TintId, c); return Apply(); }
        public Paint Glow(Color c) { _block.SetColor(GlowId, c); return Apply(); }
        public Paint Flash(float amount) { _block.SetFloat(FlashId, amount); return Apply(); }
        public Paint Wobble(float amp) { _block.SetFloat(WobbleAmpId, amp); return Apply(); }
        public Paint Wave(float amp) { _block.SetFloat(WaveAmpId, amp); return Apply(); }
        public Paint Sway(float amp) { _block.SetFloat(SwayAmpId, amp); return Apply(); }

        Paint Apply()
        {
            _renderer.SetPropertyBlock(_block);
            return this;
        }
    }

    /// <summary>Convenience for spawning mesh-only GameObjects, which is nearly every visual in the game.</summary>
    public static class Sculpt
    {
        public static (GameObject go, Paint paint) Make(string name, Transform parent, Mesh mesh, Material material, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return (go, new Paint(r, tint));
        }

        public static Transform At(this GameObject go, Vector3 localPos, Vector3 localScale)
        {
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            return go.transform;
        }
    }
}
