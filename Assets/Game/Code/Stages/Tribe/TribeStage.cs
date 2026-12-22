using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Core;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>The third chapter: a small tribe, a fire, and the descendants of everyone you ever met.</summary>
    public sealed partial class TribeStage : Stage, IDevControls
    {
        static int MemberCost => FireSettings.Instance.MemberCost;
        static int SpearCost => FireSettings.Instance.SpearCost;
        static int FluteCost => FireSettings.Instance.FluteCost;
        static int BasketCost => FireSettings.Instance.BasketCost;
        static int StartMembers => FireSettings.Instance.StartMembers;
        static int RivalCamps => FireSettings.Instance.RivalCamps;
        static int RivalUnits => FireSettings.Instance.RivalUnits;
        static float RivalRing => FireSettings.Instance.RivalRing;
        static int StartFood => FireSettings.Instance.StartFood;
        static float FirstRaid => FireSettings.Instance.FirstRaid;
        const float PanSpeed = 34f;
        static float SurvivorDelay => FireSettings.Instance.SurvivorDelay;
        static float NoticeTime => FireSettings.Instance.NoticeTime;
        const float ViewMarkerPerDistance = 1.1f;

        readonly List<Transform> _rings = new List<Transform>();
        readonly List<TribeUnit> _selection = new List<TribeUnit>();
        readonly List<(Text name, Text state, RectTransform trust)> _campRows = new List<(Text, Text, RectTransform)>();

        TribeSim _sim;
        WorldField _field;
        Bursts _bursts;
        Transform _void, _life;
        Traits _kinTraits;
        RectTransform _panelRoot, _dragBox;
        OverviewMap _map;
        Text _foodText, _membersText, _selectedText, _toolsText, _noticeText;
        Vector3 _focus;
        Vector2 _dragStart;
        bool _dragging, _finished;
        float _yaw, _pitch = 52f, _distance = 44f, _hintTimer, _noticeTimer;
        int _hintStep, _resolved;
        float _survivorTimer;

        public TribeSim Sim => _sim;
        public IReadOnlyList<TribeUnit> Selection => _selection;

        protected override void OnBegin()
        {
            _survivorTimer = SurvivorDelay;
            Ctx.Rig.Perspective(42f);
            Ctx.Visuals.SetFogRange(110f, 260f);
            Ctx.Hud.ShowVitals(true);
            Ctx.Hud.SetStage(3, "The Fire", "Your line gathers around a fire. Every rival here descends from a species you already know. Unite them or burn them.");
            Ctx.Hud.SetVitalNames("Camp integrity", "Tribes resolved");

            _field = new WorldField(Session.WorldSeed);
            Scenery.Build(transform, _field, Session.WorldSeed);
            _void = Scenery.BuildVoid(transform, -9f);
            _bursts = Bursts.Create(transform, Materials.Shard);
            _life = new GameObject("Life").transform;
            _life.SetParent(transform, false);

            Vector3 homeAt = Grounded(Session.Homeland);
            var home = TribeCamp.Spawn(_life, null, homeAt, Session.Player.Primary);
            _sim = new TribeSim(Session, _field, home, Ctx.Hud, Ctx.Rig, _bursts, _life) { Food = StartFood };
            _sim.HomeFell += OnHomeFell;
            _sim.RivalResolved += OnRivalResolved;
            _kinTraits = Session.PlayerTraits;
            _focus = homeAt;
            _yaw = 0f;

            SpawnBrowse();
            for (int i = 0; i < StartMembers; i++) _sim.SpawnUnit(home, Session.Player, _kinTraits);
            ApplyInheritance();
            SpawnRivals();
            BuildPanel();

            Session.Climate.Shifted += OnMoodShift;
            Ctx.Hud.Log("Fire kept alive through the night. Language follows.");
            Ctx.Hud.Log(Lineage.Describe(Session.Lineage.Instinct));
        }

        Vector3 Grounded(Vector3 p) => new Vector3(p.x, _field.Height(p.x, p.z), p.z);

        /// <summary>What your line did in earlier ages decides what your first kin carry.</summary>
        void ApplyInheritance()
        {
            Tool gift;
            switch (Session.Lineage.Instinct)
            {
                case Instinct.Hunter: gift = Tool.Spear; break;
                case Instinct.Diplomat: gift = Tool.Flute; break;
                default: gift = Tool.Basket; break;
            }
            int count = Session.Lineage.Instinct == Instinct.Undecided ? 1 : 2;
            for (int i = 0; i < count; i++) _sim.Home.Units[i].GiveTool(gift);
        }

        void SpawnBrowse()
        {
            var rng = new System.Random(Session.WorldSeed + 1);
            for (int i = 0; i < 260; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * (WorldField.Half - 6f);
                float z = (float)(rng.NextDouble() * 2 - 1) * (WorldField.Half - 6f);
                if (!_field.IsGrass(x, z) || rng.NextDouble() > 0.65) continue;
                _sim.AddBrowse(Browse.Spawn(_life, new Vector3(x, _field.Height(x, z), z)));
            }
        }

        void SpawnRivals()
        {
            var involved = Session.Species.MostInvolved(RivalCamps);
            for (int i = 0; i < involved.Count; i++)
            {
                var species = involved[i];
                Vector3 at = FindCampSite(i, involved.Count);
                var camp = TribeCamp.Spawn(_life, species, at, species.Genome.Primary);
                camp.RaidTimer = FirstRaid + i * 25f;
                camp.GiftTimer = 20f;
                _sim.AddRival(camp);
                var traits = species.Genome.ComputeTraits();
                traits.Speed *= 0.9f;
                for (int u = 0; u < RivalUnits; u++) _sim.SpawnUnit(camp, species.Genome, traits);
                Ctx.Hud.Log($"{species.Name} settlement located. Standing: {species.Attitude.ToString().ToLowerInvariant()}.");
            }
        }

        /// <summary>Fans camps out inland from your own. Land is guaranteed; they just walk further.</summary>
        Vector3 FindCampSite(int index, int total)
        {
            float spread = total > 1 ? index / (float)(total - 1) : 0.5f;
            float angle = Mathf.Lerp(-58f, 58f, spread);
            for (float ring = RivalRing; ring > 20f; ring -= 6f)
            {
                Vector3 p = _sim.Home.Position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * ring;
                if (!WorldField.InBounds(p.x, p.z, 12f) || _field.IsWater(p.x, p.z)) continue;
                return Grounded(p);
            }
            return Grounded(_sim.Home.Position + Vector3.forward * 30f + Vector3.right * (index * 25f - 25f));
        }

        void BuildPanel()
        {
            _panelRoot = Ui.Rect("TribeUi", Ctx.UiRoot).Stretch();
            _panelRoot.SetSiblingIndex(0);

            var panel = Ui.Panel(_panelRoot);
            panel.raycastTarget = true;
            panel.rectTransform.Place(new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(460f, 600f));
            var c = new Column(panel.transform, 428f);
            c.Section("Tribe");
            _foodText = c.Row("Food", "", Palette.Mint, 20);
            _membersText = c.Row("Members");
            _selectedText = c.Row("Selected");
            _toolsText = c.Row("Tools", "", null, 17);
            c.Section("Make");
            c.Button($"Raise a member  ({MemberCost} food)", RaiseMember, 40f, 18);
            c.Button($"Spear: fights and raids  ({SpearCost})", () => Craft(Tool.Spear, SpearCost), 40f, 18);
            c.Button($"Flute: wins camps over  ({FluteCost})", () => Craft(Tool.Flute, FluteCost), 40f, 18);
            c.Button($"Basket: gathers double  ({BasketCost})", () => Craft(Tool.Basket, BasketCost), 40f, 18);
            _noticeText = c.Body("", 2, 16);
            c.Section("Rival settlements  (bar shows trust)");
            foreach (var camp in _sim.Rivals)
            {
                var state = c.Row(camp.Species.Name, out Text name);
                _campRows.Add((name, state, c.Gauge(Palette.Accent)));
            }

            var mapPanel = Ui.Panel(_panelRoot);
            mapPanel.raycastTarget = true;
            mapPanel.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-16f, -372f), new Vector2(350f, 370f));
            var mc = new Column(mapPanel.transform, 318f);
            mc.Section("Overview");
            _map = OverviewMap.Create(mapPanel.transform, _field, 300f);
            var mapRect = (RectTransform)_map.transform;
            mapRect.Place(new Vector2(0.5f, 1f), new Vector2(0f, -mc.Used), new Vector2(300f, 300f));
            _map.LookRequested += p => _focus = new Vector3(p.x, _focus.y, p.z);
            _map.OrderRequested += p => CommandSelection(Grounded(p));

            var box = Ui.Image(_panelRoot, new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0.15f), null, "DragBox");
            _dragBox = box.rectTransform;
            _dragBox.anchorMin = _dragBox.anchorMax = _dragBox.pivot = Vector2.zero;
            _dragBox.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (Session != null) Session.Climate.Shifted -= OnMoodShift;
            if (_panelRoot != null) Destroy(_panelRoot.gameObject);
            Ctx?.Hud.SetVitalNames("Vigor", "Awakening");
        }

        void OnMoodShift(Mood mood)
        {
            Ctx.Hud.Log(PlanetLog.ForMood(mood, Session.Rng));
            Sfx.Play(Sound.Shift, 0.7f, 1f, 0f);
            Ctx.Rig.Pulse(0.25f);
        }

        // ---- Making things --------------------------------------------------------------

        public void RaiseMember()
        {
            if (_sim.Food < MemberCost)
            {
                Refuse(NeedFood(MemberCost));
                return;
            }
            _sim.Food -= MemberCost;
            var u = _sim.SpawnUnit(_sim.Home, Session.Player, _kinTraits);
            u.Rig.Punch(2f);
            _bursts.Emit(u.Position + Vector3.up, 12, Palette.Accent, 4f, 0.1f, 0.5f, planar: false);
            Sfx.Play(Sound.Hatch, 0.7f);
        }

        /// <summary>Gives a tool to the first selected kin without one, or failing that any idle kin.</summary>
        public void Craft(Tool tool, int cost)
        {
            var who = FirstEmptyHanded(_selection) ?? FirstEmptyHanded(_sim.Home.Units);
            if (who == null)
            {
                Refuse($"Every member already holds a tool. Raise a member first ({MemberCost} food).");
                return;
            }
            if (_sim.Food < cost)
            {
                Refuse(NeedFood(cost));
                return;
            }
            _sim.Food -= cost;
            who.GiveTool(tool);
            if (tool == Tool.Spear && who.Order == OrderKind.Gather) who.Order = OrderKind.Idle;
            who.Rig.Punch(1.5f);
            _bursts.Emit(who.Position + Vector3.up, 10, Palette.Amber, 3f, 0.08f, 0.45f, planar: false);
            Sfx.Play(Sound.Place, 0.7f);
            Notify(Crafted(tool), Palette.Text);
        }

        string NeedFood(int cost) => $"Need {cost} food, have {_sim.Food}. Kin without a spear gather when idle.";

        static string Crafted(Tool tool)
        {
            switch (tool)
            {
                case Tool.Spear: return "Spear made. Select the kin marked in red, then right-click a camp to attack it.";
                case Tool.Flute: return "Flute made. Select the kin marked in teal, then right-click a camp to win its trust.";
                default: return "Basket made. That kin now brings back double food.";
            }
        }

        void Refuse(string why)
        {
            Notify(why, Palette.Rose);
            Sfx.Play(Sound.Fail, 0.4f);
        }

        void Notify(string text, Color color)
        {
            _noticeText.text = text;
            _noticeText.color = color;
            _noticeTimer = NoticeTime;
        }

        static TribeUnit FirstEmptyHanded(IReadOnlyList<TribeUnit> units)
        {
            foreach (var u in units) if (u != null && u.Alive && u.Tool == Tool.None) return u;
            return null;
        }

        // ---- Game loop ------------------------------------------------------------------

        void Update()
        {
            float dt = Time.deltaTime;
            Session.Climate.Tick(dt);
            Ctx.Rig.Camera.backgroundColor = Ctx.Visuals.CurrentLand().Fog.linear;
            if (_finished) return;

            _sim.Tick(dt);
            _selection.RemoveAll(u => u == null || !u.Alive);
            CheckSurvivors(dt);
            HandleCamera(dt);
            HandleInput();
            UpdateRings();
            foreach (var u in _sim.Home.Units) u.SizeBadge(Ctx.Rig.Camera.transform.position);
            UpdateUi(dt);
            UpdateMap();
        }

        /// <summary>If every member dies, survivors from elsewhere drift back to the fire after a while.</summary>
        void CheckSurvivors(float dt)
        {
            if (_sim.Home.Units.Count > 0)
            {
                _survivorTimer = SurvivorDelay;
                return;
            }
            _survivorTimer -= dt;
            if (_survivorTimer > 0f) return;
            var lineage = Session.Lineage;
            lineage.Deaths++;
            lineage.Generation++;
            Ctx.Hud.Log($"Survivors return to the fire. Generation {lineage.Generation}.");
            while (_sim.Home.Units.Count < StartMembers) _sim.SpawnUnit(_sim.Home, Session.Player, _kinTraits);
            Sfx.Play(Sound.Hatch, 0.8f);
        }

        void HandleCamera(float dt)
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector3 f = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                Vector3 r = new Vector3(f.z, 0f, -f.x);
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float z = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                _focus += (f * z + r * x) * (PanSpeed * dt * (_distance / 50f));
                if (kb.qKey.isPressed) _yaw -= 70f * dt;
                if (kb.eKey.isPressed) _yaw += 70f * dt;
            }
            _focus = WorldField.Clamp(_focus, 10f);
            _focus.y = Mathf.Lerp(_focus.y, _field.Height(_focus.x, _focus.z), dt * 3f);

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) _distance = Mathf.Clamp(_distance - Mathf.Sign(scroll) * 4f, 20f, 110f);
            }
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pos = _focus - rot * Vector3.forward * _distance;
            Ctx.Rig.Pose(pos, rot);
            _void.position = new Vector3(pos.x, -9f, pos.z);
        }

        void HandleInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector2 screen = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame && !overUi)
            {
                _dragStart = screen;
                _dragging = true;
            }
            if (_dragging)
            {
                Rect box = ScreenRect(_dragStart, screen);
                bool large = box.width > 8f || box.height > 8f;
                _dragBox.gameObject.SetActive(large);
                float ui = Ctx.UiRoot.rect.width / Mathf.Max(1f, Screen.width);
                _dragBox.anchoredPosition = box.position * ui;
                _dragBox.sizeDelta = box.size * ui;
                if (!mouse.leftButton.isPressed)
                {
                    _dragging = false;
                    _dragBox.gameObject.SetActive(false);
                    SelectIn(box);
                }
            }
            if (mouse.rightButton.wasPressedThisFrame && !overUi && GroundPoint(screen, out Vector3 point))
                CommandSelection(point);
        }

        /// <summary>Issues the selection's context command at a world point.</summary>
        public void CommandSelection(Vector3 point)
        {
            if (_selection.Count == 0)
            {
                Refuse("Nobody selected. Drag with the left button over your kin first.");
                return;
            }
            _sim.Command(_selection, point);
            ExpandingRingGround(point);
            Sfx.Play(Sound.UiClick, 0.6f);
        }

        /// <summary>Selects every living member of your tribe. Used by tools and tests.</summary>
        public void SelectAll()
        {
            _selection.Clear();
            _selection.AddRange(_sim.Home.Units);
        }

        void ExpandingRingGround(Vector3 point) =>
            _bursts.Emit(point + Vector3.up * 0.3f, 10, Palette.Accent, 3f, 0.08f, 0.4f, planar: false);

        void SelectIn(Rect box)
        {
            var cam = Ctx.Rig.Camera;
            _selection.Clear();
            bool click = box.width < 8f && box.height < 8f;
            if (click) box = new Rect(box.x - 24f, box.y - 24f, 48f, 48f);
            foreach (var u in _sim.Home.Units)
            {
                Vector3 s = cam.WorldToScreenPoint(u.Position + Vector3.up * 0.6f);
                if (s.z > 0f && box.Contains(new Vector2(s.x, s.y))) _selection.Add(u);
            }
            if (_selection.Count > 0) Sfx.Play(Sound.UiClick, 0.5f, 1.4f);
        }

        static Rect ScreenRect(Vector2 a, Vector2 b) =>
            new Rect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

        /// <summary>Ray-marches the height field, as the terrain has no collider.</summary>
        bool GroundPoint(Vector2 screen, out Vector3 point)
        {
            Ray ray = Ctx.Rig.Camera.ScreenPointToRay(screen);
            for (float t = 0f; t < 400f; t += 1f)
            {
                Vector3 p = ray.GetPoint(t);
                if (p.y <= _field.Height(p.x, p.z))
                {
                    point = p;
                    return WorldField.InBounds(p.x, p.z, 2f);
                }
            }
            point = Vector3.zero;
            return false;
        }

        void UpdateRings()
        {
            var mesh = Mesh2D.Cached("selectRing", () => new ShapeBatch().Stroke(Mesh2D.Ellipse(1f, 1f, 20), -0.12f, Color.white, 0f).ToDriftingMesh("SelectRing"));
            while (_rings.Count < _selection.Count)
            {
                var (ring, p) = Sculpt.Make("SelectRing", _life, mesh, Materials.Cell, Palette.Accent);
                p.Wobble(0f);
                ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                _rings.Add(ring.transform);
            }
            for (int i = 0; i < _rings.Count; i++)
            {
                bool used = i < _selection.Count;
                _rings[i].gameObject.SetActive(used);
                if (!used) continue;
                _rings[i].position = _selection[i].Position + Vector3.up * 0.25f;
                _rings[i].localScale = Vector3.one * 1.5f;
            }
        }

        void UpdateUi(float dt)
        {
            var hud = Ctx.Hud;
            hud.SetVigor(_sim.Home.Integrity / TribeCamp.MaxIntegrity);
            hud.SetAwakening(_sim.Rivals.Count == 0 ? 1f : _resolved / (float)_sim.Rivals.Count);
            hud.SetCaption($"Generation {Session.Lineage.Generation}");

            _foodText.text = _sim.Food.ToString();
            _membersText.text = _sim.Home.Units.Count.ToString();
            _selectedText.text = _selection.Count.ToString();
            _toolsText.text = $"{_sim.Holding(Tool.Spear)} spear  {_sim.Holding(Tool.Flute)} flute  {_sim.Holding(Tool.Basket)} basket  {_sim.Holding(Tool.None)} empty";
            for (int i = 0; i < _campRows.Count; i++) UpdateCampRow(_sim.Rivals[i], _campRows[i]);

            if (_noticeTimer > 0f)
            {
                _noticeTimer -= dt;
                if (_noticeTimer <= 0f) _noticeText.text = "";
            }

            _hintTimer -= dt;
            if (_hintTimer > 0f) return;
            _hintTimer = 8f;
            switch (_hintStep++ % 4)
            {
                case 0: hud.SetHint("Drag LMB to select kin  ·  RMB orders them: a camp, a bush, your fire, or open ground"); break;
                case 1: hud.SetHint("WASD pan  ·  Q E rotate  ·  wheel zoom  ·  overview map: LMB looks, RMB orders"); break;
                case 2: hud.SetHint("Flutes raise a camp's trust to win it over; spears burn it down"); break;
                default: hud.SetHint("Idle kin gather, spears guard. Kin heal near the fire; harsh moods hurt them away from it."); break;
            }
        }

        void UpdateCampRow(TribeCamp camp, (Text name, Text state, RectTransform trust) row)
        {
            var species = camp.Species;
            Color color = camp.State == CampState.Allied ? Palette.Mint : camp.State == CampState.Conquered ? Palette.Dim : Palette.ForAttitude(species.Attitude);
            var (flutes, fighters) = _sim.Committed(camp);
            string assigned = flutes > 0 && fighters > 0 ? $"{flutes} flutes, {fighters} fighting"
                : flutes > 0 ? $"{flutes} playing"
                : fighters > 0 ? $"{fighters} fighting"
                : "";

            row.name.text = assigned.Length > 0 ? $"{species.Name}  ·  {assigned}" : species.Name;
            row.state.text = camp.State == CampState.Active
                ? $"{species.Attitude.ToString().ToLowerInvariant()}  walls {Mathf.RoundToInt(camp.Integrity / TribeCamp.MaxIntegrity * 100f),3}%"
                : camp.State.ToString().ToLowerInvariant();
            row.state.color = color;
            Ui.SetBar(row.trust, species.Trust);
            row.trust.GetComponent<Image>().color = color;
        }

        void UpdateMap()
        {
            _map.Begin();
            _map.Mark(_focus, new Color(1f, 1f, 1f, 0.16f), _distance * ViewMarkerPerDistance);
            _map.Mark(_sim.Home.Position, Palette.Accent, 9f);
            foreach (var camp in _sim.Rivals)
            {
                Color c = camp.State == CampState.Allied ? Palette.Mint : camp.State == CampState.Conquered ? Palette.Dim : Palette.ForAttitude(camp.Species.Attitude);
                _map.Mark(camp.Position, c, 9f);
            }
            foreach (var u in _sim.Units) _map.Mark(u.Position, u.IsPlayers ? Palette.Text : Palette.ForAttitude(u.Camp.Species.Attitude), 3f);
            _map.End();
        }

        // ---- Endings --------------------------------------------------------------------

        void OnRivalResolved(TribeCamp camp)
        {
            _resolved++;
            if (!_sim.AllResolved) return;
            _finished = true;
            Session.Chronicle.Write("No rival remains unanswered. An age ends.");
            Ctx.Rig.Pulse(0.8f);
            Finish();
        }

        /// <summary>Losing your camp is a setback, not an ending. The line always continues.</summary>
        void OnHomeFell()
        {
            var lineage = Session.Lineage;
            lineage.Deaths++;
            lineage.Generation++;
            _sim.Food /= 2;
            Ctx.Hud.Log($"CAMP LOST. Survivors rebuild. Generation {lineage.Generation}.");
            Session.Chronicle.Write("Your camp was razed, and rebuilt by the survivors.");
            while (_sim.Home.Units.Count < StartMembers) _sim.SpawnUnit(_sim.Home, Session.Player, _kinTraits);
            Sfx.Play(Sound.Death);
            Ctx.Rig.Shake(0.7f);
            Ctx.Rig.Pulse(0.7f);
        }

        public override bool AllowPause => !_finished;

        public override void DevComplete()
        {
            _finished = true;
            Finish();
        }
    }
}
