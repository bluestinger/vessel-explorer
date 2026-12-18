using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VesselExplorer.Core;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// Knowledge panel (demo.md 场景2 医学解释面板): entity name + description +
    /// related concepts/entities resolved from the Data-driven database, with
    /// review-status badge, close button and related-object highlighting.
    /// </summary>
    public class InfoBubble : MonoBehaviour
    {
        public TextMeshProUGUI Title;
        public TextMeshProUGUI Body;
        public TextMeshProUGUI Related;
        public Button CloseButton;
        public float showDuration = 12f;
        [HideInInspector] public bool userHidden; // 手动隐藏后选中不再自动弹出, 按 B 恢复

        float _hideAt;
        string _lastEntityId;
        MedicalObjectSelected? _lastSelection;

        void Awake()
        {
            AnchorPanelTop();
            if (CloseButton != null) CloseButton.onClick.AddListener(Hide);
            // Automatic timeout hides the canvas. Keep listening for the next selection.
            EventBus.Subscribe<MedicalObjectSelected>(OnSelected);
        }

        void OnDestroy() => EventBus.Unsubscribe<MedicalObjectSelected>(OnSelected);

        void OnEnable()
        {
            if (Title != null && !string.IsNullOrEmpty(Title.text))
                _hideAt = Time.time + showDuration;
        }

        void OnSelected(MedicalObjectSelected evt)
        {
            // E-38: 挑战/报告期间不再弹知识面板 — 解释文案与知识面板同源, 会叠字。
            var gm = GameManager.Instance;
            if (gm != null && (gm.State == AppState.ChallengeRoom || gm.State == AppState.Report)) return;
            var env = FindFirstObjectByType<VesselEnvironment>();
            if (env?.Database == null) return;
            if (!env.Database.TryGetEntity(evt.EntityId, out var entity)) return;
            _lastSelection = evt;
            if (userHidden) return; // 手动隐藏期间保持隐藏(热键 B 恢复)

            // Clear the previous highlight before moving on.
            if (!string.IsNullOrEmpty(_lastEntityId) && _lastEntityId != evt.EntityId)
                env.HighlightRelated(_lastEntityId, false);
            _lastEntityId = evt.EntityId;
            env.HighlightRelated(evt.EntityId, true);

            gameObject.SetActive(true);
            if (Title != null) Title.text = entity.name;
            if (Body != null)
            {
                var review = entity.knowledge?.reviewStatus == "draft" ? "\n\n[待医学专家审核]" : "";
                Body.text = (entity.knowledge?.description ?? "") + review;
            }
            if (Related != null) Related.text = BuildRelatedText(env, entity);
            LayoutContent();
            _hideAt = Time.time + showDuration;
        }

        // Keep the original top edge and grab point fixed as the card grows downwards.
        void AnchorPanelTop()
        {
            var panel = (RectTransform)transform;
            float top = panel.rect.yMax;
            panel.pivot = new Vector2(panel.pivot.x, 1f);
            var face = GetComponent<FaceCamera>();
            if (face != null) face.offset.y += top * panel.localScale.y;
            var handle = panel.Find("GrabHandle");
            if (handle != null) handle.localPosition -= Vector3.up * top;

            var background = panel.Find("Background") as RectTransform;
            if (background == null) return;
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
        }

        static float TextHeight(TextMeshProUGUI label)
        {
            if (label == null || string.IsNullOrEmpty(label.text)) return 0f;
            // Use TMP's actual wrapping, including explicit line breaks and the review notice.
            return Mathf.Ceil(label.GetPreferredValues(label.rectTransform.rect.width, Mathf.Infinity).y);
        }

        void LayoutContent()
        {
            const RectTransform.Edge top = RectTransform.Edge.Top;
            const float headerInset = 17f, bottomPadding = 24f;
            float headerHeight = Mathf.Max(56f, TextHeight(Title));
            if (Title != null) Title.rectTransform.SetInsetAndSizeFromParentEdge(top, headerInset, headerHeight);
            if (CloseButton != null)
            {
                var close = (RectTransform)CloseButton.transform;
                close.SetInsetAndSizeFromParentEdge(top, headerInset + (headerHeight - close.rect.height) * .5f, close.rect.height);
            }

            float y = headerInset + headerHeight;
            PlaceText(Body, 10f);
            PlaceText(Related, 14f);
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, y + bottomPadding);

            void PlaceText(TextMeshProUGUI label, float gap)
            {
                if (label == null) return;
                float height = TextHeight(label);
                if (height > 0f) y += gap;
                label.rectTransform.SetInsetAndSizeFromParentEdge(top, y, height);
                y += height;
            }
        }

        static string BuildRelatedText(VesselEnvironment env, Data.MedicalEntityData entity)
        {
            var ids = new List<string>();
            foreach (var r in env.Database.Relationships)
            {
                if (r.from == entity.id) ids.Add(r.to);
                else if (r.to == entity.id) ids.Add(r.from);
            }
            if (entity.knowledge?.relatedConcepts != null)
                ids.AddRange(entity.knowledge.relatedConcepts);

            var lines = new List<string>();
            var seen = new HashSet<string>();
            foreach (var id in ids)
            {
                if (!seen.Add(id)) continue;
                if (env.Database.TryGetConcept(id, out var concept)) lines.Add($"· {concept.name}");
                else if (env.Database.TryGetEntity(id, out var related)) lines.Add($"· {related.name}");
            }
            return lines.Count > 0 ? "关联:\n" + string.Join("\n", lines) : "";
        }

        public void Recall()
        {
            userHidden = false;
            GetComponent<FaceCamera>()?.Recall();
            if (_lastSelection.HasValue)
            {
                // Restore the latest card without broadcasting a second quest selection.
                OnSelected(_lastSelection.Value);
                return;
            }
            gameObject.SetActive(true);
            Title.text = "知识面板";
            Body.text = "用手柄射线对准样本，按握把键查看说明和关联知识。";
            Related.text = "";
            LayoutContent();
            _hideAt = Time.time + showDuration;
        }

        public void Hide()
        {
            userHidden = true;
            gameObject.SetActive(false);
            var env = FindFirstObjectByType<VesselEnvironment>();
            if (!string.IsNullOrEmpty(_lastEntityId) && env != null)
                env.HighlightRelated(_lastEntityId, false);
        }

        public void ResetPanel()
        {
            HideByTimeout();
            _lastSelection = null;
            userHidden = false;
        }

        /// <summary>显示到期自动收起(E-35: 超时隐藏 ≠ 手动关闭, 不置 userHidden —
        /// 否则开局 _hideAt=0 的那次收起会把面板"锁死", 之后选中实体不再弹出)。</summary>
        void Update()
        {
            if (gameObject.activeSelf && Time.time >= _hideAt) HideByTimeout();
        }

        void HideByTimeout()
        {
            gameObject.SetActive(false);
            var env = FindFirstObjectByType<VesselEnvironment>();
            if (!string.IsNullOrEmpty(_lastEntityId) && env != null)
                env.HighlightRelated(_lastEntityId, false);
            _lastEntityId = null;
        }
    }
}
