using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Fog of war for the human player. The map is split into 2 x 2 m cells, each one:
    ///   unexplored (black)  - never seen,
    ///   explored   (dimmed) - seen before, but no unit of yours is near it now,
    ///   visible    (clear)  - one of your units or buildings can see it right now.
    /// Enemy units are hidden outside visible cells. Enemy buildings stay on screen once spotted.
    /// (The AI opponent does not use fog: it plays with full map knowledge.)
    /// </summary>
    public class FogOfWar : MonoBehaviour
    {
        public static FogOfWar Instance { get; private set; }

        public const float CellSize = 2f;
        const byte Unexplored = 0, Explored = 1, Visible = 2;

        [Tooltip("Turn off to see the whole map (handy while testing).")]
        public bool fogEnabled = true;

        int size;
        float origin;
        byte[] state;
        Texture2D texture;
        Color32[] pixels;
        GameObject overlay;
        float timer;

        void Awake()
        {
            Instance = this;
            size = Mathf.CeilToInt(GameData.MapSize / CellSize);
            origin = -GameData.MapSize * 0.5f;
            state = new byte[size * size];
            pixels = new Color32[size * size];
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, // soft edges
                wrapMode = TextureWrapMode.Clamp,
            };
            CreateOverlay();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (overlay != null) Destroy(overlay);
        }

        /// <summary>A big see-through square lying just above the ground, painted with the fog texture.</summary>
        void CreateOverlay()
        {
            overlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
            overlay.name = "Fog Of War";
            Destroy(overlay.GetComponent<Collider>());
            overlay.transform.position = new Vector3(0, 0.12f, 0);
            overlay.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            overlay.transform.localScale = new Vector3(GameData.MapSize, GameData.MapSize, 1f);
            var shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { mainTexture = texture, color = Color.white };
            var r = overlay.GetComponent<Renderer>();
            r.material = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.1f;
            Recompute();
            ApplyToObjects();
            UpdateTexture();
        }

        // ---------- Queries ----------

        int Index(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - origin) / CellSize);
            int z = Mathf.FloorToInt((p.z - origin) / CellSize);
            if (x < 0 || z < 0 || x >= size || z >= size) return -1;
            return z * size + x;
        }

        public bool IsVisible(Vector3 p)
        {
            if (!fogEnabled) return true;
            int i = Index(p);
            return i >= 0 && state[i] == Visible;
        }

        public bool IsExplored(Vector3 p)
        {
            if (!fogEnabled) return true;
            int i = Index(p);
            return i >= 0 && state[i] != Unexplored;
        }

        /// <summary>Can the player see this entity right now? Own things always count as seen.</summary>
        public static bool PlayerCanSee(Entity e)
        {
            if (e == null) return false;
            if (Instance == null || e.Faction == null || e.Faction.IsPlayer) return true;
            return e.VisibleToPlayer;
        }

        // ---------- Updating ----------

        void Recompute()
        {
            for (int i = 0; i < state.Length; i++)
                if (state[i] == Visible) state[i] = Explored;

            var gm = GameManager.Instance;
            if (gm == null) return;
            foreach (var u in gm.Player.Units)
                if (u != null) Reveal(u.Position, u.Stats.Sight + 2f);
            foreach (var b in gm.Player.Buildings)
            {
                if (b == null) continue;
                float sight = b.Type == BuildingType.Watchtower && b.IsComplete ? 14f : b.IsComplete ? 8f : 3f;
                Reveal(b.Position, b.Radius + sight);
            }
        }

        void Reveal(Vector3 center, float radius)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt((center.x - radius - origin) / CellSize));
            int maxX = Mathf.Min(size - 1, Mathf.FloorToInt((center.x + radius - origin) / CellSize));
            int minZ = Mathf.Max(0, Mathf.FloorToInt((center.z - radius - origin) / CellSize));
            int maxZ = Mathf.Min(size - 1, Mathf.FloorToInt((center.z + radius - origin) / CellSize));
            float r2 = radius * radius;
            for (int z = minZ; z <= maxZ; z++)
                for (int x = minX; x <= maxX; x++)
                {
                    float cx = origin + (x + 0.5f) * CellSize - center.x;
                    float cz = origin + (z + 0.5f) * CellSize - center.z;
                    if (cx * cx + cz * cz <= r2) state[z * size + x] = Visible;
                }
        }

        /// <summary>Show or hide enemy units, enemy buildings and resources based on the fog.</summary>
        void ApplyToObjects()
        {
            foreach (var e in Entity.All)
            {
                if (e == null || e.Faction == null) continue;
                bool show;
                if (e.Faction.IsPlayer) show = true;
                else if (e is Building b)
                {
                    if (BuildingInSight(b)) b.SeenByPlayer = true;
                    show = b.SeenByPlayer;
                }
                else show = IsVisible(e.Position);
                e.SetVisibleToPlayer(show);
            }
            foreach (var n in ResourceNode.All)
                if (n != null) n.SetVisibleToPlayer(IsExplored(n.Position));
        }

        bool BuildingInSight(Building b)
        {
            if (IsVisible(b.Position)) return true;
            Vector3 h = b.Stats.Size * 0.5f;
            return IsVisible(b.Position + new Vector3(h.x, 0, h.z)) || IsVisible(b.Position + new Vector3(-h.x, 0, h.z)) ||
                   IsVisible(b.Position + new Vector3(h.x, 0, -h.z)) || IsVisible(b.Position + new Vector3(-h.x, 0, -h.z));
        }

        void UpdateTexture()
        {
            overlay.SetActive(fogEnabled);
            if (!fogEnabled) return;
            for (int i = 0; i < state.Length; i++)
            {
                byte a = state[i] == Visible ? (byte)0 : state[i] == Explored ? (byte)140 : (byte)255;
                pixels[i] = new Color32(0, 0, 0, a);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }
    }
}
