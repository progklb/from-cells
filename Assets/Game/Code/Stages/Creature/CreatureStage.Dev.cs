using UnityEngine;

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
            menu.Button("Heal", () => { if (_player != null) _player.Vigor = _player.MaxVigor; });
            menu.Button("Kill me", () => { DevSettings.God = false; if (_player != null) { _player.Grace = 0f; _player.Vigor = 0f; } });
        }

        public void DevSustain()
        {
            if (DevSettings.God && _player != null)
            {
                _player.Grace = Mathf.Max(_player.Grace, 0.2f);
                _player.Vigor = _player.MaxVigor;
            }
            _devInfinite.Sustain(() => Session.Biomass, v => Session.Biomass = v, v => Mathf.Max(v, DevSettings.Plenty));
        }
    }
}
