using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Interaction.Toolkit.UI;
using VesselExplorer.Gameplay;
using VesselExplorer.Medical;

namespace VesselExplorer.Core
{
    /// <summary>Single-controller navigation for the PICO emulator's vessel scene.</summary>
    public sealed class EmulatorVesselNavigation : MonoBehaviour
    {
        VesselContainment _vessel;
        PanelHotkeys _panels;
        ContinuousMoveProvider _move;
        ControllerInputActionManager[] _managers;
        bool[] _previousMotion;
        bool _previousMove;
        NearFarInteractor[] _rays;
        GameObject _toolbar, _buttons;
        TMP_Text _menu, _tasks, _controls, _knowledge;
        Vector2 _lastDirection;

        void Start()
        {
            _vessel = FindFirstObjectByType<VesselContainment>();
            _panels = FindFirstObjectByType<PanelHotkeys>();
            var controls = FindFirstObjectByType<SceneInteractionController>();
            if (_vessel == null || _panels == null || controls == null) return;
            _move = GetComponentInChildren<ContinuousMoveProvider>(true);
            _managers = GetComponentsInChildren<ControllerInputActionManager>(true);
            _previousMotion = new bool[_managers.Length];
            _rays = GetComponentsInChildren<NearFarInteractor>(true);
            BuildToolbar(controls.returnToLab);
            EnableNavigation();
        }

        void OnEnable()
        {
            if (_toolbar != null) EnableNavigation();
        }

        void EnableNavigation()
        {
            // Both sticks can navigate, even with just one controller connected.
            // Keep one writer for the rig so the XRI provider never doubles a step.
            if (_move != null)
            {
                _previousMove = _move.enabled;
                _move.enabled = false;
            }
            for (int i = 0; i < _managers.Length; i++)
            {
                _previousMotion[i] = _managers[i].smoothMotionEnabled;
                _managers[i].smoothMotionEnabled = true;
            }
            _panels.emulatorKeys = true;
            _toolbar.SetActive(_panels.CanInteract);
        }

        void OnDisable()
        {
            if (_toolbar != null) _toolbar.SetActive(false);
            if (_panels != null) _panels.emulatorKeys = false;
            if (_move != null) _move.enabled = _previousMove;
            if (_managers == null || !gameObject.scene.isLoaded) return;
            for (int i = 0; i < _managers.Length; i++)
                if (_managers[i] != null) _managers[i].smoothMotionEnabled = _previousMotion[i];
        }

        void OnDestroy()
        {
            if (_toolbar != null) Destroy(_toolbar);
        }

        bool HoldingObject()
        {
            foreach (var ray in _rays)
                if (ray != null && ray.isActiveAndEnabled && ray.hasSelection) return true;
            return false;
        }

        void Update()
        {
            if (_toolbar == null || _panels == null) return;
            bool active = _panels.CanInteract;
            if (_toolbar.activeSelf != active) _toolbar.SetActive(active);
            if (!active) return;
            if (_buttons.activeSelf)
            {
                _tasks.text = _panels.Visible(Key.N) ? "隐藏任务" : "显示任务";
                _controls.text = _panels.Visible(Key.M) ? "隐藏控制" : "显示控制";
                _knowledge.text = _panels.Visible(Key.B) ? "隐藏知识" : "显示知识";
            }
            // Leave the sticks to the grab transformer and PCSK9 zoom while held.
            Vector2 direction = HoldingObject() ? Vector2.zero : ReadDirection();
            if (direction == Vector2.zero)
            {
                _lastDirection = Vector2.zero;
                return;
            }
            if (_lastDirection == Vector2.zero)
                Debug.Log($"[VesselNav] axis={direction} eye={_vessel.xrCamera.transform.position:F2}");
            _lastDirection = direction;
            _vessel.MoveInView(Vector2.Scale(direction, new Vector2(1.1f, 2.5f)) * Mathf.Min(Time.deltaTime, .1f));
        }

        Vector2 ReadDirection()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                int x = (kb.dKey.isPressed || kb.lKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0)
                      - (kb.aKey.isPressed || kb.jKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                int y = (kb.wKey.isPressed || kb.iKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0)
                      - (kb.sKey.isPressed || kb.kKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                if (x != 0 || y != 0) return new Vector2(x, y).normalized;
            }
            var left = Stick(XRNode.LeftHand);
            var right = Stick(XRNode.RightHand);
            if (left.sqrMagnitude < .04f && right.sqrMagnitude < .04f && _move != null)
            {
                left = _move.leftHandMoveInput.ReadValue();
                right = _move.rightHandMoveInput.ReadValue();
            }
            var input = left.sqrMagnitude > right.sqrMagnitude ? left : right;
            return input.sqrMagnitude < .04f ? Vector2.zero : Vector2.ClampMagnitude(input, 1f);
        }

        static Vector2 Stick(XRNode hand) =>
            InputDevices.GetDeviceAtXRNode(hand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out var axis)
                ? axis : Vector2.zero;

        void Step(Vector2 metres)
        {
            if (!_panels.CanInteract || HoldingObject()) return;
            _vessel.MoveInView(metres);
            Debug.Log($"[VesselNav] step={metres} eye={_vessel.xrCamera.transform.position:F2}");
        }

        void BuildToolbar(Button template)
        {
            _toolbar = new GameObject("EmulatorNavigation", typeof(RectTransform), typeof(Canvas),
                typeof(TrackedDeviceGraphicRaycaster));
            var root = (RectTransform)_toolbar.transform;
            root.SetParent(_vessel.transform, false);
            _toolbar.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.sizeDelta = new Vector2(340, 370);
            var face = _toolbar.AddComponent<FaceCamera>();
            face.followPosition = true;
            face.dock = FaceCamera.Dock.EmulatorTools;
            face.offset = Vector3.forward * 1.15f;
            face.refaceAngleDegrees = 30f;
            _buttons = new GameObject("Actions", typeof(RectTransform));
            _buttons.transform.SetParent(root, false);
            ((RectTransform)_buttons.transform).sizeDelta = root.sizeDelta;
            _buttons.SetActive(false);

            TMP_Text Add(string id, string text, float x, float y, UnityEngine.Events.UnityAction action)
            {
                bool menu = id == "Menu";
                var button = Instantiate(template, menu ? root : _buttons.transform, false);
                button.name = id;
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(action);
                button.gameObject.AddComponent<VesselTabPress>();
                var rect = (RectTransform)button.transform;
                rect.anchoredPosition = new Vector2(x, y);
                rect.sizeDelta = new Vector2(menu ? 260 : 160, 58);
                button.image.color = menu ? new Color32(12, 109, 115, 255) : new Color32(22, 64, 87, 255);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.rectTransform.sizeDelta = rect.sizeDelta;
                label.fontSize = 29;
                label.text = text;
                return label;
            }

            _menu = Add("Menu", "移动与面板", 0, 150, () =>
            {
                _buttons.SetActive(!_buttons.activeSelf);
                _menu.text = _buttons.activeSelf ? "收起" : "移动与面板";
            });
            Add("Forward", "前进", -90, 75, () => Step(Vector2.up * .75f));
            Add("Back", "后退", 90, 75, () => Step(Vector2.down * .75f));
            Add("Left", "左移", -90, 0, () => Step(Vector2.left * .3f));
            Add("Right", "右移", 90, 0, () => Step(Vector2.right * .3f));
            _tasks = Add("Tasks", "任务", -90, -75, () => _panels.Toggle(Key.N));
            _controls = Add("Controls", "控制", 90, -75, () => _panels.Toggle(Key.M));
            _knowledge = Add("Knowledge", "知识", -90, -150, () => _panels.Toggle(Key.B));
            Add("Reset", "复位", 90, -150, _vessel.ResetView);
        }
    }
}
