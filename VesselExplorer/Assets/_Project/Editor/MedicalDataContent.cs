using System.IO;
using UnityEditor;
using UnityEngine;

namespace VesselExplorer.EditorTools
{
    /// <summary>
    /// Source-of-truth medical content for Data/ (demo.md 5.5 shape). Written
    /// to JSON by the builder; runtime loads via TextAssets in the manifest.
    /// All content is draft / 待医学专家审核 (demo.md 8.2 boundary).
    /// </summary>
    public static class MedicalDataContent
    {
        public const string EntitiesJson = @"
{
  ""entities"": [
    { ""id"": ""vessel_wall"", ""name"": ""血管壁"", ""category"": ""anatomy"",
      ""visual"": { ""prefab"": ""VesselWall"", ""scale"": 1.0, ""color"": ""#7A2E2E"" },
      ""knowledge"": { ""description"": ""动脉壁由内膜、中膜和外膜三层组成;内膜表面覆盖单层内皮细胞,是血液与管壁之间的界面。"", ""relatedConcepts"": [""ATHEROSCLEROSIS""], ""reviewStatus"": ""draft"", ""evidenceLevel"": ""待医学专家审核"" },
      ""interactions"": [""INSPECT""] },
    { ""id"": ""endothelium"", ""name"": ""内皮细胞层"", ""category"": ""anatomy"",
      ""visual"": { ""prefab"": ""Endothelium"", ""scale"": 1.0, ""color"": ""#F2C9B0"" },
      ""knowledge"": { ""description"": ""覆盖血管内表面的单层扁平细胞,维持血液与血管壁之间的选择性屏障;内皮功能障碍是动脉粥样硬化的早期事件之一。"", ""relatedConcepts"": [""ENDOTHELIAL_DYSFUNCTION"", ""ATHEROSCLEROSIS""], ""reviewStatus"": ""draft"", ""evidenceLevel"": ""待医学专家审核"" },
      ""interactions"": [""INSPECT"", ""SELECT""] },
    { ""id"": ""red_blood_cell"", ""name"": ""红细胞"", ""category"": ""cell"",
      ""visual"": { ""prefab"": ""RedBloodCell"", ""scale"": 0.45, ""color"": ""#B52227"" },
      ""knowledge"": { ""description"": ""呈双凹圆盘形、携带氧气的血细胞;大量红细胞沿血流运动,使血流方向和速度在微观世界中可视化。"", ""relatedConcepts"": [], ""reviewStatus"": ""draft"", ""evidenceLevel"": ""待医学专家审核"" },
      ""interactions"": [""INSPECT""] },
    { ""id"": ""ldl_particle"", ""name"": ""低密度脂蛋白颗粒 (LDL)"", ""category"": ""lipoprotein"",
      ""visual"": { ""prefab"": ""LDLParticle"", ""scale"": 0.22, ""color"": ""#E8B84A"" },
      ""knowledge"": { ""description"": ""LDL 是由磷脂单层、游离胆固醇、ApoB 载脂蛋白与胆固醇酯核心构成的脂蛋白颗粒,负责在血液中运输胆固醇;临床指标 LDL-C 反映其携带的胆固醇浓度,LDL 颗粒本身不等于 LDL-C 指标。"", ""relatedConcepts"": [""LDL_C"", ""APOB"", ""ATHEROSCLEROSIS"", ""ENDOTHELIAL_DYSFUNCTION""], ""reviewStatus"": ""draft"", ""evidenceLevel"": ""待医学专家审核"" },
      ""interactions"": [""MOVE"", ""SELECT"", ""INSPECT""] },
    { ""id"": ""plaque"", ""name"": ""动脉粥样硬化斑块"", ""category"": ""pathology"",
      ""visual"": { ""prefab"": ""Plaque"", ""scale"": 1.0, ""color"": ""#E5AB93"" },
      ""knowledge"": { ""description"": ""在内膜下沉积形成的病变结构,由脂质核心与纤维帽组成;斑块增大使管腔变窄、血流通道改变。教学剖面用粉色表示纤维帽、金黄色表示脂质核心、浅色结节表示钙化区域。"", ""relatedConcepts"": [""ATHEROSCLEROSIS"", ""LDL_C""], ""reviewStatus"": ""draft"", ""evidenceLevel"": ""待医学专家审核"" },
      ""interactions"": [""SELECT"", ""INSPECT""] },
    { ""id"": ""pcsk9"", ""name"": ""PCSK9 蛋白"", ""category"": ""molecular_target"",
      ""visual"": { ""prefab"": ""PCSK9"", ""scale"": 1.0, ""color"": ""#3FA796"" },
      ""knowledge"": { ""description"": ""由肝脏分泌的丝氨酸蛋白酶,与肝细胞表面的 LDL 受体结合并促其降解,减少可回收 LDL 的受体数量。注意:PCSK9 抑制剂是一类药物类别,不等同于 PCSK9 分子本身。模型按 PDB 2P4E 晶体结构绘制，灰、蓝、红、黄分别表示碳、氮、氧、硫。"", ""relatedConcepts"": [""PCSK9_TARGET"", ""LDL_RECEPTOR"", ""LIPID_METABOLISM""], ""reviewStatus"": ""draft"", ""evidenceLevel"": ""待医学专家审核"" },
      ""interactions"": [""MOVE"", ""SELECT"", ""INSPECT"", ""SCALE""] },
    { ""id"": ""macrophage"", ""name"": ""巨噬细胞"", ""category"": ""cell"",
      ""visual"": { ""prefab"": ""Macrophage"", ""scale"": 1.0, ""color"": ""#9C7BB5"" },
      ""knowledge"": { ""description"": ""能够进入内膜并吞噬修饰化 LDL 的白细胞;吞噬大量脂质后转变为泡沫细胞,是斑块进展的关键环节。使用「演示:LDL 被吞噬」按钮观察该变化。"", ""relatedConcepts"": [""FOAM_CELL"", ""INFLAMMATION"", ""ATHEROSCLEROSIS""], ""reviewStatus"": ""draft"", ""evidenceLevel"": ""待医学专家审核"" },
      ""interactions"": [""SELECT"", ""INSPECT""] },
    { ""id"": ""foam_cell"", ""name"": ""泡沫细胞"", ""category"": ""pathology"",
      ""visual"": { ""prefab"": ""FoamCell"", ""scale"": 1.0, ""color"": ""#B7A16C"" },
      ""knowledge"": { ""description"": ""吞噬大量脂质后胞浆充满脂滴的巨噬细胞;聚集于内膜下并促进斑块生长,是动脉粥样硬化斑块的典型细胞成分。本 Demo 通过脂滴可视化表现该转变。"", ""relatedConcepts"": [""FOAM_CELL"", ""ATHEROSCLEROSIS""], ""reviewStatus"": ""draft"", ""evidenceLevel"": ""待医学专家审核"" },
      ""interactions"": [""SELECT"", ""INSPECT""] }
  ]
}";

        public const string ConceptsJson = @"
{
  ""concepts"": [
    { ""id"": ""LDL_C"", ""name"": ""LDL-C(低密度脂蛋白胆固醇)"", ""description"": ""临床血脂检测指标,反映血液中 LDL 颗粒所携带的胆固醇浓度;与 LDL 颗粒是两个不同层面的概念。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""APOB"", ""name"": ""载脂蛋白 ApoB"", ""description"": ""LDL 颗粒表面的载脂蛋白,每个 LDL 颗粒含一分子 ApoB,是颗粒结构的主要蛋白成分。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""ATHEROSCLEROSIS"", ""name"": ""动脉粥样硬化"", ""description"": ""以内皮功能障碍开始,脂质沉积与炎症细胞参与,逐步形成斑块并使管腔变窄的慢性病变过程。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""ENDOTHELIAL_DYSFUNCTION"", ""name"": ""内皮功能障碍"", ""description"": ""动脉粥样硬化的早期事件:内皮屏障与调节功能异常,促进脂质进入内膜下。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""LUMINAL_STENOSIS"", ""name"": ""管腔狭窄"", ""description"": ""斑块占位使血管腔变窄,局部血流通道与流动状态发生改变(本 Demo 用视觉参数示意)。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""LIPID_METABOLISM"", ""name"": ""脂质代谢"", ""description"": ""胆固醇与脂蛋白在体内的转运与调节过程。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""PCSK9_TARGET"", ""name"": ""PCSK9(分子靶点)"", ""description"": ""参与 LDL 受体降解调控的蛋白质,是降胆固醇治疗的重要分子靶点;PCSK9 抑制剂为药物类别,不等于 PCSK9 分子。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""LDL_RECEPTOR"", ""name"": ""LDL 受体"", ""description"": ""肝细胞表面的受体,介导 LDL 从血液中的清除与回收;受体数量决定血液 LDL 水平。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""FOAM_CELL"", ""name"": ""泡沫细胞"", ""description"": ""脂质大量沉积的巨噬细胞,动脉粥样硬化斑块的标志性细胞成分。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""INFLAMMATION"", ""name"": ""炎症反应"", ""description"": ""贯穿动脉粥样硬化发生与进展的慢性炎症过程。"", ""reviewStatus"": ""draft"" },
    { ""id"": ""MODIFIED_LDL"", ""name"": ""修饰化 LDL"", ""description"": ""经氧化等修饰后的 LDL,更易被巨噬细胞吞噬形成泡沫细胞。"", ""reviewStatus"": ""draft"" }
  ]
}";

        public const string RelationshipsJson = @"
{
  ""relationships"": [
    { ""from"": ""ldl_particle"", ""relation"": ""HAS_COMPONENT"", ""to"": ""APOB"" },
    { ""from"": ""ldl_particle"", ""relation"": ""CARRIES_METRIC"", ""to"": ""LDL_C"" },
    { ""from"": ""ldl_particle"", ""relation"": ""INTERACTS_WITH"", ""to"": ""endothelium"" },
    { ""from"": ""ldl_particle"", ""relation"": ""DEPOSITS_INTO"", ""to"": ""plaque"" },
    { ""from"": ""ldl_particle"", ""relation"": ""ASSOCIATED_WITH"", ""to"": ""ATHEROSCLEROSIS"" },
    { ""from"": ""endothelium"", ""relation"": ""ASSOCIATED_WITH"", ""to"": ""ENDOTHELIAL_DYSFUNCTION"" },
    { ""from"": ""plaque"", ""relation"": ""ASSOCIATED_WITH"", ""to"": ""ATHEROSCLEROSIS"" },
    { ""from"": ""plaque"", ""relation"": ""CAUSES"", ""to"": ""LUMINAL_STENOSIS"" },
    { ""from"": ""LDL_C"", ""relation"": ""PART_OF"", ""to"": ""LIPID_METABOLISM"" },
    { ""from"": ""pcsk9"", ""relation"": ""REGULATES"", ""to"": ""LDL_RECEPTOR"" },
    { ""from"": ""pcsk9"", ""relation"": ""ASSOCIATED_WITH"", ""to"": ""LIPID_METABOLISM"" },
    { ""from"": ""macrophage"", ""relation"": ""UPTAKES"", ""to"": ""MODIFIED_LDL"" },
    { ""from"": ""macrophage"", ""relation"": ""TRANSFORMS_INTO"", ""to"": ""foam_cell"" },
    { ""from"": ""foam_cell"", ""relation"": ""CONTRIBUTES_TO"", ""to"": ""plaque"" }
  ]
}";

        public const string NormalStateJson = @"
{
  ""id"": ""NORMAL"",
  ""stenosisRatio"": 0.0,
  ""plaqueSize"": 0.0,
  ""plaqueHeight"": 0.0,
  ""bloodFlowSpeed"": 1.0,
  ""particleDensity"": 1.0,
  ""showPlaque"": false
}";

        public const string DiseasedStateJson = @"
{
  ""id"": ""DISEASED"",
  ""stenosisRatio"": 0.4,
  ""plaqueSize"": 0.55,
  ""plaqueHeight"": 1.6,
  ""bloodFlowSpeed"": 0.8,
  ""particleDensity"": 0.8,
  ""showPlaque"": true
}";

        public const string PhysioModelJson = @"
{
  ""restingHeartRate"": 60,
  ""heartRateRange"": 100,
  ""flowGain"": 0.8,
  ""tauFlowGain"": 0.6,
  ""tauLumenGain"": 1.2,
  ""note"": ""教学演示参数,非真实生理预测或患者数据;待医学审核。""
}";

        public const string QuestChainJson = @"
{
  ""quests"": [
    { ""id"": ""q_plaque"", ""title"": ""找到动脉粥样硬化斑块"", ""targetType"": ""SELECT_ENTITY"", ""targetId"": ""plaque"",
      ""hint"": ""打开右上角「场景控制」，点「正常 / 病变」，再选中内壁上的斑块。"" },
    { ""id"": ""q_ldl"", ""title"": ""抓住 LDL 颗粒观察"", ""targetType"": ""SELECT_ENTITY"", ""targetId"": ""ldl_particle"",
      ""hint"": ""抓取悬浮的黄色 LDL 颗粒并旋转; 观察它与内皮的关系高亮。"" },
    { ""id"": ""q_pcsk9"", ""title"": ""发现 PCSK9 与 LDL 受体的关系"", ""targetType"": ""SELECT_ENTITY"", ""targetId"": ""pcsk9"",
      ""hint"": ""选中彩色的 PCSK9 模型，查看它与 LDL 受体的关系。"" },
    { ""id"": ""q_demo"", ""title"": ""运行吞噬演示, 观察泡沫细胞"", ""targetType"": ""SELECT_ENTITY"", ""targetId"": ""foam_cell"",
      ""hint"": ""在「场景控制」点「演示 LDL 吞噬与泡沫细胞形成」，观察巨噬细胞的变化。"" },
    { ""id"": ""q_exercise"", ""title"": ""完成运动生理实验"", ""targetType"": ""EXERCISE"", ""targetId"": """",
      ""hint"": ""打开「生理实验」，把「运动刺激」从低于 50% 调到 50% 或更高。"" }
  ]
}";

        public const string TutorLinesJson = @"
{
  ""lines"": {
    ""welcome"": ""欢迎来到血管微观世界! 我是你的 AI 导师。跟着任务清单探索斑块的形成机制, 随时选中任何东西提问。"",
    ""task_q_plaque"": ""第一个任务: 在血管内壁找到斑块。它只在病变状态下出现, 先切一下「正常/病变」看看区别。"",
    ""task_q_ldl"": ""现在抓住一颗 LDL 颗粒——记住, LDL 颗粒是运输胆固醇的脂蛋白, 而 LDL-C 是临床化验指标, 别混淆哦。"",
    ""task_q_pcsk9"": ""接下来认识 PCSK9: 它会促进 LDL 受体降解。看到知识面板里的关联了吗? 抑制剂类药物抑制的正是这个分子。"",
    ""task_q_demo"": ""重头戏来了: 点「演示:LDL 被吞噬」。注意看——LDL 颗粒被吞入消失, 巨噬细胞胀出脂滴变成泡沫细胞。"",
    ""task_q_exercise"": ""最后一项实验: 推高「运动刺激」滑杆, 观察交感神经如何让心跳加速、血流变快。"",
    ""done_q_plaque"": ""很好! 你已经找到斑块了。注意它让管腔变窄, 剪切应力热图也变红了。"",
    ""done_q_ldl"": ""正确! LDL 会沉积在内膜下——这正是斑块形成的第一步。"",
    ""done_q_pcsk9"": ""漂亮! PCSK9 促进受体降解, 血液里的 LDL 就更难被清除。"",
    ""done_q_demo"": ""看到了吗? 吞噬脂质的巨噬细胞变成泡沫细胞, 斑块就是这样长大的。"",
    ""done_q_exercise"": ""完成! 但请记住: 运动改善的是整体心血管健康, 不能「直接清除斑块」——这是重要的科学边界。"",
    ""challenge_intro"": ""任务全部完成! 现在进入知识挑战, 检验一下你的理解。"",
    ""challenge_wrong"": ""答错了也没关系, 看看解释——这正是学习的过程。"",
    ""report"": ""探索完成! 看看你的学习报告吧。"",
    ""wrong_ok"": ""没关系, 再想想——科学就是在错误中前进的。""
  }
}";

        public const string ChallengeJson = @"
{
  ""questions"": [
    { ""id"": ""c1"", ""question"": ""LDL 颗粒与临床指标 LDL-C 的关系是?"",
      ""options"": [ ""LDL 颗粒就是 LDL-C 指标"", ""LDL-C 反映 LDL 颗粒所携带的胆固醇浓度"", ""两者完全无关"", ""LDL-C 是 LDL 的蛋白质成分"" ],
      ""answerIndex"": 1,
      ""explain"": ""LDL 是运输胆固醇的低密度脂蛋白颗粒。LDL-C 反映这些颗粒所携带的胆固醇浓度。"",
      ""review"": ""<color=#72E5D2>LDL（低密度脂蛋白）</color>颗粒在血液中运输胆固醇。\n<color=#72E5D2>LDL-C（低密度脂蛋白胆固醇）</color>反映其携带的胆固醇浓度。\n<color=#72E5D2>ApoB（载脂蛋白 B）</color>是 LDL 颗粒的结构蛋白。"" },
    { ""id"": ""c2"", ""question"": ""PCSK9 对 LDL 受体的作用是?"",
      ""options"": [ ""促进 LDL 受体降解"", ""稳定 LDL 受体"", ""直接分解胆固醇"", ""与 LDL 受体无关"" ],
      ""answerIndex"": 0,
      ""explain"": ""PCSK9 蛋白与肝细胞表面的 LDL 受体结合，促进受体降解。受体减少后，肝脏清除血液中 LDL 的能力下降。"",
      ""review"": ""<color=#72E5D2>PCSK9（前蛋白转化酶枯草溶菌素/Kexin 9 型）</color>\n会促进 LDL 受体降解，使肝脏清除 LDL 的能力下降。"" },
    { ""id"": ""c3"", ""question"": ""泡沫细胞是如何形成的?"",
      ""options"": [ ""内皮细胞变异"", ""巨噬细胞吞噬大量脂质后转变而来"", ""红细胞聚集而成"", ""血浆蛋白沉淀而成"" ],
      ""answerIndex"": 1,
      ""explain"": ""巨噬细胞摄入大量经修饰的 LDL 后，细胞内逐渐积聚脂滴，可变成斑块中常见的泡沫细胞。"",
      ""review"": ""巨噬细胞摄入大量经修饰的 LDL 后，可变成<color=#72E5D2>泡沫细胞</color>。"" }
  ]
}";

        public const string SceneDefinitionJson = @"
{
  ""sceneId"": ""VESSEL_MICRO_WORLD"",
  ""states"": [
    { ""id"": ""NORMAL"", ""stateFile"": ""normal_state.json"" },
    { ""id"": ""DISEASED"", ""stateFile"": ""diseased_state.json"" }
  ],
  ""note"": ""演示用视觉参数,非真实血流动力学;数值待医学审核。""
}";

        public static void WriteFiles()
        {
            Write("Assets/_Project/Data/Medical/entities.json", EntitiesJson);
            Write("Assets/_Project/Data/Medical/concepts.json", ConceptsJson);
            Write("Assets/_Project/Data/Medical/relationships.json", RelationshipsJson);
            Write("Assets/_Project/Data/Scenes/vessel_micro_world.json", SceneDefinitionJson);
            Write("Assets/_Project/Data/Simulation/normal_state.json", NormalStateJson);
            Write("Assets/_Project/Data/Simulation/diseased_state.json", DiseasedStateJson);
            Write("Assets/_Project/Data/Simulation/physio_model.json", PhysioModelJson);
            Write("Assets/_Project/Data/Quests/quest_chain.json", QuestChainJson);
            Write("Assets/_Project/Data/Quests/tutor_lines.json", TutorLinesJson);
            Write("Assets/_Project/Data/Quests/challenge.json", ChallengeJson);
        }

        static void Write(string path, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, content.TrimStart('\r', '\n', ' '));
            AssetDatabase.ImportAsset(path);
        }
    }
}
