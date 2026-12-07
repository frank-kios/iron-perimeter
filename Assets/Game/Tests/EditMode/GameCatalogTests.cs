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

            foreach (TowerKind kind in System.Enum.GetValues(typeof(TowerKind)))
            {
                Assert.AreEqual(b.Tower(kind), a.Tower(kind), kind.ToString());
            }

            foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
            {
                Assert.AreEqual(b.Enemy(kind), a.Enemy(kind), kind.ToString());
            }

            Assert.AreEqual(1, asset.levels.Length);
            Assert.AreEqual(defaults.levels[0].rows, asset.levels[0].rows);
            Assert.AreEqual(defaults.levels[0].waves.Count, asset.levels[0].waves.Count);
            Assert.AreEqual(defaults.levels[0].startGold, asset.levels[0].startGold);
        }

        [Test]
        public void CatalogLevelBuildsPlayableBattle()
        {
            var catalog = Resources.Load<GameCatalog>(GameCatalog.ResourceName);
            var battle = new Battle(catalog.levels[0].ToLevelDef(), catalog.CreateBalance());
            Assert.AreEqual(BattlePhase.Playing, battle.Phase);
            Assert.Greater(battle.Waves.WaveCount, 0);
            Assert.AreEqual(PlacementResult.Ok, battle.EvaluatePlacement(TowerKind.MachineGun, new GridCoord(3, 5)));
        }
    }
}
