using System;
using PartyRoyale.Backend;
using PartyRoyale.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>
    /// Room: room code, invite buttons (stubs until Phase 6: log + toast), custom options (rounds, team size),
    /// player slots, Start match. Empty seats are filled with bots.
    /// </summary>
    public class RoomScreen : UIScreen
    {
        public TextMeshProUGUI title, codeLabel, codeText, message, roundsLabel, teamLabel, playersLabel, botsNote, startLabel;
        public Button back, startButton;
        public Button[] inviteButtons;
        public TextMeshProUGUI copyLabel;
        public GameObject customOptions;
        public RectTransform roundChips, teamChips, slots;
        public string linkDomain = "partyroyale.app";

        static readonly string[] InviteNames = { "Facebook", "Messenger", "WhatsApp" };

        MatchSettings settings;
        string code;
        readonly System.Random rng = new System.Random();
        Button[] roundButtons;
        TextMeshProUGUI[] roundLabels;
        Button[] teamButtons;
        TextMeshProUGUI[] teamLabels;

        public override ScreenId Id => ScreenId.Room;
        public MatchSettings Settings => settings;

        public override void Init(GameApp app)
        {
            base.Init(app);
            back.onClick.AddListener(() => App.screens.Show(ScreenId.Mode));
            for (int i = 0; i < 3; i++)
            {
                string via = InviteNames[i];
                inviteButtons[i].onClick.AddListener(() => Invite(via));
            }
            inviteButtons[3].onClick.AddListener(CopyLink);
            startButton.onClick.AddListener(() =>
            {
                if (App.InRoom) App.StartNetMatch();
                else App.StartMatch(settings);
            });
            App.RoomChanged += () => { if (Visible) Refresh(); };
        }

        public override bool OnBack()
        {
            _ = App.LeaveRoomAsync();
            App.screens.Show(ScreenId.Mode);
            return true;
        }

        public override async void OnShow()
        {
            bool guest = App.InRoom && !App.Net.IsHost;
            if (!guest)
            {
                settings = App.InRoom && App.Net.IsHost && settings != null ? settings : MatchSettings.ForMode(App.PendingMode);
                if (!App.InRoom)
                {
                    code = RoomCode.Generate(rng, App.configs.match.roomCodePrefix);
                    if (App.NetAvailable && await App.HostRoomAsync(settings)) code = App.Net.RoomCode;
                }
            }
            BuildChips();
            Refresh();
            message.text = guest ? L("room.waitHost") : L("room.inviteHint");
        }

        void Invite(string via)
        {
            string pkg = via == "Facebook" ? InviteService.Facebook : via == "Messenger" ? InviteService.Messenger : InviteService.WhatsApp;
            App.ShareInvite(code, pkg);
            message.text = Link;
        }

        string Link => App.Invites.LinkFor(code);

        void CopyLink()
        {
            GUIUtility.systemCopyBuffer = Link;
            message.text = Link;
            App.Toast(L("room.copied"));
        }

        void BuildChips()
        {
            if (roundButtons != null) return;
            var games = MatchSettings.AllMiniGames;
            roundButtons = new Button[games.Length];
            roundLabels = new TextMeshProUGUI[games.Length];
            for (int i = 0; i < games.Length; i++)
            {
                var g = games[i];
                roundButtons[i] = Btn(roundChips, "", ButtonStyle.Chip, out roundLabels[i]);
                Size(roundButtons[i], -1, 44f, 1f);
                roundButtons[i].onClick.AddListener(() => { settings.ToggleRound(g); Refresh(); });
            }
            var sizes = MatchSettings.AllowedCustomTeamSizes;
            teamButtons = new Button[sizes.Length];
            teamLabels = new TextMeshProUGUI[sizes.Length];
            for (int i = 0; i < sizes.Length; i++)
            {
                int n = sizes[i];
                teamButtons[i] = Btn(teamChips, "", ButtonStyle.Chip, out teamLabels[i]);
                Size(teamButtons[i], -1, 44f, 1f);
                teamButtons[i].onClick.AddListener(() => { settings.SetTeamSize(n); Refresh(); });
            }
        }

        void Refresh()
        {
            if (App.InRoom && !App.Net.IsHost) { RefreshGuest(); return; }
            if (settings == null) return;
            var mode = settings.Mode;
            title.text = L(mode == GameMode.Duo ? "room.duo" : mode == GameMode.Squad ? "room.squad" : "room.custom");
            codeLabel.text = L("roomCode");
            codeText.text = code;
            copyLabel.text = L("room.copyLink");
            roundsLabel.text = L("room.rounds");
            teamLabel.text = L("room.teamSize");
            botsNote.text = L("room.botsFill");
            startLabel.text = L("start");
            customOptions.SetActive(mode == GameMode.Custom);

            var games = MatchSettings.AllMiniGames;
            for (int i = 0; i < games.Length; i++)
            {
                roundLabels[i].text = L(Localization.MiniGameKey(games[i]));
                Style(roundButtons[i], roundLabels[i], settings.IncludesRound(games[i]) ? ButtonStyle.ChipOn : ButtonStyle.Chip);
            }
            var sizes = MatchSettings.AllowedCustomTeamSizes;
            for (int i = 0; i < sizes.Length; i++)
            {
                teamLabels[i].text = sizes[i] == 1 ? L("room.teamsSolo") : L("room.teamsOf", sizes[i]);
                Style(teamButtons[i], teamLabels[i], settings.TeamSize == sizes[i] ? ButtonStyle.ChipOn : ButtonStyle.Chip);
            }

            startButton.gameObject.SetActive(true);
            // Slots: you (host) + friends who joined + waiting seats.
            for (int i = slots.childCount - 1; i >= 0; i--) Destroy(slots.GetChild(i).gameObject);
            int total = settings.RoomSlots;
            if (App.InRoom)
            {
                if (App.Net.RoomCode != null) code = App.Net.RoomCode;
                codeText.text = code;
                int humans = 0;
                for (int i = 0; i < total; i++)
                {
                    var seat = App.Net.Seats[i];
                    if (seat.Peer >= 0) { humans++; AddSlot(i == 0 ? L("home.player") : seat.Name, i == 0 ? L("room.host") : L("room.guest"), true); }
                    else AddSlot(L("room.waiting"), null, false);
                }
                playersLabel.text = L("players") + "  " + humans + "/" + total;
            }
            else
            {
                playersLabel.text = L("players") + "  1/" + total;
                AddSlot(L("home.player"), L("room.host"), true);
                for (int i = 1; i < total; i++) AddSlot(L("room.waiting"), null, false);
            }
        }

        /// <summary>A guest sees the roster only and waits for the host to start.</summary>
        void RefreshGuest()
        {
            title.text = L("room.join");
            codeLabel.text = L("roomCode");
            codeText.text = App.Net.RoomCode ?? "";
            customOptions.SetActive(false);
            startButton.gameObject.SetActive(false);
            botsNote.text = L("room.botsFill");
            message.text = L("room.waitHost");
            for (int i = slots.childCount - 1; i >= 0; i--) Destroy(slots.GetChild(i).gameObject);
            int humans = 0;
            for (int i = 0; i < App.Net.Seats.Count; i++)
            {
                var seat = App.Net.Seats[i];
                if (seat.Peer < 0 && i >= 4) continue;
                if (seat.Peer >= 0) { humans++; AddSlot(i == App.Net.LocalSeat ? L("home.player") : seat.Name, i == 0 ? L("room.host") : null, true); }
                else AddSlot(L("room.waiting"), null, false);
            }
            playersLabel.text = L("players") + "  " + humans;
        }

        void AddSlot(string name, string tag, bool filled)
        {
            var box = Box(slots, "Slot", filled ? T.card : T.soft);
            H(box, 10f, 8f);
            Size(box, -1, 46f);
            if (filled)
            {
                var skin = App.configs.economy.Find(CosmeticKind.Skin, App.Eco.EquippedSkin);
                var col = skin != null && ColorUtility.TryParseHtmlString(skin.colorHex, out var c) ? c : T.sky;
                Circle(box.transform, "Avatar", col, 30f);
            }
            var t = Txt(box.transform, name, 15f, filled ? T.ink : T.muted, TextAlignmentOptions.MidlineLeft, filled);
            Size(t, -1, 30f, 1f);
            if (tag != null)
            {
                var chip = Box(box.transform, "Tag", T.jade);
                Size(chip, 60f, 26f);
                var tt = Txt(chip.transform, tag, 12f, Color.white, TextAlignmentOptions.Center, true);
                Stretch(tt.rectTransform);
            }
        }

        public static RoomScreen Build(Transform parent)
        {
            var root = ScreenBuild.Root<RoomScreen>(parent, "Room", false, out var s);
            var body = ScreenBuild.BodyWithFooter(root, 22f + 6f + 56f + 2f * ScreenBuild.PadPx, out var footer, 8f);
            s.title = ScreenBuild.Header(body, "Room", true, out s.back, out _);
            s.codeLabel = ScreenBuild.Label(body, "Room code", TextAlignmentOptions.Center);
            var codeBox = Box(body, "Code", T.card);
            Size(codeBox, -1, 52f);
            s.codeText = Txt(codeBox.transform, "BD-4821", 30f, T.ink, TextAlignmentOptions.Center, true);
            Stretch(s.codeText.rectTransform);
            s.codeText.characterSpacing = 10f;

            s.inviteButtons = new Button[4];
            var r1 = ScreenBuild.Row(body, "Invites1", 8f, 44f);
            var r2 = ScreenBuild.Row(body, "Invites2", 8f, 44f);
            s.inviteButtons[0] = Btn(r1, "Facebook", ButtonStyle.Normal, out _);
            s.inviteButtons[1] = Btn(r1, "Messenger", ButtonStyle.Normal, out _);
            s.inviteButtons[2] = Btn(r2, "WhatsApp", ButtonStyle.Normal, out _);
            s.inviteButtons[3] = Btn(r2, "Copy link", ButtonStyle.Normal, out s.copyLabel);
            s.message = ScreenBuild.Message(body);

            var custom = Node(body, "CustomOptions");
            V(custom, 4f);
            s.roundsLabel = ScreenBuild.Label(custom, "Rounds");
            s.roundChips = ScreenBuild.Row(custom, "RoundChips", 6f, 44f);
            s.teamLabel = ScreenBuild.Label(custom, "Team size");
            s.teamChips = ScreenBuild.Row(custom, "TeamChips", 6f, 44f);
            s.customOptions = custom.gameObject;

            s.playersLabel = ScreenBuild.Label(body, "Players");
            s.slots = Node(body, "Slots");
            V(s.slots, 6f);
            s.botsNote = ScreenBuild.Message(footer);
            s.startButton = Btn(footer, "Start match", ButtonStyle.Primary, out s.startLabel, 56f);
            return s;
        }
    }
}
