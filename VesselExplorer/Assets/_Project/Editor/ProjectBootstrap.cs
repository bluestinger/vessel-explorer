// One-time project configuration for the Vessel Explorer PICO demo.
//
// Menu: Vessel Explorer > Setup Project Settings
//
// Mirrors the steps enforced by the PICO Integration SDK 3.4.0 Project
// Validation (see SDK Editor/PXR_SDKSettingEditor.cs) plus the Android player
// settings required by the demo requirements doc. Idempotent: safe to run
// repeatedly. PXR_Utils.UpdateSDKSymbols() is SDK-internal and deliberately
// NOT called here — the Project Validation window covers SDK symbol setup.
using System.Linq;
using Unity.XR.PXR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace VesselExplorer.EditorTools
{
    public static class ProjectBootstrap
    {
        private const string PicoLoaderName = "PXR_Loader";

        [MenuItem("Vessel Explorer/Setup Project Settings")]
        public static void Setup()
        {
            // 1. Build target: Android (PICO OS runtime).
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            // 2. Player settings required by PICO Project Validation.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29; // PXR_Utils.minSdkVersionInEditor
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // Multiview stereoscopic rendering, as checked by PICO Project Validation
            // (SDK ProjectValidationRequired.cs:599). Unity 6 has no PlayerSettings
            // property for this; it lives in the PICO provider settings asset, which
            // XR Plug-in Management creates lazily — create it here if absent.
            var picoSettings = PXR_Settings.GetSettings();
            if (picoSettings == null)
            {
                picoSettings = ScriptableObject.CreateInstance<PXR_Settings>();
                // AddConfigObject rejects non-persisted objects (same flow as XR
                // Plug-in Management's own XRConfigurationProvider.Create).
                System.IO.Directory.CreateDirectory("Assets/_Project/Settings");
                AssetDatabase.CreateAsset(picoSettings, "Assets/_Project/Settings/PICOSettings.asset");
            }
            EditorBuildSettings.AddConfigObject("Unity.XR.PXR.Settings", picoSettings, true);
            picoSettings.stereoRenderingModeAndroid = PXR_Settings.StereoRenderingModeAndroid.Multiview;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard_2_0);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.Android,
                new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.companyName = "VesselExplorer";
            PlayerSettings.productName = "Vessel Explorer";
            var identifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (string.IsNullOrEmpty(identifier) || identifier.StartsWith("com.UnityTemplate"))
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.vesselxplorer.demo");
            }

            // 4. Signing: project-owned debug keystore. PICO system >=5.11.0 caps
            //    50 APKs per signature and iterated debug builds exhaust the shared
            //    default debug key — a dedicated key resets the count.
            //    DEMO CREDENTIALS ONLY; rotate before any release build.
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = "Keystore/vessel-explorer-debug.keystore";
            PlayerSettings.Android.keystorePass = "vessel-demo-2026";
            PlayerSettings.Android.keyaliasName = "vesseldebug";
            PlayerSettings.Android.keyaliasPass = "vessel-demo-2026";

            // 3. XR Plug-in Management: enable PICO loader on Android.
            EnablePicoLoader();

            AssetDatabase.SaveAssets();
            Debug.Log(
                "[VesselExplorer] Project setup complete: Android / IL2CPP / ARM64 / Vulkan+GLES3 / " +
                "Linear / Multiview / PXR_Loader assigned. " +
                "Verify in Project Settings > XR Plug-in Management > Project Validation (expect 0 issues).");
        }

        private static void EnablePicoLoader()
        {
            var perBuildTarget = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget")
                .Select(guid => AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(
                    AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault();

            if (perBuildTarget == null)
            {
                perBuildTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perBuildTarget, "Assets/_Project/Settings/XRGeneralSettingsPerBuildTarget.asset");
            }

            var generalSettings = perBuildTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (generalSettings == null)
            {
                generalSettings = ScriptableObject.CreateInstance<XRGeneralSettings>();
                AssetDatabase.AddObjectToAsset(generalSettings, perBuildTarget);
                perBuildTarget.SetSettingsForBuildTarget(BuildTargetGroup.Android, generalSettings);
            }

            if (generalSettings.Manager == null)
            {
                var managerSettings = ScriptableObject.CreateInstance<XRManagerSettings>();
                AssetDatabase.AddObjectToAsset(managerSettings, perBuildTarget);
                generalSettings.Manager = managerSettings;
            }

            EditorUtility.SetDirty(perBuildTarget);

            // Clear any pre-assigned loaders, then assign PICO's loader
            // (same call sequence as the PICO SDK's own setup action).
            while (generalSettings.Manager.activeLoaders.Count > 0)
            {
                var loaderName = generalSettings.Manager.activeLoaders[0].GetType().FullName;
                XRPackageMetadataStore.RemoveLoader(generalSettings.Manager, loaderName, BuildTargetGroup.Android);
            }

            bool assigned = XRPackageMetadataStore.AssignLoader(
                generalSettings.Manager, PicoLoaderName, BuildTargetGroup.Android);
            Debug.Log($"[VesselExplorer] {PicoLoaderName} assigned: {assigned}");
        }
    }
}
