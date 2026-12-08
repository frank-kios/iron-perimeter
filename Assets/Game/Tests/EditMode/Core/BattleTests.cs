using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class BattleTests
    {
        private static Vec2 V(float x, float y) => new Vec2(x, y);

        /// <summary>Straight 10-unit road along y = 1 with slots above it (0, 1) and below it (2).</summary>
        private static StageDef Corridor(int gold, params WaveGroup[] groups) => new StageDef(
            "Test",
            12,
            4,
            new[] { new[] { V(0f, 1f), V(10f, 1f) } },
            new[] { V(3f, 2.2f), V(6f, 2.2f), V(4.5f, 0f) },
            gold,
            10,
            5f,
            1f,
            new[] { new WaveDef(groups, 0) });

        private static void Run(Battle battle, float seconds)
        {
            for (var t = 0f; t < seconds; t += 0.05f)
            {
                battle.Tick(0.05f);
            }
        }

        private static Battle NewBattle(int gold, params WaveGroup[] groups) => new Battle(Corridor(gold, groups), BalanceData.CreateDefault());

        // ---------------------------------------------------------------- slots

        [Test]
        public void BuildSpendsGoldAndOccupiesTheSlot()
        {
            var battle = NewBattle(100);

            Assert.AreEqual(ActionResult.Ok, battle.TryBuild(0, TowerKind.MachineGun));

            Assert.AreEqual(40, battle.Economy.Gold);
            var tower = battle.TowerInSlot(0);
            Assert.IsNotNull(tower);
            Assert.AreEqual(1, tower.Level);
            Assert.AreEqual(60, tower.Invested);
            Assert.AreEqual(3f, tower.X, 1e-4f);
            Assert.IsFalse(battle.Slots[0].IsEmpty);
            Assert.IsTrue(battle.Slots[1].IsEmpty);
        }

        [Test]
        public void OccupiedSlotRejectsAnotherBuildWithoutChargingGold()
        {
            var battle = NewBattle(500);
            battle.TryBuild(0, TowerKind.MachineGun);
            var gold = battle.Economy.Gold;

            Assert.AreEqual(ActionResult.SlotOccupied, battle.TryBuild(0, TowerKind.Sniper));

            Assert.AreEqual(gold, battle.Economy.Gold);
            Assert.AreEqual(TowerKind.MachineGun, battle.TowerInSlot(0).Kind);
            Assert.AreEqual(1, battle.Towers.Count);
        }

        [Test]
        public void InvalidSlotIndicesAreRejected()
        {
            var battle = NewBattle(500);

            Assert.AreEqual(ActionResult.InvalidSlot, battle.TryBuild(-1, TowerKind.MachineGun));
            Assert.AreEqual(ActionResult.InvalidSlot, battle.TryBuild(3, TowerKind.MachineGun));
            Assert.AreEqual(ActionResult.InvalidSlot, battle.TryUpgrade(99));
            Assert.AreEqual(ActionResult.InvalidSlot, battle.Sell(-5));
            Assert.AreEqual(ActionResult.InvalidSlot, battle.TrySwap(7, TowerKind.Sniper));
        }

        [Test]
        public void BuildFailsWithoutGold()
        {
            var battle = NewBattle(50);

            Assert.AreEqual(ActionResult.NotEnoughGold, battle.TryBuild(0, TowerKind.MachineGun));

            Assert.AreEqual(50, battle.Economy.Gold);
            Assert.IsNull(battle.TowerInSlot(0));
        }

        [Test]
        public void StageWithSlotOnThePathIsRejected()
        {
            var stage = new StageDef(
                "Bad",
                12,
                4,
                new[] { new[] { V(0f, 1f), V(10f, 1f) } },
                new[] { V(5f, 1.2f) },
                100,
                10,
                5f,
                1f,
                new[] { new WaveDef(new WaveGroup[0], 0) });

            Assert.Throws<System.ArgumentException>(() => new Battle(stage, BalanceData.CreateDefault()));
        }

        // ---------------------------------------------------------------- upgrade

        [Test]
        public void UpgradeRaisesLevelStatsAndInvestment()
        {
            var battle = NewBattle(1000);
            battle.TryBuild(0, TowerKind.Sniper);
            var before = battle.TowerInSlot(0).Stats;

            Assert.AreEqual(ActionResult.Ok, battle.TryUpgrade(0));

            var tower = battle.TowerInSlot(0);
            Assert.AreEqual(2, tower.Level);
            Assert.Greater(tower.Stats.Damage, before.Damage);
            Assert.GreaterOrEqual(tower.Stats.Range, before.Range);
            Assert.AreEqual(1000 - 120 - 100, battle.Economy.Gold);
            Assert.AreEqual(220, tower.Invested);
        }

        [Test]
        public void TowersUpgradeToLevelThreeThenStop()
        {
            var battle = NewBattle(2000);
            battle.TryBuild(0, TowerKind.MachineGun);

            Assert.AreEqual(ActionResult.Ok, battle.TryUpgrade(0));
            Assert.AreEqual(ActionResult.Ok, battle.TryUpgrade(0));
            var gold = battle.Economy.Gold;

            Assert.AreEqual(3, battle.TowerInSlot(0).Level);
            Assert.AreEqual(ActionResult.MaxLevel, battle.TryUpgrade(0));
            Assert.AreEqual(gold, battle.Economy.Gold);
            Assert.AreEqual(3, battle.Balance.MaxLevel);
        }

        [Test]
        public void EveryKindGrowsStrongerAtEachLevel()
        {
            var balance = BalanceData.CreateDefault();
            foreach (TowerKind kind in System.Enum.GetValues(typeof(TowerKind)))
            {
                for (var level = 1; level < balance.MaxLevel; level++)
                {
                    var a = balance.Tower(kind, level);
                    var b = balance.Tower(kind, level + 1);
                    Assert.Greater(b.DamagePerSecond, a.DamagePerSecond, kind + " level " + (level + 1) + " must out-damage level " + level);
                    Assert.GreaterOrEqual(b.Range, a.Range, kind + " range must not shrink");
                    Assert.Greater(b.Cost, 0);
                }
            }
        }

        [Test]
        public void UpgradeNeedsGoldAndAnOccupiedSlot()
        {
            var battle = NewBattle(130);

            Assert.AreEqual(ActionResult.SlotEmpty, battle.TryUpgrade(0));
            battle.TryBuild(0, TowerKind.Sniper);
            Assert.AreEqual(ActionResult.NotEnoughGold, battle.TryUpgrade(0));

            Assert.AreEqual(1, battle.TowerInSlot(0).Level);
            Assert.AreEqual(10, battle.Economy.Gold);
        }

        // ---------------------------------------------------------------- swap and sell

        [Test]
        public void SwapRefundsSeventyPercentOfInvestmentThenRebuildsAtLevelOne()
        {
            var battle = NewBattle(1000);
            battle.TryBuild(0, TowerKind.MachineGun);
            battle.TryUpgrade(0);
            Assert.AreEqual(110, battle.TowerInSlot(0).Invested);
            var gold = battle.Economy.Gold;

            Assert.AreEqual(ActionResult.Ok, battle.TrySwap(0, TowerKind.Mortar));

            // +floor(110 * 0.7) = 77 refund, -140 new mortar.
            Assert.AreEqual(gold + 77 - 140, battle.Economy.Gold);
            var tower = battle.TowerInSlot(0);
            Assert.AreEqual(TowerKind.Mortar, tower.Kind);
            Assert.AreEqual(1, tower.Level);
            Assert.AreEqual(140, tower.Invested);
            Assert.AreEqual(1, battle.Towers.Count);
        }

        [Test]
        public void SwapIsRefusedWhenRefundPlusGoldCannotPayTheNewTower()
        {
            var battle = NewBattle(70);
            battle.TryBuild(0, TowerKind.MachineGun);
            var gold = battle.Economy.Gold;

            // refund 42 + 10 gold = 52, sniper costs 120.
            Assert.AreEqual(ActionResult.NotEnoughGold, battle.TrySwap(0, TowerKind.Sniper));

            Assert.AreEqual(gold, battle.Economy.Gold);
            Assert.AreEqual(TowerKind.MachineGun, battle.TowerInSlot(0).Kind);
        }

        [Test]
        public void SwapToTheSameKindOrOnAnEmptySlotIsRejected()
        {
            var battle = NewBattle(500);

            Assert.AreEqual(ActionResult.SlotEmpty, battle.TrySwap(0, TowerKind.Sniper));
            battle.TryBuild(0, TowerKind.Sniper);
            Assert.AreEqual(ActionResult.SameKind, battle.TrySwap(0, TowerKind.Sniper));
        }

        [Test]
        public void SwapNetCostMatchesWhatTheSwapActuallyCharges()
        {
            var battle = NewBattle(1000);
            battle.TryBuild(0, TowerKind.Sniper);
            battle.TryUpgrade(0);
            var net = battle.SwapNetCost(0, TowerKind.MachineGun);
            var gold = battle.Economy.Gold;

            battle.TrySwap(0, TowerKind.MachineGun);

            Assert.AreEqual(gold - net, battle.Economy.Gold);
            Assert.Less(net, 0, "swapping a level-2 sniper to a machine gun pays out");
        }

        [Test]
        public void SellRefundsSeventyPercentAndFreesTheSlot()
        {
            var battle = NewBattle(100);
            battle.TryBuild(0, TowerKind.MachineGun);

            Assert.AreEqual(ActionResult.Ok, battle.Sell(0));

            Assert.AreEqual(40 + 42, battle.Economy.Gold);
            Assert.IsTrue(battle.Slots[0].IsEmpty);
            Assert.AreEqual(0, battle.Towers.Count);
            Assert.AreEqual(ActionResult.SlotEmpty, battle.Sell(0));
            Assert.AreEqual(ActionResult.Ok, battle.TryBuild(0, TowerKind.MachineGun));
        }

        [Test]
        public void SellingAnUpgradedTowerRefundsTheWholeInvestment()
        {
            var battle = NewBattle(1000);
            battle.TryBuild(1, TowerKind.Mortar);
            battle.TryUpgrade(1);
            battle.TryUpgrade(1);
            var gold = battle.Economy.Gold;

            battle.Sell(1);

            Assert.AreEqual(gold + (int)System.Math.Floor((140 + 110 + 200) * 0.7f), battle.Economy.Gold);
        }

        // ---------------------------------------------------------------- path following and combat

        [Test]
        public void EnemiesFollowTheWaypointsAndLeakAtTheEnd()
        {
            var battle = NewBattle(0, new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0));
            battle.StartNextWave();

            Run(battle, 2f);
            Assert.AreEqual(1, battle.Enemies.Count);
            var enemy = battle.Enemies[0];
            Assert.AreEqual(1f, enemy.Y, 1e-4f, "stays on the road");
            Assert.Greater(enemy.X, 1.5f);
            Assert.Less(enemy.X, 3f);
            Assert.AreEqual(1f, enemy.DirX, 1e-4f);

            Run(battle, 12f);
            Assert.AreEqual(0, battle.Enemies.Count);
            Assert.AreEqual(1, battle.Leaks);
            Assert.AreEqual(9, battle.Economy.Lives);
        }

        [Test]
        public void EnemiesTurnCornersAlongThePolyline()
        {
            var stage = new StageDef(
                "Corner",
                12,
                12,
                new[] { new[] { V(0f, 0f), V(4f, 0f), V(4f, 6f) } },
                new[] { V(2f, 2f) },
                0,
                5,
                5f,
                1f,
                new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Jeep, 1, 1f, 0f, 0) }, 0) });
            var battle = new Battle(stage, BalanceData.CreateDefault());
            battle.StartNextWave();

            Run(battle, 2.5f);

            var enemy = battle.Enemies[0];
            Assert.AreEqual(4f, enemy.X, 1e-3f);
            Assert.Greater(enemy.Y, 0.5f);
            Assert.AreEqual(0f, enemy.DirX, 1e-4f);
            Assert.AreEqual(1f, enemy.DirY, 1e-4f);
        }

        [Test]
        public void TowerKillsEnemiesInRangeAndEarnsTheReward()
        {
            var battle = NewBattle(60, new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0));
            battle.TryBuild(0, TowerKind.MachineGun);
            battle.StartNextWave();

            Run(battle, 10f);

            Assert.AreEqual(1, battle.Kills);
            Assert.AreEqual(8, battle.Economy.Gold);
            Assert.AreEqual(0, battle.Leaks);
        }

        [Test]
        public void HigherLevelDealsMoreDamagePerShot()
        {
            var a = NewBattle(1000, new WaveGroup(EnemyKind.Apc, 1, 1f, 0f, 0));
            a.TryBuild(0, TowerKind.Sniper);
            var b = NewBattle(1000, new WaveGroup(EnemyKind.Apc, 1, 1f, 0f, 0));
            b.TryBuild(0, TowerKind.Sniper);
            b.TryUpgrade(0);
            b.TryUpgrade(0);
            a.StartNextWave();
            b.StartNextWave();

            Run(a, 1.5f);
            Run(b, 1.5f);

            Assert.AreEqual(1, a.Enemies.Count);
            Assert.AreEqual(1, b.Enemies.Count);
            Assert.Less(b.Enemies[0].Hp, a.Enemies[0].Hp);
        }

        [Test]
        public void StageHpScaleMakesEnemiesTougher()
        {
            var stage = new StageDef(
                "Tough",
                12,
                4,
                new[] { new[] { V(0f, 1f), V(10f, 1f) } },
                new[] { V(3f, 2.2f) },
                0,
                10,
                5f,
                2f,
                new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 0) });
            var battle = new Battle(stage, BalanceData.CreateDefault());
            battle.StartNextWave();
            battle.Tick(0.05f);

            Assert.AreEqual(240f, battle.Enemies[0].MaxHp, 1e-3f);
        }

        [Test]
        public void MortarShellsHitWhereTheEnemyWillBe()
        {
            var battle = NewBattle(500, new WaveGroup(EnemyKind.Jeep, 1, 1f, 0f, 0));
            battle.TryBuild(1, TowerKind.Mortar);
            battle.StartNextWave();

            Run(battle, 10f);

            Assert.AreEqual(1, battle.Kills, "a fast jeep is hit because shells lead the target along the path");
        }

        [Test]
        public void MultiplePathsSpawnOnTheirOwnRoad()
        {
            var stage = new StageDef(
                "Twin",
                12,
                12,
                new[] { new[] { V(0f, 0f), V(10f, 0f) }, new[] { V(0f, 8f), V(10f, 8f) } },
                new[] { V(5f, 4f) },
                0,
                5,
                5f,
                1f,
                new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0), new WaveGroup(EnemyKind.Infantry, 1, 1f, 0.5f, 1) }, 0) });
            var battle = new Battle(stage, BalanceData.CreateDefault());
            battle.StartNextWave();

            Run(battle, 3f);

            Assert.AreEqual(2, battle.Enemies.Count);
            var ys = new[] { battle.Enemies[0].Y, battle.Enemies[1].Y };
            System.Array.Sort(ys);
            Assert.AreEqual(0f, ys[0], 1e-4f);
            Assert.AreEqual(8f, ys[1], 1e-4f);
        }

        [Test]
        public void LosingAllLivesEndsTheBattle()
        {
            var stage = new StageDef(
                "Fragile",
                12,
                4,
                new[] { new[] { V(0f, 1f), V(3f, 1f) } },
                new[] { V(1.5f, 2.5f) },
                0,
                1,
                5f,
                1f,
                new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Jeep, 3, 0.2f, 0f, 0) }, 0) });
            var battle = new Battle(stage, BalanceData.CreateDefault());
            battle.StartNextWave();

            Run(battle, 10f);

            Assert.AreEqual(BattlePhase.Lost, battle.Phase);
            Assert.AreEqual(ActionResult.GameOver, battle.TryBuild(0, TowerKind.MachineGun));
        }

        [Test]
        public void ClearingEveryWaveWinsWithStarsBasedOnLives()
        {
            var battle = NewBattle(60, new WaveGroup(EnemyKind.Infantry, 2, 1f, 0f, 0));
            battle.TryBuild(0, TowerKind.MachineGun);
            battle.StartNextWave();

            Run(battle, 20f);

            Assert.AreEqual(BattlePhase.Won, battle.Phase);
            Assert.AreEqual(3, battle.Stars);
        }

        [Test]
        public void EarlyWaveCallPaysARemainingCountdownBonus()
        {
            var stage = new StageDef(
                "Two",
                12,
                4,
                new[] { new[] { V(0f, 1f), V(10f, 1f) } },
                new[] { V(3f, 2.2f) },
                0,
                10,
                16f,
                1f,
                new[]
                {
                    new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 0),
                    new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 0),
                });
            var battle = new Battle(stage, BalanceData.CreateDefault());
            battle.StartNextWave();
            Run(battle, 2f);
            Assert.AreEqual(WaveState.Countdown, battle.Waves.State);

            Assert.IsTrue(battle.StartNextWave());

            Assert.Greater(battle.Economy.Gold, 5);
        }
    }
}
