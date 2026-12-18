using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace VesselExplorer.Medical
{
    /// <summary>Commit XR tab selection before trigger release moves the ray off the strip.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class VesselTabPress : MonoBehaviour, IPointerDownHandler
    {
        Button _button;
        int _lastPress = -1;

        void Awake()
        {
            _button = GetComponent<Button>();
            // Leave a gap between neighbours and stay clear of ReturnToLab and FlowSpeedSlider.
            _button.image.raycastPadding = new Vector4(-6f, -10f, -6f, -10f);
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (!(data is TrackedDeviceEventData) || data.button != PointerEventData.InputButton.Left) return;

            // XRUIInputModule still delivers pointer-up to clear the pressed visual.
            // Consume only its pending click so a second hand's selection cannot be undone.
            data.eligibleForClick = false;
            Press();
        }

        public void Press()
        {
            // A PICO Emulator key can also produce an XR UI press in this frame.
            if (_lastPress == Time.frameCount || !_button.isActiveAndEnabled || !_button.IsInteractable()) return;
            _lastPress = Time.frameCount;
            _button.onClick.Invoke();
        }
    }
}
