using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    public static class AndroidBuildPipeline
    {
        private const string TestScenePath = "Assets/HeavyHaulers/Scenes/DAF1600F218_TestDrive.unity";
        private const string OutputPath = "builds/HeavyHaulers-DAF-Android.apk";

        public static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings settingsObject = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
            if (settingsObject == null)
                throw new InvalidOperationException("Unity PlayerSettings object could not be found.");

            SerializedObject serializedSettings = new SerializedObject(settingsObject);
            SerializedProperty inputHandler = serializedSettings.FindProperty("activeInputHandler");
            if (inputHandler == null)
                throw new InvalidOperationException("PlayerSettings.activeInputHandler was not found.");
            // The generated test scene uses StandaloneInputModule; Both keeps it working
            // while allowing the Input System package to remain available to gameplay code.
            inputHandler.intValue = 2; // Both input systems
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Heavy Haulers/Build/Build Android Development APK")]
        public static void BuildDevelopmentApk()
        {
            ValidateDafSourceParts();
            ConfigureAndroidPlayerSettings();

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Unity could not switch the active build target to Android.");

            global::DAF1600F218Setup.BuildForCI();

            if (!File.Exists(TestScenePath))
                throw new FileNotFoundException("The DAF test scene was not generated.", TestScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TestScenePath, true)
            };

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            EditorUserBuildSettings.buildAppBundle = false;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { TestScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(
                    "Android development APK build failed: " + report.summary.result +
                    ", errors=" + report.summary.totalErrors + ", warnings=" + report.summary.totalWarnings);

            if (!File.Exists(OutputPath) || new FileInfo(OutputPath).Length <= 0)
                throw new FileNotFoundException("Unity reported a successful build but the APK file is missing or empty.", OutputPath);

            Debug.Log("[Heavy Haulers] Android development APK created: " + Path.GetFullPath(OutputPath));
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Heavy Haulers APK ready",
                    "Development APK created successfully:\n" + Path.GetFullPath(OutputPath), "OK");
        }

        private static void ValidateDafSourceParts()
        {
            const string partsFolder = "Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD0_Parts";
            for (int i = 0; i < 24; i++)
            {
                string partPath = partsFolder + "/model_part" + i + ".obj";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(partPath) == null)
                    throw new FileNotFoundException(
                        "The first Android APK requires all 24 imported DAF OBJ parts. Missing or not yet imported: " + partPath,
                        partPath);
            }
        }
        }
    }
}
