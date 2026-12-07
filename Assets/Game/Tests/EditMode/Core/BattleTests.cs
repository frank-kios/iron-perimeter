using System.Collections.Generic;
using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class BattleTests
    {
        private static GridCoord C(int x, int y) => new GridCoord(x, y);

        private static LevelDef Corridor(int gold, params WaveGroup[] groups) => new LevelDef(
            "Test",
            new[]
            {
                "S......B",
                "........",
                "........",
            },
            gold,
            10,
            5f,
            new[] { new WaveDef(groups, 0) });

        private static void Run(Battle battle, float seconds)
        {
            for (var t = 0f; t < seconds; t += 0.05f)
            {
                battle.Tick(0.05f);
            }
        }

        [Test]
        public void ConstructorRejectsSealedLevels()
        {
            var level = new LevelDef("Sealed", new[] { "S#B" }, 0, 1, 1f, new WaveDef[0]);
            Assert.Throws<System.ArgumentException>(() => new Battle(level, BalanceData.CreateDefault()));
        }

        [Test]
        public void PlacingSpendsGoldAndBlocksTheCell()
        {
            var battle = new Battle(Corridor(100), BalanceData.CreateDefault());

            Assert.AreEqual(PlacementResult.Ok, battle.TryPlace(TowerKind.MachineGun, C(3, 1)));

            Assert.AreEqual(40, battle.Economy.Gold);
            Assert.AreEqual(CellType.Tower, battle.Map.Get(C(3, 1)));
            Assert.IsNotNull(battle.TowerAt(C(3, 1)));
            Assert.AreEqual(PlacementResult.NotBuildable, battle.TryPlace(TowerKind.Wall, C(3, 1)));
        }

        [Test]
        public void PlacingFailsWithoutGoldAndLeavesStateUntouched()
        {
            var battle = new Battle(Corridor(50), BalanceData.CreateDefault());
            var version = battle.Map.Version;

            Assert.AreEqual(PlacementResult.NotEnoughGold, battle.TryPlace(TowerKind.MachineGun, C(3, 1)));

            Assert.AreEqual(50, battle.Economy.Gold);
            Assert.AreEqual(version, battle.Map.Version);
        }

        [Test]
        public void WallsThatSealTheCorridorAreRejected()
        {
            var level = new LevelDef("Narrow", new[] { "S#.", ".#.", "..B" }, 100, 5, 5f, new WaveDef[0]);
            var battle = new Battle(level, BalanceData.CreateDefault());

            Assert.AreEqual(PlacementResult.BlocksPath, battle.TryPlace(TowerKind.Wall, C(0, 0)));
            Assert.AreEqual(PlacementResult.BlocksPath, battle.TryPlace(TowerKind.Wall, C(1, 0)));
            Assert.AreEqual(100, battle.Economy.Gold);
        }

        [Test]
        public void SellingRefundsSeventyPercentAndOpensTheCell()
        {
            var battle = new Battle(Corridor(100), BalanceData.CreateDefault());
            battle.TryPlace(TowerKind.MachineGun, C(3, 1));

            Assert.IsTrue(battle.Sell(C(3, 1)));

            Assert.AreEqual(40 + 42, battle.Economy.Gold);
            Assert.AreEqual(CellType.Empty, battle.Map.Get(C(3, 1)));
            Assert.IsNull(battle.TowerAt(C(3, 1)));
            Assert.IsFalse(battle.Sell(C(3, 1)));
        }

        [Test]
        public void CannotBuildOnOrTrapEnemiesThatAreOnTheField()
        {
            var battle = new Battle(
                Corridor(500, new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0)),
                BalanceData.CreateDefault());
            battle.StartNextWave();
            Run(battle, 1.5f);
            var enemy = battle.Enemies[0];

            Assert.AreEqual(PlacementResult.EnemyInCell, battle.EvaluatePlacement(TowerKind.Wall, enemy.Cell));
            Assert.AreEqual(PlacementResult.EnemyInCell, battle.EvaluatePlacement(TowerKind.Wall, enemy.Target));
        }

        [Test]
        public void UnopposedEnemiesReachTheBaseAndCostLives()
        {
            var battle = new Battle(
                Corridor(0, new WaveGroup(EnemyKind.Infantry, 2, 1f, 0f, 0), new WaveGroup(EnemyKind.Apc, 1, 1f, 0f, 0)),
                BalanceData.CreateDefault());
            battle.StartNextWave();

            Run(battle, 30f);

            Assert.AreEqual(3, battle.Leaks);
            Assert.AreEqual(10 - 1 - 1 - 2, battle.Economy.Lives);
            Assert.AreEqual(0, battle.Enemies.Count);
            Assert.AreEqual(BattlePhase.Won, battle.Phase, "all waves done, lives left");
        }

        [Test]
        public void EnemyTravelTimeMatchesRouteLengthAndSpeed()
        {
            var battle = new Battle(
                Corridor(0, new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0)),
                BalanceData.CreateDefault());
            battle.StartNextWave();
            var routeLength = battle.Flow.Distance(battle.Map.Spawns[0]);

            var seconds = 0f;
            while (battle.Economy.Lives == 10 && seconds < 60f)
            {
                battle.Tick(0.05f);
                seconds += 0.05f;
            }

            var expected = routeLength / BalanceData.CreateDefault().Enemy(EnemyKind.Infantry).Speed;
            Assert.AreEqual(expected, seconds, 0.2f);
        }

        [Test]
        public void MachineGunKillsInfantryAndPaysTheReward()
        {
            var battle = new Battle(
                Corridor(60, new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0)),
                BalanceData.CreateDefault());
            battle.TryPlace(TowerKind.MachineGun, C(3, 1));
            battle.StartNextWave();

            Run(battle, 20f);

            Assert.AreEqual(1, battle.Kills);
            Assert.AreEqual(0, battle.Leaks);
            Assert.AreEqual(8, battle.Economy.Gold);
        }

        [Test]
        public void MachineGunIsPoorAgainstHeavyArmorAndSniperIsGood()
        {
            var table = DamageTable.Multiplier(DamageType.Bullet, ArmorClass.Heavy);
            Assert.Less(table, DamageTable.Multiplier(DamageType.Piercing, ArmorClass.Heavy));
            Assert.AreEqual(1f, DamageTable.Multiplier(DamageType.Bullet, ArmorClass.Light), 1e-6f);
        }

        [Test]
        public void SniperOutranges_AndTowersRespectMinimumRange()
        {
            var balance = BalanceData.CreateDefault();
            Assert.Greater(balance.Tower(TowerKind.Sniper).Range, balance.Tower(TowerKind.MachineGun).Range);
            Assert.Greater(balance.Tower(TowerKind.Mortar).MinRange, 0f);

            var battle = new Battle(
                Corridor(150, new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0)),
                balance);
            // Mortar right next to the spawn: the enemy spawns inside its minimum range and walks away.
            battle.TryPlace(TowerKind.Mortar, C(1, 1));
            battle.StartNextWave();
            Run(battle, 0.5f);

            Assert.AreEqual(0, battle.Kills);
            Assert.AreEqual(1, battle.Enemies.Count);
        }

        [Test]
        public void MortarShellsDamageEveryEnemyInTheSplashRadius()
        {
            var balance = BalanceData.CreateDefault();
            var battle = new Battle(
                Corridor(150, new WaveGroup(EnemyKind.Infantry, 4, 0.05f, 0f, 0)),
                balance);
            battle.TryPlace(TowerKind.Mortar, C(4, 2));
            battle.StartNextWave();

            Run(battle, 6f);

            var hitsRecorded = 0;
            foreach (var e in battle.Events)
            {
                if (e.Type == BattleEventType.ShellImpact)
                {
                    hitsRecorded++;
                }
            }

            Assert.Greater(hitsRecorded, 0);
            var damaged = 0;
            foreach (var enemy in battle.Enemies)
            {
                if (enemy.Hp < enemy.Stats.MaxHp)
                {
                    damaged++;
                }
            }

            Assert.GreaterOrEqual(damaged + battle.Kills, 2, "a single shell should hit a clump of enemies");
        }

        [Test]
        public void StrongestModeTargetsTheHighestHpEnemyInRange()
        {
            var battle = new Battle(
                Corridor(500, new WaveGroup(EnemyKind.Infantry, 1, 0.1f, 0f, 0), new WaveGroup(EnemyKind.Apc, 1, 0.1f, 0f, 0)),
                BalanceData.CreateDefault());
            battle.TryPlace(TowerKind.Sniper, C(3, 2));
            battle.SetTargetMode(C(3, 2), TargetMode.Strongest);
            battle.StartNextWave();

            Run(battle, 4f);

            var firedAt = new List<int>();
            foreach (var e in battle.Events)
            {
                if (e.Type == BattleEventType.TowerFired)
                {
                    firedAt.Add(e.Other);
                }
            }

            Assert.IsNotEmpty(firedAt);
            var apc = battle.Enemies.Find(en => en.Stats.Kind == EnemyKind.Apc);
            Assert.IsNotNull(apc);
            Assert.AreEqual(apc.Id, firedAt[0], "first shot goes to the APC even though infantry is closer to the base");
        }

        [Test]
        public void ClearBonusIsPaidOnceWhenAWaveIsFullySpawnedAndDead()
        {
            var level = new LevelDef(
                "Bonus",
                new[] { "S......B", "........" },
                60,
                10,
                5f,
                new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 25) });
            var battle = new Battle(level, BalanceData.CreateDefault());
            battle.TryPlace(TowerKind.MachineGun, C(3, 0));
            battle.StartNextWave();

            Run(battle, 20f);

            Assert.AreEqual(8 + 25, battle.Economy.Gold);
            Assert.AreEqual(BattlePhase.Won, battle.Phase);
            Assert.AreEqual(3, battle.Stars);
        }

        [Test]
        public void EarlyCallDuringCountdownPaysGoldBonus()
        {
            var level = new LevelDef(
                "Early",
                new[] { "S......B", "........" },
                0,
                10,
                20f,
                new[]
                {
                    new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 0),
                    new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 0),
                });
            var battle = new Battle(level, BalanceData.CreateDefault());
            battle.StartNextWave();
            Run(battle, 3f);
            Assert.AreEqual(WaveState.Countdown, battle.Waves.State);
            var remaining = battle.Waves.CountdownRemaining;

            Assert.IsTrue(battle.StartNextWave());

            Assert.AreEqual((int)System.Math.Ceiling(remaining), battle.Economy.Gold);
        }

        [Test]
        public void LosingAllLivesEndsTheBattleAndLocksActions()
        {
            var level = new LevelDef(
                "Lose",
                new[] { "S.B" },
                100,
                1,
                5f,
                new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 5, 0.2f, 0f, 0) }, 0) });
            var battle = new Battle(level, BalanceData.CreateDefault());
            battle.StartNextWave();

            Run(battle, 10f);

            Assert.AreEqual(BattlePhase.Lost, battle.Phase);
            Assert.AreEqual(PlacementResult.GameOver, battle.TryPlace(TowerKind.Wall, C(1, 0)));
            Assert.IsFalse(battle.StartNextWave());
        }

        [Test]
        public void MazeWallsLengthenTheRouteAndDelayEnemies()
        {
            var open = new Battle(Corridor(500), BalanceData.CreateDefault());
            var walled = new Battle(Corridor(500), BalanceData.CreateDefault());
            var before = walled.Flow.Distance(walled.Map.Spawns[0]);
            Assert.AreEqual(PlacementResult.Ok, walled.TryPlace(TowerKind.Wall, C(1, 0)));
            Assert.AreEqual(PlacementResult.Ok, walled.TryPlace(TowerKind.Wall, C(1, 1)));
            Assert.AreEqual(PlacementResult.Ok, walled.TryPlace(TowerKind.Wall, C(4, 2)));
            Assert.AreEqual(PlacementResult.Ok, walled.TryPlace(TowerKind.Wall, C(4, 1)));

            Assert.Greater(walled.Flow.Distance(walled.Map.Spawns[0]), open.Flow.Distance(open.Map.Spawns[0]));
            Assert.Greater(walled.Flow.Distance(walled.Map.Spawns[0]), before);
        }

        [Test]
        public void EnemiesRerouteWhenAWallIsBuiltMidWave()
        {
            var level = new LevelDef(
                "Reroute",
                new[] { "S......B", "........", "........" },
                500,
                10,
                5f,
                new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 0) });
            var battle = new Battle(level, BalanceData.CreateDefault());
            battle.StartNextWave();
            Run(battle, 2.5f);
            Assert.AreEqual(1, battle.Enemies.Count);

            // Wall off the rest of the top row and middle row ahead of the enemy; only the bottom row stays open.
            var enemyX = battle.Enemies[0].Target.X;
            for (var x = enemyX + 1; x <= 5; x++)
            {
                battle.TryPlace(TowerKind.Wall, C(x, 2));
                battle.TryPlace(TowerKind.Wall, C(x, 1));
            }

            Run(battle, 30f);

            Assert.AreEqual(1, battle.Leaks, "enemy still reaches the base via the open lane");
        }
    }
}
