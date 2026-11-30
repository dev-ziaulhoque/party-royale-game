using PartyRoyale.Core;
using PartyRoyale.MiniGames;
using PartyRoyale.Players;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static PartyRoyale.Editor.BuildHelpers;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Menu PartyRoyale/Build/Arena Scene: generates shape sprites, Arena prefabs (Player, Bot, Platform,
    /// RickshawHazard), and Assets/_Project/Scenes/Arena.unity with camera, ArenaGame, debug HUD and EventSystem.
    /// Re-running overwrites the generated prefabs and scene; config assets are kept.
    /// Batchmode: -executeMethod PartyRoyale.Editor.ArenaSceneBuilder.Build
    /// </summary>
    public static class ArenaSceneBuilder
    {
        public const string PrefabDir = "Assets/_Project/Prefabs/Arena";
        public const string ScenePath = "Assets/_Project/Scenes/Arena.unity";
        const float Ppu = 50f; // field pixels per world unit

        static readonly Color Soft = Hex("#DCE6E1");
        static readonly Color Line = Hex("#C3D1CB");
        static readonly Color Ink = Hex("#14232B");
        static readonly Color Red = Hex("#E8452C");
        static readonly Color Gold = Hex("#F5B82E");

        [MenuItem("PartyRoyale/Build/Arena Scene")]
        public static void Build()
        {
            ConfigAssetBuilder.CreateDefaults();
            var configs = AssetDatabase.LoadAssetAtPath<GameConfigs>(ConfigAssetBuilder.Folder + "/GameConfigs.asset");
            var circle = EnsureShapeSprite("circle", 128, true);
            var square = EnsureShapeSprite("square", 8, false);
            var mat = UnlitSpriteMaterial();

            // Open the new scene first: opening a scene can unload assets we just referenced.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SavePrefab<ArenaPlayerView>(BuildPlayer("Player", circle, mat), PrefabDir, "Player");
            SavePrefab<ArenaPlayerView>(BuildPlayer("Bot", circle, mat), PrefabDir, "Bot");
            SavePrefab<PlatformView>(BuildPlatform(circle, mat), PrefabDir, "Platform");
            SavePrefab<RickshawView>(BuildRickshaw(circle, square, mat, configs.arena), PrefabDir, "RickshawHazard");
            var playerPrefab = AssetDatabase.LoadAssetAtPath<ArenaPlayerView>(PrefabDir + "/Player.prefab");
            var botPrefab = AssetDatabase.LoadAssetAtPath<ArenaPlayerView>(PrefabDir + "/Bot.prefab");
            var platformPrefab = AssetDatabase.LoadAssetAtPath<PlatformView>(PrefabDir + "/Platform.prefab");
            var rickshawPrefab = AssetDatabase.LoadAssetAtPath<RickshawView>(PrefabDir + "/RickshawHazard.prefab");

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Soft;
            var fit = camGo.AddComponent<CameraFit>();
            fit.fieldWidth = configs.arena.fieldWidth;
            fit.fieldHeight = configs.arena.fieldHeight;
            fit.pixelsPerUnit = Ppu;

            // Game
            var arenaGo = new GameObject("Arena");
            var game = arenaGo.AddComponent<ArenaGame>();
            var controller = arenaGo.AddComponent<PlayerController>();
            SetField(controller, "worldCamera", cam);
            var particlesGo = new GameObject("Particles");
            particlesGo.transform.SetParent(arenaGo.transform, false);
            var particles = particlesGo.AddComponent<ParticlePool>();
            SetField(particles, "circleSprite", circle);
            SetField(particles, "spriteMaterial", mat);

            var platform = ((GameObject)PrefabUtility.InstantiatePrefab(platformPrefab.gameObject)).GetComponent<PlatformView>();
            var rickshaw = ((GameObject)PrefabUtility.InstantiatePrefab(rickshawPrefab.gameObject)).GetComponent<RickshawView>();

            game.config = configs.arena;
            game.matchConfig = configs.match;
            game.pixelsPerUnit = Ppu;
            game.playerPrefab = playerPrefab;
            game.botPrefab = botPrefab;
            game.platform = platform;
            game.rickshaw = rickshaw;
            game.particles = particles;
            game.localController = controller;

            var hud = BuildHud(square);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var boot = new GameObject("Bootstrap").AddComponent<ArenaSceneBootstrap>();
            boot.configs = configs;
            boot.game = game;
            boot.hud = hud;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[PartyRoyale] Built " + ScenePath);
        }

        static GameObject BuildPlayer(string name, Sprite circle, Material mat)
        {
            var root = new GameObject(name);
            var view = root.AddComponent<ArenaPlayerView>();
            view.ghost = AddSprite(root.transform, "Ghost", circle, mat, 4, Color.white, Vector2.zero, Vector2.one * (20f / Ppu));
            view.ring = AddSprite(root.transform, "Ring", circle, mat, 5, Color.white, Vector2.zero, Vector2.one * (29f / Ppu));
            view.body = AddSprite(root.transform, "Body", circle, mat, 6, Color.white, Vector2.zero, Vector2.one * (22f / Ppu));
            // The ghost is positioned in world space each frame, so keep it unparented from scale effects.
            view.ghost.gameObject.SetActive(false);
            return root;
        }

        static GameObject BuildPlatform(Sprite circle, Material mat)
        {
            var root = new GameObject("Platform");
            var view = root.AddComponent<PlatformView>();
            view.edge = AddSprite(root.transform, "Edge", circle, mat, 0, Line, Vector2.zero, Vector2.one * (305f / Ppu));
            view.fill = AddSprite(root.transform, "Fill", circle, mat, 1, Color.white, Vector2.zero, Vector2.one * (300f / Ppu));
            return root;
        }

        static GameObject BuildRickshaw(Sprite circle, Sprite square, Material mat, ArenaConfig arena)
        {
            var root = new GameObject("RickshawHazard");
            var view = root.AddComponent<RickshawView>();

            // Vehicle (prototype drawRick: 56x22 body, red hood, dark driver block at the front, two wheels).
            var vehicle = new GameObject("Vehicle").transform;
            vehicle.SetParent(root.transform, false);
            float u = 1f / Ppu;
            AddSprite(vehicle, "Hood", circle, mat, 7, Red, new Vector2(0f, 11f * u), new Vector2(60f * u, 46f * u));
            AddSprite(vehicle, "Body", square, mat, 8, Gold, Vector2.zero, new Vector2(56f * u, 22f * u));
            AddSprite(vehicle, "Driver", square, mat, 9, Ink, new Vector2(24f * u, 0f), new Vector2(12f * u, 22f * u));
            AddSprite(vehicle, "WheelBack", circle, mat, 9, Ink, new Vector2(-15f * u, -12f * u), Vector2.one * (12f * u));
            AddSprite(vehicle, "WheelFront", circle, mat, 9, Ink, new Vector2(15f * u, -12f * u), Vector2.one * (12f * u));
            vehicle.gameObject.SetActive(false);
            view.vehicle = vehicle;

            // Warning: dashed line across the field (8 px dash, 7 px gap, 2.5 px thick) + label.
            var warning = new GameObject("Warning").transform;
            warning.SetParent(root.transform, false);
            float half = arena.fieldWidth * 0.5f;
            int k = 0;
            for (float x = 0f; x < arena.fieldWidth; x += 15f, k++)
                AddSprite(warning, "Dash" + k, square, mat, 3, Red, new Vector2((x + 4f - half) * u, 0f), new Vector2(8f * u, 2.5f * u));

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(warning, false);
            labelGo.transform.localPosition = new Vector3(0f, 7f * u, 0f);
            var tm = labelGo.AddComponent<TextMesh>();
            var font = UiFont();
            tm.font = font;
            tm.text = "! rickshaw";
            tm.fontSize = 48;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Red;
            var mr = labelGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = 3;
            view.warningLabel = tm;
            warning.gameObject.SetActive(false);
            view.warning = warning;
            return root;
        }

        static ArenaDebugHud BuildHud(Sprite square)
        {
            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<ArenaDebugHud>();
            var t = canvasGo.transform;

            var top = Rect(t, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(-80f, 90f));
            hud.statText = Label(top, "Stat", "Arena knockout", 40, TextAnchor.MiddleLeft, Ink);
            hud.timeText = Label(top, "Time", "48s", 44, TextAnchor.MiddleRight, Ink);

            // Boost button (bottom band, matches PlayerController.ignoreBottomFraction).
            var boostRt = Rect(t, "Boost", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(620f, 170f));
            var boostBg = boostRt.gameObject.AddComponent<Image>();
            boostBg.sprite = square;
            boostBg.color = Ink;
            hud.boostButton = boostRt.gameObject.AddComponent<Button>();
            hud.boostButton.targetGraphic = boostBg;
            var fill = Panel(boostRt, "Fill", square, new Color(Gold.r, Gold.g, Gold.b, 0.9f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            hud.boostFill = fill;
            Label(boostRt, "Label", "Boost", 60, TextAnchor.MiddleCenter, Color.white);

            // Round result panel.
            var panel = Panel(t, "Result", square, new Color(Ink.r, Ink.g, Ink.b, 0.88f));
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(900f, 1100f);
            var msg = Label(prt, "Text", "", 44, TextAnchor.UpperLeft, Color.white);
            ((RectTransform)msg.transform).offsetMin = new Vector2(60f, 220f);
            ((RectTransform)msg.transform).offsetMax = new Vector2(-60f, -60f);
            hud.messageText = msg;
            var again = Rect(prt, "PlayAgain", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(520f, 130f));
            var againBg = again.gameObject.AddComponent<Image>();
            againBg.sprite = square;
            againBg.color = Gold;
            hud.restartButton = again.gameObject.AddComponent<Button>();
            hud.restartButton.targetGraphic = againBg;
            Label(again, "Label", "Play again", 50, TextAnchor.MiddleCenter, Ink);
            hud.messagePanel = panel.gameObject;
            panel.gameObject.SetActive(false);
            return hud;
        }
    }
}
