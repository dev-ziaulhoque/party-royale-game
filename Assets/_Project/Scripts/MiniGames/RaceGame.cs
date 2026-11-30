using System;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Rickshaw race view/controller (prototype mkRace draw/update). The road scrolls under your rickshaw;
    /// the pointer's horizontal position picks your lane. Bots appear on the progress bar at the top.
    /// Pools (lane dashes, obstacles, finish squares, progress dots) are created once.
    /// </summary>
    public class RaceGame : MiniGame
    {
        [Header("Race")]
        public RaceConfig config;
        public RaceRickshawView rickshaw;
        public RaceObstacleView obstaclePrefab;
        public Transform dynamicRoot;
        public Sprite circleSprite;
        public Sprite squareSprite;
        public Material spriteMaterial;

        [Header("Look")]
        public Color dashColor = new Color32(0xE9, 0xEF, 0xEC, 0xFF);
        public Color barColor = new Color(10f / 255f, 20f / 255f, 25f / 255f, 0.65f);
        public Color trackColor = new Color(1f, 1f, 1f, 0.25f);
        public Color cowHitColor = new Color32(0xE8, 0x45, 0x2C, 0xFF);
        public Color slowHitColor = new Color32(0x8C, 0xA4, 0xAC, 0xFF);

        const float W = 340f, H = 470f;

        RaceSim sim;
        FieldSpace space;
        float accumulator;
        float pointerLane = 0.5f;
        Func<bool> stepFn;
        string stuckText = "Stuck!";
        int viewIndex;

        SpriteRenderer[] dashes;
        RaceObstacleView[] obstacleViews;
        Transform finish;
        SpriteRenderer[] dots;
        SpriteRenderer localDotRing;

        public RaceSim Sim => sim;
        public override INetSim NetSim => sim;
        public override string Title => "game.race";
        public override string Tip => "tip.race";
        public override float MaxTime => config.maxTime;
        public override float Elapsed => sim?.Time ?? 0f;
        public override float BoostCooldown01 => sim != null && LocalIndex >= 0 ? sim.CooldownFraction(LocalIndex) : 0f;

        void Awake() => stepFn = StepOnce;

        public override void Begin(PlayerInfo[] players, int seed)
        {
            Stop();
            ResetNet();
            space = new FieldSpace(W, H, pixelsPerUnit);
            FindLocal(players);
            viewIndex = LocalIndex >= 0 ? LocalIndex : 0;
            var bots = new bool[players.Length];
            for (int i = 0; i < players.Length; i++) bots[i] = players[i].IsBot;
            sim = new RaceSim(config, bots, seed);
            accumulator = 0f;
            pointerLane = 0.5f;
            if (Options.Localization != null) stuckText = Options.Localization.Get("hud.stuck");

            particles.Quality = Options.Quality;
            particles.Init(160);
            particles.Clear();
            if (localController != null) localController.ResetInput();

            BuildPools(players);
            rickshaw.SetColor(ParseColor(players[viewIndex].ColorHex, Color.blue));
            Render();
        }

        public override bool IsDone() => sim != null && sim.IsDone;
        public override int[] Standings() => sim.Standings();

        public override void GetStat(out string key, out int a, out int b)
        {
            key = "hud.position";
            a = sim != null && LocalIndex >= 0 ? sim.PositionOf(LocalIndex) : 0;
            b = 0;
        }

        public override bool Boost()
        {
            if (!IsRunning || LocalIndex < 0 || sim.Runners[LocalIndex].Cooldown > 0f) return false;
            if (Role == NetRole.Client) QueueClientBoost(); else sim.QueueBoost(LocalIndex);
            return true;
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Role == NetRole.Client)
            {
                if (PullState()) Effects();
                Render();
                return;
            }
            if (LocalIndex >= 0 && localController != null)
            {
                if (localController.HasTarget) pointerLane = space.ToFieldX(localController.TargetWorld.x) / W;
                sim.SetHumanLane(LocalIndex, pointerLane);
                if (localController.ConsumeBoost()) Boost();
            }
            ApplyRemoteInputs();
            RunTicks(ref accumulator, stepFn);
            Render();
            if (sim.IsDone)
            {
                IsRunning = false;
                RaiseFinished();
            }
        }

        bool StepOnce()
        {
            sim.Step();
            Effects();
            PublishState();
            return sim.IsDone;
        }

        /// <summary>Particles for hits and trail from this tick's sim events (host/offline) or the imported state (client).</summary>
        void Effects()
        {
            var me = sim.Runners[viewIndex];
            Vector3 at = space.ToWorld(me.Lane * W, H - config.playerRowFromBottom);
            for (int e = 0; e < sim.EventCount; e++)
            {
                var ev = sim.Events[e];
                if (ev.Player != viewIndex) continue;
                Sfx.Play(ev.Type == RaceEventType.Boosted ? SfxId.Boost : SfxId.Hit);
                if (ev.Type == RaceEventType.HitStop) particles.Burst(at, cowHitColor, 12, space.Length(80f), 0.5f);
                else if (ev.Type == RaceEventType.HitSlow) particles.Burst(at, slowHitColor, 8, space.Length(50f), 0.5f);
            }
            if (Options.TrailEnabled && me.Stop <= 0f && Options.Quality != QualityTier.Low)
            {
                float chance = Options.Quality == QualityTier.Med ? 0.3f : 0.6f;
                if (UnityEngine.Random.value < chance)
                    particles.Dot(space.ToWorld(me.Lane * W + (UnityEngine.Random.value - 0.5f) * 6f, H - 96f), Options.TrailColor, 0.45f, space.Length(7f));
            }
        }

        void Render()
        {
            if (sim == null) return;
            var me = sim.Runners[viewIndex];
            float ppd = config.pixelsPerDistance;
            float rowY = H - config.playerRowFromBottom;

            // Lane dashes scroll with your distance (prototype: off = (d * 24) % 48).
            float off = (me.Distance * ppd) % 48f;
            int k = 0;
            for (float y = -48f + off; y < H && k + 1 < dashes.Length; y += 48f)
            {
                Place(dashes[k++], W / 3f + 11f + 2f, y + 12f);
                Place(dashes[k++], 2f * W / 3f - 15f + 2f, y + 12f);
            }
            for (; k < dashes.Length; k++) if (dashes[k].gameObject.activeSelf) dashes[k].gameObject.SetActive(false);

            for (int o = 0; o < obstacleViews.Length; o++)
            {
                var v = obstacleViews[o];
                if (o >= sim.Obstacles.Length) { if (v.gameObject.activeSelf) v.gameObject.SetActive(false); continue; }
                var ob = sim.Obstacles[o];
                float y = rowY - (ob.Distance - me.Distance) * ppd;
                bool visible = y >= -30f && y <= H + 30f;
                if (v.gameObject.activeSelf != visible) v.gameObject.SetActive(visible);
                if (!visible) continue;
                v.SetType(ob.Type);
                v.transform.position = space.ToWorld(ob.Lane * W, y);
            }

            float gy = rowY - (config.goal - me.Distance) * ppd;
            bool finishVisible = gy > -20f && gy < H;
            if (finish.gameObject.activeSelf != finishVisible) finish.gameObject.SetActive(finishVisible);
            if (finishVisible) finish.position = space.ToWorld(W * 0.5f, gy + 10f);

            rickshaw.Render(space.ToWorld(me.Lane * W, rowY), me.Boost > 0f, me.Stop > 0f, stuckText);

            for (int i = 0; i < dots.Length; i++)
            {
                float x = 18f + Mathf.Min(1f, sim.Runners[i].Distance / config.goal) * (W - 36f);
                dots[i].transform.position = space.ToWorld(x, 21f);
            }
            if (localDotRing != null) localDotRing.transform.position = dots[viewIndex].transform.position;
        }

        void Place(SpriteRenderer sr, float x, float y)
        {
            if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
            sr.transform.position = space.ToWorld(x, y);
        }

        void BuildPools(PlayerInfo[] players)
        {
            if (dashes == null)
            {
                dashes = new SpriteRenderer[24];
                for (int i = 0; i < dashes.Length; i++)
                    dashes[i] = MakeSprite("Dash" + i, squareSprite, 2, dashColor, new Vector2(4f, 24f));

                finish = new GameObject("Finish").transform;
                finish.SetParent(dynamicRoot, false);
                int col = 0;
                for (float x = 22f; x < W - 22f; x += 22f, col++)
                {
                    bool odd = col % 2 == 1;
                    var top = MakeSprite("F" + col + "a", squareSprite, 3, odd ? Color.white : Ink, new Vector2(22f, 10f));
                    top.transform.SetParent(finish, false);
                    top.transform.localPosition = new Vector3(space.Length(x + 11f - W * 0.5f), space.Length(5f), 0f);
                    var bottom = MakeSprite("F" + col + "b", squareSprite, 3, odd ? Ink : Color.white, new Vector2(22f, 10f));
                    bottom.transform.SetParent(finish, false);
                    bottom.transform.localPosition = new Vector3(space.Length(x + 11f - W * 0.5f), space.Length(-5f), 0f);
                }

                var bar = MakeSprite("ProgressBar", squareSprite, 15, barColor, new Vector2(W - 20f, 22f));
                bar.transform.position = space.ToWorld(W * 0.5f, 21f);
                var track = MakeSprite("ProgressTrack", squareSprite, 16, trackColor, new Vector2(W - 36f, 4f));
                track.transform.position = space.ToWorld(W * 0.5f, 21f);
            }

            if (obstacleViews == null || obstacleViews.Length < sim.Obstacles.Length)
            {
                if (obstacleViews != null) foreach (var v in obstacleViews) Destroy(v.gameObject);
                obstacleViews = new RaceObstacleView[Mathf.Max(24, sim.Obstacles.Length)];
                for (int i = 0; i < obstacleViews.Length; i++)
                {
                    obstacleViews[i] = Instantiate(obstaclePrefab, dynamicRoot);
                    obstacleViews[i].gameObject.SetActive(false);
                }
            }

            if (dots != null) foreach (var d in dots) Destroy(d.gameObject);
            if (localDotRing != null) Destroy(localDotRing.gameObject);
            dots = new SpriteRenderer[players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                bool me = i == viewIndex;
                dots[i] = MakeSprite("Dot" + i, circleSprite, me ? 18 : 17, ParseColor(players[i].ColorHex, Color.gray),
                    Vector2.one * (me ? 13f : 9f));
            }
            localDotRing = MakeSprite("DotRing", circleSprite, 17, Color.white, Vector2.one * 17f);
        }

        static readonly Color Ink = new Color32(0x14, 0x23, 0x2B, 0xFF);

        SpriteRenderer MakeSprite(string name, Sprite sprite, int order, Color color, Vector2 sizePx)
        {
            var go = new GameObject(name);
            go.transform.SetParent(dynamicRoot, false);
            go.transform.localScale = new Vector3(space.Length(sizePx.x), space.Length(sizePx.y), 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = order;
            sr.color = color;
            return sr;
        }
    }
}
