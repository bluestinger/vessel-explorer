using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using VesselExplorer.Data;
using VesselExplorer.Simulation;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// Vessel Micro World coordinator: owns the medical entity database, wires
    /// it into all MedicalObjects, and exposes the interaction entry points
    /// used by the scene UI (state toggle / flow pause).
    /// </summary>
    public class VesselEnvironment : MonoBehaviour
    {
        public MedicalDataManifest manifest;
        public VesselStateController stateController;
        public BloodFlowController flowController;

        public MedicalEntityDatabase Database { get; private set; }
        public PhysioModelParams PhysioParameters { get; private set; }
        public bool Diseased { get; private set; }

        VesselStateData _normal;
        VesselStateData _diseased;

        void Awake()
        {
            Database = new MedicalEntityDatabase(manifest?.entities, manifest?.concepts, manifest?.relationships);
            _normal = ParseState(manifest?.normalState);
            _diseased = ParseState(manifest?.diseasedState);
            PhysioParameters = manifest?.physioModel != null
                ? PhysioModelParams.FromJson(manifest.physioModel.text)
                : null;
            LogGraphicsCapabilities();
        }

        void Start()
        {
            // Wire every MedicalObject in the scene with the shared database.
            foreach (var obj in GetComponentsInChildren<MedicalObject>(true))
                obj.Bind(FindData(obj.EntityId), Database);

            if (stateController != null && _normal != null)
                stateController.ApplyState(_normal);
        }

        /// <summary>UI entry: switch between the two Data-driven demo states.</summary>
        public void ToggleDiseasedState()
        {
            Diseased = !Diseased;
            var next = Diseased ? _diseased : _normal;
            if (next != null && stateController != null) stateController.ApplyState(next);
        }

        /// <summary>UI entry: pause/resume the blood flow simulation.</summary>
        public void ToggleFlowPause()
        {
            if (flowController != null) flowController.SetPaused(!flowController.Paused);
        }

        MedicalEntityData FindData(string id) =>
            Database != null && Database.TryGetEntity(id, out var data) ? data : null;

        /// <summary>
        /// 知识关系展示 (demo.md 场景2): pulse the scene objects related to the
        /// selected entity (relationship edges + its relatedConcepts).
        /// </summary>
        public void HighlightRelated(string entityId, bool on)
        {
            if (Database == null) return;
            var ids = new HashSet<string>();
            foreach (var r in Database.Relationships)
            {
                if (r.from == entityId) ids.Add(r.to);
                if (r.to == entityId) ids.Add(r.from);
            }
            if (Database.TryGetEntity(entityId, out var self) && self.knowledge?.relatedConcepts != null)
                foreach (var c in self.knowledge.relatedConcepts) ids.Add(c);

            foreach (var obj in GetComponentsInChildren<MedicalObject>(true))
                if (ids.Contains(obj.EntityId))
                    obj.SetPulse(on);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // On-device, log a small window of app frame times. No HUD or network traffic.
        readonly float[] _times = new float[1500];
        int _frameCount;
        float _window;
        bool _windowDiseased;

        void OnApplicationPause(bool paused) => ResetWindow();

        void ResetWindow()
        {
            _frameCount = 0;
            _window = 0f;
            _windowDiseased = Diseased;
        }

        void LateUpdate()
        {
            if (_windowDiseased != Diseased || Time.frameCount < 2)
            {
                ResetWindow();
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            _times[_frameCount++] = dt * 1000f;
            _window += dt;
            if (_window < 10f && _frameCount < _times.Length) return;

            System.Array.Sort(_times, 0, _frameCount);
            float p95 = _times[Mathf.CeilToInt(_frameCount * 0.95f) - 1];
            int cells = flowController != null && flowController.rbcSystem != null
                ? flowController.rbcSystem.particleCount : 0;
            Debug.Log($"[VesselPerf] state={(Diseased ? "diseased" : "normal")} " +
                      $"fps={_frameCount / _window:F1} p95ms={p95:F2} rbc={cells} " +
                      $"allocatedMiB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20}");
            ResetWindow();
        }
#endif

        static VesselStateData ParseState(TextAsset asset) =>
            asset == null ? null : JsonConvert.DeserializeObject<VesselStateData>(asset.text);

        static void LogGraphicsCapabilities()
        {
            Debug.Log($"[Vessel] Graphics API: {SystemInfo.graphicsDeviceType}, " +
                      $"GPU: {SystemInfo.graphicsDeviceName}, " +
                      $"Compute: {SystemInfo.supportsComputeShaders}, " +
                      $"ShaderLevel: {SystemInfo.graphicsShaderLevel}");
        }
    }
}
