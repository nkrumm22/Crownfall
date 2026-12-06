using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Crownfall
{
    public enum GKey { W, A, S, D, Up, Down, Left, Right, Shift, Ctrl, Escape, Z, X, C, V, B, F, H, M, P, Q, E, Delete, R, Space, G, T }

    /// <summary>
    /// Small wrapper so the game works whichever input backend the Unity project uses
    /// (the new Input System package or the old Input Manager).
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        static Key ToKey(GKey k)
        {
            switch (k)
            {
                case GKey.W: return Key.W;
                case GKey.A: return Key.A;
                case GKey.S: return Key.S;
                case GKey.D: return Key.D;
                case GKey.Up: return Key.UpArrow;
                case GKey.Down: return Key.DownArrow;
                case GKey.Left: return Key.LeftArrow;
                case GKey.Right: return Key.RightArrow;
                case GKey.Shift: return Key.LeftShift;
                case GKey.Ctrl: return Key.LeftCtrl;
                case GKey.Escape: return Key.Escape;
                case GKey.Z: return Key.Z;
                case GKey.X: return Key.X;
                case GKey.C: return Key.C;
                case GKey.V: return Key.V;
                case GKey.B: return Key.B;
                case GKey.F: return Key.F;
                case GKey.H: return Key.H;
                case GKey.M: return Key.M;
                case GKey.P: return Key.P;
                case GKey.G: return Key.G;
                case GKey.T: return Key.T;
                case GKey.Q: return Key.Q;
                case GKey.E: return Key.E;
                case GKey.Delete: return Key.Delete;
                case GKey.R: return Key.R;
                default: return Key.Space;
            }
        }

        public static bool Held(GKey k)
        {
            var kb = Keyboard.current; if (kb == null) return false;
            if (k == GKey.Shift) return kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if (k == GKey.Ctrl) return kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            return kb[ToKey(k)].isPressed;
        }

        public static bool Pressed(GKey k)
        {
            var kb = Keyboard.current; if (kb == null) return false;
            return kb[ToKey(k)].wasPressedThisFrame;
        }

        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static bool LeftDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool LeftUp => Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
        public static bool LeftHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool RightDown => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        static float RawScroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
        static KeyCode ToKey(GKey k)
        {
            switch (k)
            {
                case GKey.W: return KeyCode.W;
                case GKey.A: return KeyCode.A;
                case GKey.S: return KeyCode.S;
                case GKey.D: return KeyCode.D;
                case GKey.Up: return KeyCode.UpArrow;
                case GKey.Down: return KeyCode.DownArrow;
                case GKey.Left: return KeyCode.LeftArrow;
                case GKey.Right: return KeyCode.RightArrow;
                case GKey.Shift: return KeyCode.LeftShift;
                case GKey.Ctrl: return KeyCode.LeftControl;
                case GKey.Escape: return KeyCode.Escape;
                case GKey.Z: return KeyCode.Z;
                case GKey.X: return KeyCode.X;
                case GKey.C: return KeyCode.C;
                case GKey.V: return KeyCode.V;
                case GKey.B: return KeyCode.B;
                case GKey.F: return KeyCode.F;
                case GKey.H: return KeyCode.H;
                case GKey.M: return KeyCode.M;
                case GKey.P: return KeyCode.P;
                case GKey.G: return KeyCode.G;
                case GKey.T: return KeyCode.T;
                case GKey.Q: return KeyCode.Q;
                case GKey.E: return KeyCode.E;
                case GKey.Delete: return KeyCode.Delete;
                case GKey.R: return KeyCode.R;
                default: return KeyCode.Space;
            }
        }

        public static bool Held(GKey k)
        {
            if (k == GKey.Shift) return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (k == GKey.Ctrl) return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            return Input.GetKey(ToKey(k));
        }

        public static bool Pressed(GKey k) => Input.GetKeyDown(ToKey(k));

        public static Vector2 MousePosition => Input.mousePosition;
        public static bool LeftDown => Input.GetMouseButtonDown(0);
        public static bool LeftUp => Input.GetMouseButtonUp(0);
        public static bool LeftHeld => Input.GetMouseButton(0);
        public static bool RightDown => Input.GetMouseButtonDown(1);
        static float RawScroll => Input.mouseScrollDelta.y;
#endif

        /// <summary>-1, 0 or +1 per frame, so zoom feels the same on every mouse.</summary>
        public static float Scroll
        {
            get
            {
                float s = RawScroll;
                return Mathf.Abs(s) < 0.01f ? 0f : Mathf.Sign(s);
            }
        }
    }
}
