using System.Collections.Generic;
using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class WaveControllerTests
    {
        private static WaveDef[] TwoWaves() => new[]
        {
            new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 3, 1f, 0f, 0) }, 5),
            new WaveDef(new[] { new WaveGroup(EnemyKind.Jeep, 2, 0.5f, 0f, 0), new WaveGroup(EnemyKind.Apc, 1, 1f, 2f, 0) }, 0),
        };

        private static List<SpawnRequest> Run(WaveController controller, float seconds, int alive, float dt = 0.1f)
        {
            var spawns = new List<SpawnRequest>();
            for (var t = 0f; t < seconds - 1e-4f; t += dt)
            {
                controller.Tick(dt, alive, spawns);
            }

            return spawns;
        }

        [Test]
        public void StartsIdleAndWaitsForThePlayer()
        {
            var controller = new WaveController(TwoWaves(), 10f);
            Assert.AreEqual(WaveState.Idle, controller.State);
            Assert.IsTrue(controller.CanStartNext);
            Assert.AreEqual(0, Run(controller, 5f, 0).Count);
            Assert.AreEqual(WaveState.Idle, controller.State);
        }

        [Test]
        public void SpawnsGroupsAtTheirIntervals()
        {
            var controller = new WaveController(TwoWaves(), 10f);
            controller.StartNext();

            var spawns = Run(controller, 3.5f, 3);

            Assert.AreEqual(3, spawns.Count);
            Assert.AreEqual(EnemyKind.Infantry, spawns[0].Kind);
            Assert.AreEqual(0, spawns[0].WaveIndex);
            Assert.AreEqual(WaveState.Countdown, controller.State);
        }

        [Test]
        public void CountdownAutoStartsNextWaveAndSecondWaveRespectsGroupDelay()
        {
            var controller = new WaveController(TwoWaves(), 5f);
            controller.StartNext();
            Run(controller, 3.5f, 3);
            Assert.AreEqual(WaveState.Countdown, controller.State);

            var spawns = Run(controller, 15f, 0);

            var jeeps = spawns.FindAll(s => s.Kind == EnemyKind.Jeep).Count;
            var apcs = spawns.FindAll(s => s.Kind == EnemyKind.Apc).Count;
            Assert.AreEqual(2, jeeps);
            Assert.AreEqual(1, apcs);
            Assert.AreEqual(1, spawns[0].WaveIndex);
            Assert.AreEqual(2, controller.WavesStarted);
        }

        [Test]
        public void EarlyCallIsOnlyAllowedInIdleOrCountdown()
        {
            var controller = new WaveController(TwoWaves(), 30f);
            Assert.IsTrue(controller.StartNext());
            Assert.IsFalse(controller.CanStartNext, "cannot overlap waves while spawning");
            Assert.IsFalse(controller.StartNext());

            Run(controller, 3.5f, 3);
            Assert.AreEqual(WaveState.Countdown, controller.State);
            Assert.Greater(controller.CountdownRemaining, 20f);
            Assert.IsTrue(controller.StartNext(), "early call during countdown");
        }

        [Test]
        public void CompletesOnlyAfterLastWaveSpawnedAndFieldIsClear()
        {
            var controller = new WaveController(new[] { new WaveDef(new[] { new WaveGroup(EnemyKind.Infantry, 1, 1f, 0f, 0) }, 0) }, 5f);
            controller.StartNext();

            Run(controller, 2f, 1);
            Assert.AreEqual(WaveState.WaitingClear, controller.State);
            Run(controller, 1f, 1);
            Assert.AreEqual(WaveState.WaitingClear, controller.State);
            Run(controller, 0.2f, 0);
            Assert.AreEqual(WaveState.Completed, controller.State);
        }

        [Test]
        public void EmptyWaveListIsImmediatelyCompleted()
        {
            Assert.AreEqual(WaveState.Completed, new WaveController(new WaveDef[0], 5f).State);
        }
    }
}
