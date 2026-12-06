using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// A structure. Starts as a foundation that peasants build up, then can train
    /// units (Keep, Barracks, Stable) or shoot at enemies (Watchtower).
    /// </summary>
    public class Building : Entity
    {
        public const int MaxQueue = 5;
        public static readonly List<Building> Active = new List<Building>();

        public BuildingType Type { get; private set; }
        public BuildingStats Stats { get; private set; }
        public bool IsComplete { get; private set; }
        /// <summary>How tall the model currently is (0.12 for a fresh foundation, 1 when finished).</summary>
        public float BuildProgress01Visual => Mathf.Lerp(0.12f, 1f, BuildProgress01);
        public float BuildProgress01 => Stats.BuildTime <= 0 ? 1f : Mathf.Clamp01(buildProgress / Stats.BuildTime);

        public override string DisplayName => IsComplete ? Stats.Name : $"{Stats.Name} (under construction)";

        float buildProgress;
        readonly List<UnitType> queue = new List<UnitType>();
        float trainTimer;
        float attackTimer;
        Transform model;
        bool blocksGrid;

        public Vector3? RallyPoint { get; set; }

        /// <summary>The footprint on the ground (x, height, z). Swapped x/z when a wall or gate is turned.</summary>
        public Vector3 Size { get; private set; }
        public bool Rotated { get; private set; }
        public bool IsGate => Type == BuildingType.Gate;
        public bool IsWallPiece => Stats.IsWallPiece;
        Transform doorLeft, doorRight;
        float doorOpen;

        /// <summary>For farms: the field that peasants harvest food from.</summary>
        public ResourceNode FoodNode { get; private set; }

        /// <summary>Has the human player ever spotted this (enemy) building? Then it stays on the map.</summary>
        public bool SeenByPlayer { get; set; }
        public int QueueCount => queue.Count;
        public IReadOnlyList<UnitType> Queue => queue;
        public float TrainProgress01 => queue.Count == 0 ? 0f : trainTimer / GameData.Units[queue[0]].TrainTime;

        // ---------- Creation ----------

        /// <summary>The footprint of a building type, turned 90 degrees if "rotated".</summary>
        public static Vector3 FootprintOf(BuildingType type, bool rotated)
        {
            var s = GameData.Buildings[type].Size;
            return rotated ? new Vector3(s.z, s.y, s.x) : s;
        }

        public static Building Create(BuildingType type, Faction faction, Vector3 position, bool complete, bool rotated = false)
        {
            var go = new GameObject($"{faction.Name} {type}");
            go.transform.position = new Vector3(position.x, 0f, position.z);
            var b = go.AddComponent<Building>();
            b.Setup(type, faction, complete, rotated);
            return b;
        }

        void Setup(BuildingType type, Faction faction, bool complete, bool rotated)
        {
            Type = type;
            Stats = GameData.Buildings[type];
            Rotated = rotated && Stats.IsWallPiece;
            Size = FootprintOf(type, Rotated);
            InitEntity(faction, Stats.MaxHealth, Stats.Radius);
            faction.Buildings.Add(this);

            var box = gameObject.AddComponent<BoxCollider>();
            box.size = Size;
            box.center = new Vector3(0, Size.y * 0.5f, 0);

            // Gates are solid for enemies but open for their owner, so they go in their own layer of the grid.
            if (IsGate) NavGrid.SetGate(transform.position, Size.x * 0.5f, Size.z * 0.5f, faction.Id + 1);
            else NavGrid.AddRect(transform.position, Size.x * 0.5f, Size.z * 0.5f, +1);
            blocksGrid = true;

            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            if (Rotated) model.localRotation = Quaternion.Euler(0f, 90f, 0f);
            BuildModel(model, type, faction.Color);
            doorLeft = model.Find("DoorLeft");
            doorRight = model.Find("DoorRight");

            if (Stats.IsFarm) FoodNode = ResourceNode.CreateFarmField(this);

            if (complete) Finish();
            else
            {
                Health = MaxHealth * 0.1f;
                UpdateModelScale();
            }
        }

        /// <summary>The building's low-poly model. Also used for the placement ghost.</summary>
        public static void BuildModel(Transform parent, BuildingType type, Color c) => Models.BuildBuilding(type, c, parent);

        protected override void OnEnable() { base.OnEnable(); Active.Add(this); }

        protected override void OnDisable()
        {
            base.OnDisable();
            Active.Remove(this);
            if (Faction != null) Faction.Buildings.Remove(this);
            if (researching.HasValue) { Faction?.CancelResearch(researching.Value); researching = null; }
            if (blocksGrid)
            {
                if (IsGate) NavGrid.SetGate(transform.position, Size.x * 0.5f, Size.z * 0.5f, 0);
                else NavGrid.AddRect(transform.position, Size.x * 0.5f, Size.z * 0.5f, -1);
                blocksGrid = false;
            }
        }

        /// <summary>Half the width and depth of the footprint (x, z).</summary>
        public Vector2 HalfExtents => new Vector2(Size.x * 0.5f, Size.z * 0.5f);

        /// <summary>Distance from a point to the edge of this building's square footprint.</summary>
        public override float SurfaceDistance(Vector3 point)
        {
            float dx = Mathf.Max(Mathf.Abs(point.x - Position.x) - Size.x * 0.5f, 0f);
            float dz = Mathf.Max(Mathf.Abs(point.z - Position.z) - Size.z * 0.5f, 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // ---------- Construction ----------

        public void AddBuildProgress(float seconds)
        {
            if (IsComplete || !IsAlive) return;
            buildProgress += seconds;
            Health = Mathf.Min(MaxHealth, Health + MaxHealth * 0.9f * seconds / Stats.BuildTime);
            UpdateModelScale();
            if (buildProgress >= Stats.BuildTime)
            {
                Finish();
                Fx.Dust(Position, Mathf.Max(HalfExtents.x, HalfExtents.y), 18);
                if (Faction.IsPlayer) SoundManager.PlayUI(SoundId.Complete, 0.7f);
            }
        }

        protected override void Die()
        {
            Fx.Collapse(this);
            SoundManager.PlayAt(SoundId.Collapse, Position, 1f, 0.2f);
            base.Die();
        }

        void Finish()
        {
            IsComplete = true;
            buildProgress = Stats.BuildTime;
            UpdateModelScale();
        }

        void UpdateModelScale()
        {
            if (model != null) model.localScale = new Vector3(1f, BuildProgress01Visual, 1f);
        }

        // ---------- Training ----------

        public bool CanTrain(UnitType type) => System.Array.IndexOf(Stats.Trains, type) >= 0;

        /// <summary>Why a unit cannot be queued right now, or null if it can.</summary>
        public string TrainBlockReason(UnitType type)
        {
            if (!IsComplete) return "Not finished";
            if (!CanTrain(type)) return "Can't train here";
            if (type == UnitType.Lord && Faction.HasLord) return "Your house already has a Lord";
            if (queue.Count >= MaxQueue) return "Queue full";
            if (Faction.Population >= GameData.PopulationCap) return "Population cap reached";
            var st = GameData.Units[type];
            if (!Faction.CanAfford(st.CostGold, st.CostWood, st.CostFood)) return "Not enough resources";
            return null;
        }

        public bool TryQueue(UnitType type)
        {
            if (TrainBlockReason(type) != null) return false;
            var st = GameData.Units[type];
            Faction.TrySpend(st.CostGold, st.CostWood, st.CostFood);
            queue.Add(type);
            return true;
        }

        public void CancelLast()
        {
            if (queue.Count == 0) return;
            var type = queue[queue.Count - 1];
            queue.RemoveAt(queue.Count - 1);
            var st = GameData.Units[type];
            Faction.Refund(st.CostGold, st.CostWood, st.CostFood);
            if (queue.Count == 0) trainTimer = 0f;
        }

        void Update()
        {
            if (!IsComplete || !IsAlive || GameManager.Instance == null || GameManager.Instance.IsGameOver) return;
            if (IsGate) UpdateDoors();

            if (queue.Count > 0)
            {
                trainTimer += Time.deltaTime;
                if (trainTimer >= GameData.Units[queue[0]].TrainTime)
                {
                    trainTimer = 0f;
                    var type = queue[0];
                    queue.RemoveAt(0);
                    SpawnUnit(type);
                }
            }

            if (researching.HasValue)
            {
                researchTimer += Time.deltaTime;
                if (researchTimer >= GameData.Upgrades[researching.Value].ResearchTime)
                {
                    var done = researching.Value;
                    researching = null;
                    researchTimer = 0f;
                    Faction.FinishResearch(done);
                    if (Faction.IsPlayer) HUD.Flash($"Research complete: {GameData.Upgrades[done].Name}", SoundId.Complete);
                }
            }

            if (Stats.Damage > 0f) UpdateTower();
        }

        // ---------- Research ----------

        UpgradeType? researching;
        float researchTimer;
        public UpgradeType? Researching => researching;
        public float ResearchProgress01 => researching.HasValue ? researchTimer / GameData.Upgrades[researching.Value].ResearchTime : 0f;

        public bool CanResearch(UpgradeType u) => System.Array.IndexOf(Stats.Researches, u) >= 0;

        /// <summary>Why an upgrade can't be started right now, or null if it can.</summary>
        public string ResearchBlockReason(UpgradeType u)
        {
            if (!IsComplete) return "Not finished";
            if (!CanResearch(u)) return "Can't research here";
            if (Faction.HasUpgrade(u)) return "Already researched";
            if (Faction.IsResearching(u)) return "Already being researched";
            if (researching.HasValue) return "Already researching something";
            var st = GameData.Upgrades[u];
            if (!Faction.CanAfford(st.CostGold, st.CostWood, st.CostFood)) return "Not enough resources";
            return null;
        }

        public bool TryResearch(UpgradeType u)
        {
            if (ResearchBlockReason(u) != null) return false;
            var st = GameData.Upgrades[u];
            Faction.TrySpend(st.CostGold, st.CostWood, st.CostFood);
            Faction.StartResearch(u);
            researching = u;
            researchTimer = 0f;
            return true;
        }

        public void CancelResearch()
        {
            if (!researching.HasValue) return;
            var st = GameData.Upgrades[researching.Value];
            Faction.Refund(st.CostGold, st.CostWood, st.CostFood);
            Faction.CancelResearch(researching.Value);
            researching = null;
            researchTimer = 0f;
        }

        void SpawnUnit(UnitType type)
        {
            Vector3 toward = RallyPoint ?? Vector3.zero; // default: walk out toward the middle of the map
            Vector3 dir = toward - Position; dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();
            var unit = Unit.Create(type, Faction, Position + dir * (Radius + 1.2f));
            Faction.UnitsTrained++;
            if (Faction.IsPlayer) SoundManager.PlayUI(SoundId.UnitReady, 0.45f, 0.5f);
            if (RallyPoint.HasValue) unit.OrderMove(RallyPoint.Value);
            else if (unit.IsPeasant && GameManager.Instance != null)
            {
                // New peasants get to work on their own at the nearest resource.
                var node = ResourceNode.FindNearest(ResourceType.Gold, unit.Position, 25f, Faction)
                           ?? ResourceNode.FindNearest(ResourceType.Wood, unit.Position, 25f, Faction);
                if (node != null) unit.OrderGather(node);
            }
        }

        /// <summary>Gates swing open when one of the owner's units comes close.</summary>
        void UpdateDoors()
        {
            if (doorLeft == null || doorRight == null) return;
            bool friendNear = false;
            foreach (var u in Faction.Units)
                if (u != null && SurfaceDistance(u.Position) < 2.5f) { friendNear = true; break; }
            doorOpen = Mathf.MoveTowards(doorOpen, friendNear ? 1f : 0f, Time.deltaTime * 2.5f);
            doorLeft.localRotation = Quaternion.Euler(0f, -100f * doorOpen, 0f);
            doorRight.localRotation = Quaternion.Euler(0f, 100f * doorOpen, 0f);
        }

        void UpdateTower()
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer > 0f) return;
            bool fletching = Faction.HasUpgrade(UpgradeType.Fletching);
            var target = FindNearestEnemy(Stats.Range + (fletching ? 2f : 0f));
            if (target == null) return;
            attackTimer = Stats.AttackCooldown;
            Projectile.Fire(Position + Vector3.up * Size.y, target, Stats.Damage + (fletching ? 2f : 0f), this, Faction.Color);
        }
    }
}
