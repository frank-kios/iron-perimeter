using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class BuildSessionTests
    {
        private static GridCoord C(int x, int y) => new GridCoord(x, y);

        private static Battle MakeBattle(int gold = 500) => new Battle(
            new LevelDef("Test", new[] { "S....B", ".....#", "......" }, gold, 10, 5f, new[] { new WaveDef(new WaveGroup[0], 0) }),
            BalanceData.CreateDefault());

        [Test]
        public void PlaceFlowBuildsAndStaysInPlacingMode()
        {
            var battle = MakeBattle();
            var s = new BuildSession(battle);
            s.BeginPlacing(TowerKind.MachineGun);
            Assert.AreEqual(SessionMode.Placing, s.Mode);
            Assert.IsFalse(s.CanConfirm);

            s.TapCell(C(2, 1));
            Assert.IsTrue(s.HasGhost);
            Assert.IsTrue(s.CanConfirm);
            Assert.AreEqual(PlacementResult.Ok, s.Confirm());
            Assert.IsNotNull(battle.TowerAt(C(2, 1)));
            Assert.AreEqual(SessionMode.Placing, s.Mode);
            Assert.IsFalse(s.HasGhost);
        }

        [Test]
        public void GhostOnInvalidCellCannotBeConfirmed()
        {
            var battle = MakeBattle();
            var s = new BuildSession(battle);
            s.BeginPlacing(TowerKind.Wall);
            s.TapCell(C(0, 2));
            Assert.AreEqual(PlacementResult.NotBuildable, s.GhostValidity, "spawn cell");
            Assert.IsFalse(s.CanConfirm);
            Assert.AreNotEqual(PlacementResult.Ok, s.Confirm());
        }

        [Test]
        public void NotEnoughGoldIsReportedLive()
        {
            var battle = MakeBattle(gold: 50);
            var s = new BuildSession(battle);
            s.BeginPlacing(TowerKind.Sniper);
            s.TapCell(C(2, 1));
            Assert.AreEqual(PlacementResult.NotEnoughGold, s.GhostValidity);
        }

        [Test]
        public void ChoosingSameKindAgainCancels()
        {
            var s = new BuildSession(MakeBattle());
            s.BeginPlacing(TowerKind.Mortar);
            s.BeginPlacing(TowerKind.Mortar);
            Assert.AreEqual(SessionMode.Idle, s.Mode);
        }

        [Test]
        public void TapOnTowerSelectsAndSellRefunds()
        {
            var battle = MakeBattle();
            battle.TryPlace(TowerKind.MachineGun, C(2, 1));
            var gold = battle.Economy.Gold;
            var s = new BuildSession(battle);

            s.TapCell(C(2, 1));
            Assert.AreEqual(SessionMode.TowerSelected, s.Mode);
            Assert.IsNotNull(s.SelectedTower);
            Assert.IsTrue(s.SellSelected());
            Assert.AreEqual(SessionMode.Idle, s.Mode);
            Assert.IsNull(battle.TowerAt(C(2, 1)));
            Assert.Greater(battle.Economy.Gold, gold);
        }

        [Test]
        public void TapOnEmptyCellDeselects()
        {
            var battle = MakeBattle();
            battle.TryPlace(TowerKind.MachineGun, C(2, 1));
            var s = new BuildSession(battle);
            s.TapCell(C(2, 1));
            s.TapCell(C(3, 2));
            Assert.AreEqual(SessionMode.Idle, s.Mode);
        }

        [Test]
        public void TargetModeCyclesOnShootersOnly()
        {
            var battle = MakeBattle();
            battle.TryPlace(TowerKind.MachineGun, C(2, 1));
            battle.TryPlace(TowerKind.Wall, C(3, 1));
            var s = new BuildSession(battle);

            s.TapCell(C(2, 1));
            s.CycleTargetMode();
            Assert.AreEqual(TargetMode.Strongest, battle.TowerAt(C(2, 1)).Mode);
            s.CycleTargetMode();
            Assert.AreEqual(TargetMode.First, battle.TowerAt(C(2, 1)).Mode);

            s.TapCell(C(3, 1));
            s.CycleTargetMode();
            Assert.AreEqual(TargetMode.First, battle.TowerAt(C(3, 1)).Mode);
        }

        [Test]
        public void ValidateClearsSelectionWhenTowerIsGone()
        {
            var battle = MakeBattle();
            battle.TryPlace(TowerKind.MachineGun, C(2, 1));
            var s = new BuildSession(battle);
            s.TapCell(C(2, 1));
            battle.Sell(C(2, 1));
            s.Validate();
            Assert.AreEqual(SessionMode.Idle, s.Mode);
        }
    }
}
