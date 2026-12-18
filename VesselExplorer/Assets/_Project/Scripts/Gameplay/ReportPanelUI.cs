using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VesselExplorer.Core;
using VesselExplorer.Data;
using VesselExplorer.Medical;

namespace VesselExplorer.Gameplay
{
    /// <summary>挑战结束后展示成绩、探索记录和逐题回顾。</summary>
    public class ReportPanelUI : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI questLine;
        public TextMeshProUGUI accuracyLine;
        public TextMeshProUGUI masteredLine;
        public Button returnButton;
        public Button restartButton;
        public KnowledgeGraphView graph;

        bool _wired;
        readonly HashSet<string> _explored = new HashSet<string>();
        Button _toggle;
        TextMeshProUGUI _toggleLabel;

        void OnEnable()
        {
            if (_wired) return;
            _wired = true;
            if (graph != null && returnButton != null)
            {
                // Clone the styled control before wiring up the navigation actions.
                _toggle = Instantiate(returnButton, transform, false);
                _toggle.name = "GraphToggle";
                var rect = (RectTransform)_toggle.transform;
                rect.anchoredPosition = new Vector2(0f, -136f);
                rect.sizeDelta = new Vector2(500f, 62f);
                _toggleLabel = _toggle.GetComponentInChildren<TextMeshProUGUI>();
                _toggleLabel.rectTransform.sizeDelta = rect.sizeDelta;
                _toggleLabel.text = "查看知识图谱";
                _toggle.image.color = new Color32(15, 116, 117, 255);
                _toggle.gameObject.AddComponent<VesselTabPress>();
                _toggle.onClick.AddListener(() => SetGraph(!graph.IsOpen));
            }
            if (returnButton != null)
                returnButton.onClick.AddListener(() => SceneFlowController.ReturnToLab());
            if (restartButton != null)
                restartButton.onClick.AddListener(() =>
                {
                    SaveStore.ClearProgress(); // P1-3: 重新探索 = 清档重来
                    SceneFlowController.EnterArteryWorld();
                });
        }

        void SetGraph(bool open)
        {
            if (graph == null || _toggle == null) return;
            graph.SetOpen(open, (RectTransform)transform, _explored);
            var face = GetComponent<FaceCamera>();
            face.followPosition = true;
            face.dock = graph.IsOpen ? FaceCamera.Dock.ReportLeft : FaceCamera.Dock.Free;
            _toggleLabel.text = graph.IsOpen ? "收起知识图谱" : "查看知识图谱";
            Debug.Log($"[VesselReport] graph={graph.IsOpen}");
        }

        public void Show(ScoreManager score, QuestManager quests, MedicalEntityDatabase db,
            IReadOnlyList<ChallengeQuestion> questions)
        {
            if (root != null) root.SetActive(true);
            SetGraph(false);
            if (questLine != null && quests != null)
                questLine.text = $"完成任务  {quests.CompletedCount} / {quests.Quests.Count}";
            if (accuracyLine != null && score != null)
                accuracyLine.text = score.ChallengeTotal > 0
                    ? $"答对题目  {score.ChallengeCorrect} / {score.ChallengeTotal}"
                    : "知识挑战  未参与";
            string review = BuildReview(score?.MasteredIds, quests?.Quests, db, questions, _explored);
            if (masteredLine == null) return;
            masteredLine.enableAutoSizing = true;
            masteredLine.fontSizeMin = 18f;
            masteredLine.fontSizeMax = 23f;
            masteredLine.text = review;
        }

        internal static string BuildReview(IEnumerable<string> saved, IReadOnlyList<QuestDefinition> quests,
            MedicalEntityDatabase db, IReadOnlyList<ChallengeQuestion> questions, HashSet<string> explored)
        {
            // 存档同时包含任务编号与实体编号。仅转换报告副本，图谱共用同一份探索记录。
            explored.Clear();
            if (saved != null) explored.UnionWith(saved);
            bool exercise = false;
            if (quests != null)
            {
                foreach (var quest in quests)
                {
                    if (!explored.Remove(quest.id)) continue;
                    if (quest.targetType == "SELECT_ENTITY") explored.Add(quest.targetId);
                    if (quest.targetType == "EXERCISE") exercise = true;
                }
            }
            var names = new SortedSet<string>(System.StringComparer.Ordinal);
            foreach (var id in explored)
            {
                // Keep the five standard targets on one line. The graph uses the full names.
                var name = id switch
                {
                    "plaque" => "斑块",
                    "pcsk9" => "PCSK9",
                    _ => KnowledgeGraphView.NodeLabel(db, id)
                };
                if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
            }
            if (exercise) names.Add("运动生理实验");
            var lines = new List<string>();
            if (names.Count > 0)
                lines.Add("<color=#84D8FF>已探索　" + string.Join(" · ", names) + "</color>");
            if (questions != null)
                foreach (var question in questions)
                    if (!string.IsNullOrWhiteSpace(question.review)) lines.Add(question.review);
            return lines.Count > 0 ? string.Join("\n", lines) : "暂无探索记录";
        }
    }
}
