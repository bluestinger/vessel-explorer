using UnityEngine;
using TMPro;

namespace VesselExplorer.Gameplay
{
    /// <summary>任务进度面板: 5 行勾选 + 当前提示。userHidden = 手动隐藏后不被流程强制弹出。</summary>
    public class QuestPanelUI : MonoBehaviour
    {
        public TextMeshProUGUI[] rows;
        public TextMeshProUGUI scoreLine;
        [System.NonSerialized] public RectTransform progressBar;
        public GameObject root;
        [HideInInspector] public bool userHidden;

        public void Refresh(QuestManager quests, bool show)
        {
            if (root != null) root.SetActive(show && !userHidden);
            if (quests == null) return;
            if (progressBar != null && quests.Quests.Count > 0)
                progressBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    560f * Mathf.Clamp01((float)quests.CompletedCount / quests.Quests.Count));
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                if (i >= quests.Quests.Count) { rows[i].text = ""; continue; }
                var q = quests.Quests[i];
                var done = i < quests.CompletedCount;
                var current = i == quests.CurrentIndex;
                rows[i].text = $"{(done ? "完成" : current ? "当前" : (i+1).ToString("00"))}   {q.title}";
                rows[i].color = done ? new Color32(98,232,208,255)
                    : current ? new Color32(255,207,112,255) : new Color32(185,207,220,255);
            }
            if (scoreLine != null)
                scoreLine.text = quests.AllDone
                    ? "任务全部完成! 进入知识挑战 →"
                    : $"任务进度 {quests.CompletedCount} / {quests.Quests.Count}";
        }
    }
}
