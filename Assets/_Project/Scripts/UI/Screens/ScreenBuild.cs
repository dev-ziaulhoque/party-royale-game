using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>Layout helpers shared by the screens' Build methods.</summary>
    public static class ScreenBuild
    {
        /// <summary>Bottom navigation height in px.</summary>
        public const float NavHeightPx = 60f;
        /// <summary>Screen side padding in px.</summary>
        public const float PadPx = 14f;

        /// <summary>Full-screen root with background; leaves room for the nav bar when <paramref name="withNav"/>.</summary>
        public static RectTransform Root<TScreen>(Transform parent, string name, bool withNav, out TScreen screen, bool transparent = false) where TScreen : UIScreen
        {
            var rt = Stretch(Node(parent, name), 0, 0, 0, withNav ? NavHeightPx : 0);
            if (!transparent)
            {
                var bg = rt.gameObject.AddComponent<Image>();
                bg.color = T.bg;
            }
            screen = rt.gameObject.AddComponent<TScreen>();
            return rt;
        }

        /// <summary>Scrolling vertical body that fills the root.</summary>
        public static RectTransform Body(RectTransform root, float spacingPx = 10f)
        {
            Scroll(root, out var content, spacingPx, PadPx);
            return content;
        }

        /// <summary>Non-scrolling vertical body that fills the root (for screens with a bottom button).</summary>
        public static RectTransform FixedBody(RectTransform root, float spacingPx = 10f)
        {
            var body = Stretch(Node(root, "Body"));
            V(body, spacingPx, PadPx);
            return body;
        }

        /// <summary>Scrolling body above a fixed footer of <paramref name="footerPx"/> (for a bottom primary button).</summary>
        public static RectTransform BodyWithFooter(RectTransform root, float footerPx, out RectTransform footer, float spacingPx = 10f)
        {
            var scrollArea = Stretch(Node(root, "ScrollArea"), 0, 0, 0, footerPx);
            Scroll(scrollArea, out var content, spacingPx, PadPx);
            footer = Node(root, "Footer");
            footer.anchorMin = new Vector2(0f, 0f);
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.offsetMin = Vector2.zero;
            footer.offsetMax = new Vector2(0f, footerPx * Px);
            V(footer, 6f, PadPx);
            return content;
        }

        /// <summary>Header row: optional back button, title, and a right-side slot.</summary>
        public static TextMeshProUGUI Header(Transform parent, string title, bool withBack, out Button back, out RectTransform right)
        {
            var row = Node(parent, "Header");
            H(row, 8f);
            Size(row, -1, 44f);
            back = null;
            if (withBack)
            {
                back = Btn(row, "<", ButtonStyle.Normal, out var bt);
                Size(back, 44f, 44f);
                bt.fontSize = 22f * Px;
            }
            var t = Txt(row, title, 22f, T.ink, TextAlignmentOptions.MidlineLeft, true, "Title");
            Size(t, -1, 44f, 1f);
            right = Node(row, "Right");
            H(right, 6f, 0f, TextAnchor.MiddleRight);
            Size(right, -1, 44f);
            return t;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var t = Txt(parent, text, 13f, T.muted, align, false, "Label");
            Size(t, -1, 22f);
            return t;
        }

        public static TextMeshProUGUI Message(Transform parent)
        {
            var t = Txt(parent, "", 13f, T.muted, TextAlignmentOptions.Center, false, "Message");
            Size(t, -1, 22f);
            return t;
        }

        public static RectTransform Row(Transform parent, string name, float spacingPx = 8f, float hPx = -1f)
        {
            var row = Node(parent, name);
            var h = H(row, spacingPx);
            h.childForceExpandWidth = true;
            if (hPx > 0) Size(row, -1, hPx);
            return row;
        }

        public static RectTransform Spacer(Transform parent, float flex = 1f)
        {
            var s = Node(parent, "Spacer");
            Size(s, -1, 0f, -1, flex);
            return s;
        }
    }
}
