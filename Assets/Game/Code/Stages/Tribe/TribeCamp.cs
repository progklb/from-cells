using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    public enum CampState { Active, Allied, Conquered }

    /// <summary>A settlement: huts, a fire, and a mast showing how it feels about you.</summary>
    public sealed class TribeCamp : MonoBehaviour
    {
        public static float WarmRadius => FireSettings.Instance.WarmRadius;
        public static float MaxIntegrity => FireSettings.Instance.MaxIntegrity;

        public readonly List<TribeUnit> Units = new List<TribeUnit>();
        public Species Species { get; private set; }
        public Vector3 Position => transform.position;
        public float Integrity;
        public CampState State = CampState.Active;
        public float RaidTimer;
        public float GiftTimer;

        Paint _fire, _mast;
        Transform _flame;

        public bool IsPlayer => Species == null;

        public static TribeCamp Spawn(Transform parent, Species species, Vector3 at, Color hutColor)
        {
            var go = new GameObject(species == null ? "PlayerCamp" : species.Name + "Camp");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var c = go.AddComponent<TribeCamp>();
            c.Integrity = MaxIntegrity;
            c.Species = species;
            c.Build(hutColor);
            return c;
        }

        void Build(Color hutColor)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + 0.4f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 5f, 0f, Mathf.Sin(a) * 5f);
                float s = i % 2 == 0 ? 1f : 0.8f;
                var (wall, _) = Sculpt.Make("Hut", transform, Mesh3D.Box(), Materials.Flat, Color.Lerp(hutColor, Palette.Sand, 0.3f), castShadow: true);
                wall.At(p + Vector3.up * 0.9f * s, new Vector3(2.8f, 1.8f, 2.4f) * s);
                wall.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                var (roof, _) = Sculpt.Make("Roof", transform, Mesh3D.Cone(), Materials.Flat, Palette.Terracotta, castShadow: true);
                roof.At(p + Vector3.up * 1.8f * s, new Vector3(4.4f, 1.6f, 4f) * s);
            }
            var (ring, _) = Sculpt.Make("Hearth", transform, Mesh3D.Box(), Materials.Flat, Palette.Stone, castShadow: true);
            ring.At(new Vector3(0f, 0.1f, 0f), new Vector3(1.6f, 0.2f, 1.6f));
            var (flame, firePaint) = Sculpt.Make("Fire", transform, Mesh3D.Cone(), Materials.Flat, Palette.Amber);
            flame.At(new Vector3(0f, 0.2f, 0f), new Vector3(1f, 1.5f, 1f));
            _flame = flame.transform;
            _fire = firePaint;
            var (mast, mastPaint) = Sculpt.Make("Mast", transform, Mesh3D.Limb(), Materials.Flat, Palette.Accent);
            mast.At(new Vector3(1.5f, 0f, 1.5f), new Vector3(0.12f, 12f, 0.12f));
            _mast = mastPaint;
        }

        void Update()
        {
            float flicker = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 7f, transform.position.x);
            _flame.localScale = new Vector3(1f, 1.5f * flicker, 1f);
            _fire.Glow(Palette.Amber * (0.9f + flicker));
            Color mast = IsPlayer ? Palette.Accent
                : State == CampState.Conquered ? Palette.Dim
                : State == CampState.Allied ? Palette.Mint
                : Palette.ForAttitude(Species.Attitude);
            _mast.Tint(mast).Glow(mast * 0.9f);
        }

        /// <summary>The camp's stones stay standing, but the fire goes out.</summary>
        public void Extinguish() => _flame.gameObject.SetActive(false);
    }
}
