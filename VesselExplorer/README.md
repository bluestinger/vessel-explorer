# Vessel Explorer · 血管探险 (PICO VR 医学教育游戏 Demo)

面向 PICO VR 的心血管病理机制沉浸式医学教育 Demo。需求来源:参见上级目录 `../demo.md`(PICO 医学教育游戏 Demo — 产品需求与技术开发说明 V1.0)。

📖 **任务与操作流程文档**(测试/验收/演示用):[Documentation/任务与操作流程.md](Documentation/任务与操作流程.md) · **手柄操作键位**(完整查阅):[Documentation/手柄操作键位.md](Documentation/手柄操作键位.md) · **错误记录本**(缺陷史/开放项/防复发):[Documentation/错误记录本.md](Documentation/错误记录本.md) ·

🚀 **部署与真机验收清单**(PICO 出包/安装/逐项验收):[Documentation/部署与真机验收清单.md](Documentation/部署与真机验收清单.md)
🎬 **演示视频录制流程**(三路线+分镜+排练清单):[Documentation/演示视频录制流程.md](Documentation/演示视频录制流程.md) 外部素材来源与许可:[Documentation/AssetCredits.md](Documentation/AssetCredits.md)

## 当前进度

- ✅ **Phase 1 已交付并验证**(2026-12-09):VR 基础环境 —— 双场景、XRI 3 移动/传送/抓取、任务面板、Core 框架。
- ✅ **Phase 2 已交付并验证**(2026-12-09):血管微观世界 —— VesselMicroWorld 场景、程序化血管/内皮/红细胞/LDL/斑块、粒子血流、正常/病变切换、Data/ 数据驱动。
- ✅ **Phase 3 已交付并验证**(2026-12-09):医学交互系统 —— PCSK9 分子靶点(抓取+摇杆缩放)、巨噬细胞/泡沫细胞(吞噬演示)、知识面板升级(关联概念+审核状态+关闭)、关系高亮。
- ✅ **Phase 4 已交付并验证**(2026-12-09):物理与生理模拟 —— 剪切应力顶点色热力图(泊肃叶教学近似+自写 URP Shader)、三因子血流合成(状态×滑杆×运动)、神经—心血管教学模型(运动→交感/副交感→心率→流速,参数走 physio_model.json)、心跳视觉、实验区 UI(滑杆×3+读数+方向反转);测试全绿(**EditMode 22/22 + PlayMode 3/3**)。
- ⏳ Phase 5(游戏任务系统与 AI 导师:状态机导师、任务/挑战、学习报告)待确认后开工。

## 环境版本锁定(本机已验证)

| 组件 | 版本 | 状态 |
| --- | --- | --- |
| Unity Editor | 6000.3.30f1 (Unity 6.3 LTS, revision 2fdaaa454674) | 已安装,C# 9.0 |
| 渲染管线 | URP 17.3.0(编辑器 BuiltInPackages 内置) | 模板预配置 |
| XR | XR Plugin Management 4.6.1 + XRI 3.3.2 + Core Utils 2.6.0 | 编译/测试全绿 |
| PICO SDK | Integration SDK 3.4.0(`com.unity.xr.picoxr`,本地引用 `~/Desktop/workspace/pico-unity-integration-sdk`) | × Unity 6.3 兼容闭环 |
| Input System | 1.20.1(activeInputHandler = Input System) | 已验证 |
| TMP | ugui 2.0 内置 TMP;essentials 已导入 `Assets/TextMesh Pro/` | 已验证 |
| 构建目标 | Android / IL2CPP / ARM64 / Vulkan+GLES3 / Linear / Multiview / minSdk 29 | bootstrap 一键配置 |

> PICO SDK 为**本地目录引用**(manifest `file:`)。移动 `demo_qiqu` 或 SDK 目录需同步改 `Packages/manifest.json`。PICO 3.x 自带 OpenXR 基础,不引入独立 `com.unity.xr.openxr` 包。

## Editor 内运行验证(无头显)

1. Unity Hub 打开本目录 → 打开 `Assets/_Project/Scenes/MedicalLab.unity` → Play。
2. 场景内已放置 **XR Interaction Simulator**(XRI 3 官方模拟器):Play 后屏幕出现模拟器菜单,显示当前键位;`Tab` 切换 FPS/设备模式,`[` `]` 激活左/右手柄;要回到"人跟着走"的状态按一次 `Tab`(屏显示意图里头显高亮)。
3. 验证点 = Phase 1 验收:① 射线指向地面 → 扳机**传送**;② 抓取悬浮蓝方块并旋转(`XRGrabInteractable`);③ 按 `M` / 手柄 menu 键开关**任务面板**;④ Bootstrap 场景按任意键进入实验室。
4. 批量回归:`-runTests -testPlatform EditMode / PlayMode`(结果 XML 在 demo_qiqu 根目录)。

## 场景配置说明

| 场景 | 内容 |
| --- | --- |
| `Bootstrap.unity` | 入口大堂:主相机 + 屏幕指令 + `BootstrapLauncher`(任意键 → `SceneFlowController.EnterLab()`) |
| `MedicalLab.unity` | 实验室:传送地面 + 四墙 + **XRRig** + TaskPanel + InteractableCube + **ArteryEntrance**(发光胶囊门,射线选中 → 进入血管世界) |
| `VesselMicroWorld.unity` | 血管微观世界(60m 隧道):**VesselEnvironment** 根(`VesselEnvironment` + `VesselStateController`)、**VesselWall**(内外双层管壁,双面渲染)、**Endothelium**(独立内皮层,WSS 顶点色热力图,可选中考点)、**BloodFlow**(RBC/LDL 双粒子系统,三因子速度合成)、**Plaques**(独立斑块层 ×4)、**LdlSample**(可抓取 LDL)、**Pcsk9Sample**(PCSK9,抓取+摇杆缩放)、**Macrophage1/2** + **FoamCell1**(吞噬演示)、**HeartVisual**(按 HR 脉冲的心跳)、**ShearStress**(热力图更新器)、传送踏板 ×5、**ArteryPanel**(场景按钮 ×5 + 生理实验区:血流速度/血管截面/运动刺激滑杆 ×3、心率读数、血流方向反转)、**InfoBubble 知识面板**(关联概念+审核状态+关系高亮)、**PhysioExperiment** 实验控制器、返回实验室传送门 |

XRI 3 移动模型:Starter Rig 预制体**不含** locomotion;`LocomotionMediator`(自动带 `XRBodyTransformer`)+ `TeleportationProvider` 由构建器补挂;传送触发 = Ray Interactor 选中 `TeleportationArea`,无需手写输入接线。

## 目录结构(demo.md 5.3)

```
Assets/
├── Scenes/、Settings/            # URP 模板资产 + SampleScene(模板遗留)
├── TextMesh Pro/                 # TMP essentials(构建器离线导入)
├── Samples/XR Interaction Toolkit/3.3.2/   # Starter Assets + XR Interaction Simulator
└── _Project/
    ├── Editor/                   # ProjectBootstrap / Phase1Runner / SceneBuilder
    ├── Scenes/                   # Bootstrap / MedicalLab(构建器生成,可重建)
    ├── Scripts/Core/             # EventBus / GameManager / SceneFlowController /
    │                             # BootstrapLauncher / TaskPanelToggle
    ├── Tests/Editor/             # EditMode 测试(8)
    ├── Tests/PlayMode/           # PlayMode 测试(2)+ 全平台 asmdef
    ├── Prefabs/Medical/          # InteractableCube(抓取样例)
    ├── Art/Materials/            # Floor / Wall / InteractableCube (URP Lit)
    ├── Data/                     # Biomarkers / MolecularTargets / Pathology / Quests(Phase 3 起用)
    └── Scripts/{XR,Medical,Simulation,Gameplay,AI}   # 后续阶段
```

核心场景/材质/Prefab 均程序化重建(幂等),两种入口:
- **编辑器菜单**:`Vessel Explorer → Rebuild Scenes & Materials`(工程在编辑器里打开时用这个)
- **batch 模式**:`-executeMethod VesselExplorer.EditorTools.Phase1Runner.RunAll`(工程必须未被占用)

## 批量构建 / 测试

```bash
U=/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity
# 重建全部(幂等):项目设置 → TMP → 材质 → Prefab → 场景 → BuildSettings
"$U" -batchmode -quit -projectPath <本目录> -executeMethod VesselExplorer.EditorTools.Phase1Runner.RunAll -logFile build.log
# 测试
"$U" -batchmode -projectPath <本目录> -runTests -testPlatform EditMode -testResults edit.xml -logFile e.log
"$U" -batchmode -projectPath <本目录> -runTests -testPlatform PlayMode -testResults play.xml -logFile p.log
```

## 签名与 PICO 50-APK 限制

PICO 系统自 5.11.0 起,一个签名最多关联 50 个 APK;反复装 debug 包会耗尽**默认 debug 签名**的配额。工程已配置项目专属签名(构建时自动生效):

| 项 | 值 |
| --- | --- |
| Keystore | `Keystore/vessel-explorer-debug.keystore`(项目根目录) |
| Alias | `vesseldebug` |
| 密码 | `vessel-demo-2026`(⚠️ 仅 Demo 用;正式发布必须换独立受保护 keystore) |

**换签名后装不上?** 新签名 ≠ 旧签名,Android 拒绝覆盖安装——先卸载设备上的旧版再装:
- 头显里:设置 → 应用管理 → 卸载「Vessel Explorer」
- 或数据线连接后:`adb uninstall com.vesselxplorer.demo`

触发方式:编辑器菜单 `Vessel Explorer → Rebuild Scenes & Materials`(会应用签名配置),之后正常 Build & Run。

## Data/ 数据驱动结构(Phase 2 起)

```
Data/
├── Medical/     entities.json(实体:id/name/category/visual/knowledge/interactions,含审核状态)
│                concepts.json(概念:LDL_C/APOB/ATHEROSCLEROSIS…)  relationships.json(知识图谱边)
├── Scenes/      vessel_micro_world.json
└── Simulation/  normal_state.json / diseased_state.json(stenosis/plaqueSize/flowSpeed/density/showPlaque)
```
运行时经 `MedicalDataManifest`(TextAsset 引用)→ `MedicalEntityDatabase` 加载;**实体/概念/关系全部数据驱动,脚本零硬编码医学内容**。扩展接口已预留:`IMedicalEntity` / `IInspectable` / `IInteractable` / `IEntityDataProvider`(Phase 3 直接新增实体与关系,不改 VesselEnvironment)。

## 已知问题

1. `Assets/TextMesh Pro/Shaders/TMP_SDF-*HDRP/URP*.shadergraph` 导入报 10 项错误(include 无法解析)。classic TMP shader 来自 ugui 包本体,默认渲染路径不受影响;Phase 6 清理这些噪音文件。
2. PlayMode 测试程序集为**全平台** asmdef(XRI 测试发现要求);Phase 6 打包前需处理其 `UnityEditor.TestRunner` 引用(测试代码包 player 会失败)。
3. PICO SDK `Platform/Samples` 自带 CS0618 过时 API 警告(SDK 示例代码,非阻塞)。
4. batch 模式下 `AssetDatabase.ImportPackage` 静默无效——TMP essentials 由构建器以解包方式导入(已固化,勿删 `Assets/TextMesh Pro/`)。
5. 无头显阶段,手柄 menu 键路径(`TaskPanelToggle`)仅经代码审查,待模拟器/真机确认。
6. 医学内容边界(demo.md 8.2):教学模拟需标注假设;不诊断/不推荐治疗;不得表现"运动直接清除斑块"。**Data/ 中的状态数值与实体描述均为演示参数/教学简化,待医学专家审核(entities/concepts 中已标注 draft)**。
7. 血流为 Particle System + Mesh 粒子的 CPU 模拟(assets.md §3 第一阶段方案);VFX Graph/Compute 须真机验证能力后再评估(场景启动日志会输出 Graphics API/Compute 支持)。斑块生长、流动扰动均为视觉参数,非 CFD。
8. Phase 2 真机性能基线(RBC ~800 实例 / LDL ~120)尚未测,Phase 6 打包时记录。
9. **生理/剪切力模型全部为教学演示参数**(physio_model.json 标注),心率/τ 数值不构成真实生理预测;不得表现「运动直接清除斑块」(demo.md 8.2)。WSS 热力图为 0.25s 节流的顶点色更新,非逐帧 CFD。

## 开发阶段(demo.md 六)

- ✅ Phase 1:VR 基础环境(本 README 顶部)
- ⏳ Phase 2:血管微观世界 —— 血管模型、血流粒子、红细胞、斑块、正常/病变切换
- ⏳ Phase 3:医学交互系统 —— LDL-C / PCSK9 / 巨噬细胞对象、信息面板、知识关联(数据驱动,`Data/`)
- ⏳ Phase 4:物理与生理模拟 —— 血流速度参数、剪切力颜色映射、自主神经调节
- ⏳ Phase 5:任务系统与 AI 导师 —— 状态机导师、任务/挑战、学习报告
- ⏳ Phase 6:真机测试、性能优化、APK 打包(含已知问题 1/2 清理)
