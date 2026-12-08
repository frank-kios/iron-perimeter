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
        private string _savedProgress;

        [SetUp]
        public void SaveProgress()
        {
            _savedProgress = PlayerPrefs.GetString(ProgressStore.Key, string.Empty);
            ProgressStore.Reset();
        }

        [TearDown]
        public void RestoreProgress()
        {
            PlayerPrefs.SetString(ProgressStore.Key, _savedProgress);
            PlayerPrefs.Save();
        }

        private static IEnumerator LoadBoot()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator BootSceneShowsStageSelectFirst()
        {
            yield return LoadBoot();

            var bootstrap = Object.FindFirstObjectByType<Bootstrap>();
            Assert.IsNotNull(bootstrap);
            Assert.IsNotNull(bootstrap.Game);
            Assert.IsFalse(bootstrap.Game.InBattle);
            Assert.GreaterOrEqual(bootstrap.Game.Stages.Length, 5);
            Assert.IsNotNull(GameObject.Find("GameCanvas"));
            Assert.IsNotNull(GameObject.Find("StageSelect"));
            Assert.IsNotNull(Camera.main);
        }

        [UnityTest]
        public IEnumerator LockedStagesCannotStartButFirstStageBuildsFlatBoard()
        {
            yield return LoadBoot();

            var game = Object.FindFirstObjectByType<Bootstrap>().Game;
            Assert.IsFalse(game.StartStage(1), "stage 2 is locked on a fresh save");
            Assert.IsTrue(game.StartStage(0));
            yield return null;

            Assert.IsTrue(game.InBattle);
            Assert.AreEqual(game.Stages[0].Width, game.Space.Width);
            Assert.AreEqual(game.Stages[0].Height, game.Space.Height);
            Assert.IsNotNull(GameObject.Find("Map"));
                        var boardRenderers = GameObject.Find("Map").GetComponentsInChildren<MeshRenderer>();
            Assert.Greater(boardRenderers.Length, 3, "ground, road, pads, markers");
            foreach (var renderer in boardRenderers)
            {
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode, "board casts no shadows");
                Assert.Less(renderer.bounds.size.y, 0.2f, renderer.name + " is flat");
            }

            Assert.AreEqual(90f, Camera.main.transform.eulerAngles.x, 0.01f, "fixed top-down camera");

            var viewport = game.CameraRig.Viewport;
            Assert.Greater(viewport.width, 0.4f);
            Assert.Greater(viewport.height, 0.3f);
        }

        [UnityTest]
        public IEnumerator PlayerCanBuildUpgradeSwapAndSellOnASlot()
        {
            yield return LoadBoot();

            var game = Object.FindFirstObjectByType<Bootstrap>().Game;
            game.StartStage(0);
            yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>());

            var session = game.Session;
            session.TapSlot(0);
            Assert.AreEqual(SessionMode.SlotSelected, session.Mode);
            Assert.AreEqual(ActionResult.Ok, session.Build(TowerKind.MachineGun));
            yield return null;
            yield return null;
            Assert.AreEqual(1, game.BattleView.ActiveTowerViews);

            Assert.AreEqual(ActionResult.Ok, session.Upgrade());
            Assert.AreEqual(2, game.Battle.TowerInSlot(0).Level);

            session.OpenSwapMenu();
            Assert.AreEqual(ActionResult.Ok, session.Swap(TowerKind.Sniper));
            yield return null;
            yield return null;
            Assert.AreEqual(TowerKind.Sniper, game.Battle.TowerInSlot(0).Kind);
            Assert.AreEqual(1, game.BattleView.ActiveTowerViews);

            Assert.AreEqual(ActionResult.Ok, session.Sell());
            yield return null;
            yield return null;
            Assert.AreEqual(0, game.BattleView.ActiveTowerViews);
            Assert.IsTrue(game.Battle.Slots[0].IsEmpty);
        }

        [UnityTest]
        public IEnumerator AutopilotClearsStageOneAndUnlocksStageTwo()
        {
            yield return LoadBoot();

            var game = Object.FindFirstObjectByType<Bootstrap>().Game;
            game.StartStage(0);
            game.AutopilotEnabled = true;
            game.SpeedMultiplier = 3;
            Application.targetFrameRate = 1000;

            var deadline = Time.realtimeSinceStartup + 120f;
            var sawEnemyView = false;
            while (Time.realtimeSinceStartup < deadline && game.Battle.Phase == BattlePhase.Playing)
            {
                sawEnemyView |= game.BattleView.ActiveEnemyViews > 0;
                yield return null;
            }

            Assert.IsTrue(sawEnemyView, "enemy views should be spawned");
            Assert.AreEqual(BattlePhase.Won, game.Battle.Phase, "autopilot should win stage 1");
            yield return null;
            Assert.IsTrue(game.Progress.IsCleared(0));
            Assert.IsTrue(game.Progress.IsUnlocked(1));
            Assert.IsTrue(game.UnlockedNextStage);
            Assert.AreEqual(game.Progress.Serialize(), PlayerPrefs.GetString(ProgressStore.Key), "progress is saved locally");

            game.ExitToMenu();
            yield return null;
            Assert.IsFalse(game.InBattle);
        }
    }
}
