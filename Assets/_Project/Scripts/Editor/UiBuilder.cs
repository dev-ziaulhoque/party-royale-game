using System.Collections.Generic;
using System.IO;
using PartyRoyale.Core;
using PartyRoyale.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// PartyRoyale/Build/UI → Assets/_Project/Scenes/Main.unity: the whole game (9 screens, bottom nav, toast,
    /// FPS label, match world, GameApp) built from code, and set as the only scene in Build Settings.
    /// Needs TMP Essential Resources: run PartyRoyale/Build/Import TMP Essentials once first (separate batch run).
    /// Batchmode: -executeMethod PartyRoyale.Editor.UiBuilder.ImportTmpEssentials, then PartyRoyale.Editor.UiBuilder.BuildMain
    /// </summary>
    public static class UiBuilder
    {
        public const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        public const string ThemePath = "Assets/_Project/Config/UiTheme.asset";
        public const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        public const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        const string TmpEssentialsPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        /// <summary>
        /// Imports TMP Essential Resources (font, settings, shaders) from the ugui package. The import is
        /// asynchronous: in batchmode run this WITHOUT -quit; the editor exits by itself when the import ends.
        /// </summary>
        [MenuItem("PartyRoyale/Build/Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (File.Exists(TmpSettingsPath))
            {
                Debug.Log("[PartyRoyale] TMP Essential Resources already imported");
                if (Application.isBatchMode) EditorApplication.Exit(0);
                return;
            }
            AssetDatabase.importPackageCompleted += OnImported;
            AssetDatabase.importPackageFailed += OnFailed;
            AssetDatabase.ImportPackage(TmpEssentialsPackage, false);
        }

        static void OnImported(string package)
        {
            AssetDatabase.importPackageCompleted -= OnImported;
            AssetDatabase.Refresh();
            Debug.Log("[PartyRoyale] Imported TMP Essential Resources: " + File.Exists(TmpSettingsPath));
            if (Application.isBatchMode) EditorApplication.Exit(File.Exists(TmpSettingsPath) ? 0 : 1);
        }

        static void OnFailed(string package, string error)
        {
            AssetDatabase.importPackageFailed -= OnFailed;
            Debug.LogError("[PartyRoyale] TMP import failed: " + error);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>Creates/updates the UI theme asset and sets UiKit.T.</summary>
        public static UiTheme EnsureTheme(Sprite circle, Sprite square)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            theme.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            if (theme.font == null) Debug.LogWarning("[PartyRoyale] TMP font missing; run PartyRoyale/Build/Import TMP Essentials");
            theme.circle = circle;
            theme.square = square;
            theme.rounded = BuildHelpers.EnsureRoundedSprite("rounded", 64, 24);
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            T = theme;
            return theme;
        }

        [MenuItem("PartyRoyale/Build/UI")]
        public static void BuildMain()
        {
            if (!File.Exists(TmpSettingsPath))
            {
                Debug.LogError("[PartyRoyale] Run PartyRoyale/Build/Import TMP Essentials first");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            var configs = MatchSceneBuilder.PrepareAssets(out var circle, out var square, out var mat);
            var theme = T;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MatchSceneBuilder.BuildPrefabs(circle, square, mat, configs);

            var canvas = Canvas("UI");
            var safe = SafeRoot(canvas.transform);
            var screensRoot = Stretch(Node(safe, "Screens"));

            var list = new List<UIScreen>
            {
                HomeScreen.Build(screensRoot),
                ModeScreen.Build(screensRoot),
                RoomScreen.Build(screensRoot),
                MatchScreen.Build(screensRoot, out var hud),
                ResultsScreen.Build(screensRoot),
                ShopScreen.Build(screensRoot),
                PassScreen.Build(screensRoot),
                FriendsScreen.Build(screensRoot),
                SettingsScreen.Build(screensRoot),
            };

            // Canvas splitting: parts that change every frame get their own canvas so the static UI is not rebuilt.
            SplitCanvas(list[3].gameObject, raycast: true);   // match HUD (timer/stat change every second)
            var sm = canvas.gameObject.AddComponent<ScreenManager>();
            sm.screens = list;
            BuildNav(safe, sm);
            var toast = BuildToast(safe, "Toast", -70f, 2f);
            var hint = BuildToast(safe, "Hint", -130f, 4.5f);
            var fps = BuildFps(safe);
            var adOverlay = BuildAdOverlay(safe);
            SplitCanvas(toast.gameObject, raycast: false);
            SplitCanvas(hint.gameObject, raycast: false);
            SplitCanvas(fps.gameObject, raycast: false);
            SplitCanvas(adOverlay.gameObject, raycast: true);
            EventSystem();

            var mc = MatchSceneBuilder.BuildWorld(configs, circle, square, mat, hud);
            mc.autoStart = false;
            mc.showFinalPanel = false;

            var app = new GameObject("GameApp").AddComponent<GameApp>();
            app.configs = configs;
            app.theme = theme;
            app.screens = sm;
            app.match = mc;
            app.toast = toast;
            app.hint = hint;
            app.fps = fps;
            app.adOverlay = adOverlay;
            app.backend = AssetDatabase.LoadAssetAtPath<BackendConfig>(ConfigAssetBuilder.Folder + "/BackendConfig.asset");

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[PartyRoyale] Built " + MainScenePath + " and set it as the build scene");
        }

        // ---------------- shared pieces ----------------
        /// <summary>Screen-space overlay canvas scaled to a 1080 px wide reference (360 px phone × 3).</summary>
        public static Canvas Canvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform SafeRoot(Transform canvas)
        {
            var rt = Stretch(Node(canvas, "SafeArea"));
            rt.gameObject.AddComponent<SafeArea>();
            return rt;
        }

        public static void EventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        static void BuildNav(RectTransform safe, ScreenManager sm)
        {
            var bar = Box(safe, "Nav", T.card, false);
            bar.raycastTarget = true;
            var rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = new Vector2(0f, ScreenBuild.NavHeightPx * Px);
            var h = H(bar, 0f, 4f);
            h.childForceExpandWidth = true;
            var line = Box(bar.transform, "TopLine", T.line, false);
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var lrt = line.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.sizeDelta = new Vector2(0f, 3f);
            lrt.anchoredPosition = Vector2.zero;

            string[] names = { "Home", "Shop", "Pass", "Friends", "Settings" };
            sm.navButtons = new Button[names.Length];
            sm.navLabels = new TextMeshProUGUI[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var b = Btn(bar.transform, names[i], ButtonStyle.Nav, out var label, 52f);
                b.name = "Nav " + names[i];
                sm.navButtons[i] = b;
                sm.navLabels[i] = label;
            }
            sm.nav = bar.gameObject;
        }

        static Toast BuildToast(RectTransform safe, string name, float yPx, float seconds)
        {
            var holder = Node(safe, name);
            var toast = holder.gameObject.AddComponent<Toast>();
            var panel = Box(holder, "Panel", new Color(T.ink.r, T.ink.g, T.ink.b, 0.92f));
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yPx * Px);
            rt.sizeDelta = new Vector2(320f * Px, 52f * Px);
            toast.text = Txt(panel.transform, "", 14f, Color.white, TextAlignmentOptions.Center, true);
            Stretch(toast.text.rectTransform, 10, 0, 10, 0);
            toast.panel = panel.gameObject;
            toast.seconds = seconds;
            panel.gameObject.SetActive(false);
            Stretch(holder);
            return toast;
        }

        static void SplitCanvas(GameObject go, bool raycast)
        {
            go.AddComponent<Canvas>();
            if (raycast) go.AddComponent<GraphicRaycaster>();
        }

        static AdOverlay BuildAdOverlay(RectTransform safe)
        {
            var holder = Stretch(Node(safe, "AdOverlay"));
            var overlay = holder.gameObject.AddComponent<AdOverlay>();
            var ov = Box(holder, "Panel", new Color(0.04f, 0.08f, 0.1f, 0.94f), false);
            ov.raycastTarget = true;
            Stretch(ov.rectTransform);
            V(ov, 10f, 40f, TextAnchor.MiddleCenter);
            overlay.title = Txt(ov.transform, "Rewarded ad (demo)", 14f, Color.white, TextAlignmentOptions.Center);
            overlay.count = Txt(ov.transform, "3", 60f, Color.white, TextAlignmentOptions.Center, true);
            overlay.note = Txt(ov.transform, "Reward arrives when the ad ends", 14f, Color.white, TextAlignmentOptions.Center);
            overlay.panel = ov.gameObject;
            ov.gameObject.SetActive(false);
            return overlay;
        }

        static FpsCounter BuildFps(RectTransform safe)
        {
            var holder = Stretch(Node(safe, "Fps"));
            var fps = holder.gameObject.AddComponent<FpsCounter>();
            var panel = Box(holder, "Panel", new Color(0f, 0f, 0f, 0.6f));
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-6f * Px, -66f * Px);
            rt.sizeDelta = new Vector2(64f * Px, 18f * Px);
            fps.text = Txt(panel.transform, "60 fps", 12f, Color.white, TextAlignmentOptions.Center);
            Stretch(fps.text.rectTransform);
            fps.panel = panel.gameObject;
            panel.gameObject.SetActive(false);
            return fps;
        }
    }
}
