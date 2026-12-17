using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VesselExplorer.Core;
using VesselExplorer.Data;
using VesselExplorer.Gameplay;
using VesselExplorer.Simulation;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// 实验 B 面板 (demo.md 场景3): wires the three experiment sliders to the
    /// teaching models and routes results to flow speed, shear-stress heat map
    /// and the heartbeat visual. All readouts are labeled 教学演示.
    /// </summary>
    public class PhysioExperimentController : MonoBehaviour
    {
        public VesselEnvironment environment;
        public VesselStateController stateController;
        public Slider flowSpeedSlider;
        public Slider lumenSlider;
        public Slider exerciseSlider;
        public TextMeshProUGUI readout;
        public Button directionButton;
        public BloodFlowController flow;
        public ShearStressVisualizer wss;
        public HeartbeatVisual heart;
        public Transform[] lumenScaledTransforms;

        PhysioModelParams _parameters;
        bool _trialPublished;

        void Start()
        {
            if (environment != null) _parameters = environment.PhysioParameters;

            if (flowSpeedSlider != null) flowSpeedSlider.onValueChanged.AddListener(_ => Apply());
            if (lumenSlider != null) lumenSlider.onValueChanged.AddListener(_ => Apply());
            if (exerciseSlider != null) exerciseSlider.onValueChanged.AddListener(_ => Apply());
            if (directionButton != null)
                directionButton.onClick.AddListener(() => flow?.SetDirection(!flow.IsReversed));
            // 状态切换(正常/病变)会改状态速度与斑块 → 读数与热力图需同步刷新。
            if (stateController != null) stateController.StateApplied += _ => Apply();
            Apply();
        }

        public void Apply()
        {
            var exercise = exerciseSlider != null ? exerciseSlider.value : 0f;
            if (exercise >= 0.5f && !_trialPublished)
            {
                _trialPublished = true;
                EventBus.Publish(new ExerciseTrialCompleted());
            }
            var state = NeuroCardioModel.Compute(exercise, _parameters);
            var sliderFlow = flowSpeedSlider != null ? flowSpeedSlider.value : 1f;
            var lumen = lumenSlider != null ? lumenSlider.value : 1f;

            if (flow != null)
            {
                flow.SetExerciseGain(state.FlowFactor - 1f);
                flow.SetSliderFactor(sliderFlow);
            }
            wss?.SetFactors(sliderFlow * state.FlowFactor, lumen);
            heart?.SetHeartRate(state.HeartRate);
            ApplyLumenScale(lumen);

            if (readout != null)
            {
                var speed = flow != null ? flow.EffectiveSpeed : 1f;
                readout.text =
                    $"心率 {state.HeartRate:F0} bpm   交感 {state.Sympathetic:P0}   副交感 {state.Parasympathetic:P0}\n" +
                    $"血流速度 ×{speed:F2}   剪切应力热力图: 浅色=低 → 黄红=高\n" +
                    $"(教学演示参数, 非真实生理预测)";
            }
        }

        /// <summary>血管截面: narrow/widen the wall, endothelium and plaque layer.</summary>
        void ApplyLumenScale(float lumen)
        {
            if (lumenScaledTransforms == null) return;
            foreach (var t in lumenScaledTransforms)
                if (t != null)
                    t.localScale = new Vector3(lumen, lumen, 1f);
        }
    }
}
