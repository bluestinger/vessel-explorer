using UnityEngine;
using TMPro;

namespace VesselExplorer.Gameplay
{
    /// <summary>任务进度面板: 5 行勾选 + 当前提示。userHidden = 手动隐藏后不被流程强制弹出。</summary>
    public class QuestPanelUI : MonoBehaviour
    {
        public TextMeshProUGUI[] rows;
        public TextMeshProUGUI scoreLine;
        public GameObject root;
        [HideInInspector] public bool userHidden;

        public void Refresh(QuestManager quests, bool show)
        {
            if (root != null) root.SetActive(show && !userHidden);
            if (quests == null) return;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                if (i >= quests.Quests.Count) { rows[i].text = ""; continue; }
                var q = quests.Quests[i];
                var done = i < quests.CompletedCount;
                var current = i == quests.CurrentIndex;
                rows[i].text = $"{(done ? "✔" : current ? "▶" : "□")} {q.title}";
                rows[i].color = done ? new Color(0.5f, 0.9f, 0.5f)
                    : current ? new Color(1f, 0.85f, 0.4f) : new Color(0.75f, 0.78f, 0.82f);
            }
            if (scoreLine != null)
                scoreLine.text = quests.AllDone
                    ? "任务全部完成! 进入知识挑战 →"
                    : $"任务进度 {quests.CompletedCount} / {quests.Quests.Count}";
        }
    }
}
