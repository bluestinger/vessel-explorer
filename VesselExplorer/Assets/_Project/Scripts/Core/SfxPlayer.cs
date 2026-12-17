using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using VesselExplorer.Gameplay;
using VesselExplorer.Medical;

namespace VesselExplorer.Core
{
    /// <summary>
    /// EventBus-driven SFX playback (2D one-shots). Wired with an AudioCatalog
    /// by the scene builders; missing clips are skipped silently so the TTS
    /// pipeline can be optional.
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        public AudioCatalog catalog;
        [Range(0f, 1f)] public float volume = 0.8f;

        AudioSource _source;
        ChallengeManager _challenge;

        void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        void OnEnable()
        {
            EventBus.Subscribe<MedicalObjectSelected>(OnMedicalSelected);
            EventBus.Subscribe<QuestCompletedSignal>(OnQuestCompleted);
            EventBus.Subscribe<ChallengeFinishedSignal>(OnChallengeFinished);
            EventBus.Subscribe<ExerciseTrialCompleted>(OnExerciseTrial);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<MedicalObjectSelected>(OnMedicalSelected);
            EventBus.Unsubscribe<QuestCompletedSignal>(OnQuestCompleted);
            EventBus.Unsubscribe<ChallengeFinishedSignal>(OnChallengeFinished);
            EventBus.Unsubscribe<ExerciseTrialCompleted>(OnExerciseTrial);
            if (_challenge != null) _challenge.Answered -= OnAnswered;
            _challenge = null;
        }

        // QuestFlow gotcha: 面板/管理者的 Awake 延迟, Start 顺序不定 → 等一帧再抓引用。
        System.Collections.IEnumerator Start()
        {
            yield return null;
            _challenge = FindFirstObjectByType<ChallengeManager>();
            if (_challenge != null) _challenge.Answered += OnAnswered;

            // 抓取/传送区: 逐可交互物挂 selectEntered(XRI 3 无 manager 级全局事件)。
            foreach (var grab in FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None))
                grab.selectEntered.AddListener(_ => Play("grab"));
            foreach (var area in FindObjectsByType<TeleportationArea>(FindObjectsSortMode.None))
                area.selectEntered.AddListener(_ => Play("teleport"));
        }

        void OnMedicalSelected(MedicalObjectSelected _) => Play("select");
        void OnQuestCompleted(QuestCompletedSignal _) => Play("quest_done");
        void OnChallengeFinished(ChallengeFinishedSignal _) => Play("challenge_complete");
        void OnExerciseTrial(ExerciseTrialCompleted _) => Play("heartbeat");
        void OnAnswered(bool correct, ChallengeQuestion _) => Play(correct ? "correct" : "wrong");

        void Play(string name)
        {
            var clip = catalog != null ? catalog.Get(name) : null;
            if (clip != null) _source.PlayOneShot(clip, volume);
        }
    }
}
