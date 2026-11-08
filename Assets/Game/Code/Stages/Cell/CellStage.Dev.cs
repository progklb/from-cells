using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>The pool's debug controls: nutrients, growth, discovery, the tutorial, and spawning.</summary>
    public sealed partial class CellStage
    {
        /// <summary>Set while a debug control teaches parts, so they are logged rather than announced one card each.</summary>
        bool _devQuiet;
        readonly InfiniteStash<NutrientBag> _devInfinite = new InfiniteStash<NutrientBag>();

        public void BuildDevMenu(DevMenu menu)
        {
            menu.Header("The pool");
            menu.Readout(() => $"Size {_growth.Current.Numeral} {_growth.Fill,4:P0}  gen {Session.Lineage.Generation}  known {Session.Lineage.Known.Count}/{PartCatalog.All.Length}");
            menu.Readout(() => $"witnessed {(_witnessed ? "yes" : "no ")}  wild {_world.CountWild()}  food {_world.Foods.Count}");

            foreach (var n in NutrientBag.All)
            {
                var nutrient = n;
                menu.Stepper(Capitalised(NutrientBag.Name(nutrient)), () => Session.Nutrients[nutrient].ToString(), d =>
                {
                    var bag = Session.Nutrients;
                    bag[nutrient] = Mathf.Max(0, bag[nutrient] + d);
                    Session.Nutrients = bag;
                });
            }

            menu.Button("Grow a size", () => _growth.Add(_growth.Current.Need - _growth.Progress + 0.01f));
            menu.Button("+25% growth", () => _growth.Add(_growth.Current.Need * 0.25f));
            menu.Button("Reveal the shore", () => { while (!_growth.IsMature) _growth.Add(_growth.Current.Need); });
            menu.Button("Learn all parts", () =>
            {
                _devQuiet = true;
                foreach (var k in PartCatalog.All) Session.Lineage.Discover(k);
                _devQuiet = false;
            });
            menu.Button("Discover one part", () => _discovery.Husk());
            menu.Button("Hunter scene now", () => { if (!_witnessed && _scene == null) _witnessTimer = 0.01f; });
            menu.Button("Skip tutorial", DevSkipTutorial);
            menu.Button("Open editor", () => { if (_player != null && _lab == null) { _witnessed = true; OpenLab(); } });

            menu.Button("Spawn hunter", () => DevSpawn(Niche.Hunter));
            menu.Button("Spawn grazer", () => DevSpawn(Niche.Grazer));
            menu.Button("Spawn jelly", () => { if (_player != null) _world.Add(StingerJelly.Spawn(_world.Root, DevNear(10f), _world.Scale, Session.Planet.Tint)); });
            menu.Button("Spawn all foods", DevSpawnFoods);
            menu.Button("Clear nearby cells", DevClearNearby);
            menu.Button("Kill me", () => { DevSettings.God = false; if (_player != null) { _player.Grace = 0f; _player.Vigor = 0f; } });
        }

        public void DevSustain()
        {
            if (DevSettings.God && _player != null)
            {
                _player.Grace = Mathf.Max(_player.Grace, 0.2f);
                _player.Vigor = _player.MaxVigor;
            }
            _devInfinite.Sustain(DevSettings.Infinite, () => Session.Nutrients, b => Session.Nutrients = b, bag =>
            {
                foreach (var n in NutrientBag.All) bag[n] = Mathf.Max(bag[n], DevSettings.Plenty);
                return bag;
            });
        }

        /// <summary>Ends the tutorial: no more notes, the witness scene counts as seen, and the whole HUD shows.</summary>
        void DevSkipTutorial()
        {
            _guide.Clear();
            _witnessTimer = -1f;
            if (_scene != null) _scene.Skip();
            else if (!_witnessed) OnWitnessed();
            Ctx.Hud.SetRevealed(HudPart.All);
        }

        Vector2 DevNear(float distance) =>
            (_player != null ? _player.Position : _camera) + Random.insideUnitCircle.normalized * distance * _world.Scale;

        void DevSpawn(Niche niche)
        {
            var species = Session.Species.Pick(Session.Rng, s => s.Niche == niche);
            if (species != null) SpawnWild(DevNear(9f), species);
        }

        void DevSpawnFoods()
        {
            foreach (FoodKind kind in System.Enum.GetValues(typeof(FoodKind)))
                for (int i = 0; i < 5; i++) _world.SpawnFood(kind, DevNear(Random.Range(3f, 6f)), TierScale);
        }

        void DevClearNearby()
        {
            var doomed = new List<Organism>();
            foreach (var o in _world.Organisms)
                if (o != _player && Vector2.Distance(o.Position, _camera) < 25f * _world.Scale) doomed.Add(o);
            foreach (var o in doomed) o.Vigor = 0f;
        }

        static string Capitalised(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
