using UnityEngine;
using UnityEngine.UI;
using VesselExplorer.Core;
using VesselExplorer.Gameplay;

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
        public Button resetButton;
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
            if (resetButton != null && environment != null &&
                environment.TryGetComponent<VesselContainment>(out var view))
            {
                // Commit on the first ray hit, before the reset moves the panel.
                resetButton.gameObject.AddComponent<VesselTabPress>();
                resetButton.onClick.AddListener(view.ResetView);
            }
        }

        public void RestoreWindows()
        {
            var flow = environment.GetComponentInChildren<QuestFlowController>(true);
            // Keep any ongoing quiz or report in control of its own visibility.
            if (flow != null && (flow.quests?.AllDone == true ||
                                 flow.challengePanel?.gameObject.activeSelf == true ||
                                 flow.reportPanel?.gameObject.activeSelf == true))
            {
                flow.arteryPanel.SetActive(false);
                return;
            }
            if (infoBubble != null) infoBubble.ResetPanel();
            experimentPage.transform.parent.gameObject.SetActive(true);
            ShowPage(experimentTab);
            if (flow != null && flow.questPanel != null)
            {
                flow.questPanel.userHidden = false;
                flow.questPanel.Refresh(flow.quests, true);
            }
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
