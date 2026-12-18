# 血管探险 · Vessel Explorer

PICO Space Program 2026 参赛项目 · Unity 6000.3.30f1 · PICO VR · 中文教学演示

进入血管后，先把「血管截面」从 1.0 倍调到 0.6 倍，观察内壁颜色。再把管径复原，单独推高「运动刺激」，比较心率和流速读数。两次操作都能改变热力图，但触发变化的参数不同。这是《血管探险》想让学习者亲手验证的一件事。

[工程与构建指南](VesselExplorer/README.md) · [任务流程](VesselExplorer/Documentation/任务与操作流程.md) · [PICO 模拟器操作](VesselExplorer/Documentation/PICO模拟器操作.md) · [手柄键位](VesselExplorer/Documentation/手柄操作键位.md) · [真机验收](VesselExplorer/Documentation/部署与真机验收清单.md) · [素材登记](VesselExplorer/Documentation/AssetCredits.md)

## 从哪里开始

1. 用 Unity Hub 打开仓库里的 **`VesselExplorer/`**。首次打开前，按[工程说明](VesselExplorer/README.md)检查 PICO SDK 本地路径。项目包含三个已生成的场景，可以直接运行。
2. 打开 `Assets/_Project/Scenes/Bootstrap.unity` 并按 Play。按任意键进入 MedicalLab，指向「进入血管世界」入口，按握把键。只检查血管场景时可直接打开 `VesselMicroWorld.unity`。
3. 在头显中用**扳机**操作面板，用**握把**选择场景中的实体。编辑器使用 XR Interaction Simulator，切至手柄模式后对应 `T` 和 `G`。先点击 Game 视图获取输入焦点。

**已在 PICO 模拟器安装 APK？** 选择右手柄，开启手柄按键模式。瞄准右侧红圈，按一次 `U` 或 `O` 直接进入。也可以按住任一键把蓝方块拖向红圈，看到「松手进入」再松开。未命中时方块自动归位。详见[方块抓取与按键排查](VesselExplorer/Documentation/PICO模拟器操作.md)。

进入血管后，松开抓取，左手用 W/S/A/D，右手用 I/K/J/L 移动。也可用左手 Q 或右手 U 点击左下角「移动与面板」，分步移动、找回隐藏面板或复位。[手柄诊断和运行说明](VesselExplorer/README.md)

![PICO 模拟器中的 MedicalLab，左侧为指引面板，蓝色方块后方是进入血管的红色入口](VesselExplorer/Documentation/medical-lab.png)

## 微观世界的两个面板

![任务进度在左侧，微观世界在右侧，生理实验页显示三条滑杆和当前读数](VesselExplorer/Documentation/panels.svg)

*布局示意图。两块面板默认在前方 1.4 米，靠近视野中央。视点沿血管中心水平面移动。抓住顶部小球可移动面板，松手后留在放置位置。*

左侧的**任务进度**标出当前目标和已完成项。右侧的**血管微观世界**有三页，顶部始终保留「返回实验室」。

| 页面 | 可以做什么 |
| --- | --- |
| 生理实验（默认） | 调节血流速度、血管截面和运动刺激。每行右侧显示当前值，下方显示心率、自主神经和合成流速 |
| 场景控制 | 切换正常与病变状态、暂停或恢复血流、反转流向、运行吞噬演示、关闭知识面板 |
| 设置 | 调节音量、查看快捷键、一键复位或退出。复位会恢复入口视点、模拟手柄和面板位置，保留任务进度和音量 |

| 操作 | PICO 真机手柄 | Unity 编辑器 |
| --- | --- | --- |
| 点击按钮、调节滑杆 | 扳机点击，或按住扳机水平拖动 | `T`，按住可拖动 |
| 选择实体、抓取、使用传送踏板 | 握把键 | `G` |
| 显示或隐藏右侧微观世界面板 | A 或 X | `M` |
| 显示或隐藏左侧任务进度 | B 或 Y | `N` |
| 知识面板开关 | 按下摇杆 | `B` |
| 在 MedicalLab 开关操作指引 | 菜单键或主键 | `M` |

## 五个任务怎么完成

| 次序 | 动作 | 完成信号 |
| --- | --- | --- |
| 1 | 「场景控制」中点「正常 / 病变」，找内壁凸起的斑块 | 选中斑块 |
| 2 | 找黄色 LDL 样本，用握把键拿起观察 | 选中 LDL 样本 |
| 3 | 找多色 PCSK9 模型，抓住后可用摇杆缩放 | 选中 PCSK9 |
| 4 | 在「场景控制」运行 LDL 吞噬演示 | 泡沫细胞出现时，演示自动发出选中事件 |
| 5 | 切回「生理实验」，将运动刺激从低于 50% 调至 50% 或更高 | 任务完成并进入知识挑战 |

任务按顺序推进。提前试过运动滑杆也没关系，到第五项后将它拉回 50% 以下再推高即可。完成三道挑战后可查看学习报告和三维知识图谱。「重新探索」会清除学习进度并保留音量。

## 如何读懂实验

- **先做对照。** 正常状态下保持速度和截面为 1.00 倍，运动刺激为 0%。模型显示 60 bpm、流速 1.00 倍。把运动刺激调到 100% 后，模型显示 160 bpm、流速 1.80 倍。病变状态有独立的速度系数，最终流速会随之变化。
- **观察颜色。** 静息状态保留深红色内皮。局部应力升高时逐渐出现橙黄和亮红。滑杆变化后，热力图最多每秒重算四次。手柄悬停只增加局部明暗层次。
- **观察结构。** 两端由内皮网格封闭，挡墙覆盖步道。头显和移动原点都有前后限位。红细胞和 LDL 沿血管移动，斑块和 PCSK9 样本可单独观察。

所有读数均来自项目的教学模型。内容仍待医学审核，不能用于诊断、治疗决策或个人生理预测。项目分别描述 LDL 颗粒和 LDL-C 指标、PCSK9 分子和抑制剂，运动实验只改变模拟参数。

## 项目导览

| 想了解的功能 | 从这里读起 |
| --- | --- |
| 场景、面板、血管生成 | [场景构建器](VesselExplorer/Assets/_Project/Editor/VesselMicroWorldBuilder.cs) · [网格与材质](VesselExplorer/Assets/_Project/Editor/Phase2Assets.cs) |
| 生理参数如何驱动图像 | [实验控制器](VesselExplorer/Assets/_Project/Scripts/Medical/PhysioExperimentController.cs) · [模拟代码](VesselExplorer/Assets/_Project/Scripts/Simulation/) · [管壁着色器](VesselExplorer/Assets/_Project/Art/Shaders/VesselWss.shader) |
| 任务、导师与挑战 | [任务数据](VesselExplorer/Assets/_Project/Data/Quests/) · [流程与计分](VesselExplorer/Assets/_Project/Scripts/Gameplay/) |
| 资产复核与打包 | [资产检查](tools/verify_vessel.py) · [Android 构建入口](VesselExplorer/Assets/_Project/Editor/Phase6Runner.cs) · [演示视频流程](VesselExplorer/Documentation/演示视频录制流程.md) |

导师使用预置台词和合成语音。PCSK9 来自 [RCSB PDB 2P4E](https://www.rcsb.org/structure/2P4E)，当前模型包含 4,398 个原子、140,736 个三角面，按碳、氮、氧、硫分色。血管、细胞与斑块由项目生成。开场和实验室播放原创配乐《微流》。进入血管后，配乐淡出，血流与心跳声循环播放。导师讲解期间环境音自动调低。

仓库代码采用 [MIT 许可](LICENSE)。外部数据、SDK、字体和配音的来源及分发条件请分别核对[素材登记](VesselExplorer/Documentation/AssetCredits.md)。发布前还应复核中文字体和签名配置。当前版本的头显交互、可读性及帧率仍需按设备实测。
