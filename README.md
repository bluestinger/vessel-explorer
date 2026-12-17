# 血管探险 · Vessel Explorer

> PICO VR 心血管病理机制沉浸式医学教育游戏 —— 缩小进入血管微观世界，亲手操作因果模型，理解动脉粥样硬化的形成机制。

**PICO Space Program 2026 参赛作品** · Unity 6000.3.30f1 LTS · URP · OpenXR · PICO Unity Integration SDK · XR Interaction Toolkit 3

---

## 这是什么

不背知识点，而是**进入病理环境**：以医学探索者身份进入人体血管内部，在 AI 导师引导下完成 5 个探索任务（找斑块 → 抓 LDL → 发现 PCSK9 机制 → 观察吞噬演示 → 运动生理实验），通过 3 道知识挑战，最终生成学习报告与 3D 知识图谱。

单次体验约 10–15 分钟 · 面向医学生 / 医学教育 / 患者科普

## 核心亮点

### 1. 可操作的因果模拟（不是播放动画）
- **血流剪切应力热力图**：泊肃叶教学近似模型（τ ∝ V/[R·(1−0.6·狭窄)]），运行时逐顶点着色，斑块区域高斯衰减，随滑杆参数实时变化
- **三因子血流合成**：状态参数 × 滑杆 × 运动增益共同驱动红细胞粒子系统与紊流发射器
- **神经—心血管模型**：运动刺激 → 交感/副交感 → 心率 → 血流，纯函数可解释模型，参数外置于 JSON

### 2. 真实蛋白结构进 VR
PCSK9 采用 RCSB PDB 晶体结构 **2P4E**（public domain），4403 原子 → 14 万三角形网格，CPK 化学配色渲染。

### 3. 完整教学闭环
任务链状态机 → 知识挑战 → 学习报告（完成率/正确率/已掌握节点）→ **报告期 3D 知识图谱**（内环实体 / 外环概念 / 14 条因果边，掌握节点点亮脉冲）。进度持久化，重进自动恢复。

### 4. 空间交互
射线 + 传送 + 抓取缩放；六块空间面板全部可抓取拖动（顶部发光把手）；A/X·B/Y·摇杆快捷开关面板；手柄震动反馈；环境音 + 合成音效 + TTS 导师配音；URP 后期处理（Bloom / ACES / 轻晕影）。

## 快速开始

```bash
# Unity Hub 打开 VesselExplorer/（Unity 6000.3.30f1 LTS + Android Build Support）
# 编辑器：直接 Play，键鼠模拟器操作（Tab 切手柄模式）
# 真机 APK：Unity 菜单 Vessel Explorer → Phase 6 · Build Android APK（IL2CPP / ARM64）
```

- 无头重建（可复现整包资产与场景）：`Unity -batchmode -quit -projectPath VesselExplorer -executeMethod VesselExplorer.EditorTools.Phase2Runner.RunAll`
- 测试：EditMode 29 + PlayMode 3 全部通过（NUnit，含任务链/挑战计分/医学数据断言）

## 工程结构

```
├── VesselExplorer/          # Unity 工程
│   └── Assets/_Project/
│       ├── Scenes/          # Bootstrap → MedicalLab → VesselMicroWorld
│       ├── Scripts/         # Core / Simulation / Gameplay / Medical / Data
│       ├── Editor/          # 程序化构建器（场景/资产全部代码生成, 幂等可重建）
│       ├── Data/            # 医学知识 JSON（实体/概念/关系/任务/挑战/导师台词/生理模型）
│       └── Art/             # 程序化网格/材质/Shader + 真实 PCSK9 结构
├── tools/                   # 音频合成(audio_gen.py) / TTS(tutor_tts.py) / PDB→OBJ(pdb_to_obj.py)
├── demo.md                  # 产品需求与技术开发说明 V1.0
└── assets.md                # 素材选型与授权尽调
```

场景与资产**全部由编辑器构建器程序化生成**——从零重建整个工程只需一条 batch 命令。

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
- 仿真器键鼠手感参数仅存在于编辑器（真机为手柄输入）
- 后续路线：LLM 导师接入、多疾病扩展（换 JSON 即扩）、实体教具联动（见 demo.md §十）

## License

MIT — 见 [LICENSE](LICENSE)
