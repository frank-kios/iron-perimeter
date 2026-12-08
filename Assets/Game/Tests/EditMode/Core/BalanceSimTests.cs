using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    /// <summary>Headless balance gates for the shipped campaign. Adjust numbers deliberately and update the expectations.</summary>
    public class BalanceSimTests
    {
        private static readonly StageDef[] Stages = StageLibrary.CreateDefaults();

        private static SimResult Play(int stage, GreedyBot bot) =>
            HeadlessSim.Run(Stages[stage], BalanceData.CreateDefault(), bot);

        [Test]
        public void PlayerWhoBuildsNothingLosesEveryStage()
        {
            for (var i = 0; i < Stages.Length; i++)
            {
                var result = Play(i, new GreedyBot());
                Assert.IsFalse(result.Won, Stages[i].Name);
                Assert.AreEqual(0, result.LivesLeft, Stages[i].Name);
            }
        }

        [Test]
        public void BotClearsTheFirstStageComfortably()
        {
            var result = Play(0, GreedyBot.Default());

            Assert.IsTrue(result.Won);
            Assert.GreaterOrEqual(result.Stars, 2);
        }

        [Test]
        public void BotCanClearTheWholeCampaign()
        {
            for (var i = 0; i < Stages.Length; i++)
            {
                var result = Play(i, GreedyBot.Default());
                Assert.IsTrue(result.Won, Stages[i].Name + " should be winnable by a build-then-upgrade strategy (lives left " + result.LivesLeft + ")");
            }
        }

        [Test]
        public void LaterStagesCostTheBotMoreLives()
        {
            var first = Play(0, GreedyBot.Default());
            var last = Play(Stages.Length - 1, GreedyBot.Default());

            Assert.Less(last.LivesLeft, first.LivesLeft + 1, "the final stage is not easier than the first");
        }

        [Test]
        public void UpgradesMatterOnTheHardestStage()
        {
            var noUpgrades = HeadlessSim.Run(Stages[Stages.Length - 1], BalanceData.CreateDefault(), new GreedyBot(), 1800f);
            var withUpgrades = Play(Stages.Length - 1, GreedyBot.Default());

            Assert.IsFalse(noUpgrades.Won);
            Assert.IsTrue(withUpgrades.Won);
        }

        [Test]
        public void MachineGunsAloneAreNotEnoughOnTheLastStage()
        {
            var bot = new GreedyBot(
                TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.MachineGun,
                TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.MachineGun,
                TowerKind.MachineGun, TowerKind.MachineGun);

            var result = Play(Stages.Length - 1, bot);

            Assert.Less(result.Stars, 3, "armored APCs ask for sniper/mortar counters");
        }

        [Test]
        public void SimulationIsDeterministic()
        {
            var a = Play(2, GreedyBot.Default());
            var b = Play(2, GreedyBot.Default());

            Assert.AreEqual(a.LivesLeft, b.LivesLeft);
            Assert.AreEqual(a.Kills, b.Kills);
            Assert.AreEqual(a.SecondsElapsed, b.SecondsElapsed, 1e-4f);
        }
    }
}
