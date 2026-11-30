using PartyRoyale.MiniGames;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>Builds the match HUD (prototype sMatch) with TextMeshPro. Used by the main game and the match test scenes.</summary>
    public static class MatchHudBuilder
    {
        public static MatchHud Build(RectTransform parent, bool withQuit)
        {
            var hud = parent.gameObject.AddComponent<MatchHud>();
            var dim = new Color(T.ink.r, T.ink.g, T.ink.b, 0.9f);

            // Top bar
            var top = Box(parent, "TopBar", new Color(T.bg.r, T.bg.g, T.bg.b, 0.92f));
            var trt = top.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.offsetMin = new Vector2(8f * Px, -60f * Px);
            trt.offsetMax = new Vector2(-8f * Px, -6f * Px);
            H(top, 8f, 6f);
            if (withQuit)
            {
                hud.quitButton = Btn(top.transform, "X", ButtonStyle.Normal, out _);
                Size(hud.quitButton, 44f, 44f);
            }
            hud.roundText = Txt(top.transform, "Round 1/3", 14f, T.ink, TextAlignmentOptions.MidlineLeft, true, "Round");
            Size(hud.roundText, -1, 44f, 1f);
            hud.statText = Txt(top.transform, "", 14f, T.ink, TextAlignmentOptions.Center, false, "Stat");
            Size(hud.statText, -1, 44f, 1.2f);
            hud.timeText = Txt(top.transform, "", 16f, T.ink, TextAlignmentOptions.MidlineRight, true, "Time");
            Size(hud.timeText, 56f, 44f);

            // Boost (bottom band; PlayerController ignores presses in the bottom 16% of the screen)
            var boostBg = Box(parent, "Boost", T.ink);
            boostBg.raycastTarget = true;
            var brt = boostBg.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.offsetMin = new Vector2(14f * Px, 14f * Px);
            brt.offsetMax = new Vector2(-14f * Px, 70f * Px);
            hud.boostButton = boostBg.gameObject.AddComponent<Button>();
            hud.boostButton.targetGraphic = boostBg;
            var fill = Box(boostBg.transform, "Fill", new Color(T.gold.r, T.gold.g, T.gold.b, 0.9f));
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.sprite = T.square;
            fill.fillAmount = 1f;
            hud.boostFill = fill;
            var bl = Txt(boostBg.transform, "Boost", 20f, Color.white, TextAlignmentOptions.Center, true, "Label");
            Stretch(bl.rectTransform);

            // Intro overlay
            var intro = Overlay(parent, "Intro", dim, 300f, 300f);
            V(intro, 6f, 18f, TextAnchor.MiddleCenter);
            hud.introRound = Txt(intro.transform, "Round 1/3", 13f, Color.white, TextAlignmentOptions.Center);
            hud.introTitle = Txt(intro.transform, "", 26f, Color.white, TextAlignmentOptions.Center, true);
            hud.introTip = Txt(intro.transform, "", 13f, Color.white, TextAlignmentOptions.Center);
            hud.introCount = Txt(intro.transform, "3", 60f, T.gold, TextAlignmentOptions.Center, true);
            hud.introPanel = intro.gameObject;

            // Round result overlay
            var result = Overlay(parent, "RoundResult", dim, 316f, 430f);
            V(result, 6f, 16f, TextAnchor.UpperCenter);
            hud.resultHeader = Txt(result.transform, "", 12f, Color.white, TextAlignmentOptions.Center);
            hud.resultTitle = Txt(result.transform, "", 22f, T.gold, TextAlignmentOptions.Center, true);
            hud.resultRows = Txt(result.transform, "", 14f, Color.white, TextAlignmentOptions.TopLeft);
            Size(hud.resultRows, -1, -1, -1, 1f);
            hud.nextButton = Btn(result.transform, "Next round", ButtonStyle.Gold, out var nextLabel);
            hud.nextLabel = nextLabel;
            hud.resultPanel = result.gameObject;

            // Final overlay (standalone match scenes; the main game shows the Results screen instead)
            var final = Overlay(parent, "Final", dim, 316f, 460f);
            V(final, 6f, 16f, TextAnchor.UpperCenter);
            hud.finalTitle = Txt(final.transform, "", 28f, T.gold, TextAlignmentOptions.Center, true);
            hud.finalList = Txt(final.transform, "", 14f, Color.white, TextAlignmentOptions.TopLeft);
            Size(hud.finalList, -1, -1, -1, 1f);
            hud.againButton = Btn(final.transform, "Play again", ButtonStyle.Gold, out _);
            hud.finalPanel = final.gameObject;

            intro.gameObject.SetActive(false);
            result.gameObject.SetActive(false);
            final.gameObject.SetActive(false);
            return hud;
        }

        static Image Overlay(Transform parent, string name, Color color, float wPx, float hPx)
        {
            var img = Box(parent, name, color);
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(wPx * Px, hPx * Px);
            return img;
        }
    }
}
