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
    public class FaceCamera : MonoBehaviour
    {
        public bool followPosition = false;
        public Vector3 offset = new Vector3(0f, 0f, 1.8f); // 相机朝向坐标系下的偏移(x右, y上, z前)
        public float refaceAngleDegrees = 25f;             // 朝向死区(度); 0 = 每帧连续面向(旧行为)

        Transform _camera;
        float _anchorYaw;
        bool _anchored;

        void OnEnable() => _anchored = false; // 重新显示/激活时立即面向用户

        void LateUpdate()
        {
            if (_camera == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                _camera = cam.transform;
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

        void Apply(float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            if (followPosition)
                transform.position = _camera.position + q * offset;
            transform.rotation = q;
        }
    }
}
