#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DriverAlert.EditorTools
{
    public static class AutomatedAPKBuild
    {
        public static void Build()
        {
            const string scene =
                "Assets/DriverAlert/Scenes/GhatRoad.unity";

            if (!File.Exists(scene))
                throw new Exception("GhatRoad scene missing.");

            if (EditorUserBuildSettings.activeBuildTarget
                != BuildTarget.Android)
                throw new Exception("Android target required.");

            EditorSceneManager.OpenScene(scene);

            if (!DriverAlertValidation.Check())
                throw new Exception("Scene validation failed.");

            PlayerSettings.SetScriptingBackend(
                BuildTargetGroup.Android,
                ScriptingImplementation.IL2CPP
            );

            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARM64;

            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Android,
                "com.driveralert.ghatvr"
            );

            PlayerSettings.productName = "DriverAlert VR";
            PlayerSettings.bundleVersion = "1.0.0";

            PlayerSettings.Android.minSdkVersion =
                AndroidSdkVersions.AndroidApiLevel29;

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject =
                false;

            string output = Path.GetFullPath(
                Path.Combine(
                    Application.dataPath,
                    "../../Builds/DriverAlert.apk"
                )
            );

            Directory.CreateDirectory(
                Path.GetDirectoryName(output)
            );

            AssetDatabase.SaveAssets();

            Debug.Log("[DriverAlert] APK BUILD STARTED");

            var report = BuildPipeline.BuildPlayer(
                new BuildPlayerOptions
                {
                    scenes = new[] { scene },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                }
            );

            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception(
                    "APK build failed: " +
                    report.summary.result
                );

            Debug.Log("[DriverAlert] APK_BUILD_SUCCESS");
            Debug.Log("[DriverAlert] APK: " + output);
            Debug.Log(
                "[DriverAlert] Size: " +
                report.summary.totalSize + " bytes"
            );
        }
    }
}
#endif
