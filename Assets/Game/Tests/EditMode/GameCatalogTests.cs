using IronPerimeter.Core;
using IronPerimeter.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace IronPerimeter.Tests
{
    public class GameCatalogTests
    {
        [Test]
        public void CommittedCatalogMatchesCoreDefaults()
        {
            var asset = Resources.Load<GameCatalog>(GameCatalog.ResourceName);
            Assert.IsNotNull(asset, "Resources/GameCatalog.asset missing (run: dotnet run --project tools/gen-data)");
            var defaults = GameCatalog.CreateFromDefaults();
            var a = asset.CreateBalance();
            var b = defaults.CreateBalance();

            Assert.AreEqual(b.MaxLevel, a.MaxLevel);
            Assert.AreEqual(b.SellRefundRate, a.SellRefundRate);
            foreach (TowerKind kind in System.Enum.GetValues(typeof(TowerKind)))
            {
                for (var level = 1; level <= b.MaxLevel; level++)
                {
                    Assert.AreEqual(b.Tower(kind, level), a.Tower(kind, level), kind + " level " + level);
                }
            }

            foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
            {
                Assert.AreEqual(b.Enemy(kind), a.Enemy(kind), kind.ToString());
            }

            Assert.AreEqual(defaults.stages.Length, asset.stages.Length);
            for (var i = 0; i < asset.stages.Length; i++)
            {
                var x = asset.stages[i].ToStageDef();
                var y = defaults.stages[i].ToStageDef();
                Assert.AreEqual(y.Name, x.Name);
                Assert.AreEqual(y.Slots, x.Slots, y.Name + " slots");
                Assert.AreEqual(y.Paths.Length, x.Paths.Length, y.Name + " paths");
                for (var p = 0; p < y.Paths.Length; p++)
                {
                    Assert.AreEqual(y.Paths[p], x.Paths[p], y.Name + " path " + p);
                }

                Assert.AreEqual(y.Waves.Length, x.Waves.Length, y.Name + " waves");
                Assert.AreEqual(y.StartGold, x.StartGold);
                Assert.AreEqual(y.EnemyHpScale, x.EnemyHpScale);
            }
        }

        [Test]
        public void CatalogHasAtLeastFiveValidStagesThatStartPlayableBattles()
        {
            var catalog = Resources.Load<GameCatalog>(GameCatalog.ResourceName);
            Assert.GreaterOrEqual(catalog.stages.Length, 5);
            foreach (var def in catalog.CreateStageDefs())
            {
                Assert.IsEmpty(def.Validate(), def.Name);
                var battle = new Battle(def, catalog.CreateBalance());
                Assert.AreEqual(BattlePhase.Playing, battle.Phase, def.Name);
                Assert.Greater(battle.Waves.WaveCount, 0, def.Name);
                Assert.AreEqual(ActionResult.Ok, battle.EvaluateBuild(0, TowerKind.MachineGun), def.Name);
            }
        }

        [Test]
        public void EveryTowerKindHasTheSameNumberOfLevels()
        {
            var catalog = Resources.Load<GameCatalog>(GameCatalog.ResourceName);
            foreach (var tower in catalog.towers)
            {
                Assert.GreaterOrEqual(tower.MaxLevel, 3, tower.name);
                Assert.AreEqual(catalog.towers[0].MaxLevel, tower.MaxLevel, tower.name);
            }
        }

        [Test]
        public void ProgressStoreRoundTripsAndResets()
        {
            var original = PlayerPrefs.GetString(ProgressStore.Key, string.Empty);
            try
            {
                ProgressStore.Reset();
                var fresh = ProgressStore.Load(6);
                Assert.AreEqual(0, fresh.TotalStars);
                Assert.IsTrue(fresh.IsUnlocked(0));

                fresh.RecordResult(0, true, 3);
                fresh.RecordResult(1, true, 2);
                ProgressStore.Save(fresh);

                var loaded = ProgressStore.Load(6);
                Assert.AreEqual(5, loaded.TotalStars);
                Assert.IsTrue(loaded.IsUnlocked(2));
                Assert.IsFalse(loaded.IsUnlocked(3));

                ProgressStore.Reset();
                Assert.AreEqual(0, ProgressStore.Load(6).TotalStars);
            }
            finally
            {
                PlayerPrefs.SetString(ProgressStore.Key, original);
                PlayerPrefs.Save();
            }
        }
    }
}
