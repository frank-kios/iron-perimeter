using System.Collections;
using IronPerimeter.Core;
using IronPerimeter.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IronPerimeter.Tests
{
    public class BootSceneSmokeTests
    {
        private static IEnumerator LoadBoot()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator BootSceneStartsBattleWithMap()
        {
            yield return LoadBoot();

            var bootstrap = Object.FindFirstObjectByType<Bootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsNotNull(bootstrap.Game);
            Assert.IsNotNull(bootstrap.Game.Battle);
            Assert.AreEqual(10, bootstrap.Game.Space.Width);
            Assert.AreEqual(12, bootstrap.Game.Space.Height);
            Assert.IsNotNull(GameObject.Find("Map"));
            Assert.IsNotNull(Camera.main);
        }

        [UnityTest]
        public IEnumerator AutopilotBuildsTowersAndKillsEnemies()
        {
            yield return LoadBoot();

            var game = Object.FindFirstObjectByType<Bootstrap>().Game;
            game.AutopilotEnabled = true;
            Application.targetFrameRate = 1000;

            var deadline = Time.realtimeSinceStartup + 90f;
            var sawEnemyView = false;
            while (Time.realtimeSinceStartup < deadline && game.Battle.Phase == BattlePhase.Playing)
            {
                sawEnemyView |= game.BattleView.ActiveEnemyViews > 0;
                if (game.Battle.Kills >= 5 && sawEnemyView)
                {
                    break;
                }

                yield return null;
            }

            Assert.Greater(game.Battle.Towers.Count, 0, "autopilot should build towers");
            Assert.AreEqual(game.Battle.Towers.Count, game.BattleView.ActiveTowerViews);
            Assert.GreaterOrEqual(game.Battle.Kills, 5, "towers should kill enemies");
            Assert.IsTrue(sawEnemyView, "enemy views should be spawned");
        }

        [UnityTest]
        public IEnumerator PlayerPlacementCreatesTowerViewAndUi()
        {
            yield return LoadBoot();

            var game = Object.FindFirstObjectByType<Bootstrap>().Game;
            Assert.IsNotNull(Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>());
            Assert.IsNotNull(GameObject.Find("GameCanvas"));

            var session = game.Session;
            session.BeginPlacing(TowerKind.MachineGun);
            session.TapCell(new GridCoord(3, 6));
            yield return null;
            Assert.IsTrue(session.CanConfirm);
            Assert.AreEqual(PlacementResult.Ok, session.Confirm());
            yield return null;
            yield return null;

            Assert.AreEqual(1, game.Battle.Towers.Count);
            Assert.AreEqual(1, game.BattleView.ActiveTowerViews);

            var viewport = game.CameraRig.Viewport;
            Assert.Greater(viewport.width, 0.4f);
            Assert.Greater(viewport.height, 0.3f);
        }
    }
}
