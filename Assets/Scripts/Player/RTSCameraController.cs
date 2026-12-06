using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Classic RTS camera: looks down at an angle. Pan with WASD / arrow keys or by
    /// pushing the mouse to the screen edge, zoom with the scroll wheel,
    /// Space jumps back to your Keep.
    /// </summary>
    public class RTSCameraController : MonoBehaviour
    {
        public float panSpeed = 30f;
        public float edgeSize = 12f;       // pixels from the screen edge that start panning
        public bool edgeScrolling = true;
        public float minDistance = 12f;
        public float maxDistance = 60f;
        public float pitch = 55f;

        Vector3 focus;
        float distance = 32f;
        float targetDistance = 32f;

        public void FocusOn(Vector3 point)
        {
            focus = GameManager.ClampToMap(new Vector3(point.x, 0, point.z));
            Apply();
        }

        void LateUpdate()
        {
            Vector3 move = Vector3.zero;
            if (GameInput.Held(GKey.W) || GameInput.Held(GKey.Up)) move.z += 1;
            if (GameInput.Held(GKey.S) || GameInput.Held(GKey.Down)) move.z -= 1;
            if (GameInput.Held(GKey.D) || GameInput.Held(GKey.Right)) move.x += 1;
            if (GameInput.Held(GKey.A) || GameInput.Held(GKey.Left)) move.x -= 1;

            if (edgeScrolling && Application.isFocused)
            {
                Vector2 m = GameInput.MousePosition;
                bool inside = m.x >= 0 && m.y >= 0 && m.x <= Screen.width && m.y <= Screen.height;
                if (inside)
                {
                    if (m.x < edgeSize) move.x -= 1;
                    if (m.x > Screen.width - edgeSize) move.x += 1;
                    if (m.y < edgeSize) move.z -= 1;
                    if (m.y > Screen.height - edgeSize) move.z += 1;
                }
            }

            if (move != Vector3.zero)
            {
                float zoomFactor = distance / 32f; // pan faster when zoomed out
                focus += move.normalized * panSpeed * zoomFactor * SafeDeltaTime();
                focus = GameManager.ClampToMap(focus);
            }

            float scroll = GameInput.Scroll;
            if (scroll != 0f) targetDistance = Mathf.Clamp(targetDistance - scroll * 4f, minDistance, maxDistance);
            distance = Mathf.Lerp(distance, targetDistance, 10f * Time.unscaledDeltaTime);

            if (GameInput.Pressed(GKey.Space) && GameManager.Instance != null && GameManager.Instance.Player.Keep != null)
                FocusOn(GameManager.Instance.Player.Keep.Position);

            Apply();
        }

        static float SafeDeltaTime() => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        void Apply()
        {
            var rot = Quaternion.Euler(pitch, 0f, 0f);
            transform.rotation = rot;
            transform.position = focus - rot * Vector3.forward * distance;
        }
    }
}
