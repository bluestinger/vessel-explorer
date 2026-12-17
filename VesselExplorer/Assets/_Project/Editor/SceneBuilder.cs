using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using TMPro;
using VesselExplorer.Core;
using VesselExplorer.Medical;

namespace VesselExplorer.EditorTools
{
    /// <summary>
    /// Programmatically builds the Phase 1 scenes, materials and prefabs so the
    /// whole project is reproducible from CLI (no manual editor steps).
    /// XRI 3 locomotion recipe follows the package docs
    /// (create-scene-with-locomotion.md): LocomotionMediator +
    /// TeleportationProvider on the rig, TeleportationArea on the floor,
    /// InputActionManager enabling the XRI Default Input Actions asset.
    /// </summary>
    public static class SceneBuilder
    {
        const string k_ScenesRoot = "Assets/_Project/Scenes";
        const string k_MaterialsRoot = "Assets/_Project/Art/Materials";
        const string k_PrefabsRoot = "Assets/_Project/Prefabs/Medical";
        const string k_SampleRoot = "Assets/Samples/XR Interaction Toolkit/3.3.2";
        const string k_InputActionsPath = k_SampleRoot + "/Starter Assets/XRI Default Input Actions.inputactions";
        const string k_RigPrefabPath = k_SampleRoot + "/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const string k_SimulatorPrefabPath = k_SampleRoot + "/XR Interaction Simulator/XR Interaction Simulator.prefab";

        // ---------------------------------------------------------------- TMP

        public static bool EnsureTmpEssentials()
        {
            if (SafeDefaultFontAsset() != null) return true;
            Debug.Log("[Phase1] Importing TMP essentials...");
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
            if (SafeDefaultFontAsset() == null)
                Debug.LogError("[Phase1] TMP default font asset still missing after import.");
            return SafeDefaultFontAsset() != null;
        }

        // TMP_Settings.defaultFontAsset getter NREs when the settings asset is
        // absent (ugui 2.0 does not null-check), so probe defensively.
        static TMP_FontAsset SafeDefaultFontAsset()
        {
            try
            {
                return TMP_Settings.defaultFontAsset;
            }
            catch (NullReferenceException)
            {
                return null;
            }
        }

        static void RequireTmp()
        {
            if (SafeDefaultFontAsset() == null)
                throw new InvalidOperationException("TMP essentials missing — run EnsureTmpEssentials first.");
        }

        // ------------------------------------------------------------ Materials

        public static void BuildMaterials()
        {
            Directory.CreateDirectory(k_MaterialsRoot);
            CreateMaterial("Floor", new Color(0.55f, 0.55f, 0.58f), 0.15f);
            CreateMaterial("Wall", new Color(0.32f, 0.36f, 0.42f), 0.10f);
            CreateMaterial("InteractableCube", new Color(0.15f, 0.55f, 0.85f), 0.40f);
            AssetDatabase.SaveAssets();
        }

        static void CreateMaterial(string name, Color color, float smoothness)
        {
            var path = $"{k_MaterialsRoot}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            bool room = name == "Floor" || name == "Wall";
            var shader = Shader.Find(room ? "Custom/LabSurface" : "Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Missing shader for " + name);
            var mat = new Material(shader);
            if (!room)
            {
                mat.color = color;
                mat.SetFloat("_Smoothness", smoothness);
            }
            AssetDatabase.CreateAsset(mat, path);
        }

        static Material LoadMat(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{k_MaterialsRoot}/{name}.mat");

        // --------------------------------------------------------------- Prefab

        public static void BuildInteractableCubePrefab()
        {
            Directory.CreateDirectory(k_PrefabsRoot);
            const string path = k_PrefabsRoot + "/InteractableCube.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                Debug.Log("[Phase1] InteractableCube prefab already exists.");
                return;
            }

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "InteractableCube";
            cube.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
            cube.GetComponent<Renderer>().sharedMaterial = LoadMat("InteractableCube");
            var body = cube.AddComponent<Rigidbody>();
            body.useGravity = true;
            cube.AddComponent<XRGrabInteractable>();

            PrefabUtility.SaveAsPrefabAsset(cube, path);
            UnityEngine.Object.DestroyImmediate(cube);
            Debug.Log("[Phase1] InteractableCube prefab saved.");
        }

        // ------------------------------------------------- CJK font (中文渲染)

        const string k_CjkFontAssetPath = "Assets/_Project/Art/Fonts/CJKDynamic.asset";

        // LiberationSans SDF has no CJK glyphs — TMP Chinese text renders as tofu
        // unless a CJK font is used. Editor/demo uses the macOS system font;
        // the APK (Phase 6) must bundle a redistributable font (e.g. Noto Sans SC).
        static readonly string[] k_CjkOsFontSources =
        {
            "/System/Library/Fonts/Supplemental/Arial Unicode.ttf",
            "Arial Unicode MS",
            "PingFang SC",
            "Songti SC",
        };

        public static bool BuildCjkFontAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_CjkFontAssetPath);
            if (existing == null)
            {
                Directory.CreateDirectory("Assets/_Project/Art/Fonts");

                // FontEngine.LoadFontFace can reject OS-font objects outright even
                // when the face is valid; importing a project copy of the TTF
                // (Include Font Data is on by default) is the reliable path. Try
                // each candidate until one builds AND actually covers a CJK glyph.
                TMP_FontAsset fontAsset = null;
                foreach (var source in k_CjkOsFontSources)
                {
                    Font font;
                    if (File.Exists(source))
                    {
                        const string importedTtfPath = "Assets/_Project/Art/Fonts/SourceCJK.ttf";
                        if (AssetDatabase.LoadAssetAtPath<Font>(importedTtfPath) == null)
                        {
                            File.Copy(source, importedTtfPath, true);
                            AssetDatabase.ImportAsset(importedTtfPath);
                        }
                        font = AssetDatabase.LoadAssetAtPath<Font>(importedTtfPath);
                    }
                    else
                    {
                        font = Font.CreateDynamicFontFromOSFont(source, 90);
                    }
                    if (font == null) continue;

                    var candidate = TMP_FontAsset.CreateFontAsset(font);
                    if (candidate == null) continue;
                    if (!candidate.TryAddCharacters("中")) continue; // must cover CJK

                    fontAsset = candidate;
                    fontAsset.name = "CJKDynamic";
                    AssetDatabase.CreateAsset(fontAsset, k_CjkFontAssetPath);
                    // CreateFontAsset's atlas Texture2D and material are runtime
                    // objects — persist them as sub-assets or references dangle
                    // after reload (UnassignedReferenceException on m_AtlasTextures).
                    var atlasTexture = fontAsset.atlasTextures is { Length: > 0 } ? fontAsset.atlasTextures[0] : null;
                    if (atlasTexture != null) AssetDatabase.AddObjectToAsset(atlasTexture, fontAsset);
                    if (fontAsset.material != null) AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[Phase1] CJK font asset created from: {source}");
                    break;
                }
                if (fontAsset == null)
                {
                    Debug.LogError("[Phase1] No CJK font could be loaded into TMP — Chinese text will stay garbled.");
                    return false;
                }
            }

            TMP_Settings.defaultFontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_CjkFontAssetPath);
            AssetDatabase.SaveAssets();
            return true;
        }

        static TMP_FontAsset LoadCjkFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_CjkFontAssetPath);
            if (font == null)
                throw new InvalidOperationException("CJK font asset missing — run BuildCjkFontAsset first.");
            return font;
        }

        /// <summary>Shared TMP font (CJK) for Phase 2 scene builders.</summary>
        public static TMP_FontAsset SharedCjkFont() => LoadCjkFont();

        /// <summary>
        /// Instantiates the Starter Assets XR rig with the XRI 3 locomotion stack
        /// (LocomotionMediator + TeleportationProvider) and the XRI input actions
        /// enabled. Shared by Phase 1 and Phase 2 scene builders.
        /// </summary>
        public static GameObject InstantiateXrRig(Vector3 position)
        {
            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_RigPrefabPath);
            if (rigPrefab == null)
                throw new FileNotFoundException("Starter Assets rig prefab missing: " + k_RigPrefabPath);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.name = "XRRig";
            rig.transform.position = position;
            if (rig.GetComponent<XROrigin>() == null)
                throw new InvalidOperationException("Rig prefab has no XROrigin");
            if (rig.GetComponent<LocomotionMediator>() == null)
                rig.AddComponent<LocomotionMediator>(); // RequireComponent pulls XRBodyTransformer.
            if (rig.GetComponent<TeleportationProvider>() == null)
                rig.AddComponent<TeleportationProvider>();

            var iam = rig.GetComponentInChildren<InputActionManager>() ?? rig.AddComponent<InputActionManager>();
            var actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(k_InputActionsPath);
            if (actionsAsset == null)
                throw new FileNotFoundException("XRI Default Input Actions missing: " + k_InputActionsPath);
            iam.actionAssets = new List<InputActionAsset> { actionsAsset };
            return rig;
        }

        /// <summary>Shared XR interaction manager + UI event system for XR scenes.</summary>
        public static void EnsureInteractionManagerAndEventSystem()
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
            WireXriUiActions(esGo.GetComponent<XRUIInputModule>());
            new GameObject("XR Interaction Manager", typeof(XRInteractionManager));
        }

        /// <summary>
        /// 裸 XRUIInputModule 没有任何 UI 输入动作引用 → T(UI Press)点不动面板按钮。
        /// 把 XRI Default Input Actions 的 XRI UI map 逐动作显式接线
        /// (动作的启用由 rig 上的 InputActionManager 负责)。
        /// </summary>
        static void WireXriUiActions(XRUIInputModule uiModule)
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(k_InputActionsPath);
            if (asset == null)
                throw new FileNotFoundException("XRI Default Input Actions missing: " + k_InputActionsPath);
            var ui = asset.actionMaps.First(m => m.name == "XRI UI");

            InputActionReference Ref(string actionName)
            {
                var action = ui.FindAction(actionName, throwIfNotFound: true);
                return InputActionReference.Create(action);
            }

            uiModule.pointAction = Ref("Point");
            uiModule.leftClickAction = Ref("Click");
            uiModule.middleClickAction = Ref("MiddleClick");
            uiModule.rightClickAction = Ref("RightClick");
            uiModule.scrollWheelAction = Ref("ScrollWheel");
            uiModule.navigateAction = Ref("Navigate");
            uiModule.submitAction = Ref("Submit");
            uiModule.cancelAction = Ref("Cancel");
        }

        /// <summary>XR Interaction Simulator instance with reduced rotate sensitivity.</summary>
        public static GameObject InstantiateInteractionSimulator()
        {
            var simPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_SimulatorPrefabPath);
            if (simPrefab == null)
            {
                Debug.LogWarning("[Phase1] XR Interaction Simulator prefab not found — editor sim unavailable.");
                return null;
            }
            var sim = (GameObject)PrefabUtility.InstantiatePrefab(simPrefab);
            // ⚠️ XRI 3.3.2 的 prefab 装的是新类 XRInteractionSimulator(不是旧 XRDeviceSimulator),
            // 旋转灵敏度字段也不同(rotateX/Y/scrollSensitivity)。此前调旧字段全部无效(根因 E-28)。
            var simulator = sim.GetComponentInChildren<XRInteractionSimulator>();
            if (simulator != null)
            {
                // 数值与「rotateX/Y 字段名和实际轴相反」的陷阱统一维护在 EditorSimulatorPreset(E-34)。
                EditorSimulatorPreset.ApplyTo(simulator);
            }
            else
            {
                Debug.LogWarning("[Phase1] XRInteractionSimulator component not found in prefab.");
            }
            // P0-7: 模拟器只属于编辑器 Play — 真机构建里整棵实例禁用(SimulatorDeviceGuard)。
            sim.AddComponent<SimulatorDeviceGuard>();
            return sim;
        }

        // --------------------------------------------------------------- Scenes

        public static void BuildBootstrapScene()
        {
            RequireTmp();
            Directory.CreateDirectory(k_ScenesRoot);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateDirectionalLight();

            var cameraGo = new GameObject("Main Camera", typeof(Camera));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 1.6f, -3.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 1.4f, 0f));

            // P0-1: Screen Space Overlay 在 VR 双目里不渲染(真机首屏黑屏隐患)→ World Space。
            var canvasGo = new GameObject("EntryCanvas", typeof(Canvas));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(900f, 500f);
            // E-24: Canvas 把 Transform 替换为 RectTransform(x/y 归零)→ 位置必须在 Canvas 之后设置。
            canvasGo.transform.SetPositionAndRotation(
                new Vector3(0f, 1.5f, -1.5f), Quaternion.Euler(0f, 180f, 0f));
            canvasGo.transform.localScale = Vector3.one * 0.0022f; // ≈2.0m × 1.1m @2m 视距

            var bgGo = new GameObject("Background", typeof(Image));
            bgGo.transform.SetParent(canvasGo.transform, false);
            bgGo.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 500f);
            bgGo.GetComponent<Image>().color = new Color(0.04f, 0.07f, 0.12f, 0.97f);
            UiStyler.StylePanelBackground(bgGo);

            var textGo = new GameObject("InstructionText", typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvasGo.transform, false);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.font = LoadCjkFont();
            text.text = "血管探险 · Vessel Explorer\n\n按任意键 / 手柄任意按钮 进入医学实验室";
            text.fontSize = 48f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            Stretch(textGo.GetComponent<RectTransform>());

            var systemsGo = new GameObject("Systems");
            systemsGo.AddComponent<BootstrapLauncher>();

            EnsureScenePostProcessing();

            EditorSceneManager.SaveScene(scene, k_ScenesRoot + "/Bootstrap.unity");
            Debug.Log("[Phase1] Bootstrap scene built.");
        }

        public static void BuildMedicalLabScene()
        {
            RequireTmp();
            Directory.CreateDirectory(k_ScenesRoot);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateDirectionalLight();

            // Floor: 50m x 50m, teleportable everywhere (demo.md 场景 0 传送移动).
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "LabFloor";
            floor.transform.localScale = new Vector3(5f, 1f, 5f);
            floor.GetComponent<Renderer>().sharedMaterial = LoadMat("Floor");
            // Keep a single solid collider for both the XR controller and teleport rays.
            UnityEngine.Object.DestroyImmediate(floor.GetComponent<MeshCollider>());
            var slab = floor.AddComponent<BoxCollider>();
            slab.size = new Vector3(10f, 0.5f, 10f);
            slab.center = new Vector3(0f, -0.25f, 0f);
            floor.AddComponent<TeleportationArea>();
            floor.AddComponent<LabEyeHeight>();

            BuildWall("WallNorth", new Vector3(0f, 1.5f, 25f), new Vector3(50f, 3f, 0.4f));
            BuildWall("WallSouth", new Vector3(0f, 1.5f, -25f), new Vector3(50f, 3f, 0.4f));
            BuildWall("WallEast", new Vector3(25f, 1.5f, 0f), new Vector3(0.4f, 3f, 50f));
            BuildWall("WallWest", new Vector3(-25f, 1.5f, 0f), new Vector3(0.4f, 3f, 50f));

            // XR interaction manager + UI event system (shared helpers).
            EnsureInteractionManagerAndEventSystem();

            // XR rig from Starter Assets + XRI 3 locomotion stack.
            InstantiateXrRig(Vector3.zero);

            BuildTaskPanel(slab);

            // Phase 2 entrance: portal into the vessel micro world.
            BuildArteryEntrance();

            // Grab interactable sample object.
            var cubePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_PrefabsRoot + "/InteractableCube.prefab");
            if (cubePrefab == null)
                throw new FileNotFoundException("InteractableCube prefab missing — build prefab first.");
            var cube = (GameObject)PrefabUtility.InstantiatePrefab(cubePrefab);
            // Leave the controls unobstructed. Physics starts on the first deliberate release.
            cube.transform.position = new Vector3(0.56f, 1.2f, 1.5f);
            var cubeBody = cube.GetComponent<Rigidbody>();
            var cubeGrab = cube.GetComponent<XRGrabInteractable>();
            cubeBody.useGravity = false;
            cubeGrab.forceGravityOnDetach = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(cubeBody);
            PrefabUtility.RecordPrefabInstancePropertyModifications(cubeGrab);

            // XR Interaction Simulator (sensitivity preset inside the helper).
            InstantiateInteractionSimulator();

            // P0 打磨: 后处理 + 音频 + 震动(共享 helper, VMW builder 同用)。
            EnsureScenePostProcessing();
            EnsureAudioAndHaptics(Phase2Assets.LoadAudioCatalog());

            EditorSceneManager.SaveScene(scene, k_ScenesRoot + "/MedicalLab.unity");
            Debug.Log("[Phase1] MedicalLab scene built.");
        }

        static void CreateDirectionalLight()
        {
            var light = new GameObject("Directional Light", typeof(Light));
            var l = light.GetComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.0f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void BuildWall(string name, Vector3 position, Vector3 size)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = position;
            wall.transform.localScale = size;
            wall.GetComponent<Renderer>().sharedMaterial = LoadMat("Wall");
        }

        /// <summary>
        /// P1-2: 面板可抓取(评分线「多窗口」)—— XRGrabInteractable 挂面板根,
        /// 顶部发光把手球是唯一子碰撞体; Grip 抓把手拖动面板, 抓走后停在新位置
        /// (billboard 朝向仍由 FaceCamera 维持)。
        /// </summary>
        public static void MakePanelGrabbable(GameObject panel, FaceCamera face, float topOffsetPx)
        {
            var grab = panel.AddComponent<XRGrabInteractable>();
            grab.movementType = XRGrabInteractable.MovementType.Instantaneous;
            PanelHandle.Configure(grab);
            grab.smoothPosition = true;
            grab.smoothPositionAmount = 8f;
            grab.tightenPosition = 0.4f;

            var handle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            handle.name = "GrabHandle";
            handle.transform.SetParent(panel.transform, false);
            handle.transform.localPosition = new Vector3(0f, topOffsetPx, 0f);
            handle.transform.localScale = new Vector3(26f, 26f, 26f); // canvas 像素系 → 世界 ≈5cm
            var portalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/ArteryPortal.mat");
            if (portalMat != null) handle.GetComponent<MeshRenderer>().sharedMaterial = portalMat;

            var ph = panel.AddComponent<PanelHandle>();
            ph.face = face;
        }

        static void BuildTaskPanel(BoxCollider floor)
        {
            var panel = new GameObject("TaskPanel");
            var panelFace = panel.AddComponent<FaceCamera>(); // 从任何角度都正面可读(否则背面镜像)
            // Align after XR tracking resolves the eye height. PanelHandle stops following on grip.
            panelFace.followPosition = true;
            panelFace.followFloor = floor;
            panelFace.offset = new Vector3(-0.5f, 0.12f, 2.5f);
            panelFace.refaceAngleDegrees = 60f; // Keep the right-hand portal clear when looking at it.

            var canvas = panel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            panel.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(600f, 300f);
            rect.localScale = Vector3.one * 0.003f; // 1.8m x 0.9m panel.
            // ⚠️ Canvas 会把 Transform 替换为 RectTransform(x/y 被重置)— 位置必须在 Canvas 之后设置。
            panel.transform.position = Vector3.up * 1.6f + panelFace.offset;
            panel.transform.rotation = Quaternion.identity;

            var bg = new GameObject("Background", typeof(Image));
            bg.transform.SetParent(panel.transform, false);
            bg.GetComponent<RectTransform>().sizeDelta = new Vector2(600f, 300f);
            bg.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.14f, 0.92f);
            UiStyler.StylePanelBackground(bg);

            var body = new GameObject("TaskText", typeof(TextMeshProUGUI));
            body.transform.SetParent(panel.transform, false);
            var tmp = body.GetComponent<TextMeshProUGUI>();
            tmp.font = LoadCjkFont();
            // P1-3 引导文案: 手柄键位 + 抓取把手。
            tmp.text = "血管探险 · 操作指引\n扳机  点击按钮或拖动滑杆\n握把  选中入口、抓取物体或传送\n抓住顶部小球移动面板，松手固定";
            tmp.fontSize = 24f;
            tmp.raycastTarget = false;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            var bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMin = new Vector2(30f, 84f); // 底部留出设置行
            bodyRect.offsetMax = new Vector2(-30f, -20f);

            // P1-3 设置行: 音量 + 退出。
            VesselMicroWorldBuilder.CreateCanvasText(panel.transform, "VolumeLabel", "音量", 24f,
                new Vector2(-246f, -108f), new Vector2(70f, 44f));
            var volumeSlider = VesselMicroWorldBuilder.CreateCanvasSlider(
                panel.transform, "VolumeSlider", new Vector2(-95f, -108f), new Vector2(230f, 44f));
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            var quitButton = VesselMicroWorldBuilder.CreateCanvasButton(
                panel.transform, "QuitButton", "退出应用", new Vector2(178f, -108f), new Vector2(180f, 46f));
            var ctlGo = new GameObject("Settings");
            ctlGo.transform.SetParent(panel.transform, false);
            var ctl = ctlGo.AddComponent<SettingsController>();
            ctl.volumeSlider = volumeSlider;
            ctl.quitButton = quitButton;

            MakePanelGrabbable(panel, panelFace, 172f);
            var grab = panel.GetComponent<XRGrabInteractable>();
            grab.useDynamicAttach = true; // Preserve the distance from the handle to the panel centre.
            grab.trackRotation = false;   // FaceCamera owns yaw. The controller cannot tip the canvas.
            grab.trackScale = false;

            var toggleGo = new GameObject("TaskPanelToggle");
            var toggle = toggleGo.AddComponent<TaskPanelToggle>();
            toggle.panel = panel;
        }

            /// <summary>
        /// P0-3: 场景全局后处理 Volume + 所有相机启用 URP 后处理(默认每相机关闭)。
        /// Profile 资产缺失时仅告警不失败。
        /// </summary>
        public static void EnsureScenePostProcessing()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(
                "Assets/_Project/Art/PostProcessing/VesselVolumeProfile.asset");
            if (profile == null)
            {
                Debug.LogWarning("[Phase1] Volume profile missing — run Phase2Assets.EnsurePostProcessProfile.");
                return;
            }
            var go = new GameObject("GlobalVolume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
            foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        /// <summary>
        /// 仅在交互事件发生时播放音效并提供触觉反馈。场景空闲时不播放循环底噪。
        /// catalog 缺失时仅告警 — 音频管线整体可选。
        /// </summary>
        public static void EnsureAudioAndHaptics(AudioCatalog catalog)
        {
            if (catalog != null)
                new GameObject("SfxPlayer").AddComponent<SfxPlayer>().catalog = catalog;
            else
                Debug.LogWarning("[Phase1] AudioCatalog missing — SFX disabled this scene.");
            new GameObject("HapticsFeedback").AddComponent<HapticsFeedback>();
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void BuildArteryEntrance()
        {
            var portal = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            portal.name = "ArteryEntrance";
            portal.transform.position = new Vector3(2.3f, 1.2f, 2.8f);
            portal.transform.rotation = Quaternion.Euler(90f, -35f, 0f);
            portal.transform.localScale = new Vector3(0.8f, 0.55f, 0.8f);
            var portalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/ArteryPortal.mat");
            if (portalMat != null) portal.GetComponent<Renderer>().sharedMaterial = portalMat;
            portal.AddComponent<ScenePortal>().destination = ScenePortal.Destination.VesselMicroWorld;

            var labelGo = new GameObject("ArteryEntranceLabel", typeof(TextMeshPro));
            labelGo.transform.SetParent(portal.transform.parent);
            labelGo.transform.position = new Vector3(2.0f, 2.1f, 2.3f);
            labelGo.transform.rotation = Quaternion.Euler(0f, -140f, 0f);
            labelGo.AddComponent<FaceCamera>();
            var tmp = labelGo.GetComponent<TextMeshPro>();
            tmp.font = SharedCjkFont();
            tmp.text = "进入血管世界";
            tmp.fontSize = 0.35f;
            tmp.color = new Color(0.75f, 0.95f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            labelGo.GetComponent<RectTransform>().sizeDelta = new Vector2(2.2f, 0.5f);
        }

        // ------------------------------------------------------- Build settings

        public static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(k_ScenesRoot + "/Bootstrap.unity", true),
                new EditorBuildSettingsScene(k_ScenesRoot + "/MedicalLab.unity", true),
            };
            // Phase 2 scene joins the build once its assets exist.
            var arteryScene = k_ScenesRoot + "/VesselMicroWorld.unity";
            if (File.Exists(arteryScene))
                scenes.Add(new EditorBuildSettingsScene(arteryScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[Phase1] Build settings scenes: {EditorBuildSettings.scenes.Length}");
        }
    }
}
