using System.Collections;
using IronPerimeter.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IronPerimeter.Tests
{
    public class BootSceneSmokeTests
    {
        [UnityTest]
        public IEnumerator BootSceneBuildsPlaceholderWorld()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return null;
            yield return null;

            Assert.IsNotNull(Object.FindFirstObjectByType<Bootstrap>());
            Assert.IsNotNull(GameObject.Find("PlaceholderGrid"));
            Assert.AreEqual(120, GameObject.Find("PlaceholderGrid").transform.childCount);
            Assert.IsNotNull(Camera.main);
        }
    }
}
