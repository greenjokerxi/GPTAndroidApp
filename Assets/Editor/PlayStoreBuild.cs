#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BrewAndBullets.Editor
{
    public static class PlayStoreBuild
    {
        private const string PackageName = "com.greenjokerxi.brewandbullets";

        [MenuItem("Brew & Bullets/Configure Play Store Release")]
        public static void Configure()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.bundleVersion = "1.1.0";
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(2, PlayerSettings.Android.bundleVersionCode);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.buildAppBundle = true;
            AssetDatabase.SaveAssets();
            Debug.Log("Brew & Bullets configured for Google Play: " + PackageName + " v" + PlayerSettings.bundleVersion + " (" + PlayerSettings.Android.bundleVersionCode + ")");
        }

        [MenuItem("Brew & Bullets/Build Play Store Bundle")]
        public static void BuildBundle()
        {
            Configure();
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
            {
                EditorUtility.DisplayDialog("Upload key required", "Open Project Settings > Player > Android > Publishing Settings and select the same upload keystore used for the published app. Passwords are never stored in source control.", "Open Player Settings");
                SettingsService.OpenProjectSettings("Project/Player");
                return;
            }

            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("No scene configured", "Add Assets/Scenes/Main.unity to Build Profiles before building.", "OK");
                return;
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputDirectory = Path.Combine(projectRoot, "Builds", "Android");
            Directory.CreateDirectory(outputDirectory);
            string output = Path.Combine(outputDirectory, "BrewAndBullets-1.1.0.aab");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.CleanBuildCache
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(output);
                EditorUtility.DisplayDialog("Bundle ready", "Created " + output, "Great");
            }
            else EditorUtility.DisplayDialog("Build failed", "Open the Unity Console for the build errors.", "OK");
        }
    }
}
#endif
