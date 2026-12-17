using System;
using UnityEditor;
using UnityEngine;

namespace VesselExplorer.EditorTools
{
    /// <summary>
    /// Phase 2 entry point (assets.md §7): data files → meshes/materials/prefabs
    /// → manifest → scenes (Phase 1 rebuilt with the artery entrance) → build
    /// settings. Usage:
    /// Unity -batchmode -quit -executeMethod VesselExplorer.EditorTools.Phase2Runner.RunAll
    /// or the editor menu "Vessel Explorer/Build Phase 2 (Vessel Micro World)".
    /// </summary>
    public static class Phase2Runner
    {
        [MenuItem("Vessel Explorer/Rebuild All (Phase 1-3)")]
        public static void RunFromMenu()
        {
            var ok = RunAllCore();
            EditorUtility.DisplayDialog(
                "Vessel Explorer",
                ok ? "重建完成:数据 / 网格 / 材质 / Prefab / 三个场景 全部成功。"
                   : "重建失败,请查看 Console 中的红色 [Phase1]/[Phase2] 日志。",
                "好");
        }

        /// <summary>Batch entry: Unity -batchmode -quit -executeMethod ...Phase2Runner.RunAll</summary>
        public static void RunAll()
        {
            if (!RunAllCore()) EditorApplication.Exit(2);
        }

        public static bool RunAllCore()
        {
            var ok = true;

            // Assets must exist BEFORE scenes so scene refs resolve.
            Step("Project settings", () => ProjectBootstrap.Setup(), ref ok);
            Step("Asset refresh (import samples)", () => AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate), ref ok);
            Step("TMP essentials", () =>
            {
                if (!SceneBuilder.EnsureTmpEssentials())
                    throw new Exception("TMP essentials import failed");
            }, ref ok);
            Step("CJK font", () =>
            {
                if (!SceneBuilder.BuildCjkFontAsset())
                    throw new Exception("CJK font asset build failed");
            }, ref ok);
            Step("Phase-1 materials", SceneBuilder.BuildMaterials, ref ok);
            Step("Medical data files", MedicalDataContent.WriteFiles, ref ok);
            Step("Medical meshes & textures", Phase2Assets.EnsureMeshesAndTextures, ref ok);
            Step("WSS shader", Phase2Assets.EnsureWssShader, ref ok);
            Step("Medical materials", Phase2Assets.EnsureMaterials, ref ok);
            Step("Medical prefabs", Phase2Assets.EnsurePrefabs, ref ok);
            Step("Medical data manifest", Phase2Assets.EnsureManifest, ref ok);
            Step("UI sprites (9-slice)", Phase2Assets.EnsureUISprites, ref ok);
            Step("Post-process profile", Phase2Assets.EnsurePostProcessProfile, ref ok);
            Step("Audio catalog", Phase2Assets.EnsureAudioCatalog, ref ok);
            Step("InteractableCube prefab", SceneBuilder.BuildInteractableCubePrefab, ref ok);
            Step("Bootstrap scene", SceneBuilder.BuildBootstrapScene, ref ok);
            Step("MedicalLab scene (with artery entrance)", SceneBuilder.BuildMedicalLabScene, ref ok);
            Step("VesselMicroWorld scene", VesselMicroWorldBuilder.BuildScene, ref ok);
            Step("Build settings", SceneBuilder.ConfigureBuildSettings, ref ok);

            if (!ok)
            {
                Debug.LogError("[Phase2] One or more steps FAILED — see log above.");
                return false;
            }
            Debug.Log("[Phase2] All steps succeeded.");
            return true;
        }

        static void Step(string name, Action action, ref bool ok)
        {
            try
            {
                action();
                Debug.Log($"[Phase2] Step OK: {name}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Phase2] Step '{name}' failed: {e}");
                ok = false;
            }
        }
    }
}
