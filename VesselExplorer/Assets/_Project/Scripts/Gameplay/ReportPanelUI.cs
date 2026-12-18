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
            LayoutReport();
            if (graph != null && returnButton != null)
            {
                // Clone the styled control before wiring up the navigation actions.
                _toggle = Instantiate(returnButton, transform, false);
                _toggle.name = "GraphToggle";
                var rect = (RectTransform)_toggle.transform;
                rect.anchoredPosition = new Vector2(0f, -184f);
                rect.sizeDelta = new Vector2(560f, 62f);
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

        // Apply the same geometry to the checked-in scene and regenerated scenes.
        void LayoutReport()
        {
            var panel = (RectTransform)transform;
            panel.sizeDelta = new Vector2(700f, 664f);
            ((RectTransform)panel.Find("Background")).sizeDelta = panel.sizeDelta;
            var handle = panel.Find("GrabHandle");
            if (handle != null) handle.localPosition = Vector3.up * (panel.rect.yMax + 20f);

            void Place(TMP_Text label, float x, float y, float width, float height, float size)
            {
                label.rectTransform.anchoredPosition = new Vector2(x, y);
                label.rectTransform.sizeDelta = new Vector2(width, height);
                label.fontSize = size;
            }
            Place(panel.Find("Title").GetComponent<TMP_Text>(), 0, 282, 640, 56, 38);
            Place(questLine, -158, 222, 304, 46, 31);
            Place(accuracyLine, 158, 222, 304, 46, 31);
            Place(masteredLine, 0, 16, 648, 312, 25);
            masteredLine.enableAutoSizing = true;
            masteredLine.fontSizeMin = 22f;
            masteredLine.fontSizeMax = 25f;
            masteredLine.lineSpacing = 2f;
            foreach (var button in new[] { returnButton, restartButton })
            {
                var rect = (RectTransform)button.transform;
                rect.anchoredPosition = new Vector2(button == returnButton ? -146f : 146f, -266f);
                rect.sizeDelta = new Vector2(268f, 60f);
                Place(button.GetComponentInChildren<TMP_Text>(), 0, 0, 268, 60, 30);
            }
        }

        void SetGraph(bool open)
        {
            if (graph == null || _toggle == null) return;
            graph.SetOpen(open, (RectTransform)transform, masteredLine.font, _explored);
            var face = GetComponent<FaceCamera>();
            face.dock = graph.IsOpen ? FaceCamera.Dock.ReportLeft : FaceCamera.Dock.ReportCenter;
            face.Recall();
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
                // The graph uses the full names.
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
            {
                // Wrap between terms so long names, e.g. 运动生理实验, stay intact.
                var terms = new List<string>(names);
                int first = terms.Count > 4 ? (terms.Count + 1) / 2 : terms.Count;
                var list = string.Join(" · ", terms.GetRange(0, first));
                if (first < terms.Count)
                    list += "\n<pos=4em>" + string.Join(" · ", terms.GetRange(first, terms.Count - first));
                lines.Add("<color=#84D8FF>已探索　" + list + "</color>");
            }
            if (questions != null)
                foreach (var question in questions)
                    if (!string.IsNullOrWhiteSpace(question.review)) lines.Add(question.review);
            return lines.Count > 0 ? string.Join("\n", lines) : "暂无探索记录";
        }
    }
}
