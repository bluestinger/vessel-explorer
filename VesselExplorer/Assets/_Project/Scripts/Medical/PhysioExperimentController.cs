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
        public TextMeshProUGUI flowValue;
        public TextMeshProUGUI lumenValue;
        public TextMeshProUGUI exerciseValue;
        public Button directionButton;
        public BloodFlowController flow;
        public ShearStressVisualizer wss;
        public HeartbeatVisual heart;
        public Transform[] lumenScaledTransforms;

        PhysioModelParams _parameters;
        bool _aboveThreshold;

        void Start()
        {
            if (environment != null) _parameters = environment.PhysioParameters;

            if (flowSpeedSlider != null) flowSpeedSlider.onValueChanged.AddListener(_ => Apply());
            if (lumenSlider != null) lumenSlider.onValueChanged.AddListener(_ => Apply());
            if (exerciseSlider != null)
            {
                _aboveThreshold = exerciseSlider.value >= 0.5f;
                exerciseSlider.onValueChanged.AddListener(OnExerciseChanged);
            }
            if (directionButton != null)
                directionButton.onClick.AddListener(() => flow?.SetDirection(!flow.IsReversed));
            // 状态切换(正常/病变)会改状态速度与斑块 → 读数与热力图需同步刷新。
            if (stateController != null) stateController.StateApplied += _ => Apply();
            Apply();
        }

        void OnExerciseChanged(float value)
        {
            bool crossed = value >= 0.5f && !_aboveThreshold;
            _aboveThreshold = value >= 0.5f;
            Apply();
            // An early trial must not consume the final quest. Re-arm below 50%.
            if (crossed)
                EventBus.Publish(new ExerciseTrialCompleted());
        }

        public void Apply()
        {
            var exercise = exerciseSlider != null ? exerciseSlider.value : 0f;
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

            if (flowValue != null) flowValue.text = $"×{sliderFlow:F2}";
            if (lumenValue != null) lumenValue.text = $"×{lumen:F2}";
            if (exerciseValue != null) exerciseValue.text = $"{exercise * 100f:F0}%";
            if (readout != null)
            {
                var speed = flow != null ? flow.EffectiveSpeed : 1f;
                readout.text =
                    $"心率 <color=#62E8D0>{state.HeartRate:F0} bpm</color>     流速 <color=#62E8D0>×{speed:F2}</color>\n" +
                    $"交感 {state.Sympathetic:P0}     副交感 {state.Parasympathetic:P0}     教学模型\n" +
                    "剪切应力   <color=#E68493>低</color>   →   <color=#FFCC68>中</color>   →   <color=#FF7768>高</color>";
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
