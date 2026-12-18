using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VesselExplorer.Core;

namespace VesselExplorer.Medical
{
    /// <summary>Keep the tracked view and movable objects inside the +Z vessel.</summary>
    [DefaultExecutionOrder(100)]
    public class VesselContainment : MonoBehaviour
    {
        public Transform xrOrigin;
        public Camera xrCamera;
        public float maxCameraRadius = 0.85f;
        public float zMin = 1.0f;
        public float zMax = 59.0f;

        Vector3 _spawnPos;
        Quaternion _spawnRot;
        Transform _lining;
        float _length;
        bool _report = true;
        readonly List<Movable> _movables = new();
        readonly List<(Transform model, Vector3 home, float radius)> _fixedModels = new();
        float _lastLumenScale = -1f;

        void Awake()
        {
            _lining = transform.Find("Endothelium");
            var mesh = _lining?.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) return;

            // The visible caps scale with the lumen. Solid stops stay on the
            // unscaled root so they also cover the walkway at minimum lumen.
            var bounds = mesh.bounds;
            _length = bounds.size.z;
            const float thickness = 0.5f;
            var size = new Vector3(bounds.size.x * 1.5f, bounds.size.y * 1.5f, thickness);
            void AddStop(string label, float z)
            {
                var stop = new GameObject(label);
                stop.transform.SetParent(transform, false);
                stop.transform.localPosition = new Vector3(0f, 0f, z);
                stop.AddComponent<BoxCollider>().size = size;
            }
            AddStop("InletStop", bounds.min.z - thickness * 0.5f);
            AddStop("OutletStop", bounds.max.z + thickness * 0.5f);
        }

        void Start()
        {
            foreach (var grab in GetComponentsInChildren<XRGrabInteractable>(true))
            {
                if (grab.TryGetComponent<PanelHandle>(out var panel))
                    _movables.Add(new Movable(grab, panel.face));
                else if (grab.TryGetComponent<MedicalObject>(out _) && grab.TryGetComponent<SphereCollider>(out var sphere))
                    _movables.Add(new Movable(grab, sphere));
            }
            // The foam cell replaces the macrophage at the same point during the demo.
            // Leave the vessel lining and wall-mounted plaques on their authored anchors.
            foreach (var cell in GetComponentsInChildren<MedicalObject>(true))
                if ((cell.EntityId == "macrophage" || cell.EntityId == "foam_cell") &&
                    cell.TryGetComponent<SphereCollider>(out var collider))
                    _fixedModels.Add((cell.transform, cell.transform.localPosition,
                        (collider.radius + collider.center.magnitude) * cell.transform.localScale.x));
            var heart = GetComponentInChildren<HeartbeatVisual>(true);
            if (heart != null && heart.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
            {
                var radius = filter.sharedMesh.bounds.extents.magnitude * heart.transform.localScale.x;
                _fixedModels.Add((heart.transform, heart.transform.localPosition, radius * (1f + heart.baseAmplitude)));
            }
            if (xrCamera == null && xrOrigin != null)
                xrCamera = xrOrigin.GetComponentInChildren<Camera>();
            if (xrOrigin != null)
            {
                _spawnPos = xrOrigin.position;
                _spawnRot = xrOrigin.rotation;
                // The same prefab is used in the lab. Only this instance floats.
                foreach (var gravity in xrOrigin.GetComponentsInChildren<GravityProvider>(true))
                    gravity.useGravity = false;
            }
        }

        void OnEnable()
        {
            Application.onBeforeRender += ConstrainView;
            Application.onBeforeRender += ConstrainObjects;
        }

        void OnDisable()
        {
            Application.onBeforeRender -= ConstrainView;
            Application.onBeforeRender -= ConstrainObjects;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) ResetView();
        }

        // Intersect the permissible translations of the rig and the tracked head.
        // If a simulator offset exceeds the entire span, keep the camera inside.
        public static float AxialCorrection(float originZ, float headZ, float min, float max)
        {
            float lower = min - Mathf.Min(originZ, headZ);
            float upper = max - Mathf.Max(originZ, headZ);
            return lower <= upper ? Mathf.Clamp(0f, lower, upper)
                                  : Mathf.Clamp(headZ, min, max) - headZ;
        }

        float LumenScale => _lining != null ? Mathf.Min(_lining.localScale.x, _lining.localScale.y) : 1f;
        public LumenBounds Bounds => new LumenBounds(_length, LumenScale);

        void LateUpdate()
        {
            ConstrainView();
            ConstrainObjects();
            if (!Mathf.Approximately(_lastLumenScale, LumenScale))
            {
                _lastLumenScale = LumenScale;
                var bounds = Bounds;
                foreach (var model in _fixedModels)
                    if (model.model != null) model.model.localPosition = bounds.ClampSphere(model.home, model.radius);
            }
        }

        // The last tracked hand pose can move an instantaneous grab again after LateUpdate.
        [BeforeRenderOrder(XRInteractionUpdateOrder.k_BeforeRenderOrder + 1)]
        void ConstrainObjects()
        {
            var bounds = Bounds;
            var origin = transform.position;
            foreach (var item in _movables) item.KeepInside(bounds, origin);
        }

        sealed class Movable
        {
            readonly Transform _item;
            readonly Pose _home;
            readonly Vector3 _homeScale;
            readonly SphereCollider _sphere;
            readonly FaceCamera _face;

            public Movable(XRGrabInteractable grab, FaceCamera face)
            {
                _item = grab.transform;
                _face = face;
            }

            public Movable(XRGrabInteractable grab, SphereCollider sphere)
            {
                _item = grab.transform;
                _sphere = sphere;
                _home = new Pose(_item.position, _item.rotation);
                _homeScale = _item.localScale;
                // Floating specimens should stay where they are released, even after a fast drag.
                grab.throwOnDetach = false;
                grab.forceGravityOnDetach = false;
                var body = grab.GetComponent<Rigidbody>();
                body.useGravity = false;
                body.isKinematic = true;
            }

            public void ResetSample()
            {
                if (_sphere == null || !_item.gameObject.activeInHierarchy) return;
                _item.SetPositionAndRotation(_home.position, _home.rotation);
                _item.localScale = _homeScale;
            }

            public void KeepInside(LumenBounds bounds, Vector3 origin)
            {
                if (_item == null || !_item.gameObject.activeInHierarchy) return;
                Vector3 center;
                float radius;
                if (_sphere != null)
                {
                    center = _item.TransformPoint(_sphere.center);
                    var scale = _item.lossyScale;
                    radius = _sphere.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
                }
                else
                {
                    // FaceCamera already constrains following panels. Include the handle
                    // and the actual card height when a panel has been placed by hand.
                    if (_face == null || _face.followPosition || !(_item is RectTransform panel)) return;
                    var rect = panel.rect;
                    rect.yMax += 36f;
                    if (_face.dock == FaceCamera.Dock.ReportLeft)
                        rect.xMax += rect.width * FaceCamera.ReportSpacing;
                    center = panel.TransformPoint(rect.center);
                    radius = panel.TransformVector(rect.size * .5f).magnitude;
                }
                var relative = center - origin;
                var shift = bounds.ClampSphere(relative, radius) - relative;
                if (shift.sqrMagnitude > 1e-10f) _item.position += shift;
            }
        }

        // Apply again after late tracking updates and before XRI updates the rays.
        [BeforeRenderOrder(90)]
        void ConstrainView()
        {
            if (xrOrigin == null || xrCamera == null) return;
            var center = transform.position;
            var origin = xrOrigin.position - center;
            var head = xrCamera.transform.position - center;
            float dz = AxialCorrection(origin.z, head.z, zMin, zMax);

            // Constrain the eye, not the feet. Moving the common rig preserves the
            // tracked poses of the headset and both hands, including after a teleport.
            var correction = Bounds.OnCenterPlane(head + Vector3.forward * dz, maxCameraRadius) - head;
            if (correction != Vector3.zero) xrOrigin.position += correction;
            if (_report)
            {
                Debug.Log($"[VesselView] tracked={head.y - origin.y:F2} eye={xrCamera.transform.position:F2}");
                _report = false;
            }
        }

        public void MoveInView(Vector2 metres)
        {
            if (xrOrigin == null || xrCamera == null) return;
            var yaw = Quaternion.Euler(0f, xrCamera.transform.eulerAngles.y, 0f);
            xrOrigin.position += yaw * new Vector3(metres.x, 0f, metres.y);
            ConstrainView();
        }

        public void ResetView()
        {
            if (xrOrigin == null) return;
            // Release held panels before moving the rig. Leave physical tracking intact.
            foreach (var interactor in xrOrigin.GetComponentsInChildren<XRBaseInteractor>(true))
                if (interactor.hasSelection && interactor.interactionManager != null)
                    interactor.interactionManager.CancelInteractorSelection((IXRSelectInteractor)interactor);

            xrOrigin.SetPositionAndRotation(_spawnPos, _spawnRot);
            if (xrCamera != null)
            {
                var heading = Vector3.ProjectOnPlane(xrCamera.transform.forward, Vector3.up);
                if (heading.sqrMagnitude > 0.0001f)
                {
                    float yaw = Vector3.SignedAngle(heading, _spawnRot * Vector3.forward, Vector3.up);
                    xrOrigin.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * _spawnRot;
                }
                var eye = xrCamera.transform.position;
                xrOrigin.position += new Vector3(_spawnPos.x - eye.x, transform.position.y - eye.y, _spawnPos.z - eye.z);
            }
            _report = true;
            ConstrainView();
            var hands = xrOrigin.GetComponent<EmulatorControllerView>();
#if UNITY_EDITOR
            if (hands == null && FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>() != null)
                hands = xrOrigin.gameObject.AddComponent<EmulatorControllerView>();
#endif
            if (hands != null) hands.ResetGrips();
            foreach (var item in _movables) item.ResetSample();
            ConstrainObjects();
            foreach (var handle in GetComponentsInChildren<PanelHandle>(true))
                if (handle.face != null) handle.face.Recall();
            GetComponentInChildren<SceneInteractionController>(true)?.RestoreWindows();
            Debug.Log("[VesselView] reset to entrance");
        }
    }

    /// <summary>Geometry relative to the vessel axis for the current lumen setting.</summary>
    public readonly struct LumenBounds
    {
        readonly float _length, _scale;

        public LumenBounds(float length, float scale)
        {
            _length = length;
            _scale = scale;
        }

        public float Length => _length;

        public Vector3 ClampSphere(Vector3 center, float radius)
        {
            if (_length <= 0f) return center;
            float end = Mathf.Min(radius + .02f, _length * .5f);
            center.z = Mathf.Clamp(center.z, end, _length - end);
            // The far side of a sphere is in the narrower part of the tapered lumen.
            float limit = Mathf.Max(0f, ClearRadius(center.z + radius) - radius);
            var xy = Vector2.ClampMagnitude(new Vector2(center.x, center.y), limit);
            return new Vector3(xy.x, xy.y, center.z);
        }

        public Vector3 OnCenterPlane(Vector3 eye, float maxLateral)
        {
            // Reserve space for both the near plane and the floating panels.
            float lateral = Mathf.Clamp(ClearRadius(eye.z) - 1f, 0f, maxLateral);
            return new Vector3(Mathf.Clamp(eye.x, -lateral, lateral), 0f, eye.z);
        }

        // Conservative inner radius in metres, including the taper and the lumen slider.
        float ClearRadius(float z)
        {
            float t = _length > 0f ? z / _length : 1f;
            return Mathf.Max(0f, Mathf.Lerp(2.50f, 2.20f, t) * _scale - 0.10f);
        }

        // Limit the whole pair together. A turn can put either outer corner closer
        // to the wall or a cap than the centre of its panel.
        public float PanelDepth(Vector3 eye, Vector3 forward, float requested, float outer, float top)
        {
            if (_length <= 0f) return requested;
            float side = Mathf.Abs(forward.x);
            float reachX = side + outer * Mathf.Abs(forward.z);
            float reachZ = forward.z + outer * side;
            float backZ = -forward.z + outer * side;
            float radius = ClearRadius(eye.z + requested * Mathf.Max(0f, reachZ));
            float clearance = radius - Mathf.Abs(eye.x);
            float depth = Mathf.Min(requested, clearance / new Vector2(reachX, top).magnitude);
            if (reachZ > 0f) depth = Mathf.Min(depth, (_length - eye.z - 0.10f) / reachZ);
            if (backZ > 0f) depth = Mathf.Min(depth, (eye.z - 0.10f) / backZ);
            return Mathf.Max(0f, depth);
        }
    }
}
