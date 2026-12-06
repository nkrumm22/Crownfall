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

        public bool CanAfford(int gold, int wood) => Gold >= gold && Wood >= wood;

        public bool TrySpend(int gold, int wood)
        {
            if (!CanAfford(gold, wood)) return false;
            Gold -= gold; Wood -= wood;
            return true;
        }

        public void Refund(int gold, int wood) { Gold += gold; Wood += wood; }

        public void AddResource(ResourceType type, int amount)
        {
            if (type == ResourceType.Gold) Gold += amount; else Wood += amount;
        }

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

        public void NotifyAttacked(Vector3 where)
        {
            LastAttackedTime = Time.time;
            LastAttackedPosition = where;
        }
    }
}
