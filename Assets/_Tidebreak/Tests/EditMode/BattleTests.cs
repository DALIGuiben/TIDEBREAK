using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace Tidebreak.Tests
{
    public class BattleTests
    {
        MissionDefinition mission;
        [SetUp] public void Setup()
        {
            mission=ScriptableObject.CreateInstance<MissionDefinition>();
            mission.route=new[]{Vector2.zero,new Vector2(5,0)}; mission.sites=new[]{new Vector2(1,1)};
            mission.defenses=new[]{new DefenseSpec{name="Test",cost=100,damage=100,range=10,interval=.1f,targets=Domain.Surface}};
            mission.enemies=new[]{new EnemySpec{health=20,speed=1,reward=10}};
            mission.waves=new[]{new WaveSpec{count=1,enemy=0,bonus=30}};
        }
        [TearDown] public void Cleanup()=>Object.DestroyImmediate(mission);
        [Test] public void TransactionsRejectNegativeAndOverspending()
        { var w=new Wallet(100); Assert.IsFalse(w.Spend(-1)); Assert.IsFalse(w.Spend(101)); Assert.IsTrue(w.Spend(100)); Assert.AreEqual(0,w.Balance); }
        [Test] public void OccupiedSitesCannotChargeTwice()
        { var s=new GameSession(mission); Assert.IsTrue(s.Build(0,0)); Assert.IsFalse(s.Build(0,0)); Assert.AreEqual(200,s.wallet.Balance); }
        [Test] public void SellingReturnsInvestmentFraction()
        { var s=new GameSession(mission); s.Build(0,0); s.Upgrade(0); Assert.IsTrue(s.Sell(0)); Assert.AreEqual(237,s.wallet.Balance); Assert.IsFalse(s.Sell(0)); }
        [Test] public void ConcealedSubmarineNeedsDetection()
        { Assert.IsFalse(GameSession.Compatible(Domain.Underwater,Domain.Underwater,false)); Assert.IsTrue(GameSession.Compatible(Domain.Underwater,Domain.Underwater,true)); Assert.IsFalse(GameSession.Compatible(Domain.Air,Domain.Surface,true)); }
        [Test] public void DamageClampsArmorAndCannotHeal()=>Assert.AreEqual(15,GameSession.Damage(100,2),.001f);
        [Test] public void RewardsAreIssuedExactlyOnce()
        { var s=new GameSession(mission); s.Build(0,0); s.StartWave(); for(int i=0;i<100;i++) s.Tick(.1f); Assert.IsTrue(s.Won); Assert.AreEqual(1,s.Kills); Assert.AreEqual(240,s.wallet.Balance); }
        [Test] public void UndefendedEnemiesDamageObjective()
        { mission.integrity=1; var s=new GameSession(mission); s.StartWave(); for(int i=0;i<100;i++) s.Tick(.1f); Assert.AreEqual(0,s.Integrity); Assert.IsFalse(s.Won); Assert.IsTrue(s.Over); }
        [Test] public void ZeroDeltaFreezesSimulation()
        { var s=new GameSession(mission); s.StartWave(); s.Tick(0); Assert.AreEqual(0,s.enemies.Count); }
        [TestCase(18,3)] [TestCase(12,2)] [TestCase(1,1)] [TestCase(0,0)]
        public void StarThresholds(int integrity,int stars)=>Assert.AreEqual(stars,Wallet.Stars(integrity,20));
        [Test] public void SaveRecoversBackupAfterCorruption()
        {
            string directory=Path.Combine(Path.GetTempPath(),"TidebreakTest-"+System.Guid.NewGuid());
            try { var service=new SaveService(directory); service.Write(new SaveData{firstContactStars=2}); service.Write(new SaveData{firstContactStars=3}); File.WriteAllText(Path.Combine(directory,"tidebreak.json"),"invalid json"); Assert.AreEqual(2,service.Load().firstContactStars); }
            finally { Directory.Delete(directory,true); }
        }
    }
}
