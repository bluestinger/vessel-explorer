using UnityEngine;

namespace VesselExplorer.Core
{
    /// <summary>
    /// XR Interaction Simulator 只在编辑器 Play 里才有意义(键鼠模拟 XR 输入)。
    /// 真机构建中整棵实例禁用 — 编辑器测试工作流不受影响。
    /// </summary>
    public class SimulatorDeviceGuard : MonoBehaviour
    {
#if !UNITY_EDITOR
        void Awake() => gameObject.SetActive(false);
#endif
    }
}
