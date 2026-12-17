// Editor utility for migrating externally sourced GLB models (NIH 3D / GitHub,
// imported via glTFast) into the medical entity prefabs without touching the
// interaction or data layers. License records live in Documentation/AssetCredits.md.
using UnityEditor;
using UnityEngine;

namespace VesselExplorer.EditorTools
{
    public static class ImportedMeshMigrator
    {
        /// <summary>
        /// Vessel Explorer → Medical → Replace Prefab Mesh (选 Prefab+Mesh):
        /// select one prefab asset AND one mesh asset in the Project window, then
        /// run this — every MeshFilter in the prefab (and its children) is pointed
        /// at the new mesh. Bound boxes/colliders keep their authored sizes.
        /// </summary>
        [MenuItem("Vessel Explorer/Medical/Replace Prefab Mesh (select Prefab+Mesh)")]
        public static void ReplaceSelectedPrefabMesh()
        {
            GameObject prefab = null;
            Mesh mesh = null;
            foreach (var obj in Selection.objects)
            {
                if (prefab == null)
                {
                    var asPrefab = PrefabUtility.GetCorrespondingObjectFromSource(obj as GameObject)
                                   ?? obj as GameObject;
                    if (asPrefab != null && AssetDatabase.Contains(asPrefab)) prefab = asPrefab;
                }
                if (mesh == null && obj is Mesh m) mesh = m;
            }

            if (prefab == null || mesh == null)
            {
                EditorUtility.DisplayDialog("Replace Prefab Mesh",
                    "请在 Project 窗口同时选中 1 个 Prefab 和 1 个 Mesh(如 glTFast 导入的模型),再执行本菜单。", "好");
                return;
            }

            var path = AssetDatabase.GetAssetPath(prefab);
            var prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefabRoot == null)
            {
                EditorUtility.DisplayDialog("Replace Prefab Mesh", "无法加载选中的 Prefab。", "好");
                return;
            }

            var filters = prefabRoot.GetComponentsInChildren<MeshFilter>(true);
            var replaced = 0;
            foreach (var f in filters)
            {
                if (f.sharedMesh == null) continue;
                Undo.RecordObject(f, "Replace Prefab Mesh");
                f.sharedMesh = mesh;
                replaced++;
            }

            if (replaced > 0)
            {
                EditorUtility.SetDirty(prefabRoot);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Migrator] {path}: {replaced} 个 MeshFilter 已替换为 '{mesh.name}' ({mesh.triangles.Length / 3} tris)。请在 Documentation/AssetCredits.md 登记来源与许可证!");
            }
            else
            {
                EditorUtility.DisplayDialog("Replace Prefab Mesh", "Prefab 内没有找到 MeshFilter。", "好");
            }
        }
    }
}
