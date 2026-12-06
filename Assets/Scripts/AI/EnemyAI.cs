using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// A simple computer opponent. Every second it:
    ///  1. keeps its peasants busy and trains more,
    ///  2. builds a Barracks, Watchtower and Stable,
    ///  3. trains an army,
    ///  4. defends its base when attacked,
    ///  5. sends attack waves at the player, bigger each time.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        [Header("Tuning")]
        public int targetPeasants = 9;
        public float firstAttackTime = 210f;  // seconds before the first wave may leave
        public int firstWaveSize = 6;
        public int waveGrowth = 3;
        public float thinkInterval = 1f;

        Faction me, foe;
        float thinkTimer = 2f;
        int waveSize;
        bool attacking;

        // Build order: the AI works down this list.
        readonly BuildingType[] buildOrder =
        {
            BuildingType.Barracks, BuildingType.Watchtower, BuildingType.Stable,
            BuildingType.Barracks, BuildingType.Watchtower,
        };

        public void Init(Faction self, Faction enemy)
        {
            me = self; foe = enemy;
            waveSize = firstWaveSize;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (me == null || gm == null || gm.IsGameOver) return;
            thinkTimer -= Time.deltaTime;
            if (thinkTimer > 0f) return;
            thinkTimer = thinkInterval;

            ManagePeasants();
            ManageConstruction();
            ManageTraining();
            ManageArmy(gm);
        }

        List<Unit> Peasants => me.Units.Where(u => u.IsPeasant).ToList();
        List<Unit> Army => me.Units.Where(u => u.IsMilitary).ToList();

        // ---------- Economy ----------

        void ManagePeasants()
        {
            var keep = me.Keep;
            var peasants = Peasants;

            // Train more peasants.
            if (keep != null && keep.IsComplete && peasants.Count + keep.QueueCount < targetPeasants && keep.QueueCount < 2)
                keep.TryQueue(UnitType.Peasant);

            // Count who works on what, so we can keep it balanced.
            int onGold = peasants.Count(p => GatherTypeOf(p) == ResourceType.Gold);
            int onWood = peasants.Count(p => GatherTypeOf(p) == ResourceType.Wood);

            foreach (var p in peasants.Where(x => x.IsIdle))
            {
                // Wood matters more early (buildings), gold later (soldiers).
                bool wantWood = onWood <= onGold;
                var type = wantWood ? ResourceType.Wood : ResourceType.Gold;
                var node = ResourceNode.FindNearest(type, keep != null ? keep.Position : p.Position, 40f)
                           ?? ResourceNode.FindNearest(type == ResourceType.Wood ? ResourceType.Gold : ResourceType.Wood, p.Position, 80f);
                if (node == null) continue;
                p.OrderGather(node);
                if (node.Type == ResourceType.Wood) onWood++; else onGold++;
            }
        }

        static ResourceType? GatherTypeOf(Unit p)
        {
            if (p.Order != UnitOrder.Gather && p.Order != UnitOrder.ReturnCargo) return null;
            if (p.GatherNode != null) return p.GatherNode.Type;
            return p.CarryType;
        }

        // ---------- Building ----------

        void ManageConstruction()
        {
            // Make sure every unfinished building has someone working on it.
            foreach (var b in me.Buildings.Where(x => !x.IsComplete).ToList())
            {
                if (me.Units.Any(u => u.BuildTarget == b)) continue;
                var builder = NearestPeasant(b.Position);
                if (builder != null) builder.OrderBuild(b);
            }

            // Only one construction at a time.
            if (me.Buildings.Any(b => !b.IsComplete)) return;

            var next = NextBuilding();
            if (!next.HasValue) return;
            var st = GameData.Buildings[next.Value];
            if (st.Requires.HasValue && !me.HasCompleted(st.Requires.Value)) return;
            if (!me.CanAfford(st.CostGold, st.CostWood)) return;
            if (Peasants.Count < 4) return; // economy first

            if (!FindBuildSpot(st.Radius, next.Value == BuildingType.Watchtower, out var spot)) return;
            me.TrySpend(st.CostGold, st.CostWood);
            var building = Building.Create(next.Value, me, spot, complete: false);
            var worker = NearestPeasant(spot);
            if (worker != null) worker.OrderBuild(building);
        }

        BuildingType? NextBuilding()
        {
            // Walk the build order and return the first item we do not have enough of yet.
            var counts = new Dictionary<BuildingType, int>();
            foreach (var t in buildOrder)
            {
                counts.TryGetValue(t, out int needed);
                counts[t] = ++needed;
                int have = me.Buildings.Count(b => b.Type == t);
                if (have < needed) return t;
            }
            return null;
        }

        bool FindBuildSpot(float radius, bool towardEnemy, out Vector3 spot)
        {
            var keep = me.Keep;
            spot = Vector3.zero;
            if (keep == null) return false;
            Vector3 toEnemy = (foe.Keep != null ? foe.Keep.Position : Vector3.zero) - keep.Position;
            toEnemy.y = 0; toEnemy.Normalize();

            for (int attempt = 0; attempt < 40; attempt++)
            {
                float dist = Random.Range(9f, 16f);
                Vector3 dir;
                if (towardEnemy)
                    dir = Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * toEnemy;
                else
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                }
                var p = keep.Position + dir * dist;
                if (GameManager.IsAreaFree(p, radius)) { spot = p; return true; }
            }
            return false;
        }

        Unit NearestPeasant(Vector3 pos)
        {
            return Peasants
                .Where(p => p.Order != UnitOrder.Build)
                .OrderBy(p => (p.Position - pos).sqrMagnitude)
                .FirstOrDefault();
        }

        // ---------- Army ----------

        void ManageTraining()
        {
            // Save up for the next building before spending on troops.
            var next = NextBuilding();
            int reserveGold = 0, reserveWood = 0;
            if (next.HasValue && !me.Buildings.Any(b => !b.IsComplete))
            {
                reserveGold = GameData.Buildings[next.Value].CostGold;
                reserveWood = GameData.Buildings[next.Value].CostWood;
            }

            foreach (var b in me.Buildings.Where(x => x.IsComplete && x.Type != BuildingType.Keep && x.Stats.Trains.Length > 0).ToList())
            {
                if (b.QueueCount >= 2) continue;
                var type = PickUnit(b);
                var st = GameData.Units[type];
                if (me.Gold - st.CostGold < reserveGold || me.Wood - st.CostWood < reserveWood) continue;
                b.TryQueue(type);
            }
        }

        UnitType PickUnit(Building b)
        {
            if (b.Type == BuildingType.Stable) return UnitType.Knight;
            int spears = me.Units.Count(u => u.Type == UnitType.Spearman);
            int archers = me.Units.Count(u => u.Type == UnitType.Archer);
            return archers < spears ? UnitType.Archer : UnitType.Spearman;
        }

        void ManageArmy(GameManager gm)
        {
            var army = Army;
            var keep = me.Keep;

            // Defend: if something near home was hit recently, everyone rushes back.
            bool underAttack = Time.time - me.LastAttackedTime < 4f && keep != null &&
                               Entity.FlatDistance(me.LastAttackedPosition, keep.Position) < 30f;
            if (underAttack)
            {
                attacking = false;
                foreach (var u in army)
                    if (u.Order != UnitOrder.Attack) u.OrderAttackMove(me.LastAttackedPosition);
                return;
            }

            if (!attacking)
            {
                if (gm.GameTime >= firstAttackTime && army.Count >= waveSize)
                {
                    attacking = true;
                    waveSize += waveGrowth;
                    SendWave(army);
                }
                else
                {
                    // Wait near home, between the Keep and the enemy.
                    if (keep == null) return;
                    Vector3 rally = keep.Position + (Vector3.zero - keep.Position).normalized * 12f;
                    foreach (var u in army.Where(x => x.IsIdle && Entity.FlatDistance(x.Position, rally) > 8f))
                        u.OrderMove(rally + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)));
                }
            }
            else
            {
                // Keep pushing: idle attackers go for the nearest enemy building.
                if (army.Count < 2) { attacking = false; return; }
                SendWave(army.Where(u => u.IsIdle).ToList());
            }
        }

        void SendWave(List<Unit> units)
        {
            if (units.Count == 0) return;
            var center = units.Aggregate(Vector3.zero, (acc, u) => acc + u.Position) / units.Count;
            var target = foe.Buildings.OrderBy(b => (b.Position - center).sqrMagnitude).FirstOrDefault();
            if (target == null) return;
            for (int i = 0; i < units.Count; i++)
                units[i].OrderAttackMove(PlayerController.FormationPoint(target.Position, i, units.Count));
        }
    }
}
