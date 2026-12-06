using UnityEngine;

namespace Crownfall
{
    /// <summary>An arrow (a small stretched cube) that flies to its target and deals damage on arrival.</summary>
    public class Projectile : MonoBehaviour
    {
        const float Speed = 20f;
        Entity target;
        Entity source;
        float damage;
        Renderer rend;

        public static void Fire(Vector3 from, Entity target, float damage, Entity source, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Arrow";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = new Vector3(0.08f, 0.08f, 0.7f);
            Shapes.Paint(go, Color.Lerp(color, Color.white, 0.4f));
            var p = go.AddComponent<Projectile>();
            p.target = target; p.damage = damage; p.source = source;
            p.rend = go.GetComponent<Renderer>();
        }

        void Update()
        {
            if (target == null || !target.IsAlive) { Destroy(gameObject); return; }
            Vector3 aim = target.Position + Vector3.up * 1f;
            Vector3 to = aim - transform.position;
            float step = Speed * Time.deltaTime;
            if (to.magnitude <= step + target.Radius * 0.5f)
            {
                target.TakeDamage(damage, source != null ? source : null);
                Destroy(gameObject);
                return;
            }
            transform.position += to.normalized * step;
            if (FogOfWar.Instance != null) rend.enabled = FogOfWar.Instance.IsVisible(transform.position);
            transform.rotation = Quaternion.LookRotation(to);
        }
    }
}
