using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Anything that belongs to a faction and can be selected, damaged and destroyed:
    /// the shared base for units and buildings.
    /// </summary>
    public abstract class Entity : MonoBehaviour
    {
        public static readonly List<Entity> All = new List<Entity>();

        public Faction Faction { get; protected set; }
        public float MaxHealth { get; protected set; }
        public float Health { get; protected set; }
        public float Radius { get; protected set; } = 0.5f;
        public bool IsAlive => Health > 0f && this != null;
        public abstract string DisplayName { get; }

        /// <summary>Last time this took damage, so the HUD can show its health bar.</summary>
        public float LastDamagedTime { get; private set; } = -999f;

        GameObject selectionRing;

        protected void InitEntity(Faction faction, float maxHealth, float radius)
        {
            Faction = faction;
            MaxHealth = maxHealth;
            Health = maxHealth;
            Radius = radius;
            selectionRing = Shapes.SelectionRing(transform, radius,
                faction != null && faction.IsPlayer ? new Color(0.2f, 1f, 0.2f) : new Color(1f, 0.25f, 0.2f));
        }

        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        /// <summary>False while this is hidden from the human player by fog of war.</summary>
        public bool VisibleToPlayer { get; private set; } = true;

        public void SetVisibleToPlayer(bool visible)
        {
            if (visible == VisibleToPlayer) return;
            VisibleToPlayer = visible;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        public void SetSelected(bool selected)
        {
            if (selectionRing != null) selectionRing.SetActive(selected);
        }

        public Vector3 Position => transform.position;

        /// <summary>How far a point is from this entity's outline (round for units, square for buildings).</summary>
        public virtual float SurfaceDistance(Vector3 point) => FlatDistance(Position, point) - Radius;

        /// <summary>Distance between the edges of two entities on the ground (ignoring height).</summary>
        public float EdgeDistanceTo(Entity other)
        {
            if (other is Building) return other.SurfaceDistance(Position) - Radius;
            if (this is Building) return SurfaceDistance(other.Position) - other.Radius;
            return FlatDistance(Position, other.Position) - Radius - other.Radius;
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0; b.y = 0;
            return Vector3.Distance(a, b);
        }

        public bool IsEnemyOf(Entity other) =>
            other != null && Faction != null && other.Faction != null && other.Faction != Faction;

        public void TakeDamage(float amount, Entity attacker)
        {
            if (!IsAlive) return;
            amount = ModifyIncomingDamage(amount);
            Health -= amount;
            LastDamagedTime = Time.time;
            if (Faction != null) Faction.NotifyAttacked(Position);
            OnDamaged(attacker);
            if (Health <= 0f)
            {
                Health = 0f;
                Die();
            }
        }

        /// <summary>Armour upgrades shrink incoming damage here.</summary>
        protected virtual float ModifyIncomingDamage(float amount) => amount;

        protected virtual void OnDamaged(Entity attacker) { }

        protected virtual void Die()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnEntityDied(this);
            Destroy(gameObject);
        }

        /// <summary>Find the closest living enemy within range. Units are preferred over buildings.</summary>
        public Entity FindNearestEnemy(float range)
        {
            Entity best = null;
            float bestScore = float.MaxValue;
            foreach (var e in All)
            {
                if (!e.IsAlive || !IsEnemyOf(e)) continue;
                float d = EdgeDistanceTo(e);
                if (d > range) continue;
                float score = d + (e is Building ? 4f : 0f);
                if (score < bestScore) { bestScore = score; best = e; }
            }
            return best;
        }
    }
}
