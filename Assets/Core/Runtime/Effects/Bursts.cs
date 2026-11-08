using UnityEngine;

namespace Core
{
    /// <summary>One shared particle system, used for every puff, splat and sparkle in a scene, drawn with a material of the caller's choosing.</summary>
    public sealed class Bursts : MonoBehaviour
    {
        ParticleSystem _ps;

        public static Bursts Create(Transform parent, Material material)
        {
            var go = new GameObject("Bursts");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Bursts>();
            b.Init(material);
            return b;
        }

        void Init(Material material)
        {
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2500;
            main.playOnAwake = false;
            main.loop = false;
            main.startSpeed = 0f;
            var em = _ps.emission;
            em.enabled = false;
            var shape = _ps.shape;
            shape.enabled = false;

            var size = _ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f)));

            var col = _ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var limit = _ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.dampen = 0.08f;
            limit.limit = 0f;

            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingFudge = -20f;
            _ps.Play();
        }

        public void Emit(Vector3 pos, int count, Color color, float speed = 3f, float size = 0.35f, float life = 0.6f, bool planar = true)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = planar ? (Vector3)Random.insideUnitCircle.normalized : Random.onUnitSphere;
                if (!planar) dir.y = Mathf.Abs(dir.y);
                p.position = pos;
                p.velocity = dir * speed * Random.Range(0.35f, 1f);
                p.startSize = size * Random.Range(0.6f, 1.3f);
                p.startLifetime = life * Random.Range(0.6f, 1.2f);
                p.startColor = color;
                _ps.Emit(p, 1);
            }
        }

        /// <summary>A rising, gentle puff; for hearts, smoke and steam.</summary>
        public void Rise(Vector3 pos, int count, Color color, Vector3 up, float size = 0.4f, float life = 1.2f)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                p.position = pos + Random.insideUnitSphere * size;
                p.velocity = up * Random.Range(0.5f, 1.3f) + Random.insideUnitSphere * 0.3f;
                p.startSize = size * Random.Range(0.6f, 1.3f);
                p.startLifetime = life * Random.Range(0.7f, 1.2f);
                p.startColor = color;
                _ps.Emit(p, 1);
            }
        }
    }
}
