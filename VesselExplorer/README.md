# Vessel Explorer 工程指南

[项目首页与五项任务](../README.md) · [PICO 模拟器](Documentation/PICO模拟器操作.md) · [Unity 编辑器与真机手柄](Documentation/手柄操作键位.md) · [部署检查表](Documentation/部署与真机验收清单.md) · [缺陷记录](Documentation/错误记录本.md) · [素材登记](Documentation/AssetCredits.md)

本目录是 Unity 工程根目录。以下命令均从本目录执行。要跑一次完整体验，先打开 `Assets/_Project/Scenes/Bootstrap.unity`，按 Play，再按任意键进入实验室。

### 画面与交互检查

- 实验室采用深蓝网格地面。将射线对准红色血管入口，青色环会亮起，按握把直接进入。也可把蓝方块拖向红圈，看到「松手进入」再松开。顶部小球可移动操作指引，松手固定。
- 血管内壁使用深红内皮纹理和随视角变化的高光。实验页可拖动运动刺激，观察数值与黄橙色剪切应力区域的变化。左侧的进度条随任务完成更新。
- PICO 模拟器中，若两手重叠、贴近相机或移出可视区域，手柄和射线起点会一同回到视野下方。原始位置可用时自动恢复。灰色手柄表示该侧正在待机，无法点击。检查 Unity 日志中 `[HandView]` 的 `raw`、`shown`、`adjusted`、`active` 和 `model`。真机正常启动时保留原生跟踪。

### PICO 模拟器移动与面板

进入血管后先松开抓取，点击模拟器画面使窗口接收输入。左手 W/S/A/D 或右手 I/K/J/L 分别向前、后、左、右移动。入口附近后退空间有限，建议先试前进。

用左手 Q 或右手 U 点左下角「移动与面板」，可分步移动、单独开关任务、控制和知识面板，也可以复位。抓取物体时暂停连续移动，抓住 PCSK9 时摇杆可缩放模型。答题和报告期间入口会暂时收起。

在本目录运行 `./检查手柄.command --left` 检查左手，或运行 `./检查手柄.command` 检查右手。脚本会尝试开启对应手柄的按键模式，按提示操作后可查看 `Logs/手柄检查.txt`。

## 1. 打开前核对环境

| 项目 | 本工程的配置 |
| --- | --- |
| Unity | `6000.3.30f1`，精确版本见 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) |
| Android | Android Build Support、SDK、NDK、OpenJDK，目标架构 ARM64，IL2CPP，最低 API 29 |
| XR | PICO Integration SDK 3.4.0、XR Interaction Toolkit 3.3.2、XR Core Utils 2.6.0 |
| 渲染与输入 | URP、Linear 色彩空间、Input System 1.20.1、UGUI 与 TextMesh Pro |
| 离线检查 | Python 3，使用仓库内的 `tools/` 脚本 |

**最容易阻止首次导入的是 PICO SDK 的本地路径。** [Packages/manifest.json](Packages/manifest.json) 中的 `com.unity.xr.picoxr` 使用 `file:` 引用，相对路径从 `Packages/` 目录解析。请确认目标目录包含 SDK 的 `package.json`。如果 SDK 放在其他位置，修改这一项即可。包解析结果见 [packages-lock.json](Packages/packages-lock.json)。

在 macOS 上可先用以下命令检查当前路径和资源。资产检查会核对场景、网格、材质、[应用图标](Assets/_Project/Art/VesselExplorer.png)和开场配乐，还会在临时目录重新合成血管环境音并比对。音量调节和场景切换由 PlayMode 测试覆盖。

```bash
python3 - <<'PY'
import json
from pathlib import Path
manifest = Path("Packages/manifest.json")
source = json.loads(manifest.read_text())["dependencies"]["com.unity.xr.picoxr"]
sdk = (manifest.parent / source.split("file:", 1)[1] / "package.json").resolve()
print(sdk)
package = json.loads(sdk.read_text())
assert package["name"] == "com.unity.xr.picoxr"
print(package["version"])
PY
python3 -B ../tools/verify_vessel.py
```

## 2. 选择调试入口

在安装了 PICO CLI、adb 和 `Pico_Emulator_6_3` 的 Mac 上，关闭此工程的 Unity 编辑器，在系统终端运行 `./启动血管探险.command`。脚本先执行场景测试，再构建、校验、安装并启动 APK。日志保存在 `Logs/` 的时间戳目录。如果受限环境报告 `listen EPERM` 且路径包含 `Unity-Upm-`，请改用系统终端。若已看到 `[Package Manager] Connected to IPC stream`，请等待本次导入完成。

标题页和实验室播放 48 秒的立体声配乐《微流》，可用 [作曲脚本](Tools/compose_opening.py) 和 NumPy 重新生成。进入血管后切换到 12 秒的血流和心跳声，导师讲解时自动调低。音量随全局设置保存。
在血管内点「设置 → 一键复位」，视点回到入口，模拟手柄、任务窗和实验窗恢复位置。实体手柄跟随实际手部。任务进度、实验参数和音量保持不变。

| 场景 | 适合检查 | 预期表现 |
| --- | --- | --- |
| [Bootstrap](Assets/_Project/Scenes/Bootstrap.unity) | 完整启动流程 | 任意按键进入实验室 |
| [MedicalLab](Assets/_Project/Scenes/MedicalLab.unity) | 悬浮面板、抓取和场景切换 | 操作指引在左前方随眼高定位。抓住顶部小球移动，松开后停在新位置。用握把选中右侧血管入口 |
| [VesselMicroWorld](Assets/_Project/Scenes/VesselMicroWorld.unity) | 实验、任务、音画和边界 | 左侧任务进度，右侧微观世界。默认显示生理实验页。挑战与报告在同一场景内切换 |

在 Game 视图切到模拟器手柄模式。用 `T` 点按钮或按住拖动滑杆，用 `G` 选择对象和抓取把手。血管场景里 `M`、`N`、`B` 分别控制微观世界、任务进度和知识面板，`R` 复位。真机上微观世界用 A/X，任务进度用 B/Y，知识面板用摇杆下压。

## 3. 构建 Android APK

[PICO 启动器配置](Assets/_Project/Editor/PicoLauncherIcon.cs)在构建和导出时，把同一张红细胞图片写入应用图层及 Android 普通、圆形图标，并从 `Tools/PicoIcon` 复制 PICO 生成的资源列表和 SDF。请保留该目录。如果更换透明轮廓，请重新生成对应的 SDF。旧英文版包名不同，可能与中文版同时出现。

Unity 菜单 **Vessel Explorer → Phase 6 · Build Android APK** 会打包当前场景，输出 [构建脚本](Assets/_Project/Editor/Phase6Runner.cs) 中指定的 `Builds/Android/VesselExplorer.apk`。仅修改脚本、着色器或已保存的场景时，可以直接构建。桌面 Play 不会更新头显中的安装包。

命令行构建前先保存并关闭正在使用该工程的 Unity 编辑器。下例适用于 Unity Hub 的 macOS 默认安装目录。

```bash
UNITY="/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity"
mkdir -p Logs
"$UNITY" -batchmode -quit -buildTarget Android -projectPath "$PWD" \
  -executeMethod VesselExplorer.EditorTools.Phase6Runner.BuildAndExit \
  -logFile "$PWD/Logs/android-build.log"
grep -F '[Phase6] Android build Succeeded' Logs/android-build.log
```

本地构建采用开发机的默认调试签名，应用名为「血管探险」，包名为 `com.vesselxplorer.demo`。与旧模板包名的安装可以并存，存档不会自动转移。历史演示签名已公开，不得用于正式分发。检查日志中的成功标记和 APK 修改时间，避免误装上次的产物。

连接已授权的 PICO 设备，在 `adb` 已加入 PATH 的终端中执行以下命令。覆盖安装需要兼容的原应用签名。遇到签名冲突先确认当前应用与安装包的身份，卸载会清除本地学习进度。

```bash
adb devices
adb install -r Builds/Android/VesselExplorer.apk
adb logcat -s Unity | grep -E 'VesselPerf|QuestFlow|Vessel|Exception'
```

## 4. 回归测试

### 自动化检查

在 Unity Test Runner 分别执行 EditMode 和 PlayMode。命令行也可运行，结果保存在 `Logs/`。检查两个 XML 的失败数及日志中的编译异常。

```bash
UNITY="/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity"
mkdir -p Logs
for mode in EditMode PlayMode; do
  "$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform "$mode" \
    -testResults "$PWD/Logs/$mode.xml" -logFile "$PWD/Logs/$mode.log" || break
done
```

### 佩戴头显逐项检查

| 操作 | 通过条件 |
| --- | --- |
| 进入 MedicalLab 后等待 10 秒，改变眼高，再将指引面板拖高并松手 | 抓取前面板保持在视线略上方，松手后保持在放置位置。音量与退出按钮可操作。右侧方块在红圈外松手后应回到初始悬浮位置 |
| 在血管内左右转头，分别按 A/X、B/Y | 默认两个面板顶边对齐，中间可观察血流。每个按键只切换对应面板 |
| 在「生理实验」把运动刺激从 0% 拖至 100%，再拖回 | 滑块和百分比同步，默认参数下心率从 60 变到 160 bpm 再返回。提前试过后，第五项仍能从低于 50% 再次跨过阈值 |
| 进入血管，移开面板后点击「设置 → 一键复位」 | 手柄和面板归位，实验页重新可见，观察任务和音量保持不变 |
| 打开「设置」调音量，切到「场景控制」再回到实验页 | 同时只出现一页。各滑杆保留数值，音量不会随运动刺激变化 |
| 切换病变、播放吞噬演示，完成五项任务 | 斑块出现，知识面板在下方。挑战和报告期间主面板与设置一起收起 |
| 在 0.6、1.0、1.4 倍截面下走到两端，前倾、后退、使用传送踏板 | 看不到敞口，视角保持在管内，步道和返回入口可用 |
| 恢复初始参数，等待热力图刷新，再将射线指向内皮 | 内皮保持深红。加载和悬停时整面管壁不会突然变成浅粉或蓝白 |
| 连续听至少 24 秒，分别在正常、病变状态停留 | 确认没有持续底噪，操作提示和导师语音仍可听见。记录 `[VesselPerf]` 的帧率、P95 帧时、红细胞粒子数和分配内存 |

以上为验收标准。记录实测结果时请附设备型号、APK 构建时间或哈希，以及对应的 XML 和日志。离线网格检查或脚本编译不能替代 Unity 运行和真机测试。

## 5. 修改与重建

| 修改目标 | 代码或数据入口 |
| --- | --- |
| 面板布局、分页、跟随及抓取 | [微观世界构建器](Assets/_Project/Editor/VesselMicroWorldBuilder.cs)、[实验室构建器](Assets/_Project/Editor/SceneBuilder.cs)、[切页控制](Assets/_Project/Scripts/Medical/SceneInteractionController.cs)、[定位](Assets/_Project/Scripts/Medical/FaceCamera.cs)、[抓取](Assets/_Project/Scripts/Medical/PanelHandle.cs) |
| 运动刺激、流速和应力图 | [实验控制器](Assets/_Project/Scripts/Medical/PhysioExperimentController.cs)、[教学参数](Assets/_Project/Data/Simulation/physio_model.json)、[应力模型](Assets/_Project/Scripts/Simulation/ShearStressModel.cs)、[管壁着色器](Assets/_Project/Art/Shaders/VesselWss.shader) |
| 血管封口和防跌落 | [内皮生成](Assets/_Project/Editor/Phase2Assets.cs)、[头显与步道限位](Assets/_Project/Scripts/Medical/VesselContainment.cs) |
| 任务、挑战、导师与存档 | [任务数据](Assets/_Project/Data/Quests/)、[流程控制](Assets/_Project/Scripts/Gameplay/QuestFlowController.cs)、[本地存档](Assets/_Project/Scripts/Core/SaveStore.cs) |
| 场景生成与内容源 | [Phase2Runner](Assets/_Project/Editor/Phase2Runner.cs)、[MedicalDataContent](Assets/_Project/Editor/MedicalDataContent.cs)、[运行时数据](Assets/_Project/Data/) |

**全量重建会写回生成数据、网格、材质、预制体和场景。** 重建前请保存或提交需要保留的修改。更改生成的 JSON 时同步修改 `MedicalDataContent.cs`，调整场景布局时同步更新构建器。需要从源码重新生成时，使用菜单 **Vessel Explorer → Rebuild All (Phase 1-3)** 或以下命令。

```bash
UNITY="/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity"
mkdir -p Logs
"$UNITY" -batchmode -quit -projectPath "$PWD" \
  -executeMethod VesselExplorer.EditorTools.Phase2Runner.RunAll \
  -logFile "$PWD/Logs/rebuild.log"
```

## 6. 常见问题

- **运动刺激拖不动**　确认右侧是「生理实验」页，射线指向滑轨，使用扳机。若还有单独的设置浮窗，说明运行的是旧场景或旧 APK。检查场景中只有 `ArteryPanel/SettingsPage`，没有独立的 `SettingsPanel`。
- **找回实验室操作指引**　按菜单键、手柄主键或键盘 `M` 隐藏，再按一次即可让面板回到当前视线左前方。面板跟随时中心通常在眼高上方 12 厘米，底边离地至少 12 厘米。抓取顶部小球后停止跟随，松手固定。
- **血管内的移动平面**　[血管视点约束](Assets/_Project/Scripts/Medical/VesselContainment.cs) 仅关闭血管场景的 XR 重力。相机会保持在管轴高度，追踪空间随头部和手柄一起平移。左右面板默认在前方 1.4 米，转向管壁和封口时自动避让。
- **实验室视点贴地**　[实验室眼高保护](Assets/_Project/Scripts/Medical/LabEyeHeight.cs) 在启动或跟踪空间重置后的 3 秒内检查眼高。若高度低于 40 厘米，临时将头部和手柄一起抬至 1.5 米眼高。原始眼高恢复到 65 厘米时撤销补偿。查看 Unity 日志中的 `[LabHeight]`，`raw` 是补偿前相对 XR Origin 的高度，`lift` 是补偿量，`eye` 是相机实际离地高度，单位均为米。
- **看不到斑块**　默认从正常状态开始。在「场景控制」选择「正常 / 病变」。若主面板被手动移走，可重新进入血管场景恢复默认位置。
- **进入场景后任务进度不同**　学习进度保存在本机。报告页的「重新探索」会重置学习进度，音量单独保留。
- **构建成功但头显无变化**　核对安装包路径、构建时间和设备。确认当前窗口打开的是打包所用的工程，随后重新安装 APK。

教学数据和医学条目仍需专业审核。实验参数、心率和剪切应力均用于说明模型行为，不用于个人健康评估。
