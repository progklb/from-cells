using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>A browse bush. Stripped by feeding; regrows, slower when the planet's in a bad mood.</summary>
    public sealed class Browse : MonoBehaviour
    {
        static float Regrow => ShoreSettings.Instance.Regrow;
        Transform _fruit;
        float _timer;

        public bool Ripe => _timer <= 0f;
        public Vector3 Position => transform.position;

        public static Browse Spawn(Transform parent, Vector3 at)
        {
            var go = new GameObject("Browse");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var b = go.AddComponent<Browse>();
            var (leaf, leafPaint) = Sculpt.Make("Leaf", go.transform, Mesh3D.Ball(), Materials.Flat, Color.Lerp(Palette.Forest, Palette.Sage, 0.5f), castShadow: true);
            leaf.At(new Vector3(0f, 0.5f, 0f), new Vector3(0.95f, 0.65f, 0.95f));
            leafPaint.Sway(0.08f);
            var fruit = new GameObject("Fruit").transform;
            fruit.SetParent(go.transform, false);
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f;
                var (f, p) = Sculpt.Make("Berry", fruit, Mesh3D.Ball(), Materials.Flat, Palette.Rose, castShadow: true);
                f.At(new Vector3(Mathf.Cos(a) * 0.55f, 0.75f + (i % 2) * 0.22f, Mathf.Sin(a) * 0.55f), Vector3.one * 0.14f);
                p.Glow(Palette.Rose * 0.25f);
            }
            b._fruit = fruit;
            return b;
        }

        public void Strip()
        {
            _timer = Regrow;
            _fruit.gameObject.SetActive(false);
        }

        public void Tick(float dt, float regrowRate)
        {
            if (_timer <= 0f) return;
            _timer -= dt * regrowRate;
            if (_timer > 0f) return;
            _fruit.gameObject.SetActive(true);
            _fruit.localScale = Vector3.one;
            _fruit.gameObject.AddComponent<PopIn>();
        }
    }

    /// <summary>What's left after a kill.</summary>
    public sealed class Carrion : MonoBehaviour
    {
        static float Life => ShoreSettings.Instance.CarrionLife;
        float _age;
        public bool Spent => _age >= Life;
        public Vector3 Position => transform.position;

        public static Carrion Spawn(Transform parent, Vector3 at, float size)
        {
            var (go, _) = Sculpt.Make("Carrion", parent, Mesh3D.Box(), Materials.Flat, Palette.MeatFood, castShadow: true);
            go.transform.position = at + Vector3.up * 0.15f * size;
            go.transform.localScale = new Vector3(0.6f, 0.3f, 0.45f) * size;
            go.transform.rotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
            go.AddComponent<PopIn>();
            return go.AddComponent<Carrion>();
        }

        void Update() => _age += Time.deltaTime;
    }

    /// <summary>
    /// A fossil in the rock: one of your dead, the last of someone you wiped out, or an ancient form
    /// older than your line that still holds an adaptation you never found.
    /// </summary>
    public sealed class Fossil : MonoBehaviour
    {
        public string Epitaph { get; private set; }
        public Vector3 Position => transform.position;

        /// <summary>Ancient fossils teach the line a part it has not found yet.</summary>
        public bool Ancient { get; private set; }

        public static Fossil Spawn(Transform parent, Vector3 at, string epitaph, bool ancient = false)
        {
            var go = new GameObject("Fossil");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var f = go.AddComponent<Fossil>();
            f.Epitaph = epitaph;
            f.Ancient = ancient;
            // Ancient ones are marked in amber and stand taller, so they read as something to seek out.
            Color mark = ancient ? Palette.Amber : Palette.Violet;
            // Half-buried ribs around a spine, in pale stone, with a faint marker so it can be found.
            var (spine, _) = Sculpt.Make("Spine", go.transform, Mesh3D.Box(), Materials.Flat, Palette.PaleStone, castShadow: true);
            spine.At(new Vector3(0f, 0.08f, 0f), new Vector3(0.14f, 0.14f, 1.8f));
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-0.65f, 0.65f, i / 4f);
                for (int side = -1; side <= 1; side += 2)
                {
                    var (rib, _) = Sculpt.Make("Rib", go.transform, Mesh3D.Box(), Materials.Flat, Palette.PaleStone, castShadow: true);
                    rib.At(new Vector3(side * 0.28f, 0.2f, z), new Vector3(0.5f, 0.07f, 0.09f));
                    rib.transform.localRotation = Quaternion.Euler(0f, 0f, side * 28f);
                }
            }
            var (beacon, paint) = Sculpt.Make("Marker", go.transform, Mesh3D.Limb(), Materials.Flat, mark);
            beacon.At(new Vector3(0f, 0f, 0f), new Vector3(0.05f, ancient ? 5f : 3.2f, 0.05f));
            paint.Glow(mark * 1.4f);
            return f;
        }
    }

    /// <summary>Your line's home ground: a tall lit marker that's visible from most of the map.</summary>
    public sealed class Nest : MonoBehaviour
    {
        Paint _light;
        public Vector3 Position => transform.position;

        public static Nest Spawn(Transform parent, Vector3 at)
        {
            var go = new GameObject("Nest");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var n = go.AddComponent<Nest>();
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                var (stone, _) = Sculpt.Make("Stone", go.transform, Mesh3D.Box(), Materials.Flat, Palette.Stone, castShadow: true);
                stone.At(new Vector3(Mathf.Cos(a) * 2.6f, 0.45f, Mathf.Sin(a) * 2.6f), new Vector3(0.9f, 0.9f + (i % 2) * 0.5f, 0.7f));
                stone.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            var (mast, paint) = Sculpt.Make("Mast", go.transform, Mesh3D.Limb(), Materials.Flat, Palette.Accent);
            mast.At(Vector3.zero, new Vector3(0.1f, 14f, 0.1f));
            paint.Glow(Palette.Accent);
            n._light = paint;
            return n;
        }

        void Update() => _light.Glow(Palette.Accent * (0.7f + 0.5f * Mathf.Sin(Time.time * 1.6f)));
    }
}
