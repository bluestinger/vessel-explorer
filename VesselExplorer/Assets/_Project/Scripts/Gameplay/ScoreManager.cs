using System.Collections.Generic;
using UnityEngine;
using VesselExplorer.Core;
using VesselExplorer.Medical;

namespace VesselExplorer.Gameplay
{
    /// <summary>
    /// 得分与掌握节点统计 (demo.md 场景4 学习报告): quests completed, challenge
    /// accuracy, and the set of knowledge nodes the learner actually touched.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public HashSet<string> MasteredIds { get; } = new HashSet<string>();
        public int QuestsCompleted { get; private set; }
        public int ChallengeCorrect { get; private set; }
        public int ChallengeTotal { get; private set; }

        // 构造函数订阅: EditMode 测试(AddComponent 不触发 OnEnable)也能收到信号;
        // EventBus.Subscribe 自带去重, OnEnable 重订阅是无害 no-op。
        public ScoreManager()
        {
            Subscribe();
        }

        void OnEnable() => Subscribe();

        void OnDisable() => Unsubscribe();

        void OnDestroy() => Unsubscribe();

        void Subscribe()
        {
            EventBus.Subscribe<MedicalObjectSelected>(OnSelected);
            EventBus.Subscribe<QuestCompletedSignal>(OnQuestCompleted);
        }

        void Unsubscribe()
        {
            EventBus.Unsubscribe<MedicalObjectSelected>(OnSelected);
            EventBus.Unsubscribe<QuestCompletedSignal>(OnQuestCompleted);
        }

        void OnSelected(MedicalObjectSelected evt)
        {
            if (!string.IsNullOrEmpty(evt.EntityId)) MasteredIds.Add(evt.EntityId);
        }

        void OnQuestCompleted(QuestCompletedSignal signal)
        {
            QuestsCompleted++;
            if (!string.IsNullOrEmpty(signal.Id)) MasteredIds.Add(signal.Id);
        }

        /// <summary>P1-1/P1-3: 任务完成时把目标实体记入掌握节点(图谱点亮); 存档恢复用。</summary>
        public void AddMastered(string id)
        {
            if (!string.IsNullOrEmpty(id)) MasteredIds.Add(id);
        }

        /// <summary>P1-3: 存档恢复(场景进入时由 QuestFlowController 调用)。</summary>
        public void Restore(IEnumerable<string> masteredIds, int challengeTotal, int challengeCorrect)
        {
            foreach (var id in masteredIds) AddMastered(id);
            ChallengeTotal = challengeTotal;
            ChallengeCorrect = challengeCorrect;
        }

        // A restored score belongs to the previous report. Keep all exploration progress.
        public void BeginChallenge()
        {
            ChallengeTotal = 0;
            ChallengeCorrect = 0;
        }

        public void RecordChallenge(bool correct)
        {
            ChallengeTotal++;
            if (correct) ChallengeCorrect++;
        }
    }

    /// <summary>Internal quest-completion signal for score tracking.</summary>
    public struct QuestCompletedSignal
    {
        public string Id;
    }
}
