using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VesselExplorer.Data;
using VesselExplorer.EditorTools;

namespace VesselExplorer.Tests
{
    public class Phase3DataTests
    {
        [Test]
        public void Pcsk9_Entity_ExistsWithScaleInteractionAndInhibitorBoundary()
        {
            var db = LoadDatabase();
            Assert.IsTrue(db.TryGetEntity("pcsk9", out var pcsk9), "pcsk9 entity missing");
            CollectionAssert.Contains(pcsk9.interactions, "SCALE");
            // demo.md 5.2 边界: PCSK9 抑制剂 ≠ PCSK9 分子本身
            StringAssert.Contains("抑制剂", pcsk9.knowledge.description);
        }

        [Test]
        public void ImmuneCell_Entities_Exist()
        {
            var db = LoadDatabase();
            Assert.IsTrue(db.TryGetEntity("macrophage", out _));
            Assert.IsTrue(db.TryGetEntity("foam_cell", out _));
        }

        [Test]
        public void RelationshipGraph_HasPhase3Edges()
        {
            var db = LoadDatabase();
            Assert.IsTrue(ContainsEdge(db, "pcsk9", "REGULATES", "LDL_RECEPTOR"));
            Assert.IsTrue(ContainsEdge(db, "macrophage", "TRANSFORMS_INTO", "foam_cell"));
            Assert.IsTrue(ContainsEdge(db, "foam_cell", "CONTRIBUTES_TO", "plaque"));
            Assert.IsTrue(ContainsEdge(db, "macrophage", "UPTAKES", "MODIFIED_LDL"));
            // 检查点 3.3: 选中 LDL 时斑块需参与关系高亮(数据源必须含直接边)
            Assert.IsTrue(ContainsEdge(db, "ldl_particle", "DEPOSITS_INTO", "plaque"));
        }

        [Test]
        public void FoamCellPrefab_HasLipidDroplets()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Cells/FoamCell.prefab");
            Assert.NotNull(prefab, "FoamCell prefab missing");
            Assert.NotNull(prefab.transform.Find("LipidDroplets"), "foam cell needs lipid droplets visual");
        }

        static MedicalEntityDatabase LoadDatabase()
        {
            var entities = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Medical/entities.json");
            var concepts = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Medical/concepts.json");
            var relationships = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Medical/relationships.json");
            Assert.NotNull(entities, "entities.json missing");
            return new MedicalEntityDatabase(entities, concepts, relationships);
        }

        static bool ContainsEdge(IEntityDataProvider db, string from, string relation, string to)
        {
            foreach (var r in db.Relationships)
                if (r.from == from && r.relation == relation && r.to == to)
                    return true;
            return false;
        }
    }
}
