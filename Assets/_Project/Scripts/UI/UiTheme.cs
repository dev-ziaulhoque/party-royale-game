using TMPro;
using UnityEngine;

namespace PartyRoyale.UI
{
    /// <summary>Colours, font and shape sprites for all screens (prototype CSS variables, light theme).</summary>
    [CreateAssetMenu(menuName = "PartyRoyale/UI Theme", fileName = "UiTheme")]
    public class UiTheme : ScriptableObject
    {
        public TMP_FontAsset font;
        public Sprite rounded;
        public Sprite circle;
        public Sprite square;

        public Color bg = new Color32(0xE9, 0xEF, 0xEC, 0xFF);
        public Color ink = new Color32(0x14, 0x23, 0x2B, 0xFF);
        public Color card = Color.white;
        public Color soft = new Color32(0xDC, 0xE6, 0xE1, 0xFF);
        public Color line = new Color32(0xC3, 0xD1, 0xCB, 0xFF);
        public Color muted = new Color32(0x56, 0x6A, 0x72, 0xFF);
        public Color jade = new Color32(0x0E, 0x8C, 0x6B, 0xFF);
        public Color sun = new Color32(0xE8, 0x45, 0x2C, 0xFF);
        public Color gold = new Color32(0xF5, 0xB8, 0x2E, 0xFF);
        public Color goldInk = new Color32(0x3A, 0x2A, 0x00, 0xFF);
        public Color sky = new Color32(0x2F, 0x7D, 0xE1, 0xFF);
    }
}
