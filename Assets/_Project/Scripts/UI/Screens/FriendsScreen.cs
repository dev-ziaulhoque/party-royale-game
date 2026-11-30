using PartyRoyale.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>
    /// Friends: your friend code (copy), share profile (stub), add a friend by code, friend list.
    /// Offline, added codes are stored as pending; Phase 6 resolves them to real players.
    /// </summary>
    public class FriendsScreen : UIScreen
    {
        public TextMeshProUGUI title, codePill, copyLabel, shareLabel, addLabel, message;
        public Button copyButton, shareButton, addButton;
        public TMP_InputField codeInput;
        public RectTransform list;

        public override ScreenId Id => ScreenId.Friends;
        public override bool ShowsNav => true;

        public override void Init(GameApp app)
        {
            base.Init(app);
            copyButton.onClick.AddListener(() =>
            {
                GUIUtility.systemCopyBuffer = App.Friends.MyFriendCode;
                App.Toast(L("friends.copied"));
            });
            shareButton.onClick.AddListener(() =>
            {
                App.ShareInvite(null);
            });
            addButton.onClick.AddListener(Add);
            codeInput.onValueChanged.AddListener(_ => message.text = "");
            App.Local.FriendsChanged += () => { if (Visible) Refresh(); };
            App.ServicesChanged += () => { if (Visible) Refresh(); };
        }

        public override void OnShow()
        {
            message.text = "";
            Refresh();
        }

        public async void Add()
        {
            addButton.interactable = false;
            var r = await App.Friends.AddFriendAsync(codeInput.text);
            addButton.interactable = true;
            message.text = r == FriendAddResult.Added ? L("friends.added")
                : r == FriendAddResult.AlreadyAdded ? L("friends.already")
                : r == FriendAddResult.IsYou ? L("friends.isYou")
                : r == FriendAddResult.NotFound ? L("friends.notFound")
                : r == FriendAddResult.Offline ? L("friends.offline")
                : L("friends.invalid");
            if (r == FriendAddResult.Added) codeInput.text = "";
        }

        void Refresh()
        {
            title.text = L("friends");
            codePill.text = L("friends.code", App.Friends.MyFriendCode);
            copyLabel.text = L("friends.copy");
            shareLabel.text = L("friends.share");
            addLabel.text = L("friends.add");
            ((TextMeshProUGUI)codeInput.placeholder).text = L("friends.placeholder");

            for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
            var friends = App.Friends.Friends;
            if (friends.Count == 0)
            {
                var empty = Txt(list, L("friends.empty"), 14f, T.muted, TextAlignmentOptions.Center);
                Size(empty, -1, 40f);
                return;
            }
            foreach (var f in friends)
            {
                var row = Box(list, "Friend " + f.Code, T.card);
                H(row, 10f, 8f);
                Size(row, -1, 56f);
                Circle(row.transform, "Avatar", T.muted, 36f);
                var col = Node(row.transform, "Info");
                V(col, 0f);
                Size(col, -1, -1, 1f);
                Txt(col, f.Name, 16f, T.ink, TextAlignmentOptions.Left, true);
                Txt(col, f.Pending ? L("friends.pending") : L("friends.code", f.Code), 12f, T.muted);
                var invite = Btn(row.transform, L("friends.invite"), ButtonStyle.Normal, out _);
                Size(invite, 80f, 44f);
                invite.interactable = !f.Pending;
                invite.onClick.AddListener(() => App.ShareInvite(null));
            }
        }

        public static FriendsScreen Build(Transform parent)
        {
            var root = ScreenBuild.Root<FriendsScreen>(parent, "Friends", true, out var s);
            var body = ScreenBuild.Body(root, 8f);
            s.title = ScreenBuild.Header(body, "Friends", false, out _, out var right);
            var pill = Box(right, "CodePill", T.soft);
            Size(pill, 130f, 30f);
            s.codePill = Txt(pill.transform, "Code ------", 13f, T.ink, TextAlignmentOptions.Center, true);
            Stretch(s.codePill.rectTransform);

            var r1 = ScreenBuild.Row(body, "Actions", 8f, 44f);
            s.copyButton = Btn(r1, "Copy my code", ButtonStyle.Normal, out s.copyLabel);
            s.shareButton = Btn(r1, "Share profile", ButtonStyle.Normal, out s.shareLabel);

            var r2 = ScreenBuild.Row(body, "Add", 6f, 44f);
            r2.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            s.codeInput = MakeInput(r2, "Friend code, e.g. AB12CD", FriendCode.Length);
            s.codeInput.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
            s.addButton = Btn(r2, "Add", ButtonStyle.Dark, out s.addLabel);
            Size(s.addButton, 70f, 44f);
            s.message = ScreenBuild.Message(body);
            s.list = Node(body, "List");
            V(s.list, 6f);
            return s;
        }
    }
}
