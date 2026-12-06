using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// A computer-controlled house. Every second it:
    ///  1. keeps its peasants busy on gold, wood and food, and trains more,
    ///  2. works through a build order (farms, barracks, tower, blacksmith, stable...),
    ///  3. trains an army and researches upgrades,
    ///  4. defends its base when attacked,
    ///  5. sends attack waves, bigger each time, at the player or at the other AI house.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        [Header("Tuning")]
        public int targetPeasants = 12;
        public float firstAttackTime = 240f;  // seconds before the first wave may leave
        public int firstWaveSize = 6;
        public int waveGrowth = 3;
        public float thinkInterval = 1f;
        [Tooltip("How much more likely the AI is to attack you than the other AI house.")]
        public float playerTargetWeight = 2f;

        Faction me;
        float thinkTimer;
        int waveSize;
        bool attacking;
        Faction waveTarget;

        // Build order: the AI works down this list.
        readonly BuildingType[] buildOrder =
        {
            BuildingType.Farm, BuildingType.Barracks, BuildingType.Farm, BuildingType.Watchtower,
            BuildingType.Blacksmith, BuildingType.Stable, BuildingType.Farm, BuildingType.Barracks,
            BuildingType.Watchtower, BuildingType.Farm,
        };

        public void Init(Faction self)
        {
            me = self;
            waveSize = firstWaveSize;
            firstAttackTime += (self.Id - 1) * 60f; // the second AI house waits a minute longer
            thinkTimer = 2f + self.Id * 0.37f;      // AIs think on different frames
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (me == null || gm == null || gm.IsGameOver || me.Defeated) return;
            thinkTimer -= Time.deltaTime;
            if (thinkTimer > 0f) return;
            thinkTimer = thinkInterval;

            ManagePeasants();
            ManageConstruction();
            ManageResearch();
            ManageTraining();
            ManageArmy(gm);
        }

        List<Unit> Peasants => me.Units.Where(u => u.IsPeasant).ToList();
        List<Unit> Army => me.Units.Where(u => u.IsMilitary).ToList();
        IEnumerable<Faction> LivingRivals => GameManager.Instance.Factions.Where(f => f != me && !f.Defeated);

        // ---------- Economy ----------

        void ManagePeasants()
        {
            var keep = me.Keep;
            var peasants = Peasants;

            if (keep != null && keep.IsComplete && peasants.Count + keep.QueueCount < targetPeasants && keep.QueueCount < 2)
                keep.TryQueue(UnitType.Peasant);

            int onGold = peasants.Count(p => GatherTypeOf(p) == ResourceType.Gold);
            int onWood = peasants.Count(p => GatherTypeOf(p) == ResourceType.Wood);
            int onFood = peasants.Count(p => GatherTypeOf(p) == ResourceType.Food);
            Vector3 home = keep != null ? keep.Position : Vector3.zero;

            foreach (var p in peasants.Where(x => x.IsIdle))
            {
                // Fill farms first (they're limited), then balance wood and gold.
                ResourceNode node = ResourceNode.FindNearest(ResourceType.Food, home, 40f, me);
                if (node == null || onFood > onGold)
                {
                    var type = onWood <= onGold ? ResourceType.Wood : ResourceType.Gold;
                    node = ResourceNode.FindNearest(type, home, 40f, me)
                           ?? ResourceNode.FindNearest(type == ResourceType.Wood ? ResourceType.Gold : ResourceType.Wood, p.Position, 80f, me);
                }
                if (node == null) continue;
                p.OrderGather(node);
                if (node.Type == ResourceType.Food) onFood++;
                else if (node.Type == ResourceType.Wood) onWood++;
                else onGold++;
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

            if (me.Buildings.Any(b => !b.IsComplete)) return; // one construction at a time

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
            var counts = new Dictionary<BuildingType, int>();
            foreach (var t in buildOrder)
            {
                counts.TryGetValue(t, out int needed);
                counts[t] = ++needed;
                if (me.Buildings.Count(b => b.Type == t) < needed) return t;
            }
            return null;
        }

        bool FindBuildSpot(float radius, bool towardCenter, out Vector3 spot)
        {
            var keep = me.Keep;
            spot = Vector3.zero;
            if (keep == null) return false;
            Vector3 toCenter = -keep.Position; toCenter.y = 0; toCenter.Normalize();

            for (int attempt = 0; attempt < 40; attempt++)
            {
                float dist = Random.Range(9f, 17f);
                Vector3 dir;
                if (towardCenter) dir = Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * toCenter;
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

        // ---------- Research ----------

        void ManageResearch()
        {
            if (Army.Count < 4) return; // soldiers before upgrades
            foreach (var b in me.Buildings.Where(x => x.IsComplete && x.Stats.Researches.Length > 0 && !x.Researching.HasValue).ToList())
            {
                foreach (var u in b.Stats.Researches)
                    if (b.TryResearch(u)) break;
            }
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
                    waveTarget = PickWaveTarget();
                    if (waveTarget == null) return;
                    attacking = true;
                    waveSize += waveGrowth;
                    SendWave(army);
                }
                else
                {
                    // Wait near home, on the side facing the middle of the map.
                    if (keep == null) return;
                    Vector3 rally = keep.Position + (Vector3.zero - keep.Position).normalized * 12f;
                    foreach (var u in army.Where(x => x.IsIdle && Entity.FlatDistance(x.Position, rally) > 8f))
                        u.OrderMove(rally + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)));
                }
            }
            else
            {
                if (army.Count < 2) { attacking = false; return; }
                if (waveTarget == null || waveTarget.Defeated) waveTarget = PickWaveTarget();
                if (waveTarget == null) { attacking = false; return; }
                // Keep pushing: idle attackers go for the nearest building of the target house.
                SendWave(army.Where(u => u.IsIdle).ToList());
            }
        }

        /// <summary>Choose whom to attack: usually the player, sometimes the other AI house.</summary>
        Faction PickWaveTarget()
        {
            var rivals = LivingRivals.ToList();
            if (rivals.Count == 0) return null;
            float total = rivals.Sum(r => r.IsPlayer ? playerTargetWeight : 1f);
            float roll = Random.Range(0f, total);
            foreach (var r in rivals)
            {
                roll -= r.IsPlayer ? playerTargetWeight : 1f;
                if (roll <= 0f) return r;
            }
            return rivals[rivals.Count - 1];
        }

        void SendWave(List<Unit> units)
        {
            if (units.Count == 0 || waveTarget == null) return;
            var center = units.Aggregate(Vector3.zero, (acc, u) => acc + u.Position) / units.Count;
            var target = waveTarget.Buildings.OrderBy(b => (b.Position - center).sqrMagnitude).FirstOrDefault();
            if (target == null) return;
            for (int i = 0; i < units.Count; i++)
                units[i].OrderAttackMove(PlayerController.FormationPoint(target.Position, i, units.Count));
        }
    }
}
