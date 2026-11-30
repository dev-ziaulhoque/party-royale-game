using System;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Bazar rush view/controller (prototype mkBazar). Steer like the Arena; items are pooled views,
    /// score pops are pooled text, and a top-3 line updates only when it changes.
    /// </summary>
    public class BazarGame : MiniGame
    {
        [Header("Bazar")]
        public BazarConfig config;
        public ArenaPlayerView playerPrefab;
        public ArenaPlayerView botPrefab;
        public BazarItemView itemPrefab;
        public TextMesh popPrefab;
        public TextMesh topLine;
        public Transform dynamicRoot;

        [Header("Look")]
        public Color localRingColor = Color.white;
        public Color goodPopColor = new Color32(0x14, 0xA3, 0x7F, 0xFF);
        public Color badPopColor = new Color32(0xE8, 0x45, 0x2C, 0xFF);
        public Color goodBurstColor = new Color32(0xF5, 0xB8, 0x2E, 0xFF);

        const int PopCount = 8;

        BazarSim sim;
        FieldSpace space;
        float accumulator;
        float lastTargetX, lastTargetY;
        Func<bool> stepFn;
        PlayerInfo[] roster;

        ArenaPlayerView[] views;
        BazarItemView[] itemViews;
        TextMesh[] pops;
        float[] popLife;
        Vector3[] popPos;
        int nextPop;
        readonly int[] top3 = { -1, -1, -1 };
        readonly int[] top3Shown = { -2, -2, -2, -2, -2, -2 };
        readonly System.Text.StringBuilder sb = new System.Text.StringBuilder(64);

        public BazarSim Sim => sim;
        public override INetSim NetSim => sim;
        public override string Title => "game.bazar";
        public override string Tip => "tip.bazar";
        public override float MaxTime => config.maxTime;
        public override float Elapsed => sim?.Time ?? 0f;
        public override float BoostCooldown01 => sim != null && LocalIndex >= 0 ? sim.CooldownFraction(LocalIndex) : 0f;
        public override int ItemsCollectedBy(int player) => sim != null ? sim.Players[player].Collected : 0;

        void Awake() => stepFn = StepOnce;

        public override void Begin(PlayerInfo[] players, int seed)
        {
            Stop();
            ResetNet();
            roster = players;
            space = new FieldSpace(BazarSim.FieldWidth, BazarSim.FieldHeight, pixelsPerUnit);
            FindLocal(players);
            var bots = new bool[players.Length];
            for (int i = 0; i < players.Length; i++) bots[i] = players[i].IsBot;
            sim = new BazarSim(config, bots, seed);
            lastTargetX = sim.CenterX;
            lastTargetY = sim.CenterY;
            accumulator = 0f;

            particles.Quality = Options.Quality;
            particles.Init(160);
            particles.Clear();
            if (localController != null) localController.ResetInput();

            BuildViews(players);
            for (int i = 0; i < top3Shown.Length; i++) top3Shown[i] = -2;
            Render();
        }

        public override bool IsDone() => sim != null && sim.IsDone;
        public override int[] Standings() => sim.Standings();

        public override void GetStat(out string key, out int a, out int b)
        {
            key = "hud.score";
            a = sim != null && LocalIndex >= 0 ? sim.Players[LocalIndex].Score : 0;
            b = 0;
        }

        public override bool Boost()
        {
            if (!IsRunning || LocalIndex < 0 || sim.Players[LocalIndex].Cooldown > 0f) return false;
            if (Role == NetRole.Client) QueueClientBoost(); else sim.QueueBoost(LocalIndex);
            return true;
        }

        void Update()
        {
            if (sim == null) return;
            StepPops(Time.deltaTime);
            if (!IsRunning) return;

            if (Role == NetRole.Client)
            {
                if (PullState()) Effects();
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
                sim.SetHumanInput(LocalIndex, lastTargetX, lastTargetY, BazarSim.AccelForSensitivity(config, Options.Sensitivity));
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

        void Effects()
        {
            for (int e = 0; e < sim.PickupCount; e++)
            {
                var ev = sim.Pickups[e];
                if (ev.Player != LocalIndex) continue;
                var at = space.ToWorld(ev.X, ev.Y);
                Sfx.Play(ev.Value > 0 ? SfxId.Collect : SfxId.Hit);
                particles.Burst(at, ev.Value > 0 ? goodBurstColor : badPopColor, config.pickupParticles, space.Length(config.pickupParticleSpeed), 0.5f);
                ShowPop(at, ev.Value);
            }
            if (Options.TrailEnabled && LocalIndex >= 0 && Options.Quality != QualityTier.Low)
            {
                ref var p = ref sim.Players[LocalIndex];
                if (p.Vx * p.Vx + p.Vy * p.Vy > 1f)
                {
                    float chance = Options.Quality == QualityTier.Med ? 0.3f : 0.6f;
                    if (UnityEngine.Random.value < chance)
                        particles.Dot(space.ToWorld(p.X + (UnityEngine.Random.value - 0.5f) * 6f, p.Y + (UnityEngine.Random.value - 0.5f) * 6f),
                            Options.TrailColor, 0.45f, space.Length(7f));
                }
            }
        }

        void Render()
        {
            for (int i = 0; i < views.Length; i++)
            {
                ref var p = ref sim.Players[i];
                bool boosting = p.Boost > 0f;
                views[i].Render(space.ToWorld(p.X, p.Y), boosting, boosting ? space.ToWorld(p.X - p.Vx * 3f, p.Y - p.Vy * 3f) : Vector3.zero);
            }

            for (int k = 0; k < itemViews.Length; k++)
            {
                var v = itemViews[k];
                bool active = k < sim.Items.Length && sim.Items[k].Active;
                if (v.gameObject.activeSelf != active) v.gameObject.SetActive(active);
                if (!active) continue;
                ref var it = ref sim.Items[k];
                v.SetType(it.Type);
                v.transform.position = space.ToWorld(it.X, it.Y);
                bool blink = it.Life < config.itemBlinkTime && Mathf.FloorToInt(it.Life * 6f) % 2 == 1;
                v.SetAlpha(blink ? 0.4f : 1f);
            }

            UpdateTopLine();
        }

        void UpdateTopLine()
        {
            if (topLine == null) return;
            // Top 3 by the standings rule, without allocating.
            for (int s = 0; s < 3; s++) top3[s] = -1;
            for (int i = 0; i < sim.Players.Length; i++)
            {
                for (int s = 0; s < 3; s++)
                {
                    if (top3[s] < 0 || Better(i, top3[s]))
                    {
                        for (int m = 2; m > s; m--) top3[m] = top3[m - 1];
                        top3[s] = i;
                        break;
                    }
                }
            }
            bool changed = false;
            for (int s = 0; s < 3; s++)
            {
                int score = top3[s] >= 0 ? sim.Players[top3[s]].Score : -1;
                if (top3Shown[s * 2] != top3[s] || top3Shown[s * 2 + 1] != score)
                {
                    top3Shown[s * 2] = top3[s];
                    top3Shown[s * 2 + 1] = score;
                    changed = true;
                }
            }
            if (!changed) return;
            sb.Clear();
            for (int s = 0; s < 3; s++)
            {
                if (top3[s] < 0) continue;
                if (sb.Length > 0) sb.Append("   ");
                sb.Append(roster[top3[s]].Name[0]).Append(' ').Append(sim.Players[top3[s]].Score);
            }
            topLine.text = sb.ToString();
        }

        bool Better(int a, int b)
        {
            var A = sim.Players[a];
            var B = sim.Players[b];
            if (A.Score != B.Score) return A.Score > B.Score;
            if (A.Collected != B.Collected) return A.Collected > B.Collected;
            return a < b;
        }

        void ShowPop(Vector3 at, int value)
        {
            int i = nextPop;
            nextPop = (nextPop + 1) % PopCount;
            var t = pops[i];
            t.text = value > 0 ? "+" + value : value.ToString();
            t.color = value > 0 ? goodPopColor : badPopColor;
            popLife[i] = config.popLife;
            popPos[i] = at;
            t.transform.position = at;
            t.gameObject.SetActive(true);
        }

        void StepPops(float dt)
        {
            if (pops == null) return;
            float rise = space.Length(config.popRise) * dt;
            for (int i = 0; i < PopCount; i++)
            {
                if (popLife[i] <= 0f) continue;
                popLife[i] -= dt;
                if (popLife[i] <= 0f) { pops[i].gameObject.SetActive(false); continue; }
                popPos[i].y += rise;
                pops[i].transform.position = popPos[i];
                var c = pops[i].color;
                c.a = Mathf.Min(1f, popLife[i] * 2f);
                pops[i].color = c;
            }
        }

        void BuildViews(PlayerInfo[] players)
        {
            if (views != null) foreach (var v in views) if (v != null) Destroy(v.gameObject);
            views = new ArenaPlayerView[players.Length];
            bool teamMode = IsTeamMode(players);
            for (int i = 0; i < players.Length; i++)
            {
                var info = players[i];
                var v = Instantiate(info.IsBot ? botPrefab : playerPrefab, dynamicRoot);
                v.name = (info.IsBot ? "Bot " : "Player ") + info.Name;
                PlayerLook.Ring(info, teamMode, Options.TeamColors, localRingColor, out bool ring, out Color ringColor, out float ringPx);
                v.Setup(ParseColor(info.ColorHex, Color.gray), ring, ringColor, space.Length(22f), space.Length(ringPx), space.Length(22f));
                var ghost = v.ghost.color;
                ghost.a = 0.3f;
                v.ghost.color = ghost;
                views[i] = v;
            }

            if (itemViews == null)
            {
                itemViews = new BazarItemView[Mathf.Max(config.itemCapacity, config.itemsOnField)];
                for (int k = 0; k < itemViews.Length; k++)
                {
                    itemViews[k] = Instantiate(itemPrefab, dynamicRoot);
                    itemViews[k].gameObject.SetActive(false);
                }
                pops = new TextMesh[PopCount];
                popLife = new float[PopCount];
                popPos = new Vector3[PopCount];
                for (int i = 0; i < PopCount; i++)
                {
                    pops[i] = Instantiate(popPrefab, dynamicRoot);
                    pops[i].gameObject.SetActive(false);
                }
            }
            for (int i = 0; i < PopCount; i++) { popLife[i] = 0f; pops[i].gameObject.SetActive(false); }
        }
    }
}
