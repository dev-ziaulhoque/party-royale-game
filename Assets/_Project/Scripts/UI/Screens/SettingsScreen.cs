using PartyRoyale.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>
    /// Settings: sound, language (English only until Bangla rendering is verified), graphics Low/Med/High,
    /// steering sensitivity 1-10, show FPS, reset progress (tap twice). Saved immediately.
    /// </summary>
    public class SettingsScreen : UIScreen
    {
        public TextMeshProUGUI title, soundLabel, langLabel, gfxLabel, sensLabel, fpsLabel, resetLabel, message;
        public Button soundToggle, fpsToggle, resetButton;
        public TextMeshProUGUI soundText, fpsText, resetText;
        public Button[] langButtons, qualityButtons;
        public TextMeshProUGUI[] langTexts, qualityTexts;
        public Slider sensitivity;
        public Button[] frameButtons;
        public TextMeshProUGUI[] frameTexts;
        public TextMeshProUGUI frameLabel;
        public Button privacyButton, deleteButton;
        public TextMeshProUGUI privacyLabel, privacyText, deleteLabel, deleteText;
        public GameObject deleteRow;
        float deleteArmedUntil = -1f;

        float resetArmedUntil = -1f;

        public override ScreenId Id => ScreenId.Settings;
        public override bool ShowsNav => true;
        GameSettingsData S => App.SettingsService.Settings;

        public override void Init(GameApp app)
        {
            base.Init(app);
            soundToggle.onClick.AddListener(() => { S.sound = !S.sound; Save(); });
            fpsToggle.onClick.AddListener(() => { S.showFps = !S.showFps; Save(); });
            langButtons[0].onClick.AddListener(() => { S.language = Language.English; Save(); });
            langButtons[1].onClick.AddListener(() =>
            {
                // Bangla stays off until TextMeshPro shaping is verified (Phase 8).
                message.text = L("settings.banglaSoon");
                App.Toast(L("settings.banglaSoon"));
            });
            for (int i = 0; i < qualityButtons.Length; i++)
            {
                var q = (QualityTier)i;
                qualityButtons[i].onClick.AddListener(() => { S.quality = q; Save(); });
            }
            sensitivity.onValueChanged.AddListener(v =>
            {
                int n = Mathf.RoundToInt(v);
                if (n == S.sensitivity) return;
                S.sensitivity = n;
                App.SettingsService.SaveSettings();
            });
            for (int i = 0; i < frameButtons.Length; i++)
            {
                int rate = i == 0 ? 30 : 60;
                frameButtons[i].onClick.AddListener(() => { S.frameRate = rate; Save(); });
            }
            resetButton.onClick.AddListener(ResetProgressTapped);
            privacyButton.onClick.AddListener(PartyRoyale.Backend.ConsentService.ShowPrivacyOptions);
            deleteButton.onClick.AddListener(DeleteAccountTapped);
        }

        public override void OnShow()
        {
            message.text = "";
            resetArmedUntil = -1f;
            Refresh();
        }

        void Save()
        {
            App.SettingsService.SaveSettings();
            App.Loc.SetLanguage(S.language);
            Refresh();
        }

        async void ResetProgressTapped()
        {
            if (Time.unscaledTime > resetArmedUntil)
            {
                resetArmedUntil = Time.unscaledTime + 3f;
                resetText.text = L("settings.tapAgain");
                message.text = L("settings.resetWarn");
                return;
            }
            resetArmedUntil = -1f;
            await App.Eco.ResetProgress();
            message.text = L("settings.cleared");
            Refresh();
        }

        async void DeleteAccountTapped()
        {
            if (Time.unscaledTime > deleteArmedUntil)
            {
                deleteArmedUntil = Time.unscaledTime + 3f;
                deleteText.text = L("settings.tapAgain");
                message.text = L("settings.deleteWarn");
                return;
            }
            deleteArmedUntil = -1f;
            bool ok = App.Auth != null && await App.Auth.DeleteAccountAsync();
            message.text = ok ? L("settings.deleted") : L("friends.offline");
            if (ok) { await App.Local.ResetProgress(); Refresh(); }
        }

        void Update()
        {
            if (deleteArmedUntil > 0f && Time.unscaledTime > deleteArmedUntil)
            {
                deleteArmedUntil = -1f;
                deleteText.text = L("settings.deleteAccount");
                message.text = "";
            }
            if (resetArmedUntil > 0f && Time.unscaledTime > resetArmedUntil)
            {
                resetArmedUntil = -1f;
                resetText.text = L("settings.reset");
                message.text = "";
            }
        }

        void Refresh()
        {
            title.text = L("settings");
            soundLabel.text = L("sound");
            langLabel.text = L("lang");
            gfxLabel.text = L("gfx");
            sensLabel.text = L("sens");
            fpsLabel.text = L("fps");
            resetLabel.text = L("settings.resetLabel");
            if (resetArmedUntil < 0f) resetText.text = L("settings.reset");

            privacyLabel.text = L("settings.privacy");
            privacyText.text = L("settings.privacyBtn");
            deleteLabel.text = L("settings.account");
            if (deleteArmedUntil < 0f) deleteText.text = L("settings.deleteAccount");
            deleteRow.SetActive(App.Auth != null && App.Auth.SignedIn);
            frameLabel.text = L("settings.fps");
            frameTexts[0].text = "30"; frameTexts[1].text = "60";
            Style(frameButtons[0], frameTexts[0], S.frameRate == 30 ? ButtonStyle.ChipOn : ButtonStyle.Chip);
            Style(frameButtons[1], frameTexts[1], S.frameRate != 30 ? ButtonStyle.ChipOn : ButtonStyle.Chip);
            Toggle(soundToggle, soundText, S.sound);
            Toggle(fpsToggle, fpsText, S.showFps);
            langTexts[0].text = L("settings.english");
            langTexts[1].text = L("settings.bangla");
            Style(langButtons[0], langTexts[0], S.language == Language.English || !Localization.BanglaEnabled ? ButtonStyle.ChipOn : ButtonStyle.Chip);
            Style(langButtons[1], langTexts[1], ButtonStyle.Chip);
            string[] q = { "settings.low", "settings.med", "settings.high" };
            for (int i = 0; i < qualityButtons.Length; i++)
            {
                qualityTexts[i].text = L(q[i]);
                Style(qualityButtons[i], qualityTexts[i], (int)S.quality == i ? ButtonStyle.ChipOn : ButtonStyle.Chip);
            }
            sensitivity.SetValueWithoutNotify(S.sensitivity);
        }

        void Toggle(Button b, TextMeshProUGUI t, bool on)
        {
            t.text = on ? L("settings.on") : L("settings.off");
            Style(b, t, on ? ButtonStyle.ChipOn : ButtonStyle.Chip);
        }

        public static SettingsScreen Build(Transform parent)
        {
            var root = ScreenBuild.Root<SettingsScreen>(parent, "Settings", true, out var s);
            var body = ScreenBuild.Body(root, 6f);
            s.title = ScreenBuild.Header(body, "Settings", false, out _, out _);

            RectTransform Row(string name, out TextMeshProUGUI label)
            {
                var row = Box(body, name, T.card);
                var h = H(row, 8f, 8f);
                h.padding = new RectOffset(36, 24, 12, 12);
                Size(row, -1, 60f);
                label = Txt(row.transform, name, 15f, T.ink, TextAlignmentOptions.MidlineLeft, true);
                Size(label, -1, 44f, 1f);
                return row.rectTransform;
            }

            var sound = Row("Sound", out s.soundLabel);
            s.soundToggle = Btn(sound, "On", ButtonStyle.ChipOn, out s.soundText);
            Size(s.soundToggle, 70f, 44f);

            var lang = Row("Language", out s.langLabel);
            s.langButtons = new Button[2];
            s.langTexts = new TextMeshProUGUI[2];
            s.langButtons[0] = Btn(lang, "English", ButtonStyle.ChipOn, out s.langTexts[0]);
            s.langButtons[1] = Btn(lang, "Bangla", ButtonStyle.Chip, out s.langTexts[1]);
            Size(s.langButtons[0], 76f, 44f);
            Size(s.langButtons[1], 76f, 44f);

            var gfx = Row("Graphics", out s.gfxLabel);
            s.qualityButtons = new Button[3];
            s.qualityTexts = new TextMeshProUGUI[3];
            string[] q = { "Low", "Med", "High" };
            for (int i = 0; i < 3; i++)
            {
                s.qualityButtons[i] = Btn(gfx, q[i], ButtonStyle.Chip, out s.qualityTexts[i]);
                Size(s.qualityButtons[i], 54f, 44f);
            }

            var sens = Row("Steering", out s.sensLabel);
            s.sensitivity = MakeSlider(sens, GameSettingsData.MinSensitivity, GameSettingsData.MaxSensitivity);

            var rate = Row("Frame rate", out s.frameLabel);
            s.frameButtons = new Button[2];
            s.frameTexts = new TextMeshProUGUI[2];
            s.frameButtons[0] = Btn(rate, "30", ButtonStyle.Chip, out s.frameTexts[0]);
            s.frameButtons[1] = Btn(rate, "60", ButtonStyle.ChipOn, out s.frameTexts[1]);
            Size(s.frameButtons[0], 60f, 44f);
            Size(s.frameButtons[1], 60f, 44f);

            var fps = Row("Show FPS", out s.fpsLabel);
            s.fpsToggle = Btn(fps, "Off", ButtonStyle.Chip, out s.fpsText);
            Size(s.fpsToggle, 70f, 44f);

            var reset = Row("Reset progress", out s.resetLabel);
            s.resetButton = Btn(reset, "Reset", ButtonStyle.Normal, out s.resetText);
            Size(s.resetButton, 96f, 44f);

            var priv = Row("Privacy", out s.privacyLabel);
            s.privacyButton = Btn(priv, "Open", ButtonStyle.Normal, out s.privacyText);
            Size(s.privacyButton, 96f, 44f);

            var del = Row("Account", out s.deleteLabel);
            s.deleteButton = Btn(del, "Delete account", ButtonStyle.Normal, out s.deleteText);
            Size(s.deleteButton, 130f, 44f);
            s.deleteRow = del.gameObject;

            s.message = ScreenBuild.Message(body);
            return s;
        }
    }
}
