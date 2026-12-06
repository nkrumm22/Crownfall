using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>A gold mine or a tree that peasants harvest. Disappears when used up.</summary>
    public class ResourceNode : MonoBehaviour
    {
        public static readonly List<ResourceNode> All = new List<ResourceNode>();

        public ResourceType Type { get; private set; }
        public int Amount { get; private set; }
        public float Radius { get; private set; }
        public bool IsDepleted => Amount <= 0 || this == null;
        public Vector3 Position => transform.position;
        public string DisplayName => Type == ResourceType.Gold ? "Gold Mine" : Type == ResourceType.Wood ? "Tree" : "Farm field";

        /// <summary>Farm fields belong to a house and never run out.</summary>
        public Faction Owner { get; private set; }
        public Building Farm { get; private set; }
        public bool Infinite { get; private set; }

        float gridRadius; // how much of the pathfinding grid this blocks

        /// <summary>False while still hidden under unexplored fog.</summary>
        public bool VisibleToPlayer { get; private set; } = true;

        public void SetVisibleToPlayer(bool visible)
        {
            if (visible == VisibleToPlayer) return;
            VisibleToPlayer = visible;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        void OnEnable() { All.Add(this); }

        void OnDisable()
        {
            All.Remove(this);
            if (gridRadius > 0f) { NavGrid.AddCircle(transform.position, gridRadius, -1); gridRadius = 0f; }
        }

        void BlockGrid(float radius)
        {
            gridRadius = radius;
            NavGrid.AddCircle(transform.position, radius, +1);
        }

        public static ResourceNode CreateGoldMine(Vector3 pos, int amount = 2500)
        {
            var go = new GameObject("Gold Mine");
            go.transform.position = pos;
            var node = go.AddComponent<ResourceNode>();
            node.Type = ResourceType.Gold; node.Amount = amount; node.Radius = 1.6f;
            node.BlockGrid(1.4f);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(3f, 2f, 3f); col.center = new Vector3(0, 1f, 0);
            Models.BuildGoldMine(go.transform);
            return node;
        }

        public static ResourceNode CreateTree(Vector3 pos, int amount = 150)
        {
            var go = new GameObject("Tree");
            go.transform.position = pos;
            var node = go.AddComponent<ResourceNode>();
            node.Type = ResourceType.Wood; node.Amount = amount; node.Radius = 0.6f;
            node.BlockGrid(0.45f);
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.7f; col.height = 4f; col.center = new Vector3(0, 2f, 0);
            Models.BuildTree(go.transform);
            return node;
        }

        /// <summary>The invisible "field" on a farm building that peasants harvest food from.</summary>
        public static ResourceNode CreateFarmField(Building farm)
        {
            var go = new GameObject("Farm Field");
            go.transform.SetParent(farm.transform, false); // destroyed together with the farm
            var node = go.AddComponent<ResourceNode>();
            node.Type = ResourceType.Food; node.Amount = 1; node.Infinite = true;
            node.Radius = farm.Stats.Size.x * 0.5f;
            node.Owner = farm.Faction; node.Farm = farm;
            return node;
        }

        /// <summary>How many of this house's peasants are working this node right now.</summary>
        public int WorkerCount(Faction f)
        {
            int n = 0;
            foreach (var u in f.Units)
                if (u.GatherNode == this && (u.Order == UnitOrder.Gather || u.Order == UnitOrder.ReturnCargo)) n++;
            return n;
        }

        public bool HasRoomForWorker(Faction f) => Farm == null || WorkerCount(f) < GameData.FarmWorkersPerFarm;

        /// <summary>Remove up to "amount" from this node. Returns how much was actually taken.</summary>
        public int Take(int amount)
        {
            if (Infinite) return amount;
            int got = Mathf.Min(amount, Amount);
            Amount -= got;
            if (Amount <= 0) Destroy(gameObject);
            return got;
        }

        /// <summary>
        /// The closest node of a type. Farm fields only count for their owner ("asker"),
        /// once the farm is finished and while it has room for another worker.
        /// </summary>
        public static ResourceNode FindNearest(ResourceType type, Vector3 from, float maxDistance, Faction asker = null)
        {
            ResourceNode best = null; float bestDist = maxDistance;
            foreach (var n in All)
            {
                if (n == null || n.Type != type || n.Amount <= 0) continue;
                if (n.Owner != null && n.Owner != asker) continue;
                if (n.Farm != null && (!n.Farm.IsComplete || !n.HasRoomForWorker(asker))) continue;
                float d = Entity.FlatDistance(from, n.Position);
                if (d < bestDist) { bestDist = d; best = n; }
            }
            return best;
        }
    }
}
