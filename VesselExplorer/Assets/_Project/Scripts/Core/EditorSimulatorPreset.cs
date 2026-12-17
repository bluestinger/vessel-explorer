#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace VesselExplorer.Core
{
    /// <summary>
    /// 编辑器模拟器(XRInteractionSimulator)手感预设 —— 灵敏度数值的唯一来源:
    /// SceneBuilder 建场景时套用;Play 进入每个场景后再套一次(场景里存的旧 override 不必手改,
    /// 改这里一个数、重编译即生效)。真机没有模拟器,整段代码仅在编辑器下编译。
    /// ⚠️ 字段名与实际轴相反(E-34):XRI 3.3.2 ProcessPoseInput 无约束分支 anglesDelta=(scaled.y, scaled.x, 0)
    /// → rotateYSensitivity 缩放「垂直输入」(鼠标 Δy / ↑↓)= 俯仰;rotateXSensitivity 缩放「水平输入」= 偏航。
    /// Inspector tooltip 写的「x 轴 pitch」不可信。
    /// </summary>
    public static class EditorSimulatorPreset
    {
        /// <summary>上下(俯仰):**鼠标**垂直移动每点转多少度(方向键见下面的 °/秒 常量)。</summary>
        public const float PitchSensitivity = 0.02f;

        /// <summary>左右(偏航)鼠标灵敏度,单位同上。</summary>
        public const float YawSensitivity = 0.03f;

        /// <summary>E-47/E-48 方向键旋转, 按度/秒、与帧率无关(由 KeyboardRotationReader 接管模拟器输入)。
        /// 手柄模式(瞄准用):用户体感标定——13°/s「太慢」, 47°/s「有点快」, 取中间偏上。</summary>
        public const float KeyboardPitchDegPerSec = 26f;
        public const float KeyboardYawDegPerSec = 45f; // E-50: 用户要求左右 1.5 倍(30 → 45)

        /// <summary>E-47 方向键旋转, FPS 模式(环顾用)。</summary>
        public const float KeyboardPitchDegPerSecFps = 30f;
        public const float KeyboardYawDegPerSecFps = 36f;

        public const float ScrollRotateSensitivity = 0.02f;

        /// <summary>前后 W/S:实际速度 = 此值 × bodyTranslateMultiplier(5)= 2.0 m/s(默认 0.2×5=1.0)。</summary>
        public const float ForwardTranslateSpeed = 0.4f;

        /// <summary>左右 A/D(FPS 模式):实际速度 = 此值 × 5 = 1.0 m/s(默认值, 收拢进预设单点维护)。</summary>
        public const float TranslateXSpeed = 0.2f;

        /// <summary>升降 Q/E:实际速度 = 此值 × bodyTranslateMultiplier(5)= 0.1 m/s。
        /// E-45: 恢复正常速度、不分档(E-42/43 压到 1.25cm/s 是"上下移动=W/S"误解的产物, 用户确认恢复)。</summary>
        public const float TranslateYSpeed = 0.02f;

        /// <summary>E-46: 单/双手柄模式左右 A/D = 1/10 → 0.1 m/s 微调档。</summary>
        public const float DeviceModeTranslateXFactor = 0.1f;

        /// <summary>E-46: 单/双手柄模式前后 W/S = 1/10 → 0.2 m/s 微调档。</summary>
        public const float DeviceModeTranslateZFactor = 0.1f;

        static bool _installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_installed) return; // 关闭 Domain Reload 时静态状态跨 Play 保留,防重复订阅
            _installed = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyToAllLoaded();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToAllLoaded();

        static void ApplyToAllLoaded()
        {
            foreach (var simulator in Object.FindObjectsByType<XRInteractionSimulator>(FindObjectsSortMode.None))
                ApplyTo(simulator);
        }

        public static void ApplyTo(XRInteractionSimulator simulator)
        {
            var pitchBefore = simulator.rotateYSensitivity;
            var yawBefore = simulator.rotateXSensitivity;
            var translateZBefore = simulator.translateZSpeed;
            simulator.rotateYSensitivity = PitchSensitivity;
            simulator.rotateXSensitivity = YawSensitivity;
            simulator.mouseScrollRotateSensitivity = ScrollRotateSensitivity;
            simulator.translateZSpeed = ForwardTranslateSpeed;
            simulator.translateXSpeed = TranslateXSpeed;
            simulator.translateYSpeed = TranslateYSpeed;
            // E-43/E-44: 左右/前后按操纵目标分微调档(升降 Y 不分档, 见 TranslateYSpeed 注释)。
            if (simulator.GetComponent<SimulatorSpeedWatcher>() == null)
                simulator.gameObject.AddComponent<SimulatorSpeedWatcher>();
            // E-47: 方向键旋转改为「度/秒」且与帧率无关。只在运行时接管(构建期不往场景里塞编辑器专用组件)。
            if (Application.isPlaying)
            {
                var reader = simulator.GetComponent<KeyboardRotationReader>();
                if (reader == null) reader = simulator.gameObject.AddComponent<KeyboardRotationReader>();
                reader.simulator = simulator;
                var keyboardRotation = simulator.keyboardRotationDeltaInput;
                keyboardRotation.inputSourceMode = XRInputValueReader<Vector2>.InputSourceMode.ObjectReference;
                keyboardRotation.SetObjectReference(reader);
            }
            Debug.Log($"[SimulatorPreset] {simulator.gameObject.scene.name}: 上下 {pitchBefore}→{PitchSensitivity}, " +
                      $"左右 {yawBefore}→{YawSensitivity}, 前后 {translateZBefore}→{ForwardTranslateSpeed}(×5={ForwardTranslateSpeed * 5f:0.0}m/s), " +
                      $"升降速度 {TranslateYSpeed}, 滚轮 {ScrollRotateSensitivity}");
        }
    }

    /// <summary>
    /// E-43/E-44/E-46: 每帧按模拟器操纵目标切换左右/前后档位(升降不分档)——
    /// FPS 模式(没人被选中) = 全速: 左右 1.0 m/s / 前后 2.0 m / 升降 0.1 m/s;
    /// 单/双手柄模式(移动的是手柄模型) = 微调档: 左右 ×0.1(0.1 m/s) / 前后 ×0.1(0.2 m/s)。
    /// </summary>
    [AddComponentMenu("")] // 不进 Add Component 菜单
    public class SimulatorSpeedWatcher : MonoBehaviour
    {
        XRInteractionSimulator _sim;
        bool _lastFps = true;

        // E-46 就地实测: 手柄模式下每 0.5s 打印一次「手柄模型的真实 平移/旋转速度 + 当时按着的键」。
        // 隔离工程只能量到模拟器内部状态(设备/模型在批处理里不跟随), 用户编辑器里的真相靠这行日志。
        Transform _left, _right, _cam;
        Vector3 _pL, _pR, _pC;
        Quaternion _qL, _qR;
        float _windowStart = -1f;
        bool _controllersResolved;
        readonly HashSet<string> _keys = new HashSet<string>();
        static readonly (Key key, string name)[] k_Watched =
        {
            (Key.W, "W"), (Key.A, "A"), (Key.S, "S"), (Key.D, "D"), (Key.Q, "Q"), (Key.E, "E"),
            (Key.UpArrow, "↑"), (Key.DownArrow, "↓"), (Key.LeftArrow, "←"), (Key.RightArrow, "→"),
        };

        void OnEnable()
        {
            _sim = GetComponentInChildren<XRInteractionSimulator>();
            if (_sim == null) enabled = false;
        }

        void Update()
        {
            if (_sim == null) return;
            var fps = _sim.manipulatingFPS;
            if (fps != _lastFps) // 切档日志——数值从常量算出, 不会与实际设定脱节
            {
                _lastFps = fps;
                var mult = _sim.bodyTranslateMultiplier;
                Debug.Log(fps
                    ? $"[SimulatorSpeedWatcher] FPS 全速档: A/D {EditorSimulatorPreset.TranslateXSpeed * mult:F2} / W/S {EditorSimulatorPreset.ForwardTranslateSpeed * mult:F2} m/s"
                    : $"[SimulatorSpeedWatcher] 手柄微调档: A/D {EditorSimulatorPreset.TranslateXSpeed * EditorSimulatorPreset.DeviceModeTranslateXFactor * mult:F2} / W/S {EditorSimulatorPreset.ForwardTranslateSpeed * EditorSimulatorPreset.DeviceModeTranslateZFactor * mult:F2} m/s");
            }
            _sim.translateXSpeed = fps
                ? EditorSimulatorPreset.TranslateXSpeed
                : EditorSimulatorPreset.TranslateXSpeed * EditorSimulatorPreset.DeviceModeTranslateXFactor;
            _sim.translateZSpeed = fps
                ? EditorSimulatorPreset.ForwardTranslateSpeed
                : EditorSimulatorPreset.ForwardTranslateSpeed * EditorSimulatorPreset.DeviceModeTranslateZFactor;

            Sample(fps);
        }

        void BeginWindow(float now)
        {
            _windowStart = now;
            _t0Scaled = Time.time;
            _keys.Clear();
            _fpsSum = 0f; _fpsFrames = 0; _mousePx = 0f;
            if (_left != null) { _pL = _left.position; _qL = _left.rotation; }
            if (_right != null) { _pR = _right.position; _qR = _right.rotation; }
            if (_cam == null) _cam = Camera.main != null ? Camera.main.transform : null;
            if (_cam != null) _pC = _cam.position;
        }

        // E-47 取证: 窗口内的平均帧率与鼠标位移(区分「方向键每帧累加」和「鼠标在转」)。
        float _fpsSum;
        int _fpsFrames;
        float _mousePx;
        float _t0Scaled;

        /// <summary>
        /// 每 0.5s 一个窗口:只要窗口内按过观察键、或手柄模型动过,就打印一行真实速度 + 帧率 + 鼠标位移。
        /// </summary>
        void Sample(bool fpsMode)
        {
            if (!_controllersResolved)
            {
                var origin = FindFirstObjectByType<XROrigin>();
                if (origin == null) return;
                _left = origin.transform.Find("Camera Offset/Left Controller");
                _right = origin.transform.Find("Camera Offset/Right Controller");
                if (_right == null) return;
                _controllersResolved = true;
            }

            var kb = Keyboard.current;
            if (kb != null)
                foreach (var k in k_Watched)
                    if (kb[k.key].isPressed) _keys.Add(k.name);
            _fpsSum += 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            _fpsFrames++;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                _mousePx += mouse.delta.value.magnitude;
                if (mouse.rightButton.isPressed) _keys.Add("鼠标右键");
            }

            var now = Time.unscaledTime;
            if (_windowStart < 0f || now - _windowStart > 2f)
            {
                BeginWindow(now);
                return;
            }
            var dt = now - _windowStart;
            if (dt < 0.5f) return;

            var moveR = Vector3.Distance(_right.position, _pR);
            var rotR = Quaternion.Angle(_qR, _right.rotation);
            var moveC = _cam != null ? Vector3.Distance(_cam.position, _pC) : 0f;
            if (_keys.Count > 0 || moveR > 0.003f || rotR > 0.5f)
                Debug.Log($"[SimulatorSpeedWatcher] 实测(0.5s) {(fpsMode ? "FPS" : "手柄")}模式 按键=[{string.Join(" ", _keys)}] " +
                          $"右手柄: 平移 {moveR / dt:F2} m/s 旋转 {rotR / dt:F0}°/s | 相机: {moveC / dt:F2} m/s | " +
                          $"帧率 {_fpsSum / Mathf.Max(1, _fpsFrames):F0}fps 鼠标位移 {_mousePx:F0}px | " +
                          $"窗口 {_fpsFrames} 帧: 缩放时钟 {Time.time - _t0Scaled:F3}s / 墙钟 {dt:F3}s (设定: W/S {_sim.translateZSpeed * _sim.bodyTranslateMultiplier:F2}、A/D {_sim.translateXSpeed * _sim.bodyTranslateMultiplier:F2} m/s; " +
                          $"方向键 {(fpsMode ? EditorSimulatorPreset.KeyboardPitchDegPerSecFps : EditorSimulatorPreset.KeyboardPitchDegPerSec):F0}°/s)");
            BeginWindow(now);
        }
    }
}
#endif
