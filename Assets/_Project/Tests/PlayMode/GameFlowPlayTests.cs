using System.Collections;
using System.IO;
using NUnit.Framework;
using PartyRoyale.Core;
using PartyRoyale.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PartyRoyale.Tests
{
    /// <summary>
    /// Phase 4 acceptance: the whole offline game from Home to Results through the real buttons, and
    /// progress surviving a restart (scene reload with the same save file). Uses a temporary save file.
    /// With graphics (no -nographics) it saves build/ui_*.png screenshots of every screen.
    /// </summary>
    public class GameFlowPlayTests
    {
        string savePath;

        [SetUp]
        public void SetUp()
        {
            savePath = Path.Combine(Application.temporaryCachePath, "pr_test_save.json");
            if (File.Exists(savePath)) File.Delete(savePath);
            GameApp.SavePathOverride = savePath;
        }

        [TearDown]
        public void TearDown()
        {
            GameApp.SavePathOverride = null;
            Time.timeScale = 1f;
        }

        static IEnumerator LoadMain()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Project/Scenes/Main.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Editor only");
#endif
            yield return null;
            yield return null;
        }

        static bool HasGraphics => SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;

        [UnityTest]
        public IEnumerator HomeToResults_RewardsPaid_ProgressSurvivesRestart()
        {
            yield return LoadMain();
            var app = Object.FindAnyObjectByType<GameApp>();
            Assert.IsNotNull(app);
            var sm = app.screens;
            Assert.AreEqual(ScreenId.Home, sm.Current.Id);
            Assert.IsTrue(sm.nav.activeSelf, "nav on Home");
            Assert.AreEqual(300, app.Eco.Coins);

            // Daily reward via the Claim button.
            var home = sm.Get<HomeScreen>();
            home.dailyButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(350, app.Eco.Coins);
            Assert.IsFalse(home.dailyButton.interactable);

            // Buy and equip a skin in the Shop via its cell button.
            sm.navButtons[1].onClick.Invoke();
            yield return null;
            Assert.AreEqual(ScreenId.Shop, sm.Current.Id);
            var shop = sm.Get<ShopScreen>();
            Button lal = null;
            foreach (Transform c in shop.grid) if (c.name == "Lal") lal = c.GetComponent<Button>();
            Assert.IsNotNull(lal, "Lal cell");
            lal.onClick.Invoke();
            yield return null;
            Assert.AreEqual(150, app.Eco.Coins);
            Assert.AreEqual("lal", app.Eco.EquippedSkin);

            // Settings: Show FPS on, sensitivity 8.
            sm.navButtons[4].onClick.Invoke();
            yield return null;
            var set = sm.Get<SettingsScreen>();
            set.fpsToggle.onClick.Invoke();
            set.sensitivity.value = 8;
            yield return null;
            Assert.IsTrue(app.SettingsService.Settings.showFps);
            Assert.IsTrue(app.fps.panel.activeSelf);

            // Home → Play → Solo → match → Results.
            sm.navButtons[0].onClick.Invoke();
            yield return null;
            home.playButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(ScreenId.Mode, sm.Current.Id);
            Assert.IsFalse(sm.nav.activeSelf, "no nav on Mode");
            sm.Get<ModeScreen>().modeButtons[0].onClick.Invoke();
            yield return null;
            Assert.AreEqual(ScreenId.Match, sm.Current.Id);
            Assert.IsFalse(sm.nav.activeSelf, "no nav in match");

            app.match.autoAdvanceSeconds = 0.2f;
            Time.timeScale = 4f;
            float limit = Time.realtimeSinceStartup + 240f;
            while (sm.Current.Id != ScreenId.Results && Time.realtimeSinceStartup < limit) yield return null;
            Time.timeScale = 1f;
            yield return null;
            Assert.AreEqual(ScreenId.Results, sm.Current.Id, "match did not reach Results");
            var results = sm.Get<ResultsScreen>();
            Assert.IsTrue(results.LastReward.Ok);
            Assert.Greater(results.LastReward.Coins, 0);
            int coinsAfterMatch = app.Eco.Coins;
            Assert.AreEqual(150 + results.LastReward.Coins, coinsAfterMatch);
            Assert.AreEqual(1, app.Eco.QuestProgress("play"));
            Assert.Greater(results.list.childCount, 0);

            // Showing Results again must not pay twice.
            sm.Show(ScreenId.Results);
            yield return null;
            Assert.AreEqual(coinsAfterMatch, app.Eco.Coins);

            // Home button.
            results.homeButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(ScreenId.Home, sm.Current.Id);
            int xp = app.Eco.Xp;

            // Restart: reload the scene with the same save file.
            yield return LoadMain();
            var app2 = Object.FindAnyObjectByType<GameApp>();
            Assert.AreNotSame(app, app2);
            Assert.AreEqual(coinsAfterMatch, app2.Eco.Coins);
            Assert.AreEqual(xp, app2.Eco.Xp);
            Assert.AreEqual("lal", app2.Eco.EquippedSkin);
            Assert.IsFalse(app2.Eco.CanClaimDaily);
            Assert.AreEqual(1, app2.Eco.QuestProgress("play"));
            Assert.IsTrue(app2.SettingsService.Settings.showFps);
            Assert.AreEqual(8, app2.SettingsService.Settings.sensitivity);
            Assert.IsTrue(app2.fps.panel.activeSelf);
        }

        [UnityTest]
        public IEnumerator Rooms_DuoAndCustom_Options()
        {
            yield return LoadMain();
            var app = Object.FindAnyObjectByType<GameApp>();
            var sm = app.screens;
            sm.Show(ScreenId.Mode);
            yield return null;
            sm.Get<ModeScreen>().modeButtons[1].onClick.Invoke(); // Duo
            yield return null;
            var room = sm.Get<RoomScreen>();
            Assert.AreEqual(ScreenId.Room, sm.Current.Id);
            Assert.AreEqual(2, room.Settings.TeamSize);
            Assert.IsFalse(room.customOptions.activeSelf);
            Assert.AreEqual(2, room.slots.childCount);
            Assert.IsTrue(RoomCode.IsValid(room.codeText.text));
            room.inviteButtons[1].onClick.Invoke(); // Messenger: share sheet on Android, clipboard in the editor
            yield return null;
            StringAssert.Contains("/j/" + room.codeText.text, room.message.text);
            StringAssert.Contains(room.codeText.text, GUIUtility.systemCopyBuffer);

            room.back.onClick.Invoke();
            yield return null;
            sm.Get<ModeScreen>().modeButtons[3].onClick.Invoke(); // Custom
            yield return null;
            Assert.IsTrue(room.customOptions.activeSelf);
            Assert.AreEqual(4, room.slots.childCount);
            // Turn off Arena and Race, team size 4.
            room.roundChips.GetChild(0).GetComponent<Button>().onClick.Invoke();
            room.roundChips.GetChild(1).GetComponent<Button>().onClick.Invoke();
            room.teamChips.GetChild(2).GetComponent<Button>().onClick.Invoke();
            yield return null;
            CollectionAssert.AreEqual(new[] { MiniGameId.Bazar }, room.Settings.Rounds);
            Assert.AreEqual(4, room.Settings.TeamSize);

            room.startButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(ScreenId.Match, sm.Current.Id);
            Assert.AreEqual(1, app.match.Flow.RoundCount);
            Assert.IsTrue(app.match.Flow.Scoreboard.IsTeamMode);

            // Quit returns Home with no rewards.
            int coins = app.Eco.Coins;
            app.match.hud.quitButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(ScreenId.Home, sm.Current.Id);
            Assert.AreEqual(coins, app.Eco.Coins);
            Assert.IsNull(app.match.Flow);
        }

        [UnityTest]
        public IEnumerator Screens_AllNine_RenderAndScreenshot()
        {
            yield return LoadMain();
            var app = Object.FindAnyObjectByType<GameApp>();
            var sm = app.screens;
            app.Eco.ClaimDaily().Wait();
            app.Friends.AddFriendAsync("AB12CD").Wait();
            ScreenId[] order = { ScreenId.Home, ScreenId.Mode, ScreenId.Shop, ScreenId.Pass, ScreenId.Friends, ScreenId.Settings };
            foreach (var id in order)
            {
                sm.Show(id);
                yield return null;
                Assert.AreEqual(id, sm.Current.Id);
                if (HasGraphics) yield return Shot(app, $"build/ui_{(int)id}_{id}.png");
            }
            app.PendingMode = GameMode.Custom;
            sm.Show(ScreenId.Room);
            yield return null;
            if (HasGraphics) yield return Shot(app, "build/ui_2_Room.png");

            app.StartMatch(MatchSettings.ForMode(GameMode.Solo));
            float until = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < until) yield return null;
            if (HasGraphics) yield return Shot(app, "build/ui_3_Match.png");

            app.match.autoAdvanceSeconds = 0.1f;
            Time.timeScale = 4f;
            float limit = Time.realtimeSinceStartup + 240f;
            while (sm.Current.Id != ScreenId.Results && Time.realtimeSinceStartup < limit) yield return null;
            Time.timeScale = 1f;
            Assert.AreEqual(ScreenId.Results, sm.Current.Id);
            yield return null;
            if (HasGraphics) yield return Shot(app, "build/ui_4_Results.png");
        }

        /// <summary>Renders the overlay UI through the main camera into a 1080x1920 texture.</summary>
        static IEnumerator Shot(GameApp app, string path)
        {
            var canvas = app.screens.GetComponent<Canvas>();
            var cam = Camera.main;
            var rt = new RenderTexture(1080, 1920, 24);
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }
    }
}
