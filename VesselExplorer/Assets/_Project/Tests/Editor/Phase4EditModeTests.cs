using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VesselExplorer.Data;
using VesselExplorer.Simulation;

namespace VesselExplorer.Tests
{
    public class Phase4ModelTests
    {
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
