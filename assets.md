# **Phase 2：血管微观世界——场景素材获取与资源选型**

**建议采用“开源医学模型 + 自制低模结构 + 程序化动态效果”的混合方案，不建议直接寻找一套完整的血管场景。**

原因是 Phase 2 的目标不只是搭建一个好看的血管内部场景，还要为 Phase 3 的 LDL-C、PCSK9、巨噬细胞交互预留结构。素材必须具备可拆分、可替换、可挂载交互组件的特点。

建议把场景素材分成四类：

1. **解剖结构资产**：血管壁、内皮层、血管腔、斑块。
2. **生物对象资产**：红细胞、LDL 颗粒，后续扩展巨噬细胞、PCSK9。
3. **动态表现资产**：血流粒子、流线、血流方向、局部紊流。
4. **教学状态资产**：正常血管与病变血管两套状态，以及可视化差异。

下面按资源来源、具体资产、Unity 落地方式和版权风险展开。

## **1. 素材来源：优先级与具体推荐**

### **1.1 医学模型与解剖结构**

[3D model Adjustable centerline blood vessels - artery vein and capillary VR / AR / low-poly | CGTrader](https://images.openai.com/static-rsc-4/nQsSc6KT4AF60g6Eh5V15Hh2k-x8lqbuKJ92DWYkjX1e73joKm19fDU5L0x_LH7aZQNx6nbnLieb-aUAMgDyOY-N4FlFBlu4f6yoxsUtlhh_vCJeR_FA22ctrHZTT2wWbU8daNLZ6_TsDlu7IJxJOUNw4sg3IyRJXHbhr--ZwDE?purpose=inline)

[**NIH 3D**](https://3d.nih.gov/?utm_source=chatgpt.com)&#x20;

优先推荐



医学模型公共资源库

- 覆盖细胞、蛋白质、DNA、解剖结构等生物医学模型。

- 支持 GLB、STL 等模型格式及相关数据转换工作流。

- 可搜索 `blood vessel`、`artery`、`red blood cell`、`macrophage`、`protein`。

- 适合做医学模型参考和后续分子模型素材来源。

  [image](https://www.google.com/s2/favicons?domain=https://3d.nih.gov\&sz=32)

  3d.nih.gov+1

- 注意：每个模型单独核对授权，不要把平台免费等同于所有模型都能商用。

[Effect of guidewire insertion in fractional flow reserve procedure for real geometry using computational fluid dynamics | BioMedical Engineering OnLine | Springer Nature Link](https://images.openai.com/static-rsc-4/o9cr3ms2YHxI_kI4xr0ItgllZPylGWhpdBnzOp8qRBb51FcC0WmdAPBwk0CBY0mgfkzugHb-XxI6uFswzQxPwf08odwJwU5S5MdmkMB4xvGlxpUcTZrKvVXxbQRfQRO5zHfPovg1mfII16MYG1FueRQcDJ9222eYAD8ip83Qih4?purpose=inline)

[**NIH 3D：Phantom Coronary Artery Models**](https://3d.nih.gov/entries/3dpx-012589?utm_source=chatgpt.com)

冠状动脉解剖模型

- 来源于患者心脏 CT 的人工分割数据。
- 提供完整动脉网络的实心和中空模型。
- 更适合参考血管形状、分支、管壁结构，而不是直接作为低模游戏资产。

  [image](https://www.google.com/s2/favicons?domain=https://3d.nih.gov\&sz=32)

  3d.nih.gov



[Atherosclerosis 3d Model](https://images.openai.com/static-rsc-4/XGf7mLQS99MUcBnUdfZ_wXJd-Bp2RHg3GLQLjjZEWKXgom6vRHRgV1jZyQtATiqKHRm2K7QMbS9DFlCldZcCUXFTjNSZ991t8eDwMaazCR3Y5uQyNfHAgs_s0fAObVUn_s4jCPyWmsd76-qOMpc9Xe8MRqVLQ-uJv2F_2iGeTZk?purpose=inline)

[**Sketchfab：Artery Atherosclerosis Plaque and Consequences**](https://sketchfab.com/3d-models/artery-atherosclerosis-plaque-and-consequences-ad5f470106d44cb59ec95983922a36de?utm_source=chatgpt.com)

动脉粥样硬化模型

- 包含动脉横截面、斑块形成及病变结果的展示模型。
- 可作为正常/病变对比的医学视觉参考。
- 页面标记 NoAI；不要把它用于 AI 训练。下载、修改、商用授权需进一步核实。

  [image](https://www.google.com/s2/favicons?domain=https://sketchfab.com\&sz=32)

  Sketchfab



[3D Artery Low Poly Model - TurboSquid 2071725](https://images.openai.com/static-rsc-4/-AqVDA7oqP93ksPpTT9GWeuuCAal9d3zPSBdFa4DZUq7_bjeC-vaBKKIp7KFf8Z3gruN2vBv2liWMR510Jo-SWo5OOzs25oaHyH_bQSWN_C56qarRHJf7GmUCWudG3_z8yK1T4Kt8BzrBLhWH2OyLMm_qKlSLeKDH_p6qBGo6tE?purpose=inline)

[**3DExport：Artery with Blood Cells Low Poly**](https://3dexport.com/3d-model-3d-artery-w-blood-cells-low-poly-184958?utm_source=chatgpt.com)

低模血管与红细胞参考

- 页面描述包含 artery 和 red blood cell 两个独立模型。
- 血管约 856 polygons，红细胞约 192 polygons。
- 与当前 Demo 的低模目标比较接近，但这是商品素材，需购买并确认授权。

  [image](https://www.google.com/s2/favicons?domain=https://3dexport.com\&sz=32)

  3DExport



### **1.2 GitHub 与程序化模型参考**

| 资源                                                                                                                        | 用途              | 建议                                    |
| ------------------------------------------------------------------------------------------------------------------------- | --------------- | ------------------------------------- |
| [3DArchitectureStudio](https://github.com/QI-flowy/3DArchitectureStudio?utm_source=chatgpt.com)                           | 红细胞、白细胞等细胞模型展示  | 参考红细胞程序化建模思路                          |
| [Unity VisualEffectGraph-Samples](https://github.com/Unity-Technologies/VisualEffectGraph-Samples?utm_source=chatgpt.com) | GPU 粒子、流线、粒子效果  | 参考 VFX Graph 工作流，但不能直接假设所有效果可运行于 PICO |
| [PICO Unity Project Templates](https://github.com/Pico-Developer/PICO-Unity-Project-Templates?utm_source=chatgpt.com)     | PICO Unity 工程模板 | 检查 XR、URP、Android 配置与当前工程兼容性          |

其中 `3DArchitectureStudio` 值得重点看：它同时提供外部 GLB 模型和程序化细胞模型的思路，红细胞可以用程序化几何生成，不一定需要外部素材。

[image](https://www.google.com/s2/favicons?domain=https://github.com\&sz=32)

GitHub+2



### **1.3 分子模型资源**

Phase 2 不需要把 LDL、PCSK9 等分子都做出来，但现在应该建立模型获取和导入规范。

推荐两个入口：

- [RCSB PDB](https://www.rcsb.org/?utm_source=chatgpt.com)：蛋白质和生物大分子结构数据库。后续可检索 PCSK9、LDL 相关蛋白结构。
- [NIH 3D Workflows](https://3d.nih.gov/workflows?utm_source=chatgpt.com)：支持 PDB、SDF 等分子数据转换为 3D Mesh。

  [image](https://www.google.com/s2/favicons?domain=https://3d.nih.gov\&sz=32)

  3d.nih.gov+1



注意一个概念问题：**LDL 不是一个单独的蛋白质分子，而是包含脂质和载脂蛋白的脂蛋白颗粒。** Phase 3 如果要展示 LDL-C，应区分 LDL 颗粒、胆固醇载荷和 ApoB 等结构，不要直接把一个球形模型标注为完整的 LDL-C 分子。

## **2. 当前场景各类素材应该怎样制作**

我建议不要把所有对象都交给外部模型下载。按照后续交互扩展的要求，分成三种制作方式。

[Procedural blood vessel](https://images.openai.com/static-rsc-4/8-uuk7xd8Fy4EsgkECs5H4BD29wHxcujhZp1mpDs9J6tJ-eTGzcghjg6SbH9r8rcn0vjtyFFh-Nq1fnA610eGwqkuFiouklFmjRIJGV3HsAjqPBQSzv7iUMmFk_1klS24xLv3Tyqj7cTpVt_okP1eU_lbufPViF9DhEVToBVVQE?purpose=inline)

**A. 血管与内皮：自制程序化模型**

- 血管主体：圆柱或曲线路径生成 Mesh。
- 内皮层：独立的内壁 Mesh，使用重复排列的扁平细胞片表现。
- 血管壁：分层材质，外壁、平滑肌层、内皮层。
- 支持后续局部变形、斑块凸起和状态切换。

  推荐自制

[Fun Facts of Importance on Red Blood Cells for Kids](https://images.openai.com/static-rsc-4/O7_VcV-IkPCa0YnF4-JaI2lAtuMzzb7SLd2sAohzuD27Sd_VPkvoCJWiK2YPI5CKxnWWjKh263V-3DfdFdICxQt2YztOIaLCXmMHx32S8OzkfEt23X_5yosPvR4md9_9qspZ9XJz2V3iKtpwXzKQlEq4cThO2xvHzSYGJ1epbGQ?purpose=inline)

**B. 红细胞：程序化低模**

- 使用凹双面圆盘形状，而不是普通球体。
- Blender 制作一个基础 Mesh，或 Unity Mesh API 程序生成。
- 多个实例通过旋转、缩放、颜色变化形成群体。
- 通过流场方向控制运动。

  推荐自制

[Oxidized LDLs as Signaling Molecules](https://images.openai.com/static-rsc-4/IVn1P3XLpfZlH6kkmhufWzHyNDu1BtZOTo8hFX0mpobTTlGck6w-0UfgMN7_15Z-rgGcvZnRzJZVc9ddL7wpdzwRo4AutIiUiVS0Lkdav26AHXxJef7_dIxQDMPvHmHjPhuWXQuI4XRJPkWr6SFKQ8vW-oR5Z6Hiw8NE6AoFik8?purpose=inline)

**C. LDL：自制教学模型**

- 核心使用球体或椭球体。
- 外层表现磷脂、胆固醇及载脂蛋白结构。
- 用颜色和标签区分内部载荷、外部结构。
- 第一版只需要可识别的简化颗粒。

  推荐自制

[Artery Atherosclerosis plaque and consequences 3D Model in Anatomy 525425 | 3DExport](https://images.openai.com/static-rsc-4/wgSouXo4Lvx7-1BH_XC8FhQOaLqpquQJrW8JqrRFUqmxhxTBYc0V4Yy4QoCGLTfn2Vfuy4so8bz2ExcLqBPvU8YhilZMT5EYZVB2moyUMNRWf2n8xj1zKGXUIwZYGrlSZvD5bR1DsaaZ1N1hKZMKiGLgkdXL-4UlC9C1mL_XM7Q?purpose=inline)

**D. 斑块：程序化几何 + 材质**

- 使用不规则椭球或沿血管内壁生成凸起。
- 脂质核心、纤维帽、钙化区域分层。
- 通过参数控制斑块大小、突出高度和位置。
- 正常模式隐藏斑块，病变模式显示斑块。

  推荐自制

**核心原则：血管、内皮、斑块必须独立建模；红细胞和 LDL 必须是独立 Prefab。** 否则 Phase 3 做 LDL 穿越内皮、巨噬细胞吞噬等行为时，很容易需要推翻场景结构。

## **3. 血流效果：GPU 粒子方案需要先做设备验证**

这是 Phase 2 技术风险最高的部分。

需要区分三个概念：

| 技术                             | 实际作用             | 是否是真正 GPU 模拟       |
| ------------------------------ | ---------------- | ------------------ |
| Unity Particle System          | 通用粒子系统           | 默认不是 GPU 粒子模拟      |
| Particle System GPU Instancing | GPU 批量绘制 Mesh 粒子 | 主要优化渲染，不代表模拟也在 GPU |
| VFX Graph                      | GPU 计算和渲染粒子      | 是，但依赖计算着色器和平台支持    |

Unity 文档明确指出 Particle System 的 GPU Instancing 需要 Mesh Renderer、兼容 Shader 和平台支持；这不意味着粒子位置计算全部转移到 GPU。

[image](https://www.google.com/s2/favicons?domain=https://docs.unity.cn\&sz=32)

Manual: Particle System GPU Instancing



### **3.1 推荐实现顺序**

**第一阶段：低成本验证**

必须完成

- 使用 Particle System 生成血流粒子。
- 使用红色半透明小粒子或红细胞 Mesh。
- 通过速度、方向和生命周期形成流动效果。
- 血管弯曲时，粒子跟随路径。

  **第二阶段：GPU Instancing**
- 将红细胞作为 Mesh 粒子。
- 启用 GPU Instancing。
- 测试 100、300、500、1000 个实例的性能。
- 记录 GPU、CPU、Draw Calls、Frame Time。

  **第三阶段：Compute Shader / VFX Graph**
- 设备支持时再使用。
- GPU 维护粒子位置、速度和生命周期。
- 通过流场控制粒子运动。
- 保留普通 Particle System 降级路径。

**PICO 特别注意：不要直接把桌面端 VFX Graph 效果搬到头显。** Unity VFX Graph 依赖 Compute Shader 和 SSBO，URP 下只支持部分平台，也不支持 OpenGL ES。Android 设备是否能运行，必须根据实际图形 API 和 GPU 能力验证。

[image](https://www.google.com/s2/favicons?domain=https://docs.unity.cn\&sz=32)

17.6.0+1



可以先在启动时采集：

```
Debug.Log($"Graphics API: {SystemInfo.graphicsDeviceType}");
Debug.Log($"GPU: {SystemInfo.graphicsDeviceName}");
Debug.Log($"Compute: {SystemInfo.supportsComputeShaders}");
Debug.Log($"Shader Level: {SystemInfo.graphicsShaderLevel}");
Debug.Log($"Max Compute Buffer: {SystemInfo.maxComputeBufferInputsVertex}");
```

我的建议是：**Phase 2 先保证普通粒子方案完整运行，再将 GPU Compute 作为可替换的性能实现。** Demo 的关键是血流视觉效果和病变状态反馈，不是必须证明使用了某种 GPU 技术。

## **4. 正常/病变场景的结构设计**

建议只做一个场景，使用一个 `VesselEnvironment` 管理两种状态，不要复制两套 Scene。

[Protein switch in blood vessels exacerbates damage in vascular diseases](https://images.openai.com/static-rsc-4/TdZTIVQYV5xeT51I8KFKi1tB0TmZSGOGvL93ZwcjyvMy3LhB8dj0rnoLWunQ17GHck-KHSSzjiclULTvBa-Z1Qt02cEoAtte5oPR6hZMjR3WcdxEbnkn_1YsOCqJDU4pH-7oOr-JQygyUFMJZpzGn80jPPcdocYjt34z_sO7Yb4?purpose=inline)

**Normal**

- 内壁平滑
- 管腔完整
- 血流均匀
- 无明显斑块

[atherosclerosis with plaque in vessel](https://images.openai.com/static-rsc-4/iDOKhlmXg5nBUrfD2uwTxqEPU6CX93lQjCWr0vlXq1OqEU-0spiQ2RwVSz-7uhRbcGcZwxniZeCCS0UZHpZ6ZNGYEzlMlYM8qLNP3x5n2jBqk-l27b1a7fcdQ2qB44plNKzX176h7TgYdczQaTPsRtEmWq7KRuAEVtMRU2l24cRyP7Vykn70unT_aHPv2i0y?purpose=inline)

**Diseased**

- 内壁出现斑块
- 管腔变窄
- 血流通道改变
- 局部流动视觉表现发生变化

建议用状态参数驱动：

```
[System.Serializable]
public class VesselState
{
    public float stenosisRatio;
    public float plaqueSize;
    public float plaqueHeight;
    public float bloodFlowSpeed;
    public float particleDensity;
    public bool showPlaque;
}
```

这里的 `bloodFlowSpeed`、`particleDensity` 是 Demo 的视觉控制参数，不是经过验证的真实血流动力学计算结果。不要把粒子效果误当成 CFD 仿真。

**状态切换建议：**

- Normal → Diseased：斑块逐渐生长，管腔逐渐缩小，流动效果同步改变。
- Diseased → Normal：反向切换到正常展示。
- 斑块模型始终存在于独立对象层，通过参数控制显示与形态。
- 红细胞始终使用同一个粒子系统，通过状态参数调整表现。

这样 Phase 3 可以直接把斑块对象与 LDL、巨噬细胞事件连接起来。

## **5. Data 驱动结构：现在就应该建立**

你提到知识数据将进入 `Data/`，建议把医学知识、场景参数、视觉表现、交互行为分离。不要把所有数据都塞进一个 JSON。

建议目录：

```
Assets/_Project/
├── Art/
│   ├── Models/
│   │   ├── Vessel/
│   │   ├── Cells/
│   │   ├── Molecules/
│   │   └── Plaque/
│   ├── Materials/
│   └── Textures/
│
├── Prefabs/
│   ├── Vessel/
│   ├── BloodCells/
│   ├── Molecules/
│   └── Plaque/
│
├── Data/
│   ├── Medical/
│   │   ├── concepts.json
│   │   ├── entities.json
│   │   └── relationships.json
│   ├── Scenes/
│   │   └── vessel_micro_world.json
│   ├── Simulation/
│   │   ├── normal_state.json
│   │   └── diseased_state.json
│   └── Interactions/
│       └── vessel_events.json
│
├── Scripts/
│   ├── Medical/
│   ├── Simulation/
│   ├── Gameplay/
│   └── Data/
└── Scenes/
    └── VesselMicroWorld.unity
```

### **5.1 医学实体数据示例**

```
{
  "id": "LDL_PARTICLE",
  "name": "低密度脂蛋白颗粒",
  "category": "lipoprotein",
  "visual": {
    "prefab": "LDLParticle",
    "scale": 0.25,
    "color": "#E8B84A"
  },
  "knowledge": {
    "description": "负责运输胆固醇的脂蛋白颗粒",
    "relatedConcepts": [
      "LDL_C",
      "APOB",
      "ATHEROSCLEROSIS"
    ]
  },
  "interactions": [
    "MOVE",
    "SELECT",
    "INSPECT"
  ]
}
```

### **5.2 场景状态数据示例**

```
{
  "sceneId": "VESSEL_MICRO_WORLD",
  "states": [
    {
      "id": "NORMAL",
      "vessel": {
        "stenosisRatio": 0,
        "plaqueVisible": false
      },
      "bloodFlow": {
        "speed": 1.0,
        "density": 0.8
      }
    },
    {
      "id": "DISEASED",
      "vessel": {
        "stenosisRatio": 0.4,
        "plaqueVisible": true
      },
      "bloodFlow": {
        "speed": 0.8,
        "density": 0.8
      }
    }
  ]
}
```

这两个状态中的数值只是演示参数。后续需要医学审核，不能作为真实病理参数或患者预测结果。

### **5.3 预留 Phase 3 的知识关系**

建议现在就将实体关系定义成图结构，而不是只存一组描述文本：

```
LDL
 ├── CONTAINS → Cholesterol
 ├── HAS_COMPONENT → ApoB
 ├── INTERACTS_WITH → ArterialEndothelium
 └── ASSOCIATED_WITH → Atherosclerosis

PCSK9
 └── REGULATES → LDL_Receptor

Macrophage
 ├── UPTAKES → Modified_LDL
 └── CONTRIBUTES_TO → Foam_Cell
```

后续的交互系统可以直接根据关系创建任务。例如：玩家选中 LDL → 观察内皮 → 触发 LDL 穿越内皮事件 → 展示巨噬细胞参与的病理过程。

## **6. Phase 2 素材获取与制作任务清单**

我建议按以下优先级执行，不需要在素材搜索上投入过多时间。

| 优先级 | 素材    | 来源/制作方式               | 交付标准          |
| --- | ----- | --------------------- | ------------- |
| P0  | 血管主体  | Blender 自制            | 可弯曲、可拆分       |
| P0  | 内皮层   | 程序化 Mesh              | 独立对象、可选择      |
| P0  | 红细胞   | 程序化 Mesh              | 可实例化、可运动      |
| P0  | 斑块    | Blender / 程序化 Mesh    | 独立 Prefab、可变形 |
| P0  | 血流粒子  | Unity Particle System | 正常/病变可切换      |
| P1  | LDL   | 自制简化模型                | 独立 Prefab、可抓取 |
| P1  | 血管材质  | Shader Graph          | 正常/病变颜色变化     |
| P1  | 血流流线  | Shader / 粒子           | 有方向性、可调速度     |
| P2  | PCSK9 | PDB / NIH 3D          | Phase 3 使用    |
| P2  | 巨噬细胞  | NIH 3D / 自制           | Phase 3 使用    |

**不要在 Phase 2 就开始精细制作 PCSK9 和巨噬细胞。** 当前最重要的是血管场景的结构正确、状态可切换、红细胞可运动、数据可驱动。

## **7. 交给 ZCode 的具体开发任务**

下面这段可以直接作为 ZCode 的 Phase 2 任务说明。

# Phase 2 — Vessel Micro World：素材接入与场景实现任务

## 一、开发目标

在现有 Unity + PICO 工程中完成血管微观世界场景（demo.md 场景 1）。

场景应支持：

1. 血管、内皮层、红细胞、LDL、动脉粥样硬化斑块的独立展示。
2. 红细胞沿血管内部持续运动，形成可观察的血流效果。
3. 正常血管与病变血管两种状态切换。
4. 医学实体和场景参数从 Assets/\_Project/Data/ 加载。
5. 为 Phase 3 的 LDL-C、PCSK9、巨噬细胞交互预留统一实体与交互接口。

## 二、素材策略

优先采用程序化低模与可自由修改的模型，不要直接依赖单个外部完整场景。

- Vessel：独立血管 Mesh，具有内腔和内壁。
- Endothelium：独立内皮层，可单独显示和选择。
- RedBloodCell：低模凹双面圆盘 Mesh，可实例化。
- LDLParticle：简化脂蛋白颗粒 Mesh，独立 Prefab。
- Plaque：独立斑块 Mesh，支持尺寸和位置参数。
- BloodFlow：可替换的粒子系统实现。

外部模型允许作为参考或素材，但必须记录来源、许可证、修改情况。没有明确授权的模型不得纳入最终可分发构建。

## 三、场景实现

创建 VesselMicroWorld 场景，包含：

- VesselEnvironment
- VesselWall
- Endothelium
- BloodFlowController
- RedBloodCellController
- PlaqueController
- LDLController
- VesselStateController
- SceneInteractionController

所有对象独立组织，不要把血管、斑块和细胞合并为一个 Mesh。

## 四、正常/病变状态

实现 VesselState 数据结构，至少包含：

- stenosisRatio
- plaqueSize
- plaqueHeight
- bloodFlowSpeed
- particleDensity
- showPlaque

实现 SetNormalState() 和 SetDiseasedState()。

状态切换需要同步控制：

- 斑块显示与形态
- 管腔可见空间
- 血流粒子速度
- 视觉流动密度

第一版只做视觉演示参数，不实现真实 CFD。

## 五、粒子系统

先实现 Particle System 版本，确保 PICO Android 真机可运行。

完成后再评估：

- Mesh Particle + GPU Instancing
- Compute Shader
- VFX Graph

不能因为编辑器运行正常就认为 PICO 设备支持。需要真机验证图形 API、Compute Shader 支持情况、帧率和内存。

## 六、Data 驱动

创建：

- Data/Medical/entities.json
- Data/Medical/concepts.json
- Data/Medical/relationships.json
- Data/Scenes/vessel_micro_world.json
- Data/Simulation/normal_state.json
- Data/Simulation/diseased_state.json

建立统一实体数据模型，实体至少包含：\
id、name、category、visual、knowledge、interactions。

模型 Prefab 与医学知识数据通过 ID 关联，不要在脚本中硬编码所有实体内容。

## 七、扩展要求

预留统一接口：

- IMedicalEntity
- IInspectable
- IInteractable
- IEntityDataProvider

Phase 3 可以通过新增实体和关系数据扩展 LDL、PCSK9、Macrophage，不应重写 VesselEnvironment。

## 八、验收标准

1. Unity Editor 可以正常打开和运行场景。
2. PICO Android 真机可以进入场景。
3. 能够观察血管内壁和血管腔。
4. 红细胞能够持续流动。
5. 能够在正常和病变状态之间切换。
6. 状态切换时斑块、管腔和血流视觉同步变化。
7. 医学实体数据从 Data/ 加载。
8. 外部模型均有素材来源和许可证记录。
9. 场景对象与脚本结构能够支持 Phase 3 扩展。
10. 提供真机性能测试记录和已知限制。

## 九、执行要求

先检查当前工程目录、Unity 版本、URP、PICO SDK 和现有 Phase 1 代码。

不要覆盖现有工程结构，不要重复创建已有功能。

按以下顺序执行：

1. 工程检查与素材目录建立。
2. 血管和内皮低模制作。
3. 红细胞和斑块制作。
4. 血流粒子实现。
5. 正常/病变状态控制。
6. Data 数据加载。
7. PICO 真机验证。

每完成一个阶段先运行和检查，再继续下一阶段。最终输出修改文件清单、资源来源、运行截图、性能数据和未完成事项。

## **8. 我建议你优先看的三个参考**

[21 beste kostenlose 3D-Druck Vorlagen Websites für 2026 - eufymake Deutschland](https://images.openai.com/static-rsc-4/Bmhrkq-uKzkgqhyJ9kdiiehpuqXQjTaARPMD2pJPs5qFnMmoNwAazhboCofZIMYfzXz1LcargUwis2rdlt-t1aH7IQ7LkDjPtYN4yoa8DwteCowXa0NU6rBN4yOXxrCdOpT3WpxzK-xDgPfKbTBk5MN6j2viWEJmy1s9lc-YqMg?purpose=inline)

**医学模型素材库：NIH 3D**

[打开 NIH 3D](https://3d.nih.gov/?utm_source=chatgpt.com)

解决医学结构参考和模型来源问题。

[The Visual Effect Graph window | Visual Effect Graph | 17.0.4](https://images.openai.com/static-rsc-4/OlPLSZwvRGMvgPEeQR9dW4VFolTrTVC7uaSuXwwm_jBC4Bsq5yP0VCzCcqWxi0689JjPi25ZVtgGf1VfwjYhlOVEU6um3ZJ1uUzhsn8NBFtF9ihi9-3O3vSdc4YjQCOIfvhyv494x1-sSvf_5ryAduKA6gAvU3ErI2QKaghN4aM?purpose=inline)

**GPU 粒子参考：Unity VFX Graph Samples**

[打开 GitHub](https://github.com/Unity-Technologies/VisualEffectGraph-Samples?utm_source=chatgpt.com)

解决粒子系统、流线、动态视觉效果问题。

[PICO VR 交互开发指南：使用 Unity 开发跨平台 VR 应用 | Unity 中文课堂](https://images.openai.com/static-rsc-4/WIPasP6SB3GjApksK71t-HRFK4ZBXlG0udrNAdWxm4sR2p9n1etMGvOyl3XaobCN9RxnKfI-UBbugt1mlxJTFXShA1u5-YaB9wQv4Jpi64556jwiYd2oUaUsazYJlGLhwe38vDNLXLldUU575odRKY25ARizDOwoMF_UJCEE4PE?purpose=inline)

**PICO 工程参考：官方 Unity Templates**

[打开 GitHub](https://github.com/Pico-Developer/PICO-Unity-Project-Templates?utm_source=chatgpt.com)

解决 Unity 工程、XR Provider 和 Android 构建兼容问题。

**最终建议：** Phase 2 不要把目标设为“找到一套现成的血管 3D 模型”，而是建立一套自己的可组合医学场景资产。血管、内皮、斑块和红细胞这四个核心对象由自己控制，外部资源主要用于医学形态参考。这样 Phase 3 的交互不是在旧场景上打补丁，而是在既有实体系统上增加行为。
