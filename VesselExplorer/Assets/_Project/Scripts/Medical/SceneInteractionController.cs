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
        public Button experimentTab;
        public Button controlsTab;
        public Button settingsTab;
        public GameObject experimentPage;
        public GameObject controlsPage;
        public GameObject settingsPage;

        void Awake()
        {
            if (experimentTab != null && controlsTab != null && settingsTab != null)
            {
                BindTab(experimentTab);
                BindTab(controlsTab);
                BindTab(settingsTab);
                ShowPage(experimentTab);
            }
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

        void BindTab(Button tab)
        {
            tab.gameObject.AddComponent<VesselTabPress>();
            tab.onClick.AddListener(() =>
            {
                ShowPage(tab);
                Debug.Log($"[VesselTabs] selected={tab.name}");
            });
        }

        void ShowPage(Button active)
        {
            SetPage(experimentTab, experimentPage, active == experimentTab);
            SetPage(controlsTab, controlsPage, active == controlsTab);
            SetPage(settingsTab, settingsPage, active == settingsTab);
        }

        static void SetPage(Button tab, GameObject page, bool selected)
        {
            // A hidden page must leave both the render list and the XR raycast list.
            page.SetActive(selected);
            tab.image.color = selected ? new Color32(15, 116, 117, 255) : new Color32(29, 60, 80, 255);
        }
    }
}
