using UnityEngine;

namespace VesselExplorer.Simulation
{
    /// <summary>
    /// 实验 A 教学模型 (demo.md 场景3): 泊肃叶管流近似
    /// τ ∝ V / (R · (1 − 0.6·狭窄度)),增益系数来自 physio_model.json。
    /// 返回归一化值 0..1 用于管壁颜色映射;教学近似,非 CFD。
    /// </summary>
    public static class ShearStressModel
    {
        public static float ComputeNormalized(float flowFactor, float lumenFactor, float plaqueFactor,
            float tauFlowGain, float tauLumenGain, float tauMax = 2.5f)
        {
            var effFlow = 1f + tauFlowGain * (flowFactor - 1f);
            var effLumen = 1f + tauLumenGain * (lumenFactor - 1f);
            plaqueFactor = Mathf.Clamp01(plaqueFactor);
            var tau = effFlow / Mathf.Max(0.2f, effLumen * (1f - 0.6f * plaqueFactor));
            return Mathf.Clamp01(tau / tauMax);
        }
    }
}
