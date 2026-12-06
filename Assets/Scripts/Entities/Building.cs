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
        public float BuildProgress01 => Stats.BuildTime <= 0 ? 1f : Mathf.Clamp01(buildProgress / Stats.BuildTime);

        public override string DisplayName => IsComplete ? Stats.Name : $"{Stats.Name} (under construction)";

        float buildProgress;
        readonly List<UnitType> queue = new List<UnitType>();
        float trainTimer;
        float attackTimer;
        Transform model;
        bool blocksGrid;

        public Vector3? RallyPoint { get; set; }

        /// <summary>Has the human player ever spotted this (enemy) building? Then it stays on the map.</summary>
        public bool SeenByPlayer { get; set; }
        public int QueueCount => queue.Count;
        public IReadOnlyList<UnitType> Queue => queue;
        public float TrainProgress01 => queue.Count == 0 ? 0f : trainTimer / GameData.Units[queue[0]].TrainTime;

        // ---------- Creation ----------

        public static Building Create(BuildingType type, Faction faction, Vector3 position, bool complete)
        {
            var go = new GameObject($"{faction.Name} {type}");
            go.transform.position = new Vector3(position.x, 0f, position.z);
            var b = go.AddComponent<Building>();
            b.Setup(type, faction, complete);
            return b;
        }

        void Setup(BuildingType type, Faction faction, bool complete)
        {
            Type = type;
            Stats = GameData.Buildings[type];
            InitEntity(faction, Stats.MaxHealth, Stats.Radius);
            faction.Buildings.Add(this);

            var box = gameObject.AddComponent<BoxCollider>();
            box.size = Stats.Size;
            box.center = new Vector3(0, Stats.Size.y * 0.5f, 0);

            NavGrid.AddRect(transform.position, Stats.Size.x * 0.5f, Stats.Size.z * 0.5f, +1);
            blocksGrid = true;

            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            BuildModel(model, type, faction.Color);

            if (complete) Finish();
            else
            {
                Health = MaxHealth * 0.1f;
                UpdateModelScale();
            }
        }

        /// <summary>Placeholder art from boxes and cylinders. Also used for the placement ghost.</summary>
        public static void BuildModel(Transform parent, BuildingType type, Color c)
        {
            var s = GameData.Buildings[type].Size;
            var stone = new Color(0.62f, 0.6f, 0.56f);
            var wood = new Color(0.5f, 0.35f, 0.2f);
            var roof = Shapes.Darker(c, 0.7f);
            switch (type)
            {
                case BuildingType.Keep:
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, s.y * 0.5f, 0), s, stone);
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, s.y + 1.2f, 0), new Vector3(2.5f, 2.4f, 2.5f), stone);
                    foreach (var corner in new[] { new Vector3(1, 0, 1), new Vector3(-1, 0, 1), new Vector3(1, 0, -1), new Vector3(-1, 0, -1) })
                        Shapes.Part(PrimitiveType.Cylinder, parent, new Vector3(corner.x * s.x * 0.5f, s.y * 0.6f, corner.z * s.z * 0.5f), new Vector3(1.2f, s.y * 0.6f, 1.2f), stone);
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, s.y + 3.2f, 0), new Vector3(0.1f, 1.6f, 0.1f), wood); // flag pole
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0.45f, s.y + 3.6f, 0), new Vector3(0.8f, 0.5f, 0.05f), c); // banner
                    break;
                case BuildingType.Barracks:
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, s.y * 0.5f, 0), s, wood);
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, s.y + 0.4f, 0), new Vector3(s.x + 0.2f, 0.8f, s.z + 0.2f), roof);
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, 0.7f, s.z * 0.5f), new Vector3(1.2f, 1.4f, 0.1f), Shapes.Darker(wood)); // door
                    break;
                case BuildingType.Stable:
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, s.y * 0.5f, 0), s, new Color(0.6f, 0.45f, 0.25f));
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, s.y + 0.3f, 0), new Vector3(s.x + 0.3f, 0.6f, s.z + 0.3f), roof);
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, 0.5f, s.z * 0.5f + 0.6f), new Vector3(s.x, 1f, 0.1f), wood); // fence
                    break;
                case BuildingType.Watchtower:
                    Shapes.Part(PrimitiveType.Cylinder, parent, new Vector3(0, s.y * 0.5f, 0), new Vector3(s.x, s.y * 0.5f, s.z), stone);
                    Shapes.Part(PrimitiveType.Cube, parent, new Vector3(0, s.y + 0.3f, 0), new Vector3(s.x + 0.6f, 0.6f, s.z + 0.6f), roof);
                    break;
            }
        }

        protected override void OnEnable() { base.OnEnable(); Active.Add(this); }

        protected override void OnDisable()
        {
            base.OnDisable();
            Active.Remove(this);
            if (Faction != null) Faction.Buildings.Remove(this);
            if (blocksGrid)
            {
                NavGrid.AddRect(transform.position, Stats.Size.x * 0.5f, Stats.Size.z * 0.5f, -1);
                blocksGrid = false;
            }
        }

        /// <summary>Distance from a point to the edge of this building's square footprint.</summary>
        public override float SurfaceDistance(Vector3 point)
        {
            float dx = Mathf.Max(Mathf.Abs(point.x - Position.x) - Stats.Size.x * 0.5f, 0f);
            float dz = Mathf.Max(Mathf.Abs(point.z - Position.z) - Stats.Size.z * 0.5f, 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // ---------- Construction ----------

        public void AddBuildProgress(float seconds)
        {
            if (IsComplete || !IsAlive) return;
            buildProgress += seconds;
            Health = Mathf.Min(MaxHealth, Health + MaxHealth * 0.9f * seconds / Stats.BuildTime);
            UpdateModelScale();
            if (buildProgress >= Stats.BuildTime) Finish();
        }

        void Finish()
        {
            IsComplete = true;
            buildProgress = Stats.BuildTime;
            UpdateModelScale();
        }

        void UpdateModelScale()
        {
            if (model != null) model.localScale = new Vector3(1f, Mathf.Lerp(0.12f, 1f, BuildProgress01), 1f);
        }

        // ---------- Training ----------

        public bool CanTrain(UnitType type) => System.Array.IndexOf(Stats.Trains, type) >= 0;

        /// <summary>Why a unit cannot be queued right now, or null if it can.</summary>
        public string TrainBlockReason(UnitType type)
        {
            if (!IsComplete) return "Not finished";
            if (!CanTrain(type)) return "Can't train here";
            if (queue.Count >= MaxQueue) return "Queue full";
            if (Faction.Population >= GameData.PopulationCap) return "Population cap reached";
            var st = GameData.Units[type];
            if (!Faction.CanAfford(st.CostGold, st.CostWood)) return "Not enough resources";
            return null;
        }

        public bool TryQueue(UnitType type)
        {
            if (TrainBlockReason(type) != null) return false;
            var st = GameData.Units[type];
            Faction.TrySpend(st.CostGold, st.CostWood);
            queue.Add(type);
            return true;
        }

        public void CancelLast()
        {
            if (queue.Count == 0) return;
            var type = queue[queue.Count - 1];
            queue.RemoveAt(queue.Count - 1);
            var st = GameData.Units[type];
            Faction.Refund(st.CostGold, st.CostWood);
            if (queue.Count == 0) trainTimer = 0f;
        }

        void Update()
        {
            if (!IsComplete || !IsAlive || GameManager.Instance == null || GameManager.Instance.IsGameOver) return;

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

            if (Stats.Damage > 0f) UpdateTower();
        }

        void SpawnUnit(UnitType type)
        {
            Vector3 toward = RallyPoint ?? Vector3.zero; // default: walk out toward the middle of the map
            Vector3 dir = toward - Position; dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();
            var unit = Unit.Create(type, Faction, Position + dir * (Radius + 1.2f));
            if (RallyPoint.HasValue) unit.OrderMove(RallyPoint.Value);
            else if (unit.IsPeasant && GameManager.Instance != null)
            {
                // New peasants get to work on their own at the nearest resource.
                var node = ResourceNode.FindNearest(ResourceType.Gold, unit.Position, 25f)
                           ?? ResourceNode.FindNearest(ResourceType.Wood, unit.Position, 25f);
                if (node != null) unit.OrderGather(node);
            }
        }

        void UpdateTower()
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer > 0f) return;
            var target = FindNearestEnemy(Stats.Range);
            if (target == null) return;
            attackTimer = Stats.AttackCooldown;
            Projectile.Fire(Position + Vector3.up * Stats.Size.y, target, Stats.Damage, this, Faction.Color);
        }
    }
}
