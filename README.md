# 血管探险 · Vessel Explorer

> PICO VR 心血管病理机制沉浸式医学教育游戏 —— 缩小进入血管微观世界，亲手操作因果模型，理解动脉粥样硬化的形成机制。

**PICO Space Program 2026 参赛作品** · Unity 6000.3.30f1 LTS · URP · OpenXR · PICO Unity Integration SDK · XR Interaction Toolkit 3

---

## 这是什么

不背知识点，而是**进入病理环境**：以医学探索者身份进入血管内部，在 AI 导师（TTS 配音）引导下完成 5 个探索任务（找斑块 → 抓 LDL → 发现 PCSK9 机制 → 观察吞噬演示 → 运动生理实验），通过 3 道知识挑战，最终生成学习报告与 **3D 知识图谱**。

核心演示场景为 **Vessel Micro World（血管微观世界）**；体验链为 入口屏 → 医学实验室 → 血管世界，三场景均由构建器程序化生成。

## 核心亮点

### 1. 可操作的因果模拟（不是播放动画）
- **血流剪切应力热力图**：泊肃叶教学近似（τ ∝ V/[R·(1−0.6·狭窄)]），运行时逐顶点着色、斑块高斯衰减，随滑杆实时变化
- **三因子血流合成**：状态 JSON × 滑杆 × 运动增益共同驱动红细胞粒子与斑块紊流
- **神经—心血管模型**：运动刺激 → 交感/副交感 → 心率 → 血流，纯函数可解释，参数外置 JSON

### 2. 真实蛋白结构进 VR
PCSK9 采用 RCSB PDB 晶体结构 **2P4E**（public domain），4403 原子 → 14 万三角形网格，CPK 化学配色。

### 3. 数据驱动的教学闭环
任务链状态机 → 知识挑战 → 学习报告 → 3D 知识图谱（内环 8 实体 / 外环 8 概念 / 14 条因果边，掌握节点点亮脉冲）。任务、挑战、导师台词、生理模型参数、正常/病变状态**全部为 JSON 数据**——换一份数据即扩展一种疾病。

### 4. 空间交互与体验层
射线 + 传送 + 抓取缩放；六块空间面板可抓取拖动；A/X·B/Y·摇杆快捷开关面板；手柄震动反馈；环境音 + 合成音效 + 导师语音；URP 后期处理（Bloom / ACES / 轻晕影）；音量/退出设置与进度存档。

---

## Vessel Micro World 代码导览（必要代码地图）

> 本仓库只收录构建相关的源码与数据；核心演示为 `Assets/_Project/Scenes/VesselMicroWorld.unity`，场景与全部资产由编辑器构建器**程序化生成、幂等可重建**——手工场景编辑不存在，一切皆代码。

### ① 世界与状态（场景骨架）
| 脚本 / 资产 | 职责 |
|---|---|
| `Editor/VesselMicroWorldBuilder.cs` | **核心构建器**：生成整个血管世界（血管壁/内皮/血流/斑块/分子/面板/任务系统），全部接线 |
| `Editor/Phase2Assets.cs` | 程序化网格（双壳血管/双凹红细胞/噪声斑块）、材质、WSS Shader、后处理 Profile、音频目录 |
| `Medical/VesselEnvironment.cs` + `MedicalDataManifest.cs` | 世界运行时入口：JSON 数据库加载、正常/病变状态、关系高亮 |
| `Simulation/VesselStateController.cs` + `Data/Simulation/{normal,diseased}_state.json` | 状态切换唯一入口（斑块显隐/流速/密度） |

### ② 血流与生理模拟（技术差异化所在）
| 脚本 | 职责 |
|---|---|
| `Simulation/BloodFlowController.cs` | 三因子合成速度驱动红细胞/LDL 双粒子系统 + 紊流发射器 |
| `Simulation/ShearStressModel.cs` · `ShearStressVisualizer.cs` | 泊肃叶教学近似 → 运行时克隆内皮网格逐顶点热力图（自写 `Custom/VesselWss` Shader） |
| `Simulation/NeuroCardioModel.cs` + `Medical/PhysioExperimentController.cs` | 运动→自主神经→心率→血流可解释模型；三滑杆实验台接线 |
| `Medical/HeartbeatVisual.cs` | 心率驱动的视觉脉冲 |

### ③ 医学对象与交互
| 脚本 | 职责 |
|---|---|
| `Medical/MedicalObject.cs` | 可选中医学实体（EventBus 发布选中信号）|
| `Medical/InfoBubble.cs` | 知识面板：描述/关联概念/审核徽章（LDL≠LDL-C 等边界在数据层区分） |
| `Medical/GrabScaler.cs` · `MacroPhageDemo.cs` | 抓取摇杆缩放（PCSK9 真实结构）；LDL→巨噬细胞→泡沫细胞吞噬演示 |
| `Medical/ScenePortal.cs` · `VesselContainment.cs` | 场景门户；管内逐帧位置钳制（防坠出） |

### ④ 教学闭环（任务 → 挑战 → 报告 → 图谱）
| 脚本 | 职责 |
|---|---|
| `Gameplay/QuestManager.cs` + `Data/Quests/quest_chain.json` | 线性任务链状态机（信号驱动：实体选中 / 运动完成） |
| `Gameplay/ChallengeManager.cs` · `ChallengePanelUI.cs` | 三题知识挑战（含解析文案） |
| `Gameplay/ScoreManager.cs` · `ReportPanelUI.cs` | 得分/掌握节点统计；学习报告 |
| `Gameplay/KnowledgeGraphView.cs` | **报告期 3D 知识图谱**：`Data/Medical/relationships.json` 因果边，掌握节点点亮脉冲 |
| `Gameplay/TutorController.cs` | AI 导师状态机（`tutor_lines.json` + TTS 配音，打断式播报） |
| `Core/SaveStore.cs` | 进度持久化与恢复 |

### ⑤ 空间交互与体验层
| 脚本 | 职责 |
|---|---|
| `Medical/FaceCamera.cs` · `PanelHandle.cs` | 面板朝向（跟随/固定两种 billboard）与抓取拖动 |
| `Core/SfxPlayer.cs` · `HapticsFeedback.cs` · `AudioCatalog.cs` | EventBus 驱动音效、手柄震动、音频目录 |
| `Core/SettingsController.cs` · `Gameplay/PanelHotkeys.cs` | 音量/退出设置；手柄面板热键 |
| `Core/SimulatorDeviceGuard.cs` | 真机构建自动隔离编辑器模拟器 |

### ⑥ 数据与构建管线
```
Data/Medical/    entities.json (8实体) · concepts.json (11概念) · relationships.json (14因果边)
Data/Quests/     quest_chain.json · challenge.json · tutor_lines.json
Data/Simulation/ normal/diseased_state.json · physio_model.json
Editor/          Phase2Runner.RunAll —— 一条 batch 命令从零重建全部资产与三场景
tools/           audio_gen.py (SFX/环境音合成) · tutor_tts.py (导师配音) · pdb_to_obj.py (PDB→OBJ)
```

> 体验链另两个场景（`Bootstrap.unity` 入口屏、`MedicalLab.unity` 实验室）由 `Editor/SceneBuilder.cs` 同套机制生成，是 APK 构建列表与场景流转（`Core/SceneFlowController.cs`）的组成部分。

---

## 快速开始

```bash
# Unity Hub 打开 VesselExplorer/（Unity 6000.3.30f1 LTS + Android Build Support）
# 编辑器：直接 Play，键鼠模拟器操作（Tab 切手柄模式）
# 真机 APK：Unity 菜单 Vessel Explorer → Phase 6 · Build Android APK（IL2CPP / ARM64）
```

- 无头全量重建：`Unity -batchmode -quit -projectPath VesselExplorer -executeMethod VesselExplorer.EditorTools.Phase2Runner.RunAll`
- 测试：EditMode 29 + PlayMode 3 全部通过（NUnit，含任务链/挑战计分/医学数据断言）

## 医学边界声明

本项目定位为**医学教育与教学模拟**，不构成医疗软件：

- 所有生理模型为教学近似（界面已标注「教学演示参数，非真实生理预测」）
- 知识条目带 `reviewStatus` 审核徽章（当前均为 draft，待医学专家审核）
- 严格区分概念：LDL 颗粒 ≠ LDL-C 化验指标；PCSK9 分子 ≠ PCSK9 抑制剂药物
- 不呈现「运动可直接清除斑块」等错误因果

## 素材来源与许可

| 素材 | 来源 | 许可 |
|---|---|---|
| PCSK9 蛋白结构 | [RCSB PDB 2P4E](https://www.rcsb.org/structure/2P4E) | Public Domain |
| 血管/内皮/红细胞/LDL/斑块/巨噬细胞网格 | 程序化自制（`Editor/Phase2Assets.cs`） | 本仓库 |
| 音效与环境音 | `tools/audio_gen.py` 合成 | 本仓库 |
| 导师配音 | edge-tts 合成（zh-CN-XiaoxiaoNeural） | 合成语音 |
| 中文字体 | 系统字体导入（Arial Unicode） | ⚠️ 商用分发前需替换为 OFL 字体（如 Noto Sans SC） |

完整登记见 `VesselExplorer/Documentation/AssetCredits.md`。

## 已知限制

- 真机验收进行中（编辑器模拟器全流程已实测可走通）
- 后续路线：LLM 导师接入、多疾病扩展（换 JSON 即扩）、实体教具联动（见 demo.md §十）

## License

MIT — 见 [LICENSE](LICENSE)
