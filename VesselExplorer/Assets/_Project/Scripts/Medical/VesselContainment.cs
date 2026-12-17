using UnityEngine;
using UnityEngine.InputSystem;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// 把相机约束在血管隧道内部, 并提供视角复位。
    /// v2 修复: 上一版按 XR Origin 的 (x,y) 径向钳制 — 但 Origin 本来就站在管底
    /// (距管轴 2.0m), 会被每帧强制"抬"到 1.4m, 与重力打架导致相机飘出后回不来。
    /// 现改为按**相机实际位置**钳制(径向 + 高度), Origin 只做补偿位移。
    /// </summary>
    public class VesselContainment : MonoBehaviour
    {
        public Transform xrOrigin;
        public Camera xrCamera;              // XR Origin 的中心相机
        public float maxCameraRadius = 2.5f; // 管内半径约 2.58m(外壳 2.7 - 0.12), 留余量
        public float maxCameraHeight = 2.3f; // 管顶约 2.58m, 留余量
        public float zMin = 1.0f;
        public float zMax = 59.0f;

        Vector3 _spawnPos;
        Quaternion _spawnRot;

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

        void LateUpdate()
        {
            if (xrOrigin == null || xrCamera == null) return;

            // 以相机实际位置为准: 径向 (x,y) 与高度都留在管内, 超出部分由 Origin 反向补偿。
            var c = xrCamera.transform.position;
            var radial = new Vector2(c.x, c.y);
            var len = radial.magnitude;
            if (len > maxCameraRadius)
            {
                var shift = radial * ((len - maxCameraRadius) / len);
                var p = xrOrigin.position;
                p.x -= shift.x;
                p.y -= shift.y;
                xrOrigin.position = p;
                c.x -= shift.x;
                c.y -= shift.y;
            }
            if (c.y > maxCameraHeight)
                xrOrigin.position -= new Vector3(0f, c.y - maxCameraHeight, 0f);

            var p2 = xrOrigin.position;
            p2.z = Mathf.Clamp(p2.z, zMin, zMax);
            xrOrigin.position = p2;
        }

        /// <summary>复位: 按 R(编辑器测试用), Origin 与相机回到出生位姿。</summary>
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
