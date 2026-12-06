using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// The title screen. Pick your house, the map, how many rivals and how hard they play,
    /// then press Start. Behind the menu, the camera slowly circles three little castles.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        Transform backdrop;
        Camera cam;
        float orbit;

        /// <summary>Called by GameBootstrap instead of building a game.</summary>
        public static void Show(GameObject host)
        {
            host.AddComponent<MainMenu>();
        }

        void Start()
        {
            Time.timeScale = 1f;
            SoundManager.Ensure().ResumeMusic();
            GameBootstrap.SetupLighting();
            BuildBackdrop();
        }

        void BuildBackdrop()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.7f, 0.85f);
            var rts = cam.GetComponent<RTSCameraController>();
            if (rts != null) rts.enabled = false; // the menu moves the camera itself

            backdrop = new GameObject("Menu Backdrop").transform;
            backdrop.SetParent(transform, false);
            LowPoly.Part(LowPoly.Prism(24), backdrop, new Vector3(0, -0.5f, 0), new Vector3(70, 0.5f, 70), new Color(0.36f, 0.52f, 0.27f));
            Models.GroundPatch(backdrop, Vector3.zero, 6f, new Color(0.52f, 0.43f, 0.3f));

            // One small castle per house, in a triangle.
            for (int i = 0; i < GameSettings.Houses.Length; i++)
            {
                float a = i * Mathf.PI * 2f / GameSettings.Houses.Length;
                var keep = new GameObject(GameSettings.Houses[i].Name).transform;
                keep.SetParent(backdrop, false);
                keep.localPosition = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 11f;
                keep.localRotation = Quaternion.LookRotation(-keep.localPosition);
                Models.BuildBuilding(BuildingType.Keep, GameSettings.Houses[i].Color, keep);
            }

            var rng = new System.Random(7);
            for (int i = 0; i < 40; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = 17f + (float)rng.NextDouble() * 14f;
                var tree = new GameObject("Tree").transform;
                tree.SetParent(backdrop, false);
                tree.localPosition = new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d);
                Models.BuildTree(tree);
            }
            for (int i = 0; i < 30; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = 4f + (float)rng.NextDouble() * 20f;
                Models.Decoration(backdrop, new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d));
            }
        }

        void Update()
        {
            if (cam == null) return;
            orbit += Time.unscaledDeltaTime * 4f;
            var dir = Quaternion.Euler(0, orbit, 0) * new Vector3(0, 0, -1);
            cam.transform.position = dir * 34f + Vector3.up * 16f;
            cam.transform.LookAt(new Vector3(0, 2f, 0));
        }

        void OnGUI()
        {
            MenuUI.Begin();
            float W = MenuUI.W, H = MenuUI.H;

            GUI.Label(new Rect(0, 30, W, 80), "CROWNFALL", MenuUI.Title);
            GUI.Label(new Rect(0, 105, W, 26), "<i>Three houses. One throne.</i>", MenuUI.Center);

            var panel = new Rect(W * 0.5f - 380, 150, 760, 610);
            MenuUI.Panel(panel);
            float x = panel.x + 24, y = panel.y + 18, inner = panel.width - 48;

            // --- House ---
            GUI.Label(new Rect(x, y, inner, 26), "Your house", MenuUI.Header);
            y += 30;
            float hw = (inner - 20) / 3f;
            for (int i = 0; i < GameSettings.Houses.Length; i++)
            {
                var h = GameSettings.Houses[i];
                var r = new Rect(x + i * (hw + 10), y, hw, 74);
                if (MenuUI.Choice(r, "", GameSettings.PlayerHouse == i)) GameSettings.PlayerHouse = i;
                MenuUI.Box(new Rect(r.x + 10, r.y + 12, 18, 50), h.Color);                         // banner
                GUI.Label(new Rect(r.x + 36, r.y + 8, r.width - 40, 24), $"<b>{h.Name}</b>", MenuUI.Label);
                GUI.Label(new Rect(r.x + 36, r.y + 32, r.width - 40, 40), $"<i>{h.Motto}</i>", MenuUI.Small);
            }
            y += 90;

            // --- Map ---
            GUI.Label(new Rect(x, y, inner, 26), "Map", MenuUI.Header);
            y += 30;
            float mw = (inner - 10) / 2f;
            for (int i = 0; i < GameSettings.MapNames.Length; i++)
            {
                var r = new Rect(x + i * (mw + 10), y, mw, 58);
                if (MenuUI.Choice(r, "", (int)GameSettings.Map == i)) GameSettings.Map = (MapId)i;
                GUI.Label(new Rect(r.x + 12, r.y + 6, r.width - 20, 22), $"<b>{GameSettings.MapNames[i]}</b>", MenuUI.Label);
                GUI.Label(new Rect(r.x + 12, r.y + 28, r.width - 20, 28), GameSettings.MapBlurbs[i], MenuUI.Small);
            }
            y += 74;

            // --- Rivals and difficulty, side by side ---
            GUI.Label(new Rect(x, y, 220, 26), "Rival houses", MenuUI.Header);
            GUI.Label(new Rect(x + 260, y, 300, 26), "Difficulty", MenuUI.Header);
            y += 30;
            for (int n = 1; n <= 2; n++)
                if (MenuUI.Choice(new Rect(x + (n - 1) * 110, y, 100, 40), n == 1 ? "One" : "Two", GameSettings.RivalCount == n))
                    GameSettings.RivalCount = n;
            string[] diffNames = { "Easy", "Normal", "Hard" };
            for (int d = 0; d < 3; d++)
                if (MenuUI.Choice(new Rect(x + 260 + d * 160, y, 150, 40), diffNames[d], (int)GameSettings.Difficulty == d))
                    GameSettings.Difficulty = (Difficulty)d;
            y += 48;
            string diffText = GameSettings.Difficulty == Difficulty.Easy
                ? "Rivals gather slowly, never research, and first attack after about 7 minutes."
                : GameSettings.Difficulty == Difficulty.Normal
                    ? "A fair fight. Rivals scout, counter your army and first attack after about 4.5 minutes."
                    : "Rivals gather faster, attack after about 3 minutes, focus fire and defend with everything.";
            GUI.Label(new Rect(x + 260, y, inner - 260, 44), diffText, MenuUI.Small);
            y += 56;

            // --- Volume ---
            GUI.Label(new Rect(x, y, inner, 26), "Sound", MenuUI.Header);
            y += 30;
            MenuUI.VolumeSliders(new Rect(x, y, 360, 60));

            // --- Start / Quit ---
            if (MenuUI.Click(new Rect(panel.xMax - 24 - 240, panel.yMax - 120, 240, 56), "<b><size=22>Start Game</size></b>"))
                StartGame();
            if (MenuUI.Click(new Rect(panel.xMax - 24 - 240, panel.yMax - 56, 240, 36), "Quit"))
                MenuUI.Quit();

            GUI.Label(new Rect(0, H - 30, W, 24), "<size=12>Press Esc or P during a game to pause.</size>", MenuUI.Center);
        }

        void StartGame()
        {
            SoundManager.PlayUI(SoundId.Horn, 0.8f);
            GameSettings.ShowMenu = false;
            Destroy(gameObject); // takes the backdrop with it
            new GameObject("Restarter").AddComponent<Restarter>();
        }
    }
}
