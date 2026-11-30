using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartyRoyale.UI
{
    public enum ButtonStyle { Primary, Normal, Gold, Dark, Chip, ChipOn, Tab, TabOn, Nav, NavOn }

    /// <summary>
    /// Small builder for uGUI + TextMeshPro widgets in the prototype's style. Used by the editor UI builder
    /// (static layout) and by screens at runtime (list rows). Sizes are given in prototype CSS pixels and
    /// multiplied by <see cref="Px"/> (canvas reference width 1080 = 360 px phone × 3).
    /// </summary>
    public static class UiKit
    {
        public static UiTheme T;
        public const float Px = 3f;
        /// <summary>Minimum touch target: 44 px (Build Guide UI rules).</summary>
        public const float MinTouchPx = 44f;

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float leftPx = 0, float topPx = 0, float rightPx = 0, float bottomPx = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(leftPx * Px, bottomPx * Px);
            rt.offsetMax = new Vector2(-rightPx * Px, -topPx * Px);
            return rt;
        }

        public static Image Box(Transform parent, string name, Color color, bool rounded = true)
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = rounded ? T.rounded : T.square;
            img.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Circle(Transform parent, string name, Color color, float sizePx)
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = T.circle;
            img.color = color;
            img.raycastTarget = false;
            Size(img, sizePx, sizePx);
            return img;
        }

        /// <summary>Gem icon: a small rotated square.</summary>
        public static Image Gem(Transform parent, float sizePx)
        {
            var holder = Node(parent, "Gem");
            Size(holder, sizePx, sizePx);
            var img = Node(holder, "Shape").gameObject.AddComponent<Image>();
            img.sprite = T.square;
            img.color = T.sky;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.one * (sizePx * 0.7f * Px);
            rt.localRotation = Quaternion.Euler(0, 0, 45f);
            return img;
        }

        public static TextMeshProUGUI Txt(Transform parent, string text, float sizePx, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false, string name = "Text")
        {
            var t = Node(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            if (T.font != null) t.font = T.font;
            t.text = text;
            t.fontSize = sizePx * Px;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static VerticalLayoutGroup V(Component c, float spacingPx, float padPx = 0f, TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacingPx * Px;
            int p = Mathf.RoundToInt(padPx * Px);
            v.padding = new RectOffset(p, p, p, p);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup H(Component c, float spacingPx, float padPx = 0f, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacingPx * Px;
            int p = Mathf.RoundToInt(padPx * Px);
            h.padding = new RectOffset(p, p, p, p);
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        /// <summary>Fixed/preferred size in px (negative = leave), with flexible weights.</summary>
        public static LayoutElement Size(Component c, float wPx = -1f, float hPx = -1f, float flexW = -1f, float flexH = -1f)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (wPx >= 0) { le.minWidth = wPx * Px; le.preferredWidth = wPx * Px; }
            if (hPx >= 0) { le.minHeight = hPx * Px; le.preferredHeight = hPx * Px; }
            le.flexibleWidth = flexW;
            le.flexibleHeight = flexH;
            return le;
        }

        public static Button Btn(Transform parent, string label, ButtonStyle style, out TextMeshProUGUI text, float hPx = MinTouchPx)
        {
            var img = Box(parent, "Button", Color.white);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.97f, 0.97f, 0.97f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            b.colors = colors;
            text = Txt(img.transform, label, 15f, T.ink, TextAlignmentOptions.Center, true, "Label");
            Stretch(text.rectTransform, 8, 0, 8, 0);
            Size(img, -1, Mathf.Max(hPx, MinTouchPx));
            Style(b, text, style);
            b.onClick.AddListener(() => PartyRoyale.MiniGames.Sfx.Play(PartyRoyale.Core.SfxId.Click));
            return b;
        }

        public static void Style(Button b, TMP_Text text, ButtonStyle s)
        {
            var img = (Image)b.targetGraphic;
            Color bg, fg;
            float size = 15f;
            switch (s)
            {
                case ButtonStyle.Primary: bg = T.jade; fg = Color.white; size = 22f; break;
                case ButtonStyle.Gold: bg = T.gold; fg = T.goldInk; break;
                case ButtonStyle.Dark: bg = T.ink; fg = Color.white; break;
                case ButtonStyle.Chip: bg = T.soft; fg = T.ink; size = 13f; break;
                case ButtonStyle.ChipOn: bg = T.jade; fg = Color.white; size = 13f; break;
                case ButtonStyle.Tab: bg = T.soft; fg = T.ink; break;
                case ButtonStyle.TabOn: bg = T.ink; fg = T.bg; break;
                case ButtonStyle.Nav: bg = T.card; fg = T.muted; size = 12f; break;
                case ButtonStyle.NavOn: bg = T.card; fg = T.jade; size = 12f; break;
                default: bg = T.soft; fg = T.ink; break;
            }
            img.color = bg;
            if (text != null)
            {
                text.color = fg;
                text.fontSize = size * Px;
            }
        }

        /// <summary>Rounded progress bar; returns the background, fill image in <paramref name="fill"/>.</summary>
        public static Image Bar(Transform parent, float hPx, Color fillColor, Color bgColor, out Image fill)
        {
            var bg = Box(parent, "Bar", bgColor);
            Size(bg, -1, hPx);
            fill = Box(bg.transform, "Fill", fillColor, false);
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            return bg;
        }

        /// <summary>Vertical scroll view filling its parent; children go into <paramref name="content"/> (a vertical stack).</summary>
        public static ScrollRect Scroll(Transform parent, out RectTransform content, float spacingPx, float padPx)
        {
            var root = Stretch(Node(parent, "Scroll"));
            var sr = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Stretch(Node(root, "Viewport"));
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Node(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            V(content, spacingPx, padPx);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 30f;
            return sr;
        }

        /// <summary>Card: rounded white box with a vertical stack inside.</summary>
        public static Image Card(Transform parent, string name, float padPx = 12f, float spacingPx = 8f)
        {
            var card = Box(parent, name, T.card);
            V(card, spacingPx, padPx);
            return card;
        }

        public static TMP_InputField MakeInput(Transform parent, string placeholder, int charLimit)
        {
            var bg = Box(parent, "Input", T.card);
            bg.raycastTarget = true;
            Size(bg, -1, MinTouchPx, 1f);
            var area = Stretch(Node(bg.transform, "Text Area"), 12, 4, 12, 4);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Txt(area, placeholder, 15f, T.muted, TextAlignmentOptions.Left, false, "Placeholder");
            Stretch(ph.rectTransform);
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            var txt = Txt(area, "", 15f, T.ink, TextAlignmentOptions.Left, false, "Text");
            Stretch(txt.rectTransform);
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = txt;
            input.placeholder = ph;
            input.characterLimit = charLimit;
            input.targetGraphic = bg;
            if (T.font != null) input.fontAsset = T.font;
            input.pointSize = 15f * Px;
            return input;
        }

        public static Slider MakeSlider(Transform parent, int min, int max)
        {
            var root = Node(parent, "Slider");
            Size(root, 150f, MinTouchPx);
            var bg = Box(root, "Track", T.soft);
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.sizeDelta = new Vector2(0f, 8f * Px);
            var fillArea = Node(root, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-20f * Px, 8f * Px);
            var fill = Box(fillArea, "Fill", T.jade);
            fill.rectTransform.sizeDelta = new Vector2(10f * Px, 0f);
            var handleArea = Node(root, "Handle Slide Area");
            Stretch(handleArea, 10, 9, 10, 9); // 26 px tall inside the 44 px row
            var handle = Circle(handleArea, "Handle", T.jade, 26f);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(26f * Px, 0f);
            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.wholeNumbers = true;
            s.minValue = min;
            s.maxValue = max;
            return s;
        }

        /// <summary>A coin or gem amount chip: icon + number.</summary>
        public static TextMeshProUGUI Currency(Transform parent, bool gem)
        {
            var chip = Box(parent, gem ? "Gems" : "Coins", T.card);
            H(chip, 4f, 0f, TextAnchor.MiddleCenter).padding = new RectOffset(30, 30, 9, 9);
            Size(chip, -1, 30f);
            if (gem) Gem(chip.transform, 16f);
            else Circle(chip.transform, "Coin", T.gold, 16f);
            var t = Txt(chip.transform, "0", 14f, T.ink, TextAlignmentOptions.Left, true, "Value");
            Size(t, -1, -1);
            return t;
        }

        public static void SetActive(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }
    }
}
