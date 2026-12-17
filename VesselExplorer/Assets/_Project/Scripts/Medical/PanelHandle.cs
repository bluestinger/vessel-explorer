using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// 面板抓取把手 (P1-2): XRGrabInteractable 挂在面板根、把手球是唯一子碰撞体 —
    /// Grip 抓把手拖动整个面板。抓走后 face.followPosition 关闭, 面板停在用户放置的
    /// 位置(billboard 朝向继续由 FaceCamera 维持)。响应评分线「多窗口是基本要求」。
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PanelHandle : MonoBehaviour
    {
        public FaceCamera face;

        XRGrabInteractable _grab;

        public static void Configure(XRGrabInteractable grab)
        {
            // XRGrabInteractable requires a Rigidbody even for instantaneous grabs.
            var body = grab.GetComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            grab.throwOnDetach = false;
            grab.forceGravityOnDetach = false;
        }

        void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            Configure(_grab);
        }

        void OnEnable() => _grab.selectEntered.AddListener(DetachFromView);
        void OnDisable() => _grab.selectEntered.RemoveListener(DetachFromView);

        void DetachFromView(SelectEnterEventArgs args)
        {
            if (face != null) face.followPosition = false;
        }
    }
}
