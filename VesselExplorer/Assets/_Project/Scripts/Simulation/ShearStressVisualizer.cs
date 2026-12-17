using System.Collections.Generic;
using UnityEngine;
using VesselExplorer.Data;
using VesselExplorer.Medical;

namespace VesselExplorer.Simulation
{
    /// <summary>
    /// 实验A 可视化: paints the endothelium inner surface with a wall-shear-stress
    /// heat map (vertex colors on a runtime mesh clone — the shared asset is
    /// never mutated). Refreshes at 4 Hz while parameters are dirty.
    /// </summary>
    public class ShearStressVisualizer : MonoBehaviour
    {
        public MeshFilter endotheliumFilter;
        public PlaqueController plaqueController;
        public VesselStateController stateController;
        public VesselEnvironment environment; // parameters resolved at Start (editor-built scenes)
        public PhysioModelParams parameters;

        public float flowFactor = 1f;
        public float lumenFactor = 1f;

        Gradient _gradient;
        Mesh _mesh;
        Vector3[] _vertices;
        Color32[] _colors;
        float _refreshTimer;
        bool _dirty = true;

        void Awake()
        {
            _gradient = new Gradient();
            _gradient.SetKeys(
                new[]
                {
                    // Resting flow gives τ / τMax = 1 / 2.5. White is the identity
                    // multiplier, matching the unpainted mesh before the first update.
                    new GradientColorKey(new Color(0.68f, 0.70f, 0.78f), 0f),
                    new GradientColorKey(Color.white, ShearStressModel.ComputeNormalized(1f, 1f, 0f, 1f, 1f)),
                    new GradientColorKey(new Color(1.00f, 0.75f, 0.22f), 0.65f),
                    new GradientColorKey(new Color(1.00f, 0.40f, 0.08f), 0.80f),
                    new GradientColorKey(new Color(1.00f, 0.07f, 0.04f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

            if (endotheliumFilter != null && endotheliumFilter.sharedMesh != null)
            {
                _mesh = Instantiate(endotheliumFilter.sharedMesh);
                endotheliumFilter.mesh = _mesh;
                _vertices = _mesh.vertices;
                _colors = new Color32[_vertices.Length];
            }
        }

        void Start()
        {
            if (parameters == null && environment != null)
                parameters = environment.PhysioParameters;
        }

        public void SetFactors(float flow, float lumen)
        {
            flowFactor = flow;
            lumenFactor = lumen;
            _dirty = true;
        }

        void Update()
        {
            _refreshTimer += Time.deltaTime;
            if (!_dirty || _refreshTimer < 0.25f || _mesh == null) return;
            _refreshTimer = 0f;
            _dirty = false;
            Recompute();
        }

        void Recompute()
        {
            var p = parameters ?? new PhysioModelParams();
            var plaques = CollectActivePlaques(p);

            for (int i = 0; i < _vertices.Length; i++)
            {
                var v = _vertices[i];
                var pf = 0f;
                foreach (var (pos, strength) in plaques)
                {
                    var d = (v - pos).magnitude;
                    pf = Mathf.Max(pf, Mathf.Exp(-d * d / 2.9f) * strength);
                }
                var norm = ShearStressModel.ComputeNormalized(
                    flowFactor, lumenFactor, pf, p.tauFlowGain, p.tauLumenGain);
                _colors[i] = _gradient.Evaluate(norm);
            }
            _mesh.colors32 = _colors;
        }

        List<(Vector3 pos, float strength)> CollectActivePlaques(PhysioModelParams p)
        {
            var result = new List<(Vector3, float)>();
            var strength = 0f;
            if (stateController?.Current is { showPlaque: true } current)
                strength = Mathf.Clamp01(current.plaqueSize);
            if (strength <= 0f || plaqueController?.plaques == null) return result;
            foreach (var t in plaqueController.plaques)
                if (t != null && t.gameObject.activeSelf)
                    result.Add((t.localPosition, strength));
            return result;
        }
    }
}
