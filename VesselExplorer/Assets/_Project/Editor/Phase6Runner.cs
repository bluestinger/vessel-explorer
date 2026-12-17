using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VesselExplorer.EditorTools
{
    /// <summary>
    /// Phase 6: Android APK build + preflight checks (PICO deployment).
    /// Usage:
    ///   Unity -batchmode -buildTarget Android -executeMethod VesselExplorer.EditorTools.Phase6Runner.BuildAndExit
    /// or the editor menu "Vessel Explorer/Phase 6 · Build Android APK".
    /// </summary>
    public static class Phase6Runner
    {
        public const string OutputPath = "Builds/Android/VesselExplorer.apk";

        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/Bootstrap.unity",
            "Assets/_Project/Scenes/MedicalLab.unity",
            "Assets/_Project/Scenes/VesselMicroWorld.unity",
        };

        /// <summary>PICO SDK project-validation requirements (idempotent).</summary>
        static void ApplyPicoRequirements()
        {
            if ((int)PlayerSettings.Android.minSdkVersion < 29)
            {
                PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;
                Debug.Log("[Phase6] Android minSdkVersion set to 29 (PICO requirement)");
            }
            if (PlayerSettings.Android.applicationEntry != AndroidApplicationEntry.Activity)
            {
                PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
                Debug.Log("[Phase6] Android applicationEntry set to Activity (PICO requirement)");
            }
        }

        /// <summary>
        /// 签名四件套**不跨 batch 会话持久化**(ProjectSettings.asset 无 keystore 字段),
        /// 出包会话内必须重新应用。与 ProjectBootstrap 保持一致(⚠️ 正式发布前轮换 keystore)。
        /// </summary>
        static void ApplyAndroidSigning()
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = "Keystore/vessel-explorer-debug.keystore";
            PlayerSettings.Android.keystorePass = "vessel-demo-2026";
            PlayerSettings.Android.keyaliasName = "vesseldebug";
            PlayerSettings.Android.keyaliasPass = "vessel-demo-2026";
            Debug.Log($"[Phase6] Signing applied: {PlayerSettings.Android.keystoreName} / {PlayerSettings.Android.keyaliasName}");
        }

        /// <summary>部署前预检(结果写日志, 不阻断): 签名/后端/场景/输入处理。</summary>
        public static void Preflight()
        {
            var ok = true;
            Check(() =>
                EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android,
                "Build target = Android", ref ok);
            Check(() => PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)
                == ScriptingImplementation.IL2CPP, "Scripting backend = IL2CPP", ref ok);
            Check(() => PlayerSettings.Android.useCustomKeystore
                && !string.IsNullOrEmpty(PlayerSettings.Android.keystoreName),
                $"Custom keystore = {PlayerSettings.Android.keystoreName}", ref ok);
            Check(() => (int)PlayerSettings.Android.minSdkVersion >= 29,
                "minSdk >= 29", ref ok);
            Check(() =>
                {
                    foreach (var s in Scenes)
                        if (!File.Exists(s)) return false;
                    return true;
                }, "Three scenes exist", ref ok);
            Check(() => EditorBuildSettings.scenes.Length >= 3,
                $"Build settings scenes = {EditorBuildSettings.scenes.Length}", ref ok);
            Check(() => File.Exists("Assets/_Project/Art/Fonts/CJKDynamic.asset"),
                "CJK font asset present", ref ok);
            Debug.Log(ok
                ? "[Phase6] Preflight: ALL PASS"
                : "[Phase6] Preflight: FAILED items above");
        }

        static void Check(Func<bool> condition, string label, ref bool ok)
        {
            var pass = false;
            try { pass = condition(); } catch (Exception e) { Debug.LogError($"[Phase6] {label}: {e.Message}"); }
            Debug.Log($"[Phase6] Preflight {(pass ? "PASS" : "FAIL")}: {label}");
            if (!pass) ok = false;
        }

        [MenuItem("Vessel Explorer/Phase 6 · Build Android APK")]
        public static void BuildFromMenu()
        {
            Build();
            EditorUtility.DisplayDialog("Vessel Explorer",
                $"APK 构建结束,结果见 Console(输出: {OutputPath})。", "好");
        }

        public static void Build()
        {
            ApplyPicoRequirements();
            ApplyAndroidSigning();
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log(
                $"[Phase6] Android build {summary.result}: {summary.outputPath} " +
                $"({summary.totalSize / (1024.0 * 1024.0):0.0} MB), " +
                $"warnings {summary.totalWarnings}, errors {summary.totalErrors}");
            if (summary.result != BuildResult.Succeeded)
                throw new Exception($"Android player build failed ({summary.result})");
        }

        /// <summary>Batch entry: -buildTarget Android -executeMethod …BuildAndExit (exits 0/1).</summary>
        public static void BuildAndExit()
        {
            var ok = true;
            try
            {
                Preflight();
                Build();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                ok = false;
            }
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
