using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Rivers and lakes. Water blocks walking and building; units cross at bridges
    /// (which are simply gaps left between two stretches of water, with planks drawn on top).
    /// </summary>
    public static class Water
    {
        /// <summary>Every stretch of water, as rectangles on the ground (x/z plane).</summary>
        public static readonly List<Rect> Areas = new List<Rect>();

        public static readonly Color WaterColor = new Color(0.22f, 0.45f, 0.68f);
        static readonly Color BankColor = new Color(0.62f, 0.56f, 0.4f);
        static readonly Color PlankColor = new Color(0.5f, 0.34f, 0.2f);

        public static void Clear() => Areas.Clear();

        /// <summary>Add a rectangle of water from (x0, z0) to (x1, z1).</summary>
        public static void Add(Transform parent, float x0, float z0, float x1, float z1)
        {
            var r = Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1));
            if (r.width <= 0f || r.height <= 0f) return;
            Areas.Add(r);
            var center = new Vector3(r.center.x, 0f, r.center.y);
            NavGrid.AddRect(center, r.width * 0.5f, r.height * 0.5f, 1);

            // A sandy bank slightly bigger than the water, then the water itself on top.
            LowPoly.Part(LowPoly.Box, parent, center + new Vector3(0, -0.04f, 0), new Vector3(r.width + 1.6f, 0.1f, r.height + 1.6f), BankColor);
            LowPoly.Part(LowPoly.Box, parent, center + new Vector3(0, -0.03f, 0), new Vector3(r.width, 0.1f, r.height), WaterColor);
        }

        /// <summary>A wooden bridge drawn across a gap in a river. "alongX" means people walk along the X axis.</summary>
        public static void Bridge(Transform parent, Vector3 center, float length, float width, bool alongX)
        {
            Vector3 size = alongX ? new Vector3(length, 0.12f, width) : new Vector3(width, 0.12f, length);
            LowPoly.Part(LowPoly.Box, parent, center + new Vector3(0, 0.03f, 0), size, PlankColor);
            // Railings on both sides (just for looks; they don't block anyone).
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 off = alongX ? new Vector3(0, 0.45f, side * width * 0.5f) : new Vector3(side * width * 0.5f, 0.45f, 0);
                Vector3 rail = alongX ? new Vector3(length, 0.12f, 0.15f) : new Vector3(0.15f, 0.12f, length);
                LowPoly.Part(LowPoly.Box, parent, center + off, rail, Shapes.Darker(PlankColor));
                for (int i = 0; i <= 3; i++)
                {
                    float t = (i / 3f - 0.5f) * length;
                    Vector3 post = alongX ? new Vector3(t, 0.25f, side * width * 0.5f) : new Vector3(side * width * 0.5f, 0.25f, t);
                    LowPoly.Part(LowPoly.Box, parent, center + post, new Vector3(0.2f, 0.5f, 0.2f), Shapes.Darker(PlankColor));
                }
            }
        }

        /// <summary>Does a circle at "pos" with this radius touch any water?</summary>
        public static bool Overlaps(Vector3 pos, float radius)
        {
            foreach (var r in Areas)
            {
                float dx = Mathf.Max(r.xMin - pos.x, 0f, pos.x - r.xMax);
                float dz = Mathf.Max(r.yMin - pos.z, 0f, pos.z - r.yMax);
                if ((dx == 0f && dz == 0f) || dx * dx + dz * dz < radius * radius) return true;
            }
            return false;
        }
    }
}
