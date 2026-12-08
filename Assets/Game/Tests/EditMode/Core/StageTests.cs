using System.Linq;
using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class StageTests
    {
        private static readonly StageDef[] Stages = StageLibrary.CreateDefaults();

        [Test]
        public void CampaignHasAtLeastFiveStagesWithDistinctNames()
        {
            Assert.GreaterOrEqual(Stages.Length, 5);
            Assert.AreEqual(Stages.Length, Stages.Select(s => s.Name).Distinct().Count());
        }

        [Test]
        public void EveryStageIsWellFormed()
        {
            foreach (var stage in Stages)
            {
                var problems = stage.Validate();
                Assert.IsEmpty(problems, stage.Name + ": " + string.Join("; ", problems));
                Assert.GreaterOrEqual(stage.Slots.Length, 6, stage.Name);
                Assert.GreaterOrEqual(stage.Waves.Length, 6, stage.Name);
            }
        }

        [Test]
        public void StagesDifferInPathAndSlotLayout()
        {
            var signatures = Stages
                .Select(s => string.Join("|", s.Paths.Select(p => string.Join(",", p))) + "#" + string.Join(",", s.Slots))
                .Distinct()
                .Count();
            Assert.AreEqual(Stages.Length, signatures);
            Assert.IsTrue(Stages.Any(s => s.Paths.Length > 1), "at least one stage has several enemy paths");
        }

        [Test]
        public void DifficultyRisesAcrossTheCampaign()
        {
            var balance = BalanceData.CreateDefault();
            float TotalHp(StageDef stage)
            {
                var hp = 0f;
                foreach (var wave in stage.Waves)
                {
                    foreach (var group in wave.Groups)
                    {
                        hp += group.Count * balance.Enemy(group.Kind).MaxHp * stage.EnemyHpScale;
                    }
                }

                return hp;
            }

            var first = Stages[0];
            var last = Stages[Stages.Length - 1];
            Assert.Greater(TotalHp(last), TotalHp(first) * 1.5f);
            Assert.Greater(last.EnemyHpScale, first.EnemyHpScale);
            Assert.GreaterOrEqual(Stages[1].EnemyHpScale, first.EnemyHpScale);
        }

        [Test]
        public void EveryStageBuildsABattleThatStartsPlayable()
        {
            foreach (var stage in Stages)
            {
                var battle = new Battle(stage, BalanceData.CreateDefault());
                Assert.AreEqual(BattlePhase.Playing, battle.Phase, stage.Name);
                Assert.AreEqual(stage.Slots.Length, battle.Slots.Count);
                Assert.AreEqual(stage.Paths.Length, battle.Paths.Count);
                Assert.IsTrue(battle.CanStartNextWave);
            }
        }

        [Test]
        public void PathGeometryIsSampledConsistently()
        {
            var path = new EnemyPath(new[] { new Vec2(0f, 0f), new Vec2(3f, 0f), new Vec2(3f, 4f) });

            Assert.AreEqual(7f, path.Length, 1e-4f);
            Assert.AreEqual(new Vec2(1.5f, 0f), path.PositionAt(1.5f));
            path.Sample(5f, out var x, out var y, out var dx, out var dy);
            Assert.AreEqual(3f, x, 1e-4f);
            Assert.AreEqual(2f, y, 1e-4f);
            Assert.AreEqual(0f, dx, 1e-4f);
            Assert.AreEqual(1f, dy, 1e-4f);
            Assert.AreEqual(new Vec2(3f, 4f), path.PositionAt(99f));
            Assert.AreEqual(1f, path.DistanceTo(new Vec2(4f, 2f)), 1e-4f);
        }

        [Test]
        public void DegeneratePathsAreRejected()
        {
            Assert.Throws<System.ArgumentException>(() => new EnemyPath(new[] { new Vec2(0f, 0f) }));
            Assert.Throws<System.ArgumentException>(() => new EnemyPath(new[] { new Vec2(1f, 1f), new Vec2(1f, 1f) }));
        }
    }
}
