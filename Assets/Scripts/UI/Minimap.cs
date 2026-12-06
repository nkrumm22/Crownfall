using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// The small map in the bottom-left corner. Shows terrain, buildings, units and fog,
    /// plus a white box for what the camera sees.
    /// Left-click (or drag) to move the camera there; right-click to send selected units.
    /// </summary>
    public class Minimap
    {
        readonly int res;
        readonly Texture2D texture;
        readonly Color32[] pixels;
        float timer;

        static readonly Color32 Grass = new Color32(70, 110, 55, 255);
        static readonly Color32 Forest = new Color32(30, 70, 30, 255);
        static readonly Color32 Gold = new Color32(255, 210, 40, 255);

        public Minimap()
        {
            res = Mathf.RoundToInt(GameData.MapSize); // one pixel per metre
            texture = new Texture2D(res, res, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            pixels = new Color32[res * res];
        }

        public void Draw(Rect r)
        {
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f) { timer = 0.25f; Rebuild(); }

            GUI.DrawTexture(r, texture);
            DrawCameraBox(r);
            HandleInput(r);
        }

        float Origin => -GameData.MapSize * 0.5f;

        void Rebuild()
        {
            var fog = FogOfWar.Instance;
            var gm = GameManager.Instance;
            if (gm == null) return;

            // Ground and forests (blocked cells that are not buildings are trees or mines)
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                    pixels[z * res + x] = NavGrid.IsBlockedCell(x, z) ? Forest : Grass;
            foreach (var w in Water.Areas)
                FillRect(new Vector3(w.center.x, 0, w.center.y), w.width * 0.5f, w.height * 0.5f, Water.WaterColor);

            foreach (var n in ResourceNode.All)
                if (n != null && n.Type == ResourceType.Gold && n.VisibleToPlayer) Square(n.Position, 2, Gold);

            var throne = Throne.Instance;
            if (throne != null)
            {
                Color tc = throne.Owner != null ? throne.Owner.Color : new Color(0.95f, 0.9f, 0.75f);
                Square(throne.Position, 3, new Color(0.25f, 0.22f, 0.18f));
                Square(throne.Position, 2, tc);
            }

            foreach (var b in Building.Active)
            {
                if (b == null || !FogOfWar.PlayerCanSee(b)) continue;
                FillRect(b.Position, b.Size.x * 0.5f, b.Size.z * 0.5f, b.Faction.Color);
            }

            foreach (var u in Unit.Active)
            {
                if (u == null || u.Faction == null || !FogOfWar.PlayerCanSee(u)) continue;
                Color c = u.Faction.IsPlayer ? Color.Lerp(u.Faction.Color, Color.white, 0.35f) : Color.Lerp(u.Faction.Color, Color.white, 0.2f);
                Square(u.Position, 1, c);
            }

            // Fog on top
            if (fog != null && fog.fogEnabled)
            {
                for (int z = 0; z < res; z++)
                    for (int x = 0; x < res; x++)
                    {
                        var w = new Vector3(Origin + x + 0.5f, 0, Origin + z + 0.5f);
                        int i = z * res + x;
                        if (!fog.IsExplored(w)) pixels[i] = new Color32(0, 0, 0, 255);
                        else if (!fog.IsVisible(w))
                        {
                            var p = pixels[i];
                            pixels[i] = new Color32((byte)(p.r / 2), (byte)(p.g / 2), (byte)(p.b / 2), 255);
                        }
                    }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        void Square(Vector3 world, int halfSize, Color c)
        {
            int cx = Mathf.FloorToInt(world.x - Origin), cz = Mathf.FloorToInt(world.z - Origin);
            for (int z = cz - halfSize; z <= cz + halfSize; z++)
                for (int x = cx - halfSize; x <= cx + halfSize; x++)
                    if (x >= 0 && z >= 0 && x < res && z < res) pixels[z * res + x] = c;
        }

        void FillRect(Vector3 world, float hx, float hz, Color c)
        {
            int x0 = Mathf.FloorToInt(world.x - hx - Origin), x1 = Mathf.CeilToInt(world.x + hx - Origin);
            int z0 = Mathf.FloorToInt(world.z - hz - Origin), z1 = Mathf.CeilToInt(world.z + hz - Origin);
            for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                    if (x >= 0 && z >= 0 && x < res && z < res) pixels[z * res + x] = c;
        }

        // World position <-> point on the minimap rectangle. The top of the minimap is north (+Z).
        Vector2 WorldToMap(Rect r, Vector3 w) =>
            new Vector2(r.x + (w.x - Origin) / GameData.MapSize * r.width,
                        r.yMax - (w.z - Origin) / GameData.MapSize * r.height);

        Vector3 MapToWorld(Rect r, Vector2 p) =>
            new Vector3(Origin + (p.x - r.x) / r.width * GameData.MapSize, 0f,
                        Origin + (r.yMax - p.y) / r.height * GameData.MapSize);

        void DrawCameraBox(Rect r)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var ground = new Plane(Vector3.up, Vector3.zero);
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (var vp in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) })
            {
                var ray = cam.ViewportPointToRay(vp);
                if (!ground.Raycast(ray, out float t)) continue;
                var m = WorldToMap(r, ray.GetPoint(t));
                minX = Mathf.Min(minX, m.x); maxX = Mathf.Max(maxX, m.x);
                minY = Mathf.Min(minY, m.y); maxY = Mathf.Max(maxY, m.y);
            }
            if (minX > maxX) return;
            minX = Mathf.Max(minX, r.x); maxX = Mathf.Min(maxX, r.xMax);
            minY = Mathf.Max(minY, r.y); maxY = Mathf.Min(maxY, r.yMax);
            Line(new Rect(minX, minY, maxX - minX, 1));
            Line(new Rect(minX, maxY - 1, maxX - minX, 1));
            Line(new Rect(minX, minY, 1, maxY - minY));
            Line(new Rect(maxX - 1, minY, 1, maxY - minY));
        }

        static void Line(Rect r)
        {
            var prev = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        void HandleInput(Rect r)
        {
            var e = Event.current;
            if (!r.Contains(e.mousePosition)) return;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0)
            {
                var cam = Camera.main != null ? Camera.main.GetComponent<RTSCameraController>() : null;
                if (cam != null) cam.FocusOn(MapToWorld(r, e.mousePosition));
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 1)
            {
                if (PlayerController.Instance != null) PlayerController.Instance.OrderMoveTo(MapToWorld(r, e.mousePosition));
                e.Use();
            }
        }
    }
}
