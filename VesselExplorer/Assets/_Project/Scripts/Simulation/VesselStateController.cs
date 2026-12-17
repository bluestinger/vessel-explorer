using System;
using UnityEngine;
using Newtonsoft.Json;
using VesselExplorer.Data;

namespace VesselExplorer.Simulation
{
    /// <summary>
    /// Applies Data-driven vessel states (Data/Simulation/*.json) to the
    /// plaque/flow controllers. Demo visual parameters — not CFD (demo.md 8.2).
    /// </summary>
    public class VesselStateController : MonoBehaviour
    {
        public PlaqueController plaqueController;
        public BloodFlowController flowController;

        public VesselStateData Current { get; private set; }
        public event Action<VesselStateData> StateApplied;

        public void ApplyState(VesselStateData state)
        {
            if (state == null) return;
            Current = state;
            if (plaqueController != null) plaqueController.ApplyState(state);
            if (flowController != null) flowController.ApplyState(state);
            StateApplied?.Invoke(state);
            Debug.Log($"[Vessel] State applied: {state.id} (plaque={state.showPlaque}, flowSpeed={state.bloodFlowSpeed})");
        }

        public static VesselStateData LoadFromJson(string json) =>
            string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<VesselStateData>(json);
    }
}
