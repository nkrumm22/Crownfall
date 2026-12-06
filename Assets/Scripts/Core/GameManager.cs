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
        /// <summary>True if the game was won by holding the Throne.</summary>
        public bool WonByThrone { get; private set; }
        /// <summary>Seconds since this game started (stops while paused).</summary>
        public float GameTime { get; private set; }
        public bool IsPaused { get; private set; }

        float checkTimer;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            var house = GameSettings.Houses[Mathf.Clamp(GameSettings.PlayerHouse, 0, GameSettings.Houses.Length - 1)];
            Player = new Faction(0, house.Name, house.Color, true);
            var rivals = GameSettings.RivalHouses();
            for (int i = 0; i < rivals.Length; i++)
                Rivals.Add(new Faction(i + 1, rivals[i].Name, rivals[i].Color, false));
            Factions.Add(Player);
            Factions.AddRange(Rivals);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        /// <summary>Freeze or unfreeze the game (the pause menu uses this).</summary>
        public void SetPaused(bool paused)
        {
            if (IsGameOver) paused = false;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        void Update()
        {
            if (IsGameOver)
            {
                if (GameInput.Pressed(GKey.R)) Restart();
                return;
            }
            GameTime += Time.deltaTime;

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

            // Holding the Throne long enough wins outright.
            var throne = Throne.Instance;
            if (throne != null && throne.Owner != null && !throne.Owner.Defeated && throne.HoldTime >= GameData.ThroneHoldToWin)
            {
                IsGameOver = true;
                WonByThrone = true;
                Winner = throne.Owner;
                OnGameOver(Winner == Player);
                return;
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

        /// <summary>Wipe the map and start a fresh game (works in any scene). toMenu: go back to the main menu instead.</summary>
        public void Restart(bool toMenu = false)
        {
            GameSettings.ShowMenu = toMenu;
            SetPaused(false);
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
            if (Water.Overlaps(pos, radius + 0.5f)) return false;
            if (Throne.Instance != null && Entity.FlatDistance(pos, Throne.Instance.Position) < radius + GameData.ThroneRadius + 1f) return false;
            foreach (var b in Building.Active)
                if (b != null && Entity.FlatDistance(pos, b.Position) < radius + b.Radius + 1f) return false;
            foreach (var n in ResourceNode.All)
                if (n != null && Entity.FlatDistance(pos, n.Position) < radius + n.Radius + 0.8f) return false;
            return true;
        }

        /// <summary>
        /// Can a building with this rectangular footprint go here? Used for walls and gates, which
        /// may touch other wall pieces end to end (other buildings need a 1 m gap).
        /// </summary>
        public static bool IsFootprintFree(Vector3 pos, Vector2 half, bool wallPiece)
        {
            if (Mathf.Abs(pos.x) > HalfMap - half.x || Mathf.Abs(pos.z) > HalfMap - half.y) return false;
            float r = Mathf.Max(half.x, half.y);
            if (Throne.Instance != null && Entity.FlatDistance(pos, Throne.Instance.Position) < r + GameData.ThroneRadius) return false;
            foreach (var w in Water.Areas)
                if (pos.x + half.x > w.xMin - 0.3f && pos.x - half.x < w.xMax + 0.3f &&
                    pos.z + half.y > w.yMin - 0.3f && pos.z - half.y < w.yMax + 0.3f) return false;
            foreach (var b in Building.Active)
            {
                if (b == null) continue;
                float gap = wallPiece && b.IsWallPiece ? -0.01f : 1f; // wall pieces may touch each other
                Vector2 h = b.HalfExtents;
                if (Mathf.Abs(pos.x - b.Position.x) < half.x + h.x + gap && Mathf.Abs(pos.z - b.Position.z) < half.y + h.y + gap) return false;
            }
            foreach (var n in ResourceNode.All)
            {
                if (n == null) continue;
                float dx = Mathf.Max(Mathf.Abs(n.Position.x - pos.x) - half.x, 0f);
                float dz = Mathf.Max(Mathf.Abs(n.Position.z - pos.z) - half.y, 0f);
                if (dx * dx + dz * dz < (n.Radius + 0.5f) * (n.Radius + 0.5f)) return false;
            }
            foreach (var u in Unit.Active)
            {
                if (u == null || !u.IsAlive || u.Faction.IsPlayer) continue; // can't wall in an enemy's face
                if (Mathf.Abs(u.Position.x - pos.x) < half.x + u.Radius && Mathf.Abs(u.Position.z - pos.z) < half.y + u.Radius) return false;
            }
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
