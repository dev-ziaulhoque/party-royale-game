using PartyRoyale.Core;
using PartyRoyale.MiniGames;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>
    /// Results: final placement, rewards (paid once through IEconomyService.SubmitMatchResult), leaderboard
    /// (by team in team modes), Home / Play again, and a "Challenge a friend" stub after a win.
    /// </summary>
    public class ResultsScreen : UIScreen
    {
        public TextMeshProUGUI finalLabel, title;
        public RectTransform rewards, list;
        public Button homeButton, againButton, challengeButton, doubleButton;
        public TextMeshProUGUI doubleLabel;
        public TextMeshProUGUI homeLabel, againLabel, challengeLabel;

        int lastPaidMatch = -1;

        public override ScreenId Id => ScreenId.Results;

        /// <summary>Last reward shown (tests).</summary>
        public EconomyResponse LastReward { get; private set; }

        public override void Init(GameApp app)
        {
            base.Init(app);
            homeButton.onClick.AddListener(App.LeaveResults);
            againButton.onClick.AddListener(App.PlayAgain);
            doubleButton.onClick.AddListener(DoubleCoins);
            challengeButton.onClick.AddListener(() =>
            {
                Debug.Log("[PartyRoyale] Challenge-a-friend stub (Phase 6 invites)");
                App.Toast(L("results.challengeSoon"));
            });
        }

        public override bool OnBack()
        {
            App.LeaveResults();
            return true;
        }

        public override async void OnShow()
        {
            var m = App.match;
            if (!m.Summary.HasValue) { App.screens.Show(ScreenId.Home); return; }
            var s = m.Summary.Value;

            finalLabel.text = L("final");
            homeLabel.text = L("home");
            againLabel.text = L("again");
            challengeLabel.text = L("results.challenge");
            bool team = s.TeamMode;
            title.text = s.LocalPlacement == 1
                ? L(team ? "hud.teamVictory" : "hud.victory")
                : L(team ? "hud.teamPlace" : "hud.place", s.LocalPlacement);
            challengeButton.gameObject.SetActive(s.LocalPlacement == 1);
            BuildList(m, s);

            // Pay rewards once per finished match.
            if (lastPaidMatch == App.MatchNumber) { ShowRewards(LastReward); return; }
            lastPaidMatch = App.MatchNumber;
            ClearChildren(rewards);
            var r = await App.Eco.SubmitMatchResult(s.ToResultInput());
            LastReward = r;
            ShowRewards(r);
            if (r.Ok && r.LeveledUp) App.Toast(L("toast.levelUp", r.LevelAfter));
        }

        async void DoubleCoins()
        {
            doubleButton.interactable = false;
            if (await App.WatchRewardedAsync("double_match"))
            {
                var r = await App.Eco.DoubleMatchReward();
                if (r.Ok) App.Toast(L("results.doubled", r.Coins));
            }
            RefreshDouble();
        }

        void RefreshDouble()
        {
            bool can = App.Eco.CanDoubleMatchReward;
            doubleButton.gameObject.SetActive(can);
            doubleButton.interactable = can;
            if (can) doubleLabel.text = L("results.double", App.Eco.LastMatchCoins);
        }

        void ShowRewards(EconomyResponse r)
        {
            ClearChildren(rewards);
            RefreshDouble();
            if (!r.Ok) return;
            RewardChip(L("results.coins", r.Coins), T.gold);
            RewardChip(L("results.xp", r.Xp), T.jade);
            if (r.Gems > 0) RewardChip(L("results.gems", r.Gems), T.sky);
        }

        void RewardChip(string text, Color dot)
        {
            var chip = Box(rewards, "Reward", T.card);
            H(chip, 6f, 0f, TextAnchor.MiddleCenter).padding = new RectOffset(42, 42, 12, 12);
            Size(chip, -1, 34f);
            Circle(chip.transform, "Dot", dot, 14f);
            Txt(chip.transform, text, 15f, T.ink, TextAlignmentOptions.Left, true);
        }

        void BuildList(MatchController m, MatchSummary s)
        {
            ClearChildren(list);
            var board = m.Flow.Scoreboard;
            int me = m.LocalIndex;
            if (s.TeamMode)
            {
                int myTeam = board.TeamOf(me);
                for (int r = 0; r < s.TeamRanking.Length; r++)
                {
                    var t = s.TeamRanking[r];
                    bool mine = t.Team == myTeam;
                    var row = RowBox(mine, 56f);
                    Txt(row, (r + 1).ToString(), 18f, mine ? T.goldInk : T.ink, TextAlignmentOptions.Center, true).gameObject.AddComponent<LayoutElement>().preferredWidth = 22f * Px;
                    var col = m.configs.match.teamColors[t.Team % m.configs.match.teamColors.Length];
                    Circle(row, "Team", ColorUtility.TryParseHtmlString(col, out var c) ? c : T.sky, 12f);
                    var info = Node(row, "Info");
                    V(info, 0f);
                    Size(info, -1, -1, 1f);
                    Txt(info, mine ? L("hud.yourTeam") : L("hud.team", t.Team + 1), 15f, mine ? T.goldInk : T.ink, TextAlignmentOptions.Left, true);
                    var names = new System.Text.StringBuilder();
                    for (int k = 0; k < t.Members.Length; k++)
                    {
                        if (k > 0) names.Append(", ");
                        names.Append(NameOf(m, t.Members[k]));
                    }
                    Txt(info, names.ToString(), 12f, mine ? T.goldInk : T.muted);
                    Txt(row, t.Points.ToString(), 16f, mine ? T.goldInk : T.ink, TextAlignmentOptions.Right, true);
                }
            }
            else
            {
                for (int r = 0; r < s.IndividualRanking.Length; r++)
                {
                    int p = s.IndividualRanking[r];
                    bool mine = p == me;
                    var row = RowBox(mine, 40f);
                    Txt(row, (r + 1).ToString(), 16f, mine ? T.goldInk : T.ink, TextAlignmentOptions.Center, true).gameObject.AddComponent<LayoutElement>().preferredWidth = 22f * Px;
                    var n = Txt(row, NameOf(m, p), 14f, mine ? T.goldInk : T.ink, TextAlignmentOptions.MidlineLeft, mine);
                    Size(n, -1, -1, 1f);
                    Txt(row, board.PointsOf(p).ToString(), 14f, mine ? T.goldInk : T.ink, TextAlignmentOptions.MidlineRight, true);
                }
            }
        }

        string NameOf(MatchController m, int p) =>
            m.Players[p].IsLocal ? L("home.player") : m.Players[p].Name + (m.Players[p].IsBot ? " (" + L("hud.bot") + ")" : "");

        Transform RowBox(bool mine, float hPx)
        {
            var row = Box(list, "Row", mine ? T.gold : T.card);
            H(row, 8f, 8f);
            Size(row, -1, hPx);
            return row.transform;
        }

        static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        public static ResultsScreen Build(Transform parent)
        {
            var root = ScreenBuild.Root<ResultsScreen>(parent, "Results", false, out var s);
            var body = ScreenBuild.FixedBody(root, 8f);
            s.finalLabel = ScreenBuild.Label(body, "Final result", TextAlignmentOptions.Center);
            s.title = Txt(body, "Victory", 34f, T.ink, TextAlignmentOptions.Center, true, "Title");
            Size(s.title, -1, 48f);
            s.rewards = ScreenBuild.Row(body, "Rewards", 8f, 34f);
            var hl = s.rewards.GetComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childForceExpandWidth = false;

            var scrollHolder = Node(body, "ListHolder");
            Size(scrollHolder, -1, 100f, -1, 1f);
            Scroll(scrollHolder, out s.list, 6f, 0f);

            s.doubleButton = Btn(body, "Watch ad: double coins", ButtonStyle.Dark, out s.doubleLabel);
            s.challengeButton = Btn(body, "Challenge a friend", ButtonStyle.Gold, out s.challengeLabel);
            var bottom = ScreenBuild.Row(body, "Buttons", 8f, 56f);
            s.homeButton = Btn(bottom, "Home", ButtonStyle.Normal, out s.homeLabel, 56f);
            s.againButton = Btn(bottom, "Play again", ButtonStyle.Primary, out s.againLabel, 56f);
            s.againLabel.fontSize = 18f * Px;
            return s;
        }
    }
}
