using UnityEngine;
using VesselExplorer.Data;

namespace VesselExplorer.Simulation
{
    /// <summary>
    /// Owns the independent plaque objects (assets.md §4): they always exist on
    /// their own layer; the Data-driven state controls visibility and size.
    /// Normal mode hides them; diseased mode grows them by plaqueSize/plaqueHeight.
    /// </summary>
    public class PlaqueController : MonoBehaviour
    {
        public Transform[] plaques;
        public Vector3 baseScale = Vector3.one;

        public void ApplyState(VesselStateData state)
        {
            if (state == null || plaques == null) return;
            foreach (var plaque in plaques)
            {
                if (plaque == null) continue;
                // Orient the section toward the viewer and the cap toward the lumen.
                var p = plaque.localPosition;
                var inward = new Vector3(-p.x, -p.y, 0f);
                if (inward.sqrMagnitude > 0.0001f)
                    plaque.localRotation = Quaternion.LookRotation(Vector3.forward, inward);
                plaque.gameObject.SetActive(state.showPlaque);
                var s = baseScale * Mathf.Max(0.01f, 1f + state.plaqueSize);
                s.y *= Mathf.Max(0.01f, state.plaqueHeight);
                plaque.localScale = s;
            }
        }
    }
}
