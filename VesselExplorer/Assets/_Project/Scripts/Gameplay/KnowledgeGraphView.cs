using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;
using VesselExplorer.Core;
using VesselExplorer.Data;
using VesselExplorer.Medical;

namespace VesselExplorer.Gameplay
{
    /// <summary>
    /// 报告期知识图谱 (P1-1): relationships.json 数据驱动的 3D 因果图 —
    /// 内环实体/外环概念, 已掌握节点点亮脉冲。仅在 AppState.Report 时显示,
    /// 作为学习报告的收尾大镜头(demo.md 场景4「病理机制关系图」承诺)。
    /// </summary>
    public class KnowledgeGraphView : MonoBehaviour
    {
        public VesselEnvironment environment;
        public ScoreManager score;

        [Header("Materials (builder wired)")]
        public Material nodeLitMaterial;
        public Material nodeDimMaterial;
        public Material edgeMaterial;
        public Material edgeLitMaterial;

        [Header("Layout")]
        public float entityRingRadius = 0.9f;
        public float conceptRingRadius = 1.6f;
        public float entityNodeScale = 0.16f;
        public float conceptNodeScale = 0.11f;

        Transform _root;
        bool _built;
        readonly Dictionary<string, Transform> _nodes = new Dictionary<string, Transform>();
        readonly Dictionary<string, TMP_Text> _labels = new Dictionary<string, TMP_Text>();
        readonly Dictionary<string, float> _baseScales = new Dictionary<string, float>();
        readonly List<(LineRenderer line, string from, string to)> _edges =
            new List<(LineRenderer, string, string)>();

        Material _litMat, _dimMat, _edgeMat, _edgeLitMat;

        void OnEnable() => EventBus.Subscribe<AppStateChanged>(OnAppStateChanged);
        void OnDisable() => EventBus.Unsubscribe<AppStateChanged>(OnAppStateChanged);

        void OnAppStateChanged(AppStateChanged evt)
        {
            var show = evt.Current == AppState.Report;
            if (show && !_built) Build();
            if (_root != null) _root.gameObject.SetActive(show);
            if (show) RefreshMastery();
        }

        void Build()
        {
            var db = environment?.Database;
            if (db == null) return;
            _litMat = nodeLitMaterial;
            _dimMat = nodeDimMaterial;
            _edgeMat = edgeMaterial;
            _edgeLitMat = edgeLitMaterial;

            _root = new GameObject("GraphRoot").transform;
            _root.SetParent(transform, false);
            var face = _root.gameObject.AddComponent<FaceCamera>();
            face.followPosition = true;
            face.offset = new Vector3(0f, 0.15f, 2.6f); // 报告面板(1.6m)后方全景
            _root.gameObject.SetActive(false);

            var entityIds = new List<string>();
            var conceptIds = new List<string>();
            foreach (var r in db.Relationships)
            {
                Collect(db, r.from, entityIds, conceptIds);
                Collect(db, r.to, entityIds, conceptIds);
            }

            PlaceRing(db, entityIds, entityRingRadius, entityNodeScale, true);
            PlaceRing(db, conceptIds, conceptRingRadius, conceptNodeScale, false);

            for (int i = 0; i < db.Relationships.Count; i++)
            {
                var r = db.Relationships[i];
                if (!_nodes.TryGetValue(r.from, out var from) || !_nodes.TryGetValue(r.to, out var to))
                    continue;
                var go = new GameObject($"edge_{i}_{r.from}_{r.to}");
                go.transform.SetParent(_root, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = 2;
                line.SetPosition(0, from.localPosition);
                line.SetPosition(1, to.localPosition);
                line.startWidth = 0.006f;
                line.endWidth = 0.006f;
                if (_edgeMat != null) line.sharedMaterial = _edgeMat; // sharedMaterial: 避免每次刷新实例化
                line.shadowCastingMode = ShadowCastingMode.Off;
                _edges.Add((line, r.from, r.to));
            }
            _built = true;
        }

        static void Collect(MedicalEntityDatabase db, string id, List<string> entities, List<string> concepts)
        {
            if (db == null || string.IsNullOrEmpty(id)) return;
            if (db.TryGetEntity(id, out _))
            {
                if (!entities.Contains(id)) entities.Add(id);
            }
            else if (db.TryGetConcept(id, out _))
            {
                if (!concepts.Contains(id)) concepts.Add(id);
            }
        }

        void PlaceRing(MedicalEntityDatabase db, List<string> ids, float radius, float scale, bool biggerLabels)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                float angle = i / (float)ids.Count * Mathf.PI * 2f + Mathf.PI * 0.5f;
                var pos = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);

                var node = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(node.GetComponent<Collider>()); // 不参与射线交互
                node.name = $"node_{id}";
                node.transform.SetParent(_root, false);
                node.transform.localPosition = pos;
                node.transform.localScale = Vector3.one * scale;
                if (_dimMat != null) node.GetComponent<Renderer>().sharedMaterial = _dimMat;
                _nodes[id] = node.transform;
                _baseScales[id] = scale;

                db.TryGetEntity(id, out var e);
                db.TryGetConcept(id, out var c);
                var name = e?.name ?? c?.name ?? id;

                var labelGo = new GameObject($"label_{id}", typeof(TextMeshPro));
                labelGo.transform.SetParent(_root, false);
                labelGo.transform.localPosition = pos + new Vector3(0f, -(scale * 0.5f + 0.09f), 0f);
                labelGo.AddComponent<FaceCamera>();
                var label = labelGo.GetComponent<TextMeshPro>();
                label.font = TMP_Settings.defaultFontAsset; // CJKDynamic(构建期已设默认)
                label.text = name;
                label.fontSize = biggerLabels ? 0.26f : 0.2f;
                label.color = new Color(0.55f, 0.62f, 0.7f);
                label.alignment = TextAlignmentOptions.Center;
                label.GetComponent<RectTransform>().sizeDelta = new Vector2(1.5f, 0.4f);
                _labels[id] = label;
            }
        }

        void RefreshMastery()
        {
            var mastered = score?.MasteredIds;
            foreach (var kv in _nodes)
            {
                var lit = mastered != null && mastered.Contains(kv.Key);
                var rend = kv.Value.GetComponent<Renderer>();
                if (lit && _litMat != null) rend.sharedMaterial = _litMat;
                else if (!lit && _dimMat != null) rend.sharedMaterial = _dimMat;
                if (_labels.TryGetValue(kv.Key, out var label))
                    label.color = lit ? new Color(0.8f, 0.95f, 1f) : new Color(0.55f, 0.62f, 0.7f);
            }
            foreach (var (line, from, to) in _edges)
            {
                var bothLit = mastered != null && mastered.Contains(from) && mastered.Contains(to);
                if (bothLit && _edgeLitMat != null) line.sharedMaterial = _edgeLitMat;
                else if (_edgeMat != null) line.sharedMaterial = _edgeMat;
            }
        }

        void Update()
        {
            // 已掌握节点呼吸脉冲(报告镜头的活力来源)。
            var mastered = score?.MasteredIds;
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
