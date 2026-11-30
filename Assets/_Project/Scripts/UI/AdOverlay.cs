using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace PartyRoyale.UI
{
    /// <summary>Full-screen fake ad with a 3-2-1 countdown (editor and fallback). The reward arrives when it ends.</summary>
    public class AdOverlay : MonoBehaviour
    {
        public GameObject panel;
        public TextMeshProUGUI title, count, note;
        public int seconds = 3;
        public System.Func<string, string> localize;

        public async Task<bool> ShowAsync()
        {
            title.text = localize != null ? localize("home.adTitle") : "Rewarded ad (demo)";
            note.text = localize != null ? localize("home.adNote") : "Reward arrives when the ad ends";
            panel.SetActive(true);
            for (int n = seconds; n > 0; n--)
            {
                count.text = n.ToString();
                float t = 1f;
                while (t > 0f) { await Task.Yield(); t -= Time.unscaledDeltaTime; }
            }
            panel.SetActive(false);
            return true;
        }
    }
}
