using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VesselExplorer.Core;
using VesselExplorer.Medical;

namespace VesselExplorer.Gameplay
{
    /// <summary>
    /// Runtime wiring for the quest flow (editor-built scenes cannot serialize
    /// C# event subscriptions): quest progress → tutor lines → challenge →
    /// report, in one place.
    /// 一类一文件 (E-30): 多类 .cs 文件的 MonoScript 解析歧义会把同文件组件
    /// 错映射成首个类, 拆分后每个类有独立 GUID, 引用不再串类。
    /// </summary>
    public class QuestFlowController : MonoBehaviour
    {
        public VesselEnvironment environment;
        public QuestManager quests;
        public ScoreManager score;
        public ChallengeManager challenge;
        public TutorController tutor;
        public QuestPanelUI questPanel;
        public ChallengePanelUI challengePanel;
        public ReportPanelUI reportPanel;
        public GameObject arteryPanel;
        public InfoBubble infoBubble;

        IEnumerator Start()
        {
            yield return null; // let QuestManager/ChallengeManager parse their data first

            // A restored challenge may finish before the welcome audio has ended.
            if (challenge != null) challenge.ChallengeFinished += ShowReport;

            Debug.Log($"[QuestFlow] wire: quests={(quests != null ? "ok" : "NULL")} " +
                $"count={quests?.Quests.Count ?? -1} panel={(questPanel != null ? "ok" : "NULL")} " +
                $"rows={questPanel?.rows?.Length ?? -1} rootActive={questPanel?.root?.activeSelf}");

            if (quests != null)
            {
                // P1-1/P1-3: 任务目标实体计入掌握节点(图谱点亮) + 进度落存档。
                quests.QuestCompleted += q =>
                {
                    if (q != null && q.targetType == "SELECT_ENTITY") score?.AddMastered(q.targetId);
                    SaveStore.SaveProgress(CompletedQuestIds(), score?.MasteredIds ?? (IEnumerable<string>)System.Array.Empty<string>(),
                        score?.ChallengeTotal ?? 0, score?.ChallengeCorrect ?? 0);
                };
                quests.QuestAdvanced += q =>
                {
                    questPanel?.Refresh(quests, !quests.AllDone);
                    if (q != null) tutor?.SayTask(q.id, q.hint);
                };
                quests.ChainFinished += _ => BeginChallengeSequence();

                // P1-3 存档恢复: 已完成任务直接推进; 全部完成则直接进入挑战。
                var done = SaveStore.CompletedQuests();
                var mastered = SaveStore.MasteredNodes();
                quests.RestoreCompleted(done, mastered);
                if (quests.CompletedCount > 0)
                {
                    score?.Restore(mastered, SaveStore.ChallengeTotal(), SaveStore.ChallengeCorrect());
                    if (quests.CompletedCount > done.Length)
                        SaveStore.SaveProgress(CompletedQuestIds(), mastered, SaveStore.ChallengeTotal(), SaveStore.ChallengeCorrect());
                    Debug.Log($"[QuestFlow] restored save: {quests.CompletedCount}/{quests.Quests.Count} quests, " +
                              $"{score?.MasteredIds.Count ?? 0} mastered nodes");
                    if (quests.AllDone) BeginChallengeSequence();
                }

                questPanel?.Refresh(quests, !quests.AllDone);
                Debug.Log($"[QuestFlow] after initial Refresh: rows[0]='{questPanel?.rows[0]?.text}' " +
                    $"score='{questPanel?.scoreLine?.text}' rootActive={questPanel?.root?.activeSelf}");
                // 欢迎语配音 ~5s, 等它讲完再报首个任务(否则两条语音同帧起播 — 即便有打断也是生硬切换)。
                yield return new WaitForSeconds(5f);
                var current = quests.Current;
                if (current != null) tutor?.SayTask(current.id, current.hint);
            }

        }

        void OnDestroy()
        {
            if (challenge != null) challenge.ChallengeFinished -= ShowReport;
        }

        void ShowReport(IReadOnlyList<ChallengeQuestion> questions)
        {
            arteryPanel?.SetActive(false);
            infoBubble?.Hide();
            questPanel?.Refresh(quests, false);
            reportPanel?.Show(score, quests, environment?.Database, questions);
            SaveStore.SaveProgress(CompletedQuestIds(), score?.MasteredIds ?? (IEnumerable<string>)System.Array.Empty<string>(),
                score?.ChallengeTotal ?? 0, score?.ChallengeCorrect ?? 0);
        }

        void BeginChallengeSequence()
        {
            tutor?.SayChallengeIntro();
            challengePanel?.Begin();
            questPanel?.Refresh(quests, false);
            // E-38: 挑战/报告独占视野 — 收起主面板与知识面板, 避免半透明 HUD 叠字遮挡。
            arteryPanel?.SetActive(false);
            // 旧场景未重建时 infoBubble 序列化引用为空 → 运行时兜底查找(只重编译即生效)。
            var bubble = infoBubble != null ? infoBubble : FindFirstObjectByType<InfoBubble>();
            bubble?.Hide();
        }

        List<string> CompletedQuestIds()
        {
            var ids = new List<string>();
            if (quests == null) return ids;
            for (int i = 0; i < quests.CurrentIndex && i < quests.Quests.Count; i++)
                ids.Add(quests.Quests[i].id);
            return ids;
        }
    }
}
