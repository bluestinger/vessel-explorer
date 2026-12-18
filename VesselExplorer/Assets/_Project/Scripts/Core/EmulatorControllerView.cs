using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;
using UnityEngine.XR.Interaction.Toolkit.UI;
using VesselExplorer.Medical;

namespace VesselExplorer.Core
{
    /// <summary>Keep simulated grips in view when the emulator supplies no usable hand position.</summary>
    [DefaultExecutionOrder(-120)] // Before XRI's interaction manager (-105).
    [RequireComponent(typeof(XROrigin))]
    public sealed class EmulatorControllerView : MonoBehaviour
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            if (!IsEmulator()) return;
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        static bool IsEmulator()
        {
            try
            {
                using var build = new AndroidJavaClass("android.os.Build");
                string hardware = build.GetStatic<string>("HARDWARE") ?? "";
                string fingerprint = build.GetStatic<string>("FINGERPRINT") ?? "";
                if (hardware == "ranchu" || hardware == "goldfish" ||
                    fingerprint.Contains("pico_spaceos_emulator")) return true;
                // The launcher only sends this to the verified Pico_Emulator_6_3 AVD.
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = activity.Call<AndroidJavaObject>("getIntent");
                return intent.Call<bool>("getBooleanExtra", "vessel.emulatorControllers", false);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[HandView] Cannot identify emulator. Keeping native tracking. " + ex.Message);
                return false;
            }
        }

        static void Install(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneNames.MedicalLab && scene.name != SceneNames.VesselMicroWorld) return;
            var rig = FindFirstObjectByType<XROrigin>();
            if (rig != null && !rig.TryGetComponent<EmulatorControllerView>(out _))
                rig.gameObject.AddComponent<EmulatorControllerView>();
        }
#endif

        Camera _camera;
        Transform _space;
        Grip _left, _right;
        LabInput _leftInput, _rightInput;
        NearFarInteractor _tabRay, _leftTabRay;
        EmulatorVesselNavigation _navigation;
        bool _tabDown, _leftTabDown;
        bool _resetPending;
        float _reportAt;

        sealed class Grip
        {
            public readonly Transform hand, shift, model;
            public readonly string side;
            public readonly float viewportX;
            public Vector3 calibration;
            public Vector3? fallbackOffset;
            public bool wasOverlapping;
            public Pose? initialPose;
            readonly Transform _standby;
            readonly MeshRenderer[] _meshes;
            readonly MaterialPropertyBlock _tint = new MaterialPropertyBlock();

            public Grip(Transform space, string side, float x)
            {
                this.side = side;
                viewportX = x;
                hand = space.Find(side + " Controller");
                if (hand == null)
                {
                    Debug.LogWarning("[HandView] Missing " + side + " Controller");
                    return;
                }
                // The pose driver keeps writing the original local pose. Translate the whole
                // grip, including the model, near/far ray, teleport ray and poke interactor.
                shift = new GameObject(side + " Grip Offset").transform;
                shift.SetParent(space, false);
                hand.SetParent(shift, false);
                model = hand.Find(side + " Controller Visual");
                if (model == null) return;
                _meshes = model.GetComponentsInChildren<MeshRenderer>(true);
                _standby = new GameObject(side + " Standby").transform;
                _standby.SetParent(shift, false);
            }

            // XRInputModalityManager disables the controller root when tracking is lost.
            // Move just the visual, leaving all input, colliders and rays disabled.
            public void ShowStandby(bool standby, Quaternion orientation)
            {
                if (model == null || hand == null || _standby == null) return;
                if (standby)
                {
                    _standby.localPosition = hand.localPosition;
                    _standby.rotation = orientation;
                }
                Transform parent = standby ? _standby : hand;
                if (model.parent == parent) return;
                model.SetParent(parent, false);
                _tint.SetColor("_BaseColor", new Color32(116, 144, 158, 255));
                foreach (var mesh in _meshes)
                    if (mesh != null) mesh.SetPropertyBlock(standby ? _tint : null);
            }
        }

        void Start()
        {
            var rig = GetComponent<XROrigin>();
            _camera = rig.Camera;
            _space = rig.CameraFloorOffsetObject.transform;
            _left = new Grip(_space, "Left", 0.23f);
            _right = new Grip(_space, "Right", 0.77f);
            if (gameObject.scene.name == SceneNames.VesselMicroWorld)
            {
                _tabRay = _right.hand?.GetComponentInChildren<NearFarInteractor>(true);
                _leftTabRay = _left.hand?.GetComponentInChildren<NearFarInteractor>(true);
                _navigation = gameObject.AddComponent<EmulatorVesselNavigation>();
            }
            var cube = GameObject.Find("InteractableCube")?.GetComponent<XRGrabInteractable>();
            if (cube != null)
            {
                // XRI can append its default transformer on the first Dynamic pass.
                // Install that one first, leaving the emulator ray adjustment last.
                cube.addDefaultGrabTransformers = false;
                if (cube.singleGrabTransformersCount == 0)
                {
                    var standard = cube.GetComponent<XRGeneralGrabTransformer>();
                    if (standard == null) standard = cube.gameObject.AddComponent<XRGeneralGrabTransformer>();
                    cube.AddSingleGrabTransformer(standard);
                }
                cube.AddSingleGrabTransformer(new CubeDrag());
                cube.attachEaseInTime = 0f;
                cube.throwOnDetach = false;
                cube.firstHoverEntered.AddListener(_ => Debug.Log("[LabCube] aimed"));
                cube.lastHoverExited.AddListener(_ => Debug.Log("[LabCube] aim exited"));
                var portal = GameObject.Find("ArteryEntrance")?.GetComponent<XRSimpleInteractable>();
                _leftInput = LabInput.Install(_left.hand, cube, portal, false);
                _rightInput = LabInput.Install(_right.hand, cube, portal, true);
                var panel = GameObject.Find("TaskPanel")?.transform;
                var triggerHint = panel?.Find("TriggerHint")?.GetComponent<TMPro.TMP_Text>();
                var gripHint = panel?.Find("GripHint")?.GetComponent<TMPro.TMP_Text>();
                if (triggerHint != null) triggerHint.text = "点红圈直接进入，按住拖动滑杆";
                if (gripHint != null) gripHint.text = "拖方块到红圈，看到提示松手";
            }
            _reportAt = Time.unscaledTime + 2f;
            if (_resetPending) ResetGrips();
            else
            {
                UpdateGrips();
                CaptureInitialPose(_left);
                CaptureInitialPose(_right);
            }
        }

        void CaptureInitialPose(Grip grip)
        {
            if (grip.hand == null || !grip.hand.gameObject.activeInHierarchy ||
                grip.shift.localPosition != Vector3.zero) return;
            var eye = _camera.transform;
            grip.initialPose = new Pose(eye.InverseTransformPoint(grip.hand.position),
                Quaternion.Inverse(eye.rotation) * grip.hand.rotation);
        }

        // Rebase the simulated hand and its ray together, once. Future input still
        // moves the hand relative to this pose, even when the pose driver rewrites it.
        public void ResetGrips()
        {
            _resetPending = _left == null || _right == null;
            if (_resetPending) return;
            void Recenter(Grip grip)
            {
                if (grip.hand == null) return;
                var target = _camera.ViewportToWorldPoint(new Vector3(grip.viewportX, 0.225f, 0.54f));
                var aim = _camera.ViewportToWorldPoint(new Vector3(grip.viewportX < .5f ? .35f : .65f, .5f, 1.4f));
                var pose = Quaternion.LookRotation(aim - target, _camera.transform.up);
                if (grip.initialPose is Pose home)
                {
                    target = _camera.transform.TransformPoint(home.position);
                    pose = _camera.transform.rotation * home.rotation;
                }
                grip.shift.rotation = pose * Quaternion.Inverse(grip.hand.localRotation);
                grip.fallbackOffset = null;
                grip.calibration = _space.InverseTransformPoint(target) -
                                   grip.shift.localRotation * grip.hand.localPosition;
            }
            Recenter(_left);
            Recenter(_right);
            UpdateGrips();
        }

        void OnEnable()
        {
            Application.onBeforeRender += UpdateGrips;
            if (_navigation != null) _navigation.enabled = true;
        }

        void OnDisable()
        {
            if (_navigation != null) _navigation.enabled = false;
            Application.onBeforeRender -= UpdateGrips;
            _leftInput?.Reset();
            _rightInput?.Reset();
            _tabDown = false;
            foreach (var grip in new[] { _left, _right })
            {
                if (grip?.shift == null) continue;
                grip.calibration = Vector3.zero;
                grip.fallbackOffset = null;
                grip.shift.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            if (gameObject.activeInHierarchy && gameObject.scene.isLoaded)
            {
                _left?.ShowStandby(false, Quaternion.identity);
                _right?.ShowStandby(false, Quaternion.identity);
            }
        }

        void Update()
        {
            UpdateGrips();
            PollLabInputs();
        }

        void PollLabInputs()
        {
            _leftInput?.Poll();
            _rightInput?.Poll();
        }

        // The emulator may supply a keyboard key, a controller button, or only an
        // analog value. Sample after XRI has updated its hit for this frame.
        void LateUpdate()
        {
            PollControls(_tabRay, true, ref _tabDown);
            PollControls(_leftTabRay, false, ref _leftTabDown);
        }

        static void PollControls(NearFarInteractor ray, bool right, ref bool wasDown)
        {
            if (ray == null || !ray.isActiveAndEnabled)
            {
                wasDown = false;
                return;
            }

            var keys = Keyboard.current;
            bool trigger = (keys != null && (right ? keys.uKey : keys.qKey).isPressed) ||
                ray.uiPressInput.ReadIsPerformed() || ray.uiPressInput.ReadValue() >= 0.55f;
            bool grip = (keys != null && (right ? keys.oKey : keys.eKey).isPressed) ||
                ray.selectInput.ReadIsPerformed() || ray.selectInput.ReadValue() >= 0.55f;
            bool down = trigger || grip;
            bool started = down && !wasDown;
            wasDown = down;
            if (!started || ray.hasSelection) return;

            var hit = TabHit(ray);
            Debug.Log($"[VesselTabs] {(right ? "right" : "left")} trigger={trigger} grip={grip} hit={(hit ? hit.name : "none")}");
            // Only explicitly marked controls opt in. Sliders and the grab
            // handle retain their normal XRI behaviour.
            if (hit != null) hit.GetComponentInParent<VesselTabPress>()?.Press();
        }

        static GameObject TabHit(NearFarInteractor ray)
        {
            if (ray.TryGetCurrentUIRaycastResult(out var current)) return current.gameObject;
            // A grip-only press can leave the UI model empty. Use the visible ray's
            // origin and the scene's normal graphic raycasters, respecting the first hit.
            var events = EventSystem.current;
            var origin = ray.curveOrigin;
            if (events == null || origin == null) return null;
            var pointer = new TrackedDeviceEventData(events)
            {
                pointerId = -100, layerMask = ~0,
                rayPoints = new List<Vector3> { origin.position, origin.position + origin.forward * 5f }
            };
            var hits = new List<RaycastResult>();
            events.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        // A simulated grip can be stationary while only the aim direction changes.
        // Track the visible ray at pickup depth without depending on hand translation.
        sealed class CubeDrag : IXRGrabTransformer
        {
            Transform _origin;
            Vector3 _offset, _start;
            Quaternion _localRotation;
            float _depth;
            bool _reported;

            public bool canProcess => _origin != null;
            public void OnLink(XRGrabInteractable grab) { }
            public void OnUnlink(XRGrabInteractable grab) => _origin = null;
            public void OnGrabCountChanged(XRGrabInteractable grab, Pose pose, Vector3 scale) { }

            public void OnGrab(XRGrabInteractable grab)
            {
                _origin = (grab.firstInteractorSelecting as NearFarInteractor)?.curveOrigin;
                if (_origin == null) return;
                _start = grab.transform.position;
                _depth = Mathf.Max(0.2f, Vector3.Dot(_start - _origin.position, _origin.forward));
                _offset = _start - (_origin.position + _origin.forward * _depth);
                _localRotation = Quaternion.Inverse(_origin.rotation) * grab.transform.rotation;
                _reported = false;
            }

            public void Process(XRGrabInteractable grab, XRInteractionUpdateOrder.UpdatePhase phase,
                                ref Pose target, ref Vector3 scale)
            {
                if (_origin == null || !grab.isSelected) return;
                target.position = _origin.position + _origin.forward * _depth + _offset;
                target.rotation = _origin.rotation * _localRotation;
                if (!_reported && (grab.transform.position - _start).sqrMagnitude >= 0.0025f)
                {
                    Debug.Log($"[LabCube] moved distance={Vector3.Distance(grab.transform.position, _start):F3}");
                    _reported = true;
                }
            }
        }

        // Allow a trigger press on the cube or entrance. Preserve native grip input elsewhere.
        sealed class LabInput : IXRInputButtonReader
        {
            readonly NearFarInteractor _ray;
            readonly XRGrabInteractable _cube;
            readonly XRSimpleInteractable _portal;
            XRBaseInteractable _target;
            readonly bool _right;
            readonly XRInputButtonReader _native;
            bool _pressed, _held, _released, _wasDown;

            LabInput(NearFarInteractor ray, XRGrabInteractable cube, XRSimpleInteractable portal, bool right)
            {
                _ray = ray;
                _cube = cube;
                _portal = portal;
                _right = right;
                _native = ray.selectInput;
            }

            public static LabInput Install(Transform hand, XRGrabInteractable cube, XRSimpleInteractable portal, bool right)
            {
                var ray = hand?.GetComponentInChildren<NearFarInteractor>(true);
                if (ray == null || ray.selectInput.bypass != null) return null;
                return new LabInput(ray, cube, portal, right);
            }

            public void Reset()
            {
                if (_native.bypass == this) _native.bypass = null;
                _target = null;
                _pressed = _held = _released = _wasDown = false;
            }

            public void Poll()
            {
                if (_ray == null || !_ray.isActiveAndEnabled || _cube == null)
                {
                    Reset();
                    return;
                }
                if (_native.bypass == null) _native.bypass = this;
                if (_native.bypass != this) return;
                var keyboard = Keyboard.current;
                bool key = keyboard != null && (_right
                    ? keyboard.oKey.isPressed || keyboard.uKey.isPressed
                    : keyboard.eKey.isPressed || keyboard.qKey.isPressed);
                bool trigger = _ray.uiPressInput.ReadIsPerformed() || _ray.uiPressInput.ReadValue() >= 0.55f
                    || (_right && Mouse.current != null && Mouse.current.leftButton.isPressed);
                // Some runtimes expose only the analog grip. Read its original action
                // directly, so the synthetic value never latches itself.
                bool grip = (_native.inputActionReferenceValue?.action?.ReadValue<float>() ?? 0f) >= 0.55f;
                bool down = key || grip || trigger;
                bool hover = _ray.IsHovering(_cube);
                if (down && !_wasDown)
                    Debug.Log($"[LabCube] side={(_right ? "R" : "L")} hover={hover} key={key} grip={grip} trigger={trigger}");
                // Lock the press to its initial target. Crossing the entrance while
                // dragging the cube or a slider must never start a second selection.
                _released = _held && !down;
                if (!down || (_held && (_target == null || !_ray.IsSelecting(_target))))
                    _target = null;
                if (down && !_wasDown && !_ray.hasSelection && !_cube.isSelected)
                {
                    if (hover) _target = _cube;
                    else if (_portal != null && _ray.IsHovering(_portal)) _target = _portal;
                }
                _held = _target != null;
                _pressed = _held && !_wasDown;
                _wasDown = down;
            }

            // XRInputButtonReader suppresses recursive bypasses while reading the
            // original action, so other interactables retain native grip behavior.
            public bool ReadIsPerformed() => _held || _native.ReadIsPerformed();
            public bool ReadWasPerformedThisFrame() => _pressed || _native.ReadWasPerformedThisFrame();
            public bool ReadWasCompletedThisFrame() =>
                !_held && !_native.ReadIsPerformed() && (_released || _native.ReadWasCompletedThisFrame());
            public float ReadValue() => _held ? 1f : _native.ReadValue();
            public bool TryReadValue(out float value)
            {
                if (!_held) return _native.TryReadValue(out value);
                value = 1f;
                return true;
            }
        }

        void UpdateGrips()
        {
            if (_camera == null || _space == null) return;
            bool report = Time.unscaledTime >= _reportAt;
            bool overlap = _left.hand != null && _right.hand != null &&
                           _left.hand.gameObject.activeInHierarchy && _right.hand.gameObject.activeInHierarchy &&
                           (_left.hand.localPosition - _right.hand.localPosition).sqrMagnitude < 0.0025f;
            Place(_left, overlap, report);
            Place(_right, overlap, report);
            if (report) _reportAt = float.PositiveInfinity;
        }

        void Place(Grip grip, bool overlap, bool report)
        {
            if (grip.hand == null || grip.shift == null) return;
            var rotated = grip.shift.localRotation * grip.hand.localPosition;
            var raw = _space.TransformPoint(grip.calibration + rotated);
            var view = _camera.WorldToViewportPoint(raw);
            bool tracked = grip.hand.gameObject.activeInHierarchy;
            if (overlap != grip.wasOverlapping) grip.fallbackOffset = null;
            grip.wasOverlapping = overlap;
            bool InView(Vector3 p) => p.z >= .23f && p.z <= 1.2f &&
                p.x >= .12f && p.x <= .88f && p.y >= .15f && p.y <= .85f;
            bool visible = tracked && !overlap && InView(view);
            if (visible)
            {
                grip.fallbackOffset = null;
                grip.shift.localPosition = grip.calibration;
            }
            else if (tracked && grip.fallbackOffset is Vector3 shift &&
                     InView(_camera.WorldToViewportPoint(_space.TransformPoint(shift + rotated))))
            {
                // Keep a constant correction. Recomputing it every frame cancels real hand motion.
                grip.shift.localPosition = shift;
            }
            else
            {
                var target = _camera.ViewportToWorldPoint(new Vector3(grip.viewportX, 0.225f, 0.54f));
                grip.shift.localPosition = _space.InverseTransformPoint(target) - rotated;
                grip.fallbackOffset = tracked ? grip.shift.localPosition : (Vector3?)null;
            }

            grip.ShowStandby(!tracked, _camera.transform.rotation);
            if (report)
            {
                var screen = _camera.WorldToViewportPoint(grip.hand.position);
                Debug.Log($"[HandView] {grip.side} raw={view:F2} shown={screen:F2} adjusted={!visible} active={tracked} model={grip.model != null && grip.model.gameObject.activeInHierarchy}");
            }
        }
    }
}
