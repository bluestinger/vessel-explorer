using UnityEngine;
using TMPro;
using VesselExplorer.Core;
using VesselExplorer.Medical;

namespace VesselExplorer.Gameplay
{
    /// <summary>
    /// AI 导师 (demo.md 九.3.G): scripted state-machine tutor — 任务介绍/知识解释/
    /// 操作提示/错误纠正/任务总结, all lines from Data/Quests/tutor_lines.json.
    /// 第一版不接 LLM (demo.md 2.3)。配音走 AudioCatalog 的 tutor_{key} 条目(可选)。
    /// </summary>
    public class TutorController : MonoBehaviour
    {
        public TextAsset tutorLinesSource;
        public GameObject bubbleRoot;
        public TextMeshPro bubbleText;
        public float lineDuration = 6f;
        [Header("Voice (P0-2, builder wired, optional)")]
        public AudioCatalog audioCatalog;
        public AudioSource voiceSource;

        TutorLinesData _lines;
        float _hideAt;
        string _currentKey;

        void Start()
        {
            _lines = TutorLinesData.FromJson(tutorLinesSource != null ? tutorLinesSource.text : null);
            EventBus.Subscribe<QuestCompletedSignal>(OnQuestCompleted);
            EventBus.Subscribe<ChallengeFinishedSignal>(OnChallengeFinished);
            ShowLine("welcome");
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe<QuestCompletedSignal>(OnQuestCompleted);
            EventBus.Unsubscribe<ChallengeFinishedSignal>(OnChallengeFinished);
        }

        void OnQuestCompleted(QuestCompletedSignal s) => ShowLine($"done_{s.Id}");
        void OnChallengeFinished(ChallengeFinishedSignal s) => ShowLine("report", null, 10f);

        /// <summary>Announce the current quest's hint (wired by QuestFlowController).</summary>
        public void SayTask(string questId, string fallbackHint) =>
            ShowLine($"task_{questId}", fallbackHint);

        public void SayChallengeWrong() => ShowLine("challenge_wrong", null, 4f);
        public void SayChallengeIntro() => ShowLine("challenge_intro", null, 8f);

        public void ShowLine(string key, string fallback = null, float duration = 6f)
        {
            _currentKey = key;
            var text = fallback;
            if (_lines?.lines != null && _lines.lines.TryGetValue(key, out var line)) text = line;
            if (string.IsNullOrEmpty(text)) return;

            if (bubbleRoot != null) bubbleRoot.SetActive(true);
            if (bubbleText != null) bubbleText.text = text;
            PlayVoice(key);
            _hideAt = Time.time + duration;
        }

        void PlayVoice(string key)
        {
            var clip = audioCatalog != null ? audioCatalog.Get("tutor_" + key) : null;
            if (clip != null && voiceSource != null)
            {
                // PlayOneShot 不打断前一条 → 欢迎语与任务提示会同时说(两组声音重叠)。
                // 语音永远"打断式"播报: 新台词先停旧台词。
                voiceSource.Stop();
                voiceSource.PlayOneShot(clip);
            }
        }

        void Update()
        {
            if (bubbleRoot != null && bubbleRoot.activeSelf && Time.time >= _hideAt)
                bubbleRoot.SetActive(false);
        }
    }

    /// <summary>悬浮动画已拆分至 TutorHover.cs (E-30: 一类一文件)。</summary>
    public struct ChallengeFinishedSignal { }


}
