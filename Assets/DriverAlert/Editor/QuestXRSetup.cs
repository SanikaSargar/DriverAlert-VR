#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine.XR.OpenXR;

namespace DriverAlert.EditorTools
{
    public static class QuestXRSetup
    {
        public static void Configure()
        {
            var target = BuildTargetGroup.Android;

            var general =
                XRGeneralSettingsPerBuildTarget
                .XRGeneralSettingsForBuildTarget(target);

            if (general == null || general.Manager == null)
            {
                var allSettings =
                    AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(
                        "Assets/XR/XRGeneralSettingsPerBuildTarget.asset"
                    );

                if (allSettings == null)
                    throw new Exception("XR settings asset missing.");

                if (!allSettings.HasSettingsForBuildTarget(target))
                    allSettings.CreateDefaultSettingsForBuildTarget(target);

                if (!allSettings.HasManagerSettingsForBuildTarget(target))
                    allSettings.CreateDefaultManagerSettingsForBuildTarget(target);

                general = allSettings.SettingsForBuildTarget(target);

                EditorUtility.SetDirty(allSettings);
                AssetDatabase.SaveAssets();

                Debug.Log("[DriverAlert] Android XR settings initialized.");
            }

            if (general == null || general.Manager == null)
                throw new Exception("Android XR initialization failed.");

            var manager = general.Manager;

            XRPackageMetadataStore.RemoveLoader(
                manager,
                "Unity.XR.Oculus.OculusLoader",
                target
            );

            bool assigned =
                XRPackageMetadataStore.AssignLoader(
                    manager,
                    "UnityEngine.XR.OpenXR.OpenXRLoader",
                    target
                );

            bool hasOpenXR = false;

            foreach (var loader in manager.activeLoaders)
            {
                if (loader != null &&
                    loader.GetType().FullName ==
                    "UnityEngine.XR.OpenXR.OpenXRLoader")
                    hasOpenXR = true;
            }

            if (!hasOpenXR)
                throw new Exception(
                    "OpenXR loader assignment failed."
                );

            general.InitManagerOnStart = true;

            var settings =
                OpenXRSettings.GetSettingsForBuildTargetGroup(
                    target
                );

            if (settings == null)
                throw new Exception(
                    "Android OpenXR settings missing."
                );

            bool questEnabled = false;
            bool touchEnabled = false;

            foreach (var feature in settings.GetFeatures())
            {
                if (feature == null)
                    continue;

                string type = feature.GetType().Name;

                if (type == "MetaQuestFeature")
                {
                    feature.enabled = true;
                    questEnabled = true;
                    EditorUtility.SetDirty(feature);
                }

                if (type == "OculusTouchControllerProfile")
                {
                    feature.enabled = true;
                    touchEnabled = true;
                    EditorUtility.SetDirty(feature);
                }
            }

            if (!questEnabled || !touchEnabled)
                throw new Exception(
                    "Required Quest OpenXR features missing."
                );

            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(settings);

            AssetDatabase.SaveAssets();

            Debug.Log("[DriverAlert] Android OpenXR enabled");
            Debug.Log("[DriverAlert] Meta Quest feature enabled");
            Debug.Log("[DriverAlert] Oculus Touch profile enabled");
            Debug.Log("[DriverAlert] XR_CONFIGURATION_SUCCESS");
        }
    }
}
#endif
