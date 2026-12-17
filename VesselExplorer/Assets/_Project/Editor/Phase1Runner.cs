using System;
using UnityEditor;
using UnityEngine;

namespace VesselExplorer.EditorTools
{
    /// <summary>
    /// Batch entry point for Phase 1: applies project settings, imports TMP
    /// essentials, builds materials / prefab / scenes and configures build
    /// settings. Usage:
    /// Unity -batchmode -quit -projectPath &lt;proj&gt;
    ///       -executeMethod VesselExplorer.EditorTools.Phase1Runner.RunAll -logFile &lt;log&gt;
    /// </summary>
    public static class Phase1Runner
    {
        [MenuItem("Vessel Explorer/Rebuild Scenes & Materials")]
        public static void RunFromMenu()
        {
            var ok = RunAllCore();
            EditorUtility.DisplayDialog(
                "Vessel Explorer",
                ok ? "重建完成:项目设置 / TMP / CJK 字体 / 材质 / Prefab / 场景 全部成功。"
                   : "重建失败,请查看 Console 中的红色 [Phase1] 日志。",
                "好");
        }

        /// <summary>Batch entry: Unity -batchmode -quit -executeMethod ...Phase1Runner.RunAll</summary>
        public static void RunAll()
        {
            if (!RunAllCore()) EditorApplication.Exit(2);
        }

        /// <summary>Phase 1 build steps; reused as the base of the Phase 2 runner.</summary>
        public static bool RunAllCore()
        {
            var ok = true;

            Step("Project settings", () => ProjectBootstrap.Setup(), ref ok);
            Step("Asset refresh (import XRI samples)", () => AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate), ref ok);
            Step("TMP essentials", () =>
            {
                if (!SceneBuilder.EnsureTmpEssentials())
                    throw new Exception("TMP essentials import failed (default font asset missing)");
            }, ref ok);
            Step("CJK font", () =>
            {
                if (!SceneBuilder.BuildCjkFontAsset())
                    throw new Exception("CJK font asset build failed (no CJK OS font)");
            }, ref ok);
            Step("Materials", SceneBuilder.BuildMaterials, ref ok);
            Step("InteractableCube prefab", SceneBuilder.BuildInteractableCubePrefab, ref ok);
            Step("Bootstrap scene", SceneBuilder.BuildBootstrapScene, ref ok);
            Step("MedicalLab scene", SceneBuilder.BuildMedicalLabScene, ref ok);
            Step("Build settings scenes", SceneBuilder.ConfigureBuildSettings, ref ok);

            if (!ok)
            {
                Debug.LogError("[Phase1] One or more steps FAILED — see log above.");
                return false;
            }

            Debug.Log("[Phase1] All steps succeeded.");
            return true;
        }

        static void Step(string name, Action action, ref bool ok)
        {
            try
            {
                action();
                Debug.Log($"[Phase1] Step OK: {name}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Phase1] Step '{name}' failed: {e}");
                ok = false;
            }
        }
    }
}
