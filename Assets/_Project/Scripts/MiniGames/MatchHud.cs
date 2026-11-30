using System;
using UnityEngine;
using UnityEngine.UI;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Phase 3 match HUD (prototype sMatch): top bar (round, stat, timer), Boost button with cooldown fill,
    /// intro overlay (round, game name, tip, 3-2-1-Go!), round-result overlay, final results overlay.
    /// Built by the scene builder; the Phase 4 UI replaces the look, not this API.
    /// </summary>
    public class MatchHud : MonoBehaviour
    {
        [Header("Top bar")]
        public Text roundText;
        public Text statText;
        public Text timeText;
        public Button boostButton;
        public Image boostFill;

        [Header("Intro")]
        public GameObject introPanel;
        public Text introRound;
        public Text introTitle;
        public Text introTip;
        public Text introCount;

        [Header("Round result")]
        public GameObject resultPanel;
        public Text resultHeader;
        public Text resultTitle;
        public Text resultRows;
        public Button nextButton;
        public Text nextLabel;

        [Header("Final")]
        public GameObject finalPanel;
        public Text finalTitle;
        public Text finalList;
        public Button againButton;

        public void Bind(Action onBoost, Action onNext, Action onAgain)
        {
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
