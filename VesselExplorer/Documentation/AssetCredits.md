# Asset Credits · 外部素材来源与许可证记录

依据 assets.md 验收标准第 8 条:「外部模型均有素材来源和许可证记录」。
**规则:没有明确授权的模型不得纳入最终可分发构建;每个外部素材必须在本文件登记。**

## 已接入的外部素材

| 字段 | 内容 |
| --- | --- |
| 资产名 / 目标实体 | PCSK9 蛋白真实结构(空间填充模型)→ pcsk9 |
| 来源 URL | https://www.rcsb.org/structure/2P4E(文件:https://files.rcsb.org/download/2P4E.pdb) |
| 作者 | RCSB PDB 2P4E(X 射线晶体结构; deposited 2007-03-12) |
| 许可证 | [PDB 归档数据 CC0 1.0](https://www.rcsb.org/pages/policies) |
| NoAI 标记 | 无 |
| 下载日期 | 2026-12-09 |
| 修改情况 | 原子坐标 → 空间填充表示(CPK 半径/配色,细分八面体 32 tri/原子),4398 原子 / 140,736 tris;质心居中;缩放归一化 0.6m |
| 引入版本 | `tools/pdb_to_obj.py` 生成 OBJ，`tools/bake_pcsk9.py` 将其写为 `Art/Models/Imported/PCSK9/pcsk9_cpk.mesh`。按碳、氮、氧、硫拆成四个子网格。 |
| 替换目标 | `Prefabs/Molecules/PCSK9.prefab`（构建时检查四个子网格） |

## 迁移流程(NIH 3D / GitHub GLB → 工程内 Prefab)

1. 在 [NIH 3D Discover](https://3d.nih.gov/discover) 检索(如 `red blood cell`、`macrophage`),**License 过滤选 CC0 / CC-BY**;
2. 核对条目页的 **License 字段**(平台默认展示不等于条目授权)与 **NoAI 标记**;
3. 下载 **GLB**(NIH 3D 会自动为条目生成 glb),放入 `Assets/_Project/Art/Models/Imported/<entity>/`;
4. glTFast(已接入 `com.unity.cloud.gltfast 6.21.0`)自动把 GLB 导出为 Prefab;
5. 菜单 **Vessel Explorer → Medical → Replace Prefab Mesh(选 Prefab+Mesh)** 把导入模型网格替换到目标实体 Prefab(或手工换 MeshFilter.sharedMesh);
6. **在本文件登记**(下表模板);
7. 跑 batch 回归(网格面数检查:建议单模型 ≤ 5k tris,移动端标准)。

## 登记模板

| 字段 | 内容 |
| --- | --- |
| 资产名 / 目标实体 | 例:RBC 真实模型 → red_blood_cell |
| 来源 URL | |
| 作者 | |
| 许可证 | CC0 / CC-BY 4.0 / CC-BY-NC(NC 禁止商用需标注) |
| NoAI 标记 | 有/无 |
| 下载日期 | |
| 修改情况 | 例:仅换材质/缩放/未修改 |
| 引入版本 | git/构建版本 |

## 候选清单(待逐条核对 License 字段后登记)

| 候选 | 平台 | 用途 | 状态 |
| --- | --- | --- | --- |
| 红细胞通用模型 | NIH 3D Discover(过滤 CC0) | 替换 rbc_disc 低模 | ⏳ 待检索核对 |
| 巨噬细胞模型 | NIH 3D Discover(过滤 CC0) | 替换 Macrophage | ⏳ 待检索核对 |
| 动脉管形参考 | NIH 3D Phantom Coronary Artery(CT 分割) | 仅校准管壁起伏参数,**不进构建** | 📋 参考 |
| 动脉粥样硬化形态参考 | Sketchfab(NoAI) | 仅视觉参考,**不进构建** | 📋 参考 |
| 低模面数基准 | 3DExport artery 856 / RBC 192 polygons(付费) | 仅面数基准,**未购买** | 📋 参考 |

## 参考资料出处

- VFX Graph Samples(GitHub):流线/紊流效果思路 —— 已按 assets.md §3 要求以 Particle System(Trails 模块)低成本迁移,未引入 VFX Graph(真机 Compute 验证前不上)。


## 应用图标

项目作者提供了红细胞与青色箭头的正方形 WebP 原图。工程内的 `Assets/_Project/Art/VesselExplorer.png` 保留原图构图，等比缩放为 1024 × 1024。

## 血管微观世界的自制资产

- 红细胞网格由 `Phase2Assets.BuildBiconcaveDisc` 生成。16 分段版本共 98 个顶点、192 个三角形。
- 内皮纹理由 `EndotheliumTexture.Bake` 计算。表面明暗与剪切应力顶点色通过 `VesselWss.shader` 合成。
- 斑块为程序化教学剖面，模型脚本为 `tools/bake_plaque.py`。颜色、凸起和剖面大小用于讲解，未经临床标定。
- 血流与心跳声由原工程的 `tools/audio_gen.py --vessel-only` 合成，未引入第三方录音。场景循环播放 `Assets/_Project/Audio/Ambience/ambience_vessel.wav`，时长 12 秒，立体声。
