using UnityEngine;

namespace LongMemory
{
    /// <summary>The tide's debug controls: growing, skipping forms, and jumping to the shore or the dunes.</summary>
    public sealed partial class JourneyStage
    {
        public void BuildDevMenu(DevMenu menu)
        {
            menu.Header("The tide");
            menu.Readout(() => _life == null ? "" :
                $"{_life.Form.Title}  {_life.Progress,4:P0}  size {_life.Size:0.00} m  view {_camera.View:0.0} m");
            menu.Readout(() => _wilds == null ? "" :
                $"motes {_wilds.MoteCount}  creatures {_wilds.Denizens.Count}  inland {_land.Inland(_player.Position):0} m  {(_player.InWater ? "wet" : "dry")}");
            menu.Button("+25% growth", () => _life.Feed(_life.Form.GrowthNeeded * 0.25f));
            menu.Button("Next form", () => _life.Feed(_life.Form.GrowthNeeded));
            menu.Button("Become the last form", DevBecomeLast);
            menu.Button("Go to the waterline", () => Teleport(TideLand.FromAxes(_land.Coast(0f) - 12f, 0f)));
            menu.Button("Go near the dunes", () => Teleport(_land.Goal - (_land.Goal - Vector3.zero).normalized * 40f));
            menu.Button("Go to a puddle", () => { var p = _land.Puddles[0]; Teleport(new Vector3(p.Centre.x, 0f, p.Centre.y) - new Vector3(1f, 0f, 1f) * p.Radius); });
            menu.Button("Go to the cairn", () => { DevBecomeLast(); Teleport(_land.Goal + Vector3.right * 5f); });
            menu.Button("Hurt me", () => _player.Bite(1f, _player.Position + Vector3.right));
        }

        public void DevSustain()
        {
            if (_player == null) return;
            if (DevSettings.God) _player.Mend(1f);
        }

        void DevBecomeLast()
        {
            if (_life.IsFinal) return;
            while (!_life.IsFinal) _life.Advance();
            var old = _player.Wear(_life.Form);
            if (old != null) Destroy(old.gameObject);
            ShowForm();
        }

        void Teleport(Vector3 at)
        {
            _player.transform.position = _land.Surface(at);
        }
    }
}
