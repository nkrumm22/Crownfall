using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Simple code-driven animation for the low-poly units: legs and arms swing while walking,
    /// the body bobs, and the weapon arm swings when attacking or working.
    /// </summary>
    public class UnitAnimator : MonoBehaviour
    {
        public UnitRig Rig;

        Vector3 lastPos;
        float phase;
        float moveBlend;
        float actionTimer;
        const float ActionDuration = 0.35f;

        void Start() { lastPos = transform.position; }

        /// <summary>Play one swing of the weapon (or tool) arm.</summary>
        public void PlayAction() { actionTimer = ActionDuration; }

        void LateUpdate()
        {
            if (Rig == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 delta = transform.position - lastPos; delta.y = 0f;
            lastPos = transform.position;
            float speed = delta.magnitude / dt;

            moveBlend = Mathf.MoveTowards(moveBlend, speed > 0.4f ? 1f : 0f, dt * 6f);
            phase += dt * Mathf.Clamp(speed, 2f, 8f) * 2.2f;
            float swing = Mathf.Sin(phase) * moveBlend;

            if (Rig.LeftLeg != null) Rig.LeftLeg.localRotation = Quaternion.Euler(swing * 35f, 0, 0);
            if (Rig.RightLeg != null) Rig.RightLeg.localRotation = Quaternion.Euler(-swing * 35f, 0, 0);
            if (Rig.FrontLegs != null)
            {
                Rig.FrontLegs[0].localRotation = Quaternion.Euler(swing * 30f, 0, 0);
                Rig.FrontLegs[1].localRotation = Quaternion.Euler(-swing * 30f, 0, 0);
                Rig.BackLegs[0].localRotation = Quaternion.Euler(-swing * 30f, 0, 0);
                Rig.BackLegs[1].localRotation = Quaternion.Euler(swing * 30f, 0, 0);
            }

            if (Rig.Body != null)
            {
                var p = Rig.Body.localPosition;
                float baseY = Rig.FrontLegs != null ? 0.8f : 0f; // knights sit higher
                p.y = baseY + Mathf.Abs(Mathf.Sin(phase)) * 0.06f * moveBlend;
                Rig.Body.localPosition = p;
            }

            if (Rig.LeftArm != null) Rig.LeftArm.localRotation = Quaternion.Euler(-swing * 25f, 0, 0);
            if (Rig.RightArm != null)
            {
                if (actionTimer > 0f)
                {
                    actionTimer -= dt;
                    float t = 1f - actionTimer / ActionDuration;         // 0 -> 1
                    float angle = -110f * Mathf.Sin(t * Mathf.PI);        // raise and strike
                    Rig.RightArm.localRotation = Quaternion.Euler(angle, 0, 0);
                }
                else Rig.RightArm.localRotation = Quaternion.Euler(swing * 25f, 0, 0);
            }
        }
    }
}
