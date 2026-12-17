using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VesselExplorer.Core;
using VesselExplorer.Data;
using VesselExplorer.Medical;

namespace VesselExplorer.Gameplay
{
    /// <summary>学习报告面板 (demo.md 场景4): 完成率/正确率/已掌握节点/导师总结。</summary>
    public class ReportPanelUI : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI questLine;
        public TextMeshProUGUI accuracyLine;
        public TextMeshProUGUI masteredLine;
        public Button returnButton;
        public Button restartButton;

        bool _wired;

        void OnEnable()
        {
            if (_wired) return;
            _wired = true;
            if (returnButton != null)
                returnButton.onClick.AddListener(() => SceneFlowController.ReturnToLab());
            if (restartButton != null)
                restartButton.onClick.AddListener(() =>
                {
                    SaveStore.ClearProgress(); // P1-3: 重新探索 = 清档重来
                    SceneFlowController.EnterArteryWorld();
                });
        }

        public void Show(ScoreManager score, QuestManager quests, MedicalEntityDatabase db)
        {
            if (root != null) root.SetActive(true);
            if (questLine != null && quests != null)
                questLine.text = $"任务完成率  {quests.CompletedCount} / {quests.Quests.Count}";
            if (accuracyLine != null && score != null)
                accuracyLine.text = score.ChallengeTotal > 0
                    ? $"知识挑战正确率  {score.ChallengeCorrect} / {score.ChallengeTotal}"
                    : "知识挑战  未参与";
            if (masteredLine != null)
            {
                if (score == null || score.MasteredIds.Count == 0) { masteredLine.text = "已掌握节点  —"; return; }
                var names = new List<string>();
                foreach (var id in score.MasteredIds)
                {
                    if (db != null && db.TryGetEntity(id, out var e)) names.Add(e.name);
                    else if (db != null && db.TryGetConcept(id, out var c)) names.Add(c.name);
                    else names.Add(id);
                }
                masteredLine.text = "已掌握知识节点\n· " + string.Join("\n· ", names);
            }
        }
    }
}
