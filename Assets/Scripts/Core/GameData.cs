using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public enum ResourceType { Gold, Wood }
    public enum UnitType { Peasant, Spearman, Archer, Knight }
    public enum BuildingType { Keep, Barracks, Stable, Watchtower }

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
        public BuildingType? Requires;     // must own a finished one of these first
        public float Damage, Range, AttackCooldown; // only towers use these
        public string Hotkey;
        public float ModelHeight = 4f;     // how tall the model looks (for health bars)
        public float Radius => Mathf.Max(Size.x, Size.z) * 0.5f;
    }

    public static class GameData
    {
        public const int StartingGold = 200;
        public const int StartingWood = 200;
        public const int PopulationCap = 50;
        public const int PeasantCarryAmount = 10;
        public const float PeasantGatherTime = 0.5f; // seconds per 1 resource
        public const float MapSize = 140f;

        public static readonly Dictionary<UnitType, UnitStats> Units = new Dictionary<UnitType, UnitStats>
        {
            { UnitType.Peasant, new UnitStats {
                Name = "Peasant", MaxHealth = 40, Damage = 3, Range = 0.8f, AttackCooldown = 1.2f,
                Speed = 4.5f, Sight = 6, AutoAcquire = false, CostGold = 50, CostWood = 0,
                TrainTime = 8, Radius = 0.35f, Hotkey = "Z" } },
            { UnitType.Spearman, new UnitStats {
                Name = "Spearman", MaxHealth = 100, Damage = 10, Range = 0.8f, AttackCooldown = 1.0f,
                Speed = 3.8f, Sight = 9, AutoAcquire = true, CostGold = 60, CostWood = 20,
                TrainTime = 10, Radius = 0.4f, Hotkey = "Z" } },
            { UnitType.Archer, new UnitStats {
                Name = "Archer", MaxHealth = 55, Damage = 8, Range = 9f, AttackCooldown = 1.4f,
                Speed = 3.8f, Sight = 11, AutoAcquire = true, Ranged = true, CostGold = 40, CostWood = 50,
                TrainTime = 10, Radius = 0.35f, Hotkey = "X" } },
            { UnitType.Knight, new UnitStats {
                Name = "Knight", MaxHealth = 180, Damage = 16, Range = 0.9f, AttackCooldown = 1.2f,
                Speed = 6.5f, Sight = 10, AutoAcquire = true, CostGold = 120, CostWood = 40,
                TrainTime = 15, Radius = 0.6f, Hotkey = "Z" } },
        };

        public static readonly Dictionary<BuildingType, BuildingStats> Buildings = new Dictionary<BuildingType, BuildingStats>
        {
            { BuildingType.Keep, new BuildingStats {
                Name = "Keep", MaxHealth = 1500, CostGold = 400, CostWood = 300, BuildTime = 60,
                Size = new Vector3(6, 4, 6), Trains = new[] { UnitType.Peasant }, IsDropOff = true, ModelHeight = 8.5f } },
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
        };

        /// <summary>Buildings a peasant can construct, in the order shown on the HUD.</summary>
        public static readonly BuildingType[] Buildable = { BuildingType.Barracks, BuildingType.Stable, BuildingType.Watchtower };
    }
}
