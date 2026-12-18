using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;

namespace VesselExplorer.Gameplay
{
    /// <summary>
    /// 面板选择性开关(过程中可随时隐藏/恢复):
    /// 键盘 M/N/B + 手柄 primary/secondary/摇杆下压。再按一次恢复。
    /// 挑战/报告面板保持流程自动控制。
    /// </summary>
    public class PanelHotkeys : MonoBehaviour
    {
        [Serializable]
        public struct Binding
        {
            public Key key;
            [Tooltip("可选: XR 手柄按钮名(primaryButton/secondaryButton/primary2DAxisClick)")]
            public string xrButton;
            public GameObject panel;
        }

        public Binding[] bindings;

        readonly Dictionary<(InputDevice, string), ButtonControl> _xrButtons = new();

        void Update()
        {
            var kb = Keyboard.current;
            foreach (var b in bindings)
            {
                if (b.panel == null) continue;

                bool pressed = false;
                if (kb != null)
                {
                    var key = kb[b.key];
                    if (key != null && key.wasPressedThisFrame) pressed = true;
                }
                if (!pressed && !string.IsNullOrEmpty(b.xrButton) && XrButtonPressed(b.xrButton))
                    pressed = true;
                if (!pressed) continue;

                var showing = !b.panel.activeSelf;
                // Let users reach Settings even after leaving a window behind.
                if (showing && b.panel.TryGetComponent<Medical.FaceCamera>(out var face))
                    face.Recall();
                b.panel.SetActive(showing);
                SyncUserHidden(b.panel, showing);
                Debug.Log($"[Hotkeys] {b.key}/{b.xrButton} → {(showing ? "显示" : "隐藏")} {b.panel.name}");
            }
        }

        bool XrButtonPressed(string controlName)
        {
            foreach (var device in InputSystem.devices)
            {
                if (!(device is XRController) || !device.added) continue;
                var key = (device, controlName);
                if (!_xrButtons.TryGetValue(key, out var button))
                {
                    button = device.TryGetChildControl<ButtonControl>(controlName);
                    _xrButtons[key] = button;
                }
                if (button != null && button.wasPressedThisFrame) return true;
            }
            return false;
        }

        // 手动隐藏后, 流程刷新不得强制弹回(QuestPanelUI/InfoBubble.userHidden)。
        static void SyncUserHidden(GameObject panel, bool showing)
        {
            foreach (var qp in panel.GetComponentsInChildren<QuestPanelUI>(true))
                qp.userHidden = !showing;
            foreach (var ib in panel.GetComponentsInChildren<Medical.InfoBubble>(true))
                ib.userHidden = !showing;
        }
    }
}
