using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IronPerimeter.EditorTools
{
    /// <summary>
    /// Headless build entry points. Local usage:
    /// Unity -batchmode -nographics -quit -projectPath . -executeMethod IronPerimeter.EditorTools.BuildScript.BuildAndroidDebug
    /// Optional args: -buildOutput path/to/IronPerimeter.apk  -buildVersionCode 12
    /// CI uses the GameCI builder action instead; this exists so agents and the user can build locally.
    /// </summary>
    public static class BuildScript
    {
        private const string DefaultOutput = "Builds/Android/IronPerimeter-debug.apk";

        public static void BuildAndroidDebug()
        {
            var output = GetArg("-buildOutput") ?? DefaultOutput;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)) ?? ".");

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.development = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            if (int.TryParse(GetArg("-buildVersionCode"), out var versionCode))
            {
                PlayerSettings.Android.bundleVersionCode = versionCode;
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes in EditorBuildSettings.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.StrictMode,
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Build result: " + report.summary.result + ", size " + report.summary.totalSize + " bytes, output " + output);
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        private static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }

            return null;
        }
    }
}
