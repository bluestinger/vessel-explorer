using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VesselExplorer.Gameplay;
using VesselExplorer.Medical;

namespace VesselExplorer.Core
{
    /// <summary>
    /// 手柄震动反馈: EventBus 事件 + 场景内可交互物 selectEntered 全局挂钩。
    /// 无手柄(编辑器模拟器部分设备)时静默跳过。
    /// </summary>
    public class HapticsFeedback : MonoBehaviour
    {
        void OnEnable()
        {
            EventBus.Subscribe<MedicalObjectSelected>(OnMedicalSelected);
            EventBus.Subscribe<QuestCompletedSignal>(OnQuestCompleted);
            EventBus.Subscribe<ChallengeFinishedSignal>(OnChallengeFinished);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<MedicalObjectSelected>(OnMedicalSelected);
            EventBus.Unsubscribe<QuestCompletedSignal>(OnQuestCompleted);
            EventBus.Unsubscribe<ChallengeFinishedSignal>(OnChallengeFinished);
        }

        IEnumerator Start()
        {
            yield return null; // Start 顺序不定, 等一帧再接线
            var challenge = FindFirstObjectByType<ChallengeManager>();
            if (challenge != null) challenge.Answered += OnAnswered;

            foreach (var interactable in FindObjectsByType<XRBaseInteractable>(FindObjectsSortMode.None))
                interactable.selectEntered.AddListener(args =>
                {
                    if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor controller)
                        controller.SendHapticImpulse(0.3f, 0.05f);
                });
        }

        void OnMedicalSelected(MedicalObjectSelected _) => Pulse(0.35f, 0.06f);
        void OnQuestCompleted(QuestCompletedSignal _) => Pulse(0.7f, 0.2f);
        void OnChallengeFinished(ChallengeFinishedSignal _) => Pulse(1.0f, 0.3f);
        void OnAnswered(bool correct, ChallengeQuestion _) => Pulse(correct ? 0.4f : 0.9f, correct ? 0.12f : 0.3f);

        static void Pulse(float amplitude, float duration)
        {
            foreach (var controller in FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor>(FindObjectsSortMode.None))
                controller.SendHapticImpulse(amplitude, duration);
        }
    }
}
