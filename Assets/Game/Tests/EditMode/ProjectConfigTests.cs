using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronPerimeter.Tests
{
    public class ProjectConfigTests
    {
        [Test]
        public void UniversalRenderPipelineIsActive()
        {
            Assert.IsNotNull(GraphicsSettings.defaultRenderPipeline, "URP asset must be assigned in Graphics settings.");
            StringAssert.Contains("Universal", GraphicsSettings.defaultRenderPipeline.GetType().Name);
        }

        [Test]
        public void BootSceneIsFirstEnabledBuildScene()
        {
            Assert.Greater(EditorBuildSettings.scenes.Length, 0);
            StringAssert.EndsWith("Boot.unity", EditorBuildSettings.scenes[0].path);
        }

        [Test]
        public void AndroidIsConfiguredForArm64Il2Cpp()
        {
            Assert.AreEqual(
                ScriptingImplementation.IL2CPP,
                PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android));
            Assert.AreEqual(AndroidArchitecture.ARM64, PlayerSettings.Android.targetArchitectures);
            Assert.AreEqual("com.ironperimeter.game", PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android));
        }
    }
}
