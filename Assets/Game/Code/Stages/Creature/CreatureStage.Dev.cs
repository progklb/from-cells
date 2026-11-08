using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>The shore's debug controls: biomass, awakening, and the player's life.</summary>
    public sealed partial class CreatureStage
    {
        readonly InfiniteStash<int> _devInfinite = new InfiniteStash<int>();

        public void BuildDevMenu(DevMenu menu)
        {
            menu.Header("The shore");
            menu.Readout(() => $"awakening {_earned}/{AwakeningGoal}  gen {Session.Lineage.Generation}  creatures {_world.Creatures.Count}");
            menu.Stepper("Biomass", () => Session.Biomass.ToString(), d => Session.Biomass = Mathf.Max(0, Session.Biomass + d), -50, -10, 10, 50);
            menu.Button("Fill awakening", () => OnBiomassEarned(Mathf.Max(1, AwakeningGoal - _earned), false));
            menu.Button("Learn all genes", Session.Lineage.LearnEverything);
            menu.Button("Go to an ancient fossil", DevToAncientFossil);
            menu.Button("Heal", () => { if (_player != null) _player.Vigor = _player.MaxVigor; });
            menu.Button("Kill me", () => { DevSettings.God = false; if (_player != null) { _player.Grace = 0f; _player.Vigor = 0f; } });
        }

        /// <summary>Sets the player down a few steps short of the nearest ancient fossil.</summary>
        void DevToAncientFossil()
        {
            if (_player == null) return;
            Fossil nearest = null;
            foreach (var f in _world.Fossils)
                if (f.Ancient && (nearest == null || (f.Position - _player.Position).sqrMagnitude < (nearest.Position - _player.Position).sqrMagnitude))
                    nearest = f;
            if (nearest == null) return;
            var at = nearest.Position + Vector3.back * 6f;
            _player.Teleport(new Vector3(at.x, _field.Height(at.x, at.z), at.z));
        }

        public void DevSustain()
        {
            if (DevSettings.God && _player != null)
            {
                _player.Grace = Mathf.Max(_player.Grace, 0.2f);
                _player.Vigor = _player.MaxVigor;
            }
            _devInfinite.Sustain(DevSettings.Infinite, () => Session.Biomass, v => Session.Biomass = v, v => Mathf.Max(v, DevSettings.Plenty));
        }
    }
}
