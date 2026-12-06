using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// A computer-controlled house. How well it plays depends on the difficulty (see AIProfile).
    /// Every "think" it:
    ///  1. keeps its peasants busy on gold, wood and food, and trains more,
    ///  2. works through a build order,
    ///  3. trains an army that counters what its enemies field, and researches upgrades,
    ///  4. scouts the map to find enemy buildings (it only attacks what it has discovered),
    ///  5. defends its base (on Hard, peasants fight raiders too),
    ///  6. picks the weakest rival to attack, focuses fire on Hard, and retreats from losing fights.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        Faction me;
        AIProfile profile;
        float thinkTimer;
        float firstAttackTime;
        int waveSize;
        bool attacking;
        Faction waveTarget;
        Unit scout;
        int scoutStep;
        bool throneWave;   // the current attack is aimed at the Throne
        readonly HashSet<Building> known = new HashSet<Building>(); // enemy buildings we've seen

        static readonly Vector3[] StartCorners = { new Vector3(-45, 0, -45), new Vector3(45, 0, 45), new Vector3(45, 0, -45), new Vector3(-45, 0, 45) };

        readonly BuildingType[] buildOrder =
        {
            BuildingType.Farm, BuildingType.Barracks, BuildingType.Farm, BuildingType.Watchtower,
            BuildingType.Blacksmith, BuildingType.Stable, BuildingType.Farm, BuildingType.Barracks,
            BuildingType.Watchtower, BuildingType.Farm,
        };

        public string StatusText => $"{me?.Name}: {(attacking ? "attacking " + waveTarget?.Name : "building up")}, wave {waveSize}, knows {known.Count} buildings";

        public void Init(Faction self)
        {
            me = self;
            profile = AIProfile.For(GameSettings.Difficulty);
            me.GatherBonus = profile.GatherBonus;
            waveSize = profile.FirstWaveSize;
            firstAttackTime = profile.FirstAttackTime + (self.Id - 1) * 60f; // the second house waits a minute longer
            thinkTimer = 2f + self.Id * 0.37f;                                // AIs think on different frames
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (me == null || gm == null || gm.IsGameOver || me.Defeated) return;
            thinkTimer -= Time.deltaTime;
            if (thinkTimer > 0f) return;
            thinkTimer = profile.ThinkInterval;

            UpdateKnowledge();
            ManagePeasants();
            ManageConstruction();
            if (profile.Researches) ManageResearch();
            ManageTraining();
            ManageScout(gm);
            ManageArmy(gm);
            UseLordAbilities();
        }

        List<Unit> Peasants => me.Units.Where(u => u.IsPeasant).ToList();
        List<Unit> Army => me.Units.Where(u => u.IsMilitary && u != scout).ToList();
        static Throne TheThrone => Throne.Instance;
        IEnumerable<Faction> LivingRivals => GameManager.Instance.Factions.Where(f => f != me && !f.Defeated);
        Vector3 Home => me.Keep != null ? me.Keep.Position : (me.Buildings.Count > 0 ? me.Buildings[0].Position : Vector3.zero);

        /// <summary>Rough fighting strength of a group: health times damage per second.</summary>
        static float Strength(IEnumerable<Unit> units) =>
            units.Where(u => u != null && u.IsMilitary).Sum(u => u.Health * (u.Damage / u.Stats.AttackCooldown)) / 100f;

        // ---------- Knowledge (scouting) ----------

        void UpdateKnowledge()
        {
            known.RemoveWhere(b => b == null || !b.IsAlive);
            foreach (var f in LivingRivals)
                foreach (var b in f.Buildings)
                {
                    if (known.Contains(b)) continue;
                    if (me.Units.Any(u => b.SurfaceDistance(u.Position) < u.Stats.Sight + 4f) ||
                        me.Buildings.Any(mine => Entity.FlatDistance(mine.Position, b.Position) < 20f))
                        known.Add(b);
                }
        }

        void ManageScout(GameManager gm)
        {
            if (gm.GameTime < profile.ScoutTime) return;
            if (scout == null || !scout.IsAlive)
            {
                if (scoutStep >= StartCorners.Length + 1) return; // one full scouting trip is enough
                // Prefer a fast knight, then any soldier, then a peasant.
                scout = me.Units.Where(u => u.Type == UnitType.Knight).FirstOrDefault()
                        ?? me.Units.Where(u => u.IsMilitary && u.Type != UnitType.Lord).FirstOrDefault()
                        ?? (Peasants.Count > 6 ? Peasants.Last() : null);
                if (scout == null) return;
            }
            // Visit each start corner (and the middle), skipping our own.
            if (scout.IsIdle || scout.Order == UnitOrder.Gather || scout.Order == UnitOrder.ReturnCargo)
            {
                while (scoutStep < StartCorners.Length && Entity.FlatDistance(StartCorners[scoutStep], Home) < 20f) scoutStep++;
                if (scoutStep < StartCorners.Length) scout.OrderMove(StartCorners[scoutStep] * 0.8f);
                else if (scoutStep == StartCorners.Length) scout.OrderMove(Vector3.zero);
                else { scout.OrderMove(Home); scout = null; }
                scoutStep++;
            }
        }

        // ---------- Economy ----------

        void ManagePeasants()
        {
            var keep = me.Keep;
            var peasants = Peasants;

            if (keep != null && keep.IsComplete && peasants.Count + keep.QueueCount < profile.TargetPeasants && keep.QueueCount < 2)
                keep.TryQueue(UnitType.Peasant);

            int onGold = peasants.Count(p => GatherTypeOf(p) == ResourceType.Gold);
            int onWood = peasants.Count(p => GatherTypeOf(p) == ResourceType.Wood);
            int onFood = peasants.Count(p => GatherTypeOf(p) == ResourceType.Food);

            foreach (var p in peasants.Where(x => x.IsIdle && x != scout))
            {
                ResourceNode node = ResourceNode.FindNearest(ResourceType.Food, Home, 40f, me);
                if (node == null || onFood > onGold)
                {
                    var type = onWood <= onGold ? ResourceType.Wood : ResourceType.Gold;
                    node = ResourceNode.FindNearest(type, Home, 40f, me)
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
            foreach (var b in me.Buildings.Where(x => !x.IsComplete).ToList())
            {
                if (me.Units.Any(u => u.BuildTarget == b)) continue;
                var builder = NearestPeasant(b.Position);
                if (builder != null) builder.OrderBuild(b);
            }

            if (me.Buildings.Any(b => !b.IsComplete)) return;

            var next = NextBuilding();
            if (!next.HasValue) return;
            var st = GameData.Buildings[next.Value];
            if (st.Requires.HasValue && !me.HasCompleted(st.Requires.Value)) return;
            if (!me.CanAfford(st.CostGold, st.CostWood)) return;
            if (Peasants.Count < 4) return;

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
            spot = Vector3.zero;
            if (me.Keep == null) return false;
            Vector3 home = me.Keep.Position;
            Vector3 toCenter = -home; toCenter.y = 0; toCenter.Normalize();
            for (int attempt = 0; attempt < 40; attempt++)
            {
                float dist = Random.Range(9f, 17f);
                Vector3 dir = towardCenter
                    ? Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * toCenter
                    : Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                var p = home + dir * dist;
                if (GameManager.IsAreaFree(p, radius)) { spot = p; return true; }
            }
            return false;
        }

        Unit NearestPeasant(Vector3 pos) =>
            Peasants.Where(p => p.Order != UnitOrder.Build && p != scout)
                    .OrderBy(p => (p.Position - pos).sqrMagnitude).FirstOrDefault();

        // ---------- Research and training ----------

        void ManageResearch()
        {
            if (Army.Count < 4) return;
            foreach (var b in me.Buildings.Where(x => x.IsComplete && x.Stats.Researches.Length > 0 && !x.Researching.HasValue).ToList())
                foreach (var u in b.Stats.Researches)
                    if (b.TryResearch(u)) break;
        }

        void ManageTraining()
        {
            var next = NextBuilding();
            int reserveGold = 0, reserveWood = 0;
            if (next.HasValue && !me.Buildings.Any(b => !b.IsComplete))
            {
                reserveGold = GameData.Buildings[next.Value].CostGold;
                reserveWood = GameData.Buildings[next.Value].CostWood;
            }

            // A Lord leads the army once the house has a Barracks and some soldiers.
            var keep = me.Keep;
            if (keep != null && keep.IsComplete && !me.HasLord && me.HasCompleted(BuildingType.Barracks) && Army.Count >= 3)
            {
                var ls = GameData.Units[UnitType.Lord];
                if (me.Gold - ls.CostGold >= reserveGold) keep.TryQueue(UnitType.Lord);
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
            if (profile.CounterUnits)
            {
                // Lots of enemy knights? Spears. Lots of enemy spearmen? Archers outrange them.
                var enemyUnits = LivingRivals.SelectMany(f => f.Units).Where(u => u.IsMilitary).ToList();
                if (enemyUnits.Count >= 4)
                {
                    float knights = enemyUnits.Count(u => u.Type == UnitType.Knight) / (float)enemyUnits.Count;
                    float enemySpears = enemyUnits.Count(u => u.Type == UnitType.Spearman) / (float)enemyUnits.Count;
                    if (knights > 0.3f && spears <= archers * 2) return UnitType.Spearman;
                    if (enemySpears > 0.5f && archers <= spears * 2) return UnitType.Archer;
                }
            }
            return archers < spears ? UnitType.Archer : UnitType.Spearman;
        }

        // ---------- Army ----------

        void ManageArmy(GameManager gm)
        {
            var army = Army;
            Vector3 home = Home;

            // Defend: enemies near home?
            var raiders = LivingRivals.SelectMany(f => f.Units)
                .Where(u => u.IsMilitary && Entity.FlatDistance(u.Position, home) < 28f).ToList();
            bool underAttack = raiders.Count > 0 ||
                               (Time.time - me.LastAttackedTime < 4f && Entity.FlatDistance(me.LastAttackedPosition, home) < 30f);
            if (underAttack)
            {
                Vector3 threat = raiders.Count > 0 ? raiders[0].Position : me.LastAttackedPosition;
                // Call the army home (on Hard, keep pressing an attack that's going well).
                foreach (var u in army)
                    if (u.Order != UnitOrder.Attack && (!attacking || Entity.FlatDistance(u.Position, home) < 45f || !profile.FocusFire))
                        u.OrderAttackMove(threat);
                if (!profile.FocusFire) attacking = false;

                // Hard: peasants help if the defenders are outmatched.
                if (profile.PeasantsDefend && Strength(raiders) > Strength(army.Where(u => Entity.FlatDistance(u.Position, home) < 30f)))
                    foreach (var p in Peasants.Where(p => Entity.FlatDistance(p.Position, threat) < 15f))
                        if (p.Order != UnitOrder.Attack) p.OrderAttackMove(threat);
            }

            if (profile.FocusFire) FocusFire(army);

            if (!attacking)
            {
                if (underAttack) return;
                // Someone else is close to winning with the Throne: drop everything and take it back.
                var throne = TheThrone;
                bool throneUrgent = throne != null && throne.Owner != null && throne.Owner != me && throne.HoldTime > 45f;
                if (throneUrgent && army.Count >= 3)
                {
                    attacking = true; throneWave = true;
                    SendToThrone(WaveMembers(army));
                }
                else if (gm.GameTime >= firstAttackTime && army.Count >= waveSize)
                {
                    attacking = true;
                    waveSize += profile.WaveGrowth;
                    // Sometimes go for the Throne instead of a castle.
                    if (throne != null && throne.Owner != me && Random.value < 0.35f)
                    {
                        throneWave = true;
                        SendToThrone(WaveMembers(army));
                        return;
                    }
                    throneWave = false;
                    waveTarget = PickWaveTarget();
                    if (waveTarget == null) { attacking = false; return; }
                    SendWave(WaveMembers(army));
                }
                else
                {
                    Vector3 rally = home + (Vector3.zero - home).normalized * 12f;
                    foreach (var u in army.Where(x => x.IsIdle && Entity.FlatDistance(x.Position, rally) > 8f))
                        u.OrderMove(rally + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)));
                }
                return;
            }

            // Attacking
            var wave = army.Where(u => Entity.FlatDistance(u.Position, home) > 25f).ToList();
            if (army.Count < 2) { attacking = false; throneWave = false; return; }

            if (throneWave)
            {
                var throne = TheThrone;
                if (throne == null) { throneWave = false; attacking = false; return; }
                // Retreat if the fight at the Throne is hopeless.
                if (profile.RetreatRatio > 0f && wave.Count > 0)
                {
                    var foes = LivingRivals.SelectMany(f => f.Units).Where(u => Entity.FlatDistance(u.Position, throne.Position) < 18f);
                    if (Strength(wave) < Strength(foes) * profile.RetreatRatio)
                    {
                        foreach (var u in wave) u.OrderMove(home + (Vector3.zero - home).normalized * 10f);
                        attacking = false; throneWave = false;
                        return;
                    }
                }
                // Hold the ring: idle units that wandered off go back to it.
                SendToThrone(WaveMembers(army).Where(u => u.IsIdle && Entity.FlatDistance(u.Position, throne.Position) > GameData.ThroneRadius - 1.5f).ToList());
                return;
            }
            if (waveTarget == null || waveTarget.Defeated) waveTarget = PickWaveTarget();
            if (waveTarget == null) { attacking = false; return; }

            // Retreat if the fight is going badly.
            if (profile.RetreatRatio > 0f && wave.Count > 0)
            {
                Vector3 center = wave.Aggregate(Vector3.zero, (a, u) => a + u.Position) / wave.Count;
                var nearbyEnemies = LivingRivals.SelectMany(f => f.Units).Where(u => Entity.FlatDistance(u.Position, center) < 18f);
                if (Strength(wave) < Strength(nearbyEnemies) * profile.RetreatRatio)
                {
                    foreach (var u in wave) u.OrderMove(home + (Vector3.zero - home).normalized * 10f);
                    attacking = false;
                    return;
                }
            }

            SendWave(WaveMembers(army).Where(u => u.IsIdle).ToList());
        }

        void SendToThrone(List<Unit> units)
        {
            var throne = TheThrone;
            if (throne == null) return;
            for (int i = 0; i < units.Count; i++)
            {
                // Spread out around the dais, inside the capture ring.
                float a = (i * 137.5f + me.Id * 40f) * Mathf.Deg2Rad;
                float r = 3.4f + (i % 3) * 1.1f;
                units[i].OrderAttackMove(throne.Position + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r));
            }
        }

        /// <summary>The Lord shouts or heals when it would make a difference.</summary>
        void UseLordAbilities()
        {
            var lord = me.Lord;
            if (lord == null) return;
            var enemiesNear = LivingRivals.SelectMany(f => f.Units)
                .Count(u => u.IsMilitary && Entity.FlatDistance(u.Position, lord.Position) < GameData.RallyRadius + 2f);
            var friendsNear = me.Units.Where(u => u.IsMilitary && Entity.FlatDistance(u.Position, lord.Position) < GameData.SecondWindRadius).ToList();
            if (enemiesNear >= 3 && friendsNear.Count >= 3) lord.UseRallyCry();
            if (friendsNear.Count(u => u.Health < u.MaxHealth * 0.5f) >= 3 || lord.Health < lord.MaxHealth * 0.35f) lord.UseSecondWind();
        }

        /// <summary>The units that go on the attack (on Hard, some stay home as guards).</summary>
        List<Unit> WaveMembers(List<Unit> army)
        {
            int guards = Mathf.FloorToInt(army.Count * profile.HomeGuardShare);
            return army.OrderBy(u => u.Type == UnitType.Archer ? 0 : 1).Skip(guards).ToList();
        }

        /// <summary>Pick the rival to attack: weaker houses are more tempting, and the player a bit more so.</summary>
        Faction PickWaveTarget()
        {
            var rivals = LivingRivals.ToList();
            if (rivals.Count == 0) return null;
            var weights = rivals.Select(r =>
            {
                float w = 1f / (1f + Strength(r.Units));
                if (r.IsPlayer) w *= 1.5f;
                return w;
            }).ToList();
            float roll = Random.Range(0f, weights.Sum());
            for (int i = 0; i < rivals.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) return rivals[i];
            }
            return rivals[rivals.Count - 1];
        }

        void SendWave(List<Unit> units)
        {
            if (units.Count == 0 || waveTarget == null) return;
            var center = units.Aggregate(Vector3.zero, (acc, u) => acc + u.Position) / units.Count;
            // Attack a building we've discovered; otherwise head for where their castle probably is.
            var target = waveTarget.Buildings.Where(b => known.Contains(b))
                .OrderBy(b => (b.Position - center).sqrMagnitude).FirstOrDefault();
            Vector3 goal = target != null ? target.Position : GuessHome(waveTarget);
            for (int i = 0; i < units.Count; i++)
                units[i].OrderAttackMove(PlayerController.FormationPoint(goal, i, units.Count));
        }

        Vector3 GuessHome(Faction f)
        {
            // Without scouting info, the AI guesses the start corner that isn't ours and is closest to the target's units.
            Vector3 avg = f.Units.Count > 0 ? f.Units.Aggregate(Vector3.zero, (a, u) => a + u.Position) / f.Units.Count : Vector3.zero;
            return StartCorners.Where(c => Entity.FlatDistance(c, Home) > 20f).OrderBy(c => Entity.FlatDistance(c, avg)).First();
        }

        /// <summary>Hard AI: every soldier in a fight switches to the weakest enemy it can reach.</summary>
        void FocusFire(List<Unit> army)
        {
            foreach (var u in army)
            {
                if (u.Order != UnitOrder.Attack && u.Order != UnitOrder.AttackMove) continue;
                Entity weakest = null; float lowest = float.MaxValue;
                foreach (var f in LivingRivals)
                    foreach (var e in f.Units)
                    {
                        if (e == null || u.EdgeDistanceTo(e) > u.Range + 1.5f) continue;
                        if (e.Health < lowest) { lowest = e.Health; weakest = e; }
                    }
                if (weakest != null && u.AttackTarget != weakest) u.OrderAttack(weakest);
            }
        }
    }
}
