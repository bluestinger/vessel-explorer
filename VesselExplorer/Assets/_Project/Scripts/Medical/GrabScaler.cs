using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// 放大/缩小 (demo.md 场景2): while the object is grabbed, push either
    /// thumbstick up/down to scale it. Scaling is RELATIVE to the scale at grab
    /// start so authored non-uniform shapes (e.g. the elongated PCSK9) survive.
    /// </summary>
    public class GrabScaler : MonoBehaviour
    {
        public XRGrabInteractable grab;
        public float scaleSpeed = 0.9f;
        public float minRatio = 0.4f;
        public float maxRatio = 2.5f;

        Vector3 _grabScale = Vector3.one;
        float _ratio = 1f;

        void Awake()
        {
            if (grab == null) grab = GetComponent<XRGrabInteractable>();
            if (grab != null) grab.selectEntered.AddListener(_ => BeginGrab());
        }

        void BeginGrab()
        {
            _grabScale = transform.localScale;
            _ratio = 1f;
        }

        void Update()
        {
            if (grab == null || !grab.isSelected) return;
            float y = 0f;
            foreach (var device in InputSystem.devices)
            {
                // Generic XR layout: controls resolved by name (same as TaskPanelToggle).
                if (!(device is XRController xr) || !xr.added) continue;
                if (xr["primary2DAxis"] is StickControl stick)
                    y += stick.y.ReadValue();
            }
            if (Mathf.Abs(y) < 0.05f) return;

            var factor = 1f + Mathf.Clamp(y, -1f, 1f) * scaleSpeed * Time.deltaTime;
            _ratio = Mathf.Clamp(_ratio * factor, minRatio, maxRatio);
            transform.localScale = _grabScale * _ratio;
        }
    }
}
