using TMPro;
using UnityEngine;

namespace PartyRoyale.UI
{
    /// <summary>Short message at the top of the screen for 2 s (prototype toast), above buttons, never covering them.</summary>
    public class Toast : MonoBehaviour
    {
        public GameObject panel;
        public TextMeshProUGUI text;
        public float seconds = 2f;

        float left;

        public string LastMessage { get; private set; }

        public void Show(string message)
        {
            LastMessage = message;
            text.text = message;
            panel.SetActive(true);
            left = seconds;
        }

        void Update()
        {
            if (left <= 0f) return;
            left -= Time.unscaledDeltaTime;
            if (left <= 0f) panel.SetActive(false);
        }
    }
}
