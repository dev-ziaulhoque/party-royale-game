using TMPro;
using UnityEngine;

namespace PartyRoyale.UI
{
    /// <summary>"60 fps" label, updated twice a second, shown when Settings → Show FPS is on.</summary>
    public class FpsCounter : MonoBehaviour
    {
        public GameObject panel;
        public TextMeshProUGUI text;

        float acc;
        int frames;
        int shown = -1;

        public void SetVisible(bool on)
        {
            if (panel.activeSelf != on) panel.SetActive(on);
        }

        void Update()
        {
            if (!panel.activeSelf) return;
            acc += Time.unscaledDeltaTime;
            frames++;
            if (acc < 0.5f) return;
            int fps = Mathf.RoundToInt(frames / acc);
            acc = 0f;
            frames = 0;
            if (fps == shown) return;
            shown = fps;
            text.SetText("{0} fps", fps);
        }
    }
}
