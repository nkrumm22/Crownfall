using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public enum ResourceType { Gold, Wood, Food }
    public enum UnitType { Peasant, Spearman, Archer, Knight, Lord }
    public enum BuildingType { Keep, Barracks, Stable, Watchtower, Farm, Blacksmith, Wall, Gate }
    public enum UpgradeType { ForgedBlades, PlateArmor, Fletching, IronTools }

    /// <summary>All the numbers that define a unit type. Tweak these to balance the game.</summary>
    public class UnitStats
    {
        public string Name;
        public float MaxHealth;
        public float Damage;
        public float Range;          // attack reach, measured edge to edge
        public float AttackCooldown; // seconds between attacks
        public float Speed;
        public float Sight;          // how far the unit looks for enemies on its own
        public bool AutoAcquire;     // does it attack nearby enemies without being told?
        public bool Ranged;          // fires projectiles instead of hitting directly
        public int CostGold;
        public int CostWood;
        public int CostFood;
        public float TrainTime;
        public float Radius;
        public string Hotkey;
    }

    /// <summary>All the numbers that define a building type.</summary>
    public class BuildingStats
    {
        public string Name;
        public float MaxHealth;
        public int CostGold;
        public int CostWood;
        public float BuildTime;
        public Vector3 Size;               // footprint (x, height, z)
        public UnitType[] Trains = new UnitType[0];
        public bool IsDropOff;             // peasants can return resources here
        public bool IsFarm;                // peasants can work it for food
        public UpgradeType[] Researches = new UpgradeType[0];
        public BuildingType? Requires;     // must own a finished one of these first
        public float Damage, Range, AttackCooldown; // only towers use these
        public string Hotkey;
        public float ModelHeight = 4f;     // how tall the model looks (for health bars)
        public bool IsWallPiece;           // walls and gates: line up end to end, can be turned with R
        public float Radius => Mathf.Max(Size.x, Size.z) * 0.5f;
    }

    /// <summary>A one-time improvement researched at a building.</summary>
    public class UpgradeStats
    {
        public string Name;
        public string Description;
        public int CostGold, CostWood, CostFood;
        public float ResearchTime;
        public BuildingType ResearchedAt;
        public string Hotkey;
    }

    public static class GameData
    {
        public const int StartingGold = 200;
        public const int StartingWood = 200;
        public const int StartingFood = 150;
        public const int PopulationCap = 50;
        public const int PeasantCarryAmount = 10;
        public const int FarmWorkersPerFarm = 2;
        public const float PeasantGatherTime = 0.5f; // seconds per 1 resource
        public const float MapSize = 140f;

        // The Throne in the middle of the map
        public const float ThroneRadius = 7f;        // stand inside this ring to capture it
        public const float ThroneCaptureTime = 12f;  // seconds to take it from neutral
        public const float ThroneHoldToWin = 180f;   // hold it this long (without losing it) to win
        public const float ThroneGoldPerSecond = 2f; // income while you hold it

        // Lord abilities
        public const float RallyRadius = 10f, RallyDuration = 10f, RallyCooldown = 40f;
        public const float RallyDamageBonus = 1.3f, RallySpeedBonus = 1.2f;
        public const float SecondWindRadius = 8f, SecondWindHeal = 0.35f, SecondWindCooldown = 50f;

        public static readonly Dictionary<UnitType, UnitStats> Units = new Dictionary<UnitType, UnitStats>
        {
            { UnitType.Peasant, new UnitStats {
                Name = "Peasant", MaxHealth = 40, Damage = 3, Range = 0.8f, AttackCooldown = 1.2f,
                Speed = 4.5f, Sight = 6, AutoAcquire = false, CostGold = 50, CostWood = 0, CostFood = 10,
                TrainTime = 8, Radius = 0.35f, Hotkey = "Z" } },
            { UnitType.Spearman, new UnitStats {
                Name = "Spearman", MaxHealth = 100, Damage = 10, Range = 0.8f, AttackCooldown = 1.0f,
                Speed = 3.8f, Sight = 9, AutoAcquire = true, CostGold = 60, CostWood = 20, CostFood = 25,
                TrainTime = 10, Radius = 0.4f, Hotkey = "Z" } },
            { UnitType.Archer, new UnitStats {
                Name = "Archer", MaxHealth = 55, Damage = 8, Range = 9f, AttackCooldown = 1.4f,
                Speed = 3.8f, Sight = 11, AutoAcquire = true, Ranged = true, CostGold = 40, CostWood = 50, CostFood = 20,
                TrainTime = 10, Radius = 0.35f, Hotkey = "X" } },
            { UnitType.Knight, new UnitStats {
                Name = "Knight", MaxHealth = 180, Damage = 16, Range = 0.9f, AttackCooldown = 1.2f,
                Speed = 6.5f, Sight = 10, AutoAcquire = true, CostGold = 120, CostWood = 40, CostFood = 50,
                TrainTime = 15, Radius = 0.6f, Hotkey = "Z" } },
            // One per house. Has two abilities: Rally Cry (Q) and Second Wind (E).
            { UnitType.Lord, new UnitStats {
                Name = "Lord", MaxHealth = 420, Damage = 20, Range = 0.9f, AttackCooldown = 1.1f,
                Speed = 6f, Sight = 11, AutoAcquire = true, CostGold = 250, CostWood = 0, CostFood = 60,
                TrainTime = 30, Radius = 0.6f, Hotkey = "C" } },
        };

        public static readonly Dictionary<BuildingType, BuildingStats> Buildings = new Dictionary<BuildingType, BuildingStats>
        {
            { BuildingType.Keep, new BuildingStats {
                Name = "Keep", MaxHealth = 1500, CostGold = 400, CostWood = 300, BuildTime = 60,
                Size = new Vector3(6, 4, 6), Trains = new[] { UnitType.Peasant, UnitType.Lord }, IsDropOff = true, ModelHeight = 8.5f,
                Researches = new[] { UpgradeType.IronTools } } },
            { BuildingType.Barracks, new BuildingStats {
                Name = "Barracks", MaxHealth = 700, CostGold = 100, CostWood = 150, BuildTime = 20,
                Size = new Vector3(5, 2.5f, 4), Trains = new[] { UnitType.Spearman, UnitType.Archer }, Hotkey = "Z", ModelHeight = 4.4f } },
            { BuildingType.Stable, new BuildingStats {
                Name = "Stable", MaxHealth = 700, CostGold = 150, CostWood = 150, BuildTime = 25,
                Size = new Vector3(5, 2f, 5), Trains = new[] { UnitType.Knight },
                Requires = BuildingType.Barracks, Hotkey = "X", ModelHeight = 3.7f } },
            { BuildingType.Watchtower, new BuildingStats {
                Name = "Watchtower", MaxHealth = 450, CostGold = 50, CostWood = 100, BuildTime = 18,
                Size = new Vector3(2, 6, 2), Damage = 9, Range = 10, AttackCooldown = 1.5f, Hotkey = "C", ModelHeight = 9.5f } },
            { BuildingType.Farm, new BuildingStats {
                Name = "Farm", MaxHealth = 300, CostGold = 0, CostWood = 60, BuildTime = 12,
                Size = new Vector3(5, 1f, 5), IsFarm = true, Hotkey = "V", ModelHeight = 2.2f } },
            { BuildingType.Blacksmith, new BuildingStats {
                Name = "Blacksmith", MaxHealth = 600, CostGold = 100, CostWood = 120, BuildTime = 22,
                Size = new Vector3(4, 2.5f, 4), Requires = BuildingType.Barracks, Hotkey = "B", ModelHeight = 4.5f,
                Researches = new[] { UpgradeType.ForgedBlades, UpgradeType.PlateArmor, UpgradeType.Fletching } } },
            // Walls and gates are 4 m long and 1 m thick. Press R while placing to turn them.
            { BuildingType.Wall, new BuildingStats {
                Name = "Wall", MaxHealth = 650, CostGold = 0, CostWood = 25, BuildTime = 7,
                Size = new Vector3(4, 2.2f, 1), Hotkey = "T", ModelHeight = 3f, IsWallPiece = true } },
            { BuildingType.Gate, new BuildingStats {
                Name = "Gate", MaxHealth = 900, CostGold = 30, CostWood = 60, BuildTime = 12,
                Size = new Vector3(4, 2.6f, 1), Hotkey = "G", ModelHeight = 3.6f, IsWallPiece = true } },
        };

        public static readonly Dictionary<UpgradeType, UpgradeStats> Upgrades = new Dictionary<UpgradeType, UpgradeStats>
        {
            { UpgradeType.ForgedBlades, new UpgradeStats {
                Name = "Forged Blades", Description = "Melee soldiers deal 25% more damage.",
                CostGold = 150, CostWood = 50, CostFood = 50, ResearchTime = 30, ResearchedAt = BuildingType.Blacksmith, Hotkey = "Z" } },
            { UpgradeType.PlateArmor, new UpgradeStats {
                Name = "Plate Armor", Description = "Soldiers take 20% less damage.",
                CostGold = 150, CostWood = 0, CostFood = 75, ResearchTime = 35, ResearchedAt = BuildingType.Blacksmith, Hotkey = "X" } },
            { UpgradeType.Fletching, new UpgradeStats {
                Name = "Fletching", Description = "Archers and Watchtowers +2 range and +2 damage.",
                CostGold = 100, CostWood = 100, CostFood = 0, ResearchTime = 25, ResearchedAt = BuildingType.Blacksmith, Hotkey = "C" } },
            { UpgradeType.IronTools, new UpgradeStats {
                Name = "Iron Tools", Description = "Peasants gather 30% faster and carry 15 instead of 10.",
                CostGold = 100, CostWood = 75, CostFood = 0, ResearchTime = 30, ResearchedAt = BuildingType.Keep, Hotkey = "X" } },
        };

        /// <summary>Buildings a peasant can construct, in the order shown on the HUD.</summary>
        public static readonly BuildingType[] Buildable =
            { BuildingType.Farm, BuildingType.Barracks, BuildingType.Stable, BuildingType.Watchtower, BuildingType.Blacksmith,
              BuildingType.Wall, BuildingType.Gate };

        /// <summary>Short cost text like "60g 20w 25f" for buttons.</summary>
        public static string CostText(int gold, int wood, int food)
        {
            var parts = new List<string>();
            if (gold > 0) parts.Add(gold + "g");
            if (wood > 0) parts.Add(wood + "w");
            if (food > 0) parts.Add(food + "f");
            return parts.Count == 0 ? "free" : string.Join(" ", parts);
        }
    }
}
