using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crownfall
{
    /// <summary>One side in the war: a noble house with its resources, units and buildings.</summary>
    public class Faction
    {
        public readonly int Id;
        public readonly string Name;
        public readonly Color Color;
        public readonly bool IsPlayer;

        public int Gold = GameData.StartingGold;
        public int Wood = GameData.StartingWood;
        public int Food = GameData.StartingFood;

        /// <summary>Set when this house has lost all its buildings.</summary>
        public bool Defeated;

        readonly HashSet<UpgradeType> researched = new HashSet<UpgradeType>();
        readonly HashSet<UpgradeType> researching = new HashSet<UpgradeType>();

        public readonly List<Unit> Units = new List<Unit>();
        public readonly List<Building> Buildings = new List<Building>();

        // Remembered so the AI can rush to defend.
        public float LastAttackedTime = -999f;
        public Vector3 LastAttackedPosition;

        public Faction(int id, string name, Color color, bool isPlayer)
        {
            Id = id; Name = name; Color = color; IsPlayer = isPlayer;
        }

        public int QueuedUnits => Buildings.Sum(b => b.QueueCount);
        public int Population => Units.Count + QueuedUnits;

        public bool CanAfford(int gold, int wood, int food = 0) => Gold >= gold && Wood >= wood && Food >= food;

        public bool TrySpend(int gold, int wood, int food = 0)
        {
            if (!CanAfford(gold, wood, food)) return false;
            Gold -= gold; Wood -= wood; Food -= food;
            return true;
        }

        public void Refund(int gold, int wood, int food = 0) { Gold += gold; Wood += wood; Food += food; }

        public void AddResource(ResourceType type, int amount)
        {
            ResourcesGathered += amount;
            if (type == ResourceType.Gold) Gold += amount;
            else if (type == ResourceType.Wood) Wood += amount;
            else Food += amount;
        }

        // ---------- Upgrades ----------

        public bool HasUpgrade(UpgradeType u) => researched.Contains(u);
        public bool IsResearching(UpgradeType u) => researching.Contains(u);
        public void StartResearch(UpgradeType u) => researching.Add(u);
        public void CancelResearch(UpgradeType u) => researching.Remove(u);
        public void FinishResearch(UpgradeType u) { researching.Remove(u); researched.Add(u); }

        public int CarryCapacity => HasUpgrade(UpgradeType.IronTools) ? 15 : GameData.PeasantCarryAmount;
        public float GatherTime => GameData.PeasantGatherTime * (HasUpgrade(UpgradeType.IronTools) ? 0.7f : 1f) / GatherBonus;

        /// <summary>Difficulty bonus or penalty for computer houses (1 = normal speed).</summary>
        public float GatherBonus = 1f;

        // ---------- Statistics (shown on the end screen) ----------
        public int UnitsTrained, UnitsLost, Kills, BuildingsLost, ResourcesGathered;

        public bool HasCompleted(BuildingType type) => Buildings.Any(b => b.Type == type && b.IsComplete);

        public Building NearestDropOff(Vector3 from)
        {
            Building best = null; float bestDist = float.MaxValue;
            foreach (var b in Buildings)
            {
                if (!b.IsComplete || !b.Stats.IsDropOff) continue;
                float d = (b.transform.position - from).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = b; }
            }
            return best;
        }

        public Building Keep => Buildings.FirstOrDefault(b => b.Type == BuildingType.Keep);
        public Unit Lord => Units.FirstOrDefault(u => u != null && u.Type == UnitType.Lord);
        /// <summary>Has a Lord, or one is being trained.</summary>
        public bool HasLord => Lord != null || Buildings.Any(b => b.Queue.Contains(UnitType.Lord));

        public void NotifyAttacked(Vector3 where)
        {
            LastAttackedTime = Time.time;
            LastAttackedPosition = where;
        }
    }
}
