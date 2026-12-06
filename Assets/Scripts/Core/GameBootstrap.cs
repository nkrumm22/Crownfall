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
            SoundManager.Ensure();
            if (GameSettings.ShowMenu)
            {
                // First launch (or "Main Menu" was chosen): show the title screen instead of a game.
                MainMenu.Show(gameObject);
                return;
            }

            Random.InitState(randomSeed);
            NavGrid.Init(GameData.MapSize);
            Water.Clear();

            var gm = gameObject.AddComponent<GameManager>();
            CreateGround();
            SetupLighting();

            Vector3 playerKeep = KeepSpots[0];
            CreateBase(gm.Player, playerKeep, new Vector2(1, 1));
            Vector2[] mirrors = { new Vector2(-1, -1), new Vector2(-1, 1) };
            for (int i = 0; i < gm.Rivals.Count; i++)
                CreateBase(gm.Rivals[i], KeepSpots[i + 1], mirrors[i]);
            Throne.Create(Vector3.zero, scenery); // first, so nothing gets placed on its plaza
            if (GameSettings.Map == MapId.Riverlands) CreateRiverlands();
            else CreateMiddle();
            ScatterDecorations();

            var cam = CreateCamera();
            cam.FocusOn(playerKeep + new Vector3(6, 0, 6));

            gameObject.AddComponent<FogOfWar>();
            gameObject.AddComponent<PlayerController>();
            gameObject.AddComponent<HUD>();
            gameObject.AddComponent<PauseMenu>();
            foreach (var rival in gm.Rivals)
                gameObject.AddComponent<EnemyAI>().Init(rival);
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
        }

        Transform scenery;

        /// <summary>Little rocks, bushes and flowers so the grass isn't empty. Purely decorative.</summary>
        void ScatterDecorations()
        {
            float half = GameManager.HalfMap - 2f;
            for (int i = 0; i < 260; i++)
            {
                var p = new Vector3(Random.Range(-half, half), 0, Random.Range(-half, half));
                bool nearBase = false;
                foreach (var k in KeepSpots) if (Vector3.Distance(p, k) < 11f) nearBase = true;
                foreach (var b in bridges) if (Vector3.Distance(p, b) < 6f) nearBase = true;
                if (p.magnitude < GameData.ThroneRadius + 1f) nearBase = true; // the Throne's plaza
                if (nearBase) continue;
                if (!NavGrid.IsWalkable(p)) continue;
                Models.Decoration(scenery, p);
            }
        }

        /// <summary>Sun and sky light. Public so the main menu can use it too.</summary>
        public static void SetupLighting()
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
            ctrl.enabled = true; // the main menu switches it off while it circles the camera
            return ctrl;
        }

        /// <summary>
        /// A Keep, four peasants, a gold mine and two woods. "m" mirrors the layout so the
        /// resources always sit on the side facing the middle of the map.
        /// </summary>
        void CreateBase(Faction f, Vector3 keepPos, Vector2 m)
        {
            Vector3 Off(float x, float z) => keepPos + new Vector3(x * m.x, 0, z * m.y);

            Building.Create(BuildingType.Keep, f, keepPos, complete: true);
            Models.GroundPatch(scenery, keepPos, 10f, new Color(0.52f, 0.43f, 0.3f));

            ResourceNode.CreateGoldMine(Off(11f, -2f));
            Forest(Off(-6f, 12f), 5, 4);
            Forest(Off(-14f, -2f), 3, 6);

            for (int i = 0; i < 4; i++)
            {
                var p = Off(4.5f + i * 1.0f, 4.5f);
                var u = Unit.Create(UnitType.Peasant, f, p);
                // Start two on gold and two on wood.
                var node = ResourceNode.FindNearest(i < 2 ? ResourceType.Gold : ResourceType.Wood, p, 40f, f);
                if (node != null) u.OrderGather(node);
            }
        }

        static readonly Vector3[] KeepSpots = { new Vector3(-45, 0, -45), new Vector3(45, 0, 45), new Vector3(45, 0, -45) };

        void CreateMiddle()
        {
            // Contested gold mines between the houses, plus woods scattered across the map.
            ResourceNode.CreateGoldMine(new Vector3(-14, 0, 16), 4000);
            ResourceNode.CreateGoldMine(new Vector3(14, 0, -16), 4000);
            ResourceNode.CreateGoldMine(new Vector3(22, 0, 8), 4000);
            ResourceNode.CreateGoldMine(new Vector3(-40, 0, 40), 3000); // empty corner: worth expanding toward
            Forest(new Vector3(-20, 0, -4), 3, 3);
            Forest(new Vector3(-30, 0, 20), 4, 3);
            Forest(new Vector3(-8, 0, -30), 4, 3);
            Forest(new Vector3(30, 0, 18), 3, 4);
            Forest(new Vector3(-55, 0, 25), 3, 5);

            float half = GameManager.HalfMap - 3f;
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector3(Random.Range(-half, half), 0, Random.Range(-half, half));
                // Keep the bases and the roads between them clear.
                bool nearBase = false;
                foreach (var k in KeepSpots) if (Vector3.Distance(p, k) < 20f) nearBase = true;
                if (nearBase) continue;
                if (Mathf.Abs(p.x - p.z) < 10f || Mathf.Abs(p.x + p.z) < 10f || Mathf.Abs(p.z + 45f) < 6f) continue;
                if (GameManager.IsAreaFree(p, 0.6f)) ResourceNode.CreateTree(p);
            }
        }

        readonly System.Collections.Generic.List<Vector3> bridges = new System.Collections.Generic.List<Vector3>();

        /// <summary>
        /// Riverlands: two rivers cut the map into four quarters. Each river has two bridges, and the
        /// rivers sink underground at the Throne's plaza in the middle, so the Throne is a crossing too.
        /// </summary>
        void CreateRiverlands()
        {
            const float E = 70f;   // map edge
            const float R = 3f;    // half the river's width
            const float B = 35f;   // bridge distance from the centre
            const float G = 3.5f;  // half the bridge gap

            const float C = GameData.ThroneRadius + 2f; // the dry plaza around the Throne

            // East-west river (z = 0) and north-south river (x = 0), each broken at two bridges and at the plaza.
            Water.Add(scenery, -E, -R, -B - G, R); Water.Add(scenery, -B + G, -R, -C, R);
            Water.Add(scenery, C, -R, B - G, R); Water.Add(scenery, B + G, -R, E, R);
            Water.Add(scenery, -R, -E, R, -B - G); Water.Add(scenery, -R, -B + G, R, -C);
            Water.Add(scenery, -R, C, R, B - G); Water.Add(scenery, -R, B + G, R, E);

            Water.Bridge(scenery, new Vector3(-B, 0, 0), 2 * R + 2f, 2 * G, alongX: false);
            Water.Bridge(scenery, new Vector3(B, 0, 0), 2 * R + 2f, 2 * G, alongX: false);
            Water.Bridge(scenery, new Vector3(0, 0, -B), 2 * R + 2f, 2 * G, alongX: true);
            Water.Bridge(scenery, new Vector3(0, 0, B), 2 * R + 2f, 2 * G, alongX: true);
            bridges.AddRange(new[] { new Vector3(-B, 0, 0), new Vector3(B, 0, 0), new Vector3(0, 0, -B), new Vector3(0, 0, B) });

            // A rich gold mine in each quarter near the lake, and one in the empty north-west corner.
            ResourceNode.CreateGoldMine(new Vector3(-15, 0, 15), 3500);
            ResourceNode.CreateGoldMine(new Vector3(15, 0, 15), 3500);
            ResourceNode.CreateGoldMine(new Vector3(15, 0, -15), 3500);
            ResourceNode.CreateGoldMine(new Vector3(-15, 0, -15), 3500);
            ResourceNode.CreateGoldMine(new Vector3(-45, 0, 45), 3000);

            Forest(new Vector3(-28, 0, 24), 4, 3);
            Forest(new Vector3(24, 0, -28), 3, 4);
            Forest(new Vector3(26, 0, 24), 3, 3);
            Forest(new Vector3(-24, 0, -26), 3, 3);
            Forest(new Vector3(-58, 0, 22), 3, 5);
            Forest(new Vector3(-22, 0, 58), 5, 3);

            float half = GameManager.HalfMap - 3f;
            for (int i = 0; i < 80; i++)
            {
                var p = new Vector3(Random.Range(-half, half), 0, Random.Range(-half, half));
                bool keepClear = false;
                foreach (var k in KeepSpots) if (Vector3.Distance(p, k) < 20f) keepClear = true;
                foreach (var b in bridges) if (Vector3.Distance(p, b) < 10f) keepClear = true; // don't plug the bridges
                if (keepClear) continue;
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
