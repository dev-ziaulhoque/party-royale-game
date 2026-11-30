using PartyRoyale.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>Mode select: Solo starts a match straight away; Duo, Squad and Custom go to the Room screen.</summary>
    public class ModeScreen : UIScreen
    {
        public TextMeshProUGUI title;
        public Button back;
        public Button[] modeButtons;
        public GameObject joinRow;
        public TMP_InputField joinInput;
        public Button joinButton;
        public TextMeshProUGUI joinLabel, joinMessage;
        public TextMeshProUGUI[] modeTitles;
        public TextMeshProUGUI[] modeDescs;

        static readonly GameMode[] Modes = { GameMode.Solo, GameMode.Duo, GameMode.Squad, GameMode.Custom };
        static readonly string[] TitleKeys = { "solo", "duo", "squad", "custom" };
        static readonly string[] DescKeys = { "mode.solo.desc", "mode.duo.desc", "mode.squad.desc", "mode.custom.desc" };

        public override ScreenId Id => ScreenId.Mode;

        public override void Init(GameApp app)
        {
            base.Init(app);
            back.onClick.AddListener(() => App.screens.Show(ScreenId.Home));
            joinButton.onClick.AddListener(Join);
            for (int i = 0; i < modeButtons.Length; i++)
            {
                var mode = Modes[i];
                modeButtons[i].onClick.AddListener(() => Choose(mode));
            }
        }

        async void Join()
        {
            joinButton.interactable = false;
            var r = await App.JoinRoomAsync(joinInput.text);
            joinButton.interactable = true;
            if (r == PartyRoyale.Net.JoinResult.Joined) { joinMessage.text = ""; App.screens.Show(ScreenId.Room); }
            else joinMessage.text = L(r == PartyRoyale.Net.JoinResult.Full ? "room.full" : "room.notFound");
        }

        public override void OnShow()
        {
            joinRow.SetActive(App.NetAvailable);
            joinMessage.text = "";
            ((TextMeshProUGUI)joinInput.placeholder).text = L("room.codePlaceholder");
            joinLabel.text = L("room.joinBtn");
            title.text = L("chooseMode");
            for (int i = 0; i < modeButtons.Length; i++)
            {
                modeTitles[i].text = L(TitleKeys[i]);
                modeDescs[i].text = L(DescKeys[i]);
            }
        }

        public void Choose(GameMode mode)
        {
            App.PendingMode = mode;
            if (mode == GameMode.Solo) App.StartMatch(MatchSettings.ForMode(GameMode.Solo));
            else App.screens.Show(ScreenId.Room);
        }

        public static ModeScreen Build(Transform parent)
        {
            var root = ScreenBuild.Root<ModeScreen>(parent, "Mode", false, out var s);
            var body = ScreenBuild.FixedBody(root);
            s.title = ScreenBuild.Header(body, "Choose mode", true, out s.back, out _);
            s.modeButtons = new Button[4];
            s.modeTitles = new TextMeshProUGUI[4];
            s.modeDescs = new TextMeshProUGUI[4];
            Color[] icon = { T.sky, T.jade, T.sun, T.gold };
            for (int i = 0; i < 4; i++)
            {
                var b = Btn(body, "", ButtonStyle.Normal, out var lbl, 76f);
                Object.DestroyImmediate(lbl.gameObject);
                ((Image)b.targetGraphic).color = T.card;
                var h = H(b, 12f, 14f);
                Circle(b.transform, "Icon", icon[i], 30f);
                var col = Node(b.transform, "Text");
                V(col, 2f);
                Size(col, -1, -1, 1f);
                s.modeTitles[i] = Txt(col, TitleKeys[i], 20f, T.ink, TextAlignmentOptions.Left, true);
                s.modeDescs[i] = Txt(col, DescKeys[i], 13f, T.muted);
                s.modeButtons[i] = b;
                b.name = "Mode " + Modes[i];
            }
            var jr = Node(body, "JoinRow");
            V(jr, 4f);
            var row = ScreenBuild.Row(jr, "Row", 6f, 44f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            s.joinInput = MakeInput(row, "Room code, e.g. BD-4821", 7);
            s.joinInput.characterValidation = TMP_InputField.CharacterValidation.None;
            s.joinButton = Btn(row, "Join", ButtonStyle.Dark, out s.joinLabel);
            Size(s.joinButton, 80f, 44f);
            s.joinMessage = ScreenBuild.Message(jr);
            s.joinRow = jr.gameObject;
            ScreenBuild.Spacer(body);
            return s;
        }
    }
}
