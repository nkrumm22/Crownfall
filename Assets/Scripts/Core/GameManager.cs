using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crownfall
{
    /// <summary>Holds the two factions, checks for victory/defeat and offers shared helpers.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public Faction Player { get; private set; }
        /// <summary>The computer-controlled houses. Everyone fights everyone.</summary>
        public readonly List<Faction> Rivals = new List<Faction>();
        public readonly List<Faction> Factions = new List<Faction>();

        public bool IsGameOver { get; private set; }
        public Faction Winner { get; private set; }
        public float GameTime => Time.timeSinceLevelLoad;

        float checkTimer;

        void Awake()
        {
            Instance = this;
            Player = new Faction(0, "House Ardent", new Color(0.2f, 0.45f, 0.95f), true);
            Rivals.Add(new Faction(1, "House Morvane", new Color(0.85f, 0.15f, 0.15f), false));
            Rivals.Add(new Faction(2, "House Thornwick", new Color(0.6f, 0.3f, 0.8f), false));
            Factions.Add(Player);
            Factions.AddRange(Rivals);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (IsGameOver)
            {
                if (GameInput.Pressed(GKey.R)) Restart();
                return;
            }

            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f) return;
            checkTimer = 0.5f;

            // A house is defeated when it has no buildings left.
            foreach (var f in Factions)
            {
                if (f.Defeated || f.Buildings.Count > 0) continue;
                f.Defeated = true;
                if (!f.IsPlayer) HUD.Flash($"{f.Name} has fallen!", SoundId.Horn);
            }

            if (Player.Defeated)
            {
                IsGameOver = true;
                OnGameOver(false);
                Winner = Rivals.Where(r => !r.Defeated).OrderByDescending(r => r.Buildings.Count).FirstOrDefault();
            }
            else if (Rivals.All(r => r.Defeated))
            {
                IsGameOver = true;
                Winner = Player;
                OnGameOver(true);
            }
        }

        void OnGameOver(bool won)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.StopMusic();
            SoundManager.PlayUI(won ? SoundId.Victory : SoundId.Defeat, 0.9f);
        }

        /// <summary>Wipe the map and start a fresh game (works in any scene).</summary>
        public void Restart()
        {
            foreach (var e in Entity.All.ToArray()) if (e != null) Destroy(e.gameObject);
            foreach (var n in ResourceNode.All.ToArray()) if (n != null) Destroy(n.gameObject);
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
            Fx.Clear();
            if (SoundManager.Instance != null) SoundManager.Instance.ResumeMusic();
            var ground = GameObject.Find("Ground");
            if (ground != null) Destroy(ground);
            Destroy(gameObject); // the bootstrap, this manager, the player controller, HUD and AI
            new GameObject("Restarter").AddComponent<Restarter>();
        }

        public void OnEntityDied(Entity e)
        {
            if (PlayerController.Instance != null) PlayerController.Instance.OnEntityDied(e);
        }

        // ---------- Shared helpers ----------

        public static float HalfMap => GameData.MapSize * 0.5f - 1f;

        public static Vector3 ClampToMap(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -HalfMap, HalfMap);
            p.z = Mathf.Clamp(p.z, -HalfMap, HalfMap);
            return p;
        }

        /// <summary>Can a building with this footprint radius be placed here?</summary>
        public static bool IsAreaFree(Vector3 pos, float radius)
        {
            if (Mathf.Abs(pos.x) > HalfMap - radius || Mathf.Abs(pos.z) > HalfMap - radius) return false;
            foreach (var b in Building.Active)
                if (b != null && Entity.FlatDistance(pos, b.Position) < radius + b.Radius + 1f) return false;
            foreach (var n in ResourceNode.All)
                if (n != null && Entity.FlatDistance(pos, n.Position) < radius + n.Radius + 0.8f) return false;
            return true;
        }

        /// <summary>Where the mouse ray hits the flat ground (y = 0).</summary>
        public static bool GroundPointUnderMouse(out Vector3 point)
        {
            point = Vector3.zero;
            var cam = Camera.main;
            if (cam == null) return false;
            var ray = cam.ScreenPointToRay(GameInput.MousePosition);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (!ground.Raycast(ray, out float enter)) return false;
            point = ray.GetPoint(enter);
            return true;
        }
    }

    /// <summary>Waits one frame (so the old objects are really gone) and then builds a new game.</summary>
    public class Restarter : MonoBehaviour
    {
        void Start()
        {
            new GameObject("Crownfall Game").AddComponent<GameBootstrap>();
            Destroy(gameObject);
        }
    }
}
