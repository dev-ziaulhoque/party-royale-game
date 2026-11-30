using System;
using PartyRoyale.Core;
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
        [Header("Arena")]
        public ArenaConfig config;
        public ArenaPlayerView playerPrefab;
        public ArenaPlayerView botPrefab;
        public PlatformView platform;
        public RickshawView rickshaw;

        [Header("Look")]
        public Color dashHitColor = new Color32(0xF5, 0xB8, 0x2E, 0xFF);
        public Color localRingColor = Color.white;
        public float platformEdgePixels = 5f;

        ArenaSim sim;
        ArenaPlayerView[] views;
        Color[] playerColors;
        float accumulator;
        float lastTargetX, lastTargetY;
        FieldSpace space;
        Func<bool> stepFn;
        string rickshawLabel = "! rickshaw";

        public ArenaSim Sim => sim;
        public override INetSim NetSim => sim;
        public override string Title => "game.arena";
        public override string Tip => "tip.arena";
        public override float MaxTime => config.maxTime;
        public override float Elapsed => sim?.Time ?? 0f;
        public override float BoostCooldown01 => sim != null && LocalIndex >= 0 ? sim.CooldownFraction(LocalIndex) : 0f;

        void Awake() => stepFn = StepOnce;

        public override void Begin(PlayerInfo[] players, int seed)
        {
            Stop();
            ResetNet();
            space = new FieldSpace(config.fieldWidth, config.fieldHeight, pixelsPerUnit);
            FindLocal(players);
            int n = players.Length;
            var teams = new int[n];
            var bots = new bool[n];
            for (int i = 0; i < n; i++) { teams[i] = players[i].Team; bots[i] = players[i].IsBot; }
            sim = new ArenaSim(config, teams, bots, seed);
            lastTargetX = sim.CenterX;
            lastTargetY = sim.CenterY;
            accumulator = 0f;
            if (Options.Localization != null) rickshawLabel = Options.Localization.Get("hud.rickshaw");

            particles.Quality = Options.Quality;
            particles.Init(Mathf.Max(config.particleCap, 1));
            particles.Clear();
            if (localController != null) localController.ResetInput();

            EnsureViews(players, IsTeamMode(players));
            rickshaw.HideAll();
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
            if (!IsRunning || LocalIndex < 0) return false;
            ref var p = ref sim.Bodies[LocalIndex];
            if (!p.Alive || p.Cooldown > 0f) return false;
            if (Role == NetRole.Client) QueueClientBoost(); else sim.QueueBoost(LocalIndex);
            return true;
        }

        public override void Stop()
        {
            base.Stop();
            if (rickshaw != null) rickshaw.HideAll();
        }

        void Update()
        {
            if (!IsRunning) return;

            if (Role == NetRole.Client)
            {
                if (PullState()) HandleEvents();
                Render();
                return;
            }

            if (LocalIndex >= 0 && localController != null)
            {
                if (localController.HasTarget)
                {
                    lastTargetX = space.ToFieldX(localController.TargetWorld.x);
                    lastTargetY = space.ToFieldY(localController.TargetWorld.y);
                }
                sim.SetHumanInput(LocalIndex, lastTargetX, lastTargetY, ArenaSim.AccelForSensitivity(config, Options.Sensitivity));
                if (localController.ConsumeBoost()) Boost();
            }

            ApplyRemoteInputs();
            RunTicks(ref accumulator, stepFn);
            Render();
            if (sim.IsDone)
            {
                IsRunning = false;
                rickshaw.HideAll();
                RaiseFinished();
            }
        }

        bool StepOnce()
        {
            sim.Step();
            HandleEvents();
            PublishState();
            return sim.IsDone;
        }

        void HandleEvents()
        {
            for (int e = 0; e < sim.EventCount; e++)
            {
                var ev = sim.Events[e];
                switch (ev.Type)
                {
                    case ArenaEventType.Eliminated:
                        Sfx.Play(ev.Player == LocalIndex ? SfxId.FallLocal : SfxId.Fall);
                        particles.Burst(space.ToWorld(ev.X, ev.Y), playerColors[ev.Player], config.eliminationParticles,
                            space.Length(config.eliminationParticleSpeed), config.particleLife);
                        views[ev.Player].gameObject.SetActive(false);
                        break;
                    case ArenaEventType.Dashed:
                        if (ev.Player == LocalIndex) Sfx.Play(SfxId.Boost);
                        break;
                    case ArenaEventType.DashHit:
                        if (UnityEngine.Random.value < config.dashHitParticleChance)
                            particles.Burst(space.ToWorld(ev.X, ev.Y), dashHitColor, config.dashHitParticles,
                                space.Length(config.dashHitParticleSpeed), config.particleLife);
                        break;
                }
            }

            // Local trail (prototype trail(): only while moving, chance by quality).
            if (Options.TrailEnabled && LocalIndex >= 0 && Options.Quality != QualityTier.Low)
            {
                ref var p = ref sim.Bodies[LocalIndex];
                if (p.Alive && p.Vx * p.Vx + p.Vy * p.Vy > 1f)
                {
                    float chance = Options.Quality == QualityTier.Med ? config.trailChanceMed : config.trailChanceHigh;
                    if (UnityEngine.Random.value < chance)
                    {
                        var pos = space.ToWorld(p.X + (UnityEngine.Random.value - 0.5f) * 6f, p.Y + (UnityEngine.Random.value - 0.5f) * 6f);
                        particles.Dot(pos, Options.TrailColor, config.trailLife, space.Length(7f));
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
                rickshaw.ShowWarning(space.ToWorld(0f, sim.HazardY).y, space.ToWorld(labelX, 0f).x, rickshawLabel);
            }
            else rickshaw.ShowVehicle(space.ToWorld(sim.HazardX, sim.HazardY), sim.HazardDir);
        }

        void EnsureViews(PlayerInfo[] players, bool teamMode)
        {
            if (views != null)
                foreach (var v in views) if (v != null) Destroy(v.gameObject);

            views = new ArenaPlayerView[players.Length];
            playerColors = new Color[players.Length];
            var teamColors = Options.TeamColors;
            for (int i = 0; i < players.Length; i++)
            {
                var info = players[i];
                var v = Instantiate(info.IsBot ? botPrefab : playerPrefab, transform);
                v.name = (info.IsBot ? "Bot " : "Player ") + info.Name;
                Color body = ParseColor(info.ColorHex, Color.gray);
                playerColors[i] = body;
                PlayerLook.Ring(info, teamMode, teamColors, localRingColor, out bool ring, out Color ringColor, out float ringPx);
                v.Setup(body, ring, ringColor, space.Length(22f), space.Length(ringPx), space.Length(20f));
                v.gameObject.SetActive(true);
                views[i] = v;
            }
        }
    }

    /// <summary>Prototype drawP ring rule: team colour ring in team modes, white ring for you in solo.</summary>
    public static class PlayerLook
    {
        public static void Ring(PlayerInfo info, bool teamMode, string[] teamColors, Color localRing,
            out bool show, out Color color, out float diameterPx)
        {
            if (teamMode && teamColors != null && teamColors.Length > 0)
            {
                show = true;
                color = ColorUtility.TryParseHtmlString(teamColors[info.Team % teamColors.Length], out var c) ? c : Color.white;
                diameterPx = (11f + 3.5f + 1.5f) * 2f;
            }
            else
            {
                show = info.IsLocal;
                color = localRing;
                diameterPx = (11f + 2f + 1.5f) * 2f;
            }
        }
    }
}
