using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    public enum BattleState { Preparing, Running, Won, Lost }

    public enum EventType
    {
        Fire, FlagshipFire, Impact, Hit, Kill, Leak, Lightning, WaveStart, Victory, Defeat, Spawn, BossSpawn,
        Heal, Surge, Airstrike, Overdrive, TowerDisabled, TitanSurface, SonarPulse, Build, Upgrade, Sell, FlagshipLevel, Coins, BossPhase
    }

    public struct BattleEvent
    {
        public EventType type; public Vector2 a, b; public float value; public int id; public object obj;
    }

    public sealed class Enemy
    {
        public int id; public EnemyDef def; public Lane path;
        public float hp, maxHp, dist, lateral, speedMul = 1;
        public Vector2 pos, dir;
        public Domain domain;
        public float slow, slowTimer, stun, burnDps, burnTimer, mark, markTimer, revealTimer, shredTimer, abilityTimer, surfaceTimer, hitFlash;
        public int phase;
        public bool alive = true, leaked;
        public bool Hidden => domain == Domain.Submerged && revealTimer <= 0;
        public float Remaining => path.length - dist;
        public float Speed => stun > 0 ? 0 : def.speed * speedMul * (slowTimer > 0 ? 1 - slow : 1);
        public Vector2 Predict(float t)
        {
            Vector2 p = path.Sample(dist + Speed * t, out var d);
            return p + new Vector2(-d.y, d.x) * lateral;
        }
        internal void Place()
        {
            Vector2 p = path.Sample(dist, out var d);
            dir = d; pos = p + new Vector2(-d.y, d.x) * lateral;
        }
    }

    public sealed class Tower
    {
        public int site; public Vector2 pos; public TowerDef def; public int level, invested, kills;
        public Priority priority; public float cooldown, aim = 90, disabled, pulse, sinceShot = 9;
        public Enemy target;
        public TowerLevel Stats => def.levels[level];
        public bool Elite => level == def.MaxLevel;
        public int UpgradeCost => level < def.MaxLevel ? def.levels[level + 1].cost : 0;
    }

    public sealed class Projectile
    {
        public int id; public ProjectileKind kind; public Vector2 pos, origin, aimPoint, vel;
        public Enemy target; public float speed, time, duration, damage, splash, burn, stun, life;
        public DamageKind damageKind; public Domain hits; public Tower source; public bool alive = true, shred, flagship;
        public float Progress => duration > 0 ? Mathf.Clamp01(time / duration) : 0;
    }

    public sealed class Flagship
    {
        public Vector2 pos, heading = Vector2.right; public readonly List<Vector2> route = new List<Vector2>();
        public float cooldown, aim, sinceShot = 9; public int xp, level = 1; public Enemy target;
        public bool Moving => route.Count > 0;
        public float Damage => Db.FlagshipDamage * (1 + .2f * (level - 1));
    }

    sealed class Spawner { public WaveGroup group; public int spawned, wave; public float timer; }

    public sealed class Battle
    {
        public readonly MissionDef mission; public readonly MapDef map; public readonly Modifiers mods; public readonly bool endless;
        public readonly List<Enemy> enemies = new List<Enemy>();
        public readonly List<Projectile> projectiles = new List<Projectile>();
        public readonly Tower[] towers; public readonly Flagship flagship;
        public readonly List<BattleEvent> events = new List<BattleEvent>();
        public readonly float[] abilityCooldown = new float[Db.Abilities.Length];
        readonly List<Spawner> spawners = new List<Spawner>();
        readonly System.Random rng; readonly Nav nav;
        readonly List<Enemy> scratch = new List<Enemy>();
        int nextId = 1;

        public BattleState State { get; private set; }
        public int Credits { get; private set; }
        public int Lives { get; private set; }
        public int MaxLives { get; }
        public int WaveIndex { get; private set; }   // waves launched
        public int WavesCleared { get; private set; }
        public int Kills { get; private set; }
        public float Time { get; private set; }
        public float NextWaveTimer { get; private set; } = -1;
        public float OverdriveTimer { get; private set; }
        public int TotalWaves => endless ? int.MaxValue : mission.waves.Length;
        public float RangeMul => mission.weather == Weather.Fog ? .85f : 1f;
        public bool Over => State == BattleState.Won || State == BattleState.Lost;
        public bool CanCallWave => !Over && WaveIndex < TotalWaves && (WaveIndex == 0 || NextWaveTimer >= 0);
        public int EarlyBonus => WaveIndex == 0 || NextWaveTimer < 0 ? 0 : (int)(NextWaveTimer * 2.5f);
        public const float WaveGap = 20;

        public Battle(MissionDef mission, Modifiers mods, bool endless = false, int seed = 12345)
        {
            this.mission = mission; map = mission.map; this.mods = mods; this.endless = endless;
            rng = new System.Random(seed); nav = new Nav(map);
            towers = new Tower[map.sites.Length];
            Credits = mission.credits + mods.credits + (endless ? 200 : 0);
            MaxLives = Lives = mission.lives + mods.lives;
            if (mission.flagship || endless) flagship = new Flagship { pos = map.flagshipStart };
            State = BattleState.Preparing;
        }

        void Emit(EventType t, Vector2 a = default, Vector2 b = default, float value = 0, object obj = null, int id = 0)
            => events.Add(new BattleEvent { type = t, a = a, b = b, value = value, obj = obj, id = id });

        public WaveDef Wave(int index)
        {
            if (index < 0) return null;
            if (!endless) return index < mission.waves.Length ? mission.waves[index] : null;
            while (endlessWaves.Count <= index) endlessWaves.Add(Campaign.EndlessWave(endlessWaves.Count + 1, map, mission.index));
            return endlessWaves[index];
        }
        readonly List<WaveDef> endlessWaves = new List<WaveDef>();
        public WaveDef NextWave => Wave(WaveIndex);

        // ───────────────────────── Commands ─────────────────────────
        public bool Build(int site, TowerKind kind)
        {
            if (Over || site < 0 || site >= towers.Length || towers[site] != null) return false;
            var def = Db.Tower(kind); int cost = def.levels[0].cost;
            if (cost > Credits) return false;
            Credits -= cost;
            towers[site] = new Tower { site = site, pos = map.sites[site], def = def, invested = cost, cooldown = .3f, priority = kind == TowerKind.Mortar ? Priority.Strongest : Priority.First };
            Emit(EventType.Build, map.sites[site], obj: towers[site]);
            return true;
        }

        public bool Upgrade(int site)
        {
            var t = site >= 0 && site < towers.Length ? towers[site] : null;
            if (Over || t == null || t.level >= t.def.MaxLevel || t.UpgradeCost > Credits) return false;
            Credits -= t.UpgradeCost; t.invested += t.UpgradeCost; t.level++;
            Emit(EventType.Upgrade, t.pos, obj: t, value: t.level);
            return true;
        }

        public bool Sell(int site)
        {
            var t = site >= 0 && site < towers.Length ? towers[site] : null;
            if (Over || t == null) return false;
            int refund = Db.Refund(t.invested); Credits += refund; towers[site] = null;
            Emit(EventType.Sell, t.pos, value: refund, obj: t);
            return true;
        }

        public void CyclePriority(int site) { var t = towers[site]; if (t != null) t.priority = (Priority)(((int)t.priority + 1) % 4); }

        public bool CallWave()
        {
            if (!CanCallWave) return false;
            int bonus = EarlyBonus;
            if (bonus > 0) { Credits += bonus; Emit(EventType.Coins, value: bonus); }
            var wave = Wave(WaveIndex);
            foreach (var g in wave.groups) spawners.Add(new Spawner { group = g, timer = g.delay, wave = WaveIndex });
            Emit(EventType.WaveStart, id: WaveIndex, obj: wave);
            WaveIndex++; NextWaveTimer = -1; State = BattleState.Running;
            return true;
        }

        public bool AbilityReady(AbilityKind k) => !Over && abilityCooldown[(int)k] <= 0 && State == BattleState.Running;
        public float AbilityCooldownMax(AbilityKind k) => Db.Ability(k).cooldown * mods.cooldown;

        public bool UseAbility(AbilityKind k, Vector2 point)
        {
            if (!AbilityReady(k)) return false;
            abilityCooldown[(int)k] = AbilityCooldownMax(k);
            float scale = (1 + mission.index * .22f) * mods.damage * (endless ? 1 + WaveIndex * .05f : 1);
            switch (k)
            {
                case AbilityKind.Airstrike:
                    Emit(EventType.Airstrike, point);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 2.39996f, r = i == 0 ? 0 : 0.45f + 0.18f * i;
                        Vector2 hit = point + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        projectiles.Add(new Projectile { id = nextId++, kind = ProjectileKind.Bomb, origin = hit + new Vector2(-3, 4), pos = hit + new Vector2(-3, 4), aimPoint = hit, duration = 1.1f + i * .12f, damage = 85 * scale, splash = 1.1f, damageKind = DamageKind.Explosive, hits = Domain.Surface | Domain.Air });
                    }
                    break;
                case AbilityKind.TidalSurge:
                    Emit(EventType.Surge, point);
                    foreach (var e in enemies)
                    {
                        if (!e.alive || e.domain == Domain.Air) continue;
                        e.stun = Mathf.Max(e.stun, e.def.boss ? 1f : 2.5f);
                        if (!e.def.boss) e.dist = Mathf.Max(0, e.dist - 1.8f);
                        e.Place(); Damage(e, 45 * scale, DamageKind.Energy, null);
                    }
                    break;
                case AbilityKind.Overdrive:
                    OverdriveTimer = 8; Emit(EventType.Overdrive); break;
            }
            return true;
        }

        public bool MoveFlagship(Vector2 target)
        {
            if (flagship == null || Over) return false;
            if (!nav.FindPath(flagship.pos, target, flagship.route)) return false;
            return true;
        }

        public bool IsWater(Vector2 p) => nav.Walkable(p);

        // ───────────────────────── Simulation ─────────────────────────
        public void Tick(float dt)
        {
            if (dt <= 0 || Over) return;
            Time += dt;
            if (OverdriveTimer > 0) OverdriveTimer -= dt;
            if (State == BattleState.Running)
                for (int i = 0; i < abilityCooldown.Length; i++) if (abilityCooldown[i] > 0) abilityCooldown[i] -= dt;

            if (NextWaveTimer >= 0)
            {
                NextWaveTimer -= dt;
                if (NextWaveTimer <= 0) { NextWaveTimer = 0; CallWave(); }
            }
            TickSpawners(dt);
            TickEnemies(dt);
            TickSonar(dt);
            TickTowers(dt);
            TickFlagship(dt);
            TickProjectiles(dt);

            for (int i = enemies.Count - 1; i >= 0; i--) if (!enemies[i].alive) enemies.RemoveAt(i);
            for (int i = projectiles.Count - 1; i >= 0; i--) if (!projectiles[i].alive) projectiles.RemoveAt(i);

            if (Lives <= 0 && State != BattleState.Lost) { Lives = 0; State = BattleState.Lost; Emit(EventType.Defeat); return; }

            if (spawners.Count == 0 && WaveIndex > 0 && NextWaveTimer < 0 && WaveIndex < TotalWaves) NextWaveTimer = WaveGap;
            int clearedNow = WaveIndex - (spawners.Count > 0 || enemies.Count > 0 ? 1 : 0);
            if (clearedNow > WavesCleared) WavesCleared = clearedNow;
            if (!endless && WaveIndex >= TotalWaves && spawners.Count == 0 && enemies.Count == 0 && State == BattleState.Running)
            { State = BattleState.Won; WavesCleared = TotalWaves; Emit(EventType.Victory); }
        }

        void TickSpawners(float dt)
        {
            for (int i = spawners.Count - 1; i >= 0; i--)
            {
                var s = spawners[i]; s.timer -= dt;
                while (s.timer <= 0 && s.spawned < s.group.count)
                {
                    Spawn(s.group.enemy, s.group.path < 0 ? s.spawned : s.group.path, null, -s.timer, s.wave);
                    s.spawned++; s.timer += s.group.interval;
                }
                if (s.spawned >= s.group.count) spawners.RemoveAt(i);
            }
        }

        Enemy Spawn(EnemyKind kind, int pathIndex, Enemy parent, float head, int wave)
        {
            var def = Db.Enemy(kind);
            Lane[] paths = def.domain == Domain.Air ? map.Air : map.Sea;
            var e = new Enemy { id = nextId++, def = def, domain = def.domain, path = parent != null && parent.def.domain == def.domain ? parent.path : paths[((pathIndex % paths.Length) + paths.Length) % paths.Length] };
            float hpScale = endless ? Campaign.EndlessHealthScale(wave + 1) : mission.hpScale;
            e.maxHp = e.hp = def.health * hpScale;
            if (def.domain == Domain.Air && mission.weather == Weather.Storm) e.speedMul = 1.15f;
            e.lateral = def.boss ? 0 : (float)(rng.NextDouble() * 2 - 1) * (def.domain == Domain.Air ? .8f : .42f);
            e.dist = parent != null ? Mathf.Max(0, parent.dist - .3f - (float)rng.NextDouble()) : -0.4f + head * def.speed;
            e.abilityTimer = 2 + (float)rng.NextDouble() * 2;
            if (kind == EnemyKind.Titan) e.surfaceTimer = -9;
            e.Place(); enemies.Add(e);
            Emit(def.boss ? EventType.BossSpawn : EventType.Spawn, e.pos, obj: e);
            return e;
        }

        void TickEnemies(float dt)
        {
            int count = enemies.Count;
            for (int i = 0; i < count; i++)
            {
                var e = enemies[i]; if (!e.alive) continue;
                if (e.hitFlash > 0) e.hitFlash -= dt;
                if (e.stun > 0) e.stun -= dt;
                if (e.slowTimer > 0) e.slowTimer -= dt;
                if (e.markTimer > 0) e.markTimer -= dt;
                if (e.revealTimer > 0) e.revealTimer -= dt;
                if (e.shredTimer > 0) e.shredTimer -= dt;
                if (e.burnTimer > 0) { e.burnTimer -= dt; Damage(e, e.burnDps * dt, DamageKind.Fire, null, false); if (!e.alive) continue; }
                e.dist += e.Speed * dt; e.Place();
                Behaviors(e, dt);
                if (e.dist >= e.path.length && e.alive)
                {
                    e.alive = false; e.leaked = true; Lives -= e.def.leak;
                    Emit(EventType.Leak, e.pos, value: e.def.leak, obj: e);
                }
            }
        }

        void Behaviors(Enemy e, float dt)
        {
            switch (e.def.kind)
            {
                case EnemyKind.Tender:
                    e.abilityTimer -= dt;
                    if (e.abilityTimer <= 0)
                    {
                        e.abilityTimer = 1.2f; bool healed = false;
                        foreach (var o in enemies)
                            if (o.alive && o != e && !o.def.boss && o.hp < o.maxHp && (o.pos - e.pos).sqrMagnitude < 2.2f * 2.2f)
                            { o.hp = Mathf.Min(o.maxHp, o.hp + o.maxHp * .05f); healed = true; }
                        if (healed) Emit(EventType.Heal, e.pos, obj: e);
                    }
                    break;
                case EnemyKind.Bomber:
                    e.abilityTimer -= dt;
                    if (e.abilityTimer <= 0)
                    {
                        foreach (var t in towers)
                            if (t != null && t.disabled <= 0 && (t.pos - e.pos).sqrMagnitude < 1.3f * 1.3f)
                            { t.disabled = 3.5f; e.abilityTimer = 3.5f; Emit(EventType.TowerDisabled, t.pos, e.pos, obj: t); break; }
                    }
                    break;
                case EnemyKind.SkyCarrier:
                    e.abilityTimer -= dt;
                    if (e.abilityTimer <= 0 && e.dist > 1)
                    {
                        e.abilityTimer = 5;
                        for (int k = 0; k < 2; k++) Spawn(EnemyKind.Drone, 0, e, 0, WaveIndex - 1);
                    }
                    break;
                case EnemyKind.Leviathan:
                    if ((e.phase == 0 && e.hp < e.maxHp * .66f) || (e.phase == 1 && e.hp < e.maxHp * .33f))
                    {
                        e.phase++; Emit(EventType.BossPhase, e.pos, obj: e);
                        for (int k = 0; k < 5; k++) Spawn(EnemyKind.Swarm, 0, e, 0, WaveIndex - 1);
                    }
                    break;
                case EnemyKind.Titan:
                    e.surfaceTimer += dt;
                    if (e.domain == Domain.Submerged && e.surfaceTimer >= 0) { e.domain = Domain.Surface; e.surfaceTimer = -4.5f; Emit(EventType.TitanSurface, e.pos, value: 1, obj: e); }
                    else if (e.domain == Domain.Surface && e.surfaceTimer >= 0) { e.domain = Domain.Submerged; e.surfaceTimer = -8; Emit(EventType.TitanSurface, e.pos, value: 0, obj: e); }
                    break;
            }
        }

        void TickSonar(float dt)
        {
            foreach (var t in towers)
            {
                if (t == null) continue;
                if (t.disabled > 0) t.disabled -= dt;
                t.sinceShot += dt;
                if (t.def.kind != TowerKind.Sonar || t.disabled > 0) continue;
                var s = t.Stats; float range = s.range * RangeMul;
                foreach (var e in enemies)
                {
                    if (!e.alive || e.domain == Domain.Air || (e.pos - t.pos).sqrMagnitude > range * range) continue;
                    e.revealTimer = .3f;
                    if (e.slowTimer <= 0 || e.slow <= s.damage) { e.slow = s.damage * (e.def.boss ? .5f : 1); e.slowTimer = .3f; }
                    e.mark = Mathf.Max(e.markTimer > 0 ? e.mark : 0, s.special); e.markTimer = .3f;
                }
                if (t.Elite)
                {
                    t.pulse -= dt;
                    if (t.pulse <= 0)
                    {
                        t.pulse = s.interval; bool any = false;
                        foreach (var e in enemies)
                            if (e.alive && e.domain != Domain.Air && (e.pos - t.pos).sqrMagnitude <= range * range)
                            { Damage(e, 70 * mods.damage, DamageKind.Energy, t); any = true; }
                        if (any) { t.sinceShot = 0; Emit(EventType.SonarPulse, t.pos, value: range, obj: t); }
                    }
                }
            }
        }

        public static bool CanTarget(Domain mask, bool detects, Enemy e)
        {
            if (!e.alive) return false;
            if (e.domain == Domain.Submerged)
            {
                if ((mask & Domain.Submerged) != 0 && (detects || !e.Hidden)) return true;
                return (mask & Domain.Surface) != 0 && !e.Hidden;
            }
            return (mask & e.domain) != 0;
        }

        Enemy FindTarget(Vector2 pos, float range, float minRange, Domain mask, bool detects, Priority priority, Enemy exclude = null)
        {
            Enemy best = null; float bestScore = float.MaxValue;
            float r2 = range * range, m2 = minRange * minRange;
            foreach (var e in enemies)
            {
                if (e == exclude || !CanTarget(mask, detects, e) || e.dist < 0) continue;
                float d2 = (e.pos - pos).sqrMagnitude;
                if (d2 > r2 || d2 < m2) continue;
                float score;
                switch (priority)
                {
                    case Priority.Last: score = -e.Remaining; break;
                    case Priority.Strongest: score = -e.hp; break;
                    case Priority.Closest: score = d2; break;
                    default: score = e.Remaining; break;
                }
                if (score < bestScore) { bestScore = score; best = e; }
            }
            return best;
        }

        void TickTowers(float dt)
        {
            float rateMul = mods.rate * (OverdriveTimer > 0 ? 2 : 1);
            foreach (var t in towers)
            {
                if (t == null || t.def.kind == TowerKind.Sonar) continue;
                if (t.cooldown > 0) t.cooldown -= dt * rateMul;
                if (t.disabled > 0) continue;
                var s = t.Stats; float range = s.range * RangeMul;
                if (t.target != null && (!CanTarget(t.def.targets, t.def.detects, t.target) || (t.target.pos - t.pos).sqrMagnitude > range * range)) t.target = null;
                if (t.target == null || t.def.kind != TowerKind.Gatling) t.target = FindTarget(t.pos, range, t.def.minRange, t.def.targets, t.def.detects, t.priority) ?? t.target;
                if (t.target == null) continue;
                Vector2 toT = t.target.pos - t.pos;
                if (t.def.kind != TowerKind.Missile && t.def.kind != TowerKind.Tesla)
                {
                    float want = Mathf.Atan2(toT.y, toT.x) * Mathf.Rad2Deg;
                    t.aim = Mathf.MoveTowardsAngle(t.aim, want, 540 * dt);
                }
                if (t.cooldown > 0) continue;
                t.cooldown += s.interval; if (t.cooldown < 0) t.cooldown = 0;
                Fire(t, s);
            }
        }

        Vector2 Muzzle(Tower t, float length = .45f) => t.pos + new Vector2(Mathf.Cos(t.aim * Mathf.Deg2Rad), Mathf.Sin(t.aim * Mathf.Deg2Rad)) * length;

        void Fire(Tower t, TowerLevel s)
        {
            float dmg = s.damage * mods.damage; var e = t.target; t.sinceShot = 0;
            switch (t.def.kind)
            {
                case TowerKind.Cannon:
                {
                    int shells = t.Elite ? 2 : 1;
                    for (int i = 0; i < shells; i++)
                    {
                        Vector2 from = Muzzle(t);
                        float flight = Vector2.Distance(from, e.pos) / t.def.projectileSpeed + .05f;
                        Vector2 aim = e.Predict(flight + i * .08f) + (i == 0 ? Vector2.zero : RandomInCircle(.25f));
                        Launch(t, ProjectileKind.Shell, from, aim, e, flight + i * .08f, dmg, s.splash);
                    }
                    Emit(EventType.Fire, Muzzle(t), e.pos, t.aim, t, shells);
                    break;
                }
                case TowerKind.Mortar:
                {
                    float flight = 1.1f + Vector2.Distance(t.pos, e.pos) / t.def.projectileSpeed;
                    var p = Launch(t, ProjectileKind.Mortar, t.pos, e.Predict(flight), e, flight, dmg, s.splash);
                    if (t.Elite) p.burn = s.special;
                    Emit(EventType.Fire, t.pos, p.aimPoint, t.aim, t);
                    break;
                }
                case TowerKind.Gatling:
                {
                    Vector2 from = Muzzle(t, .4f);
                    var p = Launch(t, ProjectileKind.Tracer, from, e.pos, e, 0, dmg, 0); p.shred = t.Elite;
                    Emit(EventType.Fire, from, e.pos, t.aim, t);
                    break;
                }
                case TowerKind.Flak:
                {
                    Vector2 from = Muzzle(t);
                    var p = Launch(t, ProjectileKind.Flak, from, e.pos, e, 0, dmg, s.splash); if (t.Elite) p.stun = s.special;
                    Emit(EventType.Fire, from, e.pos, t.aim, t);
                    break;
                }
                case TowerKind.Torpedo:
                {
                    int n = t.Elite ? 2 : 1;
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 side = new Vector2(-Mathf.Sin(t.aim * Mathf.Deg2Rad), Mathf.Cos(t.aim * Mathf.Deg2Rad)) * (n == 1 ? 0 : (i == 0 ? -.18f : .18f));
                        var p = Launch(t, ProjectileKind.Torpedo, Muzzle(t, .35f) + side, e.pos, e, 0, dmg, 0);
                        p.vel = (e.pos - p.pos).normalized * t.def.projectileSpeed * .5f; p.life = 5;
                    }
                    Emit(EventType.Fire, Muzzle(t, .35f), e.pos, t.aim, t, n);
                    break;
                }
                case TowerKind.Missile:
                {
                    int n = t.Elite ? 3 : 1; Enemy last = null;
                    for (int i = 0; i < n; i++)
                    {
                        var target = i == 0 ? e : FindTarget(t.pos, s.range * RangeMul, 0, t.def.targets, false, Priority.Strongest, last) ?? e;
                        last = target;
                        var p = Launch(t, ProjectileKind.Missile, t.pos + new Vector2((i - 1) * .18f, 0), target.pos, target, 0, dmg, s.splash);
                        float a = (70 + 40 * (float)rng.NextDouble() + (i - 1) * 25) * Mathf.Deg2Rad;
                        p.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.5f; p.life = 7;
                    }
                    Emit(EventType.Fire, t.pos, e.pos, 90, t, n);
                    break;
                }
                case TowerKind.Tesla:
                {
                    var points = new List<Vector2> { t.pos + new Vector2(0, .55f) };
                    scratch.Clear(); var cur = e; float d = dmg; int chains = (int)s.special;
                    for (int i = 0; i < chains && cur != null; i++)
                    {
                        scratch.Add(cur); points.Add(cur.pos);
                        if (t.Elite) cur.stun = Mathf.Max(cur.stun, cur.def.boss ? .1f : .5f);
                        Damage(cur, d, DamageKind.Energy, t);
                        d *= .85f;
                        Enemy next = null; float bestD = 2.4f * 2.4f;
                        foreach (var o in enemies)
                        {
                            if (scratch.Contains(o) || !CanTarget(t.def.targets, false, o)) continue;
                            float dd = (o.pos - cur.pos).sqrMagnitude; if (dd < bestD) { bestD = dd; next = o; }
                        }
                        cur = next;
                    }
                    Emit(EventType.Lightning, t.pos, e.pos, 0, points.ToArray());
                    Emit(EventType.Fire, t.pos, e.pos, 90, t);
                    break;
                }
            }
        }

        Vector2 RandomInCircle(float r) { float a = (float)(rng.NextDouble() * Math.PI * 2), m = r * Mathf.Sqrt((float)rng.NextDouble()); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * m; }

        Projectile Launch(Tower t, ProjectileKind kind, Vector2 from, Vector2 aim, Enemy target, float duration, float damage, float splash)
        {
            var p = new Projectile
            {
                id = nextId++, kind = kind, pos = from, origin = from, aimPoint = aim, target = target, duration = duration,
                damage = damage, splash = splash, source = t, damageKind = t != null ? t.def.damageKind : DamageKind.Kinetic,
                hits = t != null ? t.def.targets : Domain.Surface | Domain.Air, speed = t != null ? t.def.projectileSpeed : 30
            };
            projectiles.Add(p); return p;
        }

        void TickFlagship(float dt)
        {
            var f = flagship; if (f == null) return;
            f.sinceShot += dt;
            if (f.route.Count > 0)
            {
                Vector2 to = f.route[0] - f.pos; float step = Db.FlagshipSpeed * dt;
                if (to.magnitude <= step) { f.pos = f.route[0]; f.route.RemoveAt(0); }
                else { f.pos += to.normalized * step; }
                if (to.sqrMagnitude > 1e-4f) f.heading = Vector2.Lerp(f.heading, to.normalized, Mathf.Clamp01(dt * 6)).normalized;
            }
            if (f.cooldown > 0) f.cooldown -= dt * (OverdriveTimer > 0 ? 2 : 1);
            if (f.target != null && (!CanTarget(Domain.Surface | Domain.Air, false, f.target) || (f.target.pos - f.pos).sqrMagnitude > Db.FlagshipRange * Db.FlagshipRange)) f.target = null;
            if (f.target == null) f.target = FindTarget(f.pos, Db.FlagshipRange, 0, Domain.Surface | Domain.Air, false, Priority.Closest);
            if (f.target == null) return;
            Vector2 toT = f.target.pos - f.pos;
            f.aim = Mathf.MoveTowardsAngle(f.aim, Mathf.Atan2(toT.y, toT.x) * Mathf.Rad2Deg, 600 * dt);
            if (f.cooldown > 0) return;
            f.cooldown = Db.FlagshipInterval; f.sinceShot = 0;
            var p = Launch(null, ProjectileKind.DeckGun, f.pos, f.target.pos, f.target, 0, f.Damage * mods.damage, 0);
            p.flagship = true; p.speed = 22;
            Emit(EventType.FlagshipFire, f.pos, f.target.pos, f.aim);
        }

        void TickProjectiles(float dt)
        {
            int count = projectiles.Count;
            for (int i = 0; i < count; i++)
            {
                var p = projectiles[i]; if (!p.alive) continue;
                p.time += dt;
                switch (p.kind)
                {
                    case ProjectileKind.Shell:
                    case ProjectileKind.Mortar:
                    case ProjectileKind.Bomb:
                        p.pos = Vector2.Lerp(p.origin, p.aimPoint, p.Progress);
                        if (p.time >= p.duration) Explode(p, p.aimPoint);
                        break;
                    case ProjectileKind.Tracer:
                    case ProjectileKind.Flak:
                    case ProjectileKind.DeckGun:
                    {
                        if (p.target != null && p.target.alive) p.aimPoint = p.target.pos;
                        Vector2 to = p.aimPoint - p.pos; float step = p.speed * dt;
                        if (to.magnitude <= step + .05f) { p.pos = p.aimPoint; Explode(p, p.aimPoint); }
                        else p.pos += to.normalized * step;
                        break;
                    }
                    case ProjectileKind.Torpedo:
                    case ProjectileKind.Missile:
                    {
                        p.life -= dt;
                        if (p.target == null || !p.target.alive)
                            p.target = FindTarget(p.pos, 4, 0, p.hits, p.kind == ProjectileKind.Torpedo, Priority.Closest);
                        if (p.target != null) p.aimPoint = p.target.pos;
                        bool missile = p.kind == ProjectileKind.Missile;
                        float maxSpeed = p.speed, turn = missile ? (p.time < .35f ? 1.5f : 9f) : 4f;
                        Vector2 desired = (p.aimPoint - p.pos).normalized * maxSpeed;
                        p.vel = Vector2.Lerp(p.vel, desired, Mathf.Clamp01(turn * dt));
                        if (p.vel.magnitude < maxSpeed) p.vel = p.vel.normalized * Mathf.Min(maxSpeed, p.vel.magnitude + maxSpeed * 2 * dt);
                        p.pos += p.vel * dt;
                        if ((p.aimPoint - p.pos).sqrMagnitude < .3f * .3f) Explode(p, p.pos);
                        else if (p.life <= 0) { p.alive = false; Emit(EventType.Impact, p.pos, value: 0, id: (int)p.kind); }
                        break;
                    }
                }
            }
        }

        void Explode(Projectile p, Vector2 at)
        {
            p.alive = false;
            if (p.splash > 0)
            {
                float r2 = p.splash * p.splash;
                foreach (var e in enemies)
                {
                    if (!CanTarget(p.hits, false, e)) continue;
                    if ((e.pos - at).sqrMagnitude > r2 + e.def.size * .1f) continue;
                    float falloff = e == p.target ? 1 : .75f;
                    if (p.stun > 0 && !e.def.boss) e.stun = Mathf.Max(e.stun, p.stun);
                    if (p.burn > 0) { e.burnDps = p.burn * mods.damage; e.burnTimer = 3; }
                    Damage(e, p.damage * falloff, p.damageKind, p.source);
                }
            }
            else if (p.target != null && p.target.alive && (p.target.pos - at).sqrMagnitude < .7f * .7f + p.target.def.size * .2f)
            {
                if (p.shred) p.target.shredTimer = 2;
                var target = p.target;
                Damage(target, p.damage, p.damageKind, p.source);
                if (p.flagship && !target.alive) GainXp();
            }
            Emit(EventType.Impact, at, value: p.splash, id: (int)p.kind, obj: p.target);
        }

        void GainXp()
        {
            var f = flagship; f.xp++;
            if (f.level < Db.FlagshipXp.Length && f.xp >= Db.FlagshipXp[f.level]) { f.level++; Emit(EventType.FlagshipLevel, f.pos, value: f.level); }
        }

        public static float Mitigate(float damage, DamageKind kind, float armor, bool shredded, float mark)
        {
            float a = shredded ? armor * .5f : armor;
            if (kind == DamageKind.Kinetic) damage *= 1 - a;
            else if (kind == DamageKind.Explosive) damage *= 1 - a * .5f;
            return Mathf.Max(0, damage * (1 + mark));
        }

        void Damage(Enemy e, float amount, DamageKind kind, Tower source, bool notify = true)
        {
            if (!e.alive) return;
            float dmg = Mitigate(amount, kind, e.def.armor, e.shredTimer > 0, e.markTimer > 0 ? e.mark : 0);
            e.hp -= dmg;
            if (notify) { e.hitFlash = .08f; Emit(EventType.Hit, e.pos, value: dmg, obj: e); }
            if (e.hp <= 0)
            {
                e.alive = false; Kills++;
                int reward = Mathf.RoundToInt(e.def.reward * mods.reward);
                Credits += reward;
                if (source != null) source.kills++;
                Emit(EventType.Kill, e.pos, value: reward, obj: e);
            }
        }

        public int Stars => State == BattleState.Won ? Db.Stars(Lives, MaxLives) : 0;
    }
}
