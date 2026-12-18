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
        readonly HashSet<Key> _held = new();
        QuestFlowController _flow;
        [NonSerialized] public bool emulatorKeys;
        public bool CanInteract => _flow == null ||
            !(_flow.challengePanel != null && _flow.challengePanel.gameObject.activeInHierarchy ||
              _flow.reportPanel != null && _flow.reportPanel.gameObject.activeInHierarchy);

        void Awake() => _flow = FindFirstObjectByType<QuestFlowController>();

        public bool Visible(Key key)
        {
            foreach (var b in bindings)
                if (b.key == key && b.panel != null) return b.panel.activeSelf;
            return false;
        }

        void Update()
        {
            var kb = Keyboard.current;
            foreach (var b in bindings)
            {
                if (b.panel == null) continue;
                bool pressed = kb != null && kb[b.key].wasPressedThisFrame;
                bool down = kb != null && kb[b.key].isPressed;
                if (emulatorKeys && kb != null)
                {
                    switch (b.key)
                    {
                        case Key.M: down |= kb.spaceKey.isPressed || kb.xKey.isPressed; break;
                        case Key.N: down |= kb.deleteKey.isPressed || kb.backspaceKey.isPressed || kb.zKey.isPressed; break;
                        case Key.B: down |= kb.yKey.isPressed; break;
                    }
                }
                if (!string.IsNullOrEmpty(b.xrButton)) down |= XrButtonDown(b.xrButton, ref pressed);
                // A single press may be reported by both the keyboard and the controller.
                if ((down || pressed) && _held.Add(b.key)) Toggle(b.key);
                if (!down && !pressed) _held.Remove(b.key);
            }
        }

        public void Toggle(Key key)
        {
            if (!CanInteract) return;
            foreach (var b in bindings)
            {
                if (b.key != key || b.panel == null) continue;
                bool showing = !b.panel.activeSelf;
                if (b.panel.TryGetComponent<Medical.InfoBubble>(out var bubble))
                {
                    if (showing) bubble.Recall();
                    else bubble.Hide();
                }
                else
                {
                    if (showing && b.panel.TryGetComponent<Medical.FaceCamera>(out var face)) face.Recall();
                    if (b.panel.TryGetComponent<QuestPanelUI>(out var quest)) quest.userHidden = !showing;
                    b.panel.SetActive(showing);
                }
                Debug.Log($"[Hotkeys] {b.key}/{b.xrButton} → {(showing ? "显示" : "隐藏")} {b.panel.name}");
                return;
            }
        }

        bool XrButtonDown(string controlName, ref bool pressed)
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
                if (button == null) continue;
                pressed |= button.wasPressedThisFrame;
                if (button.isPressed) return true;
            }
            // Some PICO layouts only expose these buttons through Unity XR feature usages.
            var feature = controlName switch
            {
                "primaryButton" => UnityEngine.XR.CommonUsages.primaryButton,
                "secondaryButton" => UnityEngine.XR.CommonUsages.secondaryButton,
                "primary2DAxisClick" => UnityEngine.XR.CommonUsages.primary2DAxisClick,
                _ => new UnityEngine.XR.InputFeatureUsage<bool>(controlName)
            };
            return Down(UnityEngine.XR.XRNode.LeftHand) || Down(UnityEngine.XR.XRNode.RightHand);
            bool Down(UnityEngine.XR.XRNode hand) =>
                UnityEngine.XR.InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(feature, out var held) && held;
        }
    }
}
