using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Builds the whole game at runtime: ground, light, camera, both houses' bases,
    /// resources, and the manager objects. No prefabs or scene setup needed.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Tooltip("Change to get a different random scattering of trees.")]
        public int randomSeed = 1234;

        /// <summary>
        /// Lets you press Play in ANY scene (even an empty one) and get the game.
        /// If you later build your own scenes, remove this method.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindAnyObjectByType<GameBootstrap>() == null)
                new GameObject("Crownfall Game").AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            Random.InitState(randomSeed);
            NavGrid.Init(GameData.MapSize);

            var gm = gameObject.AddComponent<GameManager>();
            CreateGround();
            CreateLight();

            Vector3 playerKeep = new Vector3(-45, 0, -45);
            Vector3 enemyKeep = new Vector3(45, 0, 45);
            CreateBase(gm.Player, playerKeep, 1f);
            CreateBase(gm.Enemy, enemyKeep, -1f);
            CreateMiddle();
            ScatterDecorations();

            var cam = CreateCamera();
            cam.FocusOn(playerKeep + new Vector3(6, 0, 6));

            gameObject.AddComponent<FogOfWar>();
            gameObject.AddComponent<PlayerController>();
            gameObject.AddComponent<HUD>();
            gameObject.AddComponent<EnemyAI>().Init(gm.Enemy, gm.Player);
        }

        void CreateGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(GameData.MapSize / 10f, 1f, GameData.MapSize / 10f);
            Shapes.Paint(ground, new Color(0.36f, 0.52f, 0.27f));
            var paint = ground.GetComponent<Renderer>().material;
            if (paint.HasProperty("_Glossiness")) paint.SetFloat("_Glossiness", 0f);
            if (paint.HasProperty("_Smoothness")) paint.SetFloat("_Smoothness", 0f);

            // Scenery is parented to the ground so it is cleaned up with it on restart.
            scenery = new GameObject("Scenery").transform;
            scenery.SetParent(ground.transform, true);
            var earth = new Color(0.52f, 0.43f, 0.3f);
            Models.GroundPatch(scenery, new Vector3(-45, 0, -45), 10f, earth);
            Models.GroundPatch(scenery, new Vector3(45, 0, 45), 10f, earth);
        }

        Transform scenery;

        /// <summary>Little rocks, bushes and flowers so the grass isn't empty. Purely decorative.</summary>
        void ScatterDecorations()
        {
            float half = GameManager.HalfMap - 2f;
            for (int i = 0; i < 260; i++)
            {
                var p = new Vector3(Random.Range(-half, half), 0, Random.Range(-half, half));
                if (Vector3.Distance(p, new Vector3(-45, 0, -45)) < 11f) continue;
                if (Vector3.Distance(p, new Vector3(45, 0, 45)) < 11f) continue;
                if (!NavGrid.IsWalkable(p)) continue;
                Models.Decoration(scenery, p);
            }
        }

        void CreateLight()
        {
            // Soft sky/ground ambient light so shadows aren't pitch black
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.52f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.24f);

            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) return; // scene already has a sun
            var go = new GameObject("Sun");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.96f, 0.88f);     // warm afternoon sun
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.7f;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        RTSCameraController CreateCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.7f, 0.85f);
            cam.farClipPlane = 400f;
            var ctrl = cam.GetComponent<RTSCameraController>();
            if (ctrl == null) ctrl = cam.gameObject.AddComponent<RTSCameraController>();
            return ctrl;
        }

        /// <summary>A Keep, four peasants, a gold mine and two woods. "s" mirrors the layout for the other corner.</summary>
        void CreateBase(Faction f, Vector3 keepPos, float s)
        {
            Building.Create(BuildingType.Keep, f, keepPos, complete: true);

            ResourceNode.CreateGoldMine(keepPos + new Vector3(11f, 0, -2f) * s);
            Forest(keepPos + new Vector3(-6f, 0, 12f) * s, 5, 4);
            Forest(keepPos + new Vector3(-14f, 0, -2f) * s, 3, 6);

            for (int i = 0; i < 4; i++)
            {
                var p = keepPos + new Vector3(4.5f + i * 1.0f, 0, 4.5f) * s;
                var u = Unit.Create(UnitType.Peasant, f, p);
                // Start two on gold and two on wood.
                var node = ResourceNode.FindNearest(i < 2 ? ResourceType.Gold : ResourceType.Wood, p, 40f);
                if (node != null) u.OrderGather(node);
            }
        }

        void CreateMiddle()
        {
            // Two contested gold mines, plus woods scattered across the map.
            ResourceNode.CreateGoldMine(new Vector3(-14, 0, 16), 4000);
            ResourceNode.CreateGoldMine(new Vector3(14, 0, -16), 4000);
            Forest(new Vector3(0, 0, 0), 3, 3);
            Forest(new Vector3(-30, 0, 20), 4, 3);
            Forest(new Vector3(30, 0, -20), 4, 3);
            Forest(new Vector3(-50, 0, 30), 3, 5);
            Forest(new Vector3(50, 0, -30), 3, 5);

            float half = GameManager.HalfMap - 3f;
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector3(Random.Range(-half, half), 0, Random.Range(-half, half));
                // Keep the bases and the roads between them clear.
                if (Vector3.Distance(p, new Vector3(-45, 0, -45)) < 20f) continue;
                if (Vector3.Distance(p, new Vector3(45, 0, 45)) < 20f) continue;
                if (Mathf.Abs(p.x - p.z) < 10f) continue;
                if (GameManager.IsAreaFree(p, 0.6f)) ResourceNode.CreateTree(p);
            }
        }

        static void Forest(Vector3 center, int cols, int rows)
        {
            const float spacing = 1.9f;
            for (int x = 0; x < cols; x++)
                for (int z = 0; z < rows; z++)
                {
                    var p = center + new Vector3((x - (cols - 1) * 0.5f) * spacing + Random.Range(-0.3f, 0.3f), 0,
                                                 (z - (rows - 1) * 0.5f) * spacing + Random.Range(-0.3f, 0.3f));
                    ResourceNode.CreateTree(GameManager.ClampToMap(p));
                }
        }
    }
}
