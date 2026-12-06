using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Everything the human player does with the mouse and keyboard:
    /// selecting, giving orders, placing buildings and using hotkeys.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public readonly List<Entity> Selected = new List<Entity>();
        public ResourceNode SelectedResource { get; private set; }

        // Building placement mode
        public BuildingType? PlacingType { get; private set; }
        GameObject ghost;
        bool ghostValid;

        // "Attack-move" mode: next left click sends the army fighting toward a point
        public bool AttackMoveArmed { get; private set; }

        // Drag-box selection
        public bool IsDragging { get; private set; }
        Vector2 dragStart;
        const float DragThreshold = 6f;

        Faction Me => GameManager.Instance.Player;

        void Awake() { Instance = this; }
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (rallyFlag != null) Destroy(rallyFlag.gameObject);
        }

        public IEnumerable<Unit> SelectedUnits => Selected.OfType<Unit>().Where(u => u != null && u.Faction == Me);
        public bool HasPeasantsSelected => SelectedUnits.Any(u => u.IsPeasant);
        public bool HasMilitarySelected => SelectedUnits.Any(u => u.IsMilitary);
        public Building SelectedOwnBuilding =>
            Selected.Count == 1 && Selected[0] is Building b && b != null && b.Faction == Me ? b : null;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.IsGameOver) { CancelPlacement(); return; }
            if (gm.IsPaused) return;

            // Drop dead things, and enemies that just vanished into the fog.
            for (int i = Selected.Count - 1; i >= 0; i--)
            {
                var e = Selected[i];
                if (e != null && e.IsAlive && FogOfWar.PlayerCanSee(e)) continue;
                if (e != null) e.SetSelected(false);
                Selected.RemoveAt(i);
            }

            bool overHud = HUD.Instance != null && HUD.Instance.IsPointerOverHUD(GameInput.MousePosition);

            if (PlacingType.HasValue) { UpdatePlacement(overHud); return; }

            UpdateHover(overHud);
            HandleHotkeys();

            if (AttackMoveArmed)
            {
                if (GameInput.Pressed(GKey.Escape) || GameInput.RightDown) { AttackMoveArmed = false; return; }
                if (GameInput.LeftDown && !overHud && GameManager.GroundPointUnderMouse(out var p))
                {
                    var units = SelectedUnits.ToList();
                    for (int i = 0; i < units.Count; i++) units[i].OrderAttackMove(FormationPoint(p, i, units.Count));
                    SpawnMarker(p, new Color(1f, 0.3f, 0.2f));
                    AttackMoveArmed = false;
                }
                return;
            }

            // Left mouse: select (click or drag a box)
            if (GameInput.LeftDown && !overHud)
            {
                IsDragging = true;
                dragStart = GameInput.MousePosition;
            }
            if (IsDragging && GameInput.LeftUp)
            {
                IsDragging = false;
                Vector2 end = GameInput.MousePosition;
                bool additive = GameInput.Held(GKey.Shift);
                if ((end - dragStart).magnitude > DragThreshold) BoxSelect(dragStart, end, additive);
                else ClickSelect(additive);
                if (Selected.Count > 0 || SelectedResource != null) SoundManager.PlayUI(SoundId.Select, 0.5f, 0.05f);
            }

            // Right mouse: give an order
            if (GameInput.RightDown && !overHud) IssueContextOrder();
        }

        // ---------- Selection ----------

        /// <summary>Screen-space rectangle of the current drag, for the HUD to draw.</summary>
        public Rect DragRect
        {
            get
            {
                Vector2 a = dragStart, b = GameInput.MousePosition;
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }
        }

        public bool DragIsBigEnough => IsDragging && (GameInput.MousePosition - dragStart).magnitude > DragThreshold;

        void ClearSelection()
        {
            foreach (var e in Selected) if (e != null) e.SetSelected(false);
            Selected.Clear();
            SelectedResource = null;
        }

        void Select(Entity e)
        {
            if (e == null || Selected.Contains(e)) return;
            Selected.Add(e);
            e.SetSelected(true);
        }

        void BoxSelect(Vector2 a, Vector2 b, bool additive)
        {
            var cam = Camera.main;
            var rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            if (!additive || Selected.Any(e => !(e is Unit) || e.Faction != Me)) ClearSelection();
            SelectedResource = null;
            foreach (var u in Me.Units)
            {
                Vector3 sp = cam.WorldToScreenPoint(u.Position + Vector3.up);
                if (sp.z > 0 && rect.Contains(new Vector2(sp.x, sp.y))) Select(u);
            }
        }

        void ClickSelect(bool additive)
        {
            var hit = PickUnderMouse(out var entity, out var resource);
            if (!hit) { if (!additive) ClearSelection(); return; }

            if (entity != null)
            {
                bool ownUnit = entity is Unit && entity.Faction == Me;
                if (additive && ownUnit && Selected.All(e => e is Unit && e.Faction == Me))
                {
                    if (Selected.Contains(entity)) { entity.SetSelected(false); Selected.Remove(entity); }
                    else Select(entity);
                    return;
                }
                ClearSelection();
                Select(entity);
            }
            else if (resource != null)
            {
                ClearSelection();
                SelectedResource = resource;
            }
            else if (!additive) ClearSelection();
        }

        /// <summary>Raycast from the mouse into the world. Fills in whichever entity or resource is under it.</summary>
        bool PickUnderMouse(out Entity entity, out ResourceNode resource)
        {
            entity = null; resource = null;
            var cam = Camera.main;
            if (cam == null) return false;
            var ray = cam.ScreenPointToRay(GameInput.MousePosition);
            var hits = Physics.RaycastAll(ray, 500f);
            if (hits.Length == 0) return false;
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var e = hit.collider.GetComponentInParent<Entity>();
                var r = hit.collider.GetComponentInParent<ResourceNode>();
                // Things hidden in the fog can't be clicked: look past them.
                if (e != null && !FogOfWar.PlayerCanSee(e)) continue;
                if (r != null && !r.VisibleToPlayer) continue;
                entity = e; resource = r;
                return true;
            }
            return true;
        }

        public void OnEntityDied(Entity e)
        {
            Selected.Remove(e);
        }

        // ---------- Orders ----------

        void IssueContextOrder()
        {
            PickUnderMouse(out var entity, out var resource);
            bool hasGround = GameManager.GroundPointUnderMouse(out var ground);

            // A building is selected: right-click sets where new units walk to.
            var building = SelectedOwnBuilding;
            if (building != null && building.Stats.Trains.Length > 0 && hasGround)
            {
                building.RallyPoint = ground;
                SpawnMarker(ground, new Color(1f, 1f, 0.3f));
                return;
            }

            var units = SelectedUnits.ToList();
            if (units.Count == 0) return;

            if (entity != null && entity.IsAlive && entity.Faction != Me && FogOfWar.PlayerCanSee(entity))
            {
                foreach (var u in units)
                {
                    if (u.IsPeasant && units.Any(x => x.IsMilitary)) u.OrderMove(entity.Position); // peasants tag along
                    else u.OrderAttack(entity);
                }
                SpawnMarker(entity.Position, new Color(1f, 0.2f, 0.2f));
                return;
            }

            if (resource != null)
            {
                int i = 0;
                foreach (var u in units)
                {
                    if (u.IsPeasant) u.OrderGather(resource);
                    else u.OrderMove(FormationPoint(resource.Position, i++, units.Count));
                }
                SpawnMarker(resource.Position, new Color(1f, 0.85f, 0.2f));
                return;
            }

            if (entity is Building ownBuilding && ownBuilding.Faction == Me)
            {
                int i = 0;
                foreach (var u in units)
                {
                    if (u.IsPeasant && ownBuilding.IsComplete && ownBuilding.FoodNode != null)
                    {
                        // Work the farm, if there's room; otherwise find another farm with space.
                        var field = ownBuilding.FoodNode.HasRoomForWorker(Me) || u.GatherNode == ownBuilding.FoodNode
                            ? ownBuilding.FoodNode
                            : ResourceNode.FindNearest(ResourceType.Food, ownBuilding.Position, 60f, Me);
                        if (field != null) u.OrderGather(field);
                        else { HUD.Flash($"Each farm fits {GameData.FarmWorkersPerFarm} workers. Build more farms!"); u.OrderMove(ownBuilding.Position); }
                    }
                    else if (u.IsPeasant && !ownBuilding.IsComplete) u.OrderBuild(ownBuilding);
                    else if (u.IsPeasant && ownBuilding.Stats.IsDropOff && u.CarryAmount > 0) u.OrderReturnCargo();
                    else u.OrderMove(FormationPoint(ownBuilding.Position, i++, units.Count));
                }
                SpawnMarker(ownBuilding.Position, new Color(0.3f, 1f, 0.3f));
                return;
            }

            if (hasGround) OrderMoveTo(ground);
        }

        /// <summary>Right-click on open ground (or on the minimap): move the selection, or set a rally point.</summary>
        public void OrderMoveTo(Vector3 ground)
        {
            var building = SelectedOwnBuilding;
            if (building != null && building.Stats.Trains.Length > 0)
            {
                building.RallyPoint = ground;
                SpawnMarker(ground, new Color(1f, 1f, 0.3f));
                return;
            }
            var units = SelectedUnits.ToList();
            if (units.Count == 0) return;
            for (int i = 0; i < units.Count; i++) units[i].OrderMove(FormationPoint(ground, i, units.Count));
            SpawnMarker(ground, new Color(0.3f, 1f, 0.3f));
        }

        /// <summary>Spread a group into a loose square around the clicked point so they don't all fight for one spot.</summary>
        public static Vector3 FormationPoint(Vector3 center, int index, int count)
        {
            if (count <= 1) return center;
            int side = Mathf.CeilToInt(Mathf.Sqrt(count));
            const float spacing = 1.3f;
            int row = index / side, col = index % side;
            float offset = (side - 1) * spacing * 0.5f;
            return GameManager.ClampToMap(center + new Vector3(col * spacing - offset, 0, row * spacing - offset));
        }

        /// <summary>Shrinking ring where the order was given, plus a short "yes, my lord" blip.</summary>
        static void SpawnMarker(Vector3 pos, Color color)
        {
            Fx.OrderMarker(pos, color);
            SoundManager.PlayUI(SoundId.Acknowledge, 0.5f, 0.25f);
        }

        // ---------- Hover and rally flag ----------

        Entity hovered;
        Transform rallyFlag;

        void UpdateHover(bool overHud)
        {
            Entity now = null;
            if (!overHud && !IsDragging && PickUnderMouse(out var e, out _)) now = e;
            if (now == hovered) return;
            if (hovered != null) hovered.SetHovered(false);
            hovered = now;
            if (hovered != null) hovered.SetHovered(true);
        }

        void LateUpdate()
        {
            // Show a little flag at the selected building's rally point.
            var b = SelectedOwnBuilding;
            bool show = b != null && b.RallyPoint.HasValue;
            if (show && rallyFlag == null)
            {
                rallyFlag = new GameObject("Rally Flag").transform;
                LowPoly.Part(LowPoly.Box, rallyFlag, new Vector3(0, 0.75f, 0), new Vector3(0.06f, 1.5f, 0.06f), new Color(0.35f, 0.25f, 0.15f));
                LowPoly.Part(LowPoly.Box, rallyFlag, new Vector3(0.28f, 1.3f, 0), new Vector3(0.5f, 0.32f, 0.03f), Me.Color);
                LowPoly.Part(LowPoly.Ring, rallyFlag, new Vector3(0, 0.04f, 0), new Vector3(0.9f, 1f, 0.9f), new Color(1f, 1f, 0.4f));
            }
            if (rallyFlag != null)
            {
                rallyFlag.gameObject.SetActive(show);
                if (show) rallyFlag.position = b.RallyPoint.Value;
            }
        }

        // ---------- Hotkeys & HUD actions ----------

        void HandleHotkeys()
        {
            if (GameInput.Pressed(GKey.Escape))
            {
                // Esc first lets go of the selection; with nothing selected it opens the pause menu.
                if (Selected.Count > 0) ClearSelection();
                else if (PauseMenu.Instance != null) PauseMenu.Instance.Open();
            }

            if (HasPeasantsSelected)
            {
                foreach (var t in GameData.Buildable)
                    if (GameInput.Pressed(HotkeyFor(GameData.Buildings[t].Hotkey))) StartPlacement(t);
            }
            else if (SelectedOwnBuilding != null)
            {
                foreach (var t in SelectedOwnBuilding.Stats.Trains)
                    if (GameInput.Pressed(HotkeyFor(GameData.Units[t].Hotkey))) TrainFromSelected(t);
                foreach (var u in SelectedOwnBuilding.Stats.Researches)
                    if (GameInput.Pressed(HotkeyFor(GameData.Upgrades[u].Hotkey))) ResearchFromSelected(u);
            }

            if (GameInput.Pressed(GKey.F) && HasMilitarySelected) AttackMoveArmed = true;

            // Lord abilities
            if (GameInput.Pressed(GKey.Q)) UseLordAbility(rally: true);
            if (GameInput.Pressed(GKey.E)) UseLordAbility(rally: false);

            // Ctrl + A style shortcut: H selects your whole army.
            if (GameInput.Pressed(GKey.H)) SelectArmy();
        }

        static GKey HotkeyFor(string s)
        {
            switch (s)
            {
                case "X": return GKey.X;
                case "C": return GKey.C;
                case "V": return GKey.V;
                case "B": return GKey.B;
                case "G": return GKey.G;
                case "T": return GKey.T;
                default: return GKey.Z;
            }
        }

        public void SelectArmy()
        {
            ClearSelection();
            foreach (var u in Me.Units) if (u.IsMilitary) Select(u);
        }

        public void ArmAttackMove() { if (HasMilitarySelected) AttackMoveArmed = true; }

        /// <summary>The player's Lord, if it is part of the selection.</summary>
        public Unit SelectedLord => SelectedUnits.FirstOrDefault(u => u.Type == UnitType.Lord);

        public void UseLordAbility(bool rally)
        {
            var lord = SelectedLord;
            if (lord == null) return;
            bool used = rally ? lord.UseRallyCry() : lord.UseSecondWind();
            if (!used)
            {
                float left = rally ? lord.RallyCooldownLeft : lord.SecondWindCooldownLeft;
                HUD.Flash($"{(rally ? "Rally Cry" : "Second Wind")} is ready in {Mathf.CeilToInt(left)}s");
            }
        }

        public void ResearchFromSelected(UpgradeType upgrade)
        {
            var b = SelectedOwnBuilding;
            if (b == null) return;
            string reason = b.ResearchBlockReason(upgrade);
            if (reason != null) { HUD.Flash(reason); return; }
            b.TryResearch(upgrade);
        }

        public void TrainFromSelected(UnitType type)
        {
            var b = SelectedOwnBuilding;
            if (b == null) return;
            string reason = b.TrainBlockReason(type);
            if (reason != null) { HUD.Flash(reason); return; }
            b.TryQueue(type);
        }

        // ---------- Building placement ----------

        public void StartPlacement(BuildingType type)
        {
            var st = GameData.Buildings[type];
            if (st.Requires.HasValue && !Me.HasCompleted(st.Requires.Value))
            {
                HUD.Flash($"Requires a {GameData.Buildings[st.Requires.Value].Name}");
                return;
            }
            if (!Me.CanAfford(st.CostGold, st.CostWood)) { HUD.Flash("Not enough resources"); return; }

            CancelPlacement();
            PlacingType = type;
            ghost = new GameObject("Placement Ghost");
            Building.BuildModel(ghost.transform, type, Me.Color);
            ghost.transform.rotation = Quaternion.Euler(0f, placeRotated && st.IsWallPiece ? 90f : 0f, 0f);
        }

        /// <summary>Walls and gates: turned 90 degrees? (R while placing.) Remembered between pieces.</summary>
        bool placeRotated;

        void CancelPlacement()
        {
            PlacingType = null;
            if (ghost != null) Destroy(ghost);
            ghost = null;
        }

        void UpdatePlacement(bool overHud)
        {
            if (GameInput.Pressed(GKey.Escape) || GameInput.RightDown) { CancelPlacement(); return; }
            var type = PlacingType.Value;
            var st = GameData.Buildings[type];

            if (st.IsWallPiece && GameInput.Pressed(GKey.R))
            {
                placeRotated = !placeRotated;
                ghost.transform.rotation = Quaternion.Euler(0f, placeRotated ? 90f : 0f, 0f);
            }

            if (GameManager.GroundPointUnderMouse(out var p))
            {
                if (st.IsWallPiece)
                {
                    // Snap to the 1 m grid so wall pieces line up exactly end to end.
                    var size = Building.FootprintOf(type, placeRotated);
                    float hx = size.x * 0.5f, hz = size.z * 0.5f;
                    p = new Vector3(Mathf.Round(p.x - hx) + hx, 0, Mathf.Round(p.z - hz) + hz);
                    ghost.transform.position = p;
                    ghostValid = GameManager.IsFootprintFree(p, new Vector2(hx, hz), true);
                }
                else
                {
                    p = new Vector3(Mathf.Round(p.x * 2f) / 2f, 0, Mathf.Round(p.z * 2f) / 2f); // snap to half-units
                    ghost.transform.position = p;
                    ghostValid = GameManager.IsAreaFree(p, st.Radius);
                }
                var tint = ghostValid ? new Color(0.3f, 1f, 0.3f) : new Color(1f, 0.25f, 0.25f);
                foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.material.color = tint;
            }

            if (GameInput.LeftDown && !overHud)
            {
                if (!ghostValid) { HUD.Flash("Can't build there"); return; }
                if (!Me.TrySpend(st.CostGold, st.CostWood)) { HUD.Flash("Not enough resources"); CancelPlacement(); return; }

                var b = Building.Create(type, Me, ghost.transform.position, complete: false, rotated: st.IsWallPiece && placeRotated);
                foreach (var worker in SelectedUnits.Where(x => x.IsPeasant)) worker.OrderBuild(b);

                // Hold Shift to keep placing more of the same building.
                if (!GameInput.Held(GKey.Shift) || !Me.CanAfford(st.CostGold, st.CostWood)) CancelPlacement();
            }
        }
    }
}
