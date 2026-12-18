using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VesselExplorer.Core;

namespace VesselExplorer.Medical
{
    /// <summary>Select the entrance directly or release the lab cube over the red ring.</summary>
    public class ScenePortal : MonoBehaviour
    {
        public enum Destination { MedicalLab, VesselMicroWorld }
        public Destination destination;

        XRGrabInteractable _cube;
        Transform _eye, _aim;
        Pose _home;
        TMP_Text _label;
        string _title;
        bool _ready, _traveling;

        void Awake()
        {
            var entrance = GetComponent<XRSimpleInteractable>();
            if (entrance == null) entrance = gameObject.AddComponent<XRSimpleInteractable>();
            entrance.selectEntered.AddListener(_ =>
            {
                if (isActiveAndEnabled && (_cube == null || !_cube.isSelected)) Travel();
            });
        }

        void Start()
        {
            if (destination != Destination.VesselMicroWorld) return;
            _cube = GameObject.Find("InteractableCube")?.GetComponent<XRGrabInteractable>();
            if (_cube == null) return;

            _home = new Pose(_cube.transform.position, _cube.transform.rotation);
            _eye = Camera.main?.transform;
            _label = GameObject.Find("ArteryEntranceLabel")?.GetComponent<TMP_Text>();
            _title = _label != null ? _label.text : "";
            _cube.firstSelectEntered.AddListener(BeginDrag);
            _cube.lastSelectExited.AddListener(EndDrag);
        }

        void OnDestroy()
        {
            if (_cube == null) return;
            _cube.firstSelectEntered.RemoveListener(BeginDrag);
            _cube.lastSelectExited.RemoveListener(EndDrag);
        }

        void BeginDrag(SelectEnterEventArgs args)
        {
            _aim = (args.interactorObject as NearFarInteractor)?.curveOrigin;
            _ready = false;
            if (_label != null) _label.text = "拖向红圈";
        }

        // A far grab keeps its pickup depth. Accept the visible cube or the controller
        // ray over the opening, even when the physical collider is metres behind it.
        bool CanDrop()
        {
            var center = _cube.transform.position;
            if ((center - _home.position).sqrMagnitude < 0.04f * 0.04f) return false;
            // The capsule's local X diameter is the rendered portal diameter.
            // Give the rim some margin and relax it further after the user lines up.
            float radius = transform.lossyScale.x * (_ready ? 0.75f : 0.63f);
            float limit = radius * radius;
            bool Aimed(Vector3 origin, Vector3 direction)
            {
                var delta = transform.position - origin;
                return Vector3.Dot(delta, direction) > 0f &&
                       Vector3.Cross(delta, direction.normalized).sqrMagnitude <= limit;
            }
            return (center - transform.position).sqrMagnitude <= limit ||
                   (_eye != null && Aimed(_eye.position, center - _eye.position)) ||
                   (_aim != null && Aimed(_aim.position, _aim.forward));
        }

        void LateUpdate()
        {
            if (_cube == null || !_cube.isSelected || _traveling) return;
            bool ready = CanDrop();
            if (_ready == ready) return;
            _ready = ready;
            if (_label != null) _label.text = ready ? "<color=#FFCA63>松手进入</color>" : "拖向红圈";
            Debug.Log(ready ? "[LabCube] portal ready" : "[LabCube] portal exited");
        }

        void EndDrag(SelectExitEventArgs args)
        {
            if (_cube == null || _traveling) return;
            bool enter = !args.isCanceled && isActiveAndEnabled && CanDrop();
            _aim = null;
            _ready = false;
            if (_label != null) _label.text = _title;
            if (enter)
            {
                _cube.transform.position = transform.position;
                Debug.Log("[LabCube] portal accepted");
                Travel();
                return;
            }

            _cube.transform.SetPositionAndRotation(_home.position, _home.rotation);
            Debug.Log("[LabCube] returned home");
        }

        void Travel()
        {
            if (_traveling) return;
            _traveling = true;
            if (destination == Destination.VesselMicroWorld)
            {
                Debug.Log("[LabPortal] entering vessel");
                SceneFlowController.EnterArteryWorld();
            }
            else SceneFlowController.ReturnToLab();
        }
    }
}
