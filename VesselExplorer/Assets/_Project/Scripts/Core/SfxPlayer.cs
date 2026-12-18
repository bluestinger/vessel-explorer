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
    /// Scene-local one-shots and a separate, quiet vessel loop. The opening
    /// music is owned by the persistent GameManager.
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        public AudioCatalog catalog;
        [Range(0f, 1f)] public float volume = 0.8f;

        AudioSource _source;
        AudioSource _ambience;
        AudioSource _tutorVoice;
        ChallengeManager _challenge;

        void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            if (gameObject.scene.name != SceneNames.VesselMicroWorld ||
                catalog == null || catalog.vesselAmbience == null) return;

            var bed = new GameObject("VesselAmbience");
            bed.transform.SetParent(transform, false);
            _ambience = bed.AddComponent<AudioSource>();
            _ambience.playOnAwake = false;
            _ambience.spatialBlend = 0f;
            _ambience.loop = true;
            _ambience.clip = catalog.vesselAmbience;
            _ambience.volume = 0f;
            _tutorVoice = FindFirstObjectByType<TutorController>()?.voiceSource;
        }

        void Update()
        {
            if (_ambience == null) return;
            // Quickly make room for speech, then return to the normal level gently.
            bool speaking = _tutorVoice != null && _tutorVoice.isPlaying;
            float target = speaking ? 0.055f : 0.19f;
            _ambience.volume = Mathf.MoveTowards(_ambience.volume, target,
                (speaking ? 1.1f : 0.18f) * Time.unscaledDeltaTime);
        }

        void OnEnable()
        {
            if (_ambience != null)
            {
                _ambience.volume = 0f;
                _ambience.Play();
            }
            EventBus.Subscribe<MedicalObjectSelected>(OnMedicalSelected);
            EventBus.Subscribe<QuestCompletedSignal>(OnQuestCompleted);
            EventBus.Subscribe<ChallengeFinishedSignal>(OnChallengeFinished);
            EventBus.Subscribe<ExerciseTrialCompleted>(OnExerciseTrial);
        }

        void OnDisable()
        {
            if (_ambience != null) _ambience.Stop();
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
