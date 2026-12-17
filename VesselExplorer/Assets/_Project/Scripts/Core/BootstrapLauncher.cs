using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace VesselExplorer.Core
{
    /// <summary>
    /// Bootstrap scene entry point (场景 0): ensures core systems exist, then
    /// waits for any keyboard key or XR controller button press to enter the
    /// Medical Lab.
    /// </summary>
    public class BootstrapLauncher : MonoBehaviour
    {
        [TextArea]
        public string instruction = "血管探险 · Vessel Explorer\n按任意键 / 手柄任意按钮 进入医学实验室";

        IDisposable _pressSubscription;

        void Start()
        {
            CoreSystems.Ensure();
            _pressSubscription = InputSystem.onAnyButtonPress.CallOnce(OnAnyButtonPressed);
        }

        void OnAnyButtonPressed(InputControl control) => SceneFlowController.EnterLab();

        void OnDestroy()
        {
            _pressSubscription?.Dispose();
            _pressSubscription = null;
        }
    }
}
