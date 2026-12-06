using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Generates simple flat-shaded "low-poly" meshes in code (boxes, prisms, cones, roofs,
    /// rocks) and shares one material per colour. All of Crownfall's built-in art is made
    /// from these, so there are no model files to import and no licences to worry about.
    /// </summary>
    public static class LowPoly
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<Color32, Material> materials = new Dictionary<Color32, Material>();
        static Material baseMaterial;

        // ---------- Materials ----------

        /// <summary>A shared, matte material of this colour (works in Built-in and URP).</summary>
        public static Material Mat(Color color)
        {
            Color32 key = color;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            if (baseMaterial == null)
            {
                // Borrow the render pipeline's default material from a temporary cube.
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baseMaterial = tmp.GetComponent<Renderer>().sharedMaterial;
                Object.Destroy(tmp);
            }
            m = new Material(baseMaterial) { color = color, name = "LowPoly " + ColorUtility.ToHtmlStringRGB(color) };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.05f); // Built-in Standard
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f); // URP Lit
            materials[key] = m;
            return m;
        }

        /// <summary>Place a mesh as a child object with a position, scale, rotation and colour.</summary>
        public static GameObject Part(Mesh mesh, Transform parent, Vector3 localPos, Vector3 scale, Color color, Vector3 euler = default)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(color);
            return go;
        }

        /// <summary>An empty object used as a joint (e.g. a shoulder) so child parts can swing around it.</summary>
        public static Transform Pivot(Transform parent, Vector3 localPos, string name = "Pivot")
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        // ---------- Meshes (all roughly 1 unit in size, sitting on y = 0 unless noted) ----------

        /// <summary>A cube centred on its middle, from -0.5 to 0.5.</summary>
        public static Mesh Box => Get("Box", () =>
        {
            var b = new Builder(Vector3.zero);
            Vector3[] c =
            {
                new Vector3(-.5f, -.5f, -.5f), new Vector3(.5f, -.5f, -.5f), new Vector3(.5f, .5f, -.5f), new Vector3(-.5f, .5f, -.5f),
                new Vector3(-.5f, -.5f, .5f), new Vector3(.5f, -.5f, .5f), new Vector3(.5f, .5f, .5f), new Vector3(-.5f, .5f, .5f),
            };
            b.Quad(c[0], c[1], c[2], c[3]); b.Quad(c[5], c[4], c[7], c[6]);
            b.Quad(c[4], c[0], c[3], c[7]); b.Quad(c[1], c[5], c[6], c[2]);
            b.Quad(c[3], c[2], c[6], c[7]); b.Quad(c[4], c[5], c[1], c[0]);
            return b;
        });

        /// <summary>
        /// A prism with "sides" faces, bottom radius 0.5 at y = 0 and height 1.
        /// topScale shrinks the top: 1 = straight column, 0 = cone/pyramid.
        /// </summary>
        public static Mesh Prism(int sides, float topScale = 1f) => Get($"Prism{sides}_{topScale:0.00}", () =>
        {
            var b = new Builder(new Vector3(0, 0.4f, 0));
            var bottom = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f;
                bottom[i] = dir;
                top[i] = dir * topScale + Vector3.up;
            }
            var topCenter = Vector3.up;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                if (topScale > 0.001f) b.Quad(bottom[i], bottom[j], top[j], top[i]);
                else b.Tri(bottom[i], bottom[j], topCenter);
                b.Tri(bottom[j], bottom[i], Vector3.zero);                     // bottom cap
                if (topScale > 0.001f) b.Tri(top[i], top[j], topCenter);        // top cap
            }
            return b;
        });

        public static Mesh Cone(int sides) => Prism(sides, 0f);

        /// <summary>A gable (house) roof: base 1 x 1 at y = 0, ridge along Z at height 1.</summary>
        public static Mesh Gable => Get("Gable", () =>
        {
            var b = new Builder(new Vector3(0, 0.3f, 0));
            Vector3 a = new Vector3(-.5f, 0, -.5f), c = new Vector3(.5f, 0, -.5f), d = new Vector3(.5f, 0, .5f), e = new Vector3(-.5f, 0, .5f);
            Vector3 r1 = new Vector3(0, 1, -.5f), r2 = new Vector3(0, 1, .5f);
            b.Quad(a, r1, r2, e);   // left slope
            b.Quad(c, d, r2, r1);   // right slope
            b.Tri(a, c, r1);        // front gable
            b.Tri(d, e, r2);        // back gable
            b.Quad(a, e, d, c);     // underside
            return b;
        });

        /// <summary>A flat ring (like a washer) lying on the ground: outer radius 0.5, facing up.</summary>
        public static Mesh Ring => Get("Ring", () =>
        {
            var b = new Builder(new Vector3(0, -1f, 0)); // "inside" is below, so faces point up
            const int segments = 40;
            const float outer = 0.5f, inner = 0.42f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f, a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                b.Quad(d0 * inner, d0 * outer, d1 * outer, d1 * inner);
            }
            return b;
        });

        /// <summary>A 20-sided ball of radius 0.5 centred on its middle.</summary>
        public static Mesh Ico => Get("Ico", () => IcoBuilder(0, 0f));

        /// <summary>A lumpy rock (or bush) shape. Different seeds give different shapes.</summary>
        public static Mesh Rock(int seed) => Get($"Rock{seed % 6}", () => IcoBuilder(seed % 6 + 1, 0.3f));

        static Builder IcoBuilder(int seed, float jitter)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var rng = new System.Random(seed * 7919 + 13);
            for (int i = 0; i < v.Count; i++)
            {
                float k = 1f + (float)(rng.NextDouble() * 2 - 1) * jitter;
                v[i] = v[i].normalized * 0.5f * k;
            }
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            var b = new Builder(Vector3.zero);
            for (int i = 0; i < f.Length; i += 3) b.Tri(v[f[i]], v[f[i + 1]], v[f[i + 2]]);
            return b;
        }

        static Mesh Get(string key, System.Func<Builder> make)
        {
            if (meshes.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            mesh = make().ToMesh(key);
            meshes[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Collects triangles. Every triangle gets its own corners, which is what makes the
        /// shading flat and faceted. Triangles are flipped if needed so they face outward.
        /// </summary>
        class Builder
        {
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<int> tris = new List<int>();
            readonly Vector3 center;

            public Builder(Vector3 insidePoint) { center = insidePoint; }

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                Vector3 mid = (a + b + c) / 3f;
                if (Vector3.Dot(n, mid - center) < 0f) { var tmp = b; b = c; c = tmp; }
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(verts);
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
