using UnityEngine;

namespace Crownfall
{
    /// <summary>Builds placeholder art out of Unity's built-in primitive shapes.</summary>
    public static class Shapes
    {
        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>()); // the root object owns the only collider
            Paint(go, color);
            return go;
        }

        public static void Paint(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = color;
        }

        /// <summary>A flat disc under an entity that shows it is selected.</summary>
        public static GameObject SelectionRing(Transform parent, float radius, Color color)
        {
            var ring = Part(PrimitiveType.Cylinder, parent, new Vector3(0, 0.03f, 0),
                new Vector3(radius * 2.4f, 0.01f, radius * 2.4f), color);
            ring.name = "SelectionRing";
            ring.SetActive(false);
            return ring;
        }

        public static Color Darker(Color c, float f = 0.6f) => new Color(c.r * f, c.g * f, c.b * f, c.a);
    }
}
