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

        public override string DisplayName => Type == UnitType.Lord ? $"Lord of {Faction.Name}" : Stats.Name;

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

        /// <summary>Attack damage after upgrades.</summary>
        public float Damage
        {
            get
            {
                float d = Stats.Damage;
                if (IsMilitary && !Stats.Ranged && Faction.HasUpgrade(UpgradeType.ForgedBlades)) d *= 1.25f;
                if (Type == UnitType.Archer && Faction.HasUpgrade(UpgradeType.Fletching)) d += 2f;
                if (IsRallied) d *= GameData.RallyDamageBonus;
                return d;
            }
        }

        /// <summary>Attack range after upgrades.</summary>
        public float Range => Stats.Range + (Type == UnitType.Archer && Faction.HasUpgrade(UpgradeType.Fletching) ? 2f : 0f);

        protected override float ModifyIncomingDamage(float amount) =>
            IsMilitary && Faction.HasUpgrade(UpgradeType.PlateArmor) ? amount * 0.8f : amount;
        public Building BuildTarget => buildTarget;
        public Entity AttackTarget => attackTarget;
        public bool IsPeasant => Type == UnitType.Peasant;
        public bool IsMilitary => Type != UnitType.Peasant;
        public bool IsIdle => Order == UnitOrder.Idle;
        public bool IsMounted => Type == UnitType.Knight || Type == UnitType.Lord;

        // ---------- Lord abilities ----------

        float rallyUntil = -999f;
        public bool IsRallied => Time.time < rallyUntil;
        public float MoveSpeed => Stats.Speed * (IsRallied ? GameData.RallySpeedBonus : 1f);

        /// <summary>When each ability can next be used (Time.time).</summary>
        public float RallyReadyAt { get; private set; }
        public float SecondWindReadyAt { get; private set; }
        public float RallyCooldownLeft => Mathf.Max(0f, RallyReadyAt - Time.time);
        public float SecondWindCooldownLeft => Mathf.Max(0f, SecondWindReadyAt - Time.time);

        /// <summary>Q: the Lord's battle cry. Nearby soldiers hit harder and move faster for a while.</summary>
        public bool UseRallyCry()
        {
            if (Type != UnitType.Lord || !IsAlive || RallyCooldownLeft > 0f) return false;
            RallyReadyAt = Time.time + GameData.RallyCooldown;
            foreach (var u in Faction.Units)
                if (u != null && u.IsMilitary && FlatDistance(u.Position, Position) <= GameData.RallyRadius)
                {
                    u.rallyUntil = Time.time + GameData.RallyDuration;
                    Fx.Sparks(u.Position + Vector3.up * 2.2f, 4);
                }
            Fx.Dust(Position, GameData.RallyRadius * 0.5f, 24);
            SoundManager.PlayAt(SoundId.Horn, Position, 1f, 0.2f);
            if (animator != null) animator.PlayAction();
            return true;
        }

        /// <summary>E: the Lord steadies the troops. Nearby units recover some health.</summary>
        public bool UseSecondWind()
        {
            if (Type != UnitType.Lord || !IsAlive || SecondWindCooldownLeft > 0f) return false;
            SecondWindReadyAt = Time.time + GameData.SecondWindCooldown;
            foreach (var u in Faction.Units)
                if (u != null && u.IsAlive && FlatDistance(u.Position, Position) <= GameData.SecondWindRadius)
                {
                    u.Heal(u.MaxHealth * GameData.SecondWindHeal);
                    Fx.Chips(u.Position + Vector3.up * 1.5f, new Color(0.5f, 1f, 0.5f), 3);
                }
            SoundManager.PlayAt(SoundId.Complete, Position, 0.9f, 0.2f);
            return true;
        }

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

        UnitAnimator animator;
        float workAnimTimer;

        void BuildVisual(Color c)
        {
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = Radius;
            col.height = 2f;
            col.center = new Vector3(0, 1f, 0);

            var rig = Models.BuildUnit(Type, c, transform);
            if (rig != null)
            {
                animator = gameObject.AddComponent<UnitAnimator>();
                animator.Rig = rig;
            }
        }

        /// <summary>Swing the tool arm every so often while gathering or building.</summary>
        void AnimateWork(Vector3 workPoint, bool building)
        {
            workAnimTimer -= Time.deltaTime;
            if (workAnimTimer > 0f) return;
            workAnimTimer = 0.7f;
            if (animator != null) animator.PlayAction();

            Vector3 at = Vector3.Lerp(Position, workPoint, 0.5f) + Vector3.up * 0.8f;
            if (building) { SoundManager.PlayAt(SoundId.Hammer, at, 0.5f, 0.1f); Fx.Chips(at, new Color(0.6f, 0.45f, 0.28f), 2); }
            else if (gatherNode != null && gatherNode.Type == ResourceType.Wood) { SoundManager.PlayAt(SoundId.Chop, at, 0.5f, 0.1f); Fx.Chips(at, new Color(0.55f, 0.38f, 0.2f), 2); }
            else if (gatherNode != null && gatherNode.Type == ResourceType.Gold) { SoundManager.PlayAt(SoundId.Mine, at, 0.4f, 0.1f); Fx.Chips(at, new Color(1f, 0.82f, 0.2f), 2); }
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
            ResetPath();
        }

        /// <summary>Walk to a point, but fight any enemy met on the way.</summary>
        public void OrderAttackMove(Vector3 point)
        {
            if (IsPeasant) { OrderMove(point); return; }
            Order = UnitOrder.AttackMove; moveTarget = point; attackTarget = null;
            ResetPath();
        }

        public void OrderAttack(Entity target)
        {
            if (target == null || !IsEnemyOf(target)) return;
            Order = UnitOrder.Attack; attackTarget = target;
            ResetPath();
        }

        public void OrderGather(ResourceNode node)
        {
            if (!IsPeasant || node == null) return;
            if (CarryAmount > 0 && CarryType != node.Type) CarryAmount = 0; // switched resource: drop the old load
            gatherNode = node;
            ResetPath();
            Order = CarryAmount >= Faction.CarryCapacity ? UnitOrder.ReturnCargo : UnitOrder.Gather;
            UpdateCarryVisual();
        }

        public void OrderBuild(Building building)
        {
            if (!IsPeasant || building == null || building.IsComplete) return;
            buildTarget = building;
            Order = UnitOrder.Build;
            ResetPath();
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
            NavGrid.Walker = Faction.Id + 1; // our own gates are open to us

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
            NavGrid.Walker = 0;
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
            if (dist > Range)
            {
                MoveTowards(target.Position, 0f, target);
                return;
            }
            Face(target.Position);
            if (attackTimer <= 0f)
            {
                attackTimer = Stats.AttackCooldown;
                if (animator != null) animator.PlayAction();
                if (Stats.Ranged)
                {
                    Projectile.Fire(Position + Vector3.up * 1.4f, target, Damage, this, Faction.Color);
                    SoundManager.PlayAt(SoundId.ArrowShoot, Position, 0.6f, 0.08f);
                }
                else
                {
                    // Hit point: on the target's edge, facing us
                    Vector3 toUs = Position - target.Position; toUs.y = 0f;
                    Vector3 hit = target.Position + toUs.normalized * Mathf.Min(target.Radius, toUs.magnitude) + Vector3.up * 1.2f;
                    float dmg = Damage;
                    // Spears are deadly against horses
                    if (Type == UnitType.Spearman && target is Unit tu && tu.IsMounted) dmg *= 1.5f;
                    target.TakeDamage(dmg, this);
                    if (target is Building) { Fx.Chips(hit, new Color(0.6f, 0.58f, 0.54f), 3); SoundManager.PlayAt(SoundId.Hammer, hit, 0.7f, 0.08f); }
                    else { Fx.Sparks(hit, IsPeasant ? 3 : 6); SoundManager.PlayAt(IsPeasant ? SoundId.Chop : SoundId.SwordHit, hit, 0.8f, 0.06f); }
                }
            }
        }

        void UpdateGather()
        {
            if (CarryAmount >= Faction.CarryCapacity) { Order = UnitOrder.ReturnCargo; return; }

            if (gatherNode == null || gatherNode.IsDepleted)
            {
                var type = gatherNode != null ? gatherNode.Type : CarryType;
                gatherNode = ResourceNode.FindNearest(type, Position, 25f, Faction);
                if (gatherNode == null)
                {
                    if (CarryAmount > 0) Order = UnitOrder.ReturnCargo; else Order = UnitOrder.Idle;
                    return;
                }
            }

            float dist = FlatDistance(Position, gatherNode.Position) - Radius - gatherNode.Radius;
            if (dist > InteractReach)
            {
                bool closestPossible = MoveTowards(gatherNode.Position, 0f, null, gatherNode.Radius);
                if (!closestPossible) return;
                // Couldn't reach this one (e.g. deep inside a forest): switch to the nearest tree we're next to.
                var nearer = gatherNode.Farm != null ? null : ResourceNode.FindNearest(gatherNode.Type, Position, 2.5f, Faction);
                if (nearer != null && nearer != gatherNode) { gatherNode = nearer; ResetPath(); return; }
                // Otherwise we're as close as anyone can get, so start working.
            }

            Face(gatherNode.Position);
            AnimateWork(gatherNode.Position, false);
            gatherTimer += Time.deltaTime;
            if (gatherTimer >= Faction.GatherTime)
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

            if (EdgeDistanceTo(dropOff) > InteractReach)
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
                gatherNode = ResourceNode.FindNearest(CarryType, Position, 30f, Faction);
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
            if (EdgeDistanceTo(buildTarget) > InteractReach)
            {
                MoveTowards(buildTarget.Position, 0f, buildTarget);
                return;
            }
            Face(buildTarget.Position);
            AnimateWork(buildTarget.Position, true);
            buildTarget.AddBuildProgress(Time.deltaTime);
        }

        protected override void Die()
        {
            Fx.Corpse(this);
            SoundManager.PlayAt(SoundId.Death, Position, 0.7f, 0.1f);
            base.Die();
        }

        protected override void OnDamaged(Entity attacker)
        {
            // A little "flinch": the model swells for a split second.
            if (animator != null && animator.Rig != null && animator.Rig.Body != null)
            {
                var tween = animator.Rig.Body.GetComponent<Tween>();
                if (tween == null) tween = animator.Rig.Body.gameObject.AddComponent<Tween>();
                tween.Punch(Vector3.one, 0.12f, 0.15f);
            }

            // Fight back if we were just standing around.
            if (attacker == null || !attacker.IsAlive) return;
            if (Order == UnitOrder.Idle)
            {
                Order = UnitOrder.Attack;
                attackTarget = attacker;
            }
        }

        // ---------- Movement ----------

        /// <summary>How close (edge to edge) a peasant must be to gather, build or drop off.</summary>
        const float InteractReach = 1.0f;

        // Pathfinding state
        readonly System.Collections.Generic.List<Vector3> path = new System.Collections.Generic.List<Vector3>();
        int pathIndex;
        Vector3 pathGoal;
        int pathVersion = -1;
        float repathTimer;
        float stuckTimer;
        Vector3 stuckCheckPos;
        bool isStuck;

        /// <summary>
        /// Step toward a point, following a path around obstacles.
        /// Returns true once we are within stopDistance, or as close as we can get.
        /// "ignore" is the building we are walking up to (so we are not pushed away from it).
        /// </summary>
        bool MoveTowards(Vector3 target, float stopDistance, Entity ignore = null, float targetRadius = 0f)
        {
            Vector3 pos = transform.position;
            Vector3 to = target - pos; to.y = 0f;
            float dist = to.magnitude - targetRadius;
            if (dist <= stopDistance) { path.Clear(); return true; }

            // Re-plan when the target moved, the map changed, or we got stuck.
            repathTimer -= Time.deltaTime;
            TrackStuck();
            bool targetMoved = (target - pathGoal).sqrMagnitude > 2.25f; // more than 1.5 m
            bool mapChanged = pathVersion != NavGrid.Version;
            if (repathTimer <= 0f && (path.Count == 0 || targetMoved || mapChanged || isStuck))
            {
                PlanPath(target);
                repathTimer = 0.35f + Random.Range(0f, 0.15f); // spread the work over several frames
            }
            else if (path.Count == 0)
            {
                path.Add(target); // until the next plan, head straight there
                pathIndex = 0;
            }

            // Pick the current waypoint; skip ones we have reached.
            while (pathIndex < path.Count - 1 && FlatDistance(pos, path[pathIndex]) < 0.4f) pathIndex++;
            Vector3 waypoint = path[Mathf.Min(pathIndex, path.Count - 1)];

            // The target is unreachable (e.g. inside a forest) and we're at the closest spot: call it done.
            bool atLastWaypoint = pathIndex >= path.Count - 1 && FlatDistance(pos, waypoint) < 0.25f;
            if (atLastWaypoint && FlatDistance(waypoint, target) > 0.5f) return true;

            Vector3 dir = waypoint - pos; dir.y = 0f;
            float wpDist = dir.magnitude;
            if (wpDist < 0.001f) return false;
            dir /= wpDist;
            dir = AvoidUnits(dir);

            float step = Mathf.Min(MoveSpeed * Time.deltaTime, wpDist);
            Vector3 next = pos + dir * step;
            next = PushOutOfObstacles(next, ignore);
            next.y = 0f;
            transform.position = GameManager.ClampToMap(next);
            Face(pos + dir);
            return false;
        }

        void PlanPath(Vector3 target)
        {
            pathGoal = target;
            pathVersion = NavGrid.Version;
            pathIndex = 0;
            path.Clear();
            isStuck = false;
            stuckTimer = 0f;
            stuckCheckPos = transform.position;

            // Straight line is clear? Then no need to search.
            if (NavGrid.LineClear(transform.position, target)) { path.Add(target); return; }
            if (!NavGrid.FindPath(transform.position, target, path)) path.Add(target);
        }

        /// <summary>Checked every frame we try to move: did we get anywhere in the last second?</summary>
        void TrackStuck()
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer < 1f) return;
            isStuck = FlatDistance(transform.position, stuckCheckPos) < 0.3f;
            stuckTimer = 0f;
            stuckCheckPos = transform.position;
        }

        /// <summary>Forget the current route so the next move plans a fresh one.</summary>
        void ResetPath()
        {
            path.Clear();
            pathIndex = 0;
            repathTimer = 0f;
            isStuck = false;
        }

        /// <summary>
        /// Steer around units standing in our way (idle soldiers, working peasants) instead of
        /// pushing straight through them.
        /// </summary>
        Vector3 AvoidUnits(Vector3 dir)
        {
            Vector3 steer = Vector3.zero;
            const float lookAhead = 1.8f;
            foreach (var other in Active)
            {
                if (other == this || other == null) continue;
                Vector3 d = other.transform.position - transform.position; d.y = 0f;
                float dist = d.magnitude;
                float min = Radius + other.Radius + 0.2f;
                if (dist > lookAhead + min || dist < 0.001f) continue;
                float ahead = Vector3.Dot(d, dir);
                if (ahead <= 0f) continue; // behind us
                // Units walking the same way as us are not obstacles, just traffic.
                if (other.path.Count > 0 && other.Order != UnitOrder.Idle && Vector3.Dot(other.transform.forward, dir) > 0.7f) continue;
                Vector3 lateral = d - dir * ahead;
                if (lateral.magnitude > min) continue; // we'd pass beside it anyway
                // Turn away from the side the obstacle is on.
                Vector3 right = new Vector3(dir.z, 0, -dir.x);
                float sideSign = Vector3.Dot(lateral, right) > 0f ? -1f : 1f;
                float weight = 1f - Mathf.Clamp01(ahead / (lookAhead + min));
                steer += right * sideSign * weight * 1.5f;
            }
            if (steer == Vector3.zero) return dir;
            Vector3 result = (dir + steer).normalized;
            // Don't steer into a wall.
            return NavGrid.IsWalkable(transform.position + result * 0.6f) ? result : dir;
        }

        /// <summary>Safety net: never end up standing inside a building or resource.</summary>
        Vector3 PushOutOfObstacles(Vector3 p, Entity ignore)
        {
            foreach (var b in Building.Active)
            {
                if (b == null || b == ignore) continue;
                if (b.IsGate && b.Faction == Faction) continue; // we can walk through our own gates
                p = PushOutOfRect(p, b.Position, b.Size.x * 0.5f + Radius, b.Size.z * 0.5f + Radius);
            }
            foreach (var n in ResourceNode.All)
            {
                if (n == null || n == gatherNode || n.Farm != null) continue; // farms are handled as buildings
                p = PushOut(p, n.Position, n.Radius * 0.8f + Radius);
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

        static Vector3 PushOutOfRect(Vector3 p, Vector3 c, float hx, float hz)
        {
            float dx = p.x - c.x, dz = p.z - c.z;
            if (Mathf.Abs(dx) >= hx || Mathf.Abs(dz) >= hz) return p;
            // Inside: leave through the nearest side.
            float px = hx - Mathf.Abs(dx), pz = hz - Mathf.Abs(dz);
            if (px < pz) p.x = c.x + Mathf.Sign(dx == 0 ? 1 : dx) * hx;
            else p.z = c.z + Mathf.Sign(dz == 0 ? 1 : dz) * hz;
            return p;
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
            {
                Vector3 next = GameManager.ClampToMap(transform.position + push * Mathf.Min(1f, 8f * Time.deltaTime));
                // Don't get shoved into a tree or wall (unless we're already stuck in one).
                if (NavGrid.IsWalkable(next) || !NavGrid.IsWalkable(transform.position)) transform.position = next;
            }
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
            {
                carryVisual = Shapes.Part(PrimitiveType.Cube, transform, new Vector3(0, 1.1f, -0.35f), Vector3.one * 0.3f, Color.white);
                carryVisual.GetComponent<Renderer>().enabled = VisibleToPlayer;
            }
            if (carryVisual != null)
            {
                carryVisual.SetActive(CarryAmount > 0);
                Shapes.Paint(carryVisual, CarryType == ResourceType.Gold ? new Color(1f, 0.85f, 0.1f)
                    : CarryType == ResourceType.Wood ? new Color(0.45f, 0.3f, 0.15f) : new Color(0.85f, 0.75f, 0.35f));
            }
        }
    }
}
