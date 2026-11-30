using PartyRoyale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Minimal Phase 2 HUD (the real Match HUD comes in Phase 4): title + stat, timer, Boost button with
    /// cooldown fill, and a standings panel at round end. Text is rebuilt only when a value changes.
    /// </summary>
    public class ArenaDebugHud : MonoBehaviour
    {
        public Text statText;
        public Text timeText;
        public Text messageText;
        public GameObject messagePanel;
        public Button boostButton;
        public Image boostFill;
        public Button restartButton;

        MiniGame game;
        ILocalization loc;
        string lastKey;
        int lastA = -1, lastB = -1, lastSeconds = -1;

        public void Bind(MiniGame miniGame, ILocalization localization, System.Action onRestart)
        {
            game = miniGame;
            loc = localization;
            boostButton.onClick.RemoveAllListeners();
            boostButton.onClick.AddListener(() => game.Boost());
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(() => onRestart());
            messagePanel.SetActive(false);
            lastKey = null;
            lastSeconds = -1;
        }

        public void ShowMessage(string text)
        {
            messageText.text = text;
            messagePanel.SetActive(true);
        }

        public void HideMessage() => messagePanel.SetActive(false);

        void Update()
        {
            if (game == null) return;
            game.GetStat(out string key, out int a, out int b);
            if (key != lastKey || a != lastA || b != lastB)
            {
                lastKey = key; lastA = a; lastB = b;
                statText.text = loc.Get(game.Title) + "  ·  " + string.Format(loc.Get(key), a, b);
            }
            int seconds = Mathf.CeilToInt(game.Remaining);
            if (seconds != lastSeconds)
            {
                lastSeconds = seconds;
                timeText.text = seconds + "s";
            }
            boostFill.fillAmount = 1f - game.BoostCooldown01;
        }
    }
}
