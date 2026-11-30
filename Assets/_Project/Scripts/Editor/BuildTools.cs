using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Batchmode entry point:
    ///   Unity -batchmode -nographics -quit -projectPath . -buildTarget Android
    ///         -executeMethod BuildTools.BuildAndroid [-buildFormat apk|aab] [-outputPath build/PartyRoyale.apk]
    /// Kept in the global namespace wrapper below so the -executeMethod name stays "BuildTools.BuildAndroid".
    /// </summary>
    public static class BuildToolsImpl
    {
        public const string BootstrapScenePath = "Assets/_Project/Scenes/Bootstrap.unity";
        public const string MainScenePath = "Assets/_Project/Scenes/Main.unity";

        /// <summary>The game scene (Main, built by PartyRoyale/Build/UI) or the empty bootstrap scene before it exists.</summary>
        static string GameScene => File.Exists(MainScenePath) ? MainScenePath : BootstrapScenePath;

        [MenuItem("PartyRoyale/Build/Create Bootstrap Scene")]
        public static void EnsureBootstrapScene()
        {
            if (!File.Exists(BootstrapScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, BootstrapScenePath);
                Debug.Log("[PartyRoyale] Created " + BootstrapScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GameScene, true) };
        }

        [MenuItem("PartyRoyale/Build/Android APK (dev)")]
        public static void BuildApkMenu() => Build(false, "build/PartyRoyale.apk");

        [MenuItem("PartyRoyale/Build/Android AAB")]
        public static void BuildAabMenu() => Build(true, "build/PartyRoyale.aab");

        public static void BuildFromCommandLine()
        {
            string format = GetArg("-buildFormat") ?? "apk";
            bool aab = format.Equals("aab", StringComparison.OrdinalIgnoreCase);
            string output = GetArg("-outputPath") ?? (aab ? "build/PartyRoyale.aab" : "build/PartyRoyale.apk");
            bool ok = Build(aab, output);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(bool appBundle, string outputPath)
        {
            ProjectSetup.Apply();
            EnsureBootstrapScene();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = appBundle;

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { GameScene },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log($"[PartyRoyale] Build {s.result}: {outputPath}, {s.totalSize / (1024f * 1024f):F1} MB, errors {s.totalErrors}, {s.totalTime}");
            return s.result == BuildResult.Succeeded;
        }

        static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}

/// <summary>Global-namespace alias so "-executeMethod BuildTools.BuildAndroid" works as documented.</summary>
public static class BuildTools
{
    public static void BuildAndroid() => PartyRoyale.Editor.BuildToolsImpl.BuildFromCommandLine();
}
