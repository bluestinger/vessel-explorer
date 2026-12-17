using UnityEngine;
using VesselExplorer.Data;

namespace VesselExplorer.Simulation
{
    public struct NeuroCardioState
    {
        public float Exercise;
        public float Sympathetic;
        public float Parasympathetic;
        public float HeartRate;
        public float FlowFactor;
    }

    /// <summary>
    /// 实验 B 教学模型 (demo.md 场景3):
    /// 运动刺激 → 自主神经调节 → 心率变化 → 血流变化。
    /// 纯函数、参数来自 physio_model.json;教学近似,非真实生理预测。
    /// </summary>
    public static class NeuroCardioModel
    {
        public static NeuroCardioState Compute(float exercise, PhysioModelParams p)
        {
            exercise = Mathf.Clamp01(exercise);
            if (p == null) p = new PhysioModelParams();
            return new NeuroCardioState
            {
                Exercise = exercise,
                Sympathetic = exercise,
                Parasympathetic = 1f - exercise,
                HeartRate = p.restingHeartRate + p.heartRateRange * exercise,
                FlowFactor = 1f + p.flowGain * exercise,
            };
        }
    }
}
