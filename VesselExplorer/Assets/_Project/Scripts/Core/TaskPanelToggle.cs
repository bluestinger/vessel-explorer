using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using VesselExplorer.Medical;

namespace VesselExplorer.Core
{
    /// <summary>
    /// Toggles the Phase 1 task panel: keyboard M, or the menu / primary button
    /// of any XR controller (菜单键打开任务面板, demo.md 场景 0). XR controllers
    /// are generic layouts, so buttons are resolved by control name.
    /// </summary>
    public class TaskPanelToggle : MonoBehaviour
    {
        public GameObject panel;

        readonly Dictionary<InputDevice, List<ButtonControl>> _cachedButtons =
            new Dictionary<InputDevice, List<ButtonControl>>();

        static readonly string[] k_MenuButtons = { "menuButton", "primaryButton" };

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                Toggle();
                return;
            }

            foreach (var device in InputSystem.devices)
            {
                if (!(device is XRController) || device.added == false) continue;
                foreach (var button in GetMenuButtons(device))
                {
                    if (button.wasPressedThisFrame)
                    {
                        Toggle();
                        return;
                    }
                }
            }
        }

        List<ButtonControl> GetMenuButtons(InputDevice device)
        {
            if (_cachedButtons.TryGetValue(device, out var cached)) return cached;

            var controls = new List<ButtonControl>();
            foreach (var name in k_MenuButtons)
                if (device.TryGetChildControl<ButtonControl>(name) is ButtonControl button)
                    controls.Add(button);
            _cachedButtons[device] = controls;
            return controls;
        }

        void Toggle()
        {
            if (panel == null) return;
            // Recall a panel left behind by a grab or teleport at the new eye height.
            bool show = !panel.activeSelf;
            if (show && panel.TryGetComponent<FaceCamera>(out var face))
                face.followPosition = true;
            panel.SetActive(show);
        }
    }
}
