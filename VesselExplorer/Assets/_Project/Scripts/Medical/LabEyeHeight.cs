using Unity.XR.CoreUtils;
using UnityEngine;

namespace VesselExplorer.Medical
{
    /// <summary>Handle a missing floor-relative pose at lab startup, before the panels follow the camera.</summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LabEyeHeight : MonoBehaviour
    {
        const float StartupSeconds = 3f;
        const float MissingHeight = 0.40f;
        const float RestoredHeight = 0.65f;
        const float DefaultEyeHeight = 1.50f;

        BoxCollider _floor;
        XROrigin _rig;
        Transform _offset;
        float _until, _lastOffsetY, _addedY;
        bool _reported;

        void Start()
        {
            _floor = GetComponent<BoxCollider>();
            _rig = FindFirstObjectByType<XROrigin>();
            if (_rig == null || _rig.Camera == null || _rig.CameraFloorOffsetObject == null)
            {
                Debug.LogWarning("[LabHeight] Missing XR camera or tracking space.");
                enabled = false;
                return;
            }
            _offset = _rig.CameraFloorOffsetObject.transform;
            _lastOffsetY = _offset.localPosition.y;
            _until = Time.unscaledTime + StartupSeconds;
        }

        void LateUpdate()
        {
            if (_offset == null || _rig == null || _rig.Camera == null) return;
            var origin = _rig.Origin.transform;
            float floorY = _floor.bounds.max.y;
            var position = origin.position;
            // Recover a missed floor collision without suppressing normal movement or steps.
            bool belowFloor = position.y < floorY - 0.15f;
            if (belowFloor)
            {
                position.y = floorY;
                origin.position = position;
            }

            var offset = _offset.localPosition;
            // XROrigin rewrites its offset on tracking-origin changes. Respect the new baseline.
            if (!Mathf.Approximately(offset.y, _lastOffsetY))
            {
                _addedY = 0f;
                _until = Time.unscaledTime + StartupSeconds;
            }
            float raw = _rig.CameraInOriginSpaceHeight - _addedY;
            float correction = _addedY;
            if (raw >= RestoredHeight)
                correction = 0f;
            else if (_addedY == 0f && raw < MissingHeight && Time.unscaledTime <= _until)
                correction = DefaultEyeHeight - raw;

            // Only move the shared tracking space. Hand rays and the head keep their relative pose.
            bool changed = correction != _addedY;
            if (changed)
            {
                offset.y += correction - _addedY;
                _offset.localPosition = offset;
                _addedY = correction;
            }
            _lastOffsetY = offset.y;
            if (changed || belowFloor || (!_reported && Time.unscaledTime >= _until))
            {
                _reported = Time.unscaledTime >= _until;
                float eye = _rig.Camera.transform.position.y - floorY;
                Debug.Log($"[LabHeight] mode={_rig.CurrentTrackingOriginMode} raw={raw:F2} lift={_addedY:F2} eye={eye:F2} floorRecovery={belowFloor}");
            }
        }

        void OnDisable()
        {
            if (_offset != null && _addedY != 0f && Mathf.Approximately(_offset.localPosition.y, _lastOffsetY))
                _offset.localPosition -= Vector3.up * _addedY;
            _addedY = 0f;
        }
    }
}
