using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    public struct Island
    {
        public Vector2 center; public float rx, ry; public int seed;
        public Island(float x, float y, float rx, float ry, int seed) { center = new Vector2(x, y); this.rx = rx; this.ry = ry; this.seed = seed; }
        // Approximate signed distance in world units: negative inside.
        public float Distance(Vector2 p)
        {
            Vector2 d = p - center;
            float ex = d.x / rx, ey = d.y / ry;
            float e = Mathf.Sqrt(ex * ex + ey * ey);
            float a = Mathf.Atan2(ey, ex);
            float edge = 1 + .11f * Mathf.Sin(3 * a + seed) + .07f * Mathf.Sin(5 * a + seed * 2.3f) + .035f * Mathf.Sin(11 * a + seed * 1.7f);
            return (e - edge) * Mathf.Min(rx, ry);
        }
    }

    public sealed class Lane
    {
        public readonly Vector2[] points; public readonly float[] cumulative; public readonly float length;
        public Lane(Vector2[] control)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i < control.Length - 1; i++)
            {
                Vector2 p0 = control[Math.Max(i - 1, 0)], p1 = control[i], p2 = control[i + 1], p3 = control[Math.Min(i + 2, control.Length - 1)];
                int steps = Math.Max(4, (int)(Vector2.Distance(p1, p2) * 3));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    pts.Add(.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            pts.Add(control[control.Length - 1]);
            points = pts.ToArray(); cumulative = new float[points.Length];
            for (int i = 1; i < points.Length; i++) cumulative[i] = cumulative[i - 1] + Vector2.Distance(points[i - 1], points[i]);
            length = cumulative[cumulative.Length - 1];
        }
        public Vector2 Sample(float d, out Vector2 direction)
        {
            if (d <= 0) { direction = (points[1] - points[0]).normalized; return points[0] + direction * d; }
            if (d >= length) { direction = (points[points.Length - 1] - points[points.Length - 2]).normalized; return points[points.Length - 1]; }
            int lo = 0, hi = cumulative.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) >> 1; if (cumulative[mid] <= d) lo = mid; else hi = mid; }
            float seg = cumulative[hi] - cumulative[lo];
            direction = seg > 1e-5f ? (points[hi] - points[lo]) / seg : Vector2.right;
            return Vector2.Lerp(points[lo], points[hi], seg > 1e-5f ? (d - cumulative[lo]) / seg : 0);
        }
        public float DistanceTo(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i], b = points[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
    }

    public sealed class MapDef
    {
        public string name;
        public Theme theme;
        public Island[] islands;
        public Vector2[][] seaControl, airControl;
        public Vector2[] sites;
        public Vector2 harbor, flagshipStart;
        Lane[] sea, air;
        public Lane[] Sea => sea ?? (sea = Build(seaControl));
        public Lane[] Air => air ?? (air = Build(airControl != null && airControl.Length > 0 ? airControl : DefaultAir()));
        Vector2[][] DefaultAir()
        {
            var r = new Vector2[seaControl.Length][];
            for (int i = 0; i < r.Length; i++)
            {
                Vector2 s = seaControl[i][0]; Vector2 mid = Vector2.Lerp(s, harbor, .5f) + new Vector2(0, (i % 2 == 0 ? 1.5f : -1.5f));
                r[i] = new[] { s, mid, harbor };
            }
            return r;
        }
        static Lane[] Build(Vector2[][] c) { var r = new Lane[c.Length]; for (int i = 0; i < c.Length; i++) r[i] = new Lane(c[i]); return r; }
        public float Land(Vector2 p) { float d = 99; foreach (var i in islands) d = Mathf.Min(d, i.Distance(p)); return d; }
        public bool IsWater(Vector2 p) => Land(p) > .25f && Mathf.Abs(p.x) < 15.6f && Mathf.Abs(p.y) < 8.6f;
    }

    public sealed class MissionDef
    {
        public int index;
        public string name, region, briefing, intro;
        public MapDef map;
        public int credits, lives = 20;
        public float hpScale = 1;
        public Weather weather;
        public WaveDef[] waves;
        public bool flagship;
    }

    public sealed class TechDef
    {
        public string name, description; public int[] costs; public float perRank;
    }

    public struct Modifiers
    {
        public int credits, lives; public float damage, rate, reward, cooldown;
        public static Modifiers None => new Modifiers { damage = 1, rate = 1, reward = 1, cooldown = 1 };
    }

    public static class Campaign
    {
        public static readonly TechDef[] Techs =
        {
            new TechDef { name = "War Chest", description = "+40 starting credits per rank.", costs = new[] { 1, 1, 2 }, perRank = 40 },
            new TechDef { name = "Harbor Walls", description = "+3 harbor integrity per rank.", costs = new[] { 1, 1, 2 }, perRank = 3 },
            new TechDef { name = "High Explosives", description = "+8% damage for every defense per rank.", costs = new[] { 1, 2, 2 }, perRank = .08f },
            new TechDef { name = "Rapid Loaders", description = "+6% fire rate for every defense per rank.", costs = new[] { 1, 2, 2 }, perRank = .06f },
            new TechDef { name = "Salvage Crews", description = "+10% credits from sunk enemies per rank.", costs = new[] { 1, 1, 2 }, perRank = .10f },
            new TechDef { name = "Command Uplink", description = "-12% ability cooldowns per rank.", costs = new[] { 1, 1, 2 }, perRank = .12f },
        };

        public static Modifiers FromTech(int[] ranks)
        {
            var m = Modifiers.None;
            int R(int i) => ranks != null && i < ranks.Length ? Math.Max(0, Math.Min(3, ranks[i])) : 0;
            m.credits = (int)(R(0) * Techs[0].perRank); m.lives = (int)(R(1) * Techs[1].perRank);
            m.damage = 1 + R(2) * Techs[2].perRank; m.rate = 1 + R(3) * Techs[3].perRank;
            m.reward = 1 + R(4) * Techs[4].perRank; m.cooldown = 1 - R(5) * Techs[5].perRank;
            return m;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);
        static WaveDef[] Waves(params string[] scripts)
        {
            var w = new WaveDef[scripts.Length];
            for (int i = 0; i < scripts.Length; i++) w[i] = Db.ParseWave(scripts[i], 25 + i * 6);
            return w;
        }

        static MissionDef[] missions;
        public static MissionDef[] Missions => missions ?? (missions = Build());
        public static int Count => Missions.Length;

        static MissionDef[] Build()
        {
            var list = new List<MissionDef>();

            // 1 â”€ First Contact â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            list.Add(new MissionDef
            {
                name = "First Contact", hpScale = .9f, region = "Coral Archipelago", credits = 260, weather = Weather.Clear,
                briefing = "An unknown fleet has been sighted west of Port Azure. Build coastal defenses along the channel and hold the harbor.",
                intro = "Tap a gold build site to construct a defense.",
                map = new MapDef
                {
                    name = "Port Azure", theme = Theme.Tropical,
                    islands = new[] { new Island(-9, 6.4f, 5.5f, 2.6f, 1), new Island(-11.5f, -6.2f, 4.2f, 2.3f, 2), new Island(-2.5f, 3.6f, 2.6f, 2.0f, 3), new Island(2.5f, -6.4f, 4.2f, 2.4f, 4), new Island(7.8f, 6.8f, 3.6f, 1.9f, 5), new Island(8.8f, -4.6f, 2.8f, 2.0f, 6), new Island(19.2f, -1, 2.4f, 7, 7) },
                    seaControl = new[] { new[] { V(-18, 2.2f), V(-12, 2.4f), V(-8, -1.6f), V(-3.5f, -2.8f), V(1, -.8f), V(4.6f, 3), V(9.5f, 2.6f), V(12.5f, -.6f), V(14.8f, -1) } },
                    sites = new[] { V(-12.5f, 4.6f), V(-11.2f, -1.2f), V(-6.4f, -4.4f), V(-4.6f, -.3f), V(-1.2f, -3.9f), V(1.6f, 1.6f), V(4.4f, .3f), V(7.4f, 4.6f), V(10.0f, 0.0f), V(12.0f, 3.6f) },
                    harbor = V(14.8f, -1), flagshipStart = V(12.5f, -3.5f),
                },
                waves = Waves(
                    "raider x5 @2",
                    "raider x8 @1.4",
                    "swarm x10 @.7",
                    "raider x8 @1.1; swarm x6 @.6 +6",
                    "frigate x3 @3.5",
                    "raider x10 @.9; frigate x2 @4 +4",
                    "swarm x18 @.45; raider x6 @1.2 +3",
                    "frigate x6 @2.2; raider x10 @.9 +2; swarm x12 @.5 +10"),
            });

            // 2 â”€ Narrow Straits â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            list.Add(new MissionDef
            {
                name = "Narrow Straits", hpScale = 1.05f, region = "Coral Archipelago", credits = 300, weather = Weather.Clear, flagship = true,
                briefing = "The enemy is threading the winding straits toward Fort Coral. Your flagship Resolute has joined the defense.",
                intro = "Your flagship has arrived. Tap it, then tap the sea to move it. It fires at anything in range.",
                map = new MapDef
                {
                    name = "Fort Coral", theme = Theme.Tropical,
                    islands = new[] { new Island(-10.5f, 0.0f, 3.0f, 2.6f, 11), new Island(-3.5f, 5.6f, 4.2f, 2.0f, 12), new Island(-2.6f, -4.0f, 3.4f, 2.0f, 13), new Island(4.4f, 1.0f, 2.4f, 2.4f, 14), new Island(10.8f, 6.4f, 4.0f, 1.8f, 15), new Island(10.6f, -5.8f, 4.2f, 2.2f, 16), new Island(-14, 7.4f, 2.6f, 1.4f, 17), new Island(19.2f, 0.6f, 2.4f, 7, 18) },
                    seaControl = new[] { new[] { V(-18, 5), V(-13, 4.6f), V(-6.6f, 3.0f), V(-6.2f, -1.0f), V(-7.6f, -5.4f), V(-4, -7.6f), V(1.4f, -6.6f), V(2.0f, -2.4f), V(0.8f, 2.6f), V(4.4f, 4.6f), V(8.0f, 3.0f), V(8.2f, -1.6f), V(12.5f, -2.2f), V(13.8f, 0.2f), V(15.2f, 0.6f) } },
                    sites = new[] { V(-12.6f, 2.8f), V(-9.6f, 6.2f), V(-8.6f, 1.6f), V(-4.4f, 1.4f), V(-4.6f, -2.6f), V(-9.6f, -6.8f), V(-0.6f, -4.6f), V(3.6f, -3.4f), V(-1.2f, 0.4f), V(2.2f, 5.8f), V(6.2f, 1.2f), V(6.4f, 6.0f), V(10.6f, 0.4f), V(11.0f, -4.2f), V(13.6f, 2.6f), V(-13.4f, 7.0f) },
                    harbor = V(15.2f, .6f), flagshipStart = V(13, -1),
                },
                waves = Waves(
                    "raider x8 @1.4",
                    "swarm x12 @.6",
                    "hover x5 @1.8",
                    "raider x10 @1; hover x4 @1.5 +5",
                    "frigate x4 @3",
                    "swarm x20 @.4; hover x4 @1.2 +4",
                    "frigate x5 @2.4; raider x10 @.8 +3",
                    "hover x10 @.9; swarm x14 @.45 +4",
                    "frigate x6 @2; hover x8 @1 +5",
                    "frigate x8 @1.8; hover x10 @.9 +2; swarm x24 @.35 +8"),
            });

            // 3 â”€ Storm Front â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            list.Add(new MissionDef
            {
                name = "Storm Front", hpScale = 1.15f, region = "Thunder Reach", credits = 340, weather = Weather.Storm, flagship = true,
                briefing = "Under cover of a squall, the Iron Tide launches its first aircraft. They fly over land, straight for the lighthouse.",
                intro = "Aircraft ignore the sea lanes. Only Gatling Nests, Flak, Missile Silos and Tesla Spires can hit them.",
                map = new MapDef
                {
                    name = "Gale Point", theme = Theme.Storm,
                    islands = new[] { new Island(-8.5f, 5.2f, 5.0f, 2.4f, 21), new Island(-9.5f, -4.6f, 3.6f, 2.8f, 22), new Island(-0.8f, 0.4f, 3.0f, 2.2f, 23), new Island(6.5f, 6.2f, 3.6f, 2.0f, 24), new Island(6.4f, -6.2f, 4.2f, 2.0f, 25), new Island(19.2f, 0, 2.4f, 7.5f, 26) },
                    seaControl = new[] { new[] { V(-18, 0.6f), V(-12.5f, 0.8f), V(-5.6f, -1.6f), V(-3.6f, -4.8f), V(1.2f, -3.4f), V(3.4f, 0.6f), V(2.6f, 3.4f), V(8.0f, 2.6f), V(11.6f, 0.4f), V(14.6f, 0.2f) } },
                    airControl = new[] { new[] { V(-18, 7), V(-8, 2.6f), V(2, 1.8f), V(9, 0.8f), V(14.6f, 0.2f) }, new[] { V(-18, -7.6f), V(-6, -6.4f), V(4, -2.0f), V(14.6f, 0.2f) } },
                    sites = new[] { V(-12.6f, 3.0f), V(-10.2f, -1.6f), V(-7.0f, 1.4f), V(-6.8f, -4.0f), V(-2.4f, -2.6f), V(-0.4f, -6.0f), V(1.2f, 4.6f), V(4.4f, -2.2f), V(5.6f, 1.2f), V(9.4f, 4.6f), V(10.0f, -1.6f), V(12.8f, 3.0f), V(-3.8f, 3.6f) },
                    harbor = V(14.6f, 0.2f), flagshipStart = V(12.8f, -2.5f),
                },
                waves = Waves(
                    "raider x8 @1.2",
                    "drone x8 @1",
                    "raider x8 @1.1; drone x6 @1 +4",
                    "gunship x4 @2.5",
                    "frigate x4 @2.5; drone x10 @.7 +3 p1",
                    "hover x8 @1; gunship x4 @2 +4",
                    "drone x16 @.5; swarm x16 @.45 +2",
                    "frigate x6 @2; gunship x6 @1.6 +4 p1",
                    "gunship x8 @1.4; drone x14 @.5 +3 p0; hover x8 @.9 +6",
                    "frigate x8 @1.6; gunship x10 @1.2 +4; drone x20 @.4 +8 p1"),
            });

            // 4 â”€ Silent Depths â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            list.Add(new MissionDef
            {
                name = "Silent Depths", hpScale = 1.15f, region = "Moonwater Trench", credits = 380, weather = Weather.Night, flagship = true,
                briefing = "Sonar contacts beneath the trench. Submarines are slipping toward Moonwater Station along the deep channel.",
                intro = "Submarines are invisible to most towers. Torpedo Bays see them; Sonar Buoys reveal them to everyone.",
                map = new MapDef
                {
                    name = "Moonwater Station", theme = Theme.Night,
                    islands = new[] { new Island(-9, 0.2f, 2.8f, 2.0f, 31), new Island(-2.6f, 6.4f, 4.4f, 1.6f, 32), new Island(-1.8f, -6.2f, 4.4f, 1.6f, 33), new Island(3.6f, 0.4f, 2.2f, 1.8f, 34), new Island(10.2f, 5.6f, 3.4f, 2.2f, 35), new Island(10.4f, -5.4f, 3.2f, 2.2f, 36), new Island(19.2f, 0, 2.4f, 7, 37) },
                    seaControl = new[]
                    {
                        new[] { V(-18, 4.6f), V(-12, 4.2f), V(-6, 3.2f), V(0, 3.2f), V(6.6f, 3.4f), V(8.4f, 1.2f), V(14.6f, 0.4f) },
                        new[] { V(-18, -4.0f), V(-12, -3.6f), V(-6, -3.0f), V(0, -2.6f), V(6.6f, -3.0f), V(8.4f, -1.0f), V(14.6f, 0.4f) },
                    },
                    sites = new[] { V(-13.2f, 6.4f), V(-12.6f, 1.6f), V(-12.6f, -1.4f), V(-8.0f, 5.6f), V(-8.4f, -5.6f), V(-5.4f, 1.2f), V(-5.4f, -1.2f), V(-1.6f, 1.4f), V(-1.6f, -1.0f), V(2.0f, 5.6f), V(2.4f, -5.2f), V(3.6f, 0.6f), V(6.6f, 5.6f), V(6.6f, -5.2f), V(7.0f, 0.2f), V(11.4f, 2.8f), V(11.4f, -2.2f) },
                    harbor = V(14.6f, 0.4f), flagshipStart = V(12.5f, 0.2f),
                },
                waves = Waves(
                    "raider x8 @1.2 p0; raider x8 @1.2 p1",
                    "sub x4 @2.5 p1",
                    "frigate x3 @3 p0; sub x4 @2.4 p1 +2",
                    "hunter x6 @1.4 p0",
                    "swarm x14 @.5 p1; sub x5 @2 p0 +3",
                    "hover x8 @1 p0; hunter x8 @1.1 p1 +2",
                    "frigate x5 @2.2 p1; sub x6 @1.8 p0 +2",
                    "sub x10 @1.3; drone x8 @.8 +4",
                    "hunter x12 @.8 p0; frigate x6 @2 p1",
                    "sub x10 @1.2 p1; hover x12 @.7 p0 +3",
                    "frigate x8 @1.6 p0; hunter x14 @.7 p1 +2; gunship x4 @2 +8",
                    "sub x14 @1 p0; hunter x14 @.8 p1 +2; frigate x8 @1.5 +6"),
            });

            // 5 â”€ Twin Channels â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            list.Add(new MissionDef
            {
                name = "Twin Channels", hpScale = 1.0f, region = "Ember Sound", credits = 420, weather = Weather.Sunset, flagship = true,
                briefing = "Two channels converge on Ember Sound. Enemy repair tenders keep their fleets afloat. Sink the tenders first.",
                intro = "Repair Tenders heal nearby ships. The Tesla Spire chains lightning through tightly packed fleets.",
                map = new MapDef
                {
                    name = "Ember Sound", theme = Theme.Sunset,
                    islands = new[] { new Island(-9.6f, 0, 4.0f, 2.4f, 41), new Island(-3, 6.4f, 4.8f, 1.8f, 42), new Island(-3, -6.4f, 4.8f, 1.8f, 43), new Island(1.6f, 0, 2.4f, 2.0f, 44), new Island(9.6f, 5.8f, 3.6f, 2.0f, 45), new Island(9.6f, -5.8f, 3.6f, 2.0f, 46), new Island(19.2f, 0, 2.4f, 7.4f, 47) },
                    seaControl = new[]
                    {
                        new[] { V(-14, 10), V(-13.4f, 4.6f), V(-6.4f, 3.6f), V(-1, 3.6f), V(4.8f, 3.0f), V(6.0f, 0.2f), V(14.8f, 0) },
                        new[] { V(-14, -10), V(-13.4f, -4.6f), V(-6.4f, -3.6f), V(-1, -3.6f), V(4.8f, -3.0f), V(6.0f, -0.2f), V(14.8f, 0) },
                    },
                    airControl = new[] { new[] { V(-18, 0), V(-6, 1.8f), V(4, 0.6f), V(14.8f, 0) } },
                    sites = new[] { V(-11.2f, 6.2f), V(-11.2f, -6.2f), V(-10.8f, 2.6f), V(-10.8f, -2.6f), V(-6.2f, 1.0f), V(-4.4f, 4.6f), V(-4.4f, -4.6f), V(-1.4f, 1.2f), V(-1.4f, -1.4f), V(2.6f, 5.0f), V(2.6f, -5.0f), V(4.0f, 0.4f), V(8.2f, 2.4f), V(8.2f, -2.4f), V(11.6f, 2.8f), V(11.6f, -2.8f) },
                    harbor = V(14.8f, 0), flagshipStart = V(12.4f, 0),
                },
                waves = Waves(
                    "raider x8 @1.1 p0; raider x8 @1.1 p1",
                    "frigate x3 @2.5 p0; tender x1 @1 +3 p0",
                    "swarm x16 @.45 p1; drone x8 @.8 +3",
                    "frigate x4 @2.2 p1; tender x2 @3 +2 p1",
                    "hover x10 @.8 p0; hover x10 @.8 p1 +2",
                    "gunship x6 @1.6; sub x6 @1.6 p0 +2",
                    "frigate x6 @1.8 p0; tender x2 @3 +3 p0; frigate x6 @1.8 p1 +5",
                    "destroyer x2 @6 p1; swarm x20 @.35 p0 +2",
                    "hunter x10 @.9 p0; gunship x8 @1.3 +3",
                    "destroyer x3 @5 p0; tender x3 @4 +2 p0; hover x12 @.7 p1 +2",
                    "frigate x10 @1.3 p1; tender x3 @3 +3 p1; drone x20 @.4 +5",
                    "destroyer x4 @4 p0; destroyer x4 @4 p1 +2; tender x4 @3.5 +4; gunship x10 @1 +8"),
            });

            // 6 â”€ Iron Tide â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            list.Add(new MissionDef
            {
                name = "Iron Tide", hpScale = .85f, region = "Frostbite Shelf", credits = 460, weather = Weather.Snow, flagship = true,
                briefing = "Through the ice floes comes the Iron Tide's main battle line, led by the Leviathan Dreadnought itself.",
                intro = "Destroyers carry thick armor. Explosives and lightning work best. A boss approaches in the final wave.",
                map = new MapDef
                {
                    name = "Frostbite Shelf", theme = Theme.Arctic,
                    islands = new[] { new Island(-12, -4.6f, 3.6f, 3.2f, 51), new Island(-6.4f, 4.2f, 3.4f, 2.6f, 52), new Island(-1.2f, -3.6f, 3.4f, 2.2f, 53), new Island(4.2f, 5.2f, 3.6f, 2.2f, 54), new Island(9.0f, -2.8f, 2.6f, 2.4f, 55), new Island(19.2f, 0, 2.4f, 7.6f, 56), new Island(-14.5f, 7, 2.6f, 1.8f, 57) },
                    seaControl = new[] { new[] { V(-18, 1.6f), V(-12.6f, 1.6f), V(-9.4f, -0.6f), V(-6.0f, -0.4f), V(-3.0f, 1.0f), V(1.4f, 0.4f), V(3.8f, -2.4f), V(5.8f, -6.4f), V(9.6f, -7.4f), V(13, -5), V(12.6f, -0.4f), V(9.4f, 2.6f), V(11.6f, 4.0f), V(14.8f, 2.6f) } },
                    airControl = new[] { new[] { V(-18, -8), V(-6, -6), V(2, -7.6f), V(8, -1.4f), V(14.8f, 2.6f) } },
                    sites = new[] { V(-14.6f, 4.0f), V(-11.4f, 3.8f), V(-10.6f, -1.6f), V(-7.8f, 1.2f), V(-5.0f, -2.4f), V(-3.2f, 3.2f), V(-0.6f, 2.4f), V(1.8f, -1.6f), V(2.6f, -5.4f), V(6.2f, -1.2f), V(7.4f, -4.8f), V(11.6f, -2.0f), V(7.2f, 2.0f), V(10.4f, 5.6f), V(13.6f, -7.2f), V(14.2f, 5.6f) },
                    harbor = V(14.8f, 2.6f), flagshipStart = V(12.6f, 1.6f),
                },
                waves = Waves(
                    "frigate x4 @2.4",
                    "destroyer x1 @1; raider x10 @.9 +2",
                    "hover x10 @.8; drone x10 @.7 +3",
                    "destroyer x2 @5; tender x1 @1 +4",
                    "sub x6 @1.6; frigate x6 @2 +3",
                    "gunship x8 @1.3; swarm x20 @.35 +3",
                    "destroyer x3 @4; tender x2 @4 +3",
                    "hunter x10 @.9; hover x12 @.7 +3",
                    "destroyer x4 @3.5; bomber x2 @5 +4",
                    "frigate x12 @1.2; tender x3 @3 +4; gunship x8 @1.2 +6",
                    "destroyer x5 @3; sub x10 @1.2 +3",
                    "bomber x4 @3.5; destroyer x4 @3.5 +3; tender x3 @3 +5",
                    "leviathan x1 @1; destroyer x4 @5 +6; tender x4 @5 +8; hover x16 @.7 +12"),
            });

            // 7 â”€ Skyfall â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            list.Add(new MissionDef
            {
                name = "Skyfall", hpScale = 1.3f, region = "Mistveil Atoll", credits = 500, weather = Weather.Fog, flagship = true,
                briefing = "Fog blankets the atoll and the sky fills with engines. The Sky Carrier is coming. Fog reduces tower range by 15%.",
                intro = "Heavy Bombers knock out the defenses they fly over. The Sky Carrier launches drones until it falls.",
                map = new MapDef
                {
                    name = "Mistveil Atoll", theme = Theme.Storm,
                    islands = new[] { new Island(0, 0.6f, 3.6f, 2.4f, 61), new Island(-10, 6.2f, 3.4f, 1.6f, 62), new Island(-10.4f, -6.4f, 3.4f, 1.6f, 63), new Island(8.4f, 6.6f, 3.2f, 1.4f, 64), new Island(8.4f, -6.4f, 3.2f, 1.6f, 65), new Island(19.2f, 0, 2.4f, 7.2f, 66) },
                    seaControl = new[] { new[] { V(-18, 0.6f), V(-12.6f, 0.6f), V(-7.6f, -3.4f), V(-1, -4.2f), V(4.6f, -3.2f), V(6.4f, 0.4f), V(9.6f, 2.8f), V(12.6f, 1.2f), V(14.8f, 0.4f) } },
                    airControl = new[] { new[] { V(-18, 8), V(-4, 3), V(6, 1.2f), V(14.8f, 0.4f) }, new[] { V(-18, -8), V(-4, -3), V(6, -0.4f), V(14.8f, 0.4f) }, new[] { V(-18, 0), V(-2, 0.6f), V(14.8f, 0.4f) } },
                    sites = new[] { V(-13.4f, 2.8f), V(-13.0f, -2.0f), V(-9.0f, 0.6f), V(-6.0f, -1.0f), V(-8.4f, -6.0f), V(-3.6f, -1.8f), V(-1.0f, -6.4f), V(2.4f, -1.4f), V(3.2f, -6.2f), V(8.4f, -1.6f), V(5.0f, 2.6f), V(8.6f, 4.6f), V(11.4f, -0.4f), V(12.6f, 3.8f), V(-4.0f, 3.6f), V(0.4f, 4.6f) },
                    harbor = V(14.8f, 0.4f), flagshipStart = V(11.6f, 0.4f),
                },
                waves = Waves(
                    "drone x12 @.7 p0; drone x12 @.7 p1",
                    "gunship x6 @1.6 p2; raider x10 @.9 +2",
                    "bomber x2 @4 p0; frigate x4 @2.2 +2",
                    "drone x20 @.4 p1; hover x10 @.8 +3",
                    "gunship x10 @1.1; sub x6 @1.6 +3",
                    "bomber x4 @3 p2; destroyer x2 @5 +3",
                    "drone x30 @.3; gunship x8 @1.2 +4 p0",
                    "bomber x5 @2.6 p1; tender x2 @3 +2; frigate x8 @1.5 +3",
                    "gunship x14 @.9 p2; hunter x10 @.9 +3",
                    "bomber x6 @2.4; drone x24 @.35 +2 p1; destroyer x3 @4 +4",
                    "gunship x16 @.8; bomber x6 @2.2 +6 p0",
                    "destroyer x5 @3; bomber x8 @2 +3; drone x30 @.3 +5",
                    "carrier x1 @1 p2; bomber x6 @3 +8 p0; gunship x14 @1 +10 p1; destroyer x4 @4 +4"),
            });

            // 8 â”€ Tidebreak â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            list.Add(new MissionDef
            {
                name = "Tidebreak", hpScale = 1.45f, region = "Cinder Crown", credits = 650, weather = Weather.Ash, flagship = true,
                briefing = "The Iron Tide throws everything at the volcanic capital of Cinder Crown. Break their final assault and end the war.",
                intro = "This is the final battle. Expect the Abyssal Titan, plus every warship the Iron Tide has left.",
                map = new MapDef
                {
                    name = "Cinder Crown", theme = Theme.Volcanic,
                    islands = new[] { new Island(-2.4f, 0, 3.6f, 3.0f, 71), new Island(-11.6f, 6.6f, 3.6f, 1.6f, 72), new Island(-11.6f, -6.6f, 3.6f, 1.6f, 73), new Island(6.6f, 5.4f, 2.8f, 2.0f, 74), new Island(6.6f, -5.4f, 2.8f, 2.0f, 75), new Island(19.2f, 0, 2.4f, 7.6f, 76), new Island(-15.4f, 0, 1.6f, 1.6f, 77) },
                    seaControl = new[]
                    {
                        new[] { V(-18, 4.2f), V(-12, 3.8f), V(-6.4f, 4.6f), V(0, 5.0f), V(3.2f, 2.8f), V(8.6f, 1.4f), V(14.6f, 0) },
                        new[] { V(-18, -4.2f), V(-12, -3.8f), V(-6.4f, -4.6f), V(0, -5.0f), V(3.2f, -2.8f), V(8.6f, -1.4f), V(14.6f, 0) },
                        new[] { V(-1, 10), V(2.2f, 7.4f), V(1.6f, 4.6f), V(3.4f, 0.0f), V(8.6f, 0.0f), V(14.6f, 0) },
                    },
                    airControl = new[] { new[] { V(-18, 8), V(-2, 4), V(14.6f, 0) }, new[] { V(-18, -8), V(-2, -4), V(14.6f, 0) }, new[] { V(-18, 0), V(-2, 0), V(14.6f, 0) } },
                    sites = new[] { V(-14.6f, 2.4f), V(-14.6f, -2.4f), V(-10.4f, 1.4f), V(-10.4f, -1.4f), V(-8.6f, 6.4f), V(-8.6f, -6.4f), V(-4.6f, 2.4f), V(-4.6f, -2.4f), V(-3.2f, 7.0f), V(-3.2f, -7.0f), V(0.4f, 2.0f), V(0.4f, -2.0f), V(6.0f, 3.6f), V(6.0f, -3.6f), V(4.4f, 7.4f), V(9.0f, 3.8f), V(9.0f, -3.8f), V(11.8f, 2.4f), V(11.8f, -2.4f) },
                    harbor = V(14.6f, 0), flagshipStart = V(12, 0),
                },
                waves = Waves(
                    "frigate x4 @2.4 p0; raider x8 @1 p1",
                    "sub x5 @1.8 p2; drone x12 @.6 +3",
                    "destroyer x3 @4 p0; tender x2 @4 +3 p0; hover x14 @.6 p1",
                    "gunship x10 @1.1; hunter x12 @.8 p1 +2",
                    "bomber x4 @3; destroyer x3 @4 p1 +2",
                    "leviathan x1 @1 p0; swarm x30 @.3 p1 +4",
                    "sub x12 @1 p2; frigate x10 @1.3 p0 +2; gunship x10 @1 +5",
                    "destroyer x6 @2.8 p1; tender x4 @3 p1 +3; drone x30 @.3 +5",
                    "bomber x8 @2.2; hover x20 @.5 p0 +3; hunter x14 @.7 p2 +3",
                    "carrier x1 @1; destroyer x6 @3 p0 +5",
                    "destroyer x8 @2.4 p0; destroyer x8 @2.4 p1 +1; tender x6 @3 p2 +4",
                    "sub x16 @.8 p2; gunship x16 @.8 +2; bomber x8 @2 +6",
                    "frigate x16 @1 p0; frigate x16 @1 p1; tender x6 @2.5 p2 +3; drone x40 @.25 +6",
                    "titan x1 @1 p2; destroyer x8 @3 p0 +6; destroyer x8 @3 p1 +8; bomber x8 @2.4 +12",
                    "leviathan x1 @1 p0; carrier x1 @1 +10; titan x1 @1 p2 +20; hover x30 @.4 p1 +4"),
            });

            for (int i = 0; i < list.Count; i++) list[i].index = i;
            return list.ToArray();
        }

        /// <summary>Procedural Endless Survival wave. Budget grows geometrically; bosses every 10 waves.</summary>
        public static WaveDef EndlessWave(int wave, MapDef map, int seed)
        {
            var rng = new System.Random(seed * 7919 + wave * 104729);
            float budget = 70 + wave * 42 * MathF.Pow(1.075f, wave);
            var wd = new WaveDef { bonus = 30 + wave * 5 };
            int seaPaths = map.Sea.Length, airPaths = Math.Max(1, map.Air.Length);
            var pool = new List<EnemyKind> { EnemyKind.Raider, EnemyKind.Swarm };
            if (wave >= 3) pool.Add(EnemyKind.Frigate);
            if (wave >= 4) pool.Add(EnemyKind.Drone);
            if (wave >= 5) pool.Add(EnemyKind.Hovercraft);
            if (wave >= 6) { pool.Add(EnemyKind.Sub); pool.Add(EnemyKind.Gunship); }
            if (wave >= 8) { pool.Add(EnemyKind.Tender); pool.Add(EnemyKind.HunterSub); }
            if (wave >= 9) pool.Add(EnemyKind.Destroyer);
            if (wave >= 12) pool.Add(EnemyKind.Bomber);
            float delay = 0;
            if (wave % 10 == 0)
            {
                var bosses = new[] { EnemyKind.Leviathan, EnemyKind.SkyCarrier, EnemyKind.Titan };
                var b = bosses[(wave / 10 - 1) % 3];
                wd.groups.Add(new WaveGroup { enemy = b, count = 1 + wave / 40, interval = 8, path = rng.Next(b == EnemyKind.SkyCarrier ? airPaths : seaPaths) });
                budget *= .45f; delay = 4;
            }
            int groups = 2 + Math.Min(3, wave / 6);
            for (int g = 0; g < groups && budget > 0; g++)
            {
                var kind = pool[rng.Next(pool.Count)];
                var def = Db.Enemy(kind);
                float unit = def.health * (1 + def.armor) / 12f;
                int count = Math.Max(2, Math.Min(36, (int)(budget / groups / unit)));
                float interval = Math.Max(.28f, 2.2f / MathF.Sqrt(count) * (def.speed > 1.5f ? .6f : 1.2f));
                bool air = def.domain == Domain.Air;
                wd.groups.Add(new WaveGroup { enemy = kind, count = count, interval = interval, delay = delay, path = rng.Next(air ? airPaths : seaPaths) });
                delay += 2 + rng.Next(4);
            }
            return wd;
        }

        public static float EndlessHealthScale(int wave) => 1 + wave * 0.075f + MathF.Pow(Math.Max(0, wave - 20), 1.5f) * 0.02f;
    }
}

