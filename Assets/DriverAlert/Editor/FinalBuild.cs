#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;
namespace DriverAlert.EditorTools {
public static class FinalBuild {
 [MenuItem("DriverAlert/Build Quest APK")]
 public static void Build(){
 const string scene="Assets/DriverAlert/Scenes/GhatRoad.unity";
 if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android){Debug.LogError("Prepare Quest Android Settings first.");return;}
 if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64 || PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android)!=ScriptingImplementation.IL2CPP){Debug.LogError("ARM64 / IL2CPP required.");return;}
 if(EditorSceneManager.GetActiveScene().path!=scene){Debug.LogError("Open generated GhatRoad scene first.");return;}
 if(!DriverAlertValidation.Check())return;
 if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
 if(!EditorUtility.DisplayDialog("XR readiness","Confirm Android OpenXR loader, Quest support, controller profile and Project Validation have been configured. This tool cannot verify them.","Build APK","Cancel"))return;
 string path=EditorUtility.SaveFilePanel("Save Quest APK","","DriverAlert","apk");if(string.IsNullOrEmpty(path))return;
 EditorUserBuildSettings.buildAppBundle=false;
 var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scene},locationPathName=path,target=BuildTarget.Android,options=BuildOptions.None});
 if(report.summary.result==BuildResult.Succeeded)Debug.Log("APK built: "+path);else Debug.LogError("APK build failed: "+report.summary.result);
 }
}}
#endif
