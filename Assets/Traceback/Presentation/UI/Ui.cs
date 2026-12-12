using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // Factory helpers shared by every screen.
    public static class Ui
    {
        public static RectTransform Rect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Anchor(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static Image Panel(string name, RectTransform parent, Color color)
        {
            RectTransform rt = Rect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = Neon.Rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        public static TMP_Text Label(string name, RectTransform parent, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            RectTransform rt = Rect(name, parent);
            TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                text.font = font;
            }

            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        public static UnityEngine.UI.Button Button(string name, RectTransform parent, TMP_FontAsset font, Color background, Color textColor, float textSize, Action onClick, out TMP_Text label)
        {
            RectTransform rt = Rect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = Neon.Rounded;
            image.type = Image.Type.Sliced;
            image.color = Color.white;

            UnityEngine.UI.Button button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = TintBlock(background);
            var navigation = new Navigation();
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            LayoutElement element = rt.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 120;

            label = Label("Label", rt, font, textSize, textColor, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 16, 8, 16, 8);

            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            return button;
        }

        // Changes the resting color of a button made by Button(); pressed and disabled colors follow.
        public static void Recolor(UnityEngine.UI.Button button, Color background)
        {
            button.colors = TintBlock(background);
        }

        public static VerticalLayoutGroup VStack(RectTransform rt, float spacing, int padding)
        {
            VerticalLayoutGroup group = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = spacing;
            group.padding = new RectOffset(padding, padding, padding, padding);
            group.childAlignment = TextAnchor.UpperCenter;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return group;
        }

        public static HorizontalLayoutGroup HStack(RectTransform rt, float spacing, int padding)
        {
            HorizontalLayoutGroup group = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.padding = new RectOffset(padding, padding, padding, padding);
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = true;
            return group;
        }

        // The font's line height is about 1.56 times its point size; TextMesh Pro draws nothing when a label is shorter than one line.
        public const float MinLineHeightFactor = 1.6f;

        // Values below zero leave that field unset. A text label is never made shorter than one line of its font.
        public static LayoutElement Size(Component c, float preferredWidth, float preferredHeight, float flexibleWidth = -1, float flexibleHeight = -1)
        {
            TMP_Text text = c as TMP_Text;
            if (text != null && preferredHeight > 0)
            {
                preferredHeight = Mathf.Max(preferredHeight, Mathf.Ceil(text.fontSize * MinLineHeightFactor));
            }

            LayoutElement element = c.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = c.gameObject.AddComponent<LayoutElement>();
            }

            element.preferredWidth = preferredWidth;
            element.preferredHeight = preferredHeight;
            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = flexibleHeight;
            return element;
        }

        public static ScrollRect HorizontalScroll(string name, RectTransform parent, out RectTransform content)
        {
            RectTransform root = Rect(name, parent);
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            RectTransform viewport = Rect("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            HorizontalLayoutGroup group = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.childAlignment = TextAnchor.MiddleLeft;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = true;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.inertia = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return scroll;
        }

        private static ColorBlock TintBlock(Color background)
        {
            ColorBlock block = ColorBlock.defaultColorBlock;
            block.normalColor = background;
            block.highlightedColor = background;
            block.selectedColor = background;
            block.pressedColor = Color.Lerp(background, Color.black, 0.35f);
            block.disabledColor = Theme.Disabled;
            block.colorMultiplier = 1f;
            block.fadeDuration = 0.05f;
            return block;
        }
    }
}
