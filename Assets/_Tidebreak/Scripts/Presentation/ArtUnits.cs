using System;
using UnityEngine;

namespace Tidebreak
{
    /// <summary>Procedural, original top-down artwork for every unit and defense. Units face +x.</summary>
    public static class ArtUnits
    {
        // Iron Tide (enemy) palette
        static readonly Color Hull = S.Hex("#2c3238"), HullLight = S.Hex("#454c54"), Deck = S.Hex("#59616a"), Plate = S.Hex("#6d757e"),
            Red = S.Hex("#d23a2c"), RedDark = S.Hex("#8a1d17"), Ink = S.Hex("#0c0e11"), Glass = S.Hex("#7fe3ff"), Ember = S.Hex("#ff8a2a"), Metal = S.Hex("#8f98a3");
        // Allied palette
        static readonly Color Navy = S.Hex("#1f3f6e"), White = S.Hex("#e9eef2"), Gold = S.Hex("#f2c14e"), Teak = S.Hex("#b08457"), Sky = S.Hex("#68c8ff");

        static Paint Grad(Color a, Color b, float y0 = -1, float y1 = 1) => (x, y) => Color.Lerp(a, b, Mathf.Clamp01((y - y0) / (y1 - y0)));
        static Paint Lit(Color c, float k = .18f) => (x, y) => S.Shade(c, (x * Canvas.Light.x + y * Canvas.Light.y) * k);

        static void Turret(Canvas c, float cx, float cy, float r, int barrels, float len, float barrelW, Color body, float angle = 0, bool brake = false)
        {
            float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
            float spread = barrelW * 2.6f;
            for (int b = 0; b < barrels; b++)
            {
                float off = (b - (barrels - 1) * .5f) * spread;
                float ax = cx - sa * off, ay = cy + ca * off, bx = ax + ca * (r + len), by = ay + sa * (r + len);
                c.Solid((x, y) => S.Segment(x, y, ax, ay, bx, by, barrelW), Metal, Ink, c.Pixel * 1.5f, null, barrelW * .9f);
                if (brake) c.Fill((x, y) => S.Circle(x, y, bx, by, barrelW * 1.45f), Plate, null, barrelW, .4f);
            }
            c.Solid((x, y) => S.Circle(x, y, cx, cy, r), body, Ink, c.Pixel * 1.8f, new Rect(cx - r, cy - r, 2 * r, 2 * r), r * .45f);
            c.Fill((x, y) => S.Circle(x, y, cx - r * .25f, cy + r * .25f, r * .35f), S.A(Color.white, .18f));
        }

        static void HullBase(Canvas c, Vector2[] hull, Color hullColor, Color deckColor, float inset)
        {
            var b = S.Bounds(hull);
            c.Solid((x, y) => S.Polygon(x, y, hull), hullColor, Ink, c.Pixel * 2.2f, b, .07f);
            c.Fill((x, y) => S.Polygon(x, y, hull) + inset, (x, y) => S.Shade(deckColor, (y * .6f - x * .1f) * .25f), b, .04f, .3f);
        }

        // ───────────────────────── Enemies ─────────────────────────
        public static Canvas Enemy(EnemyKind k, int size)
        {
            var c = new Canvas(size);
            switch (k)
            {
                case EnemyKind.Raider: Raider(c); break;
                case EnemyKind.Swarm: Swarm(c); break;
                case EnemyKind.Frigate: Frigate(c); break;
                case EnemyKind.Hovercraft: Hovercraft(c); break;
                case EnemyKind.Destroyer: Destroyer(c); break;
                case EnemyKind.Tender: Tender(c); break;
                case EnemyKind.Drone: Drone(c); break;
                case EnemyKind.Gunship: Gunship(c); break;
                case EnemyKind.Bomber: Bomber(c); break;
                case EnemyKind.Sub: Sub(c, false); break;
                case EnemyKind.HunterSub: Sub(c, true); break;
                case EnemyKind.Leviathan: Leviathan(c); break;
                case EnemyKind.SkyCarrier: Carrier(c); break;
                case EnemyKind.Titan: Titan(c); break;
            }
            return c;
        }

        static void Raider(Canvas c)
        {
            var hull = S.Hull(-.86f, .95f, .3f, .5f);
            HullBase(c, hull, Hull, Deck, .07f);
            c.Fill((x, y) => Mathf.Max(S.Polygon(x, y, hull) + .07f, -(x - .45f)), Red, new Rect(.4f, -.3f, .6f, .6f));
            c.Fill((x, y) => S.Box(x, y, .58f, 0, .14f, .03f), Ink);
            c.Solid((x, y) => S.Box(x, y, -.18f, 0, .24f, .17f, .06f), Plate, Ink, c.Pixel * 1.5f, null, .05f);
            c.Fill((x, y) => S.Box(x, y, .04f, 0, .045f, .15f, .02f), Glass);
            Turret(c, .38f, 0, .08f, 1, .22f, .025f, HullLight);
            c.Solid((x, y) => S.Box(x, y, -.9f, .11f, .06f, .07f, .02f), Ink, Ink, 0);
            c.Solid((x, y) => S.Box(x, y, -.9f, -.11f, .06f, .07f, .02f), Ink, Ink, 0);
            c.Glow(-.18f, .0f, .05f, S.A(Ember, .9f));
        }

        static void Swarm(Canvas c)
        {
            var hull = S.Hull(-.8f, .95f, .26f, .35f);
            HullBase(c, hull, RedDark, Hull, .06f);
            c.Fill((x, y) => S.Segment(x, y, -.5f, 0, .6f, 0, .03f), Red);
            c.Solid((x, y) => S.Ellipse(x, y, -.05f, 0, .2f, .12f), Plate, Ink, c.Pixel * 1.5f, null, .05f);
            c.Fill((x, y) => S.Ellipse(x, y, .05f, 0, .08f, .09f), Glass);
            c.Glow(-.85f, 0, .22f, S.A(Ember, 1), 1.5f);
            c.Glow(-.85f, 0, .1f, S.A(Color.white, 1), 1.5f);
        }

        static void Frigate(Canvas c)
        {
            var hull = S.Hull(-.9f, .96f, .27f, .55f);
            HullBase(c, hull, Hull, Deck, .05f);
            for (int i = 0; i < 6; i++) { float x0 = -.7f + i * .22f; c.Fill((x, y) => S.Box(x, y, x0, 0, .004f, .2f), S.A(Ink, .5f)); }
            c.Solid((x, y) => S.Box(x, y, -.12f, 0, .26f, .16f, .04f), HullLight, Ink, c.Pixel * 1.5f, null, .05f);
            c.Solid((x, y) => S.Box(x, y, -.05f, 0, .12f, .11f, .03f), Plate, Ink, c.Pixel * 1.2f, null, .04f);
            c.Fill((x, y) => S.Box(x, y, .04f, 0, .02f, .09f), Glass);
            c.Fill((x, y) => Mathf.Min(S.Segment(x, y, -.2f, -.2f, -.2f, .2f, .012f), S.Segment(x, y, -.26f, 0, -.14f, 0, .012f)), Ink);
            Turret(c, .5f, 0, .1f, 1, .24f, .03f, HullLight, 0, true);
            Turret(c, -.6f, 0, .09f, 1, .2f, .028f, HullLight, Mathf.PI);
            c.Fill((x, y) => S.Box(x, y, -.36f, 0, .05f, .07f, .03f), Ink);
            c.Fill((x, y) => S.Box(x, y, -.36f, 0, .05f, .02f), Red);
        }

        static void Hovercraft(Canvas c)
        {
            c.Solid((x, y) => S.Box(x, y, 0, 0, .86f, .5f, .36f), S.Hex("#1a1d21"), Ink, c.Pixel * 2, null, .12f);
            for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2; float sx = Mathf.Cos(a) * .82f, sy = Mathf.Sin(a) * .46f; c.Fill((x, y) => S.Segment(x, y, sx * .9f, sy * .85f, sx * 1.04f, sy * 1.06f, .006f), S.A(Color.black, .8f)); }
            c.Solid((x, y) => S.Box(x, y, .04f, 0, .66f, .34f, .22f), Plate, Ink, c.Pixel * 1.5f, null, .07f);
            c.Fill((x, y) => S.Box(x, y, .04f, 0, .58f, .26f, .16f), Lit(Deck));
            c.Solid((x, y) => S.Box(x, y, .3f, 0, .2f, .2f, .08f), HullLight, Ink, c.Pixel * 1.2f, null, .05f);
            c.Fill((x, y) => S.Box(x, y, .46f, 0, .04f, .17f, .03f), Glass);
            foreach (float s in new[] { -.2f, .2f })
            {
                c.Solid((x, y) => S.Circle(x, y, -.52f, s, .19f), HullLight, Ink, c.Pixel * 1.5f, null, .05f);
                c.Fill((x, y) => S.Circle(x, y, -.52f, s, .14f), S.Hex("#101215"));
            }
            c.Fill((x, y) => S.Box(x, y, -.05f, 0, .2f, .025f), Red);
        }

        static void Destroyer(Canvas c)
        {
            var hull = S.Hull(-.94f, .97f, .23f, .5f, .9f);
            HullBase(c, hull, Hull, Deck, .04f);
            c.Fill((x, y) => Mathf.Max(S.Polygon(x, y, hull) + .04f, -(x - .8f)), Red);
            c.Fill((x, y) => S.Box(x, y, .0f, 0, .7f, .006f), S.A(Ink, .4f));
            c.Solid((x, y) => S.Box(x, y, -.1f, 0, .3f, .15f, .04f), HullLight, Ink, c.Pixel * 1.5f, null, .05f);
            c.Solid((x, y) => S.Box(x, y, -.02f, 0, .14f, .1f, .03f), Plate, Ink, c.Pixel * 1.2f, null, .04f);
            c.Fill((x, y) => S.Box(x, y, .1f, 0, .02f, .08f), Glass);
            c.Solid((x, y) => S.Ellipse(x, y, -.3f, 0, .07f, .06f), Ink, Ink, 0);
            c.Fill((x, y) => S.Ellipse(x, y, -.3f, 0, .07f, .015f), Red);
            Turret(c, .56f, 0, .085f, 2, .2f, .02f, HullLight, 0, false);
            Turret(c, .34f, 0, .08f, 2, .18f, .019f, HullLight, 0, false);
            Turret(c, -.62f, 0, .085f, 2, .2f, .02f, HullLight, Mathf.PI, false);
            c.Glow(-.92f, .1f, .06f, S.A(Ember, .8f)); c.Glow(-.92f, -.1f, .06f, S.A(Ember, .8f));
        }

        static void Tender(Canvas c)
        {
            var hull = S.Hull(-.88f, .92f, .34f, .62f, .95f);
            HullBase(c, hull, Hull, S.Hex("#5a6460"), .06f);
            c.Fill((x, y) => S.Circle(x, y, -.32f, 0, .19f), S.Hex("#2b9a5a"), null, .03f);
            c.Fill((x, y) => Mathf.Min(S.Box(x, y, -.32f, 0, .13f, .04f), S.Box(x, y, -.32f, 0, .04f, .13f)), White);
            c.Solid((x, y) => S.Box(x, y, .36f, 0, .18f, .2f, .04f), HullLight, Ink, c.Pixel * 1.5f, null, .05f);
            c.Fill((x, y) => S.Box(x, y, .5f, 0, .025f, .16f), Glass);
            for (int i = 0; i < 3; i++) { float cy = -.16f + i * .16f; c.Solid((x, y) => S.Box(x, y, .05f, cy, .07f, .06f, .01f), i == 1 ? S.Hex("#c48a2c") : S.Hex("#7a5a2a"), Ink, c.Pixel, null, .03f); }
            c.Solid((x, y) => S.Segment(x, y, -.7f, -.2f, -.05f, .26f, .025f), Gold, Ink, c.Pixel * 1.2f);
            c.Fill((x, y) => S.Circle(x, y, -.7f, -.2f, .05f), Ink);
        }

        static void Rotor(Canvas c, float cx, float cy, float r, float alpha = .35f)
        {
            c.Fill((x, y) => S.Circle(x, y, cx, cy, r), (x, y) => { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r; return S.A(S.Hex("#c9d2da"), alpha * (.4f + .6f * d)); });
            c.Stroke((x, y) => S.Circle(x, y, cx, cy, r), S.A(Ink, .5f), c.Pixel * 1.2f);
            c.Fill((x, y) => S.Circle(x, y, cx, cy, r * .14f), Ink);
        }

        static void Drone(Canvas c)
        {
            foreach (var (sx, sy) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                c.Solid((x, y) => S.Segment(x, y, 0, 0, sx * .5f, sy * .5f, .055f), Hull, Ink, c.Pixel * 1.5f, null, .03f);
            foreach (var (sx, sy) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }) Rotor(c, sx * .52f, sy * .52f, .34f);
            c.Solid((x, y) => S.Box(x, y, 0, 0, .26f, .2f, .1f), HullLight, Ink, c.Pixel * 2, null, .08f);
            c.Fill((x, y) => S.Circle(x, y, .16f, 0, .07f), Red, null, .03f);
            c.Glow(.16f, 0, .16f, S.A(Red, .9f));
        }

        public static Canvas RotorBlades(int size, int blades, Color color)
        {
            var c = new Canvas(size);
            for (int b = 0; b < blades; b++)
            {
                float a = b * Mathf.PI * 2 / blades;
                c.Solid((x, y) => S.Segment(x, y, 0, 0, Mathf.Cos(a) * .95f, Mathf.Sin(a) * .95f, .045f), color, Ink, c.Pixel * 1.5f, null, .03f);
            }
            c.Fill((x, y) => S.Circle(x, y, 0, 0, .1f), Ink);
            return c;
        }

        static void Gunship(Canvas c)
        {
            c.Solid((x, y) => S.Segment(x, y, -.88f, 0, -.2f, 0, .055f), Hull, Ink, c.Pixel * 1.5f, null, .03f);
            c.Solid((x, y) => S.Box(x, y, -.86f, 0, .05f, .2f, .02f), Hull, Ink, c.Pixel * 1.5f, null, .03f);
            c.Solid((x, y) => S.Box(x, y, -.05f, 0, .1f, .48f, .04f), HullLight, Ink, c.Pixel * 1.5f, null, .04f);
            foreach (float s in new[] { -.42f, .42f }) c.Solid((x, y) => S.Box(x, y, .02f, s, .14f, .06f, .05f), Ink, Ink, 0, null, .03f);
            c.Solid((x, y) => S.Ellipse(x, y, .1f, 0, .42f, .2f), Hull, Ink, c.Pixel * 2, null, .08f);
            c.Fill((x, y) => S.Ellipse(x, y, .32f, 0, .16f, .13f), Grad(S.Hex("#2d7fa8"), Glass));
            c.Fill((x, y) => S.Box(x, y, -.1f, 0, .14f, .025f), Red);
            c.Glow(-.9f, .18f, .06f, Red);
        }

        static void Bomber(Canvas c)
        {
            var wing = new[] { new Vector2(.2f, 0), new Vector2(-.15f, .95f), new Vector2(-.38f, .95f), new Vector2(-.3f, 0), new Vector2(-.38f, -.95f), new Vector2(-.15f, -.95f) };
            c.Solid((x, y) => S.Polygon(x, y, wing), Hull, Ink, c.Pixel * 2, null, .06f);
            c.Fill((x, y) => Mathf.Max(S.Polygon(x, y, wing), .8f - Mathf.Abs(y)), Red);
            var tail = new[] { new Vector2(-.72f, 0), new Vector2(-.88f, .32f), new Vector2(-.94f, .32f), new Vector2(-.86f, 0), new Vector2(-.94f, -.32f), new Vector2(-.88f, -.32f) };
            c.Solid((x, y) => S.Polygon(x, y, tail), Hull, Ink, c.Pixel * 2, null, .04f);
            c.Solid((x, y) => S.Ellipse(x, y, -.1f, 0, .82f, .11f), HullLight, Ink, c.Pixel * 2, null, .07f);
            c.Fill((x, y) => S.Ellipse(x, y, .56f, 0, .12f, .06f), Glass);
            foreach (float s in new[] { -.62f, -.32f, .32f, .62f })
            {
                float ex = -.14f - Mathf.Abs(s) * .12f;
                c.Solid((x, y) => S.Ellipse(x, y, ex, s, .16f, .055f), Hull, Ink, c.Pixel * 1.5f, null, .03f);
                Rotor(c, ex + .17f, s, .13f, .3f);
            }
        }

        static void Sub(Canvas c, bool hunter)
        {
            float hw = hunter ? .16f : .2f;
            c.Solid((x, y) => S.Box(x, y, 0, 0, .9f, hw, hw), hunter ? S.Hex("#232a2f") : S.Hex("#1d2226"), Ink, c.Pixel * 2, null, .09f);
            c.Fill((x, y) => S.Box(x, y, 0, 0, .8f, hw * .25f, hw * .2f), S.A(Plate, .25f));
            c.Solid((x, y) => S.Ellipse(x, y, .22f, 0, .2f, .085f), HullLight, Ink, c.Pixel * 1.5f, null, .05f);
            c.Solid((x, y) => S.Box(x, y, .24f, 0, .02f, .2f, .01f), Hull, Ink, c.Pixel);
            c.Solid((x, y) => S.Box(x, y, -.82f, 0, .03f, hw + .1f, .01f), Hull, Ink, c.Pixel);
            if (hunter) c.Glow(-.92f, 0, .12f, S.A(Glass, .9f)); else c.Fill((x, y) => S.Circle(x, y, -.9f, 0, .05f), Ink);
            c.Fill((x, y) => S.Box(x, y, -.3f, 0, .15f, .02f), Red);
        }

        static void Leviathan(Canvas c)
        {
            var hull = S.Hull(-.95f, .98f, .3f, .55f, .92f, 26);
            HullBase(c, hull, Hull, Deck, .05f);
            for (int i = 0; i < 9; i++) { float x0 = -.8f + i * .2f; c.Fill((x, y) => S.Box(x, y, x0, 0, .005f, .24f), S.A(Ink, .45f)); }
            c.Fill((x, y) => Mathf.Max(S.Polygon(x, y, hull) + .05f, -(x - .78f)), Red);
            c.Solid((x, y) => S.Box(x, y, -.12f, 0, .3f, .2f, .05f), HullLight, Ink, c.Pixel * 2, null, .06f);
            c.Solid((x, y) => S.Box(x, y, -.06f, 0, .17f, .14f, .04f), Plate, Ink, c.Pixel * 1.5f, null, .04f);
            c.Fill((x, y) => S.Box(x, y, .08f, 0, .02f, .11f), S.Hex("#ff5a3a"));
            foreach (float vy in new[] { -.11f, .11f }) { c.Fill((x, y) => S.Box(x, y, -.3f, vy, .06f, .03f, .015f), Ink); c.Glow(-.3f, vy, .07f, S.A(Ember, 1)); }
            Turret(c, .62f, 0, .1f, 3, .2f, .018f, HullLight);
            Turret(c, .38f, 0, .1f, 3, .18f, .018f, HullLight);
            Turret(c, -.5f, 0, .1f, 3, .2f, .018f, HullLight, Mathf.PI);
            Turret(c, -.74f, 0, .09f, 2, .16f, .018f, HullLight, Mathf.PI);
            foreach (float sy in new[] { -.21f, .21f }) for (int i = 0; i < 4; i++) { float sx = -.55f + i * .3f; Turret(c, sx, sy, .045f, 1, .08f, .012f, Plate, sy > 0 ? Mathf.PI * .5f : -Mathf.PI * .5f); }
        }

        static void Carrier(Canvas c)
        {
            var body = new[] { new Vector2(.95f, 0), new Vector2(.3f, .55f), new Vector2(-.75f, .75f), new Vector2(-.9f, .5f), new Vector2(-.9f, -.5f), new Vector2(-.75f, -.75f), new Vector2(.3f, -.55f) };
            c.Solid((x, y) => S.Polygon(x, y, body), Hull, Ink, c.Pixel * 2, null, .08f);
            c.Fill((x, y) => S.Polygon(x, y, body) + .1f, Lit(Deck, .2f));
            c.Fill((x, y) => S.Box(x, y, -.1f, 0, .62f, .12f, .02f), S.Hex("#3a4047"));
            for (int i = 0; i < 6; i++) { float x0 = -.6f + i * .22f; c.Fill((x, y) => S.Box(x, y, x0, 0, .05f, .012f), Color.white); }
            c.Solid((x, y) => S.Box(x, y, .1f, .32f, .16f, .07f, .03f), HullLight, Ink, c.Pixel * 1.5f, null, .04f);
            c.Fill((x, y) => S.Box(x, y, .22f, .32f, .02f, .05f), Glass);
            foreach (var (rx, ry) in new[] { (-.6f, .55f), (-.6f, -.55f), (-.15f, .52f), (-.15f, -.52f), (.35f, .4f), (.35f, -.4f) }) Rotor(c, rx, ry, .17f, .35f);
            c.Fill((x, y) => Mathf.Max(S.Polygon(x, y, body), .72f - x), Red);
            c.Glow(.7f, 0, .1f, S.A(Red, 1));
        }

        static void Titan(Canvas c)
        {
            c.Solid((x, y) => S.Box(x, y, 0, 0, .95f, .34f, .34f), S.Hex("#151a1e"), Ink, c.Pixel * 2, null, .12f);
            for (int i = 0; i < 8; i++)
            {
                float x0 = -.7f + i * .2f;
                c.Fill((x, y) => S.Box(x, y, x0, 0, .012f, .3f), S.A(S.Hex("#38e3d1"), .55f));
            }
            c.Fill((x, y) => S.Box(x, y, 0, 0, .75f, .06f, .04f), S.A(Plate, .35f));
            c.Solid((x, y) => S.Ellipse(x, y, .25f, 0, .26f, .13f), HullLight, Ink, c.Pixel * 2, null, .06f);
            foreach (float s in new[] { -.36f, .36f }) c.Solid((x, y) => S.RotBox(x, y, .7f, s, .2f, .04f, s > 0 ? .5f : -.5f, .02f), Hull, Ink, c.Pixel * 1.5f, null, .03f);
            c.Glow(.82f, 0, .14f, S.A(S.Hex("#38e3d1"), 1)); c.Glow(-.9f, 0, .18f, S.A(Red, .9f));
            for (int i = 0; i < 5; i++) { float x0 = -.6f + i * .3f; c.Glow(x0, .25f, .05f, S.A(S.Hex("#38e3d1"), .8f)); c.Glow(x0, -.25f, .05f, S.A(S.Hex("#38e3d1"), .8f)); }
        }

        // ───────────────────────── Allied ─────────────────────────
        public static Canvas Flagship(int size)
        {
            var c = new Canvas(size);
            var hull = S.Hull(-.92f, .97f, .26f, .52f, .9f);
            HullBase(c, hull, Navy, S.Hex("#c7ced6"), .05f);
            c.Fill((x, y) => Mathf.Max(S.Polygon(x, y, hull) + .05f, Mathf.Abs(Mathf.Abs(y) - .16f) - .012f), Gold);
            c.Solid((x, y) => S.Box(x, y, -.15f, 0, .28f, .15f, .05f), White, Ink, c.Pixel * 1.5f, null, .05f);
            c.Solid((x, y) => S.Box(x, y, -.08f, 0, .14f, .1f, .04f), S.Hex("#d9e1e8"), Ink, c.Pixel * 1.2f, null, .04f);
            c.Fill((x, y) => S.Box(x, y, .05f, 0, .02f, .08f), Sky);
            c.Fill((x, y) => Mathf.Min(S.Segment(x, y, -.25f, -.18f, -.25f, .18f, .012f), S.Circle(x, y, -.25f, 0, .03f)), Navy);
            c.Fill((x, y) => S.Box(x, y, .72f, 0, .07f, .07f, .07f), Gold);
            c.Fill((x, y) => S.Box(x, y, -.6f, 0, .12f, .08f, .02f), S.A(Teak, 1));
            return c;
        }

        public static Canvas FlagshipTurret(int size)
        {
            var c = new Canvas(size);
            Turret(c, 0, 0, .34f, 2, .58f, .07f, White, 0, true);
            c.Fill((x, y) => S.Box(x, y, -.1f, 0, .2f, .03f), Gold);
            return c;
        }

        public static Canvas Jet(int size)
        {
            var c = new Canvas(size);
            var wing = new[] { new Vector2(.15f, 0), new Vector2(-.35f, .85f), new Vector2(-.5f, .85f), new Vector2(-.35f, 0), new Vector2(-.5f, -.85f), new Vector2(-.35f, -.85f) };
            c.Solid((x, y) => S.Polygon(x, y, wing), S.Hex("#aab6c2"), Ink, c.Pixel * 2, null, .05f);
            c.Solid((x, y) => S.Ellipse(x, y, 0, 0, .9f, .12f), White, Ink, c.Pixel * 2, null, .06f);
            c.Fill((x, y) => S.Ellipse(x, y, .45f, 0, .18f, .06f), S.Hex("#3a8fd0"));
            c.Fill((x, y) => S.Circle(x, y, -.42f, .6f, .07f), Navy); c.Fill((x, y) => S.Circle(x, y, -.42f, -.6f, .07f), Navy);
            c.Glow(-.9f, 0, .2f, S.A(Ember, 1));
            return c;
        }

        // ───────────────────────── Towers ─────────────────────────
        public static Canvas TowerBase(int tier, bool water, int size)
        {
            var c = new Canvas(size);
            Color rim = tier == 2 ? Gold : tier == 1 ? S.Hex("#e0b040") : S.Hex("#8c98a2");
            Color stone = water ? S.Hex("#5d6872") : S.Hex("#9aa3a5");
            if (water)
                foreach (var (px, py) in new[] { (.62f, .62f), (-.62f, .62f), (.62f, -.62f), (-.62f, -.62f) })
                    c.Solid((x, y) => S.Circle(x, y, px, py, .14f), S.Hex("#3a434b"), Ink, c.Pixel * 2, null, .06f);
            Vector2[] oct = new Vector2[8];
            for (int i = 0; i < 8; i++) { float a = (i + .5f) * Mathf.PI / 4; oct[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * .82f; }
            c.Solid((x, y) => S.Polygon(x, y, oct), stone, Ink, c.Pixel * 2.5f, null, .12f, (x, y) => S.Shade(stone, (S.Fbm(x * 6 + 3, y * 6, 5) - .5f) * .25f));
            c.Stroke((x, y) => S.Polygon(x, y, oct) + .1f, S.A(rim, .95f), .045f);
            if (tier >= 1) for (int i = 0; i < 8; i++) { float a = (i + .5f) * Mathf.PI / 4; float bx = Mathf.Cos(a) * .66f, by = Mathf.Sin(a) * .66f; c.Fill((x, y) => S.Circle(x, y, bx, by, .035f), tier == 2 ? Gold : Ink, null, .02f); }
            c.Fill((x, y) => S.Circle(x, y, 0, 0, .5f), S.A(Ink, .25f));
            if (tier == 0) for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + Mathf.PI / 4; float bx = Mathf.Cos(a) * .62f, by = Mathf.Sin(a) * .62f; c.Fill((x, y) => S.Circle(x, y, bx, by, .03f), Ink); }
            return c;
        }

        public static Canvas TowerTurret(TowerKind k, int tier, int size)
        {
            var c = new Canvas(size);
            Color body = tier == 2 ? S.Hex("#c9a24a") : tier == 1 ? S.Hex("#6f8796") : S.Hex("#5e7482");
            Color accent = tier == 2 ? Gold : Sky;
            switch (k)
            {
                case TowerKind.Cannon:
                    if (tier == 2) Turret(c, -.05f, 0, .34f, 2, .5f, .07f, body, 0, true);
                    else Turret(c, -.05f, 0, .34f + tier * .03f, 1, .5f + tier * .06f, .075f + tier * .015f, body, 0, tier == 1);
                    c.Fill((x, y) => S.Box(x, y, -.2f, 0, .08f, .2f, .03f), S.A(Ink, .35f));
                    break;
                case TowerKind.Gatling:
                    for (int b = 0; b < 3 + tier; b++) { float off = (b - (2 + tier) * .5f) * .06f; c.Solid((x, y) => S.Segment(x, y, .1f, off, .82f, off, .03f), Metal, Ink, c.Pixel * 1.2f, null, .02f); }
                    c.Solid((x, y) => S.Box(x, y, .7f, 0, .05f, (3 + tier) * .04f, .02f), Plate, Ink, c.Pixel * 1.2f);
                    c.Solid((x, y) => S.Box(x, y, -.05f, 0, .28f, .26f, .1f), body, Ink, c.Pixel * 2, null, .1f);
                    c.Solid((x, y) => S.Box(x, y, -.12f, .3f, .14f, .09f, .03f), S.Hex("#6b5a2a"), Ink, c.Pixel * 1.5f, null, .04f);
                    c.Fill((x, y) => S.Box(x, y, .1f, 0, .03f, .12f), accent);
                    break;
                case TowerKind.Flak:
                    int barrels = tier == 2 ? 4 : 2;
                    for (int b = 0; b < barrels; b++) { float off = (b - (barrels - 1) * .5f) * .14f; c.Solid((x, y) => S.Segment(x, y, 0, off, .86f, off, .045f), Metal, Ink, c.Pixel * 1.5f, null, .03f); c.Fill((x, y) => S.Circle(x, y, .86f, off, .06f), Plate); }
                    c.Solid((x, y) => S.Box(x, y, -.1f, 0, .32f, .34f, .06f), body, Ink, c.Pixel * 2, null, .1f);
                    c.Solid((x, y) => S.Ellipse(x, y, -.3f, 0, .1f, .22f), Plate, Ink, c.Pixel * 1.5f, null, .05f);
                    c.Fill((x, y) => S.Circle(x, y, -.3f, 0, .04f), accent);
                    break;
                case TowerKind.Torpedo:
                    int tubes = 2 + tier;
                    c.Solid((x, y) => S.Box(x, y, .1f, 0, .62f, .14f + tubes * .07f, .08f), body, Ink, c.Pixel * 2, null, .1f);
                    for (int b = 0; b < tubes; b++) { float off = (b - (tubes - 1) * .5f) * .15f; c.Fill((x, y) => S.Box(x, y, .45f, off, .3f, .045f, .04f), S.Hex("#1d2a33")); c.Fill((x, y) => S.Circle(x, y, .72f, off, .045f), Ink); }
                    c.Fill((x, y) => S.Box(x, y, -.32f, 0, .1f, .06f), accent);
                    break;
                case TowerKind.Sonar:
                    c.Solid((x, y) => S.Circle(x, y, 0, 0, .5f + tier * .05f), body, Ink, c.Pixel * 2, null, .2f);
                    for (int r = 1; r <= 3; r++) { float rr = r * .13f; c.Stroke((x, y) => S.Circle(x, y, 0, 0, rr), S.A(accent, .7f), .025f); }
                    c.Glow(0, 0, .2f, S.A(accent, 1));
                    break;
                case TowerKind.Missile:
                    int n = 2 + tier;
                    c.Solid((x, y) => S.Box(x, y, 0, 0, .62f, .62f, .1f), body, Ink, c.Pixel * 2, null, .1f);
                    float cell = 1.1f / n;
                    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                    {
                        float cx = -.55f + cell * (i + .5f), cy = -.55f + cell * (j + .5f);
                        c.Fill((x, y) => S.Circle(x, y, cx, cy, cell * .38f), S.Hex("#1a2026"));
                        c.Fill((x, y) => S.Circle(x, y, cx, cy, cell * .24f), White, null, cell * .2f);
                        c.Fill((x, y) => S.Circle(x, y, cx + cell * .05f, cy + cell * .05f, cell * .1f), Red);
                    }
                    break;
                case TowerKind.Tesla:
                    for (int r = 3; r >= 1; r--) { float rr = .2f + r * .13f; c.Solid((x, y) => S.Circle(x, y, 0, 0, rr), r % 2 == 0 ? S.Hex("#b8733a") : S.Hex("#8d5430"), Ink, c.Pixel * 1.5f, null, .06f); }
                    c.Solid((x, y) => S.Circle(x, y, 0, 0, .2f), S.Hex("#d9f6ff"), Ink, c.Pixel * 1.5f, null, .08f);
                    c.Glow(0, 0, .45f, S.A(S.Hex("#7fe8ff"), .9f));
                    break;
                case TowerKind.Mortar:
                    for (int i = 0; i < 10; i++) { float a = i * Mathf.PI * 2 / 10; float sx = Mathf.Cos(a) * .62f, sy = Mathf.Sin(a) * .62f; c.Solid((x, y) => S.RotBox(x, y, sx, sy, .1f, .17f, a, .06f), tier == 2 ? S.Hex("#a08850") : S.Hex("#8a7a55"), Ink, c.Pixel * 1.5f, null, .06f); }
                    c.Solid((x, y) => S.Segment(x, y, -.05f, 0, .4f, 0, .2f + tier * .02f), body, Ink, c.Pixel * 2, null, .12f);
                    c.Fill((x, y) => S.Circle(x, y, .4f, 0, .14f + tier * .02f), S.Hex("#14181c"));
                    c.Fill((x, y) => S.Box(x, y, -.05f, 0, .04f, .22f), accent);
                    break;
            }
            return c;
        }

        public static Canvas TowerIcon(TowerKind k, int size)
        {
            var c = new Canvas(size);
            c.Draw(TowerBase(1, false, size), 0, 0, .95f);
            var t = TowerTurret(k, 1, size);
            // Icons show the turret angled up-right, as if aiming.
            var rotated = new Canvas(size);
            float a = k == TowerKind.Missile || k == TowerKind.Tesla || k == TowerKind.Sonar ? 0 : Mathf.PI / 4, ca = Mathf.Cos(-a), sa = Mathf.Sin(-a);
            for (int j = 0; j < size; j++) for (int i = 0; i < size; i++)
            {
                float x = (i + .5f) / size * 2 - 1, y = (j + .5f) / size * 2 - 1;
                float sx = x * ca - y * sa, sy = x * sa + y * ca;
                int si = (int)((sx + 1) / 2 * size), sj = (int)((sy + 1) / 2 * size);
                if (si >= 0 && sj >= 0 && si < size && sj < size) rotated.px[j * size + i] = t.px[sj * size + si];
            }
            c.Draw(rotated, 0, 0, .9f);
            return c;
        }
    }
}
