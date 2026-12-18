using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VesselExplorer.Gameplay;

namespace VesselExplorer.Core
{
    /// <summary>Apply the same world-space styling to saved scenes and editor-generated scenes.</summary>
    static class ScenePresentation
    {
        static readonly Color32 Panel = new Color32(12, 32, 48, 252);
        static readonly Color32 Surface = new Color32(26, 57, 76, 255);
        static readonly Color32 Ink = new Color32(238, 248, 255, 255);
        static readonly Color32 Accent = new Color32(98, 232, 208, 255);
        static readonly Color32 Rule = new Color32(52, 87, 104, 255);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Style;
            SceneManager.sceneLoaded += Style;
        }

        static void Style(Scene scene, LoadSceneMode _)
        {
            if (scene.name == SceneNames.Bootstrap)
            {
                var canvas = GameObject.Find("EntryCanvas")?.transform;
                if (canvas == null) return;
                canvas.Find("Background").GetComponent<Image>().color = Panel;
                var heading = canvas.Find("InstructionText").GetComponent<TMP_Text>();
                heading.richText = true;
                heading.text = "<size=27><color=#62E8D0>V E S S E L    E X P L O R E R</color></size>\n" +
                               "<size=72><b>血管探险</b></size>\n\n<size=34>按任意键或手柄按钮进入实验室</size>";
                return;
            }
            if (scene.name == SceneNames.MedicalLab)
            {
                var panel = GameObject.Find("TaskPanel")?.transform;
                if (panel != null) StylePanel(panel);
                StylePracticeCube();
                StyleRoom();
                return;
            }
            if (scene.name != SceneNames.VesselMicroWorld) return;
            var root = GameObject.Find("VesselEnvironment");
            if (root == null) return;
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                StylePanel(canvas.transform);
        }

        static void Position(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
        }

        static Image Strip(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            Position(image.rectTransform, x, y, w, h);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void StylePanel(Transform panel)
        {
            var bg = panel.Find("Background")?.GetComponent<Image>();
            if (bg == null) return;
            bg.color = Panel;
            var title = panel.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.color = Ink;
                title.fontStyle |= FontStyles.Bold;
            }
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
            {
                if (button.image == null) continue;
                // SceneInteractionController assigns the active tab color in Awake.
                if (!button.name.EndsWith("Tab", System.StringComparison.Ordinal))
                    button.image.color = button.name == "QuitButton" ? new Color32(128, 49, 64, 255)
                        : button.name == "PhagocytosisDemo" || button.name == "Next" || button.name == "ResetButton" ? new Color32(13, 118, 118, 255)
                        : new Color32(36, 78, 101, 255);
                var colors = button.colors;
                colors.colorMultiplier = 1.32f;
                colors.normalColor = colors.selectedColor = new Color(0.76f, 0.76f, 0.76f);
                colors.highlightedColor = new Color(0.9f, 1f, 1f);
                colors.pressedColor = new Color(0.50f, 0.58f, 0.62f);
                colors.fadeDuration = 0.09f;
                button.colors = colors;
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = Ink;
            }
            foreach (var slider in panel.GetComponentsInChildren<Slider>(true))
            {
                var track = slider.transform.Find("Background")?.GetComponent<Image>();
                if (track == null || slider.fillRect == null || slider.handleRect == null) continue;
                // Retain the full-height background as the XR hit target.
                track.color = Surface;
                track.sprite = bg.sprite;
                track.type = Image.Type.Sliced;
                var fillArea = (RectTransform)slider.fillRect.parent;
                fillArea.anchorMin = new Vector2(0f, 0.41f);
                fillArea.anchorMax = new Vector2(1f, 0.59f);
                var rail = Strip(slider.transform, "Rail", 0f, 0f, slider.GetComponent<RectTransform>().sizeDelta.x-36f,
                    7f, new Color32(70, 103, 121, 255));
                rail.transform.SetSiblingIndex(1);
                slider.fillRect.GetComponent<Image>().color = Accent;
                var thumb = slider.handleRect.GetComponent<Image>();
                thumb.sprite = bg.sprite;
                thumb.type = Image.Type.Sliced;
                thumb.color = Ink;
            }
            switch (panel.name)
            {
                case "TaskPanel":
                    Instructions(panel, bg.sprite);
                    break;
                case "ArteryPanel":
                    Strip(panel, "HeaderAccent", -313, 220, 6, 29, Accent);
                    Position(title.rectTransform, -101, 220, 386, 54);
                    var readout = panel.Find("ExperimentPage/Readout").GetComponent<TMP_Text>();
                    readout.color = Ink;
                    readout.fontSize = 22f;
                    Strip(readout.transform.parent,"ReadoutDivider",0,-69,606,2,Rule);
                    break;
                case "QuestPanel":
                    title.alignment = TextAlignmentOptions.Left;
                    var progress = panel.GetComponent<QuestPanelUI>();
                    var rail = Strip(panel, "ProgressTrack", 0, 118, 560, 5, Rule);
                    var bar = Strip(rail.transform, "Completion", 0, 0, 0, 5, Accent);
                    var rect = bar.rectTransform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
                    rect.anchoredPosition = Vector2.zero;
                    progress.progressBar = rect;
                    break;
                case "InfoBubble":
                    Position(title.rectTransform, -62, 185, 450, 56);
                    title.alignment = TextAlignmentOptions.Left;
                    title.enableAutoSizing = true;
                    title.fontSizeMin = 21f;
                    title.fontSizeMax = 30f;
                    break;
                case "ReportPanel":
                    Strip(panel, "ScoreDivider", 0f, 188f, 640f, 2f, Rule);
                    break;
            }
        }

        static void Instructions(Transform panel, Sprite sprite)
        {
            var heading = panel.Find("TaskText").GetComponent<TextMeshProUGUI>();
            Position(heading.rectTransform, -128, 108, 252, 48);
            heading.text = "血管探险";
            heading.color = Ink;
            heading.fontSize = 32f;
            heading.fontStyle = FontStyles.Bold;
            heading.alignment = TextAlignmentOptions.Left;
            Strip(panel, "HeadingMark", -269, 108, 6, 29, Accent);
            Strip(panel, "HeaderDivider", 0, 77, 544, 2, Rule);
            Strip(panel, "FooterDivider", 0, -79, 544, 2, Rule);
            void Label(string name, string text, float x, float y, float w, Color color, TextAlignmentOptions align)
            {
                var label = new GameObject(name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                label.transform.SetParent(panel,false);
                Position(label.rectTransform,x,y,w,40);
                label.font = heading.font;
                label.fontSize = 23;
                label.text = text;
                label.color = color;
                label.alignment = align;
                label.raycastTarget = false;
            }
            Label("GuideTitle","操作指引",184,107,170,Accent,TextAlignmentOptions.Right);
            void Row(string name, string key, string action, float y)
            {
                var badge = Strip(panel,name+"Badge",-221,y,100,38,new Color32(15,68,78,255));
                badge.sprite = sprite;
                badge.type = Image.Type.Sliced;
                Label(name+"Key",key,-221,y,98,Accent,TextAlignmentOptions.Center);
                Label(name+"Hint",action,62,y,414,Ink,TextAlignmentOptions.Left);
            }
            Row("Trigger","扳机","点击按钮，按住拖动滑杆",49);
            Row("Grip","握把","选红圈进入，或拖方块到红圈",-1);
            Row("Handle","面板","拖动顶部小球，松手固定",-51);
            Position((RectTransform)panel.Find("VolumeLabel"),-240,-112,68,44);
            Position((RectTransform)panel.Find("VolumeSlider"),-76,-112,220,44);
            Position((RectTransform)panel.Find("QuitButton"),183,-112,178,46);
        }

        static void StylePracticeCube()
        {
            var grab = GameObject.Find("InteractableCube")?.GetComponent<XRGrabInteractable>();
            if (grab == null || !grab.TryGetComponent<MeshRenderer>(out var renderer)) return;
            // For a distant ray, keep the point of contact at its original distance.
            grab.farAttachMode = InteractableFarAttachMode.Far;
            grab.useDynamicAttach = true;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            var normal = renderer.sharedMaterial.GetColor("_BaseColor");
            void Paint(Color color)
            {
                block.SetColor("_BaseColor", color);
                renderer.SetPropertyBlock(block);
            }
            void Hover(bool hovered)
            {
                if (!grab.isSelected) Paint(hovered ? (Color)Accent : normal);
            }
            grab.firstHoverEntered.AddListener(_ => Hover(true));
            grab.lastHoverExited.AddListener(_ => Hover(false));
            grab.firstSelectEntered.AddListener(_ =>
            {
                Paint(new Color32(255, 175, 48, 255));
                Debug.Log("[LabCube] selected");
            });
            grab.lastSelectExited.AddListener(_ =>
            {
                Hover(grab.isHovered);
                Debug.Log("[LabCube] released");
            });
        }

        static void StyleRoom()
        {
            var camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(12,32,48,255);
            }
            var portal = GameObject.Find("ArteryEntrance");
            var floor = GameObject.Find("LabFloor");
            if (portal == null || floor == null) return;
            var renderer = portal.GetComponent<MeshRenderer>();
            var material = floor.GetComponent<MeshRenderer>().sharedMaterial;
            if (material == null || !material.HasProperty("_Portal")) return;
            portal.transform.SetPositionAndRotation(new Vector3(1.36f,1.50f,2.76f),Quaternion.Euler(90f,26f,0f));
            portal.transform.localScale = new Vector3(0.92f,0.47f,0.92f);
            renderer.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            block.SetFloat("_Portal",1f);
            void Highlight(float amount)
            {
                block.SetFloat("_Hover", amount);
                renderer.SetPropertyBlock(block);
            }
            Highlight(0);
            var enter = portal.GetComponent<XRSimpleInteractable>();
            if (enter != null)
            {
                enter.hoverEntered.AddListener(_ => Highlight(1));
                enter.hoverExited.AddListener(_ => Highlight(0));
            }
            var label = GameObject.Find("ArteryEntranceLabel")?.GetComponent<TMP_Text>();
            if (label != null)
            {
                label.transform.position = new Vector3(1.36f,2.12f,2.76f);
                label.fontSize = 1.18f;
                label.color = Accent;
            }
        }
    }
}
