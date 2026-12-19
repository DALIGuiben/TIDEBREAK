using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tidebreak
{
    [Flags] public enum Domain { None = 0, Surface = 1, Air = 2, Submerged = 4, All = 7 }
    public enum DamageKind { Kinetic, Explosive, Energy, Fire }
    public enum Priority { First, Last, Strongest, Closest }
    public enum TowerKind { Cannon, Gatling, Flak, Torpedo, Sonar, Missile, Tesla, Mortar }
    public enum EnemyKind { Raider, Swarm, Frigate, Hovercraft, Destroyer, Tender, Drone, Gunship, Bomber, Sub, HunterSub, Leviathan, SkyCarrier, Titan }
    public enum ProjectileKind { Shell, Tracer, Flak, Torpedo, Missile, Mortar, Bomb, DeckGun }
    public enum AbilityKind { Airstrike, TidalSurge, Overdrive }
    public enum Weather { Clear, Sunset, Rain, Fog, Storm, Night, Snow, Ash }
    public enum Theme { Tropical, Sunset, Storm, Arctic, Volcanic, Night }

    public sealed class TowerLevel
    {
        public int cost;          // cost to reach this level (build cost for level 0)
        public float damage, interval, range, splash, special;
        public TowerLevel(int cost, float damage, float interval, float range, float splash = 0, float special = 0)
        { this.cost = cost; this.damage = damage; this.interval = interval; this.range = range; this.splash = splash; this.special = special; }
    }

    public sealed class TowerDef
    {
        public TowerKind kind;
        public string name, role, description, eliteName, eliteDescription;
        public Domain targets;
        public DamageKind damageKind;
        public ProjectileKind projectile;
        public bool detects;
        public float minRange, projectileSpeed;
        public int unlockMission;
        public TowerLevel[] levels;
        public int MaxLevel => levels.Length - 1;
    }

    public sealed class EnemyDef
    {
        public EnemyKind kind;
        public string key, name, description;
        public Domain domain;
        public float health, speed, armor, size;
        public int reward, leak;
        public bool boss;
    }

    public sealed class AbilityDef
    {
        public AbilityKind kind;
        public string name, description;
        public float cooldown;
        public bool targeted;
        public int unlockMission;
    }

    public sealed class WaveGroup
    {
        public EnemyKind enemy;
        public int count, path;
        public float interval, delay;
    }

    public sealed class WaveDef
    {
        public readonly List<WaveGroup> groups = new List<WaveGroup>();
        public int bonus;
        public float Duration
        {
            get { float d = 0; foreach (var g in groups) d = Math.Max(d, g.delay + g.interval * (g.count - 1)); return d; }
        }
        public int Count { get { int c = 0; foreach (var g in groups) c += g.count; return c; } }
        public bool HasBoss { get { foreach (var g in groups) if (Db.Enemy(g.enemy).boss) return true; return false; } }
    }

    public static class Db
    {
        public static readonly TowerDef[] Towers =
        {
            new TowerDef { kind = TowerKind.Cannon, name = "Coastal Cannon", role = "Heavy surface artillery",
                description = "Explosive shells with a small blast radius. Reliable against armored hulls.",
                eliteName = "Dreadnought Battery", eliteDescription = "Twin barrels fire two shells per volley with a wider blast.",
                targets = Domain.Surface, damageKind = DamageKind.Explosive, projectile = ProjectileKind.Shell, projectileSpeed = 11, unlockMission = 0,
                levels = new[] { new TowerLevel(100, 34, 1.4f, 3.6f, .7f), new TowerLevel(90, 56, 1.3f, 3.9f, .75f), new TowerLevel(150, 86, 1.2f, 4.2f, .8f), new TowerLevel(260, 112, 1.1f, 4.6f, 1.15f) } },
            new TowerDef { kind = TowerKind.Gatling, name = "Gatling Nest", role = "Rapid fire, surface and air",
                description = "A torrent of tracer rounds. Hits boats and aircraft, but armor shrugs it off.",
                eliteName = "Hailstorm", eliteDescription = "Shredder rounds halve the armor of anything they hit.",
                targets = Domain.Surface | Domain.Air, damageKind = DamageKind.Kinetic, projectile = ProjectileKind.Tracer, projectileSpeed = 30, unlockMission = 0,
                levels = new[] { new TowerLevel(85, 9, .25f, 3.0f), new TowerLevel(80, 14, .22f, 3.3f), new TowerLevel(130, 21, .2f, 3.6f), new TowerLevel(230, 30, .16f, 3.9f) } },
            new TowerDef { kind = TowerKind.Flak, name = "Flak Battery", role = "Anti-air bursts",
                description = "Proximity shells burst among aircraft, damaging everything in the cloud. Air only.",
                eliteName = "Thunderhead", eliteDescription = "Concussive bursts briefly stun aircraft.",
                targets = Domain.Air, damageKind = DamageKind.Explosive, projectile = ProjectileKind.Flak, projectileSpeed = 16, unlockMission = 2,
                levels = new[] { new TowerLevel(110, 30, 1.0f, 4.2f, .9f), new TowerLevel(100, 48, .95f, 4.6f, .95f), new TowerLevel(160, 72, .9f, 5.0f, 1.0f), new TowerLevel(270, 105, .8f, 5.6f, 1.2f, .6f) } },
            new TowerDef { kind = TowerKind.Torpedo, name = "Torpedo Bay", role = "Hunts ships and submarines",
                description = "Slow, devastating torpedoes. Carries its own sonar: the only tower that sees hidden submarines.",
                eliteName = "Twin Fish", eliteDescription = "Launches two torpedoes per salvo.",
                targets = Domain.Surface | Domain.Submerged, damageKind = DamageKind.Explosive, projectile = ProjectileKind.Torpedo, projectileSpeed = 5.5f, detects = true, unlockMission = 3,
                levels = new[] { new TowerLevel(130, 90, 2.2f, 4.4f), new TowerLevel(110, 140, 2.0f, 4.8f), new TowerLevel(180, 210, 1.8f, 5.2f), new TowerLevel(300, 280, 1.6f, 5.6f) } },
            new TowerDef { kind = TowerKind.Sonar, name = "Sonar Buoy", role = "Detects, slows and marks",
                description = "Reveals submarines so every tower can fire on them. Slows ships and marks them to take extra damage.",
                eliteName = "Deep Pulse", eliteDescription = "Emits a damaging shockwave through the water every few seconds.",
                targets = Domain.Surface | Domain.Submerged, damageKind = DamageKind.Energy, projectile = ProjectileKind.Shell, detects = true, unlockMission = 3,
                // damage = slow fraction, special = vulnerability bonus
                levels = new[] { new TowerLevel(90, .2f, 0, 3.0f, 0, .10f), new TowerLevel(70, .27f, 0, 3.4f, 0, .15f), new TowerLevel(120, .34f, 0, 3.8f, 0, .2f), new TowerLevel(220, .4f, 2.5f, 4.3f, 0, .25f) } },
            new TowerDef { kind = TowerKind.Missile, name = "Missile Silo", role = "Long range homing strikes",
                description = "Vertical-launch missiles that track surface ships and aircraft across the whole map.",
                eliteName = "Swarm Pod", eliteDescription = "Each launch fires three missiles at separate targets.",
                targets = Domain.Surface | Domain.Air, damageKind = DamageKind.Explosive, projectile = ProjectileKind.Missile, projectileSpeed = 7, unlockMission = 2,
                levels = new[] { new TowerLevel(190, 110, 2.6f, 6.0f, .6f), new TowerLevel(160, 170, 2.4f, 6.6f, .65f), new TowerLevel(250, 260, 2.2f, 7.2f, .7f), new TowerLevel(400, 300, 2.0f, 8.0f, .75f) } },
            new TowerDef { kind = TowerKind.Tesla, name = "Tesla Spire", role = "Chain lightning, ignores armor",
                description = "Lightning arcs between nearby targets, ignoring armor. Strikes ships and aircraft.",
                eliteName = "Storm Core", eliteDescription = "Longer chains that stun everything they touch.",
                targets = Domain.Surface | Domain.Air, damageKind = DamageKind.Energy, projectile = ProjectileKind.Shell, unlockMission = 4,
                // special = chain count
                levels = new[] { new TowerLevel(170, 40, 1.3f, 3.2f, 0, 3), new TowerLevel(150, 60, 1.2f, 3.5f, 0, 4), new TowerLevel(230, 90, 1.1f, 3.8f, 0, 5), new TowerLevel(360, 130, .9f, 4.2f, 0, 7) } },
            new TowerDef { kind = TowerKind.Mortar, name = "Mortar Fort", role = "Huge range, wide blast",
                description = "Lobs heavy rounds across the map. Big blast radius, but cannot hit targets that are too close.",
                eliteName = "Inferno Shells", eliteDescription = "Shells leave burning fuel that scorches ships passing through.",
                targets = Domain.Surface, damageKind = DamageKind.Explosive, projectile = ProjectileKind.Mortar, projectileSpeed = 6, minRange = 1.8f, unlockMission = 1,
                levels = new[] { new TowerLevel(150, 70, 3.0f, 7.0f, 1.3f), new TowerLevel(130, 110, 2.8f, 7.6f, 1.35f), new TowerLevel(200, 170, 2.6f, 8.2f, 1.4f), new TowerLevel(330, 240, 2.3f, 9.0f, 1.6f, 28) } },
        };

        public static readonly EnemyDef[] Enemies =
        {
            E(EnemyKind.Raider, "raider", "Raider Skiff", "Fast attack boat. The backbone of the Iron Tide.", Domain.Surface, 70, 1.25f, 0, 10, 1, .9f),
            E(EnemyKind.Swarm, "swarm", "Swarm Dart", "Tiny jet boats that come in packs. Weak but very fast.", Domain.Surface, 34, 1.95f, 0, 5, 1, .6f),
            E(EnemyKind.Frigate, "frigate", "Armored Frigate", "Plated warship. Kinetic rounds glance off its armor.", Domain.Surface, 280, .8f, .4f, 25, 2, 1.35f),
            E(EnemyKind.Hovercraft, "hover", "Assault Hovercraft", "Skims the water at high speed. Hard to pin down.", Domain.Surface, 130, 2.2f, .1f, 14, 1, 1.1f),
            E(EnemyKind.Destroyer, "destroyer", "Iron Destroyer", "Heavily armored capital ship. Bring explosives or lightning.", Domain.Surface, 720, .7f, .5f, 55, 3, 1.8f),
            E(EnemyKind.Tender, "tender", "Repair Tender", "Support ship that repairs nearby vessels. Sink it first.", Domain.Surface, 320, .85f, .2f, 30, 2, 1.35f),
            E(EnemyKind.Drone, "drone", "Strike Drone", "Swift quadcopter drone. Flies over islands.", Domain.Air, 46, 2.0f, 0, 6, 1, .7f),
            E(EnemyKind.Gunship, "gunship", "Rotor Gunship", "Armored helicopter. Only anti-air weapons can reach it.", Domain.Air, 190, 1.3f, .15f, 20, 1, 1.2f),
            E(EnemyKind.Bomber, "bomber", "Heavy Bomber", "Drops bombs that knock out the defenses it flies over.", Domain.Air, 540, .9f, .25f, 45, 2, 1.7f),
            E(EnemyKind.Sub, "sub", "Attack Submarine", "Travels submerged. Invisible without sonar or a Torpedo Bay.", Domain.Submerged, 230, 1.0f, .2f, 24, 2, 1.25f),
            E(EnemyKind.HunterSub, "hunter", "Hunter Submarine", "Fast, quiet submarine.", Domain.Submerged, 150, 1.6f, .1f, 18, 1, 1.0f),
            Boss(EnemyKind.Leviathan, "leviathan", "Leviathan Dreadnought", "A floating fortress. Launches swarm darts when damaged.", Domain.Surface, 7000, .42f, .5f, 400, 3.2f),
            Boss(EnemyKind.SkyCarrier, "carrier", "Sky Carrier", "An airborne carrier that keeps launching strike drones.", Domain.Air, 5200, .5f, .25f, 400, 3.0f),
            Boss(EnemyKind.Titan, "titan", "Abyssal Titan", "A colossal submarine that surfaces to strike, then dives again.", Domain.Submerged, 8200, .45f, .35f, 450, 3.4f),
        };

        public static readonly AbilityDef[] Abilities =
        {
            new AbilityDef { kind = AbilityKind.Airstrike, name = "Airstrike", description = "Tap the sea to call a bombing run on that area.", cooldown = 35, targeted = true, unlockMission = 0 },
            new AbilityDef { kind = AbilityKind.TidalSurge, name = "Tidal Surge", description = "A wall of water stuns and pushes back every ship.", cooldown = 55, unlockMission = 2 },
            new AbilityDef { kind = AbilityKind.Overdrive, name = "Overdrive", description = "All defenses fire twice as fast for 8 seconds.", cooldown = 60, unlockMission = 4 },
        };

        public const float FlagshipRange = 3.4f, FlagshipInterval = .45f, FlagshipDamage = 16, FlagshipSpeed = 2.6f;
        public static readonly int[] FlagshipXp = { 0, 10, 28, 55, 95 };

        static EnemyDef E(EnemyKind k, string key, string name, string d, Domain dom, float hp, float speed, float armor, int reward, int leak, float size)
            => new EnemyDef { kind = k, key = key, name = name, description = d, domain = dom, health = hp, speed = speed, armor = armor, reward = reward, leak = leak, size = size };
        static EnemyDef Boss(EnemyKind k, string key, string name, string d, Domain dom, float hp, float speed, float armor, int reward, float size)
        { var e = E(k, key, name, d, dom, hp, speed, armor, reward, 10, size); e.boss = true; return e; }

        public static TowerDef Tower(TowerKind k) => Towers[(int)k];
        public static EnemyDef Enemy(EnemyKind k) => Enemies[(int)k];
        public static AbilityDef Ability(AbilityKind k) => Abilities[(int)k];

        public static bool TryEnemy(string key, out EnemyKind kind)
        {
            foreach (var e in Enemies) if (e.key == key) { kind = e.kind; return true; }
            kind = EnemyKind.Raider; return false;
        }

        /// <summary>
        /// Parses a wave script. Groups are separated by ';'. Each group reads
        /// "enemy xCount @interval [+delay] [pPath]", e.g. "raider x8 @1.2; swarm x6 @.5 +6 p1".
        /// </summary>
        public static WaveDef ParseWave(string script, int bonus)
        {
            var wave = new WaveDef { bonus = bonus };
            foreach (var raw in script.Split(';'))
            {
                var parts = raw.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                if (!TryEnemy(parts[0], out var kind)) throw new FormatException("Unknown enemy '" + parts[0] + "' in wave: " + script);
                var g = new WaveGroup { enemy = kind, count = 1, interval = 1, delay = 0, path = -1 };
                for (int i = 1; i < parts.Length; i++)
                {
                    string p = parts[i]; string v = p.Substring(1);
                    switch (p[0])
                    {
                        case 'x': g.count = int.Parse(v, CultureInfo.InvariantCulture); break;
                        case '@': g.interval = float.Parse(v, CultureInfo.InvariantCulture); break;
                        case '+': g.delay = float.Parse(v, CultureInfo.InvariantCulture); break;
                        case 'p': g.path = int.Parse(v, CultureInfo.InvariantCulture); break;
                        default: throw new FormatException("Bad token '" + p + "' in wave: " + script);
                    }
                }
                if (g.count <= 0 || g.interval <= 0 || g.delay < 0) throw new FormatException("Invalid group in wave: " + script);
                wave.groups.Add(g);
            }
            if (wave.groups.Count == 0) throw new FormatException("Empty wave");
            return wave;
        }

        public static int Stars(int lives, int maxLives)
        {
            if (lives <= 0) return 0;
            // Use integer percentages so boundary lives (17 of 20) never fall
            // below a threshold because of floating-point rounding.
            if ((long)lives * 100 >= (long)maxLives * 85) return 3;
            if ((long)lives * 100 >= (long)maxLives * 50) return 2;
            return 1;
        }

        public static int Refund(int invested) => (int)Math.Floor(invested * 0.7 + 0.0001);
    }
}
