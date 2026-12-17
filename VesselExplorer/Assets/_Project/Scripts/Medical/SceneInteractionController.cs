using UnityEngine;
using UnityEngine.UI;
using VesselExplorer.Core;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// Wires the world-space UI buttons of the Vessel Micro World to the
    /// VesselEnvironment interactions (state toggle / flow pause / return) and
    /// the Phase 3 knowledge interactions (吞噬演示 / close knowledge panel).
    /// </summary>
    public class SceneInteractionController : MonoBehaviour
    {
        public VesselEnvironment environment;
        public Button stateToggle;
        public Button pauseToggle;
        public Button returnToLab;
        public Button demoButton;
        public Button hidePanelButton;
        public MacroPhageDemo macroPhageDemo;
        public InfoBubble infoBubble;

        void Awake()
        {
            if (stateToggle != null)
                stateToggle.onClick.AddListener(() => environment?.ToggleDiseasedState());
            if (pauseToggle != null)
                pauseToggle.onClick.AddListener(() => environment?.ToggleFlowPause());
            if (returnToLab != null)
                returnToLab.onClick.AddListener(() => SceneFlowController.ReturnToLab());
            if (demoButton != null)
                demoButton.onClick.AddListener(() => macroPhageDemo?.RunDemo());
            if (hidePanelButton != null)
                hidePanelButton.onClick.AddListener(() => infoBubble?.Hide());
        }
    }
}
