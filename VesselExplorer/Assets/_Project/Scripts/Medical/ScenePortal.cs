using UnityEngine;
using VesselExplorer.Core;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// XRI-selectable portal between scenes: "进入血管世界" pad in the Medical
    /// Lab and "返回实验室" pad in the Vessel Micro World.
    /// </summary>
    public class ScenePortal : MonoBehaviour
    {
        public enum Destination { MedicalLab, VesselMicroWorld }
        public Destination destination;

        void Awake()
        {
            var interactable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            if (interactable == null)
                interactable = gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            interactable.selectEntered.AddListener(_ => Travel());
        }

        void Travel()
        {
            if (destination == Destination.VesselMicroWorld) SceneFlowController.EnterArteryWorld();
            else SceneFlowController.ReturnToLab();
        }
    }
}
