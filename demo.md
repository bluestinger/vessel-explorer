建议将本次开发目标定义为一个面向 PICO VR 的心血管病理机制沉浸式医学教育游戏 Demo，而不是直接开发完整的 Bio-AGI 医疗平台。

核心思路是：借鉴「火星科学盒」将抽象科学知识转化为可操作教具的产品思路，把血管、斑块、生物标志物、分子靶点和神经—心血管生理机制转化为可观察、可交互、可探索的 3D 游戏体验。

下面整理成一份可以直接交给 ZCode，使用 Unity 辅助开发的产品需求与技术实施文档。
PICO 医学教育游戏 Demo — 产品需求与技术开发说明 V1.0
项目基本信息
Demo 开发阶段

血管探险 · Vessel Explorer
从微观分子到人体生理：探索心血管斑块形成与演变的机制






















13














开发平台

PICO VR

开发引擎

Unity

产品类型

医学教育 / 3D探索游戏

单次体验

5–8 分钟

核心用户

医学生 / 医学教育 / 患者科普

核心技术

3D交互 / 生理模拟 / 游戏化教学



一、项目背景与开发动机
1.1 行业背景
目前医学教育存在几个问题：
1. 知识抽象：生物标志物、分子靶点、细胞机制、血流动力学之间存在复杂关联，传统文字和二维图片难以建立直观认知。
2. 知识割裂：学生通常分别学习生物化学、生理学、病理学和临床医学，难以建立跨学科的因果关系。
3. 缺乏主动探索：传统医学教育以阅读、记忆和讲授为主，缺少能够观察、操作和验证假设的学习环境。
4. 个体认知不足：患者难以理解自己的检查指标与疾病机制之间的关系。
1.2 产品设计理念：借鉴火星科学盒
参考火星科学盒的创业路径，重点借鉴三个方面：
火星科学盒	医学教育游戏对应设计
科学知识转化为教具	医学知识转化为3D交互对象
探索式学习	通过任务和实验理解病理机制
课程体系+硬件+软件	VR体验+知识模块+AI导师

核心理念：

不要让用户背诵病理知识，而是让用户进入病理环境，亲自观察、操作和理解病理机制。

参考材料中提到的启发式教育、标准化教具和课程体系，可以作为后续商业产品的设计原则，而不是第一版 Demo 的开发范围。
粘贴的文本 (1).txt

1.3 本次 Demo 的核心目标
通过一个完整的心血管斑块探索场景，验证三个问题：
- 3D 空间环境是否能够有效展示微观病理机制？
- 用户是否能够通过交互理解生物标志物、分子靶点与生理变化之间的关系？
- Unity + PICO 是否能够低成本构建可扩展的医学教育游戏框架？
Demo 不以医学治疗效果为目标，以知识理解和交互体验为验收目标。

二、产品定位与核心玩法
2.1 游戏世界观
用户进入一个未来医学研究实验室。

系统将用户缩小到微观尺度，带领用户进入人体血管内部，观察血液流动、内皮细胞、斑块形成以及分子活动。

用户不是简单观看动画，而是扮演一名医学探索者，通过任务逐步理解疾病形成机制。






















13











2.2 核心游戏循环
进入医学实验室

接收任务、了解背景

进入血管微观世界

观察血管结构和血流

发现病理问题

收集标志物、寻找分子靶点

执行交互实验

改变参数，观察模拟结果

完成知识挑战

理解机制，生成学习报告


2.3 游戏角色
建议第一版设置三个角色：
角色	职责	实现方式
玩家	医学探索者	PICO 手柄控制
AI 导师	讲解医学知识、发布任务	预设对话+状态机
微观助手	指示标志物、靶点和关键结构	场景内悬浮提示

第一版不必接入真实大模型。先使用脚本化对话和任务系统，确保游戏逻辑可控。后续再接入 LLM。

三、Demo 场景与关卡设计
建议第一版只制作一个完整关卡，不要同时建设多个疾病场景。
场景 0：医学实验室——任务入口








istotnie.pl


场景目的： 建立游戏背景和操作教学。

功能：
- 3D 实验室环境。
- 中央悬浮人体心血管模型。
- AI 导师介绍本次任务。
- 玩家选择进入血管探索。
- 显示任务目标和完成进度。
交互：
- 手柄射线指向物体。
- Trigger 确认。
- Grip 抓取。
- 菜单键打开任务面板。
场景 1：进入血管——认识物理结构






















11











场景目的： 让用户理解正常血管与病变血管的差异。

需要构建的 3D 对象：
对象	功能	视觉效果
血管壁	血管结构	半透明管状结构
内皮细胞	展示内皮屏障	细胞排列模型
红细胞	血流运动	动态粒子或实例化模型
LDL颗粒	展示脂质相关机制	黄色小球
斑块	病变结构	不规则凸起模型
血流	展示流动状态	粒子流或流线

核心交互：
1. 玩家可以靠近血管观察。
2. 可以抓取、旋转血管模型。
3. 可以切换正常血管和斑块血管。
4. 可以暂停血流观察。
5. 点击内皮细胞和斑块，查看知识解释。
验收结果：玩家能够识别正常血管、内皮、血流和斑块。
场景 2：病理探索——标志物与分子靶点






















10











场景目的： 将抽象医学知识变成可以观察和操作的对象。

第一版建议使用三个知识对象：
对象	代表知识	交互方式
LDL-C	脂质代谢相关指标	收集、识别
PCSK9	LDL受体调节相关分子	拖动、观察
巨噬细胞/泡沫细胞	斑块炎症和形成机制	观察细胞变化

这里需要特别区分：
- LDL-C 是临床检测指标。
- PCSK9 是参与 LDL 受体调控的蛋白质。
- PCSK9 抑制剂是药物类别，不等同于 PCSK9 分子本身。
核心任务：

任务：为什么 LDL 颗粒会在血管壁相关区域积累？

玩家通过收集 LDL 颗粒、观察内皮屏障、识别巨噬细胞等步骤，建立病理过程的初步认识。

需要注意，第一版可以使用简化教学模型，但不能把所有斑块形成过程简化为单一分子因果关系。
场景 3：物理与生理实验室——剪切力与神经调控






















8











这是整个 Demo 最值得体现技术差异化的模块。

核心设计：让用户改变实验参数，观察不同物理和生理条件下的变化。

实验 A：血流剪切力模拟

玩家可以调整：
- 血流速度。
- 血管截面。
- 血流方向。
- 血管壁局部形态。
系统展示：
- 流线变化。
- 粒子运动速度。
- 血管壁附近的流动状态。
- 简化的壁面剪切应力颜色分布。
实验 B：神经—心血管生理模拟

玩家调整一个模拟的运动刺激参数，系统展示：
- 交感神经活动变化。
- 副交感神经活动变化。
- 心率变化。
- 血流动力学变化。
需要建立一个简单的可解释模型：
\[
运动刺激 \rightarrow 自主神经调节
\rightarrow 心率变化 \rightarrow 血流变化
\]

注意：这是一种教学模拟，不是患者真实生理预测。真实的剪切应力与运动生理反应需要更复杂的模型和个体参数。
场景 4：医学挑战——完成探索任务








ntu.edu.sg


任务示例：
1. 找出与 LDL-C 相关的病理机制。
2. 找出 PCSK9 与 LDL 受体的关系。
3. 判断正常血流和扰动血流的区别。
4. 解释运动刺激与自主神经活动的关系。
5. 将正确的病理机制节点连接成一条知识链。
最终展示：
- 任务完成率。
- 正确率。
- 已掌握知识节点。
- 病理机制关系图。
- AI 导师总结。

四、最终 Demo 效果要求
这里需要明确：最终交付不是一组 3D 模型，而是一个具有完整交互流程的可运行 VR 游戏。
最终视觉效果参考










实验室入口
空间环境、AI导师、任务入口










血管内部
血流粒子、血管壁、斑块










分子探索
分子模型、标志物、知识提示










生理模拟
参数控制、流场变化、动态反馈


最终用户体验流程：
时间	用户行为	系统反馈
0–1分钟	进入实验室	AI 导师介绍任务
1–2分钟	进入血管内部	血管和血流展示
2–4分钟	探索斑块与分子	知识对象交互
4–6分钟	调节模拟参数	流场和生理反馈
6–8分钟	完成知识挑战	得分和学习报告

验收标准：
- 能够从实验室进入血管场景并完成完整流程。
- 主要医学对象能够被识别、抓取或点击。
- 血流和斑块具有动态视觉效果。
- 调整参数能够产生对应的模拟反馈。
- 任务系统能够记录完成状态。
- 能在目标 PICO 设备上稳定运行。

五、Unity 技术架构要求
5.1 技术栈
建议采用以下技术方案，具体 Unity 与 PICO SDK 版本应以目标头显支持矩阵为准。
技术组件	推荐方案	用途
游戏引擎	Unity 6 LTS	核心开发
渲染管线	URP	VR 实时渲染
XR	OpenXR	VR 设备接入
PICO SDK	PICO Unity Integration SDK	设备能力和交互
XR 交互	XR Interaction Toolkit 或 PICO 对应交互组件	抓取、射线、传送
UI	World Space Canvas + TextMeshPro	空间 UI
物理模拟	Unity Physics	碰撞和交互
动画	Animator + Particle System	血流和细胞动画
数据配置	ScriptableObject	医学知识与任务
AI 导师	状态机+预设对话	教学交互

不建议第一版同时引入复杂的 Fluid Simulation、真实 CFD 求解器或大型 LLM。
5.2 系统架构
#chatgpt-mermaid-_r_ls_{font-family:-apple-system-body,ui-sans-serif,-apple-system,system-ui,"Segoe UI",Helvetica,"Apple Color Emoji",Arial,sans-serif,"Segoe UI Emoji","Segoe UI Symbol";font-size:16px;fill:rgb(13, 13, 13);}@keyframes edge-animation-frame{from{stroke-dashoffset:0;}}@keyframes dash{to{stroke-dashoffset:0;}}#chatgpt-mermaid-_r_ls_ .edge-animation-slow{stroke-dasharray:9,5!important;stroke-dashoffset:900;animation:dash 50s linear infinite;stroke-linecap:round;}#chatgpt-mermaid-_r_ls_ .edge-animation-fast{stroke-dasharray:9,5!important;stroke-dashoffset:900;animation:dash 20s linear infinite;stroke-linecap:round;}#chatgpt-mermaid-_r_ls_ .error-icon{fill:rgb(243, 243, 243);}#chatgpt-mermaid-_r_ls_ .error-text{fill:rgb(13, 13, 13);stroke:rgb(13, 13, 13);}#chatgpt-mermaid-_r_ls_ .edge-thickness-normal{stroke-width:1px;}#chatgpt-mermaid-_r_ls_ .edge-thickness-thick{stroke-width:3.5px;}#chatgpt-mermaid-_r_ls_ .edge-pattern-solid{stroke-dasharray:0;}#chatgpt-mermaid-_r_ls_ .edge-thickness-invisible{stroke-width:0;fill:none;}#chatgpt-mermaid-_r_ls_ .edge-pattern-dashed{stroke-dasharray:3;}#chatgpt-mermaid-_r_ls_ .edge-pattern-dotted{stroke-dasharray:2;}#chatgpt-mermaid-_r_ls_ .marker{fill:rgb(143, 143, 143);stroke:rgb(143, 143, 143);}#chatgpt-mermaid-_r_ls_ .marker.cross{stroke:rgb(143, 143, 143);}#chatgpt-mermaid-_r_ls_ svg{font-family:-apple-system-body,ui-sans-serif,-apple-system,system-ui,"Segoe UI",Helvetica,"Apple Color Emoji",Arial,sans-serif,"Segoe UI Emoji","Segoe UI Symbol";font-size:16px;}#chatgpt-mermaid-_r_ls_ p{margin:0;}#chatgpt-mermaid-_r_ls_ .label{font-family:-apple-system-body,ui-sans-serif,-apple-system,system-ui,"Segoe UI",Helvetica,"Apple Color Emoji",Arial,sans-serif,"Segoe UI Emoji","Segoe UI Symbol";color:rgb(13, 13, 13);}#chatgpt-mermaid-_r_ls_ .cluster-label text{fill:rgb(13, 13, 13);}#chatgpt-mermaid-_r_ls_ .cluster-label span{color:rgb(13, 13, 13);}#chatgpt-mermaid-_r_ls_ .cluster-label span p{background-color:transparent;}#chatgpt-mermaid-_r_ls_ .label text,#chatgpt-mermaid-_r_ls_ span{fill:rgb(13, 13, 13);color:rgb(13, 13, 13);}#chatgpt-mermaid-_r_ls_ .node rect,#chatgpt-mermaid-_r_ls_ .node circle,#chatgpt-mermaid-_r_ls_ .node ellipse,#chatgpt-mermaid-_r_ls_ .node polygon,#chatgpt-mermaid-_r_ls_ .node path{fill:rgb(222, 234, 251);stroke:rgb(83, 154, 248);stroke-width:1px;}#chatgpt-mermaid-_r_ls_ .rough-node .label text,#chatgpt-mermaid-_r_ls_ .node .label text,#chatgpt-mermaid-_r_ls_ .image-shape .label,#chatgpt-mermaid-_r_ls_ .icon-shape .label{text-anchor:middle;}#chatgpt-mermaid-_r_ls_ .node .katex path{fill:#000;stroke:#000;stroke-width:1px;}#chatgpt-mermaid-_r_ls_ .rough-node .label,#chatgpt-mermaid-_r_ls_ .node .label,#chatgpt-mermaid-_r_ls_ .image-shape .label,#chatgpt-mermaid-_r_ls_ .icon-shape .label{text-align:center;}#chatgpt-mermaid-_r_ls_ .node.clickable{cursor:pointer;}#chatgpt-mermaid-_r_ls_ .root .anchor path{fill:rgb(143, 143, 143)!important;stroke-width:0;stroke:rgb(143, 143, 143);}#chatgpt-mermaid-_r_ls_ .arrowheadPath{fill:rgb(143, 143, 143);}#chatgpt-mermaid-_r_ls_ .edgePath .path{stroke:rgb(143, 143, 143);stroke-width:1px;}#chatgpt-mermaid-_r_ls_ .flowchart-link{stroke:rgb(143, 143, 143);fill:none;}#chatgpt-mermaid-_r_ls_ .edgeLabel{background-color:rgb(252, 252, 252);text-align:center;}#chatgpt-mermaid-_r_ls_ .edgeLabel p{background-color:rgb(252, 252, 252);}#chatgpt-mermaid-_r_ls_ .edgeLabel rect{opacity:0.5;background-color:rgb(252, 252, 252);fill:rgb(252, 252, 252);}#chatgpt-mermaid-_r_ls_ .labelBkg{background-color:rgba(252, 252, 252, 0.5);}#chatgpt-mermaid-_r_ls_ .cluster rect{fill:rgb(243, 243, 243);stroke:rgba(0, 0, 0, 0.1);stroke-width:1px;}#chatgpt-mermaid-_r_ls_ .cluster text{fill:rgb(13, 13, 13);}#chatgpt-mermaid-_r_ls_ .cluster span{color:rgb(13, 13, 13);}#chatgpt-mermaid-_r_ls_ div.mermaidTooltip{position:absolute;text-align:center;max-width:200px;padding:2px;font-family:-apple-system-body,ui-sans-serif,-apple-system,system-ui,"Segoe UI",Helvetica,"Apple Color Emoji",Arial,sans-serif,"Segoe UI Emoji","Segoe UI Symbol";font-size:12px;background:rgb(243, 243, 243);border:1px solid rgba(0, 0, 0, 0.1);border-radius:2px;pointer-events:none;z-index:100;}#chatgpt-mermaid-_r_ls_ .flowchartTitleText{text-anchor:middle;font-size:18px;fill:rgb(13, 13, 13);}#chatgpt-mermaid-_r_ls_ rect.text{fill:none;stroke-width:0;}#chatgpt-mermaid-_r_ls_ .icon-shape,#chatgpt-mermaid-_r_ls_ .image-shape{background-color:rgb(252, 252, 252);text-align:center;}#chatgpt-mermaid-_r_ls_ .icon-shape p,#chatgpt-mermaid-_r_ls_ .image-shape p{background-color:rgb(252, 252, 252);padding:2px;}#chatgpt-mermaid-_r_ls_ .icon-shape .label rect,#chatgpt-mermaid-_r_ls_ .image-shape .label rect{opacity:0.5;background-color:rgb(252, 252, 252);fill:rgb(252, 252, 252);}#chatgpt-mermaid-_r_ls_ .label-icon{display:inline-block;height:1em;overflow:visible;vertical-align:-0.125em;}#chatgpt-mermaid-_r_ls_ .node .label-icon path{fill:currentColor;stroke:revert;stroke-width:revert;}#chatgpt-mermaid-_r_ls_ .node .neo-node{stroke:rgb(83, 154, 248);}#chatgpt-mermaid-_r_ls_ [data-look="neo"].node rect,#chatgpt-mermaid-_r_ls_ [data-look="neo"].cluster rect,#chatgpt-mermaid-_r_ls_ [data-look="neo"].node polygon{stroke:url(#chatgpt-mermaid-_r_ls_-gradient);filter:drop-shadow( 1px 2px 2px rgba(185,185,185,1));}#chatgpt-mermaid-_r_ls_ [data-look="neo"].swimlane.cluster rect{filter:none;}#chatgpt-mermaid-_r_ls_ [data-look="neo"].node path{stroke:url(#chatgpt-mermaid-_r_ls_-gradient);stroke-width:1px;}#chatgpt-mermaid-_r_ls_ [data-look="neo"].node .outer-path{filter:drop-shadow( 1px 2px 2px rgba(185,185,185,1));}#chatgpt-mermaid-_r_ls_ [data-look="neo"].node .neo-line path{stroke:rgb(83, 154, 248);filter:none;}#chatgpt-mermaid-_r_ls_ [data-look="neo"].node circle{stroke:url(#chatgpt-mermaid-_r_ls_-gradient);filter:drop-shadow( 1px 2px 2px rgba(185,185,185,1));}#chatgpt-mermaid-_r_ls_ [data-look="neo"].node circle .state-start{fill:#000000;}#chatgpt-mermaid-_r_ls_ [data-look="neo"].icon-shape .icon{fill:url(#chatgpt-mermaid-_r_ls_-gradient);filter:drop-shadow( 1px 2px 2px rgba(185,185,185,1));}#chatgpt-mermaid-_r_ls_ [data-look="neo"].icon-shape .icon-neo path{stroke:url(#chatgpt-mermaid-_r_ls_-gradient);filter:drop-shadow( 1px 2px 2px rgba(185,185,185,1));}#chatgpt-mermaid-_r_ls_ .node text{font-size:14px;font-weight:600;letter-spacing:normal;fill:rgb(0, 79, 153);}#chatgpt-mermaid-_r_ls_ .edgeLabels text{font-size:13px;font-weight:600;letter-spacing:-0.08px;fill:rgb(0, 79, 153);}#chatgpt-mermaid-_r_ls_ .node tspan[font-weight="normal"],#chatgpt-mermaid-_r_ls_ .edgeLabels tspan[font-weight="normal"]{font-weight:600;}#chatgpt-mermaid-_r_ls_ .edgeLabel .label rect{opacity:1;rx:13px;ry:13px;fill:rgb(245, 250, 255);stroke:rgb(206, 219, 229);stroke-width:1px;}#chatgpt-mermaid-_r_ls_ .node rect,#chatgpt-mermaid-_r_ls_ .node circle,#chatgpt-mermaid-_r_ls_ .node ellipse,#chatgpt-mermaid-_r_ls_ .node polygon,#chatgpt-mermaid-_r_ls_ .node path{fill:rgb(229, 243, 255);stroke:rgba(0, 0, 0, 0.1);stroke-width:1px;}#chatgpt-mermaid-_r_ls_ .node rect{rx:16px;ry:16px;}#chatgpt-mermaid-_r_ls_ .mermaid-decision .label-container{fill:rgb(245, 250, 255);stroke:rgb(206, 219, 229);stroke-dasharray:2,2;}#chatgpt-mermaid-_r_ls_ .edgePaths .flowchart-link{stroke:rgb(143, 143, 143);stroke-width:1px;stroke-linecap:round;stroke-linejoin:round;}#chatgpt-mermaid-_r_ls_ .marker{fill:rgb(143, 143, 143);stroke:rgb(143, 143, 143);}#chatgpt-mermaid-_r_ls_ :root{--mermaid-font-family:-apple-system-body,ui-sans-serif,-apple-system,system-ui,"Segoe UI",Helvetica,"Apple Color Emoji",Arial,sans-serif,"Segoe UI Emoji","Segoe UI Symbol";}PICO VR HeadsetUnity XR RuntimeInteraction LayerGame ManagerScene ManagerQuest ManagerMedical Knowledge ManagerSimulation ManagerAI Tutor ManagerLab SceneArtery SceneBiomarker DataMolecular Target DataPathology Knowledge GraphBlood Flow SimulationShear Stress VisualizationNeurophysiology ModelQuest ProgressDialogue & Guidance





5.3 Unity 项目目录
建议一开始就建立模块化目录，避免后期把所有逻辑写在一个 MonoBehaviour 中。

Assets/
├── _Project/
│   ├── Scenes/
│   │   ├── Bootstrap.unity
│   │   ├── MedicalLab.unity
│   │   ├── ArteryWorld.unity
│   │   └── ChallengeRoom.unity
│   │
│   ├── Scripts/
│   │   ├── Core/
│   │   │   ├── GameManager.cs
│   │   │   ├── SceneManager.cs
│   │   │   └── EventBus.cs
│   │   │
│   │   ├── XR/
│   │   │   ├── XRPlayerController.cs
│   │   │   ├── GrabInteraction.cs
│   │   │   └── TeleportController.cs
│   │   │
│   │   ├── Medical/
│   │   │   ├── MedicalObject.cs
│   │   │   ├── KnowledgeManager.cs
│   │   │   └── KnowledgeGraph.cs
│   │   │
│   │   ├── Simulation/
│   │   │   ├── BloodFlowSimulator.cs
│   │   │   ├── ShearStressVisualizer.cs
│   │   │   └── NeuroPhysiologyModel.cs
│   │   │
│   │   ├── Gameplay/
│   │   │   ├── QuestManager.cs
│   │   │   ├── QuestTask.cs
│   │   │   └── ScoreManager.cs
│   │   │
│   │   └── AI/
│   │       ├── TutorController.cs
│   │       └── DialogueData.cs
│   │
│   ├── Prefabs/
│   │   ├── Medical/
│   │   ├── BloodCells/
│   │   ├── Molecules/
│   │   ├── UI/
│   │   └── NPC/
│   │
│   ├── Art/
│   │   ├── Environment/
│   │   ├── Anatomy/
│   │   ├── Materials/
│   │   └── VFX/
│   │
│   ├── Data/
│   │   ├── Biomarkers/
│   │   ├── MolecularTargets/
│   │   ├── Pathology/
│   │   └── Quests/
│   │
│   └── UI/
│       ├── WorldSpace/
│       └── HUD/



5.4 核心模块技术要求
模块	实现方案	技术难度
VR移动	XR Origin、传送	低
手柄交互	Ray Interactor、Grab Interactable	低
血管模型	Blender建模+Unity导入	中
血流动画	GPU粒子或实例化对象	中
斑块变化	BlendShape或模型切换	低
分子展示	预生成3D模型	中
剪切力可视化	Shader颜色映射+简化数值模型	中
神经生理模型	规则/参数驱动的数学模型	中
AI导师	状态机+对话配置	低
知识图谱	ScriptableObject关系数据	中

特别建议：血流效果优先使用 GPU 粒子或 VFX Graph（需确认目标设备支持和性能），不要第一版就开发真实流体动力学求解器。
5.5 医学数据与知识内容结构
不要把医学知识直接硬编码在场景脚本中。

建议采用数据驱动模式。

例如：

{
  "id": "target_pcsk9",
  "name": "PCSK9",
  "category": "molecular_target",
  "related_biomarkers": ["LDL-C"],
  "related_mechanisms": [
    "LDL_receptor_regulation",
    "lipid_metabolism"
  ],
  "educational_description": "参与LDL受体调控的蛋白质",
  "evidence": {
    "source": "医学文献或指南",
    "evidence_level": "待医学专家审核",
    "review_status": "draft"
  },
  "interactions": [
    "inspect",
    "rotate",
    "show_relationship"
  ]
}



每个知识节点未来应当支持：
- 医学定义。
- 关联生物标志物。
- 关联分子靶点。
- 关联生理机制。
- 上下游因果关系。
- 文献和指南溯源。
- 医学专家审核状态。
这样未来才能扩展到糖尿病、神经退行性疾病等其他医学教育场景。

六、分阶段研发计划
不建议一次性让 ZCode 生成全部项目。应该按照可测试、可交付的模块逐步实现。
1. Phase 1：VR基础环境
   第一优先级
   - Unity 项目创建。
   - PICO 设备连接。
   - XR 玩家控制器。
   - 手柄射线与抓取。
   - 实验室基础场景。
   交付：能够在 PICO 中进入场景、移动和交互。
2. Phase 2：血管微观世界
   - 血管3D模型。
   - 血液粒子系统。
   - 红细胞动态效果。
   - 斑块模型。
   - 正常/病变场景切换。
   交付：完整可观察的血管内部场景。
3. Phase 3：医学交互系统
   - LDL-C 知识对象。
   - PCSK9 分子对象。
   - 巨噬细胞与泡沫细胞。
   - 对象抓取、旋转和信息面板。
   - 知识关联展示。
   交付：可以探索医学对象的交互系统。
4. Phase 4：物理与生理模拟
   - 血流速度参数。
   - 简化剪切力颜色映射。
   - 自主神经调节演示。
   - 参数变化反馈。
   交付：可以操作和观察变化的模拟实验室。
5. Phase 5：游戏任务与 AI 导师
   - NPC 导师。
   - 任务发布。
   - 任务状态管理。
   - 知识挑战。
   - 结果统计。
   交付：完整5–8分钟体验流程。
6. Phase 6：性能优化与最终打包
   - PICO 真机测试。
   - Draw Call 优化。
   - 粒子数量控制。
   - UI适配。
   - APK打包。
   交付：可独立运行的 Demo APK。

七、Demo 开发范围控制
这是一个非常重要的约束。第一版应当验证核心体验，不要被完整平台的构想拖慢。
功能	MVP	后续版本
3D实验室	必须	扩展场景
血管内部	必须	多种血管
血流动画	必须	更真实的流场
斑块模型	必须	多阶段病变
LDL-C / PCSK9	必须	更多分子靶点
剪切力可视化	必须	CFD模型
神经生理模拟	简化	复杂生理模型
AI导师	脚本化	LLM接入
个人病历数据字典	暂不开发	后续版本
真实患者数据	不接入	经授权和合规评估后考虑
医疗决策	不开发	不属于本产品定位
实体科学教具	暂不开发	后续产品化


八、研发风险与质量要求
8.1 技术风险
风险	处理方案
3D模型过于复杂	先用低面数模型，逐步精细化
粒子过多造成卡顿	GPU粒子、对象池、数量限制
VR移动引起眩晕	优先传送移动，限制连续移动
模拟模型过于复杂	使用规则和参数化教学模型
AI功能影响开发进度	第一版采用状态机
医学内容错误	建立专家审核和证据溯源机制

8.2 医学内容边界
必须明确三个层次：
1. 科学知识展示：可以解释生物标志物、分子靶点和生理机制。
2. 教学模拟：可以通过简化模型展示变量之间的关系，但应标注假设与适用边界。
3. 医疗应用：不进行患者诊断、治疗推荐或运动处方制定。
尤其是运动诱导剪切力与斑块稳定之间的关系，不能在 Demo 中表现成运动能够直接清除斑块。

九、交给 ZCode 的开发总任务 Prompt
下面这一段建议直接复制给 ZCode，作为项目的主开发任务。后续每个 Phase 单独下发。
ZCode Unity 开发任务：Vessel Explorer PICO 医学教育游戏 Demo
1. 项目目标
开发一个运行在 PICO VR 设备上的医学教育游戏 Demo，项目名称为 Vessel Explorer（血管探险）。

使用 Unity 构建一个沉浸式医学实验室，用户通过 VR 手柄进入人体血管微观世界，探索心血管斑块形成机制，观察生物标志物、分子靶点、血流动力学和神经—心血管生理变化。

本项目定位为医学教育和科学探索游戏，不是医疗诊断或治疗软件。
2. 开发原则
1. 采用模块化、组件化架构。
2. 使用数据驱动方式管理医学知识、游戏任务和模拟参数。
3. 所有核心功能必须可以独立测试。
4. 优先保证 PICO 真机运行和交互体验。
5. 第一版不开发复杂的真实流体求解器。
6. 第一版不依赖外部大模型服务。
7. 不允许为了视觉效果牺牲 VR 性能。
8. 医学知识与教学模型必须能够区分事实、简化假设和待验证内容。
3. 核心功能
A. VR基础交互
- VR玩家控制器。
- 手柄射线交互。
- 物体抓取和旋转。
- 传送移动。
- 空间UI。
- 场景切换。
B. 医学实验室
- 3D医学实验室。
- 中央人体心血管模型。
- AI导师NPC。
- 任务入口。
C. 血管微观场景
- 血管模型。
- 内皮细胞模型。
- 红细胞模型。
- LDL颗粒。
- 动态血流。
- 动脉斑块模型。
- 正常与病变血管切换。
D. 分子和标志物交互
- LDL-C知识对象。
- PCSK9知识对象。
- 巨噬细胞和泡沫细胞。
- 对象抓取、旋转、放大。
- 知识关系展示。
- 医学解释面板。
E. 生理模拟
- 血流速度参数调整。
- 简化剪切力可视化。
- 自主神经活动演示。
- 心率变化模拟。
- 参数变化后的视觉反馈。
所有生理模拟均为教学用途，不作为真实患者生理预测。
F. 游戏系统
- 任务发布。
- 任务进度。
- 知识挑战。
- 交互反馈。
- 得分统计。
- 学习结果展示。
G. AI导师
第一版使用有限状态机和预设对话。
支持：
- 任务介绍。
- 知识解释。
- 操作提示。
- 错误纠正。
- 任务总结。
4. 技术要求
- Unity 6 LTS，具体版本以 PICO SDK 兼容性为准。
- URP。
- OpenXR。
- PICO Unity Integration SDK。
- XR Interaction Toolkit 或经过验证的 PICO 交互方案。
- TextMeshPro。
- ScriptableObject。
- Animator。
- Particle System。
- Shader Graph（按设备性能选择）。
- C#。
5. 研发阶段
Phase 1：Unity工程初始化、PICO连接、VR移动和交互。

Phase 2：实验室场景、血管模型、血流粒子。

Phase 3：医学知识对象、交互面板和关系展示。

Phase 4：剪切力可视化和神经生理模拟。

Phase 5：任务系统、AI导师和学习报告。

Phase 6：PICO真机测试、性能优化和APK打包。
6. 开发工作要求
每个阶段必须先输出：
1. 本阶段技术方案。
2. 需要创建的Unity场景。
3. 需要创建的GameObject和Prefab。
4. C#脚本及其依赖关系。
5. 使用的Unity组件。
6. 测试方法。
7. 阶段验收标准。
完成后提供：
1. 完整代码。
2. 项目目录变化。
3. Unity场景配置说明。
4. 运行和测试步骤。
5. 已知问题。
6. 下一阶段任务。
禁止一次性生成全部功能。按照阶段逐步实现，每个阶段完成后先验证，再进入下一阶段。
7. 最终交付标准
- 可以在PICO设备中启动。
- 能够完成实验室到血管内部的场景切换。
- 能够通过VR手柄操作医学对象。
- 能够展示正常血管和斑块血管。
- 能够展示血流动态效果。
- 能够交互查看LDL-C和PCSK9。
- 能够调整模拟参数并观察视觉反馈。
- 能够完成至少一个完整教学任务。
- 能够展示任务结果。
- 运行稳定，无阻塞性错误。
请先检查当前Unity开发环境、已安装的PICO SDK、目标设备和项目目录。不要立即开始大规模编码。

第一步只完成 Phase 1 的技术方案和工程初始化。等待确认后继续开发。





十、我建议额外考虑的三个产品化方向
这三个方向不应该全部塞进当前 Demo，但应当在底层架构中预留扩展能力。










方向 A：医学科学盒
适合产品化
将VR内容与实体医学教具结合，例如血管模型、细胞模型、分子卡片、可穿戴设备。形成标准化医学教学套件。













方向 B：个人病理旅程
后续平台
将用户授权的检查指标、医学知识和随访记录映射为个人数据字典与病理旅程，形成可追溯的个人医学教育体验。













方向 C：AI医学双师
后续平台
AI导师负责知识解释和探索引导，医生或医学教师负责专业审核、课程设计和复杂问题答疑。



十一、Demo 开发优先级与最终建议
我认为这次开发最重要的是验证三个核心能力，而不是追求内容数量。
优先级	要验证的能力	成功标准
P0	VR空间交互	用户能够自由探索、抓取和观察
P0	医学知识空间化	抽象分子和病理机制能够转化为可视化对象
P0	交互式生理模拟	改变参数能够看到有意义的变化
P1	游戏化教学	能够通过任务完成知识学习
P1	AI导师	能够引导用户完成探索
P2	个人数据字典	接入真实授权数据
P2	Bio-AGI平台	多疾病知识与教育能力扩展

还有一个关键的技术决策：

不要把这个 Demo 理解为一个普通的 VR 医学展示馆。它真正的技术价值应该是：
- 3D 场景负责建立空间认知；
- 物理模拟负责展示变量变化；
- 生理模型负责解释人体机制；
- 知识图谱负责解释因果关系；
- 游戏任务负责驱动探索；
- AI 导师负责组织学习过程。
这六个部分共同形成未来医学教育平台的基础架构。

我的建议是，第一版优先把「进入血管 → 观察斑块 → 探索 LDL/PCSK9 → 调节血流参数 → 完成挑战」这条链做完整。一个5–8分钟、体验流畅、视觉效果出色、机制解释准确的 Demo，比一个包含十几个医学概念但只能展示模型的 Demo 更有参赛价值。
