using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    /// <summary>Headless balance gates for the prototype level. Adjust numbers deliberately and update the expectations.</summary>
    public class BalanceSimTests
    {
        private static SimResult Play(GreedyBot bot) =>
            HeadlessSim.Run(LevelDef.CreateOutpostAlpha(), BalanceData.CreateDefault(), bot);

        [Test]
        public void PlayerWhoBuildsNothingLoses()
        {
            var result = Play(new GreedyBot());

            Assert.IsFalse(result.Won);
            Assert.AreEqual(0, result.LivesLeft);
        }

        [Test]
        public void ReasonableMixedDefenceWinsWithoutLosingTheRun()
        {
            var result = Play(GreedyBot.Default());

            Assert.IsTrue(result.Won, "mixed defence should clear Outpost Alpha");
            Assert.GreaterOrEqual(result.LivesLeft, 10, "but not trivially: some leaks are allowed, a collapse is not");
            Assert.GreaterOrEqual(result.Kills, 100);
        }

        [Test]
        public void MachineGunsAloneAreNotEnough()
        {
            var bot = new GreedyBot(
                TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.MachineGun,
                TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.MachineGun, TowerKind.MachineGun);

            Assert.IsFalse(Play(bot).Won, "armored APCs require sniper/mortar counters");
        }

        [Test]
        public void SimulationIsDeterministic()
        {
            var a = Play(GreedyBot.Default());
            var b = Play(GreedyBot.Default());

            Assert.AreEqual(a.LivesLeft, b.LivesLeft);
            Assert.AreEqual(a.Kills, b.Kills);
            Assert.AreEqual(a.SecondsElapsed, b.SecondsElapsed, 1e-4f);
        }

        [Test]
        public void PrototypeLevelIsWellFormed()
        {
            var level = LevelDef.CreateOutpostAlpha();
            var map = GridMapParser.Parse(level.Rows);

            Assert.AreEqual(10, map.Width);
            Assert.AreEqual(12, map.Height);
            Assert.AreEqual(8, level.Waves.Length);
            var field = new FlowField(map);
            field.Compute(map);
            Assert.IsTrue(field.IsReachable(map.Spawns[0]));
            Assert.GreaterOrEqual(field.Distance(map.Spawns[0]), 11);
        }
    }
}
