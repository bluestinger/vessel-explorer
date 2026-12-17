using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VesselExplorer.Data;
using VesselExplorer.EditorTools;
using VesselExplorer.Medical;
using VesselExplorer.Simulation;

namespace VesselExplorer.Tests
{
    public class MedicalDataTests
    {
        [Test]
        public void EntitiesJson_Parses_WithKnownEntities()
        {
            var entities = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Medical/entities.json");
            Assert.NotNull(entities, "entities.json missing — run Phase 2 data step first");
            var db = new MedicalEntityDatabase(entities, null, null);

            Assert.IsTrue(db.TryGetEntity("ldl_particle", out var ldl), "ldl_particle entity missing");
            Assert.AreEqual("lipoprotein", ldl.category);
            CollectionAssert.Contains(ldl.knowledge.relatedConcepts, "LDL_C");
            Assert.AreEqual("draft", ldl.knowledge.reviewStatus); // demo.md 5.5: 审核状态字段
            Assert.IsTrue(db.TryGetEntity("endothelium", out _));
            Assert.IsTrue(db.TryGetEntity("plaque", out _));
        }

        [Test]
        public void VesselStates_Parse_FromData()
        {
            var normalAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Simulation/normal_state.json");
            var diseasedAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Simulation/diseased_state.json");
            Assert.NotNull(normalAsset, "normal_state.json missing");
            Assert.NotNull(diseasedAsset, "diseased_state.json missing");

            var normal = VesselStateController.LoadFromJson(normalAsset.text);
            Assert.AreEqual("NORMAL", normal.id);
            Assert.IsFalse(normal.showPlaque);
            Assert.AreEqual(1f, normal.bloodFlowSpeed);

            var diseased = VesselStateController.LoadFromJson(diseasedAsset.text);
            Assert.AreEqual("DISEASED", diseased.id);
            Assert.IsTrue(diseased.showPlaque);
            Assert.Greater(diseased.plaqueSize, 0f);
            Assert.Less(diseased.bloodFlowSpeed, normal.bloodFlowSpeed);
        }

        [Test]
        public void PlaqueController_AppliesState()
        {
            var go = new GameObject("PlaqueControllerTest");
            var pc = go.AddComponent<PlaqueController>();
            pc.baseScale = Vector3.one;
            var child = new GameObject("plaque1").transform;
            child.SetParent(go.transform);
            pc.plaques = new[] { child };

            pc.ApplyState(new VesselStateData
            {
                id = "DISEASED",
                showPlaque = true,
                plaqueSize = 0.5f,
                plaqueHeight = 1.5f,
            });
            Assert.IsTrue(child.gameObject.activeSelf);
            Assert.AreEqual(1.5f, child.localScale.x, 0.001f);
            Assert.AreEqual(2.25f, child.localScale.y, 0.001f); // 1.5 * plaqueHeight

            pc.ApplyState(new VesselStateData { id = "NORMAL", showPlaque = false });
            Assert.IsFalse(child.gameObject.activeSelf);

            Object.DestroyImmediate(go);
        }
    }

    public class MeshFactoryTests
    {
        [Test]
        public void BiconcaveDisc_CenterIsThinnerThanRim()
        {
            var mesh = Phase2Assets.BuildBiconcaveDisc();
            float centerThickness = 0f;
            float rimThickness = 0f;
            foreach (var v in mesh.vertices)
            {
                var r = new Vector2(v.x, v.y).magnitude;
                var th = Mathf.Abs(v.z);
                if (r < 0.05f) centerThickness = Mathf.Max(centerThickness, th);
                if (r > 0.95f) rimThickness = Mathf.Max(rimThickness, th);
            }
            Assert.Greater(rimThickness, centerThickness, "RBC disc must be biconcave (rim thicker than centre)");
        }

        [TestCase(3)]
        [TestCase(16)]
        [TestCase(32)]
        public void Disc_HasClosedRimAndNoDegenerateFaces(int segments)
        {
            var mesh = Phase2Assets.BuildBiconcaveDisc(segments);
            try
            {
                var vertices = mesh.vertices;
                var t = mesh.triangles;
                var edges = new System.Collections.Generic.HashSet<(int, int)>();
                Assert.AreEqual(segments * 12, t.Length / 3);
                for (int i = 0; i < t.Length; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    var normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                    Assert.Greater(normal.sqrMagnitude, 1e-12f);
                    Assert.IsTrue(edges.Add((a, b)) && edges.Add((b, c)) && edges.Add((c, a)));
                }
                foreach (var (a, b) in edges)
                    Assert.IsTrue(edges.Contains((b, a)), $"Missing edge {b} to {a}");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void Prefabs_AssignOneMaterialToEachSurface()
        {
            void Check(string name, string[] expected, int tris)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab");
                var mesh = root.GetComponent<MeshFilter>().sharedMesh;
                var materials = root.GetComponent<MeshRenderer>().sharedMaterials;
                Assert.AreEqual(expected.Length, mesh.subMeshCount);
                Assert.AreEqual(expected.Length, materials.Length);
                int total = 0;
                for (int i = 0; i < expected.Length; i++)
                {
                    Assert.AreEqual(expected[i], materials[i].name);
                    Assert.Greater((int)mesh.GetIndexCount(i), 0);
                    total += (int)mesh.GetIndexCount(i) / 3;
                }
                Assert.AreEqual(tris, total);
            }
            Check("Molecules/PCSK9", new[] { "cpk_C", "cpk_N", "cpk_O", "cpk_S" }, 140736);
            Check("Plaque/Plaque", new[] { "Plaque", "PlaqueLipid", "PlaqueCalcium" }, 1104);
            Check("BloodCells/RedBloodCell", new[] { "RedBloodCell" }, 192);
        }

        [Test]
        public void VesselAmbience_IsStereoTwelveSeconds()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Ambience/ambience_vessel.wav");
            Assert.AreEqual(2, clip.channels);
            Assert.AreEqual(12f, clip.length, 0.01f);
        }

        [Test]
        public void ShellMesh_IsValid()
        {
            var mesh = Phase2Assets.BuildShellMesh(10f, 1f, 12, 8, (t, a) => 1f, false);
            Assert.Greater(mesh.vertices.Length, 0);
            Assert.AreEqual(0, mesh.triangles.Length % 3);
            Assert.Greater(mesh.bounds.size.magnitude, 0f);
        }

        [Test]
        public void SealedLining_AllEdgesHaveAnOppositeFaceAcrossUvSeams()
        {
            var mesh = Phase2Assets.BuildShellMesh(60f, 2.58f, 32, 72,
                (t, a) => 1f - t * 0.1f + Mathf.Sin(a * 7f) * 0.025f, true, sealEnds: true);
            try
            {
                var v = mesh.vertices;
                var triangles = mesh.triangles;
                var edges = new System.Collections.Generic.HashSet<(Vector3, Vector3)>();
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = v[triangles[i]];
                    var b = v[triangles[i + 1]];
                    var c = v[triangles[i + 2]];
                    Assert.Greater(Vector3.Cross(b - a, c - a).sqrMagnitude, 1e-10f);
                    Assert.IsTrue(edges.Add((a, b)) && edges.Add((b, c)) && edges.Add((c, a)));
                }
                foreach (var (a, b) in edges)
                    Assert.IsTrue(edges.Contains((b, a)), "Open or reversed edge");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [TestCase(1.2f, 1.2f, 0f)]
        [TestCase(1.2f, -0.5f, 1.5f)]
        [TestCase(58f, 61f, -2f)]
        [TestCase(-10f, -9f, 11f)]
        [TestCase(65f, 64f, -6f)]
        public void VesselLimits_KeepRigAndTrackedHeadInside(float origin, float head, float expected)
        {
            float delta = VesselContainment.AxialCorrection(origin, head, 1f, 59f);
            Assert.AreEqual(expected, delta, 0.0001f);
            Assert.AreEqual(0f, VesselContainment.AxialCorrection(origin + delta, head + delta, 1f, 59f), 0.0001f);
        }

        [Test]
        public void LumpySphere_IsDeterministic()
        {
            var a = Phase2Assets.BuildLumpySphere(10, 14, 1f, 0.35f, 7.7f);
            var b = Phase2Assets.BuildLumpySphere(10, 14, 1f, 0.35f, 7.7f);
            Assert.AreEqual(a.vertices.Length, b.vertices.Length);
            Assert.AreEqual(a.vertices[0].x, b.vertices[0].x, 0.0001f);
        }
    }
}
