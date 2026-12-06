using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Little visual effects that make the game feel alive: sparks when weapons hit, wood chips,
    /// dust clouds, shrinking order markers, falling corpses and collapsing buildings.
    /// Particles are simple tiny cubes that are recycled instead of created and destroyed.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        static Fx instance;

        class Particle
        {
            public Transform T;
            public Vector3 Velocity;
            public float Life, MaxLife, Size;
            public bool Gravity;
        }

        readonly List<Particle> active = new List<Particle>();
        readonly Stack<Particle> pool = new Stack<Particle>();

        static Fx Get()
        {
            if (instance == null) instance = new GameObject("Effects").AddComponent<Fx>();
            return instance;
        }

        /// <summary>Remove every effect (used when restarting).</summary>
        public static void Clear()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        // ---------- Particles ----------

        void Emit(Vector3 pos, Color color, Vector3 velocity, float size, float life, bool gravity)
        {
            if (active.Count > 600) return; // safety cap
            Particle p = pool.Count > 0 ? pool.Pop() : null;
            if (p == null)
            {
                var go = new GameObject("Particle");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = LowPoly.Box;
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p = new Particle { T = go.transform };
            }
            p.T.gameObject.SetActive(true);
            p.T.GetComponent<MeshRenderer>().sharedMaterial = LowPoly.Mat(color);
            p.T.position = pos;
            p.T.rotation = Random.rotation;
            p.Velocity = velocity;
            p.Life = p.MaxLife = life;
            p.Size = size;
            p.Gravity = gravity;
            p.T.localScale = Vector3.one * size;
            active.Add(p);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                p.Life -= dt;
                if (p.Life <= 0f || p.T == null)
                {
                    if (p.T != null) { p.T.gameObject.SetActive(false); pool.Push(p); }
                    active.RemoveAt(i);
                    continue;
                }
                if (p.Gravity) p.Velocity += Vector3.down * 18f * dt;
                else p.Velocity *= 1f - 2.5f * dt; // dust slows down and drifts
                p.T.position += p.Velocity * dt;
                if (p.T.position.y < 0.02f && p.Gravity) { p.T.position = new Vector3(p.T.position.x, 0.02f, p.T.position.z); p.Velocity *= 0.3f; }
                p.T.localScale = Vector3.one * p.Size * (p.Life / p.MaxLife);
            }
        }

        static bool Visible(Vector3 pos) => FogOfWar.Instance == null || FogOfWar.Instance.IsVisible(pos);

        /// <summary>Bright sparks when steel meets steel.</summary>
        public static void Sparks(Vector3 pos, int count = 6)
        {
            if (!Visible(pos)) return;
            var fx = Get();
            for (int i = 0; i < count; i++)
            {
                var c = Color.Lerp(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.6f, 0.15f), Random.value);
                fx.Emit(pos, c, Random.insideUnitSphere * 4f + Vector3.up * 3f, 0.08f, Random.Range(0.25f, 0.45f), true);
            }
        }

        /// <summary>Small chips flying off (wood, stone, gold...).</summary>
        public static void Chips(Vector3 pos, Color color, int count = 4)
        {
            if (!Visible(pos)) return;
            var fx = Get();
            for (int i = 0; i < count; i++)
                fx.Emit(pos, Color.Lerp(color, Color.black, Random.value * 0.3f), Random.insideUnitSphere * 2.5f + Vector3.up * 3.5f,
                    Random.Range(0.08f, 0.16f), Random.Range(0.5f, 0.8f), true);
        }

        /// <summary>A puff of dust, e.g. when a building is finished or falls.</summary>
        public static void Dust(Vector3 pos, float radius, int count = 12)
        {
            if (!Visible(pos)) return;
            var fx = Get();
            for (int i = 0; i < count; i++)
            {
                var offset = new Vector3(Random.Range(-radius, radius), Random.Range(0f, 0.6f), Random.Range(-radius, radius));
                var c = Color.Lerp(new Color(0.75f, 0.68f, 0.55f), new Color(0.55f, 0.5f, 0.42f), Random.value);
                var vel = new Vector3(offset.x, 0, offset.z).normalized * Random.Range(0.5f, 2f) + Vector3.up * Random.Range(0.8f, 2.2f);
                fx.Emit(pos + offset, c, vel, Random.Range(0.3f, 0.7f), Random.Range(0.8f, 1.5f), false);
            }
        }

        // ---------- Markers ----------

        /// <summary>A coloured ring on the ground that shrinks away: shows where an order was given.</summary>
        public static void OrderMarker(Vector3 pos, Color color)
        {
            var ring = LowPoly.Part(LowPoly.Ring, Get().transform, new Vector3(pos.x, 0.06f, pos.z), Vector3.one * 1.6f, color);
            ring.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.AddComponent<Tween>().ScaleTo(Vector3.one * 0.2f, 0.45f, destroyWhenDone: true);
        }

        // ---------- Death ----------

        /// <summary>Leaves the unit's model behind as a body that topples over and sinks into the ground.</summary>
        public static void Corpse(Unit unit)
        {
            if (unit == null) return;
            var body = new GameObject("Fallen " + unit.DisplayName).transform;
            body.SetParent(Get().transform, true);
            body.position = unit.transform.position;
            body.rotation = unit.transform.rotation;
            var parts = new List<Transform>();
            foreach (Transform child in unit.transform) parts.Add(child);
            foreach (var child in parts)
            {
                if (child.name == "SelectionRing" || child.name == "HoverRing") continue;
                child.SetParent(body, true);
            }
            body.gameObject.AddComponent<Sinker>().Init(fallAngle: Random.value < 0.5f ? 85f : -85f, delay: 2.5f, depth: 2.5f);
        }

        /// <summary>A building crumbles: the model sinks with a cloud of dust and leaves rubble behind.</summary>
        public static void Collapse(Building b)
        {
            if (b == null) return;
            var ruin = new GameObject("Ruins of " + b.Stats.Name).transform;
            ruin.SetParent(Get().transform, true);
            ruin.position = b.transform.position;
            ruin.rotation = b.transform.rotation;
            var model = b.transform.Find("Model");
            if (model != null) model.SetParent(ruin, true);
            ruin.gameObject.AddComponent<Sinker>().Init(fallAngle: 0f, delay: 0f, depth: b.Stats.ModelHeight + 1f, sinkTime: 2.2f);

            // Rubble that stays for a while
            var rubble = new GameObject("Rubble").transform;
            rubble.SetParent(Get().transform, true);
            rubble.position = b.transform.position;
            Vector2 half = b.HalfExtents;
            int rocks = Mathf.Clamp(Mathf.RoundToInt(half.x * half.y * 1.5f), 4, 20);
            for (int i = 0; i < rocks; i++)
            {
                var p = new Vector3(Random.Range(-half.x, half.x), 0.1f, Random.Range(-half.y, half.y));
                var grey = Color.Lerp(new Color(0.45f, 0.43f, 0.4f), new Color(0.6f, 0.58f, 0.54f), Random.value);
                LowPoly.Part(LowPoly.Rock(Random.Range(0, 6)), rubble, p, new Vector3(0.6f, 0.35f, 0.5f) * Random.Range(0.6f, 1.5f), grey);
            }
            rubble.gameObject.AddComponent<Sinker>().Init(fallAngle: 0f, delay: 25f, depth: 1f, sinkTime: 3f);
            Dust(b.transform.position, Mathf.Max(half.x, half.y), 30);
        }
    }

    /// <summary>Topples an object over, waits, then sinks it into the ground and removes it.</summary>
    public class Sinker : MonoBehaviour
    {
        float fallAngle, delay, depth, sinkTime = 2f, timer;
        Quaternion startRot;
        Vector3 startPos;

        public void Init(float fallAngle, float delay, float depth, float sinkTime = 2f)
        {
            this.fallAngle = fallAngle; this.delay = delay; this.depth = depth; this.sinkTime = sinkTime;
            startRot = transform.rotation;
            startPos = transform.position;
        }

        void Update()
        {
            timer += Time.deltaTime;
            const float fallTime = 0.4f;
            if (fallAngle != 0f)
            {
                float f = Mathf.Clamp01(timer / fallTime);
                f = f * f; // speed up as it falls
                transform.rotation = startRot * Quaternion.Euler(0, 0, fallAngle * f);
            }
            float sinkStart = Mathf.Max(delay, fallAngle != 0f ? fallTime : 0f);
            if (timer > sinkStart)
            {
                float s = Mathf.Clamp01((timer - sinkStart) / sinkTime);
                transform.position = startPos + Vector3.down * depth * s;
                if (s >= 1f) Destroy(gameObject);
            }
        }
    }

    /// <summary>Smoothly scales an object to a target size (used for markers and little "punch" effects).</summary>
    public class Tween : MonoBehaviour
    {
        Vector3 from, to;
        float duration, t;
        bool destroy, punch;

        public void ScaleTo(Vector3 target, float seconds, bool destroyWhenDone = false)
        {
            from = transform.localScale; to = target; duration = seconds; t = 0f; destroy = destroyWhenDone; punch = false;
            enabled = true;
        }

        /// <summary>Briefly grow then return to normal size, e.g. when hit or selected.</summary>
        public void Punch(Vector3 normalScale, float amount, float seconds)
        {
            to = normalScale; from = normalScale * (1f + amount); duration = seconds; t = 0f; destroy = false; punch = true;
            transform.localScale = from;
            enabled = true;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            float eased = punch ? 1f - (1f - k) * (1f - k) : k;
            transform.localScale = Vector3.LerpUnclamped(from, to, eased);
            if (k >= 1f)
            {
                if (destroy) Destroy(gameObject);
                else enabled = false;
            }
        }
    }
}
