using PartyRoyale.Core;
using PartyRoyale.Players;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Arena knockout view/controller. Runs <see cref="ArenaSim"/> at a fixed 60 ticks/s (prototype frame rate),
    /// feeds it the local player's input, and draws bodies, platform, rickshaw and particles.
    /// No allocations in Update.
    /// </summary>
    public class ArenaGame : MiniGame
    {
        [Header("Config")]
        public ArenaConfig config;
        public MatchConfig matchConfig;
        public float pixelsPerUnit = 50f;
        [Tooltip("Like the prototype's dt cap of 0.05 s: at most this many ticks per rendered frame.")]
        public int maxTicksPerFrame = 3;

        [Header("Scene objects")]
        public ArenaPlayerView playerPrefab;
        public ArenaPlayerView botPrefab;
        public PlatformView platform;
        public RickshawView rickshaw;
        public ParticlePool particles;
        public PlayerController localController;

        [Header("Look")]
        public Color dashHitColor = new Color32(0xF5, 0xB8, 0x2E, 0xFF);
        public Color localRingColor = Color.white;
        public float platformEdgePixels = 5f;

        /// <summary>Steering sensitivity 1..10 (Settings).</summary>
        public int Sensitivity { get; set; } = 5;
        public Color TrailColor { get; set; } = Color.clear;
        public bool TrailEnabled { get; set; }
        public QualityTier Quality { get; set; } = QualityTier.High;
        /// <summary>Text for the rickshaw warning label (localized by the caller).</summary>
        public string RickshawLabel { get; set; } = "! rickshaw";

        ArenaSim sim;
        ArenaPlayerView[] views;
        Color[] playerColors;
        int localIndex = -1;
        float accumulator;
        float lastTargetX, lastTargetY;
        FieldSpace space;

        public ArenaSim Sim => sim;
        public override string Title => "game.arena";
        public override string Tip => "tip.arena";
        public override float MaxTime => config.maxTime;
        public override float Elapsed => sim?.Time ?? 0f;
        public override float BoostCooldown01 => sim != null && localIndex >= 0 ? sim.CooldownFraction(localIndex) : 0f;

        public override void Begin(PlayerInfo[] players, int seed)
        {
            Stop();
            space = new FieldSpace(config.fieldWidth, config.fieldHeight, pixelsPerUnit);
            int n = players.Length;
            var teams = new int[n];
            var bots = new bool[n];
            localIndex = -1;
            bool teamMode = false;
            for (int i = 0; i < n; i++)
            {
                teams[i] = players[i].Team;
                bots[i] = players[i].IsBot;
                if (players[i].IsLocal) localIndex = i;
                if (i > 0 && teams[i] == teams[i - 1]) teamMode = true;
            }
            sim = new ArenaSim(config, teams, bots, seed);
            lastTargetX = sim.CenterX;
            lastTargetY = sim.CenterY;
            accumulator = 0f;

            particles.Quality = Quality;
            particles.Init(config.particleCap);
            particles.Clear();
            if (localController != null) localController.ResetInput();

            EnsureViews(players, teamMode);
            rickshaw.HideAll();
            IsRunning = true;
            Render();
        }

        public override bool IsDone() => sim != null && sim.IsDone;

        public override int[] Standings() => sim.Standings();

        public override void GetStat(out string key, out int a, out int b)
        {
            key = "hud.alive";
            a = sim?.AliveCount ?? 0;
            b = sim?.PlayerCount ?? 0;
        }

        public override bool Boost()
        {
            if (!IsRunning || localIndex < 0) return false;
            ref var p = ref sim.Bodies[localIndex];
            if (!p.Alive || p.Cooldown > 0f) return false;
            sim.QueueBoost(localIndex);
            return true;
        }

        public override void Stop()
        {
            IsRunning = false;
            if (rickshaw != null) rickshaw.HideAll();
        }

        void Update()
        {
            if (!IsRunning) return;

            if (localIndex >= 0 && localController != null)
            {
                if (localController.HasTarget)
                {
                    lastTargetX = space.ToFieldX(localController.TargetWorld.x);
                    lastTargetY = space.ToFieldY(localController.TargetWorld.y);
                }
                sim.SetHumanInput(localIndex, lastTargetX, lastTargetY, ArenaSim.AccelForSensitivity(config, Sensitivity));
                if (localController.ConsumeBoost()) Boost();
            }

            accumulator += Mathf.Min(Time.deltaTime, maxTicksPerFrame * ArenaSim.TickDt);
            int ticks = 0;
            while (accumulator >= ArenaSim.TickDt && ticks < maxTicksPerFrame)
            {
                sim.Step();
                HandleEvents();
                accumulator -= ArenaSim.TickDt;
                ticks++;
                if (sim.IsDone)
                {
                    IsRunning = false;
                    accumulator = 0f;
                    break;
                }
            }

            Render();
            if (!IsRunning)
            {
                rickshaw.HideAll();
                RaiseFinished();
            }
        }

        void HandleEvents()
        {
            for (int e = 0; e < sim.EventCount; e++)
            {
                var ev = sim.Events[e];
                switch (ev.Type)
                {
                    case ArenaEventType.Eliminated:
                        particles.Burst(space.ToWorld(ev.X, ev.Y), playerColors[ev.Player], config.eliminationParticles,
                            space.Length(config.eliminationParticleSpeed), config.particleLife);
                        views[ev.Player].gameObject.SetActive(false);
                        break;
                    case ArenaEventType.DashHit:
                        if (Random.value < config.dashHitParticleChance)
                            particles.Burst(space.ToWorld(ev.X, ev.Y), dashHitColor, config.dashHitParticles,
                                space.Length(config.dashHitParticleSpeed), config.particleLife);
                        break;
                }
            }

            // Local trail (prototype trail(): only while moving, chance by quality).
            if (TrailEnabled && localIndex >= 0 && Quality != QualityTier.Low)
            {
                ref var p = ref sim.Bodies[localIndex];
                if (p.Alive && p.Vx * p.Vx + p.Vy * p.Vy > 1f)
                {
                    float chance = Quality == QualityTier.Med ? config.trailChanceMed : config.trailChanceHigh;
                    if (Random.value < chance)
                    {
                        var pos = space.ToWorld(p.X + (Random.value - 0.5f) * 6f, p.Y + (Random.value - 0.5f) * 6f);
                        particles.Dot(pos, TrailColor, config.trailLife, space.Length(7f));
                    }
                }
            }
        }

        void Render()
        {
            if (sim == null) return;
            platform.Render(space.Length(sim.Radius), space.Length(platformEdgePixels), sim.Radius < config.dangerRadius);

            for (int i = 0; i < views.Length; i++)
            {
                ref var p = ref sim.Bodies[i];
                if (!p.Alive) continue;
                bool dashing = p.DashTime > 0f;
                views[i].Render(space.ToWorld(p.X, p.Y), dashing, dashing ? space.ToWorld(p.X - p.Vx * 2.5f, p.Y - p.Vy * 2.5f) : Vector3.zero);
            }

            if (!sim.HazardActive) rickshaw.HideAll();
            else if (sim.HazardWarn > 0f)
            {
                float labelX = sim.HazardDir > 0 ? 50f : config.fieldWidth - 50f;
                rickshaw.ShowWarning(space.ToWorld(0f, sim.HazardY).y, space.ToWorld(labelX, 0f).x, RickshawLabel);
            }
            else rickshaw.ShowVehicle(space.ToWorld(sim.HazardX, sim.HazardY), sim.HazardDir);
        }

        void EnsureViews(PlayerInfo[] players, bool teamMode)
        {
            if (views != null)
                foreach (var v in views) if (v != null) Destroy(v.gameObject);

            views = new ArenaPlayerView[players.Length];
            playerColors = new Color[players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                var info = players[i];
                var prefab = info.IsBot ? botPrefab : playerPrefab;
                var v = Instantiate(prefab, transform);
                v.name = (info.IsBot ? "Bot " : "Player ") + info.Name;
                Color body = ParseColor(info.ColorHex, Color.gray);
                playerColors[i] = body;

                bool ring;
                Color ringColor;
                float ringPx;
                if (teamMode)
                {
                    ring = true;
                    ringColor = ParseColor(matchConfig.teamColors[info.Team % matchConfig.teamColors.Length], Color.white);
                    ringPx = (11f + 3.5f + 1.5f) * 2f;
                }
                else
                {
                    ring = info.IsLocal;
                    ringColor = localRingColor;
                    ringPx = (11f + 2f + 1.5f) * 2f;
                }
                v.Setup(body, ring, ringColor, space.Length(22f), space.Length(ringPx), space.Length(20f));
                v.gameObject.SetActive(true);
                views[i] = v;
            }
        }

        static Color ParseColor(string hex, Color fallback) =>
            ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
    }
}
