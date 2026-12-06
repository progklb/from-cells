using UnityEngine;

namespace LongMemory
{
    /// <summary>The tide's debug controls: the field notes, nutrients, genes and husks, sizes, ready-made bodies, and jumps to the shore or the dunes.</summary>
    public sealed partial class JourneyStage
    {
        public void BuildDevMenu(DevMenu menu)
        {
            menu.Header("The tide");
            menu.Readout(() => _ladder == null ? "" :
                $"{_ladder.Current.Title}  size {_ladder.Size:0.00} m  view {_camera.View:0.0} m  genes {Session.Player.Parts.Count}/{_ladder.Current.GeneRoom}");
            menu.Readout(() => _wilds == null ? "" :
                $"{Session.Nutrients}  motes {_wilds.MoteCount}  creatures {_wilds.Denizens.Count}  {(_player.InWater ? "wet" : "dry")}  legs {_player.Kit.Legs}{(_player.Kit.CanWalk ? " walks" : "")}");
            menu.Readout(() => _wilds == null ? "" :
                $"explored {_discovery.Explored:0}/{Tuning.HuskEvery:0} lengths  depth {_land.Depth(_player.Position):0.00} m  {(_wilds.Hunted(_player.Position) ? "hunted" : "safe")}  hunters {(_wilds.HuntersWelcome ? "on" : "held")}");
            menu.Button("Skip the field notes", DevSkipNotes);
            menu.Button("+10 of each nutrient", () => Session.Nutrients += new NutrientBag(10, 10, 10, 10));
            menu.Button("Learn every gene", () => Session.Lineage.LearnEverything());
            menu.Button("Lay a husk nearby", () => LayHusk(true));
            menu.Button("Drop a gene here", () =>
            {
                var kind = _discovery.DropFrom(null, 1f, true);
                if (kind.HasValue) _wilds.Drop(kind.Value, _player.Position + _player.Forward * _ladder.Size * 2f);
            });
            menu.Button("Open the genome editor", () => { if (_lab == null) OpenLab(); });
            menu.Button("Grow a size", () => DevSetSize(_ladder.Index + 1));
            menu.Button("Rebuild the body", Rebuild);
            menu.Button("Make me a walker", DevWalker);
            menu.Button("Go to the waterline", () => Teleport(TideLand.FromAxes(_land.Coast(0f) - 12f, 0f)));
            menu.Button("Go near the dunes", () => Teleport(_land.Goal - (_land.Goal - Vector3.zero).normalized * 40f));
            menu.Button("Go to a puddle", () => { var p = _land.Puddles[0]; Teleport(new Vector3(p.Centre.x, 0f, p.Centre.y) - new Vector3(1f, 0f, 1f) * p.Radius); });
            menu.Button("Go to the cairn", () => { DevWalker(); Teleport(_land.Goal + Vector3.right * 5f); });
            menu.Button("Hurt me", () => _player.Bite(1f, _player.Position + Vector3.right));
        }

        public void DevSustain()
        {
            if (_player == null) return;
            if (DevSettings.God) _player.Mend(1f);
        }

        /// <summary>Drops every field note, shows the whole HUD and lets the hunters in, as unguided play does.</summary>
        void DevSkipNotes()
        {
            _guide.Clear();
            _wilds.HuntersWelcome = true;
            Ctx.Hud.SetRevealed(AllHud);
        }

        void DevSetSize(int index)
        {
            _ladder.Set(index);
            Rebuild();
        }

        /// <summary>The last size, with two pairs of legs, a shell, jaws and a jet: everything the shore asks for.</summary>
        void DevWalker()
        {
            _ladder.Set(_ladder.Count - 1);
            var g = Session.Player;
            Session.Lineage.LearnEverything();
            while (g.Count(PartKind.Cilia) < Tuning.LegsToWalk && g.Parts.Count < Genome.MaxParts)
                g.Parts.Add(new PartGene(PartKind.Cilia, 0.35f + g.Count(PartKind.Cilia) * 0.08f, 0f, 1f, true));
            if (!g.Has(PartKind.Jaw)) g.Parts.Add(new PartGene(PartKind.Jaw, 0f, 0f, 1f, false));
            if (!g.Has(PartKind.Jet)) g.Parts.Add(new PartGene(PartKind.Jet, 0.85f, 1f, 1f, false));
            if (!g.Has(PartKind.Shell)) g.Parts.Add(new PartGene(PartKind.Shell, 0.5f, 1f, 1f, true));
            Rebuild();
        }

        void Rebuild()
        {
            var old = _player.Wear(Session.Player);
            if (old != null) Destroy(old.gameObject);
            Refit();
        }

        void Teleport(Vector3 at)
        {
            _player.transform.position = _land.Surface(at);
        }
    }
}
