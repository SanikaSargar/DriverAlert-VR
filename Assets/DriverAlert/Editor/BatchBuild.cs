#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DriverAlert.EditorTools
{
    public static class BatchBuild
    {
        public static void GenerateScene()
        {
            Debug.Log("[DriverAlert] Automated setup started.");

            EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );

            var builder = ScriptableObject
                .CreateInstance<GhatScenarioBuilder>();

            try
            {
                var method = typeof(GhatScenarioBuilder)
                    .GetMethod(
                        "Build",
                        BindingFlags.Instance |
                        BindingFlags.NonPublic
                    );

                if (method == null)
                    throw new Exception(
                        "Scenario Build method not found."
                    );

                method.Invoke(builder, null);

                const string scene =
                    "Assets/DriverAlert/Scenes/GhatRoad.unity";

                if (EditorSceneManager.GetActiveScene().path != scene)
                    throw new Exception("Scene generation failed.");

                if (!DriverAlertValidation.Check())
                    throw new Exception("Scene validation failed.");

                AssetDatabase.SaveAssets();

                Debug.Log("[DriverAlert] SCENE_GENERATION_SUCCESS");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(builder);
            }
        }
    }
}
#endif
