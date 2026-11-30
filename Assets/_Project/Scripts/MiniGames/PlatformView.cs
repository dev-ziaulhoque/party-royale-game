using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>Shrinking platform: white fill over a slightly larger edge circle that turns red when small.</summary>
    public class PlatformView : MonoBehaviour
    {
        public SpriteRenderer edge;
        public SpriteRenderer fill;
        public Color fillColor = Color.white;
        public Color edgeColor = new Color32(0xC3, 0xD1, 0xCB, 0xFF);
        public Color dangerColor = new Color32(0xE8, 0x45, 0x2C, 0xFF);

        public void Render(float radiusWorld, float edgeWidthWorld, bool danger)
        {
            float d = radiusWorld * 2f;
            fill.transform.localScale = new Vector3(d, d, 1f);
            float e = d + edgeWidthWorld;
            edge.transform.localScale = new Vector3(e, e, 1f);
            fill.color = fillColor;
            edge.color = danger ? dangerColor : edgeColor;
        }
    }
}
