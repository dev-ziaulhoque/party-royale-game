using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Phase 3 match HUD (prototype sMatch): top bar (round, stat, timer), Boost button with cooldown fill,
    /// intro overlay (round, game name, tip, 3-2-1-Go!), round-result overlay, final results overlay.
    /// Layout is built by PartyRoyale.UI.MatchHudBuilder (TextMeshPro).
    /// </summary>
    public class MatchHud : MonoBehaviour
    {
        [Header("Top bar")]
        public TMP_Text roundText;
        public TMP_Text statText;
        public TMP_Text timeText;
        public Button boostButton;
        public Image boostFill;
        public Button quitButton;

        [Header("Intro")]
        public GameObject introPanel;
        public TMP_Text introRound;
        public TMP_Text introTitle;
        public TMP_Text introTip;
        public TMP_Text introCount;

        [Header("Round result")]
        public GameObject resultPanel;
        public TMP_Text resultHeader;
        public TMP_Text resultTitle;
        public TMP_Text resultRows;
        public Button nextButton;
        public TMP_Text nextLabel;

        [Header("Final")]
        public GameObject finalPanel;
        public TMP_Text finalTitle;
        public TMP_Text finalList;
        public Button againButton;

        public void Bind(Action onBoost, Action onNext, Action onAgain, Action onQuit)
        {
            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(() => onQuit());
            }
            boostButton.onClick.RemoveAllListeners();
            boostButton.onClick.AddListener(() => onBoost());
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(() => onNext());
            againButton.onClick.RemoveAllListeners();
            againButton.onClick.AddListener(() => onAgain());
            HideAll();
        }

        public void HideAll()
        {
            introPanel.SetActive(false);
            resultPanel.SetActive(false);
            finalPanel.SetActive(false);
        }

        public void SetTop(string round, string stat, string time)
        {
            if (round != null && roundText.text != round) roundText.text = round;
            if (stat != null) statText.text = stat;
            if (time != null) timeText.text = time;
        }

        public void SetBoost(float ready01) => boostFill.fillAmount = ready01;

        public void ShowIntro(string round, string title, string tip)
        {
            introRound.text = round;
            introTitle.text = title;
            introTip.text = tip;
            introCount.text = "3";
            introPanel.SetActive(true);
        }

        public void SetCountdown(string text)
        {
            if (introCount.text != text) introCount.text = text;
        }

        public void HideIntro() => introPanel.SetActive(false);

        public void ShowRoundResult(string header, string title, string rows, string button)
        {
            resultHeader.text = header;
            resultTitle.text = title;
            resultRows.text = rows;
            nextLabel.text = button;
            resultPanel.SetActive(true);
        }

        public void HideRoundResult() => resultPanel.SetActive(false);

        public void ShowFinal(string title, string list)
        {
            finalTitle.text = title;
            finalList.text = list;
            finalPanel.SetActive(true);
        }
    }
}
