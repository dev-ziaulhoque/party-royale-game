using PartyRoyale.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>Season pass: level bar, premium unlock (gems), 8 tiers with free and premium rewards.</summary>
    public class PassScreen : UIScreen
    {
        public TextMeshProUGUI title, gemsText, levelNumber, levelLabel, freeHeader, premiumHeader, message, premiumLabel;
        public Image xpFill;
        public Button premiumButton;
        public RectTransform tiersRoot;

        Button[,] cells;
        TextMeshProUGUI[,] cellText;

        public override ScreenId Id => ScreenId.Pass;
        public override bool ShowsNav => true;

        public override void Init(GameApp app)
        {
            base.Init(app);
            premiumButton.onClick.AddListener(UnlockPremium);
            App.ServicesChanged += () => { if (Visible) Refresh(); };
            App.Local.Changed += () => { if (Visible) Refresh(); };
        }

        public override void OnShow()
        {
            BuildTiers();
            message.text = "";
            Refresh();
        }

        void BuildTiers()
        {
            if (cells != null) return;
            int n = App.configs.economy.passTiers.Length;
            cells = new Button[n, 2];
            cellText = new TextMeshProUGUI[n, 2];
            for (int i = 0; i < n; i++)
            {
                var row = ScreenBuild.Row(tiersRoot, "Tier" + (i + 1), 6f, 60f);
                row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                var num = Txt(row, (i + 1).ToString(), 18f, T.ink, TextAlignmentOptions.Center, true);
                Size(num, 34f, 60f);
                for (int k = 0; k < 2; k++)
                {
                    var b = Btn(row, "", ButtonStyle.Normal, out var t, 60f);
                    Size(b, -1, 60f, 1f);
                    t.fontSize = 13f * Px;
                    int tier = i + 1;
                    var track = k == 0 ? PassTrack.Free : PassTrack.Premium;
                    b.onClick.AddListener(() => Claim(tier, track));
                    cells[i, k] = b;
                    cellText[i, k] = t;
                }
            }
        }

        void Refresh()
        {
            var eco = App.Eco;
            var cfg = App.configs.economy;
            title.text = L("pass.title");
            gemsText.text = eco.Gems.ToString();
            levelNumber.text = eco.Level.ToString();
            levelLabel.text = L("level");
            xpFill.fillAmount = eco.XpIntoLevel / (float)cfg.xpPerLevel;
            freeHeader.text = L("pass.free");
            premiumHeader.text = L("pass.premium");
            premiumLabel.text = eco.HasPremiumPass ? L("pass.premiumOn") : L("pass.unlock", cfg.premiumPassGems);
            premiumButton.interactable = !eco.HasPremiumPass;

            for (int i = 0; i < cfg.passTiers.Length; i++)
            {
                for (int k = 0; k < 2; k++)
                {
                    var track = k == 0 ? PassTrack.Free : PassTrack.Premium;
                    var reward = k == 0 ? cfg.passTiers[i].free : cfg.passTiers[i].premium;
                    var state = eco.GetPassTierState(i + 1, track);
                    string sub = state == PassTierState.Claimed ? L("pass.claimed")
                        : state == PassTierState.Locked ? L("pass.level", i + 1)
                        : state == PassTierState.PremiumRequired ? L("pass.premium") : "";
                    cellText[i, k].text = RewardLabel(reward) + (sub.Length > 0 ? "\n<size=75%>" + sub + "</size>" : "");
                    var style = state == PassTierState.Claimable ? ButtonStyle.Gold : ButtonStyle.Normal;
                    Style(cells[i, k], cellText[i, k], style);
                    cellText[i, k].fontSize = 13f * Px;
                    if (state != PassTierState.Claimable) ((Image)cells[i, k].targetGraphic).color = state == PassTierState.Claimed ? T.soft : T.card;
                }
            }
        }

        string RewardLabel(Reward r)
        {
            switch (r.kind)
            {
                case RewardKind.Coins: return L("reward.coins", r.amount);
                case RewardKind.Gems: return L("reward.gems", r.amount);
                case RewardKind.Skin: return L("reward.skin", App.configs.economy.Find(CosmeticKind.Skin, r.itemId)?.displayName ?? r.itemId);
                default: return L("reward.trail", App.configs.economy.Find(CosmeticKind.Trail, r.itemId)?.displayName ?? r.itemId);
            }
        }

        async void Claim(int tier, PassTrack track)
        {
            var r = await App.Eco.ClaimPassTier(tier, track);
            switch (r.Result)
            {
                case EconomyResult.Ok: App.Toast(L("pass.claimedToast")); message.text = ""; break;
                case EconomyResult.LevelTooLow: message.text = L("pass.needLevel", tier); break;
                case EconomyResult.PremiumRequired: message.text = L("pass.needPremium"); break;
            }
        }

        async void UnlockPremium()
        {
            var r = await App.Eco.UnlockPremiumPass();
            if (r.Ok) App.Toast(L("pass.premiumToast"));
            else if (r.Result == EconomyResult.NotEnoughGems) message.text = L("pass.needGems", App.configs.economy.premiumPassGems);
        }

        public static PassScreen Build(Transform parent)
        {
            var root = ScreenBuild.Root<PassScreen>(parent, "Pass", true, out var s);
            var body = ScreenBuild.Body(root, 6f);
            s.title = ScreenBuild.Header(body, "Season pass", false, out _, out var right);
            s.gemsText = Currency(right, true);

            var card = Card(body, "Level");
            var row = ScreenBuild.Row(card.transform, "Row", 10f, 44f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var lv = Circle(row, "LevelCircle", T.jade, 38f);
            s.levelNumber = Txt(lv.transform, "1", 16f, Color.white, TextAlignmentOptions.Center, true);
            Stretch(s.levelNumber.rectTransform);
            var col = Node(row, "Info");
            V(col, 3f);
            Size(col, -1, -1, 1f);
            s.levelLabel = Txt(col, "Level", 15f, T.ink, TextAlignmentOptions.Left, true);
            Bar(col, 8f, T.jade, T.soft, out s.xpFill);
            s.premiumButton = Btn(card.transform, "Unlock", ButtonStyle.Gold, out s.premiumLabel);

            var heads = ScreenBuild.Row(body, "Heads", 6f, 22f);
            heads.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var pad = Node(heads, "Pad");
            Size(pad, 34f, 22f);
            s.freeHeader = Txt(heads, "Free", 12f, T.muted, TextAlignmentOptions.Center, true);
            Size(s.freeHeader, -1, 22f, 1f);
            s.premiumHeader = Txt(heads, "Premium", 12f, T.muted, TextAlignmentOptions.Center, true);
            Size(s.premiumHeader, -1, 22f, 1f);

            s.tiersRoot = Node(body, "Tiers");
            V(s.tiersRoot, 6f);
            s.message = ScreenBuild.Message(body);
            return s;
        }
    }
}
