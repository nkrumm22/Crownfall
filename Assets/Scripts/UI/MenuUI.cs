using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Shared look for the main menu, pause menu and victory screen: fonts, coloured boxes,
    /// buttons that click, and the volume sliders. Everything is laid out for a 900-pixel-tall
    /// screen and scaled to fit (call Begin() at the top of OnGUI).
    /// </summary>
    public static class MenuUI
    {
        public const float ReferenceHeight = 900f;
        public static float Scale { get; private set; } = 1f;
        public static float W => Screen.width / Scale;
        public static float H => Screen.height / Scale;

        public static GUIStyle Title, Header, Label, Small, Center, Button, Selected;

        public static readonly Color Gold = new Color(1f, 0.83f, 0.3f);
        public static readonly Color PanelColor = new Color(0.1f, 0.08f, 0.06f, 0.92f);

        public static void Begin()
        {
            Scale = Mathf.Clamp(Screen.height / ReferenceHeight, 0.75f, 2.5f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            if (Title != null) return;

            Label = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, wordWrap = true };
            Label.normal.textColor = Color.white;
            Small = new GUIStyle(Label) { fontSize = 13 };
            Small.normal.textColor = new Color(0.85f, 0.82f, 0.75f);
            Center = new GUIStyle(Label) { alignment = TextAnchor.MiddleCenter };
            Header = new GUIStyle(Label) { fontSize = 19, fontStyle = FontStyle.Bold };
            Header.normal.textColor = Gold;
            Title = new GUIStyle(Label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            Title.normal.textColor = Gold;

            Button = new GUIStyle(GUI.skin.button) { fontSize = 16, richText = true, wordWrap = true };
            Selected = new GUIStyle(Button) { fontStyle = FontStyle.Bold };
            Selected.normal = Selected.active;                 // looks pressed-in
            Selected.normal.textColor = Gold;
            Selected.hover.textColor = Gold;
        }

        public static void Box(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        /// <summary>A panel with a thin gold border.</summary>
        public static void Panel(Rect r)
        {
            Box(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(Gold.r, Gold.g, Gold.b, 0.6f));
            Box(r, PanelColor);
        }

        /// <summary>A normal button that plays a click.</summary>
        public static bool Click(Rect r, string text)
        {
            if (!GUI.Button(r, text, Button)) return false;
            SoundManager.PlayUI(SoundId.Click, 0.6f);
            return true;
        }

        /// <summary>One option out of a group: drawn pressed-in when chosen.</summary>
        public static bool Choice(Rect r, string text, bool chosen)
        {
            if (!GUI.Button(r, text, chosen ? Selected : Button)) return false;
            SoundManager.PlayUI(SoundId.Click, 0.6f);
            return !chosen;
        }

        /// <summary>Music and sound-effect volume sliders (takes 60 pixels of height).</summary>
        public static void VolumeSliders(Rect r)
        {
            var sm = SoundManager.Ensure();
            GUI.Label(new Rect(r.x, r.y, 120, 24), "Music", Label);
            sm.musicVolume = GUI.HorizontalSlider(new Rect(r.x + 120, r.y + 8, r.width - 120, 20), sm.musicVolume, 0f, 1f);
            GUI.Label(new Rect(r.x, r.y + 32, 120, 24), "Effects", Label);
            float before = sm.sfxVolume;
            sm.sfxVolume = GUI.HorizontalSlider(new Rect(r.x + 120, r.y + 40, r.width - 120, 20), sm.sfxVolume, 0f, 1f);
            if (Mathf.Abs(before - sm.sfxVolume) > 0.05f) SoundManager.PlayUI(SoundId.Click, 0.8f, 0.15f); // hear the new level
        }

        /// <summary>Stop playing (works in the editor too).</summary>
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
