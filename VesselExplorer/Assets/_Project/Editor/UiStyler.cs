using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace VesselExplorer.EditorTools
{
    /// <summary>
    /// P0-4 UI 皮肤: 9-slice 圆角底板/按钮 + 标题强调色。资产由
    /// Phase2Assets.EnsureUISprites 程序化生成; sprite 缺失时静默跳过(回退纯色)。
    /// </summary>
    public static class UiStyler
    {
        public static readonly Color TitleAccent = new Color(0.55f, 0.85f, 1f);

        public static Sprite PanelSprite() =>
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/ui_panel.png");

        public static Sprite ButtonSprite() =>
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/ui_button.png");

        public static void StylePanelBackground(GameObject backgroundGo)
        {
            var img = backgroundGo.GetComponent<Image>();
            var sprite = PanelSprite();
            if (img == null || sprite == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        public static void StyleButton(Button button)
        {
            var img = button.GetComponent<Image>();
            var sprite = ButtonSprite();
            if (img == null || sprite == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        public static void StyleTitle(TMP_Text title)
        {
            if (title != null) title.color = TitleAccent;
        }
    }
}
