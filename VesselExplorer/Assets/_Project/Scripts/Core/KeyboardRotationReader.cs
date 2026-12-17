#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace VesselExplorer.Core
{
    /// <summary>
    /// 方向键旋转的「度/秒」读数器(E-47)。模拟器默认的方向键旋转是「每帧固定角度、不乘时间」——
    /// 编辑器 Play 时 vSync 关闭、帧率远高于 60, 帧率越高转得越快(实测 19–44°/s, 设计值只有 2.4°/s)。
    /// 这里接管模拟器的 keyboardRotationDeltaInput, 按帧间隔返回「输入单位」:
    /// 角度/秒 = 单位/秒 × 灵敏度 → 与帧率无关, 速度就是 EditorSimulatorPreset 里写的 °/秒。
    /// 仅编辑器; 由 EditorSimulatorPreset 在运行时挂到模拟器对象上(不进场景序列化, 不进包)。
    /// </summary>
    public class KeyboardRotationReader : MonoBehaviour, IXRInputValueReader<Vector2>
    {
        public XRInteractionSimulator simulator;

        public Vector2 ReadValue()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            // 方向键没有类型化属性(Keyboard 只有字母/数字等), 走索引器。
            var x = (kb[Key.RightArrow].isPressed ? 1 : 0) - (kb[Key.LeftArrow].isPressed ? 1 : 0);
            var y = (kb[Key.UpArrow].isPressed ? 1 : 0) - (kb[Key.DownArrow].isPressed ? 1 : 0);
            if (x == 0 && y == 0) return Vector2.zero;

            var fpsMode = simulator != null && simulator.manipulatingFPS;
            var pitchDegPerSec = fpsMode ? EditorSimulatorPreset.KeyboardPitchDegPerSecFps : EditorSimulatorPreset.KeyboardPitchDegPerSec;
            var yawDegPerSec = fpsMode ? EditorSimulatorPreset.KeyboardYawDegPerSecFps : EditorSimulatorPreset.KeyboardYawDegPerSec;
            // ⚠️ 模拟器字段名与实际轴相反(E-34): 水平输入 × rotateXSensitivity = 偏航; 垂直输入 × rotateYSensitivity = 俯仰。
            var yawSensitivity = simulator != null ? simulator.rotateXSensitivity : 0f;
            var pitchSensitivity = simulator != null ? simulator.rotateYSensitivity : 0f;
            var dt = Time.deltaTime;
            // E-49: 必须乘方向系数 x/y——首版漏乘, 任意方向键都输出「右偏+上抬」同一复合方向(√(8²+10²)≈13°/s)。
            return new Vector2(
                x * (yawSensitivity > 0f ? yawDegPerSec / yawSensitivity * dt : 0f),
                y * (pitchSensitivity > 0f ? pitchDegPerSec / pitchSensitivity * dt : 0f));
        }

        public bool TryReadValue(out Vector2 value)
        {
            value = ReadValue();
            return true;
        }
    }
}
#endif
