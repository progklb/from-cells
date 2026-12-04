using UnityEngine;

namespace LongMemory
{
    /// <summary>Lazily-created shared materials. Per-instance variation goes through <see cref="Paint"/>.</summary>
    public static class Materials
    {
        static Material _cell, _flat, _shard, _glow, _shade, _creature;

        public static Material Cell => _cell ? _cell : _cell = new Material(Find("LongMemory/Cell"));
        public static Material Flat => _flat ? _flat : _flat = new Material(Find("LongMemory/Flat"));
        public static Material Shard => _shard ? _shard : _shard = new Material(Find("LongMemory/Shard"));

        /// <summary>The flat material drawn after the water, so living things under the surface keep their colour.</summary>
        public static Material Creature => _creature ? _creature : _creature = new Material(Find("LongMemory/Flat")) { renderQueue = 2100 };

        /// <summary>Unlit, additive light: sunbeams, beacons, the trail.</summary>
        public static Material Glow => _glow ? _glow : _glow = new Material(Find("LongMemory/Glow"));

        /// <summary>Unlit and alpha-blended: shadows and dark washes.</summary>
        public static Material Shade
        {
            get
            {
                if (_shade) return _shade;
                _shade = new Material(Find("LongMemory/Glow"));
                _shade.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                return _shade;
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
        public static (GameObject go, Paint paint) Make(string name, Transform parent, Mesh mesh, Material material, Color tint, bool castShadow = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = castShadow;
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
