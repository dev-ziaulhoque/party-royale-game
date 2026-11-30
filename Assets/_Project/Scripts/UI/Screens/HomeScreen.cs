using System.Collections;
using PartyRoyale.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>Home: profile, level and XP, coins and gems, season banner, Play, 7-day daily reward, 3 quests, rewarded ad.</summary>
    public class HomeScreen : UIScreen
    {
        public Image avatar;
        public TextMeshProUGUI avatarLetter, nameText, levelText, coinsText, gemsText;
        public Image xpFill;
        public TextMeshProUGUI seasonName, seasonTitle, seasonEnds;
        public Button playButton, dailyButton, adButton;
        public TextMeshProUGUI dailyLabel, adLabel, dailyTitle, questsTitle, playLabel;
        public RectTransform daysRow, questsRoot;
        public GameObject adOverlay;
        public TextMeshProUGUI adCount, adTitle, adNote;

        Image[] dayBoxes;
        TextMeshProUGUI[] dayTexts;
        Image[] questFills;
        TextMeshProUGUI[] questTitles;
        Button[] questButtons;
        TextMeshProUGUI[] questButtonLabels;
        bool adBusy;

        public override ScreenId Id => ScreenId.Home;
        public override bool ShowsNav => true;

        public override void Init(GameApp app)
        {
            base.Init(app);
            playButton.onClick.AddListener(() => App.screens.Show(ScreenId.Mode));
            dailyButton.onClick.AddListener(ClaimDaily);
            adButton.onClick.AddListener(WatchAd);
            adOverlay.SetActive(false);
            App.ServicesChanged += () => { if (Visible) Refresh(); };
            App.Local.Changed += () => { if (Visible) Refresh(); };
        }

        public override void OnShow()
        {
            BuildRows();
            Refresh();
        }

        void BuildRows()
        {
            if (dayBoxes != null) return;
            var cfg = App.configs.economy;
            int n = cfg.dailyRewards.Length;
            dayBoxes = new Image[n];
            dayTexts = new TextMeshProUGUI[n];
            for (int i = 0; i < n; i++)
            {
                var box = Box(daysRow, "Day" + (i + 1), T.soft);
                Size(box, -1, 46f, 1f);
                var t = Txt(box.transform, "D" + (i + 1) + "\n<b>" + cfg.dailyRewards[i] + "</b>", 12f, T.ink, TextAlignmentOptions.Center);
                Stretch(t.rectTransform);
                t.lineSpacing = -20f;
                dayBoxes[i] = box;
                dayTexts[i] = t;
            }

            int q = cfg.quests.Length;
            questFills = new Image[q];
            questTitles = new TextMeshProUGUI[q];
            questButtons = new Button[q];
            questButtonLabels = new TextMeshProUGUI[q];
            for (int i = 0; i < q; i++)
            {
                var def = cfg.quests[i];
                var row = Node(questsRoot, "Quest " + def.id);
                H(row, 8f);
                Size(row, -1, 50f);
                var col = Node(row, "Info");
                V(col, 3f);
                Size(col, -1, -1, 1f);
                questTitles[i] = Txt(col, L(def.titleKey), 14f, T.ink);
                Bar(col, 6f, T.sky, T.soft, out questFills[i]);
                var b = Btn(row, "", ButtonStyle.Normal, out var bl);
                Size(b, 96f, 44f);
                string id = def.id;
                b.onClick.AddListener(() => ClaimQuest(id));
                questButtons[i] = b;
                questButtonLabels[i] = bl;
            }
        }

        void Refresh()
        {
            var eco = App.Eco;
            var cfg = App.configs.economy;
            var skin = cfg.Find(CosmeticKind.Skin, eco.EquippedSkin);
            if (skin != null && ColorUtility.TryParseHtmlString(skin.colorHex, out var c)) avatar.color = c;
            nameText.text = L("home.player");
            avatarLetter.text = nameText.text.Substring(0, 1);
            levelText.text = L("level") + " " + eco.Level;
            xpFill.fillAmount = eco.XpIntoLevel / (float)cfg.xpPerLevel;
            coinsText.text = eco.Coins.ToString();
            gemsText.text = eco.Gems.ToString();

            seasonName.text = L(cfg.seasonNameKey);
            seasonTitle.text = L(Localization.MiniGameKey(cfg.seasonFeatured));
            int days = App.Local.SeasonDaysLeft;
            seasonEnds.text = days > 0 ? L("home.seasonEnds", days) : L("home.seasonLastDay");

            dailyTitle.text = L("daily");
            questsTitle.text = L("quests");
            playLabel.text = L("play");
            dailyButton.interactable = eco.CanClaimDaily;
            dailyLabel.text = L("claim");
            int cur = eco.DailyIndex;
            for (int i = 0; i < dayBoxes.Length; i++)
            {
                bool isCur = i == cur;
                dayBoxes[i].color = isCur && eco.CanClaimDaily ? T.gold : T.soft;
                var col = dayTexts[i].color;
                col.a = i < cur ? 0.5f : 1f;
                dayTexts[i].color = isCur && eco.CanClaimDaily ? T.goldInk : new Color(T.ink.r, T.ink.g, T.ink.b, col.a);
            }

            for (int i = 0; i < questButtons.Length; i++)
            {
                var def = cfg.quests[i];
                int v = Mathf.Min(def.target, eco.QuestProgress(def.id));
                bool done = eco.IsQuestClaimed(def.id);
                bool can = eco.CanClaimQuest(def.id);
                questFills[i].fillAmount = v / (float)def.target;
                questButtons[i].interactable = can;
                questButtonLabels[i].text = done ? L("quest.done") : can ? "+" + def.rewardCoins : v + "/" + def.target;
                Style(questButtons[i], questButtonLabels[i], can ? ButtonStyle.Gold : ButtonStyle.Normal);
                questButtonLabels[i].fontSize = 13f * Px;
            }

            adLabel.text = L("adCoins");
            adButton.interactable = eco.AdsRemainingToday > 0 && !adBusy;
        }

        async void ClaimDaily()
        {
            var r = await App.Eco.ClaimDaily();
            if (r.Ok) App.Toast(L("toast.daily", r.Coins));
        }

        async void ClaimQuest(string id)
        {
            var r = await App.Eco.ClaimQuest(id);
            if (r.Ok) App.Toast(L("toast.coins", r.Coins));
        }

        void WatchAd()
        {
            if (adBusy) return;
            if (App.Eco.AdsRemainingToday <= 0) { App.Toast(L("toast.adCap")); return; }
            StartCoroutine(DemoAd());
        }

        /// <summary>Demo ad countdown (prototype). Phase 7 replaces this with an AdMob rewarded ad.</summary>
        IEnumerator DemoAd()
        {
            adBusy = true;
            adButton.interactable = false;
            adTitle.text = L("home.adTitle");
            adNote.text = L("home.adNote");
            adOverlay.SetActive(true);
            for (int n = 3; n > 0; n--)
            {
                adCount.text = n.ToString();
                yield return new WaitForSecondsRealtime(1f);
            }
            adOverlay.SetActive(false);
            adBusy = false;
            var task = App.Eco.GrantAdReward();
            yield return new WaitUntil(() => task.IsCompleted);
            if (task.Result.Ok) App.Toast(L("toast.adCoins", task.Result.Coins));
            else App.Toast(L("toast.adCap"));
            Refresh();
        }

        // ---------------- layout ----------------
        public static HomeScreen Build(Transform parent)
        {
            var root = ScreenBuild.Root<HomeScreen>(parent, "Home", true, out var s);
            var body = ScreenBuild.Body(root);

            // Profile + currencies
            var top = ScreenBuild.Row(body, "Top", 8f, 56f);
            top.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            s.avatar = Circle(top, "Avatar", T.sky, 44f);
            s.avatarLetter = Txt(s.avatar.transform, "Y", 17f, Color.white, TextAlignmentOptions.Center, true);
            Stretch(s.avatarLetter.rectTransform);
            var prof = Node(top, "Profile");
            V(prof, 2f);
            Size(prof, -1, -1, 1f);
            s.nameText = Txt(prof, "You", 16f, T.ink, TextAlignmentOptions.Left, true);
            s.levelText = Txt(prof, "Level 1", 13f, T.muted);
            var xpBar = Bar(prof, 8f, T.jade, T.soft, out s.xpFill);
            Size(xpBar, 110f, 8f);
            var cur = Node(top, "Currencies");
            H(cur, 6f, 0f, TextAnchor.MiddleRight);
            s.coinsText = Currency(cur, false);
            s.gemsText = Currency(cur, true);

            // Season banner
            var hero = Box(body, "Season", T.jade);
            V(hero, 2f, 16f);
            Size(hero, -1, 118f);
            s.seasonName = Txt(hero.transform, "Season 1", 13f, Color.white);
            s.seasonTitle = Txt(hero.transform, "Bazar rush", 30f, Color.white, TextAlignmentOptions.Left, true);
            s.seasonEnds = Txt(hero.transform, "Ends in 24 days", 13f, Color.white);

            s.playButton = Btn(body, "Play", ButtonStyle.Primary, out s.playLabel, 56f);

            // Daily reward
            var daily = Card(body, "Daily");
            var dh = ScreenBuild.Row(daily.transform, "Head", 8f, 44f);
            dh.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            s.dailyTitle = Txt(dh, "Daily reward", 16f, T.ink, TextAlignmentOptions.MidlineLeft, true);
            Size(s.dailyTitle, -1, 44f, 1f);
            s.dailyButton = Btn(dh, "Claim", ButtonStyle.Gold, out s.dailyLabel);
            Size(s.dailyButton, 96f, 44f);
            s.daysRow = ScreenBuild.Row(daily.transform, "Days", 4f, 46f);

            // Quests
            var quests = Card(body, "Quests");
            var qh = ScreenBuild.Row(quests.transform, "Head", 8f, 44f);
            qh.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            s.questsTitle = Txt(qh, "Quests", 16f, T.ink, TextAlignmentOptions.MidlineLeft, true);
            Size(s.questsTitle, -1, 44f, 1f);
            s.adButton = Btn(qh, "Ad +50", ButtonStyle.Normal, out s.adLabel);
            Size(s.adButton, 110f, 44f);
            s.questsRoot = Node(quests.transform, "List");
            V(s.questsRoot, 4f);

            // Demo ad overlay
            var ov = Box(root, "AdOverlay", new Color(0.04f, 0.08f, 0.1f, 0.92f), false);
            ov.raycastTarget = true;
            Stretch(ov.rectTransform);
            V(ov, 10f, 40f, TextAnchor.MiddleCenter);
            s.adTitle = Txt(ov.transform, "Rewarded ad (demo)", 14f, Color.white, TextAlignmentOptions.Center);
            s.adCount = Txt(ov.transform, "3", 60f, Color.white, TextAlignmentOptions.Center, true);
            s.adNote = Txt(ov.transform, "Reward arrives when the ad ends", 14f, Color.white, TextAlignmentOptions.Center);
            s.adOverlay = ov.gameObject;
            ov.gameObject.SetActive(false);
            return s;
        }
    }
}
