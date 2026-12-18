using UnityEngine;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// Billboard + 可选位置跟随。
    /// - rotation: 面向用户(yaw), 防止从背面看到镜像文字;
    /// - followPosition = true 时: 位置每帧 = 相机位置 + offset(相机朝向坐标系),
    ///   让面板像 HUD 一样跟着人走(隧道深处也不会留在身后);
    /// - refaceAngleDegrees > 0 时朝向带死区: 头部偏转超过该角度才重新面向用户,
    ///   两次回正之间面板世界朝向固定, 射线落点与手柄转角保持 1:1 —— 逐帧跟头转时
    ///   转头会"偷走"射线位移, 表现为拖滑杆时手柄转很多、滑块走很少。
    /// </summary>
    [DefaultExecutionOrder(200)] // After vessel containment has corrected the tracked pose.
    public class FaceCamera : MonoBehaviour
    {
        public enum Dock { Free, UpperLeft, UpperRight, ReportLeft, ReportCenter, EmulatorTools }
        public const float ReportSpacing = 1.06f;
        const float HandleClearance = 36f;
        public const float VesselPanelDepth = 1.4f;
        const float OuterEdge = 0.515f;
        const float TopEdge = 0.32f;
        public Dock dock;
        public BoxCollider followFloor; // Optional clearance for a following world-space canvas.
        public bool followPosition = false;
        public Vector3 offset = new Vector3(0f, 0f, 1.8f); // 相机朝向坐标系下的偏移(x右, y上, z前)
        public float refaceAngleDegrees = 25f;             // 朝向死区(度); 0 = 每帧连续面向(旧行为)

        Transform _camera;
        Camera _view;
        VesselContainment _vessel;
        Vector3 _baseScale;
        float _anchorYaw;
        bool _anchored;

        void OnEnable() => _anchored = false; // 重新显示/激活时立即面向用户

        public void Recall()
        {
            followPosition = true;
            _anchored = false;
        }

        void Start()
        {
            if (!followPosition || !(transform is RectTransform)) return;
            _vessel = GetComponentInParent<VesselContainment>();
            _baseScale = transform.localScale;
        }

        void LateUpdate()
        {
            if (_camera == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                _camera = cam.transform;
                _view = cam;
                Debug.Log($"[FaceCam] camera resolved: {name} → {_camera.name} (follow={followPosition})");
            }
            // 跟随面板: 复制相机 yaw(面板始终在人前方, 已验证);
            // 固定面板: 按「面板→相机」向量定向 — 复制相机 yaw 在用户绕到世界另一侧/
            // 设备 recenter(camYaw≈180)时会把背面转向用户 → 文字镜像(12-17 上机截图)。
            var targetYaw = followPosition
                ? _camera.rotation.eulerAngles.y
                : YawTowardsCamera();
            if (refaceAngleDegrees <= 0f)
            {
                Apply(targetYaw);
                return;
            }
            if (!_anchored || Mathf.Abs(Mathf.DeltaAngle(_anchorYaw, targetYaw)) >= refaceAngleDegrees)
            {
                _anchorYaw = targetYaw;
                _anchored = true;
            }
            Apply(_anchorYaw);
        }

        /// <summary>面板朝向相机的 yaw(让可读面 -Z 指向相机位置)。</summary>
        float YawTowardsCamera()
        {
            var toCam = _camera.position - transform.position;
            return Mathf.Atan2(-toCam.x, -toCam.z) * Mathf.Rad2Deg;
        }

        // Keep a clear central sight line between the two panels. Use one width for both
        // panels and align their top edges. Only yaw recentres, so looking up
        // at a slider doesn't move the panel out of reach.
        public static Vector3 CornerOffset(Dock corner, float depth, Vector2 size,
            float verticalFov, float aspect, out float scale)
        {
            float halfY = Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad);
            float outer = Mathf.Min(OuterEdge, halfY * aspect * 0.86f);
            float top = Mathf.Min(TopEdge, halfY * 0.82f);
            if (corner == Dock.EmulatorTools)
            {
                // Below the quest list, alongside the central knowledge card.
                float toolWidth = Mathf.Min(.222f, Mathf.Min(outer * .44f, top * .76f));
                scale = toolWidth * depth / size.x;
                return new Vector3((-outer + toolWidth * .5f) * depth,
                    -top * .14f * depth - size.y * scale * .5f, depth);
            }
            if (corner == Dock.ReportLeft || corner == Dock.ReportCenter)
            {
                // Size the full spread to the available view, including the top grab handle.
                bool paired = corner == Dock.ReportLeft;
                float span = paired ? 1f + ReportSpacing : 1f;
                float byWidth = 2f * halfY * aspect * .93f / span;
                float byHeight = halfY * .90f * size.x / (size.y * .5f + HandleClearance);
                float card = Mathf.Min(paired ? .60f : 1.02f, Mathf.Min(byWidth, byHeight));
                scale = card * depth / size.x;
                return new Vector3(paired ? -ReportSpacing * card * depth * .5f : 0f, 0f, depth);
            }
            float width = Mathf.Min(0.44f, Mathf.Min(outer * 0.85f, top * 1.38f));
            scale = width * depth / size.x;
            float x = (outer - width * 0.5f) * depth;
            return new Vector3(corner == Dock.UpperLeft ? -x : x, top * depth - size.y * scale * 0.5f, depth);
        }

        void Apply(float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            if (followPosition)
            {
                var local = offset;
                var panel = transform as RectTransform;
                float outer = OuterEdge, top = dock == Dock.Free ? .50f : TopEdge + .05f;
                float dockScale = 0f;
                if (dock != Dock.Free && panel != null)
                {
                    local = CornerOffset(dock, 1f, panel.rect.size, _view.fieldOfView, _view.aspect, out dockScale);
                    if (dock == Dock.ReportLeft || dock == Dock.ReportCenter)
                    {
                        outer = Mathf.Abs(local.x) + panel.rect.width * dockScale * .5f;
                        top = (panel.rect.height * .5f + HandleClearance) * dockScale;
                    }
                }
                else if (panel != null && offset.z > 0f)
                {
                    float bottom = offset.y + panel.rect.yMin * _baseScale.y;
                    float upper = offset.y + (panel.rect.yMax + HandleClearance) * _baseScale.y;
                    top = Mathf.Max(top, Mathf.Max(Mathf.Abs(bottom), Mathf.Abs(upper)) / offset.z);
                }
                // Include the grab handles above the canvases. Scale with depth so
                // turning near a cap never enlarges the UI or moves a slider on screen.
                float depth = _vessel != null
                    ? _vessel.Bounds.PanelDepth(_camera.position - _vessel.transform.position,
                        q * Vector3.forward, offset.z, outer, top)
                    : offset.z;
                if (dock != Dock.Free && panel != null)
                {
                    local *= depth;
                    var desired = Vector3.one * (dockScale * depth);
                    if (panel.localScale != desired) panel.localScale = desired;
                }
                else if (_vessel != null && offset.z > 0f)
                {
                    float ratio = depth / offset.z;
                    local *= ratio;
                    var desired = _baseScale * ratio;
                    if (transform.localScale != desired) transform.localScale = desired;
                }
                var target = _camera.position + q * local;
                if (followFloor != null && transform is RectTransform canvas)
                {
                    float bottom = canvas.rect.height * canvas.pivot.y * canvas.lossyScale.y;
                    target.y = Mathf.Max(target.y, followFloor.bounds.max.y + bottom + 0.12f);
                }
                transform.position = target;
            }
            transform.rotation = q;
        }
    }
}
