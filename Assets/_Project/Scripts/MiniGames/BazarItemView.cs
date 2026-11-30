using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>One bazar item: hilsa, mango or rotten (red X). Blinks before it expires.</summary>
    public class BazarItemView : MonoBehaviour
    {
        public GameObject fish;
        public GameObject mango;
        public GameObject rotten;
        public SpriteRenderer[] renderers;

        BazarItemType shown = (BazarItemType)(-1);
        float shownAlpha = -1f;

        public void SetType(BazarItemType type)
        {
            if (type == shown) return;
            shown = type;
            fish.SetActive(type == BazarItemType.Fish);
            mango.SetActive(type == BazarItemType.Mango);
            rotten.SetActive(type == BazarItemType.Rotten);
        }

        public void SetAlpha(float a)
        {
            if (Mathf.Approximately(a, shownAlpha)) return;
            shownAlpha = a;
            foreach (var r in renderers)
            {
                var c = r.color;
                c.a = a;
                r.color = c;
            }
        }
    }
}
