using System;
using UnityEngine;

namespace Tidebreak
{
    public delegate float Sdf(float x, float y);
    public delegate Color Paint(float x, float y);

    /// <summary>
    /// Pure C# raster canvas with signed-distance shapes, anti-aliasing, bevel lighting and outlines.
    /// Coordinates are normalized: x and y run from -1 to 1 across the canvas, y up.
    /// </summary>
    public sealed class Canvas
    {
        public readonly int w, h; public readonly Color[] px;
        readonly float px2n;
        public static readonly Vector2 Light = new Vector2(-.55f, .83f);

        public Canvas(int w, int h = -1) { this.w = w; this.h = h < 0 ? w : h; px = new Color[this.w * this.h]; px2n = 2f / this.w; }

        public float Pixel => px2n;

        void Bounds(Rect r, out int x0, out int x1, out int y0, out int y1)
        {
            float m = 3 * px2n;
            x0 = Math.Max(0, (int)Math.Floor((r.xMin - m + 1) / px2n) - 1);
            x1 = Math.Min(w - 1, (int)Math.Ceiling((r.xMax + m + 1) / px2n) + 1);
            y0 = Math.Max(0, (int)Math.Floor((r.yMin - m) / px2n + h / 2f) - 1);
            y1 = Math.Min(h - 1, (int)Math.Ceiling((r.yMax + m) / px2n + h / 2f) + 1);
        }

        float X(int i) => (i + .5f) * px2n - 1;
        float Y(int j) => (j + .5f - h / 2f) * px2n;

        public void Blend(int i, Color c, float a)
        {
            if (a <= 0) return; a = Mathf.Clamp01(a * c.a);
            var d = px[i]; float oa = a + d.a * (1 - a);
            if (oa <= 0) return;
            px[i] = new Color((c.r * a + d.r * d.a * (1 - a)) / oa, (c.g * a + d.g * d.a * (1 - a)) / oa, (c.b * a + d.b * d.a * (1 - a)) / oa, oa);
        }

        static readonly Rect Full = new Rect(-1, -1, 2, 2);

        /// <summary>Fills a shape. bevel (normalized units) adds an edge highlight facing the light and shade away from it.</summary>
        public void Fill(Sdf sdf, Paint paint, Rect? bounds = null, float bevel = 0, float bevelStrength = .35f)
        {
            Bounds(bounds ?? Full, out int x0, out int x1, out int y0, out int y1);
            float aa = px2n, e = px2n * .75f;
            for (int j = y0; j <= y1; j++)
            {
                float y = Y(j);
                for (int i = x0; i <= x1; i++)
                {
                    float x = X(i), d = sdf(x, y);
                    if (d > aa) continue;
                    float cov = Mathf.Clamp01(.5f - d / aa);
                    Color c = paint(x, y);
                    if (bevel > 0 && -d < bevel)
                    {
                        float nx = sdf(x + e, y) - sdf(x - e, y), ny = sdf(x, y + e) - sdf(x, y - e);
                        float len = Mathf.Sqrt(nx * nx + ny * ny);
                        if (len > 1e-6f)
                        {
                            float l = (nx * Light.x + ny * Light.y) / len;
                            float k = (1 - Mathf.Clamp01(-d / bevel)) * bevelStrength * l;
                            c = k > 0 ? Color.Lerp(c, Color.white, k) : Color.Lerp(c, Color.black, -k);
                            c.a = paint(x, y).a;
                        }
                    }
                    Blend(j * w + i, c, cov);
                }
            }
        }

        public void Fill(Sdf sdf, Color color, Rect? bounds = null, float bevel = 0, float bevelStrength = .35f)
            => Fill(sdf, (x, y) => color, bounds, bevel, bevelStrength);

        /// <summary>Draws a band of the given width around the zero contour.</summary>
        public void Stroke(Sdf sdf, Color color, float width, Rect? bounds = null)
            => Fill((x, y) => Mathf.Abs(sdf(x, y)) - width * .5f, color, bounds);

        /// <summary>Outline + bevelled fill: the standard look for game objects.</summary>
        public void Solid(Sdf sdf, Color fill, Color outline, float outlineWidth, Rect? bounds = null, float bevel = .06f, Paint shading = null)
        {
            Fill((x, y) => sdf(x, y) - outlineWidth, outline, Grow(bounds, outlineWidth));
            Fill(sdf, shading ?? ((x, y) => fill), bounds, bevel);
        }

        static Rect? Grow(Rect? r, float m) => r.HasValue ? new Rect(r.Value.xMin - m, r.Value.yMin - m, r.Value.width + 2 * m, r.Value.height + 2 * m) : r;

        /// <summary>Soft radial glow.</summary>
        public void Glow(float cx, float cy, float radius, Color color, float power = 2)
        {
            Fill((x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius,
                (x, y) => { float t = 1 - Mathf.Clamp01(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius); var c = color; c.a *= Mathf.Pow(t, power); return c; },
                new Rect(cx - radius, cy - radius, radius * 2, radius * 2));
        }

        /// <summary>Multiplies existing pixels inside the shape (used for painted shading/details on top).</summary>
        public void Tint(Sdf sdf, Color multiply, Rect? bounds = null)
        {
            Bounds(bounds ?? Full, out int x0, out int x1, out int y0, out int y1);
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    float d = sdf(X(i), Y(j)); if (d > px2n) continue;
                    float cov = Mathf.Clamp01(.5f - d / px2n) * multiply.a; int k = j * w + i; var c = px[k];
                    px[k] = new Color(Mathf.Lerp(c.r, c.r * multiply.r, cov), Mathf.Lerp(c.g, c.g * multiply.g, cov), Mathf.Lerp(c.b, c.b * multiply.b, cov), c.a);
                }
        }

        public Canvas Silhouette(Color c)
        {
            var s = new Canvas(w, h);
            for (int i = 0; i < px.Length; i++) s.px[i] = new Color(c.r, c.g, c.b, px[i].a * c.a);
            return s;
        }

        public Canvas Blurred(int radius)
        {
            var tmp = new Color[px.Length]; var outp = new Canvas(w, h);
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                Color acc = default; int n = 0;
                for (int k = -radius; k <= radius; k++) { int ii = i + k; if (ii < 0 || ii >= w) continue; var c = px[j * w + ii]; acc += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a); n++; }
                tmp[j * w + i] = acc / Math.Max(1, n);
            }
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                Color acc = default; int n = 0;
                for (int k = -radius; k <= radius; k++) { int jj = j + k; if (jj < 0 || jj >= h) continue; acc += tmp[jj * w + i]; n++; }
                acc /= Math.Max(1, n);
                outp.px[j * w + i] = acc.a > 1e-4f ? new Color(acc.r / acc.a, acc.g / acc.a, acc.b / acc.a, acc.a) : new Color(0, 0, 0, 0);
            }
            return outp;
        }

        public void Draw(Canvas src, float ox = 0, float oy = 0, float scale = 1, float alpha = 1)
        {
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                float x = (X(i) - ox) / scale, y = (Y(j) - oy) / scale;
                int si = (int)((x + 1) / 2 * src.w), sj = (int)(y / src.px2n + src.h / 2f);
                if (si < 0 || sj < 0 || si >= src.w || sj >= src.h) continue;
                var c = src.px[sj * src.w + si]; Blend(j * w + i, c, alpha);
            }
        }
    }

    public static class S
    {
        public static float Circle(float x, float y, float cx, float cy, float r) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        public static float Box(float x, float y, float cx, float cy, float hw, float hh, float round = 0)
        {
            float dx = Mathf.Abs(x - cx) - hw + round, dy = Mathf.Abs(y - cy) - hh + round;
            float ox = Mathf.Max(dx, 0), oy = Mathf.Max(dy, 0);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0) - round;
        }

        public static float RotBox(float x, float y, float cx, float cy, float hw, float hh, float angle, float round = 0)
        {
            float c = Mathf.Cos(-angle), s = Mathf.Sin(-angle), dx = x - cx, dy = y - cy;
            return Box(dx * c - dy * s, dx * s + dy * c, 0, 0, hw, hh, round);
        }

        public static float Segment(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax, py = y - ay, vx = bx - ax, vy = by - ay;
            float t = Mathf.Clamp01((px * vx + py * vy) / Mathf.Max(1e-6f, vx * vx + vy * vy));
            float dx = px - vx * t, dy = py - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry, k = Mathf.Sqrt(dx * dx + dy * dy);
            return (k - 1) * Mathf.Min(rx, ry);
        }

        public static float Ring(float x, float y, float cx, float cy, float r, float thickness) => Mathf.Abs(Circle(x, y, cx, cy, r)) - thickness * .5f;

        public static float Polygon(float x, float y, Vector2[] v)
        {
            float d = (x - v[0].x) * (x - v[0].x) + (y - v[0].y) * (y - v[0].y); float s = 1;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                float ex = v[j].x - v[i].x, ey = v[j].y - v[i].y, wx = x - v[i].x, wy = y - v[i].y;
                float t = Mathf.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey));
                float bx = wx - ex * t, by = wy - ey * t; d = Mathf.Min(d, bx * bx + by * by);
                bool c1 = y >= v[i].y, c2 = y < v[j].y, c3 = ex * wy > ey * wx;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        public static Rect Bounds(Vector2[] v)
        {
            float x0 = 9, y0 = 9, x1 = -9, y1 = -9;
            foreach (var p in v) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }

        /// <summary>Top-down hull outline: stern at x0, bow at x1, pointed bow, slightly rounded stern.</summary>
        public static Vector2[] Hull(float x0, float x1, float halfWidth, float bowStart = .6f, float sternTaper = .85f, int steps = 18)
        {
            var pts = new Vector2[steps * 2 + 2]; float len = x1 - x0;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, x = x0 + len * t;
                float hw = t < bowStart ? Mathf.Lerp(halfWidth * sternTaper, halfWidth, Mathf.Sqrt(Mathf.Clamp01(t / .25f))) : halfWidth * Mathf.Pow(Mathf.Cos((t - bowStart) / (1 - bowStart) * Mathf.PI * .5f), .75f);
                pts[i] = new Vector2(x, hw); pts[steps * 2 + 1 - i] = new Vector2(x, -hw);
            }
            return pts;
        }

        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 362437);
                h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }

        public static float Noise(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float x, float y, int seed, int octaves = 4)
        {
            float v = 0, amp = .5f, norm = 0;
            for (int o = 0; o < octaves; o++) { v += Noise(x, y, seed + o * 17) * amp; norm += amp; x *= 2.03f; y *= 2.03f; amp *= .5f; }
            return v / norm;
        }

        /// <summary>Tileable value noise with the given integer period.</summary>
        public static float TileNoise(float x, float y, int period, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = ((ix % period) + period) % period, y0 = ((iy % period) + period) % period, x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), fx), Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), fx), fy);
        }

        public static Color Hex(string hex)
        {
            int v = Convert.ToInt32(hex.TrimStart('#'), 16);
            return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1);
        }

        public static Color Shade(Color c, float k) => k >= 0 ? Color.Lerp(c, Color.white, k) : Color.Lerp(c, Color.black, -k);
        public static Color A(Color c, float a) { c.a = a; return c; }
    }
}
