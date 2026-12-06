using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Press P (or Esc with nothing selected) to freeze the game. From here you can resume,
    /// restart the same match, go back to the main menu, change the volume, or quit.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }

        int openedFrame = -1;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        bool IsOpen => GameManager.Instance != null && GameManager.Instance.IsPaused;

        public void Open()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.IsGameOver || gm.IsPaused) return;
            gm.SetPaused(true);
            openedFrame = Time.frameCount;
            SoundManager.PlayUI(SoundId.Click, 0.7f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            GameManager.Instance.SetPaused(false);
            SoundManager.PlayUI(SoundId.Click, 0.7f);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.IsGameOver) { if (gm.IsPaused) gm.SetPaused(false); return; }
            if (Time.frameCount == openedFrame) return; // the key that opened it shouldn't also close it

            if (GameInput.Pressed(GKey.P)) { if (IsOpen) Close(); else Open(); }
            else if (IsOpen && GameInput.Pressed(GKey.Escape)) Close();
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            GUI.depth = -10; // draw on top of the HUD
            MenuUI.Begin();
            float W = MenuUI.W, H = MenuUI.H;

            MenuUI.Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
            var panel = new Rect(W * 0.5f - 190, H * 0.5f - 250, 380, 500);
            MenuUI.Panel(panel);
            GUI.Label(new Rect(panel.x, panel.y + 16, panel.width, 50), "<size=36><b>Paused</b></size>",
                new GUIStyle(MenuUI.Center) { normal = { textColor = MenuUI.Gold } });

            float x = panel.x + 40, w = panel.width - 80, y = panel.y + 84;
            if (MenuUI.Click(new Rect(x, y, w, 46), "<b>Resume</b>")) Close();
            y += 56;
            if (MenuUI.Click(new Rect(x, y, w, 40), "Restart this match")) GameManager.Instance.Restart();
            y += 50;
            if (MenuUI.Click(new Rect(x, y, w, 40), "Main menu")) GameManager.Instance.Restart(toMenu: true);
            y += 50;
            if (MenuUI.Click(new Rect(x, y, w, 40), "Quit game")) MenuUI.Quit();
            y += 60;

            GUI.Label(new Rect(x, y, w, 26), "Sound", MenuUI.Header);
            y += 30;
            MenuUI.VolumeSliders(new Rect(x, y, w, 60));
            y += 70;

            string map = GameSettings.MapNames[(int)GameSettings.Map];
            GUI.Label(new Rect(x, y, w, 40),
                $"{map} · {GameSettings.Difficulty} · {GameManager.Instance.Rivals.Count} rival{(GameManager.Instance.Rivals.Count == 1 ? "" : "s")}\nPress P or Esc to resume",
                new GUIStyle(MenuUI.Small) { alignment = TextAnchor.MiddleCenter });
        }
    }
}
