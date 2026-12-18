using System;
using System.Collections.Generic;
using UnityEngine;
using VesselExplorer.Core;
using VesselExplorer.Medical;

namespace VesselExplorer.Gameplay
{
    /// <summary>
    /// 线性任务链状态机 (demo.md 场景4): data-driven quests from
    /// Data/Quests/quest_chain.json, advanced by EventBus signals.
    /// SELECT_ENTITY quests are satisfied by the player selecting the target
    /// entity; EXERCISE quests by ExerciseTrialCompleted.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        public TextAsset questChainSource;
        public VesselEnvironment environment; // database for mastered-node tracking

        public event Action<QuestDefinition> QuestCompleted;
        public event Action<QuestDefinition> QuestAdvanced;
        public event Action<IReadOnlyList<QuestDefinition>> ChainFinished;

        public IReadOnlyList<QuestDefinition> Quests { get; private set; } = Array.Empty<QuestDefinition>();
        public int CurrentIndex { get; private set; }
        public int CompletedCount => CurrentIndex;
        public QuestDefinition Current =>
            CurrentIndex < Quests.Count ? Quests[CurrentIndex] : null;
        public bool AllDone => CurrentIndex >= Quests.Count;

        void Start()
        {
            Load(questChainSource != null ? questChainSource.text : null);
        }

        public void Load(string json)
        {
            var chain = QuestChainData.FromJson(json);
            Quests = chain?.quests ?? new List<QuestDefinition>();
            CurrentIndex = 0;
            EventBus.Subscribe<MedicalObjectSelected>(OnEntitySelected);
            EventBus.Subscribe<ExerciseTrialCompleted>(OnExerciseCompleted);
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe<MedicalObjectSelected>(OnEntitySelected);
            EventBus.Unsubscribe<ExerciseTrialCompleted>(OnExerciseCompleted);
        }

        void OnEntitySelected(MedicalObjectSelected evt) => Satisfy(evt.EntityId);
        void OnExerciseCompleted(ExerciseTrialCompleted evt) => Satisfy("__exercise__");

        /// <summary>P1-3 存档恢复: 把已完成任务直接推进(不发信号/不重复计分)。</summary>
        public void RestoreCompleted(IReadOnlyList<string> completedIds, IReadOnlyList<string> masteredIds = null)
        {
            var done = new HashSet<string>(completedIds);
            // Old saves wrote the completed list one step late. ScoreManager already
            // recorded the exact quest ID. An entity ID alone never earns a quest.
            if (masteredIds != null) done.UnionWith(masteredIds);
            while (Current != null && done.Contains(Current.id))
                CurrentIndex++;
        }

        /// <summary>Testable core: try to satisfy the current quest with a signal id.</summary>
        public void Satisfy(string signalId)
        {
            var current = Current;
            if (current == null) return;
            var satisfied = current.targetType == "EXERCISE"
                ? signalId == "__exercise__"
                : signalId == current.targetId;
            if (!satisfied) return;

            // The completion callback saves immediately and must see the new index.
            CurrentIndex++;
            EventBus.Publish(new QuestCompletedSignal { Id = current.id });
            QuestCompleted?.Invoke(current);
            if (environment?.Database != null && current.targetType == "SELECT_ENTITY")
                Debug.Log($"[Quest] completed: {current.id}");
            QuestAdvanced?.Invoke(Current);
            if (AllDone)
            {
                CoreSystems.Ensure().SetState(AppState.ChallengeRoom);
                ChainFinished?.Invoke(Quests);
            }
        }
    }
}
