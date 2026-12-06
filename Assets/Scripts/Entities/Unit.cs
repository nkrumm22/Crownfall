using UnityEngine;

namespace Crownfall
{
    public enum UnitOrder { Idle, Move, AttackMove, Attack, Gather, ReturnCargo, Build }

    /// <summary>
    /// A unit that walks around the map. It follows one order at a time
    /// (move, attack, gather, build...) and works it out frame by frame in Update().
    /// </summary>
    public class Unit : Entity
    {
        public UnitType Type { get; private set; }
        public UnitStats Stats { get; private set; }
        public UnitOrder Order { get; private set; } = UnitOrder.Idle;

        public override string DisplayName => Stats.Name;

        // Order data
        Vector3 moveTarget;
        Entity attackTarget;
        ResourceNode gatherNode;
        Building buildTarget;
        float attackTimer;
        float gatherTimer;

        // What a peasant is carrying back to the Keep
        public ResourceType CarryType { get; private set; }
        public int CarryAmount { get; private set; }
        GameObject carryVisual;

        public ResourceNode GatherNode => gatherNode;
        public Building BuildTarget => buildTarget;
        public bool IsPeasant => Type == UnitType.Peasant;
        public bool IsMilitary => Type != UnitType.Peasant;
        public bool IsIdle => Order == UnitOrder.Idle;

        // ---------- Creation ----------

        public static Unit Create(UnitType type, Faction faction, Vector3 position)
        {
            var go = new GameObject($"{faction.Name} {type}");
            go.transform.position = new Vector3(position.x, 0f, position.z);
            var unit = go.AddComponent<Unit>();
            unit.Setup(type, faction);
            return unit;
        }

        void Setup(UnitType type, Faction faction)
        {
            Type = type;
            Stats = GameData.Units[type];
            InitEntity(faction, Stats.MaxHealth, Stats.Radius);
            faction.Units.Add(this);
            BuildVisual(faction.Color);
            moveTarget = transform.position;
        }

        void BuildVisual(Color c)
        {
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = Radius;
            col.height = 2f;
            col.center = new Vector3(0, 1f, 0);

            var skin = new Color(0.95f, 0.8f, 0.65f);
            switch (Type)
            {
                case UnitType.Peasant:
                    Shapes.Part(PrimitiveType.Capsule, transform, new Vector3(0, 0.75f, 0), new Vector3(0.55f, 0.75f, 0.55f), Shapes.Darker(c, 0.8f));
                    Shapes.Part(PrimitiveType.Sphere, transform, new Vector3(0, 1.65f, 0), Vector3.one * 0.4f, skin);
                    Shapes.Part(PrimitiveType.Cylinder, transform, new Vector3(0.35f, 0.9f, 0.1f), new Vector3(0.06f, 0.5f, 0.06f), new Color(0.5f, 0.35f, 0.2f)); // tool handle
                    break;
                case UnitType.Spearman:
                    Shapes.Part(PrimitiveType.Capsule, transform, new Vector3(0, 0.9f, 0), new Vector3(0.7f, 0.9f, 0.7f), c);
                    Shapes.Part(PrimitiveType.Sphere, transform, new Vector3(0, 1.95f, 0), Vector3.one * 0.45f, new Color(0.6f, 0.6f, 0.65f)); // helmet
                    Shapes.Part(PrimitiveType.Cylinder, transform, new Vector3(0.4f, 1.3f, 0.2f), new Vector3(0.06f, 1.2f, 0.06f), new Color(0.45f, 0.3f, 0.15f)); // spear
                    Shapes.Part(PrimitiveType.Cube, transform, new Vector3(-0.38f, 1.0f, 0.15f), new Vector3(0.1f, 0.7f, 0.5f), Shapes.Darker(c)); // shield
                    break;
                case UnitType.Archer:
                    Shapes.Part(PrimitiveType.Capsule, transform, new Vector3(0, 0.85f, 0), new Vector3(0.6f, 0.85f, 0.6f), c);
                    Shapes.Part(PrimitiveType.Sphere, transform, new Vector3(0, 1.85f, 0), Vector3.one * 0.42f, new Color(0.25f, 0.4f, 0.2f)); // hood
                    Shapes.Part(PrimitiveType.Cube, transform, new Vector3(0.35f, 1.1f, 0.2f), new Vector3(0.05f, 1.0f, 0.12f), new Color(0.45f, 0.3f, 0.15f)); // bow
                    break;
                case UnitType.Knight:
                    Shapes.Part(PrimitiveType.Cube, transform, new Vector3(0, 0.8f, 0), new Vector3(0.7f, 0.7f, 1.6f), new Color(0.4f, 0.28f, 0.18f)); // horse
                    Shapes.Part(PrimitiveType.Cube, transform, new Vector3(0, 1.15f, 0.85f), new Vector3(0.4f, 0.6f, 0.5f), new Color(0.4f, 0.28f, 0.18f)); // horse head
                    Shapes.Part(PrimitiveType.Capsule, transform, new Vector3(0, 1.6f, -0.1f), new Vector3(0.55f, 0.55f, 0.55f), c); // rider
                    Shapes.Part(PrimitiveType.Sphere, transform, new Vector3(0, 2.25f, -0.1f), Vector3.one * 0.38f, new Color(0.75f, 0.75f, 0.8f)); // helmet
                    Shapes.Part(PrimitiveType.Cylinder, transform, new Vector3(0.35f, 1.7f, 0.6f), new Vector3(0.06f, 0.9f, 0.06f), new Color(0.7f, 0.7f, 0.75f)); // lance
                    break;
            }
        }

        public static readonly System.Collections.Generic.List<Unit> Active = new System.Collections.Generic.List<Unit>();

        protected override void OnEnable() { base.OnEnable(); Active.Add(this); }

        protected override void OnDisable()
        {
            base.OnDisable();
            Active.Remove(this);
            if (Faction != null) Faction.Units.Remove(this);
        }

        // ---------- Orders (called by the player controller and the AI) ----------

        public void OrderIdle() { Order = UnitOrder.Idle; attackTarget = null; }

        public void OrderMove(Vector3 point)
        {
            Order = UnitOrder.Move; moveTarget = point; attackTarget = null;
        }

        /// <summary>Walk to a point, but fight any enemy met on the way.</summary>
        public void OrderAttackMove(Vector3 point)
        {
            if (IsPeasant) { OrderMove(point); return; }
            Order = UnitOrder.AttackMove; moveTarget = point; attackTarget = null;
        }

        public void OrderAttack(Entity target)
        {
            if (target == null || !IsEnemyOf(target)) return;
            Order = UnitOrder.Attack; attackTarget = target;
        }

        public void OrderGather(ResourceNode node)
        {
            if (!IsPeasant || node == null) return;
            if (CarryAmount > 0 && CarryType != node.Type) CarryAmount = 0; // switched resource: drop the old load
            gatherNode = node;
            Order = CarryAmount >= GameData.PeasantCarryAmount ? UnitOrder.ReturnCargo : UnitOrder.Gather;
            UpdateCarryVisual();
        }

        public void OrderBuild(Building building)
        {
            if (!IsPeasant || building == null || building.IsComplete) return;
            buildTarget = building;
            Order = UnitOrder.Build;
        }

        public void OrderReturnCargo()
        {
            if (CarryAmount > 0) Order = UnitOrder.ReturnCargo;
        }

        // ---------- Per-frame behaviour ----------

        void Update()
        {
            if (!IsAlive || GameManager.Instance == null || GameManager.Instance.IsGameOver) return;
            attackTimer -= Time.deltaTime;

            switch (Order)
            {
                case UnitOrder.Idle: UpdateIdle(); break;
                case UnitOrder.Move:
                    if (MoveTowards(moveTarget, 0.2f)) Order = UnitOrder.Idle;
                    break;
                case UnitOrder.AttackMove: UpdateAttackMove(); break;
                case UnitOrder.Attack:
                    if (attackTarget == null || !attackTarget.IsAlive) { Order = UnitOrder.Idle; attackTarget = null; }
                    else Engage(attackTarget);
                    break;
                case UnitOrder.Gather: UpdateGather(); break;
                case UnitOrder.ReturnCargo: UpdateReturnCargo(); break;
                case UnitOrder.Build: UpdateBuild(); break;
            }

            SeparateFromNeighbours();
        }

        void UpdateIdle()
        {
            if (!Stats.AutoAcquire) return;
            var enemy = FindNearestEnemy(Stats.Sight);
            if (enemy != null)
            {
                // Chase it, then come back to idle when it is dead.
                Order = UnitOrder.Attack;
                attackTarget = enemy;
            }
        }

        void UpdateAttackMove()
        {
            if (attackTarget == null || !attackTarget.IsAlive || EdgeDistanceTo(attackTarget) > Stats.Sight * 1.5f)
                attackTarget = FindNearestEnemy(Stats.Sight);

            if (attackTarget != null) Engage(attackTarget);
            else if (MoveTowards(moveTarget, 0.5f)) Order = UnitOrder.Idle;
        }

        /// <summary>Walk into range of the target and hit it when the cooldown allows.</summary>
        void Engage(Entity target)
        {
            float dist = EdgeDistanceTo(target);
            if (dist > Stats.Range)
            {
                MoveTowards(target.Position, 0f, target);
                return;
            }
            Face(target.Position);
            if (attackTimer <= 0f)
            {
                attackTimer = Stats.AttackCooldown;
                if (Stats.Ranged)
                    Projectile.Fire(Position + Vector3.up * 1.4f, target, Stats.Damage, this, Faction.Color);
                else
                    target.TakeDamage(Stats.Damage, this);
            }
        }

        void UpdateGather()
        {
            if (CarryAmount >= GameData.PeasantCarryAmount) { Order = UnitOrder.ReturnCargo; return; }

            if (gatherNode == null || gatherNode.IsDepleted)
            {
                var type = gatherNode != null ? gatherNode.Type : CarryType;
                gatherNode = ResourceNode.FindNearest(type, Position, 25f);
                if (gatherNode == null)
                {
                    if (CarryAmount > 0) Order = UnitOrder.ReturnCargo; else Order = UnitOrder.Idle;
                    return;
                }
            }

            float dist = FlatDistance(Position, gatherNode.Position) - Radius - gatherNode.Radius;
            if (dist > 0.4f)
            {
                MoveTowards(gatherNode.Position, 0f, null, gatherNode.Radius);
                return;
            }

            Face(gatherNode.Position);
            gatherTimer += Time.deltaTime;
            if (gatherTimer >= GameData.PeasantGatherTime)
            {
                gatherTimer = 0f;
                int got = gatherNode.Take(1);
                if (got > 0)
                {
                    if (CarryType != gatherNode.Type) CarryAmount = 0;
                    CarryType = gatherNode.Type;
                    CarryAmount += got;
                    UpdateCarryVisual();
                }
            }
        }

        void UpdateReturnCargo()
        {
            var dropOff = Faction.NearestDropOff(Position);
            if (dropOff == null || CarryAmount <= 0) { Order = UnitOrder.Idle; return; }

            if (EdgeDistanceTo(dropOff) > 0.5f)
            {
                MoveTowards(dropOff.Position, 0f, dropOff);
                return;
            }

            Faction.AddResource(CarryType, CarryAmount);
            CarryAmount = 0;
            UpdateCarryVisual();
            // Go straight back to work.
            Order = gatherNode != null && !gatherNode.IsDepleted ? UnitOrder.Gather : UnitOrder.Idle;
            if (Order == UnitOrder.Idle)
            {
                gatherNode = ResourceNode.FindNearest(CarryType, Position, 30f);
                if (gatherNode != null) Order = UnitOrder.Gather;
            }
        }

        void UpdateBuild()
        {
            if (buildTarget == null || !buildTarget.IsAlive || buildTarget.IsComplete)
            {
                // Done building. If we were gathering before, go back to it.
                Order = gatherNode != null && !gatherNode.IsDepleted ? UnitOrder.Gather : UnitOrder.Idle;
                buildTarget = null;
                return;
            }
            if (EdgeDistanceTo(buildTarget) > 0.5f)
            {
                MoveTowards(buildTarget.Position, 0f, buildTarget);
                return;
            }
            Face(buildTarget.Position);
            buildTarget.AddBuildProgress(Time.deltaTime);
        }

        protected override void OnDamaged(Entity attacker)
        {
            // Fight back if we were just standing around.
            if (attacker == null || !attacker.IsAlive) return;
            if (Order == UnitOrder.Idle)
            {
                Order = UnitOrder.Attack;
                attackTarget = attacker;
            }
        }

        // ---------- Movement ----------

        /// <summary>
        /// Step toward a point. Returns true once we are within stopDistance.
        /// "ignore" is the building we are walking up to (so we do not get pushed away from it).
        /// </summary>
        bool MoveTowards(Vector3 target, float stopDistance, Entity ignore = null, float targetRadius = 0f)
        {
            Vector3 pos = transform.position;
            Vector3 to = target - pos; to.y = 0f;
            float dist = to.magnitude - targetRadius;
            if (dist <= stopDistance) return true;

            Vector3 dir = to.normalized;
            float step = Mathf.Min(Stats.Speed * Time.deltaTime, dist);
            Vector3 next = pos + dir * step;
            next = PushOutOfObstacles(next, ignore);
            next.y = 0f;
            next = GameManager.ClampToMap(next);
            transform.position = next;
            Face(target);
            return false;
        }

        /// <summary>Very simple obstacle avoidance: never stand inside a building or resource.</summary>
        Vector3 PushOutOfObstacles(Vector3 p, Entity ignore)
        {
            foreach (var b in Building.Active)
            {
                if (b == null || b == ignore) continue;
                p = PushOut(p, b.Position, b.Radius * 0.95f + Radius);
            }
            foreach (var n in ResourceNode.All)
            {
                if (n == null || n == gatherNode) continue;
                p = PushOut(p, n.Position, n.Radius + Radius);
            }
            return p;
        }

        static Vector3 PushOut(Vector3 p, Vector3 center, float minDist)
        {
            Vector3 d = p - center; d.y = 0f;
            float m = d.magnitude;
            if (m >= minDist) return p;
            if (m < 0.001f) d = Vector3.right; else d /= m;
            return new Vector3(center.x, p.y, center.z) + d * minDist;
        }

        /// <summary>Keeps units from stacking on the exact same spot.</summary>
        void SeparateFromNeighbours()
        {
            Vector3 push = Vector3.zero;
            foreach (var other in Unit.Active)
            {
                if (other == this || other == null) continue;
                Vector3 d = transform.position - other.transform.position; d.y = 0f;
                float min = Radius + other.Radius;
                float m = d.magnitude;
                if (m < min && m > 0.0001f) push += d / m * (min - m);
                else if (m <= 0.0001f) push += new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)) * 0.05f;
            }
            if (push != Vector3.zero)
                transform.position = GameManager.ClampToMap(transform.position + push * Mathf.Min(1f, 8f * Time.deltaTime));
        }

        void Face(Vector3 point)
        {
            Vector3 d = point - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 12f * Time.deltaTime);
        }

        void UpdateCarryVisual()
        {
            if (CarryAmount > 0 && carryVisual == null)
                carryVisual = Shapes.Part(PrimitiveType.Cube, transform, new Vector3(0, 1.1f, -0.35f), Vector3.one * 0.3f, Color.white);
            if (carryVisual != null)
            {
                carryVisual.SetActive(CarryAmount > 0);
                Shapes.Paint(carryVisual, CarryType == ResourceType.Gold ? new Color(1f, 0.85f, 0.1f) : new Color(0.45f, 0.3f, 0.15f));
            }
        }
    }
}
