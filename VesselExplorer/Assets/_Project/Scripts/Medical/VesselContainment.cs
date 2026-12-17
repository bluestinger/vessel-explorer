using UnityEngine;
using UnityEngine.InputSystem;

namespace VesselExplorer.Medical
{
    /// <summary>Keep the tracked head and the locomotion rig inside the +Z vessel.</summary>
    [DefaultExecutionOrder(100)]
    public class VesselContainment : MonoBehaviour
    {
        public Transform xrOrigin;
        public Camera xrCamera;
        public float maxCameraRadius = 2.5f;
        public float maxCameraHeight = 2.3f;
        public float zMin = 1.0f;
        public float zMax = 59.0f;

        Vector3 _spawnPos;
        Quaternion _spawnRot;
        Transform _lining;
        BoxCollider _floor;
        float _length;

        void Awake()
        {
            _floor = transform.Find("TubeFloor")?.GetComponent<BoxCollider>();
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
            if (xrCamera == null && xrOrigin != null)
                xrCamera = xrOrigin.GetComponentInChildren<Camera>();
            if (xrOrigin != null)
            {
                _spawnPos = xrOrigin.position;
                _spawnRot = xrOrigin.rotation;
            }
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

        void LateUpdate()
        {
            if (xrOrigin == null) return;
            var origin = xrOrigin.position;
            var head = xrCamera != null ? xrCamera.transform.position : origin;
            float dz = AxialCorrection(origin.z, head.z, zMin, zMax);
            var target = origin + new Vector3(0f, 0f, dz);

            if (xrCamera != null)
            {
                // Leave clearance for the taper, ridges and the camera near plane.
                float radius = maxCameraRadius;
                if (_lining != null && _length > 0f)
                {
                    float t = Mathf.Clamp01((head.z + dz) / _length);
                    float scale = Mathf.Min(_lining.localScale.x, _lining.localScale.y);
                    radius = Mathf.Min(radius, Mathf.Lerp(2.50f, 2.20f, t) * scale - 0.10f);
                }
                var xy = Vector2.ClampMagnitude(new Vector2(head.x, head.y), Mathf.Max(0f, radius));
                target.x += xy.x - head.x;
                target.y += Mathf.Min(xy.y, maxCameraHeight) - head.y;
            }

            // Recover a missed physics step without disturbing normal floor contact.
            if (_floor != null && target.y < _floor.bounds.min.y)
                target.y = _floor.bounds.max.y;
            if (target != origin) xrOrigin.position = target;
        }

        public void ResetView()
        {
            if (xrOrigin == null) return;
            xrOrigin.position = _spawnPos;
            xrOrigin.rotation = _spawnRot;
            if (xrCamera != null)
            {
                var t = xrCamera.transform;
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
            }
        }
    }
}
