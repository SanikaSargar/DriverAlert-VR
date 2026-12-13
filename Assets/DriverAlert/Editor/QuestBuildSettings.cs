#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace DriverAlert.EditorTools {
public static class QuestBuildSettings {
 [MenuItem("DriverAlert/Prepare Quest Android Settings")] public static void Prepare(){
 if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android)){Debug.LogError("Install Android Build Support, SDK/NDK and OpenJDK in Unity Hub first.");return;}
 if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android)){Debug.LogError("Android switch failed");return;}
 PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
 PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
 PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.driveralert.ghatvr");
 PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
 Debug.Log("Android settings prepared. Enable OpenXR for Android and Oculus Touch Controller Profile in XR Plug-in Management, resolve Project Validation, then Build And Run. This utility does not install XR packages.");
 }
}
}
#endif
