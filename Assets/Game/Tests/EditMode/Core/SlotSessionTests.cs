using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class SlotSessionTests
    {
        private static Vec2 V(float x, float y) => new Vec2(x, y);

        private static Battle NewBattle(int gold) => new Battle(
            new StageDef(
                "Test",
                12,
                4,
                new[] { new[] { V(0f, 1f), V(10f, 1f) } },
                new[] { V(3f, 2.2f), V(6f, 2.2f) },
                gold,
                10,
                5f,
                1f,
                new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 0) }),
            BalanceData.CreateDefault());

        [Test]
        public void TappingEmptySlotOpensTheBuildMenu()
        {
            var battle = NewBattle(500);
            var session = new SlotSession(battle);

            session.TapSlot(1);

            Assert.AreEqual(SessionMode.SlotSelected, session.Mode);
            Assert.AreEqual(1, session.Slot);
        }

        [Test]
        public void BuildingMovesToTheTowerMenuOfThatSlot()
        {
            var battle = NewBattle(500);
            var session = new SlotSession(battle);
            session.TapSlot(0);

            Assert.AreEqual(ActionResult.Ok, session.Build(TowerKind.Sniper));

            Assert.AreEqual(SessionMode.TowerSelected, session.Mode);
            Assert.AreEqual(TowerKind.Sniper, session.SelectedTower.Kind);
        }

        [Test]
        public void TappingABuiltSlotSelectsItsTower()
        {
            var battle = NewBattle(500);
            battle.TryBuild(1, TowerKind.Mortar);
            var session = new SlotSession(battle);

            session.TapSlot(1);

            Assert.AreEqual(SessionMode.TowerSelected, session.Mode);
            Assert.AreEqual(TowerKind.Mortar, session.SelectedTower.Kind);
        }

        [Test]
        public void TappingTheSelectedSlotAgainOrTheVoidDeselects()
        {
            var session = new SlotSession(NewBattle(500));
            session.TapSlot(0);
            session.TapSlot(0);
            Assert.AreEqual(SessionMode.Idle, session.Mode);

            session.TapSlot(1);
            session.TapSlot(-1);
            Assert.AreEqual(SessionMode.Idle, session.Mode);
            Assert.AreEqual(-1, session.Slot);
        }

        [Test]
        public void FailedBuildKeepsTheMenuOpen()
        {
            var session = new SlotSession(NewBattle(50));
            session.TapSlot(0);

            Assert.AreEqual(ActionResult.NotEnoughGold, session.Build(TowerKind.MachineGun));

            Assert.AreEqual(SessionMode.SlotSelected, session.Mode);
        }

        [Test]
        public void UpgradeAndSwapGoThroughTheSession()
        {
            var battle = NewBattle(1000);
            var session = new SlotSession(battle);
            session.TapSlot(0);
            session.Build(TowerKind.MachineGun);

            Assert.AreEqual(ActionResult.Ok, session.Upgrade());
            Assert.AreEqual(2, session.SelectedTower.Level);

            session.OpenSwapMenu();
            Assert.AreEqual(SessionMode.SwapMenu, session.Mode);
            Assert.AreEqual(ActionResult.Ok, session.Swap(TowerKind.Sniper));
            Assert.AreEqual(SessionMode.TowerSelected, session.Mode);
            Assert.AreEqual(TowerKind.Sniper, session.SelectedTower.Kind);
            Assert.AreEqual(1, session.SelectedTower.Level);
        }

        [Test]
        public void SwapMenuCanBeClosedWithoutChanges()
        {
            var battle = NewBattle(1000);
            battle.TryBuild(0, TowerKind.MachineGun);
            var session = new SlotSession(battle);
            session.TapSlot(0);
            session.OpenSwapMenu();

            session.CloseSwapMenu();

            Assert.AreEqual(SessionMode.TowerSelected, session.Mode);
            Assert.AreEqual(TowerKind.MachineGun, battle.TowerInSlot(0).Kind);
        }

        [Test]
        public void SellFreesTheSlotAndReturnsToTheBuildMenu()
        {
            var battle = NewBattle(500);
            battle.TryBuild(0, TowerKind.MachineGun);
            var session = new SlotSession(battle);
            session.TapSlot(0);

            Assert.AreEqual(ActionResult.Ok, session.Sell());

            Assert.AreEqual(SessionMode.SlotSelected, session.Mode);
            Assert.IsTrue(battle.Slots[0].IsEmpty);
        }

        [Test]
        public void ActionsInTheWrongModeAreRefused()
        {
            var session = new SlotSession(NewBattle(500));

            Assert.AreNotEqual(ActionResult.Ok, session.Build(TowerKind.MachineGun));
            Assert.AreNotEqual(ActionResult.Ok, session.Upgrade());
            Assert.AreNotEqual(ActionResult.Ok, session.Sell());
            Assert.AreNotEqual(ActionResult.Ok, session.Swap(TowerKind.Sniper));
        }

        [Test]
        public void TargetModeCyclesBetweenFirstAndStrongest()
        {
            var battle = NewBattle(500);
            battle.TryBuild(0, TowerKind.MachineGun);
            var session = new SlotSession(battle);
            session.TapSlot(0);

            session.CycleTargetMode();
            Assert.AreEqual(TargetMode.Strongest, session.SelectedTower.Mode);
            session.CycleTargetMode();
            Assert.AreEqual(TargetMode.First, session.SelectedTower.Mode);
        }

        [Test]
        public void ValidateFollowsExternalChangesAndEndsWithTheBattle()
        {
            var battle = NewBattle(500);
            var session = new SlotSession(battle);
            session.TapSlot(0);

            battle.TryBuild(0, TowerKind.MachineGun);
            session.Validate();
            Assert.AreEqual(SessionMode.TowerSelected, session.Mode);

            battle.Sell(0);
            session.Validate();
            Assert.AreEqual(SessionMode.SlotSelected, session.Mode);
        }
    }
}
