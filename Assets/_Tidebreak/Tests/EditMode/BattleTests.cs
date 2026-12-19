using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Tidebreak.Tests
{
    public sealed class BattleTests
    {
        [Test]
        public void AuthoredTurretsPersistAcrossUpgradeTiersAndFlagshipLoads()
        {
            var host = new GameObject("Art cache test");
            try
            {
                var cache = host.AddComponent<ArtCache>();
                var flagship = cache.Flagship();
                Assert.IsNotNull(flagship);
                Assert.IsTrue(cache.HasAuthoredFlagship);

                foreach (TowerKind kind in System.Enum.GetValues(typeof(TowerKind)))
                {
                    string expected = kind == TowerKind.Cannon ? "tower-cannon-turret-art-v2" : "tower-art-v2-" + kind;
                    var baseTurret = cache.Tower(kind, 0);
                    Assert.IsNotNull(baseTurret, kind + " turret should load");
                    Assert.IsNotNull(baseTurret.texture, kind + " should reference an imported texture");
                    for (int tier = 0; tier < 4; tier++)
                    {
                        var turret = cache.Tower(kind, tier);
                        Assert.AreSame(baseTurret, turret, kind + " should keep its authored art at tier " + tier);
                        Assert.AreEqual(expected, turret.name);
                    }
                }
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void CommanderAbilitiesAreUnavailableUntilCombatStartsAndCooldownEnds()
        {
            var battle = new Battle(Campaign.Missions[0], Modifiers.None);
            Assert.IsFalse(battle.AbilityReady(AbilityKind.Airstrike));
            Assert.IsTrue(battle.CallWave());
            Assert.IsTrue(battle.AbilityReady(AbilityKind.Airstrike));
            Assert.IsTrue(battle.UseAbility(AbilityKind.Airstrike, Vector2.zero));
            Assert.IsFalse(battle.AbilityReady(AbilityKind.Airstrike));
        }

        [Test]
        public void WaveParserReadsGroupsAndModifiers()
        {
            var wave = Db.ParseWave("raider x8 @1.2; swarm x6 @.5 +6 p1", 25);
            Assert.AreEqual(2, wave.groups.Count);
            Assert.AreEqual(14, wave.Count);
            Assert.AreEqual(6, wave.groups[1].delay);
            Assert.AreEqual(1, wave.groups[1].path);
            Assert.AreEqual(25, wave.bonus);
        }

        [Test]
        public void WaveParserRejectsUnknownEnemy()
        {
            Assert.Throws<System.FormatException>(() => Db.ParseWave("unknown x2 @1", 0));
        }

        [Test]
        public void DamageMitigationRespectsArmorAndDamageKind()
        {
            Assert.AreEqual(60, Battle.Mitigate(100, DamageKind.Kinetic, .4f, false, 0), .01f);
            Assert.AreEqual(80, Battle.Mitigate(100, DamageKind.Explosive, .4f, false, 0), .01f);
            Assert.AreEqual(80, Battle.Mitigate(100, DamageKind.Kinetic, .4f, true, 0), .01f);
            Assert.AreEqual(110, Battle.Mitigate(100, DamageKind.Energy, .8f, false, .1f), .01f);
        }

        [Test]
        public void BuildUpgradeSellUseConfiguredCostsAndRefund()
        {
            var mission = Campaign.Missions[0];
            var battle = new Battle(mission, Modifiers.None);
            var def = Db.Tower(TowerKind.Cannon);
            int start = battle.Credits;
            Assert.IsTrue(battle.Build(0, TowerKind.Cannon));
            Assert.AreEqual(start - def.levels[0].cost, battle.Credits);
            Assert.IsFalse(battle.Build(0, TowerKind.Gatling));
            Assert.IsTrue(battle.Upgrade(0));
            int invested = def.levels[0].cost + def.levels[1].cost;
            Assert.IsTrue(battle.Sell(0));
            Assert.AreEqual(start - invested + Db.Refund(invested), battle.Credits);
            Assert.IsNull(battle.towers[0]);
        }

        [Test]
        public void SonarAndTorpedoBayCanTargetHiddenSubmarines()
        {
            var enemy = new Enemy { alive = true, domain = Domain.Submerged, revealTimer = 0 };
            Assert.IsFalse(Battle.CanTarget(Domain.Surface | Domain.Air, false, enemy));
            Assert.IsFalse(Battle.CanTarget(Domain.Submerged, false, enemy));
            Assert.IsTrue(Battle.CanTarget(Domain.Submerged, true, enemy));
            enemy.revealTimer = 3;
            Assert.IsTrue(Battle.CanTarget(Domain.Surface, false, enemy));
            Assert.IsFalse(Battle.CanTarget(Domain.Air, true, enemy));
        }

        [TestCase(20, 3)]
        [TestCase(17, 3)]
        [TestCase(16, 2)]
        [TestCase(10, 2)]
        [TestCase(9, 1)]
        [TestCase(1, 1)]
        [TestCase(0, 0)]
        public void StarRatingsUseConfiguredIntegrityThresholds(int lives, int stars)
            => Assert.AreEqual(stars, Db.Stars(lives, 20));

        [Test]
        public void VersionOneSaveMigratesCampaignStars()
        {
            string dir = TempDir();
            try
            {
                File.WriteAllText(Path.Combine(dir, "tidebreak.json"), "{\"version\":1,\"firstContactStars\":2}");
                var save = new SaveService(dir).Load();
                Assert.AreEqual(2, save.version);
                Assert.AreEqual(2, save.stars[0]);
                Assert.AreEqual(8, save.stars.Length);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void CorruptPrimarySaveRecoversBackup()
        {
            string dir = TempDir();
            try
            {
                var service = new SaveService(dir);
                service.Write(new SaveData { kills = 17 });
                service.Write(new SaveData { kills = 29 });
                File.WriteAllText(Path.Combine(dir, "tidebreak.json"), "corrupt");
                Assert.AreEqual(17, service.Load().kills);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void EveryCampaignSeaLaneRemainsOverWater()
        {
            foreach (var mission in Campaign.Missions)
            {
                foreach (var lane in mission.map.Sea)
                    for (float distance = 0; distance <= lane.length; distance += .25f)
                    {
                        Vector2 point = lane.Sample(distance, out _);
                        Assert.Greater(mission.map.Land(point), 0, mission.name + " sea lane crosses land at " + point + " (distance " + distance + ")");
                    }
            }
        }

        static string TempDir()
        {
            string path = Path.Combine(Path.GetTempPath(), "Tidebreak-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
