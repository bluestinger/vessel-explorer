using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;
using TMPro;
using VesselExplorer.Core;
using VesselExplorer.Gameplay;
using VesselExplorer.Medical;
using VesselExplorer.Simulation;

namespace VesselExplorer.EditorTools
{
    /// <summary>
    /// Builds the Vessel Micro World scene (assets.md §7 三): VesselEnvironment /
    /// VesselWall / Endothelium / BloodFlow / Plaques / LDL sample / teleport
    /// pads / UI panel / InfoBubble, all from independent objects and Data/.
    /// </summary>
    public static class VesselMicroWorldBuilder
    {
        const float k_Length = Phase2Assets.VesselLength;
        const float k_Radius = Phase2Assets.VesselRadius;
        const float k_FlowSpeed = 4f;

        public static void BuildScene()
        {
            SceneBuilder.SharedCjkFont(); // fail fast if TMP font missing
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLights();

            // Root + controllers.
            var root = new GameObject("VesselEnvironment");
            var env = root.AddComponent<VesselEnvironment>();
            var manifest = Load<MedicalDataManifest>("Assets/_Project/Data/MedicalDataManifest.asset")
                ?? throw new FileNotFoundException("MedicalDataManifest missing — build manifest first.");
            env.manifest = manifest;
            var stateController = root.AddComponent<VesselStateController>();
            env.stateController = stateController; // E-33: 此前漏接, 状态应用/切换按钮全程无效

            // Vessel wall (outer + inner shells, culling off).
            var wall = new GameObject("VesselWall");
            wall.transform.SetParent(root.transform);
            wall.AddComponent<MeshFilter>().sharedMesh = Load<Mesh>("Assets/_Project/Art/Models/Vessel/vessel_wall.mesh");
            wall.AddComponent<MeshRenderer>().sharedMaterial = Load<Material>("Assets/_Project/Art/Materials/VesselWall.mat");

            // Retain the walkway as a physical stop below the floating view.
            var floor = new GameObject("TubeFloor", typeof(BoxCollider));
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0f, -k_Radius + 0.14f, k_Length * 0.5f);
            floor.GetComponent<BoxCollider>().size = new Vector3(k_Radius * 1.55f, 0.1f, k_Length);

            // Endothelium: independent inner lining, selectable (Data-driven).
            var endo = new GameObject("Endothelium");
            endo.transform.SetParent(root.transform);
            var endoMesh = Load<Mesh>("Assets/_Project/Art/Models/Vessel/vessel_wall_inner.mesh");
            endo.AddComponent<MeshFilter>().sharedMesh = endoMesh;
            endo.AddComponent<MeshRenderer>().sharedMaterial = Load<Material>("Assets/_Project/Art/Materials/Endothelium.mat");
            endo.AddComponent<MeshCollider>().sharedMesh = endoMesh;
            endo.AddComponent<MedicalObject>().SetEntityId("endothelium");

            // Blood flow: independent RBC + LDL particle systems (replaceable impl).
            var flowGo = new GameObject("BloodFlow");
            flowGo.transform.SetParent(root.transform);
            var flow = flowGo.AddComponent<BloodFlowController>();
            flow.rbcSystem = BuildParticleSystem(flowGo, "RBCFlow",
                Load<Mesh>("Assets/_Project/Art/Models/Cells/rbc_disc.mesh"),
                Load<Material>("Assets/_Project/Art/Materials/RedBloodCell.mat"),
                size: new Vector3(0.4f, 0.4f, 0.14f), rate: 55f, noise: 0.08f, trails: true);
            var ldlGo = new GameObject("LDLFlow");
            ldlGo.transform.SetParent(flowGo.transform);
            flow.ldlSystem = BuildParticleSystem(ldlGo, "LDLFlow",
                Load<Mesh>("Assets/_Project/Art/Models/Molecules/ldl_particle.mesh"),
                Load<Material>("Assets/_Project/Art/Materials/LDLParticle.mat"),
                size: Vector3.one * 0.36f, rate: 8f, noise: 0.1f, uniformSize: true);
            stateController.flowController = flow;
            env.flowController = flow; // E-33

            // Plaques: always-present independent layer, driven by state data.
            var plaquesGo = new GameObject("Plaques");
            plaquesGo.transform.SetParent(root.transform);
            var plaqueController = plaquesGo.AddComponent<PlaqueController>();
            plaqueController.baseScale = new Vector3(0.9f, 0.55f, 0.9f);
            var plaquePrefab = Load<GameObject>("Assets/_Project/Prefabs/Plaque/Plaque.prefab");
            var plaqueTransforms = new List<Transform>();
            var angles = new[] { 30f, 120f, 210f, 300f };
            var positions = new[] { 12f, 20f, 30f, 38f };
            for (int i = 0; i < 4; i++)
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(plaquePrefab);
                p.transform.SetParent(plaquesGo.transform);
                float a = angles[i] * Mathf.Deg2Rad;
                p.transform.localPosition = new Vector3(Mathf.Cos(a) * k_Radius * 0.8f, Mathf.Sin(a) * k_Radius * 0.8f, positions[i]); // 贴管壁
                plaqueTransforms.Add(p.transform);
            }
            plaqueController.plaques = plaqueTransforms.ToArray();
            stateController.plaqueController = plaqueController;

            // 斑块局部紊流发射器(病变状态启用) — 与 WSS 热区位置一致。
            var turbList = new List<ParticleSystem>();
            var turbMat = Load<Material>("Assets/_Project/Art/Materials/Turbulence.mat");
            for (int i = 0; i < 4; i++)
            {
                var tGo = new GameObject($"Turbulence_{i}");
                tGo.transform.SetParent(plaquesGo.transform, false);
                tGo.transform.localPosition = plaqueTransforms[i].localPosition;
                var tps = tGo.AddComponent<ParticleSystem>();
                var main = tps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startSpeed = 0.4f;
                main.startLifetime = 1.1f;
                main.startSize = 0.12f;
                main.maxParticles = 50;
                main.loop = true;
                var emission = tps.emission;
                emission.rateOverTime = 30f;
                var shape = tps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.45f;
                var noise = tps.noise;
                noise.enabled = true;
                noise.strength = 0.9f;
                noise.frequency = 0.8f;
                var r = tps.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = turbMat;
                turbList.Add(tps);
            }
            flow.turbulenceSystems = turbList.ToArray();

            // Grabbable LDL sample (grab + inspect).
            var ldlSample = (GameObject)PrefabUtility.InstantiatePrefab(
                Load<GameObject>("Assets/_Project/Prefabs/Molecules/LDLParticle.prefab"));
            ldlSample.name = "LdlSample";
            ldlSample.transform.SetParent(root.transform);
            ldlSample.transform.position = new Vector3(0.9f, -0.7f, 9.0f);
            var body = ldlSample.AddComponent<Rigidbody>();
            body.useGravity = false;
            ldlSample.AddComponent<XRGrabInteractable>();

            // Phase 3: molecular target + immune cells (demo.md 场景2).
            var pcsk9 = (GameObject)PrefabUtility.InstantiatePrefab(
                Load<GameObject>("Assets/_Project/Prefabs/Molecules/PCSK9.prefab"));
            pcsk9.name = "Pcsk9Sample";
            pcsk9.transform.SetParent(root.transform);
            pcsk9.transform.position = new Vector3(-0.9f, 0.5f, 8.0f);
            var prb = pcsk9.AddComponent<Rigidbody>();
            prb.useGravity = false;
            pcsk9.AddComponent<XRGrabInteractable>();
            pcsk9.AddComponent<GrabScaler>(); // 摇杆缩放

            var macroPrefab = Load<GameObject>("Assets/_Project/Prefabs/Cells/Macrophage.prefab");
            var macro1 = (GameObject)PrefabUtility.InstantiatePrefab(macroPrefab);
            macro1.name = "Macrophage1";
            macro1.transform.SetParent(root.transform);
            macro1.transform.position = new Vector3(-1.1f, -0.55f, 20.6f);
            var macro2 = (GameObject)PrefabUtility.InstantiatePrefab(macroPrefab);
            macro2.name = "Macrophage2";
            macro2.transform.SetParent(root.transform);
            macro2.transform.position = new Vector3(1.0f, 0.75f, 31.2f);

            var foam = (GameObject)PrefabUtility.InstantiatePrefab(
                Load<GameObject>("Assets/_Project/Prefabs/Cells/FoamCell.prefab"));
            foam.name = "FoamCell1";
            foam.transform.SetParent(root.transform);
            foam.transform.position = macro1.transform.position;
            foam.SetActive(false); // 吞噬演示时出现

            var demoGo = new GameObject("MacroPhageDemo");
            demoGo.transform.SetParent(root.transform);
            var demo = demoGo.AddComponent<MacroPhageDemo>();
            demo.ldlSample = ldlSample.transform;
            demo.macrophage = macro1.transform;
            demo.foamCell = foam;

            // Phase 4: physio experiment (demo.md 场景3).
            var heartGo = new GameObject("HeartVisual");
            heartGo.transform.SetParent(root.transform);
            heartGo.transform.position = new Vector3(1.35f, -0.15f, 4.6f);
            heartGo.AddComponent<MeshFilter>().sharedMesh =
                Load<Mesh>("Assets/_Project/Art/Models/Plaque/plaque_blob.mesh");
            heartGo.AddComponent<MeshRenderer>().sharedMaterial =
                Load<Material>("Assets/_Project/Art/Materials/RedBloodCell.mat");
            heartGo.transform.localScale = Vector3.one * 0.45f;
            var heart = heartGo.AddComponent<HeartbeatVisual>();

            var wssGo = new GameObject("ShearStress");
            wssGo.transform.SetParent(root.transform);
            var wss = wssGo.AddComponent<ShearStressVisualizer>();
            wss.endotheliumFilter = endo.GetComponent<MeshFilter>();
            wss.plaqueController = plaqueController;
            wss.stateController = stateController;
            wss.environment = env;

            // Teleport pads along the tube floor.
            var floorMat = Load<Material>("Assets/_Project/Art/Materials/Floor.mat");
            foreach (var z in new[] { 6f, 16f, 26f, 36f, 46f })
            {
                var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = $"TeleportPad_{z}";
                pad.transform.SetParent(root.transform);
                pad.transform.position = new Vector3(0f, -k_Radius + 0.18f, z);
                pad.transform.localScale = new Vector3(1.6f, 0.02f, 1.6f);
                if (floorMat != null) pad.GetComponent<Renderer>().sharedMaterial = floorMat;
                pad.AddComponent<TeleportationArea>();
            }

            // Return portal back to the Medical Lab.
            var ret = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ret.name = "ReturnPortal";
            ret.transform.SetParent(root.transform);
            ret.transform.position = new Vector3(1.5f, -k_Radius + 0.25f, 3f);
            ret.transform.localScale = new Vector3(0.8f, 0.05f, 0.8f);
            var retMat = Load<Material>("Assets/_Project/Art/Materials/ArteryPortal.mat");
            if (retMat != null) ret.GetComponent<Renderer>().sharedMaterial = retMat;
            ret.AddComponent<ScenePortal>().destination = ScenePortal.Destination.MedicalLab;
            CreateWorldLabel(root.transform, "ReturnPortalLabel", "返回实验室",
                new Vector3(1.5f, -k_Radius + 1.0f, 3f), 1.2f, new Vector3(0f, 215f, 0f));

            var bubble = BuildInfoBubble(root);
            BuildPanel(root, env, stateController, demo, bubble, flow, wss, heart,
                new[] { wall.transform, endo.transform, plaquesGo.transform });

            // XR rig / manager / simulator (shared Phase 1 helpers).
            // VesselContainment centres the tracked eyes, including on a zero-height emulator.
            SceneBuilder.EnsureInteractionManagerAndEventSystem();
            var rig = SceneBuilder.InstantiateXrRig(new Vector3(0f, -1.5f, 1.2f));
            SceneBuilder.InstantiateInteractionSimulator();

            // P0 打磨: 后处理 + 音频 + 震动(与 MedicalLab 共用 helper)。
            SceneBuilder.EnsureScenePostProcessing();
            SceneBuilder.EnsureAudioAndHaptics(Phase2Assets.LoadAudioCatalog());

            // 模拟器移动不走碰撞 → 逐帧按相机位置约束在管内 + R 键复位。
            var containment = root.AddComponent<VesselContainment>();
            containment.xrOrigin = rig.transform;
            containment.xrCamera = rig.GetComponentInChildren<Camera>();

            BuildQuestSystem(root, env, manifest, flow, wss, heart);

            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/VesselMicroWorld.unity");
            Debug.Log("[Phase2] VesselMicroWorld scene built.");
        }

        static void CreateLights()
        {
            var key = new GameObject("Directional Light", typeof(Light));
            var kl = key.GetComponent<Light>();
            kl.type = LightType.Directional;
            kl.intensity = 0.5f;
            key.transform.rotation = Quaternion.Euler(40f, 20f, 0f);
            foreach (var z in new[] { 10f, 28f, 46f })
            {
                var go = new GameObject($"TubeLight_{z}", typeof(Light));
                var l = go.GetComponent<Light>();
                l.type = LightType.Point;
                l.range = 20f;
                l.intensity = 1.0f;
                l.color = new Color(1f, 0.78f, 0.72f); // warm blood-tone ambience
                go.transform.position = new Vector3(0f, 1.2f, z);
            }
        }

        static ParticleSystem BuildParticleSystem(GameObject go, string childName, Mesh mesh, Material mat,
            Vector3 size, float rate, float noise, bool uniformSize = false, bool trails = false)
        {
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = k_FlowSpeed;
            main.startLifetime = k_Length / k_FlowSpeed;
            main.gravityModifier = 0f;
            main.maxParticles = 900;
            if (uniformSize)
            {
                main.startSize = size.x;
            }
            else
            {
                main.startSize3D = true;
                main.startSizeX = size.x;
                main.startSizeY = size.y;
                main.startSizeZ = size.z;
                main.startRotation3D = true;
                main.startRotationZ = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            }
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = k_Radius * 0.7f; // 随管径缩放的血流生成区
            var noiseModule = ps.noise;
            noiseModule.enabled = true;
            noiseModule.strength = noise;
            noiseModule.frequency = 0.5f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.sharedMaterial = mat;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // 流线感 (VFX Graph Samples 思路的低成本迁移): 红细胞拖尾。
            if (trails)
            {
                var trail = ps.trails;
                trail.enabled = true;
                trail.ratio = 0.3f;              // 只给 30% 粒子拖尾, 控制 VR 开销
                trail.lifetime = 0.12f;
                trail.widthOverTrail = 0.4f;
                trail.inheritParticleColor = true;
                trail.dieWithParticles = true;
                renderer.trailMaterial = mat;
            }
            return ps;
        }

        static void BuildPanel(GameObject root, VesselEnvironment env, VesselStateController stateController,
            MacroPhageDemo demo, InfoBubble bubble,
            BloodFlowController flow, ShearStressVisualizer wss, HeartbeatVisual heart, Transform[] lumenScaled)
        {
            var panel = new GameObject("ArteryPanel");
            panel.transform.SetParent(root.transform);
            var panelFace = panel.AddComponent<FaceCamera>();
            panelFace.followPosition = true;
            panelFace.dock = FaceCamera.Dock.UpperRight;
            panelFace.offset = Vector3.forward * FaceCamera.VesselPanelDepth;
            panelFace.refaceAngleDegrees = 30f;
            panel.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            panel.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(680f, 540f);
            rect.localScale = Vector3.one * 0.00072f;

            var bg = new GameObject("Background", typeof(Image));
            bg.transform.SetParent(rect, false);
            bg.GetComponent<RectTransform>().sizeDelta = rect.sizeDelta;
            bg.GetComponent<Image>().color = new Color(0.035f, 0.075f, 0.13f, 0.96f);
            UiStyler.StylePanelBackground(bg);
            var title = CreateCanvasText(rect, "Title", "血管微观世界", 33f,
                new Vector2(-114f, 220f), new Vector2(388f, 54f));
            title.alignment = TextAlignmentOptions.Left;
            UiStyler.StyleTitle(title);
            var returnBtn = CreateCanvasButton(rect, "ReturnToLab", "返回实验室",
                new Vector2(212f, 220f), new Vector2(192f, 54f));

            Button Tab(string name, string label, float x) =>
                CreateCanvasButton(rect, name, label, new Vector2(x, 148f), new Vector2(196f, 58f));
            var experimentTab = Tab("ExperimentTab", "生理实验", -210f);
            var controlsTab = Tab("ControlsTab", "场景控制", 0f);
            var settingsTab = Tab("SettingsTab", "设置", 210f);

            RectTransform Page(string name)
            {
                var page = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                page.SetParent(rect, false);
                page.anchoredPosition = new Vector2(0f, -66f);
                page.sizeDelta = new Vector2(620f, 364f);
                return page;
            }
            var experiment = Page("ExperimentPage");
            var controls = Page("ControlsPage");
            var settings = Page("SettingsPage");
            var flowSlider = CreateLabeledSlider(experiment, "FlowSpeedSlider", "血流速度",
                133f, 0.2f, 3f, 1f, out var flowValue);
            var lumenSlider = CreateLabeledSlider(experiment, "LumenSlider", "血管截面",
                52f, 0.6f, 1.4f, 1f, out var lumenValue);
            var exerciseSlider = CreateLabeledSlider(experiment, "ExerciseSlider", "运动刺激",
                -29f, 0f, 1f, 0f, out var exerciseValue);
            var readout = CreateCanvasText(experiment, "Readout", "", 22f,
                new Vector2(0f, -121f), new Vector2(620f, 110f));

            var stateBtn = CreateCanvasButton(controls, "StateToggle", "正常 / 病变",
                new Vector2(-159f, 108f), new Vector2(296f, 78f));
            var pauseBtn = CreateCanvasButton(controls, "PauseToggle", "暂停 / 继续血流",
                new Vector2(159f, 108f), new Vector2(296f, 78f));
            var directionBtn = CreateCanvasButton(controls, "DirectionToggle", "反转血流方向",
                new Vector2(-159f, 4f), new Vector2(296f, 78f));
            var hideBtn = CreateCanvasButton(controls, "HidePanel", "关闭知识面板",
                new Vector2(159f, 4f), new Vector2(296f, 78f));
            var demoBtn = CreateCanvasButton(controls, "PhagocytosisDemo", "演示 LDL 吞噬与泡沫细胞形成",
                new Vector2(0f, -108f), new Vector2(614f, 84f));

            var volume = CreateLabeledSlider(settings, "VolumeSlider", "全局音量",
                120f, 0f, 1f, 1f, out var volumeValue);
            CreateCanvasText(settings, "Shortcuts", "A / X  或  M    显示或隐藏微观世界\nB / Y  或  N    显示或隐藏任务进度",
                24f, new Vector2(0f, 8f), new Vector2(610f, 94f));
            var reset = CreateCanvasButton(settings, "ResetButton", "一键复位",
                new Vector2(-159f, -112f), new Vector2(296f, 78f));
            var quit = CreateCanvasButton(settings, "QuitButton", "退出应用",
                new Vector2(159f, -112f), new Vector2(296f, 78f));
            quit.image.color = new Color(0.58f, 0.19f, 0.23f);
            var ctlGo = new GameObject("SettingsCtl");
            ctlGo.transform.SetParent(root.transform);
            var ctl = ctlGo.AddComponent<SettingsController>();
            ctl.volumeSlider = volume;
            ctl.volumeValue = volumeValue;
            ctl.quitButton = quit;
            controls.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);

            var controllerGo = new GameObject("PhysioExperiment");
            controllerGo.transform.SetParent(root.transform);
            var physio = controllerGo.AddComponent<PhysioExperimentController>();
            physio.environment = env;
            physio.stateController = stateController;
            physio.flowSpeedSlider = flowSlider;
            physio.lumenSlider = lumenSlider;
            physio.exerciseSlider = exerciseSlider;
            physio.flowValue = flowValue;
            physio.lumenValue = lumenValue;
            physio.exerciseValue = exerciseValue;
            physio.readout = readout;
            physio.directionButton = directionBtn;
            physio.flow = flow;
            physio.wss = wss;
            physio.heart = heart;
            physio.lumenScaledTransforms = lumenScaled;

            var controllerGo2 = new GameObject("SceneInteraction");
            controllerGo2.transform.SetParent(root.transform);
            var controller = controllerGo2.AddComponent<SceneInteractionController>();
            controller.experimentTab = experimentTab;
            controller.controlsTab = controlsTab;
            controller.settingsTab = settingsTab;
            controller.resetButton = reset;
            controller.experimentPage = experiment.gameObject;
            controller.controlsPage = controls.gameObject;
            controller.settingsPage = settings.gameObject;
            controller.environment = env;
            controller.stateToggle = stateBtn;
            controller.pauseToggle = pauseBtn;
            controller.returnToLab = returnBtn;
            controller.demoButton = demoBtn;
            controller.hidePanelButton = hideBtn;
            controller.macroPhageDemo = demo;
            controller.infoBubble = bubble;

            SceneBuilder.MakePanelGrabbable(panel, panelFace, 292f);
        }

        static Slider CreateLabeledSlider(Transform parent, string name, string label,
            float y, float min, float max, float value, out TextMeshProUGUI valueText)
        {
            CreateCanvasText(parent, name + "Label", label, 26f,
                new Vector2(-245f, y), new Vector2(130f, 52f));
            var slider = CreateCanvasSlider(parent, name, new Vector2(12f, y), new Vector2(344f, 62f));
            valueText = CreateCanvasText(parent, name + "Value", "", 25f,
                new Vector2(254f, y), new Vector2(110f, 52f));
            UiStyler.StyleTitle(valueText);
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            return slider;
        }

        /// <summary>共享滑杆(SceneBuilder 任务面板设置行复用)。</summary>
        public static Slider CreateCanvasSlider(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Slider));
            root.transform.SetParent(parent, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bg = new GameObject("Background", typeof(Image));
            bg.transform.SetParent(root.transform, false);
            var brt = bg.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.24f, 0.95f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            var frt = fillArea.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 0.30f);
            frt.anchorMax = new Vector2(1f, 0.70f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.offsetMin = new Vector2(18f, 0f);
            frt.offsetMax = new Vector2(-18f, 0f);
            var fill = new GameObject("Fill", typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var flrt = fill.GetComponent<RectTransform>();
            flrt.anchorMin = Vector2.zero;
            flrt.anchorMax = Vector2.one;
            flrt.offsetMin = Vector2.zero;
            flrt.offsetMax = Vector2.zero;
            var fimg = fill.GetComponent<Image>();
            fimg.color = new Color(0.2f, 0.55f, 0.85f);
            fimg.raycastTarget = false; // 不挡射线

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            var hart = handleArea.GetComponent<RectTransform>();
            hart.anchorMin = Vector2.zero;
            hart.anchorMax = Vector2.one;
            hart.offsetMin = new Vector2(18f, 0f);
            hart.offsetMax = new Vector2(-18f, 0f);
            var handle = new GameObject("Handle", typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            var hrt = handle.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 0f);
            hrt.anchorMax = new Vector2(0f, 1f);
            hrt.pivot = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(36f, 0f);
            hrt.anchoredPosition = Vector2.zero; // Centre the thumb on its value at both ends.
            var himg = handle.GetComponent<Image>();
            himg.color = Color.white;
            himg.raycastTarget = false; // 不挡射线

            var slider = root.GetComponent<Slider>();
            slider.fillRect = flrt;
            slider.handleRect = hrt;
            slider.targetGraphic = himg;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        static InfoBubble BuildInfoBubble(GameObject root)
        {
            var bubble = new GameObject("InfoBubble");
            bubble.transform.SetParent(root.transform);
            var bubbleFace = bubble.AddComponent<FaceCamera>();
            bubbleFace.followPosition = true;
            bubbleFace.offset = new Vector3(0f, -0.35f, 1.3f); // Keep the upper controls clear.
            var canvas = bubble.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            bubble.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rect = bubble.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(640f, 460f);
            rect.localScale = Vector3.one * 0.00112f;

            var bg = new GameObject("Background", typeof(Image));
            bg.transform.SetParent(bubble.transform, false);
            bg.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 460f);
            bg.GetComponent<Image>().color = new Color(0.02f, 0.10f, 0.16f, 0.94f);
            UiStyler.StylePanelBackground(bg);

            var title = CreateCanvasText(bubble.transform, "Title", "", 34f,
                new Vector2(0f, 185f), new Vector2(580f, 56f));
            UiStyler.StyleTitle(title);
            var body = CreateCanvasText(bubble.transform, "Body", "", 26f,
                new Vector2(0f, 55f), new Vector2(590f, 190f));
            var related = CreateCanvasText(bubble.transform, "Related", "", 22f,
                new Vector2(0f, -125f), new Vector2(590f, 140f));
            related.alignment = TextAlignmentOptions.TopLeft;
            var closeBtn = CreateCanvasButton(bubble.transform, "CloseButton", "关闭",
                new Vector2(240f, 185f), new Vector2(110f, 48f));

            var info = bubble.AddComponent<InfoBubble>();
            info.Title = title;
            info.Body = body;
            info.Related = related;
            info.CloseButton = closeBtn;
            SceneBuilder.MakePanelGrabbable(bubble, bubbleFace, 252f); // P1-2
            return info;
        }

        /// <summary>共享 canvas 文本(SceneBuilder 任务面板设置行复用)。</summary>
        public static TextMeshProUGUI CreateCanvasText(Transform parent, string name, string text,
            float fontSize, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = SceneBuilder.SharedCjkFont();
            tmp.raycastTarget = false;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return tmp;
        }

        /// <summary>共享按钮(SceneBuilder 任务面板设置行复用)。</summary>
        public static Button CreateCanvasButton(Transform parent, string name, string label,
            Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.13f, 0.28f, 0.45f, 0.95f);
            UiStyler.StyleButton(go.GetComponent<Button>()); // P0-4: 9-slice 圆角
            // 高对比状态色: UGUI 默认 ColorBlock 悬停只差 4%(245/255), VR 里几乎不可见。
            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.72f, 0.72f, 0.72f);  // 常态压暗
            colors.highlightedColor = Color.white;                // 光标悬停: 明显提亮
            colors.pressedColor = new Color(0.45f, 0.45f, 0.45f); // 按下变暗确认
            colors.selectedColor = Color.white;                   // 已选项保持高亮(选择题)
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            CreateCanvasText(go.transform, "Label", label, 28f, Vector2.zero, size);
            return go.GetComponent<Button>();
        }

        static void CreateWorldLabel(Transform parent, string name, string text,
            Vector3 position, float fontSize, Vector3 euler)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(euler);
            go.AddComponent<FaceCamera>(); // 背面镜像防护
            var tmp = go.GetComponent<TextMeshPro>();
            tmp.font = SceneBuilder.SharedCjkFont();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = new Color(0.85f, 0.95f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(2.4f, 0.6f);
        }

        static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path);

        // ------------------------------------------------ Phase 5 · 任务与导师

        static void BuildQuestSystem(GameObject root, VesselEnvironment env,
            MedicalDataManifest manifest, BloodFlowController flow,
            ShearStressVisualizer wss, HeartbeatVisual heart)
        {
            SceneBuilder.SharedCjkFont();

            // 管理者
            var system = new GameObject("QuestSystem");
            system.transform.SetParent(root.transform);
            var quests = system.AddComponent<QuestManager>();
            quests.questChainSource = manifest.questChain;
            quests.environment = env;
            var score = system.AddComponent<ScoreManager>();
            var challenge = system.AddComponent<ChallengeManager>();
            challenge.challengeSource = manifest.challenge;
            challenge.score = score;

            // 导师 NPC + 气泡
            var tutorPrefab = Load<GameObject>("Assets/_Project/Prefabs/NPC/TutorNPC.prefab");
            if (tutorPrefab == null)
                throw new FileNotFoundException("TutorNPC prefab missing — build prefabs first.");
            var npc = (GameObject)PrefabUtility.InstantiatePrefab(tutorPrefab);
            npc.name = "TutorNPC";
            npc.transform.SetParent(root.transform);
            npc.transform.position = new Vector3(-1.8f, -1.35f, 6.5f); // E-30 复测反馈: 后移+贴左壁, 不挡出生点视野
            var tutor = npc.AddComponent<TutorController>();
            tutor.tutorLinesSource = manifest.tutorLines;
            // P0-2: 导师配音(AudioCatalog tutor_* 条目, 可选 — 缺 catalog 时纯文本)。
            var audioCatalog = Phase2Assets.LoadAudioCatalog();
            if (audioCatalog != null)
            {
                var voice = npc.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0.7f; // NPC 有方位感, 但不因距离全哑
                voice.volume = 1f;
                tutor.audioCatalog = audioCatalog;
                tutor.voiceSource = voice;
            }

            var bubbleRoot = new GameObject("TutorBubble");
            bubbleRoot.transform.SetParent(npc.transform, false);
            bubbleRoot.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            bubbleRoot.AddComponent<FaceCamera>();
            var bgo = new GameObject("BubbleText", typeof(TextMeshPro));
            bgo.transform.SetParent(bubbleRoot.transform, false);
            var bubble = bgo.GetComponent<TextMeshPro>();
            bubble.font = SceneBuilder.SharedCjkFont();
            bubble.fontSize = 0.32f;
            bubble.color = new Color(0.86f, 0.95f, 1f);
            bubble.alignment = TextAlignmentOptions.Center;
            bubble.GetComponent<RectTransform>().sizeDelta = new Vector2(2.1f, 1.0f);
            tutor.bubbleRoot = bubbleRoot;
            tutor.bubbleText = bubble;

            // 任务进度面板(左侧错位, 避免与中上方主面板重叠)
            var questGo = new GameObject("QuestPanel");
            questGo.transform.SetParent(root.transform);
            var questFace = questGo.AddComponent<FaceCamera>();
            questFace.followPosition = true;
            questFace.dock = FaceCamera.Dock.UpperLeft;
            questFace.offset = Vector3.forward * FaceCamera.VesselPanelDepth;
            questFace.refaceAngleDegrees = 30f;
            var qCanvas = questGo.AddComponent<Canvas>();
            qCanvas.renderMode = RenderMode.WorldSpace;
            var qRect = questGo.GetComponent<RectTransform>();
            qRect.sizeDelta = new Vector2(640f, 380f);
            qRect.localScale = Vector3.one * 0.00077f;
            var qBg = new GameObject("Background", typeof(Image));
            qBg.transform.SetParent(questGo.transform, false);
            qBg.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 380f);
            qBg.GetComponent<Image>().color = new Color(0.04f, 0.10f, 0.08f, 0.9f);
            UiStyler.StylePanelBackground(qBg);
            UiStyler.StyleTitle(CreateCanvasText(questGo.transform, "Title", "任务进度", 30f,
                new Vector2(0f, 148f), new Vector2(560f, 48f)));
            var rows = new TextMeshProUGUI[5];
            for (int i = 0; i < 5; i++)
            {
                rows[i] = CreateCanvasText(questGo.transform, $"Row{i}", "", 25f,
                    new Vector2(0f, 92f - i * 46f), new Vector2(560f, 42f));
                rows[i].alignment = TextAlignmentOptions.Left;
            }
            var scoreLine = CreateCanvasText(questGo.transform, "ScoreLine", "", 24f,
                new Vector2(0f, -146f), new Vector2(560f, 44f));
            var questPanel = questGo.AddComponent<QuestPanelUI>();
            questPanel.root = questGo;
            questPanel.rows = rows;
            questPanel.scoreLine = scoreLine;
            SceneBuilder.MakePanelGrabbable(questGo, questFace, 210f); // P1-2

            // 知识挑战面板(初始隐藏)
            var chGo = new GameObject("ChallengePanel");
            chGo.transform.SetParent(root.transform);
            var chFace = chGo.AddComponent<FaceCamera>();
            chFace.followPosition = true;
            chFace.offset = new Vector3(0f, 0.1f, 1.7f);
            var chCanvas = chGo.AddComponent<Canvas>();
            chCanvas.renderMode = RenderMode.WorldSpace;
            chGo.AddComponent<TrackedDeviceGraphicRaycaster>();
            chGo.SetActive(false);
            var chRect = chGo.GetComponent<RectTransform>();
            chRect.sizeDelta = new Vector2(780f, 560f);
            chRect.localScale = Vector3.one * 0.002f;
            var chBg = new GameObject("Background", typeof(Image));
            chBg.transform.SetParent(chGo.transform, false);
            chBg.GetComponent<RectTransform>().sizeDelta = new Vector2(780f, 560f);
            chBg.GetComponent<Image>().color = new Color(0.07f, 0.05f, 0.13f, 0.94f);
            UiStyler.StylePanelBackground(chBg);
            UiStyler.StyleTitle(CreateCanvasText(chGo.transform, "Title", "知识挑战 · Challenge", 32f,
                new Vector2(0f, 240f), new Vector2(700f, 50f)));
            var question = CreateCanvasText(chGo.transform, "Question", "", 28f,
                new Vector2(0f, 150f), new Vector2(700f, 120f));
            var options = new Button[4];
            for (int i = 0; i < 4; i++)
                options[i] = CreateCanvasButton(chGo.transform, $"Option{i}", "",
                    new Vector2(0f, 60f - i * 56f), new Vector2(660f, 46f)); // E-41: 上移让位
            var feedback = CreateCanvasText(chGo.transform, "Feedback", "", 24f,
                new Vector2(0f, -168f), new Vector2(700f, 96f)); // E-41: 下移, 顶边-120 不再撞选项4(底边-131)
            var nextBtn = CreateCanvasButton(chGo.transform, "Next", "下一题 →",
                new Vector2(0f, -248f), new Vector2(220f, 48f));
            var challengePanel = chGo.AddComponent<ChallengePanelUI>();
            challengePanel.root = chGo;
            challengePanel.questionText = question;
            challengePanel.feedbackText = feedback;
            challengePanel.optionButtons = options;
            challengePanel.nextButton = nextBtn;
            challengePanel.challenge = challenge;
            challengePanel.tutor = tutor;
            challengePanel.score = score;
            SceneBuilder.MakePanelGrabbable(chGo, chFace, 300f); // P1-2

            // 学习报告面板(初始隐藏)
            var rpGo = new GameObject("ReportPanel");
            rpGo.transform.SetParent(root.transform);
            var rpFace = rpGo.AddComponent<FaceCamera>();
            rpFace.followPosition = true;
            rpFace.offset = new Vector3(0f, 0.1f, 1.6f);
            var rpCanvas = rpGo.AddComponent<Canvas>();
            rpCanvas.renderMode = RenderMode.WorldSpace;
            rpGo.AddComponent<TrackedDeviceGraphicRaycaster>();
            rpGo.SetActive(false);
            var rpRect = rpGo.GetComponent<RectTransform>();
            rpRect.sizeDelta = new Vector2(700f, 580f);
            rpRect.localScale = Vector3.one * 0.002f;
            var rpBg = new GameObject("Background", typeof(Image));
            rpBg.transform.SetParent(rpGo.transform, false);
            rpBg.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 580f);
            rpBg.GetComponent<Image>().color = new Color(0.03f, 0.12f, 0.10f, 0.94f);
            UiStyler.StylePanelBackground(rpBg);
            UiStyler.StyleTitle(CreateCanvasText(rpGo.transform, "Title", "学习报告", 34f,
                new Vector2(0f, 250f), new Vector2(640f, 50f)));
            var questLine = CreateCanvasText(rpGo.transform, "QuestLine", "", 28f,
                new Vector2(-158f, 195f), new Vector2(300f, 46f));
            var accLine = CreateCanvasText(rpGo.transform, "AccuracyLine", "", 28f,
                new Vector2(158f, 195f), new Vector2(300f, 46f));
            var mastered = CreateCanvasText(rpGo.transform, "MasteredLine", "", 24f,
                new Vector2(0f, 35f), new Vector2(640f, 248f));
            mastered.alignment = TextAlignmentOptions.TopLeft;
            var retBtn = CreateCanvasButton(rpGo.transform, "Return", "返回实验室",
                new Vector2(-130f, -224f), new Vector2(240f, 50f));
            var restartBtn = CreateCanvasButton(rpGo.transform, "Restart", "重新探索",
                new Vector2(130f, -224f), new Vector2(240f, 50f));
            var reportPanel = rpGo.AddComponent<ReportPanelUI>();
            reportPanel.root = rpGo;
            reportPanel.questLine = questLine;
            reportPanel.accuracyLine = accLine;
            reportPanel.masteredLine = mastered;
            reportPanel.returnButton = retBtn;
            reportPanel.restartButton = restartBtn;
            SceneBuilder.MakePanelGrabbable(rpGo, rpFace, 310f); // P1-2

            // 图谱由学习报告按钮展开，随结果页共同移动。
            var graphCtl = new GameObject("KnowledgeGraph");
            graphCtl.transform.SetParent(root.transform);
            var graph = graphCtl.AddComponent<KnowledgeGraphView>();
            reportPanel.graph = graph;
            graph.environment = env;
            graph.nodeLitMaterial = Load<Material>("Assets/_Project/Art/Materials/KnowledgeNodeLit.mat");
            graph.nodeDimMaterial = Load<Material>("Assets/_Project/Art/Materials/KnowledgeNodeDim.mat");
            graph.edgeMaterial = Load<Material>("Assets/_Project/Art/Materials/KnowledgeEdge.mat");
            graph.edgeLitMaterial = Load<Material>("Assets/_Project/Art/Materials/KnowledgeEdgeLit.mat");

            // 运行时流程接线(事件订阅不可序列化)
            var flowGo = new GameObject("QuestFlow");
            flowGo.transform.SetParent(system.transform);
            var flowCtl = flowGo.AddComponent<QuestFlowController>();
            flowCtl.environment = env;
            flowCtl.quests = quests;
            flowCtl.score = score;
            flowCtl.challenge = challenge;
            flowCtl.tutor = tutor;
            flowCtl.questPanel = questPanel;
            flowCtl.challengePanel = challengePanel;
            flowCtl.reportPanel = reportPanel;
            flowCtl.arteryPanel = GameObject.Find("ArteryPanel");
            flowCtl.infoBubble = root.GetComponentInChildren<Medical.InfoBubble>(true); // E-38: 挑战/报告开始时收起知识面板

            // 面板热键: 键盘 M/N/B + 手柄 primary/secondary/摇杆下压(E-36: 此前误绑导师气泡)
            var infoBubbleForHotkey = root.GetComponentInChildren<Medical.InfoBubble>(true);
            var hotGo = new GameObject("PanelHotkeys");
            hotGo.transform.SetParent(system.transform);
            var hotkeys = hotGo.AddComponent<PanelHotkeys>();
            hotkeys.bindings = new[]
            {
                new PanelHotkeys.Binding { key = Key.M, xrButton = "primaryButton", panel = flowCtl.arteryPanel },
                new PanelHotkeys.Binding { key = Key.N, xrButton = "secondaryButton", panel = questGo },
                new PanelHotkeys.Binding { key = Key.B, xrButton = "primary2DAxisClick",
                    panel = infoBubbleForHotkey != null ? infoBubbleForHotkey.gameObject : null },
            };
            Debug.Log("[Phase2] Quest system built: tutor + quest panel + challenge + report.");
        }
    }
}
