using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Grid A* over open water, used to steer the player's flagship around islands.</summary>
    public sealed class Nav
    {
        const float Cell = .5f, MinX = -16, MinY = -9;
        const int W = 64, H = 36;
        readonly bool[] open = new bool[W * H];
        readonly float[] g = new float[W * H];
        readonly int[] parent = new int[W * H];
        readonly bool[] closed = new bool[W * H];

        public Nav(MapDef map)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var c = Center(x, y);
                    open[y * W + x] = map.Land(c) > .55f && Mathf.Abs(c.x) < 15.4f && Mathf.Abs(c.y) < 8.4f;
                }
        }

        static Vector2 Center(int x, int y) => new Vector2(MinX + (x + .5f) * Cell, MinY + (y + .5f) * Cell);
        static int Index(Vector2 p)
        {
            int x = (int)Math.Floor((p.x - MinX) / Cell), y = (int)Math.Floor((p.y - MinY) / Cell);
            if (x < 0 || y < 0 || x >= W || y >= H) return -1;
            return y * W + x;
        }

        public bool Walkable(Vector2 p) { int i = Index(p); return i >= 0 && open[i]; }

        int Nearest(Vector2 p, float radius)
        {
            int i = Index(p); if (i >= 0 && open[i]) return i;
            int best = -1; float bestD = radius * radius;
            for (int k = 0; k < open.Length; k++)
            {
                if (!open[k]) continue;
                float d = (Center(k % W, k / W) - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }

        bool LineClear(Vector2 a, Vector2 b)
        {
            float len = Vector2.Distance(a, b); int steps = Mathf.CeilToInt(len / (Cell * .5f));
            for (int s = 1; s < steps; s++) if (!Walkable(Vector2.Lerp(a, b, s / (float)steps))) return false;
            return true;
        }

        public bool FindPath(Vector2 from, Vector2 to, List<Vector2> result)
        {
            int start = Nearest(from, 3), goal = Nearest(to, 1.5f);
            if (start < 0 || goal < 0) return false;
            Vector2 goalPoint = Index(to) == goal ? to : Center(goal % W, goal / W);
            for (int k = 0; k < g.Length; k++) { g[k] = float.MaxValue; closed[k] = false; parent[k] = -1; }
            var heap = new SortedSet<(float f, int i)>();
            g[start] = 0; heap.Add((0, start));
            Vector2 gp = Center(goal % W, goal / W);
            bool found = false;
            while (heap.Count > 0)
            {
                var top = heap.Min; heap.Remove(top);
                int cur = top.i; if (closed[cur]) continue; closed[cur] = true;
                if (cur == goal) { found = true; break; }
                int cx = cur % W, cy = cur / W;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        int n = ny * W + nx; if (!open[n] || closed[n]) continue;
                        if (dx != 0 && dy != 0 && (!open[cy * W + nx] || !open[ny * W + cx])) continue;
                        float ng = g[cur] + (dx != 0 && dy != 0 ? 1.4142f : 1f);
                        if (ng >= g[n]) continue;
                        g[n] = ng; parent[n] = cur;
                        heap.Add((ng + Vector2.Distance(Center(nx, ny), gp) / Cell, n));
                    }
            }
            if (!found) return false;
            var raw = new List<Vector2>();
            for (int c = goal; c != -1 && c != start; c = parent[c]) raw.Add(Center(c % W, c / W));
            raw.Reverse();
            if (raw.Count > 0) raw[raw.Count - 1] = goalPoint; else raw.Add(goalPoint);
            // String-pull the grid path into a few straight legs.
            result.Clear(); Vector2 anchor = from; int idx = 0;
            while (idx < raw.Count)
            {
                int far = idx;
                for (int k = raw.Count - 1; k > idx; k--) if (LineClear(anchor, raw[k])) { far = k; break; }
                result.Add(raw[far]); anchor = raw[far]; idx = far + 1;
            }
            return true;
        }
    }
}
