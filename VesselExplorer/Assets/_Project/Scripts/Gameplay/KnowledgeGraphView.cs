using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VesselExplorer.Data;
using VesselExplorer.Medical;

namespace VesselExplorer.Gameplay
{
    /// <summary>
    /// 学习报告右侧的知识图谱。首次展开时构建，重复打开时刷新掌握状态。
    /// </summary>
    public class KnowledgeGraphView : MonoBehaviour
    {
        public VesselEnvironment environment;
        HashSet<string> _explored;

        [Header("Materials (builder wired)")]
        public Material nodeLitMaterial;
        public Material nodeDimMaterial;
        public Material edgeMaterial;
        public Material edgeLitMaterial;

        [Header("Layout")]
        public float entityNodeScale = 0.16f;
        public float conceptNodeScale = 0.11f;

        // Order the authored network so the fourteen relationships do not cross.
        // Only the database determines which nodes and edges are present.
        static readonly string[] LayoutOrder =
        {
            "LDL_RECEPTOR", "pcsk9", "LIPID_METABOLISM",
            "APOB", "ldl_particle", "LDL_C",
            "endothelium", "ATHEROSCLEROSIS", "plaque",
            "ENDOTHELIAL_DYSFUNCTION", "foam_cell", "LUMINAL_STENOSIS",
            "MODIFIED_LDL", "macrophage"
        };

        RectTransform _root;
        TMP_FontAsset _font;
        public bool IsOpen => _root != null && _root.gameObject.activeSelf;
        readonly Dictionary<string, Transform> _nodes = new Dictionary<string, Transform>();
        readonly Dictionary<string, TMP_Text> _labels = new Dictionary<string, TMP_Text>();
        readonly Dictionary<string, float> _baseScales = new Dictionary<string, float>();
        readonly List<(Image line, string from, string to)> _edges =
            new List<(Image, string, string)>();

        Material _litMat, _dimMat, _edgeMat, _edgeLitMat;

        public void SetOpen(bool open, RectTransform report, TMP_FontAsset font, HashSet<string> explored)
        {
            if (open && _root == null)
            {
                _font = font;
                Build(report);
            }
            if (_root == null) return;
            _explored = explored;
            if (open) RefreshMastery();
            _root.gameObject.SetActive(open);
        }

        void Build(RectTransform report)
        {
            var db = environment?.Database;
            if (db == null) return;
            _litMat = nodeLitMaterial;
            _dimMat = nodeDimMaterial;
            _edgeMat = edgeMaterial;
            _edgeLitMat = edgeLitMaterial;

            // Sharing the report canvas keeps depth, yaw and grab motion identical.
            var background = Instantiate(report.Find("Background").GetComponent<Image>(), report, false);
            background.name = "GraphRoot";
            background.raycastTarget = false;
            _root = background.rectTransform;
            _root.anchoredPosition = new Vector2(report.rect.width * FaceCamera.ReportSpacing, 0f);
            _root.gameObject.SetActive(false);
            var title = Text("GraphTitle", "知识图谱", new Vector2(-191f, 282f), 240f, 37f);
            title.fontStyle |= FontStyles.Bold;
            title.alignment = TextAlignmentOptions.Left;
            var hint = Text("Legend", "蓝色节点表示已探索", new Vector2(161f, 282f), 300f, 25f);
            hint.alignment = TextAlignmentOptions.Right;
            hint.color = new Color32(132, 216, 255, 255);
            var ids = new List<string>();
            foreach (var r in db.Relationships)
            {
                Collect(r.from);
                Collect(r.to);
            }

            void Collect(string id)
            {
                if (!ids.Contains(id) && NodeLabel(db, id) != null) ids.Add(id);
            }
            int Order(string id)
            {
                int index = System.Array.IndexOf(LayoutOrder, id);
                return index < 0 ? int.MaxValue : index;
            }
            ids.Sort((a, b) => Order(a).CompareTo(Order(b)));
            PlaceNodes(db, ids);

            for (int i = 0; i < db.Relationships.Count; i++)
            {
                var r = db.Relationships[i];
                if (!_nodes.TryGetValue(r.from, out var from) || !_nodes.TryGetValue(r.to, out var to))
                    continue;
                var line = new GameObject($"edge_{i}_{r.from}_{r.to}", typeof(Image)).GetComponent<Image>();
                line.raycastTarget = false;
                var rect = line.rectTransform;
                rect.SetParent(_root, false);
                rect.SetAsFirstSibling();
                Vector2 delta = to.localPosition - from.localPosition;
                rect.anchoredPosition = (from.localPosition + to.localPosition) * 0.5f;
                rect.sizeDelta = new Vector2(delta.magnitude, 3f);
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                _edges.Add((line, r.from, r.to));
            }
        }

        TextMeshProUGUI Text(string key, string caption, Vector2 pos, float width, float fontSize)
        {
            var label = new GameObject(key, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(_root, false);
            label.rectTransform.anchoredPosition = pos;
            label.rectTransform.sizeDelta = new Vector2(width, fontSize + 12f);
            // Runtime-created TMP labels otherwise use the Latin-only project default.
            label.font = _font;
            label.raycastTarget = false;
            label.text = caption;
            label.enableAutoSizing = true;
            label.fontSizeMin = 21f;
            label.fontSizeMax = fontSize;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        internal static string NodeLabel(MedicalEntityDatabase db, string id)
        {
            if (db == null) return null;
            if (db.TryGetEntity(id, out var entity))
                return id == "ldl_particle" ? "LDL 颗粒" : entity.name;
            if (!db.TryGetConcept(id, out var concept)) return null;
            return id switch
            {
                "LDL_C" => "LDL-C",
                "APOB" => "载脂蛋白 B",
                "MODIFIED_LDL" => "经修饰的 LDL",
                _ => concept.name
            };
        }

        void PlaceNodes(MedicalEntityDatabase db, List<string> ids)
        {
            const int columns = 3;
            int rows = (ids.Count + columns - 1) / columns;
            float stepY = (_root.rect.height - 228f) / Mathf.Max(1, rows - 1);
            for (int i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                bool entity = db.TryGetEntity(id, out _);
                int row = i / columns;
                int count = Mathf.Min(columns, ids.Count - row * columns);
                float x = (i % columns - (count - 1) * .5f) * 218f;
                var pos = new Vector3(x, _root.rect.height * .5f - 142f - row * stepY, -14f);

                var node = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                node.GetComponent<Collider>().enabled = false;
                Destroy(node.GetComponent<Collider>());
                node.name = $"node_{id}";
                node.transform.SetParent(_root, false);
                node.transform.localPosition = pos;
                float diameter = (entity ? entityNodeScale : conceptNodeScale) * 150f;
                node.transform.localScale = Vector3.one * diameter;
                if (_dimMat != null) node.GetComponent<Renderer>().sharedMaterial = _dimMat;
                _nodes[id] = node.transform;
                _baseScales[id] = diameter;

                var name = NodeLabel(db, id);
                var at = new Vector2(pos.x, pos.y - 35f);
                var plate = new GameObject("Caption", typeof(Image)).GetComponent<Image>();
                plate.rectTransform.SetParent(_root, false);
                plate.rectTransform.anchoredPosition = at;
                plate.rectTransform.sizeDelta = new Vector2(206f, 38f);
                plate.color = new Color32(12, 32, 48, 255);
                plate.raycastTarget = false;
                _labels[id] = Text($"label_{id}", name, at, 202f, entity ? 26f : 25f);
            }
        }

        void RefreshMastery()
        {
            var mastered = _explored;
            foreach (var kv in _nodes)
            {
                var lit = mastered != null && mastered.Contains(kv.Key);
                var rend = kv.Value.GetComponent<Renderer>();
                if (lit && _litMat != null) rend.sharedMaterial = _litMat;
                else if (!lit && _dimMat != null) rend.sharedMaterial = _dimMat;
                if (_labels.TryGetValue(kv.Key, out var label))
                    label.color = lit ? new Color32(132, 216, 255, 255) : new Color32(221, 231, 240, 255);
            }
            foreach (var (line, from, to) in _edges)
            {
                var bothLit = mastered != null && mastered.Contains(from) && mastered.Contains(to);
                var style = bothLit ? _edgeLitMat : _edgeMat;
                line.color = style != null ? style.color : Color.gray;
            }
        }

        void Update()
        {
            // 已掌握节点呼吸脉冲(报告镜头的活力来源)。
            var mastered = _explored;
            if (mastered == null || mastered.Count == 0 || _root == null || !_root.gameObject.activeSelf) return;
            var t = Time.unscaledTime * 3f;
            foreach (var kv in _baseScales)
            {
                if (!mastered.Contains(kv.Key) || !_nodes.TryGetValue(kv.Key, out var node)) continue;
                var s = kv.Value * (1f + 0.08f * Mathf.Sin(t));
                node.localScale = new Vector3(s, s, s);
            }
        }
    }
}
