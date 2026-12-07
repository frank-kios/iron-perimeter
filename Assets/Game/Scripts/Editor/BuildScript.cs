using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IronPerimeter.EditorTools
{
    /// <summary>
    /// Android debug build entry points.
    /// Menu: Iron Perimeter > Build Android Debug APK.
    /// Batch: Unity -batchmode -nographics -quit -projectPath . -executeMethod IronPerimeter.EditorTools.BuildScript.BuildAndroidDebug
    /// Optional args: -buildOutput path/to/IronPerimeter.apk  -buildVersionCode 12
    /// tools/build-android.ps1 wraps this for Windows. Both write Builds/logs/last-build-summary.txt.
    /// </summary>
    public static class BuildScript
    {
        public const string DefaultOutput = "Builds/Android/IronPerimeter-debug.apk";
        private const string SummaryPath = "Builds/logs/last-build-summary.txt";
        private const int MaxErrorsInSummary = 25;

        [MenuItem("Iron Perimeter/Build Android Debug APK")]
        public static void BuildFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Iron Perimeter", "Stop Play mode before building.", "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Build Android Debug APK",
                    "This switches the editor to the Android platform (the first time takes a few minutes) and builds "
                    + DefaultOutput + ". Unity will be busy until it finishes.",
                    "Build",
                    "Cancel"))
            {
                return;
            }

            var ok = Build(DefaultOutput, null, out var summary);
            EditorUtility.DisplayDialog(
                ok ? "Build succeeded" : "Build FAILED",
                summary + "\n\nA copy of this text is in " + SummaryPath + " (send it back if the build failed).",
                "OK");
            if (ok)
            {
                EditorUtility.RevealInFinder(Path.GetFullPath(DefaultOutput));
            }
        }

        [MenuItem("Iron Perimeter/Open Build Logs Folder")]
        public static void OpenLogsFolder()
        {
            var dir = Path.GetFullPath("Builds/logs");
            Directory.CreateDirectory(dir);
            EditorUtility.RevealInFinder(dir);
        }

        /// <summary>Batch-mode entry point. Exits the editor with code 1 on failure.</summary>
        public static void BuildAndroidDebug()
        {
            int? versionCode = int.TryParse(GetArg("-buildVersionCode"), out var parsed) ? parsed : (int?)null;
            var ok = Build(GetArg("-buildOutput") ?? DefaultOutput, versionCode, out var summary);
            Debug.Log(summary);
            if (!ok)
            {
                EditorApplication.Exit(1);
            }
        }

        public static bool Build(string output, int? versionCode, out string summary)
        {
            var errors = new List<string>();
            void Capture(string condition, string stackTrace, LogType type)
            {
                if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    && errors.Count < MaxErrorsInSummary
                    && !errors.Contains(condition))
                {
                    errors.Add(condition);
                }
            }

            Application.logMessageReceived += Capture;
            var ok = false;
            var text = new StringBuilder();
            try
            {
                var fullOutput = Path.GetFullPath(output);
                Directory.CreateDirectory(Path.GetDirectoryName(fullOutput) ?? ".");

                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
                EditorUserBuildSettings.development = true;
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                if (versionCode.HasValue)
                {
                    PlayerSettings.Android.bundleVersionCode = versionCode.Value;
                }

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0)
                {
                    throw new InvalidOperationException("No enabled scenes in EditorBuildSettings (File > Build Profiles).");
                }

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = fullOutput,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development,
                });

                ok = report.summary.result == BuildResult.Succeeded;
                text.AppendLine("Build result: " + report.summary.result);
                text.AppendLine("Output: " + fullOutput);
                text.AppendLine("Size: " + (report.summary.totalSize / (1024 * 1024)) + " MB, time " + report.summary.totalTime.ToString(@"mm\:ss"));
                text.AppendLine("Errors: " + report.summary.totalErrors + ", warnings: " + report.summary.totalWarnings);
                foreach (var step in report.steps)
                {
                    foreach (var message in step.messages.Where(m => m.type == LogType.Error || m.type == LogType.Exception))
                    {
                        if (errors.Count < MaxErrorsInSummary && !errors.Contains(message.content))
                        {
                            errors.Add(message.content);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                text.AppendLine("Build result: Exception");
                errors.Insert(0, e.GetType().Name + ": " + e.Message);
            }
            finally
            {
                Application.logMessageReceived -= Capture;
            }

            text.AppendLine("Unity " + Application.unityVersion);
            if (errors.Count > 0)
            {
                text.AppendLine("First errors:");
                foreach (var error in errors)
                {
                    text.AppendLine(" - " + FirstLines(error, 6));
                }
            }

            summary = text.ToString().TrimEnd();
            WriteSummary(summary);
            return ok;
        }

        private static string FirstLines(string value, int count)
        {
            var lines = value.Replace("\r", string.Empty).Split('\n');
            return string.Join("\n   ", lines.Take(count));
        }

        private static void WriteSummary(string summary)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(SummaryPath)) ?? ".");
                File.WriteAllText(SummaryPath, summary + Environment.NewLine);
            }
            catch (IOException e)
            {
                Debug.LogWarning("Could not write " + SummaryPath + ": " + e.Message);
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
