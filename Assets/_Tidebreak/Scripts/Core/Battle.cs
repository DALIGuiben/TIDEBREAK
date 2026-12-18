using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebreak
{
    [Flags] public enum Domain { Surface = 1, Air = 2, Underwater = 4 }
    public enum Priority { First, Closest, Strongest, Weakest }
    [Serializable] public class DefenseSpec
    {
        public string name, description;
        public int cost;
        public float damage, interval, range;
        public Domain targets;
    }
    [Serializable] public class EnemySpec
    {
        public string name;
        public float health, speed, armor;
        public int reward;
        public Domain domain = Domain.Surface;
    }
    [Serializable] public class WaveSpec
    {
        public int enemy, count;
        public float interval = 1.5f;
        public int bonus = 30;
    }
    [CreateAssetMenu(menuName = "Tidebreak/Mission")]
    public class MissionDefinition : ScriptableObject
    {
        public string title = "First Contact";
        public int credits = 300, integrity = 20;
        public Vector2[] route, sites;
        public DefenseSpec[] defenses;
        public EnemySpec[] enemies;
        public WaveSpec[] waves;
    }
    public sealed class Wallet
    {
        public int Balance { get; private set; }
        public Wallet(int initial) { Balance = Math.Max(0, initial); }
        public bool Spend(int amount) { if (amount < 0 || amount > Balance) return false; Balance -= amount; return true; }
        public void Credit(int amount) { if (amount > 0) Balance += amount; }
        public static int Refund(int invested) => (int)(invested * .65f);
        public static int Stars(int integrity, int maximum) => integrity <= 0 ? 0 : integrity >= maximum * .9f ? 3 : integrity >= maximum * .6f ? 2 : 1;
    }
    public sealed class Enemy
    {
        public EnemySpec spec;
        public Vector2 position;
        public int waypoint = 1;
        public float hp, progress;
        public bool dead;
    }
    public sealed class Defense
    {
        public DefenseSpec spec;
        public Vector2 position;
        public int level = 1, invested;
        public float cooldown;
        public Priority priority;
        public int UpgradeCost => Mathf.RoundToInt(spec.cost * .8f * level);
        public float Range => spec.range + (level - 1) * .3f;
    }
    public struct Shot { public Vector2 from, to; public bool lethal; }
    public sealed class GameSession
    {
        public readonly MissionDefinition mission;
        public readonly Wallet wallet;
        public readonly List<Enemy> enemies = new List<Enemy>(128);
        public readonly Defense[] defenses;
        public int Integrity { get; private set; }
        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public bool Active { get; private set; }
        public bool Won => Wave == mission.waves.Length && !Active && Integrity > 0;
        public bool Over => Won || Integrity <= 0;
        public event Action<Shot> Fired;
        int remaining;
        float spawnTimer;
        public GameSession(MissionDefinition definition)
        {
            mission = definition; wallet = new Wallet(definition.credits);
            Integrity = definition.integrity; defenses = new Defense[definition.sites.Length];
        }
        public bool Build(int site, int type)
        {
            if (Over || site < 0 || site >= defenses.Length || type < 0 || type >= mission.defenses.Length || defenses[site] != null) return false;
            var spec = mission.defenses[type]; if (!wallet.Spend(spec.cost)) return false;
            defenses[site] = new Defense { spec = spec, position = mission.sites[site], invested = spec.cost }; return true;
        }
        public bool Upgrade(int site)
        {
            if (Over || site < 0 || site >= defenses.Length) return false;
            var d = defenses[site]; if (d == null || d.level >= 3 || !wallet.Spend(d.UpgradeCost)) return false;
            d.invested += d.UpgradeCost; d.level++; return true;
        }
        public bool Sell(int site)
        {
            if (Over || site < 0 || site >= defenses.Length || defenses[site] == null) return false;
            wallet.Credit(Wallet.Refund(defenses[site].invested)); defenses[site] = null; return true;
        }
        public bool StartWave()
        {
            if (Active || Over || Wave >= mission.waves.Length) return false;
            remaining = mission.waves[Wave].count; Wave++; spawnTimer = 0; Active = true; return true;
        }
        public static bool Compatible(Domain weapon, Domain target, bool detected) => (weapon & target) != 0 && (target != Domain.Underwater || detected);
        public static float Damage(float attack, float armor) => Mathf.Max(1, attack * (1 - Mathf.Clamp(armor, 0, .85f)));
        public void Tick(float dt)
        {
            if (dt <= 0 || Over) return;
            if (Active && remaining > 0)
            {
                spawnTimer -= dt;
                while (spawnTimer <= 0 && remaining > 0)
                {
                    var w = mission.waves[Wave - 1]; var spec = mission.enemies[w.enemy];
                    enemies.Add(new Enemy { spec = spec, hp = spec.health, position = mission.route[0] });
                    remaining--; spawnTimer += Mathf.Max(.1f, w.interval);
                }
            }
            foreach (var e in enemies)
            {
                if (e.dead) continue;
                float distance = dt * e.spec.speed;
                while (distance > 0 && e.waypoint < mission.route.Length)
                {
                    var next = mission.route[e.waypoint]; float length = Vector2.Distance(e.position, next);
                    float step = Mathf.Min(distance, length); e.position = Vector2.MoveTowards(e.position, next, step);
                    e.progress += step; distance -= step; if (length <= step) e.waypoint++; else break;
                }
                if (e.waypoint >= mission.route.Length) { e.dead = true; Integrity = Math.Max(0, Integrity - 1); }
            }
            foreach (var d in defenses)
            {
                if (d == null) continue;
                d.cooldown -= dt; if (d.cooldown > 0) continue;
                Enemy target = null; float best = float.NegativeInfinity;
                foreach (var e in enemies)
                {
                    float dist = (e.position - d.position).sqrMagnitude;
                    if (e.dead || !Compatible(d.spec.targets, e.spec.domain, false) || dist > d.Range * d.Range) continue;
                    float score = d.priority == Priority.Closest ? -dist : d.priority == Priority.Strongest ? e.hp : d.priority == Priority.Weakest ? -e.hp : e.progress;
                    if (score > best) { target = e; best = score; }
                }
                if (target == null) continue;
                target.hp -= Damage(d.spec.damage * (1 + .65f * (d.level - 1)), target.spec.armor);
                if (target.hp <= 0) { target.dead = true; wallet.Credit(target.spec.reward); Kills++; }
                Fired?.Invoke(new Shot { from = d.position, to = target.position, lethal = target.dead });
                d.cooldown = d.spec.interval;
            }
            enemies.RemoveAll(e => e.dead);
            if (Active && remaining == 0 && enemies.Count == 0) { Active = false; wallet.Credit(mission.waves[Wave - 1].bonus); }
        }
    }
}
