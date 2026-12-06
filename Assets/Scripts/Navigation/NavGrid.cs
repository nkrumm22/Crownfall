using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// A grid laid over the whole map (one cell = 1 x 1 metre) that remembers which cells
    /// are blocked by buildings, trees and gold mines. Units ask it for a path with A*
    /// ("A-star"), the classic pathfinding algorithm used by most strategy games.
    /// </summary>
    public static class NavGrid
    {
        public const float CellSize = 1f;
        const int MaxExpansions = 20000; // safety limit so one search can't freeze the game (rivers make long detours)

        static int size;
        static float origin;
        static int[] blocked;    // how many obstacles cover each cell (0 = walkable)
        static int[] gate;       // cells covered by a gate: owner's faction Id + 1 (0 = no gate)

        /// <summary>
        /// Who is asking (faction Id + 1, or 0 for "nobody in particular"). Gates are open ground
        /// for their owner and solid wall for everyone else. Units set this while they move.
        /// </summary>
        public static int Walker;

        /// <summary>Goes up every time an obstacle is added or removed, so units know to re-plan.</summary>
        public static int Version { get; private set; }
        public static bool Ready => blocked != null;
        public static int Size => size;

        // Reused A* buffers (no garbage every search)
        static float[] gScore;
        static int[] parent;
        static int[] visitStamp;
        static int[] closedStamp;
        static int stamp;
        static readonly MinHeap open = new MinHeap();

        public static void Init(float mapSize)
        {
            size = Mathf.CeilToInt(mapSize / CellSize);
            origin = -mapSize * 0.5f;
            int n = size * size;
            blocked = new int[n];
            gate = new int[n];
            Walker = 0;
            gScore = new float[n];
            parent = new int[n];
            visitStamp = new int[n];
            closedStamp = new int[n];
            stamp = 0;
            Version++;
        }

        // ---------- Coordinates ----------

        public static Vector2Int ToCell(Vector3 p) =>
            new Vector2Int(Mathf.FloorToInt((p.x - origin) / CellSize), Mathf.FloorToInt((p.z - origin) / CellSize));

        public static Vector3 ToWorld(int x, int z) =>
            new Vector3(origin + (x + 0.5f) * CellSize, 0f, origin + (z + 0.5f) * CellSize);

        static bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < size && z < size;

        public static bool IsWalkable(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            int i = z * size + x;
            return blocked[i] == 0 && (gate[i] == 0 || gate[i] == Walker);
        }

        public static bool IsWalkable(Vector3 p)
        {
            if (!Ready) return true;
            var c = ToCell(p);
            return IsWalkable(c.x, c.y);
        }

        /// <summary>Is a cell blocked? Used by the minimap.</summary>
        public static bool IsBlockedCell(int x, int z) => InBounds(x, z) && blocked[z * size + x] > 0;

        // ---------- Obstacles ----------

        /// <summary>Block (delta = +1) or unblock (delta = -1) the cells whose centres are inside a rectangle.</summary>
        public static void AddRect(Vector3 center, float halfX, float halfZ, int delta)
        {
            if (!Ready) return;
            var min = ToCell(new Vector3(center.x - halfX, 0, center.z - halfZ));
            var max = ToCell(new Vector3(center.x + halfX, 0, center.z + halfZ));
            for (int z = min.y; z <= max.y; z++)
                for (int x = min.x; x <= max.x; x++)
                {
                    if (!InBounds(x, z)) continue;
                    var w = ToWorld(x, z);
                    if (Mathf.Abs(w.x - center.x) <= halfX && Mathf.Abs(w.z - center.z) <= halfZ)
                        blocked[z * size + x] = Mathf.Max(0, blocked[z * size + x] + delta);
                }
            Version++;
        }

        /// <summary>Mark the cells of a gate as belonging to a faction (owner = faction Id + 1), or clear them (owner = 0).</summary>
        public static void SetGate(Vector3 center, float halfX, float halfZ, int owner)
        {
            if (!Ready) return;
            var min = ToCell(new Vector3(center.x - halfX, 0, center.z - halfZ));
            var max = ToCell(new Vector3(center.x + halfX, 0, center.z + halfZ));
            for (int z = min.y; z <= max.y; z++)
                for (int x = min.x; x <= max.x; x++)
                {
                    if (!InBounds(x, z)) continue;
                    var w = ToWorld(x, z);
                    if (Mathf.Abs(w.x - center.x) <= halfX && Mathf.Abs(w.z - center.z) <= halfZ)
                        gate[z * size + x] = owner;
                }
            Version++;
        }

        /// <summary>Block or unblock every cell that a circle touches.</summary>
        public static void AddCircle(Vector3 center, float radius, int delta)
        {
            if (!Ready) return;
            var min = ToCell(center - new Vector3(radius, 0, radius));
            var max = ToCell(center + new Vector3(radius, 0, radius));
            float half = CellSize * 0.5f;
            for (int z = min.y; z <= max.y; z++)
                for (int x = min.x; x <= max.x; x++)
                {
                    if (!InBounds(x, z)) continue;
                    var w = ToWorld(x, z);
                    // Closest point of this square cell to the circle centre
                    float dx = Mathf.Max(Mathf.Abs(center.x - w.x) - half, 0f);
                    float dz = Mathf.Max(Mathf.Abs(center.z - w.z) - half, 0f);
                    if (dx * dx + dz * dz < radius * radius)
                        blocked[z * size + x] = Mathf.Max(0, blocked[z * size + x] + delta);
                }
            Version++;
        }

        // ---------- Line of sight ----------

        /// <summary>
        /// Can a unit walk in a straight line from a to b without touching a blocked cell?
        /// Checks two lines slightly to each side so units don't clip corners.
        /// </summary>
        public static bool LineClear(Vector3 a, Vector3 b, float halfWidth = 0.3f)
        {
            if (!Ready) return true;
            Vector3 d = b - a; d.y = 0f;
            float len = d.magnitude;
            if (len < 0.01f) return IsWalkable(b);
            Vector3 dir = d / len;
            Vector3 side = new Vector3(-dir.z, 0, dir.x) * halfWidth;
            const float step = 0.35f;
            for (float t = 0f; t <= len; t += step)
            {
                Vector3 p = a + dir * t;
                if (!IsWalkable(p) || !IsWalkable(p + side) || !IsWalkable(p - side)) return false;
            }
            return IsWalkable(b);
        }

        // ---------- Pathfinding ----------

        /// <summary>
        /// Find a walking route from start to goal. If the goal is blocked (for example the
        /// middle of a building), the route ends at the nearest open cell, on the side facing the start.
        /// Returns false if no route at all exists. The result is a short list of corner points.
        /// </summary>
        public static bool FindPath(Vector3 start, Vector3 goal, List<Vector3> result)
        {
            result.Clear();
            if (!Ready) { result.Add(goal); return true; }

            var s = ToCell(start);
            if (!IsWalkable(s.x, s.y) && !NearestWalkable(s, start, out s)) return false;
            var g = ToCell(goal);
            bool goalReachable = IsWalkable(g.x, g.y);
            if (!goalReachable && !NearestWalkable(g, start, out g)) return false;

            int startIdx = s.y * size + s.x, goalIdx = g.y * size + g.x;
            stamp++;
            open.Clear();
            gScore[startIdx] = 0f; parent[startIdx] = -1; visitStamp[startIdx] = stamp;
            open.Push(startIdx, Heuristic(s.x, s.y, g.x, g.y));

            int best = startIdx;
            float bestH = Heuristic(s.x, s.y, g.x, g.y);
            int expansions = 0;
            bool found = false;

            while (open.Count > 0 && expansions < MaxExpansions)
            {
                int cur = open.Pop();
                if (closedStamp[cur] == stamp) continue;
                closedStamp[cur] = stamp;
                expansions++;
                if (cur == goalIdx) { found = true; best = cur; break; }

                int cx = cur % size, cz = cur / size;
                float h = Heuristic(cx, cz, g.x, g.y);
                if (h < bestH) { bestH = h; best = cur; }

                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = cx + dx, nz = cz + dz;
                        if (!IsWalkable(nx, nz)) continue;
                        // No squeezing diagonally between two blocked cells
                        if (dx != 0 && dz != 0 && (!IsWalkable(cx + dx, cz) || !IsWalkable(cx, cz + dz))) continue;
                        int ni = nz * size + nx;
                        if (closedStamp[ni] == stamp) continue;
                        float cost = gScore[cur] + (dx != 0 && dz != 0 ? 1.4142f : 1f);
                        if (visitStamp[ni] != stamp || cost < gScore[ni])
                        {
                            visitStamp[ni] = stamp;
                            gScore[ni] = cost;
                            parent[ni] = cur;
                            open.Push(ni, cost + Heuristic(nx, nz, g.x, g.y));
                        }
                    }
            }

            // Walk back from the goal (or the closest cell we reached) to the start.
            var cells = new List<int>();
            for (int i = best; i != -1; i = parent[i]) cells.Add(i);
            cells.Reverse();

            Smooth(start, cells, result);
            // Finish exactly on the clicked point when it is open ground and we really got there.
            if (found && goalReachable)
            {
                Vector3 last = result.Count > 0 ? result[result.Count - 1] : start;
                if (LineClear(last, goal)) { if (result.Count > 0) result[result.Count - 1] = goal; else result.Add(goal); }
                else result.Add(goal);
            }
            if (result.Count == 0) result.Add(ToWorld(g.x, g.y));
            return true;
        }

        /// <summary>Remove zig-zags: skip every corner we can see past ("string pulling").</summary>
        static void Smooth(Vector3 start, List<int> cells, List<Vector3> result)
        {
            Vector3 anchor = start;
            int i = 0;
            while (i < cells.Count)
            {
                int furthest = i;
                // Look ahead at most 40 cells: keeps long paths cheap to smooth.
                for (int j = Mathf.Min(cells.Count - 1, i + 40); j > i; j--)
                {
                    if (LineClear(anchor, CellWorld(cells[j]))) { furthest = j; break; }
                }
                Vector3 p = CellWorld(cells[furthest]);
                result.Add(p);
                anchor = p;
                i = furthest + 1;
            }
        }

        static Vector3 CellWorld(int idx) => ToWorld(idx % size, idx / size);

        static float Heuristic(int ax, int az, int bx, int bz)
        {
            int dx = Mathf.Abs(ax - bx), dz = Mathf.Abs(az - bz);
            return (dx + dz) + (1.4142f - 2f) * Mathf.Min(dx, dz); // "octile" distance
        }

        /// <summary>Search outward in rings for an open cell, choosing the one closest to "preferNear".</summary>
        static bool NearestWalkable(Vector2Int from, Vector3 preferNear, out Vector2Int found)
        {
            found = from;
            for (int r = 1; r <= 12; r++)
            {
                float bestD = float.MaxValue;
                bool any = false;
                for (int z = from.y - r; z <= from.y + r; z++)
                    for (int x = from.x - r; x <= from.x + r; x++)
                    {
                        if (Mathf.Abs(x - from.x) != r && Mathf.Abs(z - from.y) != r) continue; // ring only
                        if (!IsWalkable(x, z)) continue;
                        float d = (ToWorld(x, z) - preferNear).sqrMagnitude;
                        if (d < bestD) { bestD = d; found = new Vector2Int(x, z); any = true; }
                    }
                if (any) return true;
            }
            return false;
        }

        /// <summary>A small binary heap: always hands back the cell with the lowest score.</summary>
        class MinHeap
        {
            readonly List<int> items = new List<int>();
            readonly List<float> keys = new List<float>();
            public int Count => items.Count;
            public void Clear() { items.Clear(); keys.Clear(); }

            public void Push(int item, float key)
            {
                items.Add(item); keys.Add(key);
                int i = items.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (keys[p] <= keys[i]) break;
                    Swap(i, p); i = p;
                }
            }

            public int Pop()
            {
                int top = items[0];
                int last = items.Count - 1;
                items[0] = items[last]; keys[0] = keys[last];
                items.RemoveAt(last); keys.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < items.Count && keys[l] < keys[m]) m = l;
                    if (r < items.Count && keys[r] < keys[m]) m = r;
                    if (m == i) break;
                    Swap(i, m); i = m;
                }
                return top;
            }

            void Swap(int a, int b)
            {
                (items[a], items[b]) = (items[b], items[a]);
                (keys[a], keys[b]) = (keys[b], keys[a]);
            }
        }
    }
}
