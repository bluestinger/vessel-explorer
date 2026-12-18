using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VesselExplorer.Data;
using VesselExplorer.Medical;
using VesselExplorer.Simulation;

namespace VesselExplorer.Tests
{
    public class Phase4ModelTests
    {
        [TestCase(60f, 1.77778f)]
        [TestCase(90f, 1f)]
        [TestCase(65f, 0.82f)]
        public void DockedPanels_FitViewportAndShareTopEdge(float fov, float aspect)
        {
            const float depth = FaceCamera.VesselPanelDepth;
            var left = FaceCamera.CornerOffset(FaceCamera.Dock.UpperLeft, depth, new Vector2(640, 380),
                fov, aspect, out var ls);
            var right = FaceCamera.CornerOffset(FaceCamera.Dock.UpperRight, depth, new Vector2(680, 540),
                fov, aspect, out var rs);
            float height = Mathf.Tan(0.5f * fov * Mathf.Deg2Rad) * depth;
            Assert.AreEqual(left.y + 190 * ls, right.y + 270 * rs, 0.0001f);
            Assert.AreEqual(1.4f, left.z);
            Assert.AreEqual(left.z, right.z);
            Assert.LessOrEqual(680f * rs / depth, 0.441f);
            Assert.Less(left.x + 320 * ls, 0);
            Assert.Greater(right.x - 340 * rs, 0);
            Assert.Greater(left.x - 320 * ls, -height * aspect);
            Assert.Less(right.x + 340 * rs, height * aspect);
            Assert.Less(right.y + 270 * rs, height);
            // Keep the inner edges apart and the lower edge above the info bubble.
            Assert.That(right.x / depth, Is.InRange(0.18f, 0.30f));
            Assert.AreEqual(-left.x, right.x, 0.0001f);
            Assert.Less(left.y / depth, 0.22f);
            Assert.Greater(right.y - 270 * rs, -0.06f * depth);
        }

        [Test]
        public void NeuroCardioModel_BoundaryValuesMatchData()
        {
            var p = new PhysioModelParams { restingHeartRate = 60f, heartRateRange = 100f, flowGain = 0.8f };

            var rest = NeuroCardioModel.Compute(0f, p);
            Assert.AreEqual(60f, rest.HeartRate, 0.01f);
            Assert.AreEqual(0f, rest.Sympathetic, 0.01f);
            Assert.AreEqual(1f, rest.Parasympathetic, 0.01f);
            Assert.AreEqual(1f, rest.FlowFactor, 0.01f);

            var max = NeuroCardioModel.Compute(1f, p);
            Assert.AreEqual(160f, max.HeartRate, 0.01f);
            Assert.AreEqual(1f, max.Sympathetic, 0.01f);
            Assert.AreEqual(0f, max.Parasympathetic, 0.01f);
            Assert.AreEqual(1.8f, max.FlowFactor, 0.01f);
        }

        [Test]
        public void NeuroCardioModel_HeartRateIsMonotonic()
        {
            var p = new PhysioModelParams();
            float last = float.MinValue;
            for (float e = 0f; e <= 1.01f; e += 0.2f)
            {
                var s = NeuroCardioModel.Compute(e, p);
                Assert.GreaterOrEqual(s.HeartRate, last);
                last = s.HeartRate;
            }
        }

        [Test]
        public void ShearStressModel_MonotoneInAllInputs()
        {
            var baseline = ShearStressModel.ComputeNormalized(1f, 1f, 0f, 0.6f, 1.2f);
            Assert.AreEqual(0.4f, baseline, 0.01f); // τ=1 归一化基准

            Assert.Greater(
                ShearStressModel.ComputeNormalized(2f, 1f, 0f, 0.6f, 1.2f), baseline, "流速↑ → τ↑");
            Assert.Greater(
                ShearStressModel.ComputeNormalized(1f, 0.7f, 0f, 0.6f, 1.2f), baseline, "管腔缩窄 → τ↑");
            Assert.Greater(
                ShearStressModel.ComputeNormalized(1f, 1f, 0.8f, 0.6f, 1.2f), baseline, "斑块狭窄 → τ↑");
            Assert.LessOrEqual(
                ShearStressModel.ComputeNormalized(3f, 0.6f, 1f, 0.6f, 1.2f), 1f, "归一化上限");
        }

        [Test]
        public void PhysioModelParams_ParseFromData()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Simulation/physio_model.json");
            Assert.NotNull(asset, "physio_model.json missing");
            var p = PhysioModelParams.FromJson(asset.text);
            Assert.AreEqual(60f, p.restingHeartRate);
            Assert.AreEqual(100f, p.heartRateRange);
            StringAssert.Contains("教学", p.note);
        }
    }
}
