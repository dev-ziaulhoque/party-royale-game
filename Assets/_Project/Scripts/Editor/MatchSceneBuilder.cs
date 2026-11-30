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
    /// Builds every mini-game prefab and the match scenes from code:
    /// - PartyRoyale/Build/Match Scene   → Scenes/Match.unity (Solo, Arena → Race → Bazar)
    /// - PartyRoyale/Build/Arena Scene   → Scenes/Arena.unity (one Arena round)
    /// - PartyRoyale/Build/Race Scene    → Scenes/Race.unity
    /// - PartyRoyale/Build/Bazar Scene   → Scenes/Bazar.unity
    /// - PartyRoyale/Build/All Match Scenes
    /// All scenes share one layout (camera, three mini-game roots, MatchController, MatchHud); they differ only in
    /// the controller's mode/round list. Re-running overwrites generated prefabs and scenes; configs are kept.
    /// Batchmode: -executeMethod PartyRoyale.Editor.MatchSceneBuilder.BuildAll
    /// </summary>
    public static class MatchSceneBuilder
    {
        public const string ArenaPrefabDir = "Assets/_Project/Prefabs/Arena";
        public const string RacePrefabDir = "Assets/_Project/Prefabs/Race";
        public const string BazarPrefabDir = "Assets/_Project/Prefabs/Bazar";
        public const string SceneDir = "Assets/_Project/Scenes";
        const float Ppu = 50f;
        const float U = 1f / Ppu;
        const float W = 340f, H = 470f;

        static readonly Color Soft = Hex("#DCE6E1");
        static readonly Color Line = Hex("#C3D1CB");
        static readonly Color Ink = Hex("#14232B");
        static readonly Color Red = Hex("#E8452C");
        static readonly Color Gold = Hex("#F5B82E");

        [MenuItem("PartyRoyale/Build/All Match Scenes")]
        public static void BuildAll()
        {
            BuildMatch();
            BuildArena();
            BuildRace();
            BuildBazar();
        }

        [MenuItem("PartyRoyale/Build/Match Scene")]
        public static void BuildMatch() => BuildScene("Match", GameMode.Solo, MatchSettings.AllMiniGames);

        [MenuItem("PartyRoyale/Build/Arena Scene")]
        public static void BuildArena() => BuildScene("Arena", GameMode.Custom, new[] { MiniGameId.Arena });

        [MenuItem("PartyRoyale/Build/Race Scene")]
        public static void BuildRace() => BuildScene("Race", GameMode.Custom, new[] { MiniGameId.Race });

        [MenuItem("PartyRoyale/Build/Bazar Scene")]
        public static void BuildBazar() => BuildScene("Bazar", GameMode.Custom, new[] { MiniGameId.Bazar });

        static void BuildScene(string name, GameMode mode, MiniGameId[] rounds)
        {
            ConfigAssetBuilder.CreateDefaults();
            var configs = AssetDatabase.LoadAssetAtPath<GameConfigs>(ConfigAssetBuilder.Folder + "/GameConfigs.asset");
            var circle = EnsureShapeSprite("circle", 128, true);
            var square = EnsureShapeSprite("square", 8, false);
            var mat = UnlitSpriteMaterial();

            // Open the new scene first: opening a scene can unload assets we just referenced.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildPrefabs(circle, square, mat, configs);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<ArenaPlayerView>(ArenaPrefabDir + "/Player.prefab");
            var botPrefab = AssetDatabase.LoadAssetAtPath<ArenaPlayerView>(ArenaPrefabDir + "/Bot.prefab");

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Soft;
            var fit = camGo.AddComponent<CameraFit>();
            fit.fieldWidth = W;
            fit.fieldHeight = H;
            fit.pixelsPerUnit = Ppu;

            // Shared input and particles
            var shared = new GameObject("Shared");
            var controller = shared.AddComponent<PlayerController>();
            SetField(controller, "worldCamera", cam);
            var particlesGo = new GameObject("Particles");
            particlesGo.transform.SetParent(shared.transform, false);
            var particles = particlesGo.AddComponent<ParticlePool>();
            SetField(particles, "circleSprite", circle);
            SetField(particles, "spriteMaterial", mat);

            var arena = BuildArenaRoot(configs, playerPrefab, botPrefab);
            var race = BuildRaceRoot(configs, circle, square, mat);
            var bazar = BuildBazarRoot(configs, playerPrefab, botPrefab, square, mat);
            foreach (MiniGame g in new MiniGame[] { arena, race, bazar })
            {
                g.localController = controller;
                g.particles = particles;
                g.pixelsPerUnit = Ppu;
            }

            var hud = BuildHud(square);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var mc = new GameObject("MatchController").AddComponent<MatchController>();
            mc.configs = configs;
            mc.arena = arena;
            mc.race = race;
            mc.bazar = bazar;
            mc.hud = hud;
            mc.particles = particles;
            mc.mode = mode;
            mc.customRounds = rounds;
            mc.customTeamSize = 1;

            string path = $"{SceneDir}/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log("[PartyRoyale] Built " + path);
        }

        // ---------------- prefabs ----------------
        static void BuildPrefabs(Sprite circle, Sprite square, Material mat, GameConfigs configs)
        {
            SavePrefab<ArenaPlayerView>(BuildPlayer("Player", circle, mat), ArenaPrefabDir, "Player");
            SavePrefab<ArenaPlayerView>(BuildPlayer("Bot", circle, mat), ArenaPrefabDir, "Bot");
            SavePrefab<PlatformView>(BuildPlatform(circle, mat), ArenaPrefabDir, "Platform");
            SavePrefab<RickshawView>(BuildRickshawHazard(circle, square, mat, configs.arena), ArenaPrefabDir, "RickshawHazard");
            SavePrefab<RaceRickshawView>(BuildRaceRickshaw(circle, square, mat), RacePrefabDir, "RaceRickshaw");
            SavePrefab<RaceObstacleView>(BuildObstacle(circle, square, mat), RacePrefabDir, "RaceObstacle");
            SavePrefab<BazarItemView>(BuildItem(circle, square, mat), BazarPrefabDir, "BazarItem");
            SavePrefab<TextMesh>(BuildPop(), BazarPrefabDir, "BazarPop");
        }

        static GameObject BuildPlayer(string name, Sprite circle, Material mat)
        {
            var root = new GameObject(name);
            var view = root.AddComponent<ArenaPlayerView>();
            view.ghost = AddSprite(root.transform, "Ghost", circle, mat, 4, Color.white, Vector2.zero, Vector2.one * (20f * U));
            view.ring = AddSprite(root.transform, "Ring", circle, mat, 5, Color.white, Vector2.zero, Vector2.one * (29f * U));
            view.body = AddSprite(root.transform, "Body", circle, mat, 6, Color.white, Vector2.zero, Vector2.one * (22f * U));
            view.ghost.gameObject.SetActive(false);
            return root;
        }

        static GameObject BuildPlatform(Sprite circle, Material mat)
        {
            var root = new GameObject("Platform");
            var view = root.AddComponent<PlatformView>();
            view.edge = AddSprite(root.transform, "Edge", circle, mat, 0, Line, Vector2.zero, Vector2.one * (305f * U));
            view.fill = AddSprite(root.transform, "Fill", circle, mat, 1, Color.white, Vector2.zero, Vector2.one * (300f * U));
            return root;
        }

        static GameObject BuildRickshawHazard(Sprite circle, Sprite square, Material mat, ArenaConfig arena)
        {
            var root = new GameObject("RickshawHazard");
            var view = root.AddComponent<RickshawView>();

            // Vehicle (prototype drawRick: 56x22 body, red hood, dark driver block at the front, two wheels).
            var vehicle = new GameObject("Vehicle").transform;
            vehicle.SetParent(root.transform, false);
            AddSprite(vehicle, "Hood", circle, mat, 7, Red, new Vector2(0f, 11f * U), new Vector2(60f * U, 46f * U));
            AddSprite(vehicle, "Body", square, mat, 8, Gold, Vector2.zero, new Vector2(56f * U, 22f * U));
            AddSprite(vehicle, "Driver", square, mat, 9, Ink, new Vector2(24f * U, 0f), new Vector2(12f * U, 22f * U));
            AddSprite(vehicle, "WheelBack", circle, mat, 9, Ink, new Vector2(-15f * U, -12f * U), Vector2.one * (12f * U));
            AddSprite(vehicle, "WheelFront", circle, mat, 9, Ink, new Vector2(15f * U, -12f * U), Vector2.one * (12f * U));
            vehicle.gameObject.SetActive(false);
            view.vehicle = vehicle;

            // Warning: dashed line across the field (8 px dash, 7 px gap, 2.5 px thick) + label.
            var warning = new GameObject("Warning").transform;
            warning.SetParent(root.transform, false);
            float half = arena.fieldWidth * 0.5f;
            int k = 0;
            for (float x = 0f; x < arena.fieldWidth; x += 15f, k++)
                AddSprite(warning, "Dash" + k, square, mat, 3, Red, new Vector2((x + 4f - half) * U, 0f), new Vector2(8f * U, 2.5f * U));
            var label = Text3D(warning, "Label", "! rickshaw", Red, 3, new Vector2(0f, 7f * U), 0.05f, TextAnchor.LowerCenter);
            view.warningLabel = label;
            warning.gameObject.SetActive(false);
            view.warning = warning;
            return root;
        }

        static GameObject BuildRaceRickshaw(Sprite circle, Sprite square, Material mat)
        {
            // Prototype: body 32x34 (centre 3 px below the row), red roof 36x10, wheels r6 at ±17, flame below.
            var root = new GameObject("RaceRickshaw");
            var view = root.AddComponent<RaceRickshawView>();
            var flame = AddSprite(root.transform, "Flame", circle, mat, 6, Gold, new Vector2(0f, -40f * U), new Vector2(18f * U, 30f * U));
            view.body = AddSprite(root.transform, "Body", square, mat, 7, Color.white, new Vector2(0f, -3f * U), new Vector2(32f * U, 34f * U));
            AddSprite(root.transform, "Roof", square, mat, 8, Red, new Vector2(0f, 17f * U), new Vector2(36f * U, 10f * U));
            AddSprite(root.transform, "WheelL", circle, mat, 8, Ink, new Vector2(-17f * U, -22f * U), Vector2.one * (12f * U));
            AddSprite(root.transform, "WheelR", circle, mat, 8, Ink, new Vector2(17f * U, -22f * U), Vector2.one * (12f * U));
            view.flame = flame.gameObject;
            flame.gameObject.SetActive(false);
            view.stuckLabel = Text3D(root.transform, "Stuck", "Stuck!", Color.white, 9, new Vector2(0f, 26f * U), 0.06f, TextAnchor.LowerCenter);
            view.stuckLabel.gameObject.SetActive(false);
            return root;
        }

        static GameObject BuildObstacle(Sprite circle, Sprite square, Material mat)
        {
            var root = new GameObject("RaceObstacle");
            var view = root.AddComponent<RaceObstacleView>();
            view.pothole = AddSprite(root.transform, "Pothole", circle, mat, 3, Ink, Vector2.zero, new Vector2(38f * U, 22f * U)).gameObject;
            view.puddle = AddSprite(root.transform, "Puddle", circle, mat, 3, new Color(0x5C / 255f, 0xB3 / 255f, 1f, 0.8f), Vector2.zero, new Vector2(48f * U, 20f * U)).gameObject;
            var cow = new GameObject("Cow").transform;
            cow.SetParent(root.transform, false);
            AddSprite(cow, "Body", square, mat, 3, Hex("#F4EFE6"), Vector2.zero, new Vector2(24f * U, 36f * U));
            AddSprite(cow, "Spot1", square, mat, 4, Ink, new Vector2(-4.5f * U, 2.5f * U), Vector2.one * (7f * U));
            AddSprite(cow, "Spot2", square, mat, 4, Ink, new Vector2(6.5f * U, -7.5f * U), Vector2.one * (7f * U));
            AddSprite(cow, "Head", square, mat, 4, Hex("#E5484D"), new Vector2(0f, 20f * U), new Vector2(10f * U, 8f * U));
            view.cow = cow.gameObject;
            return root;
        }

        static GameObject BuildItem(Sprite circle, Sprite square, Material mat)
        {
            var root = new GameObject("BazarItem");
            var view = root.AddComponent<BazarItemView>();

            var fish = new GameObject("Fish").transform;
            fish.SetParent(root.transform, false);
            AddSprite(fish, "Body", circle, mat, 3, Hex("#8FB4CC"), Vector2.zero, new Vector2(28f * U, 14f * U));
            var tail = AddSprite(fish, "Tail", square, mat, 3, Hex("#8FB4CC"), new Vector2(15f * U, 0f), Vector2.one * (10f * U));
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            AddSprite(fish, "Eye", circle, mat, 4, Ink, new Vector2(-8f * U, 2f * U), Vector2.one * (3.6f * U));

            var mango = new GameObject("Mango").transform;
            mango.SetParent(root.transform, false);
            var mBody = AddSprite(mango, "Body", circle, mat, 3, Hex("#F2842D"), Vector2.zero, new Vector2(20f * U, 24f * U));
            mBody.transform.localRotation = Quaternion.Euler(0f, 0f, -28.6f);
            var leaf = AddSprite(mango, "Leaf", circle, mat, 4, Hex("#14A37F"), new Vector2(3f * U, 12f * U), new Vector2(12f * U, 6f * U));
            leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 34.4f);

            var rotten = new GameObject("Rotten").transform;
            rotten.SetParent(root.transform, false);
            var rBody = AddSprite(rotten, "Body", circle, mat, 3, Hex("#4F5E36"), Vector2.zero, new Vector2(20f * U, 24f * U));
            rBody.transform.localRotation = Quaternion.Euler(0f, 0f, -28.6f);
            var x1 = AddSprite(rotten, "X1", square, mat, 4, Red, Vector2.zero, new Vector2(14f * U, 2.5f * U));
            x1.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var x2 = AddSprite(rotten, "X2", square, mat, 4, Red, Vector2.zero, new Vector2(14f * U, 2.5f * U));
            x2.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);

            view.fish = fish.gameObject;
            view.mango = mango.gameObject;
            view.rotten = rotten.gameObject;
            view.renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            return root;
        }

        static GameObject BuildPop()
        {
            var go = new GameObject("BazarPop");
            Text3D(go.transform, null, "+3", Hex("#14A37F"), 12, Vector2.zero, 0.07f, TextAnchor.MiddleCenter, go);
            return go;
        }

        /// <summary>World-space TextMesh with the built-in font. If <paramref name="host"/> is given, the TextMesh goes on it.</summary>
        static TextMesh Text3D(Transform parent, string name, string text, Color color, int order, Vector2 localPos,
            float charSize, TextAnchor anchor, GameObject host = null)
        {
            var go = host ?? new GameObject(name);
            if (host == null)
            {
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
            }
            var tm = go.AddComponent<TextMesh>();
            var font = UiFont();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 48;
            tm.characterSize = charSize;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = order;
            return tm;
        }

        // ---------------- game roots ----------------
        static ArenaGame BuildArenaRoot(GameConfigs configs, ArenaPlayerView player, ArenaPlayerView bot)
        {
            var root = new GameObject("ArenaGame");
            var game = root.AddComponent<ArenaGame>();
            var platform = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabDir + "/Platform.prefab"), root.transform)).GetComponent<PlatformView>();
            var rickshaw = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabDir + "/RickshawHazard.prefab"), root.transform)).GetComponent<RickshawView>();
            game.config = configs.arena;
            game.playerPrefab = player;
            game.botPrefab = bot;
            game.platform = platform;
            game.rickshaw = rickshaw;
            return game;
        }

        static RaceGame BuildRaceRoot(GameConfigs configs, Sprite circle, Sprite square, Material mat)
        {
            var root = new GameObject("RaceGame");
            var game = root.AddComponent<RaceGame>();
            var t = root.transform;
            // Road (prototype: green verge, dark road between x 22 and W-22, yellow edge lines at x 20..24 and W-24..W-20).
            AddSprite(t, "Verge", square, mat, 0, Hex("#1F7A5C"), Vector2.zero, new Vector2(W * 3f * U, H * 3f * U));
            AddSprite(t, "Road", square, mat, 1, Hex("#3A4249"), Vector2.zero, new Vector2((W - 44f) * U, H * 3f * U));
            AddSprite(t, "EdgeL", square, mat, 2, Gold, new Vector2((22f - W * 0.5f) * U, 0f), new Vector2(4f * U, H * 3f * U));
            AddSprite(t, "EdgeR", square, mat, 2, Gold, new Vector2((W * 0.5f - 22f) * U, 0f), new Vector2(4f * U, H * 3f * U));
            var dyn = new GameObject("Dynamic").transform;
            dyn.SetParent(t, false);
            var rick = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RacePrefabDir + "/RaceRickshaw.prefab"), t)).GetComponent<RaceRickshawView>();

            game.config = configs.race;
            game.rickshaw = rick;
            game.obstaclePrefab = AssetDatabase.LoadAssetAtPath<RaceObstacleView>(RacePrefabDir + "/RaceObstacle.prefab");
            game.dynamicRoot = dyn;
            game.circleSprite = circle;
            game.squareSprite = square;
            game.spriteMaterial = mat;
            return game;
        }

        static BazarGame BuildBazarRoot(GameConfigs configs, ArenaPlayerView player, ArenaPlayerView bot, Sprite square, Material mat)
        {
            var root = new GameObject("BazarGame");
            var game = root.AddComponent<BazarGame>();
            var t = root.transform;
            // Market stripes: 6 bands alternating soft and half-white card (prototype draw).
            var light = Color.Lerp(Soft, Color.white, 0.5f);
            for (int k = 0; k < 6; k++)
            {
                float y = (k + 0.5f) * (H / 6f);
                AddSprite(t, "Stripe" + k, square, mat, 0, k % 2 == 1 ? light : Soft,
                    new Vector2(0f, -(y - H * 0.5f) * U), new Vector2(W * U, H / 6f * U));
            }
            var dyn = new GameObject("Dynamic").transform;
            dyn.SetParent(t, false);

            // Top-3 line (prototype: dark box at 8,8 size 120x20 with white text).
            AddSprite(t, "TopBox", square, mat, 14, new Color(10f / 255f, 20f / 255f, 25f / 255f, 0.65f),
                new Vector2((68f - W * 0.5f) * U, -(18f - H * 0.5f) * U), new Vector2(120f * U, 20f * U));
            var top = Text3D(t, "TopLine", "", Color.white, 15, new Vector2((14f - W * 0.5f) * U, -(18f - H * 0.5f) * U), 0.045f, TextAnchor.MiddleLeft);
            top.alignment = TextAlignment.Left;

            game.config = configs.bazar;
            game.playerPrefab = player;
            game.botPrefab = bot;
            game.itemPrefab = AssetDatabase.LoadAssetAtPath<BazarItemView>(BazarPrefabDir + "/BazarItem.prefab");
            game.popPrefab = AssetDatabase.LoadAssetAtPath<TextMesh>(BazarPrefabDir + "/BazarPop.prefab");
            game.topLine = top;
            game.dynamicRoot = dyn;
            return game;
        }

        // ---------------- HUD ----------------
        static MatchHud BuildHud(Sprite square)
        {
            var canvasGo = new GameObject("MatchHUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<MatchHud>();
            var t = canvasGo.transform;

            var top = Rect(t, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(-60f, 90f));
            hud.roundText = Label(top, "Round", "Round 1/3", 38, TextAnchor.MiddleLeft, Ink);
            hud.statText = Label(top, "Stat", "", 38, TextAnchor.MiddleCenter, Ink);
            hud.timeText = Label(top, "Time", "", 42, TextAnchor.MiddleRight, Ink);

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

            var dim = new Color(Ink.r, Ink.g, Ink.b, 0.88f);

            // Intro
            var intro = Overlay(t, "Intro", square, dim, new Vector2(900f, 900f));
            hud.introPanel = intro.gameObject;
            hud.introRound = Placed(Label(intro, "Round", "Round 1/3", 40, TextAnchor.MiddleCenter, Color.white), 0f, 330f, 100f);
            hud.introTitle = Placed(Label(intro, "Title", "", 76, TextAnchor.MiddleCenter, Color.white), 0f, 220f, 120f);
            hud.introTip = Placed(Label(intro, "Tip", "", 40, TextAnchor.MiddleCenter, Color.white), 0f, 70f, 160f);
            hud.introCount = Placed(Label(intro, "Count", "3", 200, TextAnchor.MiddleCenter, Gold), 0f, -200f, 260f);

            // Round result
            var result = Overlay(t, "RoundResult", square, dim, new Vector2(940f, 1300f));
            hud.resultPanel = result.gameObject;
            hud.resultHeader = Placed(Label(result, "Header", "", 36, TextAnchor.MiddleCenter, Color.white), 0f, 580f, 80f);
            hud.resultTitle = Placed(Label(result, "Title", "", 62, TextAnchor.MiddleCenter, Gold), 0f, 490f, 100f);
            hud.resultRows = Placed(Label(result, "Rows", "", 42, TextAnchor.UpperLeft, Color.white), 0f, 0f, 820f, 60f);
            var next = MakeButton(result, "Next", square, Gold, new Vector2(0f, 70f), new Vector2(560f, 130f), "Next round", out hud.nextLabel);
            hud.nextButton = next;

            // Final
            var final = Overlay(t, "Final", square, dim, new Vector2(940f, 1400f));
            hud.finalPanel = final.gameObject;
            hud.finalTitle = Placed(Label(final, "Title", "", 80, TextAnchor.MiddleCenter, Gold), 0f, 590f, 120f);
            hud.finalList = Placed(Label(final, "List", "", 42, TextAnchor.UpperLeft, Color.white), 0f, 20f, 980f, 60f);
            hud.againButton = MakeButton(final, "PlayAgain", square, Gold, new Vector2(0f, 70f), new Vector2(560f, 130f), "Play again", out _);

            intro.gameObject.SetActive(false);
            result.gameObject.SetActive(false);
            final.gameObject.SetActive(false);
            return hud;
        }

        static RectTransform Overlay(Transform parent, string name, Sprite square, Color color, Vector2 size)
        {
            var img = Panel(parent, name, square, color);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Positions a stretched label as a horizontal band centred at y, height h, with side padding.</summary>
        static Text Placed(Text label, float x, float y, float h, float pad = 40f)
        {
            var rt = (RectTransform)label.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(-2f * pad, h);
            rt.anchoredPosition = new Vector2(x, y);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        static Button MakeButton(Transform parent, string name, Sprite square, Color color, Vector2 bottomOffset, Vector2 size, string text, out Text label)
        {
            var rt = Rect(parent, name, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), bottomOffset, size);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = square;
            bg.color = color;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            label = Label(rt, "Label", text, 50, TextAnchor.MiddleCenter, Ink);
            return b;
        }
    }
}
