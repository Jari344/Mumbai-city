using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Mumbai.Editor
{
    /// <summary>
    /// Builds Debug and Release ARM64 Android APKs via Unity's Android Build Pipeline.
    /// Release builds sign with keystore when MUMBAI_KEYSTORE_* environment variables are provided.
    /// </summary>
    public static class MumbaiAndroidBuildPipeline
    {
        private static readonly string[] Scenes = {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/MumbaiCity.unity"
        };

        [MenuItem("Mumbai/2. Build Android Debug APK (ARM64)")]
        public static void BuildDebugAPK()
        {
            MumbaiProjectBuilder.ConfigurePlayerAndAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = true;
            EditorUserBuildSettings.allowDebugging = true;
            EditorUserBuildSettings.connectProfiler = false;
            PlayerSettings.Android.useCustomKeystore = false;

            BuildInternal("Builds/Android/MumbaiCityOfDreams-Debug.apk", BuildOptions.Development);
        }

        [MenuItem("Mumbai/3. Build Android Release APK (ARM64)")]
        public static void BuildReleaseAPK()
        {
            MumbaiProjectBuilder.ConfigurePlayerAndAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;

            string ksPath = Environment.GetEnvironmentVariable("MUMBAI_KEYSTORE_PATH");
            string ksPass = Environment.GetEnvironmentVariable("MUMBAI_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("MUMBAI_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("MUMBAI_KEY_PASS");

            if (!string.IsNullOrEmpty(ksPath) && File.Exists(ksPath))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass ?? "";
                PlayerSettings.Android.keyaliasName = keyAlias ?? "";
                PlayerSettings.Android.keyaliasPass = keyPass ?? "";
                Debug.Log($"[MumbaiAndroidBuild] Signing release APK with keystore: {ksPath}");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("[MumbaiAndroidBuild] MUMBAI_KEYSTORE_PATH not set; building unsigned/debug-signed release APK.");
            }

            BuildInternal("Builds/Android/MumbaiCityOfDreams-Release.apk", BuildOptions.None);
        }

        private static void BuildInternal(string outputPath, BuildOptions options)
        {
            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = options
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[MumbaiAndroidBuild] SUCCEEDED: {outputPath} ({summary.totalSize / (1024f * 1024f):F2} MB)");
            }
            else
            {
                string msg = $"[MumbaiAndroidBuild] FAILED: {summary.result} ({summary.totalErrors} errors)";
                Debug.LogError(msg);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
