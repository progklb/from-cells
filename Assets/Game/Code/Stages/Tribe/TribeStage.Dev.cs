using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>The fire's debug controls: food, kin, and settling rival camps.</summary>
    public sealed partial class TribeStage
    {
        readonly InfiniteStash<int> _devInfinite = new InfiniteStash<int>();

        public void BuildDevMenu(DevMenu menu)
        {
            menu.Header("The fire");
            menu.Readout(() => $"kin {_sim.Home.Units.Count}  camp {_sim.Home.Integrity:0}/{TribeCamp.MaxIntegrity:0}  rivals left {DevActiveRivals()}");
            menu.Stepper("Food", () => _sim.Food.ToString(), d => _sim.Food = Mathf.Max(0, _sim.Food + d), -50, -10, 10, 50);
            menu.Button("Add kin", () => _sim.SpawnUnit(_sim.Home, Session.Player, _kinTraits).Rig.Punch(2f));
            menu.Button("Arm all with spears", () => { foreach (var u in _sim.Home.Units) u.GiveTool(Tool.Spear); });
            menu.Button("Ally next rival", () => { var c = DevNextRival(); if (c != null) _sim.Ally(c); });
            menu.Button("Conquer next rival", () => { var c = DevNextRival(); if (c != null) _sim.Conquer(c); });
            menu.Button("Repair camp", () => _sim.Home.Integrity = TribeCamp.MaxIntegrity);
        }

        public void DevSustain()
        {
            if (_sim == null) return;
            if (DevSettings.God)
            {
                _sim.Home.Integrity = TribeCamp.MaxIntegrity;
                foreach (var u in _sim.Home.Units) u.Vigor = u.MaxVigor;
            }
            _devInfinite.Sustain(DevSettings.Infinite, () => _sim.Food, v => _sim.Food = v, v => Mathf.Max(v, DevSettings.Plenty));
        }

        TribeCamp DevNextRival()
        {
            foreach (var c in _sim.Rivals) if (c.State == CampState.Active) return c;
            return null;
        }

        int DevActiveRivals()
        {
            int n = 0;
            foreach (var c in _sim.Rivals) if (c.State == CampState.Active) n++;
            return n;
        }
    }
}
